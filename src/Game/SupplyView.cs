using System;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Darstellung der Versorgung: wogende Felder, Leute an Backofen, Sudkessel und Mühle, Gäste vor der Schenke.</summary>
    sealed partial class WorldView
    {
        ShaderMaterial corn, greens, vines;
        void Sow() { corn = Util.Grown(Kind.Wheat); greens = Util.Grown(Kind.Field); vines = Util.Grown(Kind.Hopyard); }
        Material Coat(Kind k) => k == Kind.Wheat ? corn : k == Kind.Field ? greens : k == Kind.Hopyard ? vines : lit;

        // ------------------------------------------------------------ Werkstätten
        /// <summary>Feuerstelle am Modell und Größe der Flammen.</summary>
        static bool Hearth(Kind k, out V3 at, out float size)
        {
            size = k == Kind.Smithy ? .2f : k == Kind.Bakery ? .13f : .17f; at = k == Kind.Smithy ? new V3(.58f, .42f, -.2f) : k == Kind.Bakery ? new V3(.555f, .375f, .03f) : new V3(.57f, .06f, .05f);
            return k == Kind.Smithy || k == Kind.Bakery || k == Kind.Brewery;
        }
        /// <summary>Zugezogene auf dem Weg zur Halle und Leute, die fortgehen: mit Stab und Bündel.</summary>
        static bool Travels(Entity e) => e.Order == Order.Leave || e.Fresh && e.Order == Order.Move;
        /// <summary>Was ein Siedler oder Heilkundiger auf dem Rücken trägt; -1 = nichts.</summary>
        static int Pack(Entity e) => e.Relic != 0 ? 11 : e.Kind != Kind.Settler ? -1 : Travels(e) ? 9 : e.Order == Order.Work && e.Working ? -1 : e.CarryAmount >= 4 && e.Carry != Res.None ? (int)e.Carry : -1;
        /// <summary>
        /// Für die Simulation arbeitet der Handwerker auf dem Feld vor dem Haus; zu sehen ist er an Ofen oder Kessel, der Müller geht durch die Tür. Wer ein Gerät ausbessert, steht an dessen Seite.
        /// Setzt den Versatz dorthin und zurück und liefert die gewünschte Drehung.
        /// </summary>
        float AtBench(Visual v, float want, bool moving, float dt)
        {
            var e = v.E; var goal = Vector2.Zero; float turn = want; bool inside = false; var b = e.Order == Order.Work && e.Working && !moving ? W.Get(e.Target) : null; Models.Bench(b == null ? Kind.None : b.Kind, out var at, out float yaw, out bool door);
            if (b != null && visuals.TryGetValue(b.Id, out var house) && house.Go != null)
            {
                var spot = house.Go.Transform * Util.V(at); var off = new Vector2(spot.X - e.X * Util.F, -spot.Z - e.Y * Util.F);
                if (off.LengthSquared() < 3.2f) { goal = off; turn = house.Yaw + yaw; inside = door; v.Floor = spot.Y; }
            }
            if (e.Order == Order.Repair && e.Working && !moving && W.Get(e.Target) is Entity gear && visuals.TryGetValue(gear.Id, out var wagon)) (goal, turn) = AtGear(v, wagon);
            var way = goal - v.Nook; float left = way.Length(), pace = 1.15f * dt; v.Shuffle = left > .004f; v.Nook = left <= pace ? goal : v.Nook + way * (pace / left);
            float far = v.Nook.Length(); v.Step = Mathf.MoveToward(v.Step, goal != Vector2.Zero && left < .35f ? 1 : 0, dt * 4); if (far < .001f) v.Step = 0; v.Within = inside && left < .02f;
            return v.Shuffle && !moving && left > .05f ? Mathf.RadToDeg(Mathf.Atan2(way.X, way.Y)) : turn;
        }

        /// <summary>Halbe Breite und Länge eines Geräts samt Platz zum Ausholen.</summary>
        static Vector2 Girth(Kind k) => k == Kind.SiegeTower ? new Vector2(.86f, .46f) : k == Kind.Ram ? new Vector2(.74f, .62f) : k == Kind.Catapult ? new Vector2(.72f, .44f) : new Vector2(.66f, .34f);
        /// <summary>Platz an der Flanke des Geräts, auf der Seite, von der er kam; mehrere verteilen sich der Länge nach.</summary>
        (Vector2, float) AtGear(Visual v, Visual wagon)
        {
            var e = v.E; var pose = wagon.Pose.Orthonormalized(); var back = pose.AffineInverse(); float Flank(Entity u) => (back * new Vector3(u.X * Util.F, pose.Origin.Y, -u.Y * Util.F)).X; float side = Flank(e) < 0 ? -1 : 1; int rank = 0, count = 0;
            foreach (var u in W.Units) if (u.Order == Order.Repair && u.Target == e.Target && u.Working && (Flank(u) < 0 ? -1 : 1) == side) { count++; if (u.Id < e.Id) rank++; }
            var g = Girth(wagon.E.Kind); float gap = count < 2 ? 0 : Mathf.Min(.58f, 2 * (g.Y + .12f) / (count - 1)); var at = pose * new Vector3(side * g.X, 0, (rank - (count - 1) * .5f) * gap); v.Floor = Mathf.Max(Land.Height(at.X, -at.Z), Terrain.Wade); return (new Vector2(at.X - e.X * Util.F, -at.Z - e.Y * Util.F), wagon.Yaw + (side > 0 ? 270 : 90));
        }

        // ------------------------------------------------------------ Schenke
        /// <summary>Gast der Schenke; nur zu sehen, für die Simulation gibt es ihn nicht. Way = Weg aus der Tür zur Bank.</summary>
        sealed class Guest { public Act Act; public ModelCache.Baked Model; public Vector2[] Path; public float Length, Way, Sit, Yaw; public Vector3 Last; }
        /// <summary>Je besser Bier und Stimmung, desto voller die Tische. Leute kommen aus der Tür, setzen sich, trinken und gehen irgendwann wieder.</summary>
        void Party(Visual v, bool see, float dt)
        {
            var e = v.E; if (!see || Distance > 40 || !InView(v.Go.Position)) { v.Wait = 0; return; }
            var p = W.Players[e.Owner]; int count = p.Merry <= 0 ? 0 : Math.Clamp(1 + 7 * p.Merry * Math.Min(30, p.Pop) / 3000, 1, Models.Seats.Length); bool fresh = v.Wait == 0; v.Wait = 1; v.Party ??= Seated(e);
            for (int i = 0; i < v.Party.Length; i++)
            {
                var g = v.Party[i]; bool here = i < count && MeshData.Hash(e.Id * 8 + i, (int)((now + i * 37) / 60)) < .88f; if (fresh) { g.Way = here ? g.Length : 0; g.Sit = here ? 1 : 0; }
                // Erst aufstehen, dann gehen; erst ankommen, dann setzen
                bool there = g.Way >= g.Length; g.Sit = Mathf.MoveToward(g.Sit, here && there ? 1 : 0, dt * 1.5f); if (g.Sit == 0) g.Way = Mathf.MoveToward(g.Way, here ? g.Length : 0, dt * .85f); if (g.Way <= 0) continue;
                var seat = Models.Seats[i]; var at = Along(g.Path, g.Way, out var dir); if (!here) dir = -dir; float k = g.Sit * g.Sit * (3 - 2 * g.Sit); at = at.Lerp(new Vector2(seat.x, seat.z), k);
                bool walks = g.Way > 0 && g.Way < g.Length; float want = walks ? Mathf.RadToDeg(Mathf.Atan2(dir.X, dir.Y)) : seat.yaw; g.Yaw = fresh ? want : Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(g.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-9 * dt)));
                var pos = v.Go.Transform * Util.V(new V3(at.X, .03f * (1 - k), at.Y)); var a = g.Act; a.Time = now; a.Dt = dt; a.Moved = fresh ? 0 : new Vector2(pos.X - g.Last.X, pos.Z - g.Last.Z).Length(); a.Moving = walks; a.Speed = walks ? .85f : 0; a.Sit = g.Sit; a.Mood = p.Mood >= World.Joining ? 1 : 0; g.Last = pos;
                a.Step(g.Model.Source.Rig); crowd.Draw(g.Model, new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw + g.Yaw)), pos), a, Distance > 21);
            }
        }
        Guest[] Seated(Entity e)
        {
            var l = new Guest[Models.Seats.Length]; for (int i = 0; i < l.Length; i++)
            {
                // Vorn geht es gerade zur Bank, zu den äußeren Plätzen zwischen den Tischen hindurch
                var (x, z, yaw) = Models.Seats[i]; var way = yaw == 0 ? new[] { new Vector2(-.12f, -.06f), new Vector2(x, z - .23f) } : new[] { new Vector2(-.12f, -.06f), new Vector2(-.02f, .3f), new Vector2(-.02f, 1.36f), new Vector2(x, z + .23f) };
                float len = 0; for (int k = 1; k < way.Length; k++) len += (way[k] - way[k - 1]).Length(); l[i] = new Guest { Path = way, Length = len, Model = ModelCache.Get(Kind.Settler, e.Owner, W.Players[e.Owner].Faction, e.Id + i), Act = new Act { Kind = Kind.Settler, Seed = e.Id * 11 + i, Job = Models.Job.Mug } };
            }
            return l;
        }
        static Vector2 Along(Vector2[] way, float t, out Vector2 dir)
        {
            dir = Vector2.Down; for (int i = 1; i < way.Length; i++) { var d = way[i] - way[i - 1]; float l = d.Length(); dir = d / l; if (t <= l || i == way.Length - 1) return way[i - 1] + dir * Mathf.Min(t, l); t -= l; }
            return way[^1];
        }
    }
}

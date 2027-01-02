using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Darstellung der Belagerung: Besatzung und Fallbrücke der Türme, Aufstieg an Turm, Leiter und Seil, Mineure am Stollen.</summary>
    sealed partial class WorldView
    {
        internal static readonly float[] Sides = { 90, 270, 0, 180 }; static readonly int[] DX = { 1, -1, 0, 0 }, DY = { 0, 0, 1, -1 };
        /// <summary>Plätze der Schützen auf der Plattform und der Mineure vor dem Eingang: rechts, vorn, Drehung.</summary>
        static readonly Vector3[] Posts = { new Vector3(-.19f, .14f, -16), new Vector3(.19f, .12f, 18), new Vector3(.02f, -.1f, 5) };
        static readonly Vector3[] Diggers = { new Vector3(-.24f, -.66f, 10), new Vector3(.27f, -.63f, -14), new Vector3(-.62f, -.22f, 74), new Vector3(.62f, -.16f, -78), new Vector3(.02f, -.98f, 0) };
        /// <summary>Angelegte Türme nach dem Feld, auf dem sie stehen.</summary>
        readonly Dictionary<int, Visual> ramps = new Dictionary<int, Visual>(); readonly List<Visual> aboard = new List<Visual>();
        readonly Dictionary<float, ArrayMesh> ropes = new Dictionary<float, ArrayMesh>();

        /// <summary>Ort am Turm oder Stollen: rechts, Höhe, vorn.</summary>
        static Vector3 Local(Transform3D at, float x, float y, float z) => at * new Vector3(x, y, -z);
        static float Ease(float t) { t = Util.Clamp01(t); return t * t * (3 - 2 * t); }

        // ------------------------------------------------------------ Belagerungsturm
        /// <summary>Stand der Fallbrücke; angelegt oder kurz davor zeigt der Turm zur Mauer. Liefert die gewünschte Drehung.</summary>
        float Steer(Visual v, float want, float dt)
        {
            var e = v.E; var b = e.Target != 0 ? W.Get(e.Target) : null; float dx = e.SpotX + .5f - e.X * Util.F, dy = e.SpotY + .5f - e.Y * Util.F; int side = e.Bridge > 0 ? e.Facing : -1;
            if (e.Order == Order.Dock && b != null && dx * dx + dy * dy < 2.4f)
                for (int d = 0; d < 4; d++) { int x = e.SpotX + DX[d], y = e.SpotY + DY[d]; if (x < b.TX || y < b.TY || x >= b.TX + b.Size || y >= b.TY + b.Size) continue; if (side < 0) side = d; if (e.Bridge > 0) v.Act.Rise = Models.DeckOf(b.Kind) - Models.WallTop; }
            float down = e.Bridge / (float)World.BridgeTicks; v.Open = Mathf.Lerp(v.Open, down, 1 - Mathf.Exp(-20 * dt)); if (down >= 1) v.Open = Mathf.MoveToward(v.Open, 1, dt); v.Act.Bridge = v.Open > .999f ? 1 : v.Open;
            return side >= 0 ? Sides[side] : want;
        }
        /// <summary>Weg hinten am Turm hinauf, t von 0 bis 1: an die Leiter, hoch, oben nach vorn.</summary>
        static Vector3 Rungs(float t, float lane, float high, float endX, float endZ, float foot = .09f)
        {
            const float Off = .84f; float k = Util.Clamp01((t - foot) / (Off - foot)), q = Ease((t - Off) / (1 - Off));
            return new Vector3(Mathf.Lerp(lane, endX, q), high * k, Mathf.Lerp(Mathf.Lerp(-.66f, -.52f, k), endZ, q));
        }
        /// <summary>Aufstieg durch einen angelegten Turm. Liefert den Versatz auf der Karte.</summary>
        Vector2 InTower(Visual v, Visual tower, float x, float y, float dt)
        {
            var e = v.E; float lane = (e.Id % 3 - 1) * .15f; v.Open = e.Climb == 0 ? 0 : v.Open == 0 && e.Climb > 2 ? 1 : Mathf.Lerp(v.Open, e.Climb / (float)World.TowerTicks, 1 - Mathf.Exp(-14 * dt));
            const float Foot = .17f; var way = Rungs(v.Open, lane, Models.BridgeAt + tower.Act.Rise, 0, .3f, Foot); var at = Local(tower.Pose, way.X, 0, way.Z); var off = new Vector2(at.X - x, -at.Z - y); v.Lift = way.Y;
            if (e.Climb > 0) { v.Rung = v.Open > Foot && v.Open < .86f; v.Yaw = tower.Yaw; return off; }
            return off * Ease(1.5f - new Vector2(x - tower.E.X * Util.F, y - tower.E.Y * Util.F).Length() * 2.6f);      // wer nur über das Feld geht, macht einen Bogen hinten herum
        }
        /// <summary>Auf der Fallbrücke steht man höher als auf dem Wehrgang dahinter.</summary>
        float OnBridge(float x, float y, float floor)
        {
            int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y);
            for (int d = 0; d < 4; d++)
            {
                int bx = tx - DX[d], by = ty - DY[d]; if (!W.InMap(bx, by) || !ramps.TryGetValue(by * W.Size + bx, out var t) || t.E.Facing != d) continue; float px = x - bx - .5f, py = y - by - .5f;
                if (px * DX[d] + py * DY[d] < .96f && Mathf.Abs(px * DY[d]) + Mathf.Abs(py * DX[d]) < .34f) return Models.BridgeAt + t.Act.Rise;
            }
            return floor;
        }
        /// <summary>Seil, an dem sich Krieger von der Mauer herablassen, wenn weder Treppe noch Sturmleiter da ist.</summary>
        ArrayMesh Rope(float top) { if (!ropes.TryGetValue(top, out var m)) ropes[top] = m = Util.ToMesh(Models.ClimbRope(top)); return m; }

        // ------------------------------------------------------------ Insassen
        /// <summary>Wer in einem Turm oder Stollen steckt: steigt sichtbar ein, danach sind nur noch die Schützen auf der Plattform zu sehen.</summary>
        void Aboard(Visual v, float alpha, float dt)
        {
            var e = v.E; v.Shown = false; var into = W.Get(e.Inside); if (into == null || !visuals.TryGetValue(into.Id, out var host)) return;
            if (v.Host != into.Id) { v.Host = into.Id; v.Open = v.Covered || v.Lift > .5f && World.Keeps(into.Kind) ? .001f : 0; v.Covered = false; v.Berth = Vector3.Zero; v.Wait = 0; v.At = v.Last; v.Shift = Vector2.Zero; }
            if (W.TeamOf(e.Owner) != W.TeamOf(Me) && !Vision.RevealAll && !Vision.Visible(into.X, into.Y)) { v.Open = 1; v.Berth = Vector3.Zero; return; }
            if (into.IsShip) { Stow(v, host, alpha, dt); return; }
            if (World.Manned(into.Kind)) { if (host.Go != null) InKeep(v, host, alpha, dt); return; }
            if (into.Kind == Kind.SiegeTower) OnTower(v, host, alpha, dt); else AtTunnel(v, host, alpha, dt);
        }
        void OnTower(Visual v, Visual host, float alpha, float dt)
        {
            var e = v.E; int post = -1, n = 0; foreach (var c in host.E.Crew) { if (!c.Def.Pierce) continue; if (c == e) post = n; n++; }
            bool top = post >= 0 && post < World.Platform; var end = top ? Posts[post] : new Vector3(0, .1f, 0); float high = top ? Models.PlatformAt : Models.BridgeAt - .06f, yaw = host.Yaw; Vector3 pos; bool rung = false;
            if (v.Open < 1)
            {
                // Hinten die Leitern hinauf
                float t = v.Open = Mathf.Min(1, v.Open + dt / (.6f + high * .72f)); var way = Rungs(t, top ? -.12f : (e.Id % 3 - 1) * .15f, high, end.X, end.Y); pos = Local(host.Pose, way.X, way.Y, way.Z); if (t < .12f) pos = v.At.Lerp(pos, t / .12f); rung = t > .09f && t < .84f; if (!top && t > .93f) v.Open = 1; v.Lift = way.Y;
            }
            else
            {
                if (!top) { v.Lift = Models.BridgeAt + host.Act.Rise; v.Last = Local(host.Pose, 0, v.Lift, .3f); v.Hp = e.Hp; return; }
                var place = Local(host.Pose, end.X, high, end.Y); pos = (v.Last - place).Length() > 1.2f ? place : v.Last.Lerp(place, 1 - Mathf.Exp(-9 * dt)); if (host.Act.Moving) pos = place; v.Lift = high; var t = e.Target != 0 ? W.Get(e.Target) : null; yaw = t != null && !t.Dead ? Mathf.RadToDeg(Mathf.Atan2(t.X - e.X, t.Y - e.Y)) : host.Yaw + end.Z;
            }
            v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(yaw), 1 - Mathf.Exp(-10 * dt))); Place(v, pos, alpha, dt, rung, !host.Act.Moving || v.Open < 1);
        }
        /// <summary>Zeichnet jemanden, dessen Ort nicht aus der Simulation kommt.</summary>
        void Place(Visual v, Vector3 pos, float alpha, float dt, bool rung, bool walks)
        {
            float moved = new Vector2(pos.X - v.Last.X, pos.Z - v.Last.Z).Length(), rose = Mathf.Abs(pos.Y - v.Last.Y); v.Last = pos; v.Pose = new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw)), pos); v.Shown = true; if (v.E.Hp < v.Hp) v.HurtAt = now; v.Hp = v.E.Hp; if (!InView(pos)) return;
            float speed = dt > 0 ? moved / dt : 0; Perform(v, alpha, dt, walks && !rung && speed > .25f, rung ? rose : moved, speed, rung);
        }

        // ------------------------------------------------------------ Mineure
        /// <summary>Mineure heben erst gemeinsam den Eingang aus und verschwinden dann im Stollen.</summary>
        void AtTunnel(Visual v, Visual host, float alpha, float dt)
        {
            var e = v.E; if (v.Open >= 1) return; int i = Math.Max(0, host.E.Crew.IndexOf(e)) % Diggers.Length; if (host.E.WorkAcc >= 92 * World.MineStart) v.Wait += dt; bool start = v.Open == 0 && v.Wait <= i * .7f;     // einer nach dem anderen hinein
             var at = new Transform3D(host.Go.Basis.Orthonormalized(), host.Go.Position); var goal = start ? Local(at, Diggers[i].X, 0, Diggers[i].Y) : Local(at, 0, 0, -.42f); goal.Y = Mathf.Max(Land.Height(goal.X, -goal.Z), Terrain.Wade);
            var way = goal - v.At; way.Y = 0; float far = way.Length(); Vector3 pos; v.Lift = 0; if (far > .02f && v.Open == 0) { v.At += way * Mathf.Min(1, dt * 1.15f / far); pos = v.At with { Y = Mathf.Max(Land.Height(v.At.X, -v.At.Z), Terrain.Wade) }; } else if (start) pos = goal; else { v.Open = Mathf.Min(1, v.Open + dt / .7f); pos = Local(at, 0, -.46f * v.Open, -.42f + .5f * v.Open); }
            bool dig = start && far <= .02f; float want = far > .02f && v.Open == 0 ? Mathf.RadToDeg(Mathf.Atan2(way.X, -way.Z)) : dig ? host.Yaw + Diggers[i].Z : host.Yaw; v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-10 * dt)));
            if (!dig) { Place(v, pos, alpha, dt, false, true); return; }
            v.Shown = true; v.Last = pos; v.Pose = new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw)), pos); if (!InView(pos)) return; const float Beat = 1.35f; float q = (now + e.Id * .37f) % Beat; var a = v.Act; if (q < v.Beat && Distance < 30) Burst(Local(v.Pose, 0, .1f, .5f), new Color(.48f, .37f, .25f, 1), new Color(.52f, .42f, .3f), 6, .5f, 1.5f, .09f, false); v.Beat = q;
            a.Time = now; a.Dt = dt; a.Moving = a.Climbing = a.Working = false; a.Moved = a.Speed = 0; a.Dead = -1; a.Hurt = 0; a.Combat = true; a.Cool = Beat; a.Since = q; a.Until = Beat - q; a.Step(v.Model.Source.Rig); Draw(v);
        }
        /// <summary>Eben ausgestiegen: Wo kommt derjenige heraus?</summary>
        void Emerge(Visual v)
        {
            var e = v.E; visuals.TryGetValue(v.Host, out var host); v.Host = 0; v.Open = 0; if (host == null || host.E.Dead) return;
            if (host.E.IsShip) { var gate = host.Pose * Util.V(host.E.Kind == Kind.Ferry ? new V3(.1f * (e.Id % 3 - 1), .02f, 1.5f) : new V3(.4f * (e.Id % 2 * 2 - 1), .1f, .8f)); v.Shift = new Vector2(gate.X - e.X * Util.F, -gate.Z - e.Y * Util.F); v.Lift = .14f; v.Last = gate; return; }
            if (World.Manned(host.E.Kind) && e.Up) { v.Lift = Models.WallTop; v.Shift = Vector2.Zero; v.Last = host.Go.Position + Vector3.Up * Models.WallTop; return; }
            if (World.Manned(host.E.Kind)) { float r = host.E.Kind == Kind.Tower ? .34f : host.E.Size * .5f - .35f, hx = host.E.X * Util.F, hy = host.E.Y * Util.F, ex = e.X * Util.F, ey = e.Y * Util.F; v.Shift = new Vector2(Mathf.Clamp(ex, hx - r, hx + r) - ex, Mathf.Clamp(ey, hy - r, hy + r) - ey); v.Lift = 0; v.Last = Util.At(ex + v.Shift.X, Mathf.Max(Land.Height(ex, ey), Terrain.Wade), ey + v.Shift.Y); return; }
            if (e.Up) { v.Lift = Mathf.Min(v.Lift, Models.BridgeAt + host.Act.Rise); return; }
            bool tower = host.E.Kind == Kind.SiegeTower; var at = tower ? Local(host.Pose, (e.Id % 3 - 1) * .15f, 0, -.66f) : Local(new Transform3D(host.Go.Basis.Orthonormalized(), host.Go.Position), 0, 0, -.5f); v.Shift = new Vector2(at.X - e.X * Util.F, -at.Z - e.Y * Util.F); v.Lift = tower ? .7f : 0; v.Last = at;
        }

        // ------------------------------------------------------------ Wirkungen
        static readonly Color Earth = new Color(.52f, .42f, .3f, .85f), Haze = new Color(.66f, .6f, .5f), Lime = new Color(.8f, .77f, .7f, .9f);
        Vector3 On(float x, float y, float h) => Util.At(x, Mathf.Max(Land.Height(x, y), Terrain.Wade) + h, y);
        /// <summary>Die Fallbrücke schlägt auf der Mauer auf.</summary>
        public void Landed(int x, int y)
        {
            foreach (var u in W.Units) if (u.RampAt >= 0 && u.X == x && u.Y == y && visuals.TryGetValue(u.Id, out var v)) { float h = Models.BridgeAt + v.Act.Rise; Burst(Local(v.Pose, 0, h, .92f), Lime, Haze, 18, 1.2f, 1.2f, .5f, false); Burst(Local(v.Pose, 0, h, .92f), new Color(.45f, .34f, .22f, 1), new Color(.4f, .32f, .22f), 10, .6f, 1.9f, .07f, false); }
        }
        /// <summary>Über dem Stollenkopf rieselt die Erde.</summary>
        public void Tremor(float x, float y) { Burst(On(x, y, .06f), Earth, Haze, 12, 1.1f, .7f, .42f, false); Burst(On(x, y, .1f), new Color(.42f, .33f, .22f, 1), new Color(.45f, .36f, .25f), 7, .5f, 1.3f, .06f, false); }
        /// <summary>Der Stollen stürzt ein und reißt das Bauwerk darüber mit.</summary>
        public void CavedIn(float x, float y)
        {
            for (int i = 0; i < 5; i++) { float a = i * 1.257f, r = i == 0 ? 0 : .75f; Burst(On(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, .2f), i % 2 == 0 ? Earth : Lime, Haze, 24, 2.4f + .2f * i, 1.5f + .15f * i, 1.5f, false); }
            for (int i = 0; i < 3; i++) Burst(On(x + (i - 1) * .4f, y, .5f), new Color(.68f, .64f, .57f, 1), new Color(.6f, .55f, .48f), 16, 1.1f, 3.4f, .14f, false);
        }
    }
}

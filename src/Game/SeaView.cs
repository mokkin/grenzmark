using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>
    /// Darstellung der Seefahrt: Schiffe auf der Dünung, Leute an Deck, Kielwasser, Fischschwärme, Möwen, Feuer, Untergang und Treibgut.
    /// Alles nur fürs Auge; die Regeln stehen in World.
    /// </summary>
    sealed partial class WorldView
    {
        struct Track { public float X, Y, Fx, Fy, Born, Speed; }
        struct Ripple { public float X, Y, Born, Life, Size, Power; public bool Rough; }
        struct Adrift { public Mesh Mesh; public Vector2 At, Go; public float Yaw, Spin, Born, Stay, Size; }
        ShaderMaterial wakeMat, fishMat; ArrayMesh foam, leaper, thread; Batch school, gull; readonly Batch[] wings = new Batch[4]; readonly ArrayMesh[] flotsam = new ArrayMesh[Models.Flotsams + 1]; readonly Dictionary<int, Vector3> decks = new Dictionary<int, Vector3>(); readonly Dictionary<int, Vector2> inlets = new Dictionary<int, Vector2>();
        readonly List<Entity> shoals = new List<Entity>(); readonly List<Ripple> ripples = new List<Ripple>(); readonly List<Adrift> adrift = new List<Adrift>(); readonly List<(Node3D go, float x, float y, float born, float life)> flares = new List<(Node3D, float, float, float, float)>();
        readonly List<Vector3> foamAt = new List<Vector3>(); readonly List<Vector2> foamUv = new List<Vector2>(), foamAge = new List<Vector2>(); readonly List<Color> foamTone = new List<Color>(); readonly List<int> foamIdx = new List<int>();
        /// <summary>Wohin der Wind weht, in Grad der Karte, dieselbe Richtung wie bei den Fahnen der Häuser; Stärke der Böe 0 bis 1.</summary>
        float windTo => Sky.WindTo; float breeze => Sky.Breeze;

        void Launch()
        {
            if (!W.Nautical) return; wakeMat = Util.Shaded("wake"); fishMat = Util.Shaded("fish"); foreach (var m in new[] { wakeMat, fishMat }) { m.RenderPriority = 1; m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / W.Size); } ringMat.RenderPriority = pingMat.RenderPriority = 2;
            foam = new ArrayMesh(); AddChild(new MeshInstance3D { Mesh = foam, MaterialOverride = wakeMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-10, -10, -400), new Vector3(420, 40, 420)) });
            school = new Batch(this, Silhouette(), fishMat, true); gull = new Batch(this, Util.ToMesh(Models.GullBody()), lit); for (int i = 0; i < 4; i++) wings[i] = new Batch(this, Util.ToMesh(Models.GullWing(i % 2, i < 2 ? 1 : -1)), lit);
            leaper = Util.ToMesh(Models.Leaper()); thread = Util.ToMesh(new MeshData().Limb(new V3(0, 0, 0), new V3(0, 0, 1), .0028f, .0028f, new Rgb(0xD8D2C0), 3)); for (int i = 0; i < flotsam.Length; i++) flotsam[i] = Util.ToMesh(Models.Flotsam(i)); foreach (var e in W.Nodes) if (e.Kind.Fishy()) shoals.Add(e);
        }
        /// <summary>Höhe der Wasserfläche an einer Stelle, genau so gerechnet wie im Schatter.</summary>
        float Sea(float x, float y) => Terrain.WaterLevel + Swell.Force(Terrain.WaterLevel - Land.Height(x, y)) * Swell.Height(x, y, now);
        /// <summary>Trifft hier etwas ins Wasser (statt auf ein Schiff oder Land)?</summary>
        public bool Afloat(float x, float y) => foam != null && Wet(x, y);
        bool Wet(float x, float y) => Land.Height(x, y) < Terrain.WaterLevel - .04f;
        /// <summary>Boden oder Wasser, was höher liegt.</summary>
        float Top(float x, float y) { float h = Land.Height(x, y); return h < Terrain.WaterLevel ? Sea(x, y) : h; }
        static float Near(float deg) { deg %= 360; return deg > 180 ? deg - 360 : deg < -180 ? deg + 360 : deg; }
        static float Bearing(float dx, float dy) => Mathf.RadToDeg(Mathf.Atan2(dx, dy));

        // ------------------------------------------------------------ Schiffe
        /// <summary>Schiff auf den Wellen: stampft und rollt, legt sich in die Kurve, zieht Kielwasser. Mit offener Klappe dreht es den Bug zum Ufer.</summary>
        void Sailing(Visual v, float alpha, float dt)
        {
            var e = v.E; var a = v.Act; float x = Mathf.Lerp((float)e.PX, e.X, alpha) * Util.F, y = Mathf.Lerp((float)e.PY, e.Y, alpha) * Util.F, pace = new Vector2(e.X - e.PX, e.Y - e.PY).Length() * Util.F * 20, len = e.Def.Length * Util.F, beam = len * .4f; bool moving = e.Moving && pace > .12f, fresh = !v.Afloat;
            float want = 90 - e.Course * .3515625f, rate = 9; var push = Vector2.Zero;
            if (e.Def.Crew > 0) { Gangway(v, x, y, moving); if (v.Calls) { want = v.Bearing; rate = 1.9f; float b = Mathf.DegToRad(v.Bearing); push = new Vector2(Mathf.Sin(b), Mathf.Cos(b)) * v.Gap; } a.Bridge = Mathf.MoveToward(a.Bridge, v.Calls ? 1 : 0, dt * .95f); }
            v.Nook = fresh ? push : v.Nook.MoveToward(push, dt * .55f); x += v.Nook.X; y += v.Nook.Y;
            float was = v.Yaw; v.Yaw = fresh ? want : Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-rate * dt))); v.Swing = fresh || dt <= 0 ? 0 : Mathf.Lerp(v.Swing, Near(v.Yaw - was) / dt, 1 - Mathf.Exp(-4 * dt)); v.Churn = Mathf.Lerp(v.Churn, moving ? pace : 0, 1 - Mathf.Exp(-3 * dt));
            // Vier Punkte des Rumpfs auf der Dünung geben Höhe und Neigung, die Masse macht es träge
            float rad = Mathf.DegToRad(v.Yaw), fx = Mathf.Sin(rad), fy = Mathf.Cos(rad), l = len * .36f, w = beam * .42f, bow = Sea(x + fx * l, y + fy * l), aft = Sea(x - fx * l, y - fy * l), right = Sea(x + fy * w, y - fx * w), left = Sea(x - fy * w, y + fx * w);
            float s1 = MeshData.Hash(e.Id, 71) * 6.28f, lively = 1.5f / (.6f + len * .5f), blow = Mathf.Sin(Mathf.DegToRad(Near(windTo - v.Yaw))), sail = a.Moving || a.Combat ? 1 : .25f;
            float pitch = Mathf.Atan2(bow - aft, 2 * l) * 1.2f + .011f * lively * Mathf.Sin(now * 1.27f + s1) + .018f * Mathf.Min(1.5f, v.Churn), roll = Mathf.Atan2(right - left, 2 * w) * .75f + .02f * lively * Mathf.Sin(now * 1.03f + s1 * 2) - .045f * blow * breeze * sail + Mathf.Clamp(v.Swing / 90, -1, 1) * .13f * Mathf.Min(1.3f, v.Churn);
            float laden = e.Kind == Kind.Ferry && e.Crew != null ? .035f * e.Crew.Count / 10 : e.Kind == Kind.FishingBoat ? .014f * a.Cargo : 0, up = (bow + aft + right + left) * .25f - laden; v.Tilt = fresh ? new Vector3(pitch, roll, up) : v.Tilt.Lerp(new Vector3(pitch, roll, up), 1 - Mathf.Exp(-(3 + 7 / len) * dt)); v.Afloat = true;
            var pos = Util.At(x, v.Tilt.Z, y); v.Pose = new Transform3D(new Basis(Vector3.Up, -rad) * new Basis(Vector3.Right, v.Tilt.X) * new Basis(Vector3.Back, v.Tilt.Y), pos); float moved = new Vector2(pos.X - v.Last.X, pos.Z - v.Last.Z).Length(); v.Last = pos; if (moved > 1.5f) moved = 0;
            if (e.Hp < v.Hp) v.HurtAt = now; v.Hp = e.Hp; Log(v, x, y, fx, fy); bool see = InView(pos); Hearths(v, see); if (!see) return;
            var t = e.Target != 0 ? W.Get(e.Target) : null; a.Wind = Near(windTo - v.Yaw); a.Gust = breeze; a.Helm = Mathf.Clamp(-v.Swing / 55, -1, 1); a.Aim = t == null ? 0 : Near(Bearing(t.X * Util.F - x, t.Y * Util.F - y) - v.Yaw); if (e.Kind == Kind.FishingBoat) a.Cargo = Mathf.Min(1, e.CarryAmount / (W.Players[e.Owner].Has(Tech.Nets) ? 30f : 20f));
            Perform(v, alpha, dt, moving, moved, pace, false);
        }
        /// <summary>Wird gerade ein- oder ausgestiegen? Dann ist die Richtung zum Ufer gefragt und wie weit das Schiff noch heranrücken soll.</summary>
        void Gangway(Visual v, float x, float y, bool moving)
        {
            var e = v.E; if (moving) { v.Calls = false; return; } if (v.Afloat && (frame + e.Id) % 12 != 0) return;
            float sx = 0, sy = 0; int n = 0; foreach (var u in W.Units) if (u.Order == Order.Board && u.Target == e.Id && FMath.Dist(u.X, u.Y, e.X, e.Y) < 7000) { sx += u.X * Util.F; sy += u.Y * Util.F; n++; }
            bool calls = n > 0 || e.Order == Order.Unload && e.Working; if (calls && !v.Calls)
            {
                if (n > 0) { sx /= n; sy /= n; } else { sx = e.DestX * Util.F; sy = e.DestY * Util.F; } float toward = Mathf.Atan2(sx - x, sy - y), best = 99, reach = e.Def.Length * Util.F * .5f + (e.Kind == Kind.Ferry ? .42f : .06f);
                for (int i = 0; i < 32; i++) { float b = i * Mathf.Tau / 32, dx = Mathf.Sin(b), dy = Mathf.Cos(b); for (float r = .8f; r < 3.4f; r += .1f) if (Land.Height(x + dx * r, y + dy * r) > -.12f) { float score = r + 1.1f * (1 - Mathf.Cos(b - toward)); if (score < best) { best = score; v.Bearing = Mathf.RadToDeg(b); v.Gap = Mathf.Clamp(r - reach, -.3f, .9f); } break; } }
                if (best > 90) return;
            }
            v.Calls = calls;
        }
        /// <summary>Rauch von Kessel und Pechpfanne, Feuer an Deck schwer beschädigter Schiffe.</summary>
        void Hearths(Visual v, bool see)
        {
            var e = v.E; bool burn = see && e.Hp * 2 < e.MaxHp, fume = see && (e.Kind == Kind.Dromon || e.Kind == Kind.FireShip); if (!burn && !fume) { if (v.Deck != null) v.Deck.Visible = false; return; }
            if (v.Deck == null) { v.Deck = new Node3D(); AddChild(v.Deck); } v.Deck.Visible = true; v.Deck.Transform = v.Pose; var src = v.Model.Source;
            if (fume && v.Smoke == null && src.Smoke.Count > 0) v.Smoke = Particles(v.Deck, Util.V(src.Smoke[0]), new Color(.26f, .24f, .22f, .42f), new Color(.45f, .44f, .43f), 10, 2.2f, .5f, .34f, false);
            if (burn && v.Fire == null) { var at = Util.V(new V3(.06f, .3f, -.15f * e.Def.Length * Util.F)); v.Deck.AddChild(v.Fire = Blazes.Pyre(at, .30f, .60f, 8, e.Id, lit)); v.Soot = Particles(v.Deck, at + Vector3.Up * .4f, new Color(.13f, .12f, .12f, .72f), new Color(.3f, .29f, .28f), 20, 3.2f, .8f, .95f, false); }
            if (fume && v.Blaze == null && src.Flames.Count > 0) v.Deck.AddChild(v.Blaze = Blazes.Node(src.Flames, lit)); if (v.Smoke != null) v.Smoke.Visible = fume; if (v.Blaze != null) v.Blaze.Visible = fume; if (v.Fire != null) v.Fire.Visible = v.Soot.Visible = burn;
        }

        // ------------------------------------------------------------ Leute an Bord
        /// <summary>Fahrgäste gehen über Klappe oder Bordwand auf ihren Platz an Deck und fahren dort mit.</summary>
        void Stow(Visual v, Visual ship, float alpha, float dt)
        {
            var e = v.E; bool barge = ship.E.Kind == Kind.Ferry, great = ship.E.Kind == Kind.Drekkar; var room = barge ? Models.BargeRoom : great ? Models.DrekkarRoom : Models.DragonRoom; int i = ship.E.Crew.IndexOf(e); if (i < 0 || !ship.Afloat) return; var place = Util.V(room[i % room.Length]);
            if (v.Open >= 1 && v.Berth == Vector3.Zero) { v.Berth = place; v.Size = Models.Aboard; v.Yaw = ship.Yaw; } else if (v.Open == 0) { v.Berth = ship.Pose.AffineInverse() * v.Last; v.Open = .01f; }
            var goal = v.Open >= .5f ? place : barge ? Util.V(new V3(.12f * (e.Id % 3 - 1), .1f, 1.28f)) : Util.V(new V3((v.Berth.X >= 0 ? 1 : -1) * (great ? .5f : .42f), .27f, Mathf.Clamp(-v.Berth.Z, -.5f, .6f)));
            var way = goal - v.Berth; float left = way.Length(), step = Mathf.Min(left, dt * 1.35f); bool walks = left > .015f; if (left <= step + .001f) { v.Berth = goal; if (v.Open < 1) v.Open = v.Open < .5f ? .5f : 1; } else v.Berth += way * (step / left);
            v.Size = Mathf.MoveToward(v.Size, Models.Aboard, dt * .75f); var t = e.Target != 0 ? W.Get(e.Target) : null; float look = MeshData.Hash(e.Id, 33) - .5f, want = walks ? ship.Yaw + Bearing(way.X, -way.Z) : t != null && !t.Dead ? Bearing(t.X - e.X, t.Y - e.Y) : ship.Yaw + look * 90 + 14 * Mathf.Sin(now * .19f + look * 9);
            v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-8 * dt))); var pos = ship.Pose * v.Berth; v.Pose = new Transform3D(ship.Pose.Basis * new Basis(Vector3.Up, -Mathf.DegToRad(v.Yaw - ship.Yaw)) * Basis.FromScale(Vector3.One * v.Size), pos); v.Last = pos; v.Lift = .2f; v.Shown = true; v.Adrift = true;
            if (e.Hp < v.Hp) v.HurtAt = now; v.Hp = e.Hp; if (InView(pos)) Perform(v, alpha, dt, walks, walks ? step / v.Size : 0, walks ? 1.35f / v.Size : 0, false);
        }
        /// <summary>Wer mit dem Schiff untergeht, treibt noch kurz und versinkt.</summary>
        bool Drown(Visual v, float t, float dt)
        {
            if (t > 3.4f) return true; float side = v.E.Id % 2 == 0 ? 1 : -1, x = v.Last.X, y = -v.Last.Z; if (t < 1.1f) { x += side * .55f * dt; y += .4f * (MeshData.Hash(v.E.Id, 5) - .5f) * dt; } float h = Mathf.Max(v.Last.Y + (1.1f - 3.2f * t) * dt, Sea(x, y) - .16f - .3f * Mathf.Max(0, t - 2)); if (v.Beat == 0 && h <= Sea(x, y) - .1f) { v.Beat = 1; Splash(x, y, .4f); }
            v.Last = Util.At(x, h, y); v.Pose.Origin = v.Last; if (InView(v.Last)) { v.Act.Dead = t; v.Act.Time = now; v.Act.Dt = dt; v.Act.Step(v.Model.Source.Rig); Draw(v); } return false;
        }

        // ------------------------------------------------------------ Untergang und Treibgut
        /// <summary>Das Schiff legt sich auf die Seite, ein Ende taucht zuerst weg; Blasen und Trümmer bleiben zurück.</summary>
        void Sinking(Visual v, float t, float dt)
        {
            var e = v.E; float len = e.Def.Length * Util.F; if (v.Beat == 0) { v.Beat = 1; v.Rest = v.Pose; } float x = v.Rest.Origin.X, y = -v.Rest.Origin.Z; bool blown = e.Kind == Kind.FireShip;
            if (v.Beat == 1 && t > (blown ? .05f : 1.3f)) { v.Beat = 2; Wreck(x, y, len * .5f, v.Yaw, blown ? 9 : 5 + (int)(len * 3), e.Id, false); if (!blown && v.Fire != null) { v.Fire.Visible = false; v.Soot.Emitting = false; } }
            if (blown && t > .12f) { if (v.Deck != null) v.Deck.Visible = false; return; } if (!InView(v.Rest.Origin)) return;
            float side = e.Id % 2 == 0 ? 1 : -1, nose = MeshData.Hash(e.Id, 12) < .5f ? 1 : -1, roll = side * (.3f * Ease(t / 2.4f) + .42f * Ease((t - 1.8f) / 4)), pitch = nose * (.12f * Ease(t / 2.6f) + .55f * Ease((t - 2) / 4.4f)), k = Util.Clamp01((t - 1.4f) / 8), down = .1f * Ease(t / 2) + 3.3f * k * k * (.4f + .6f * k);
            v.Pose = new Transform3D(v.Rest.Basis * new Basis(Vector3.Right, pitch) * new Basis(Vector3.Back, roll), Util.At(x, v.Rest.Origin.Y - down + (Sea(x, y) - Terrain.WaterLevel) * .6f, y)); if (v.Deck != null) { v.Deck.Transform = v.Pose; if (t > 2.6f) { foreach (var p in new[] { v.Smoke, v.Soot }) if (p != null) p.Emitting = false; if (v.Fire != null) v.Fire.Visible = false; } }
            if (t > .6f && t < 10) Ring(x, y, .2f + .8f * Mathf.Max(0, t - 5) / 5, len * (.5f + .3f * Ease(t / 5)), .95f * Ease((t - .6f) / 1.5f), true); v.Act.Dead = t; v.Act.Time = now; v.Act.Dt = dt; v.Act.Step(v.Model.Source.Rig); Draw(v);
        }
        /// <summary>Streut Trümmer aufs Wasser: um einen Ort herum, entlang einer Richtung.</summary>
        void Wreck(float x, float y, float wide, float yaw, int count, int seed, bool piles)
        {
            float rad = Mathf.DegToRad(yaw), fx = Mathf.Sin(rad), fy = Mathf.Cos(rad); float H(int i, int j) => MeshData.Hash(seed * 31 + i, j);
            for (int i = 0; i < count; i++)
            {
                float a = (H(i, 1) - .5f) * 2 * wide, b = (H(i, 2) - .5f) * (piles ? 2 * wide : wide * .8f), px = x + fx * a + fy * b, py = y + fy * a - fx * b; if (!Wet(px, py)) continue; if (adrift.Count >= 120) adrift.RemoveAt(0); var go = new Vector2(px - x, py - y) * .35f + new Vector2(Mathf.Sin(Mathf.DegToRad(windTo)), Mathf.Cos(Mathf.DegToRad(windTo))) * .05f;
                adrift.Add(new Adrift { Mesh = flotsam[(int)(H(i, 3) * 97) % (piles ? Models.Flotsams : Models.Flotsams - 1)], At = new Vector2(px, py), Go = go, Yaw = H(i, 4) * 6.28f, Spin = (H(i, 5) - .5f) * .5f, Born = now + H(i, 6) * 1.2f, Stay = 24 + 16 * H(i, 7), Size = .8f + .45f * H(i, 8) });
            }
        }
        void Flotsam()
        {
            for (int i = adrift.Count - 1; i >= 0; i--)
            {
                var d = adrift[i]; float t = now - d.Born; if (t < 0) continue; if (t > d.Stay + 4) { adrift.RemoveAt(i); continue; } float far = 2.2f * (1 - Mathf.Exp(-t / 2.2f)) + .02f * t; var p = d.At + d.Go * far; if (!Wet(p.X, p.Y)) { d.Go = Vector2.Zero; d.At = p; adrift[i] = d; }
                if (!InView(Util.At(p.X, 0, p.Y))) continue; float h = Sea(p.X, p.Y) - .3f * (1 - Ease(t / .9f)) - .45f * Ease((t - d.Stay) / 4), w = .06f + .05f * Mathf.Exp(-t * .4f); Put(d.Mesh, new Transform3D(new Basis(Vector3.Up, d.Yaw + d.Spin * far) * new Basis(Vector3.Right, w * Mathf.Sin(now * 1.6f + d.Yaw * 3)) * new Basis(Vector3.Back, w * Mathf.Sin(now * 1.25f + d.Yaw * 5)) * Basis.FromScale(Vector3.One * d.Size), Util.At(p.X, h, p.Y)));
            }
            for (int i = flares.Count - 1; i >= 0; i--) { var (go, x, y, born, life) = flares[i]; float t = now - born; if (t > life + 1.6f) { go.QueueFree(); flares.RemoveAt(i); continue; } go.Position = Util.At(x, Top(x, y) + .03f, y); foreach (var c in go.GetChildren()) if (c is CpuParticles3D soot) soot.Emitting = t <= life; else if (c is Node3D fire) { float k = Mathf.SmoothStep(0, 1, Mathf.Min(t * 3, (life + .8f - t) * 1.25f)); fire.Visible = k > .02f; fire.Scale = Vector3.One * Mathf.Max(.02f, k); } }
        }

        // ------------------------------------------------------------ Schaum: Kielwasser, Ringe, aufgewühlte Stellen
        const float WakeLife = 5.5f;
        void Log(Visual v, float x, float y, float fx, float fy)
        {
            var l = v.Wake ??= new List<Track>(); while (l.Count > 0 && now - l[0].Born > WakeLife) l.RemoveAt(0); if (v.Churn < .25f) return;
            if (l.Count > 0) { float dx = x - l[^1].X, dy = y - l[^1].Y, d = dx * dx + dy * dy; if (d < .07f) return; if (d > 4) l.Clear(); } l.Add(new Track { X = x, Y = y, Fx = fx, Fy = fy, Born = now, Speed = v.Churn });
        }
        void Speck(float x, float y, float u, float w, float age, float kind, float power, float size = 0) { foamAt.Add(Util.At(x, Terrain.WaterLevel + .016f, y)); foamUv.Add(new Vector2(u, w)); foamAge.Add(new Vector2(Swell.Force(Terrain.WaterLevel - Land.Height(x, y)), age)); foamTone.Add(new Color(kind, size / 8, 0, power)); }
        void Wake(Visual v)
        {
            var l = v.Wake; if (l == null || l.Count == 0 || !InView(v.Last)) return; float len = v.E.Def.Length * Util.F, beam = len * .4f; int rows = 0;
            void Row(float x, float y, float fx, float fy, float age, float speed)
            {
                float half = .03f + beam * .5f * Mathf.Min(1, age * speed / (len * .42f)) + .62f * speed * (1 - Mathf.Exp(-age / 3.2f)); int o = foamAt.Count; for (int i = 0; i < 5; i++) { float u = i * .5f - 1; Speck(x + fy * half * u, y - fx * half * u, u, 0, Util.Clamp01(age / WakeLife), 0, Mathf.Min(1, speed * .85f)); }
                if (rows++ > 0) for (int i = 0; i < 4; i++) { int a = o - 5 + i, b = a + 1, c = o + i, d = c + 1; foamIdx.Add(a); foamIdx.Add(c); foamIdx.Add(b); foamIdx.Add(b); foamIdx.Add(c); foamIdx.Add(d); }
            }
            float s = Mathf.Max(.25f, v.Churn); if (v.Afloat && !v.E.Dead && now - l[^1].Born < 1.2f) { float x = v.Pose.Origin.X, y = -v.Pose.Origin.Z, r = Mathf.DegToRad(v.Yaw), fx = Mathf.Sin(r), fy = Mathf.Cos(r); foreach (float k in new[] { .47f, .3f, .12f }) Row(x + fx * len * k, y + fy * len * k, fx, fy, (.47f - k) * len / s, v.Churn); }
            for (int i = l.Count - 1; i >= 0; i--) { var t = l[i]; Row(t.X, t.Y, t.Fx, t.Fy, now - t.Born + .47f * len / Mathf.Max(.5f, t.Speed), t.Speed); }
        }
        void Ring(float x, float y, float age, float size, float power, bool rough = false)
        {
            if (age >= 1 || power <= 0) return; int o = foamAt.Count; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) Speck(x + i * size, y + j * size, i, j, age, rough ? 1 : .5f, power, size); for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int a = o + j * 3 + i, b = a + 1, c = a + 3, d = c + 1; foamIdx.Add(a); foamIdx.Add(c); foamIdx.Add(b); foamIdx.Add(b); foamIdx.Add(c); foamIdx.Add(d); }
        }
        void Ripples(float x, float y, float size, float life, float power, bool rough = false, float later = 0) { if (ripples.Count > 80) ripples.RemoveAt(0); ripples.Add(new Ripple { X = x, Y = y, Born = now + later, Life = life, Size = size, Power = power, Rough = rough }); }
        void Foam()
        {
            foreach (var v in visuals.Values) if (v.Wake != null && v.Shown) Wake(v); foreach (var v in dying) if (v.Wake != null) Wake(v);
            for (int i = ripples.Count - 1; i >= 0; i--) { var r = ripples[i]; float t = (now - r.Born) / r.Life; if (t >= 1) { ripples.RemoveAt(i); continue; } if (t >= 0 && InView(Util.At(r.X, 0, r.Y))) Ring(r.X, r.Y, t, r.Size, r.Power, r.Rough); }
            foam.ClearSurfaces(); if (foamIdx.Count == 0) { foamAt.Clear(); foamUv.Clear(); foamAge.Clear(); foamTone.Clear(); return; } var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = foamAt.ToArray(); a[(int)Mesh.ArrayType.TexUV] = foamUv.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = foamAge.ToArray(); a[(int)Mesh.ArrayType.Color] = foamTone.ToArray(); a[(int)Mesh.ArrayType.Index] = foamIdx.ToArray();
            foam.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); foamAt.Clear(); foamUv.Clear(); foamAge.Clear(); foamTone.Clear(); foamIdx.Clear();
        }

        // ------------------------------------------------------------ Fische und Möwen
        /// <summary>Umriss eines Fischs von oben, Maul nach vorn; UV: x vom Maul zum Schwanz, y quer (−1 bis 1).</summary>
        static ArrayMesh Silhouette()
        {
            var at = new[] { (0f, .0f), (.08f, .075f), (.22f, .125f), (.4f, .13f), (.58f, .095f), (.74f, .045f), (.84f, .03f), (1f, .135f) }; var v = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
            for (int i = 0; i < at.Length; i++) { var (k, w) = at[i]; foreach (int s in new[] { -1, 0, 1 }) { v.Add(new Vector3(s * w, 0, k - .45f - (i == at.Length - 1 && s == 0 ? .07f : 0))); uv.Add(new Vector2(k, s)); } if (i == 0) continue; int o = i * 3 - 3; for (int q = 0; q < 2; q++) { idx.Add(o + q); idx.Add(o + q + 3); idx.Add(o + q + 1); idx.Add(o + q + 1); idx.Add(o + q + 3); idx.Add(o + q + 4); } }
            var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); a[(int)Mesh.ArrayType.Index] = idx.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
        }
        /// <summary>Ein kreisender Schwarm; je mehr noch da ist, desto dichter.</summary>
        void Swarm(float x, float y, int seed, int count, float wide, float size, float dark)
        {
            float turn = seed % 2 == 0 ? 1 : -1; x += .16f * Mathf.Sin(now * .11f + seed); y += .16f * Mathf.Cos(now * .09f + seed * 2); for (int i = 0; i < count; i++)
            {
                float h = MeshData.Hash(seed, i), q = MeshData.Hash(seed + 5, i), a = seed + h * 6.283f + turn * now * (.34f + .22f * q), r = wide * (.22f + .78f * Mathf.Sqrt(q)) * (1 + .16f * Mathf.Sin(now * .7f + h * 20)), px = x + Mathf.Cos(a) * r, py = y + Mathf.Sin(a) * r * .82f, yaw = Mathf.Atan2(-Mathf.Sin(a) * turn, Mathf.Cos(a) * .82f * turn) + .22f * Mathf.Sin(now * 1.3f + h * 9);
                if (!Wet(px, py)) continue; float s = size * (.75f + .5f * MeshData.Hash(seed + 9, i)); school.Add(new Transform3D(new Basis(Vector3.Up, -yaw) * Basis.FromScale(Vector3.One * s), Util.At(px, Sea(px, py) + .012f, py)), (int)(h * 60), new Color(dark, q, 0));
            }
        }
        /// <summary>Ab und zu schnellt ein Fisch silbern aus dem Wasser.</summary>
        void Leap(float x, float y, int seed, float wide, float every)
        {
            float slot = (now + seed * 1.71f) / every; int n = Mathf.FloorToInt(slot); float t = (slot - n) * every - .2f; if (t < 0 || t > 2 || MeshData.Hash(seed, n) > .62f) return; float a = MeshData.Hash(seed + 1, n) * 6.283f, r = wide * MeshData.Hash(seed + 2, n), dir = MeshData.Hash(seed + 3, n) * 6.283f, x0 = x + Mathf.Cos(a) * r, y0 = y + Mathf.Sin(a) * r, x1 = x0 + Mathf.Sin(dir) * .42f, y1 = y0 + Mathf.Cos(dir) * .42f; const float Air = .62f; if (!Wet(x0, y0) || !Wet(x1, y1)) return;
            if (t < 1.1f) Ring(x0, y0, t / 1.1f, .34f, .8f); if (t > Air && t < Air + 1.2f) Ring(x1, y1, (t - Air) / 1.2f, .4f, .9f); if (t >= Air) return; float k = t / Air, h = .3f * 4 * k * (1 - k); Put(leaper, new Transform3D(new Basis(Vector3.Up, -dir) * new Basis(Vector3.Right, Mathf.Atan2(1.2f * (1 - 2 * k), .42f)) * new Basis(Vector3.Back, 1.1f * k), Util.At(Mathf.Lerp(x0, x1, k), Terrain.WaterLevel + h, Mathf.Lerp(y0, y1, k))));
        }
        void Flock(float x, float y, int seed, int count, float high, float wide)
        {
            for (int i = 0; i < count; i++)
            {
                float h1 = MeshData.Hash(seed, i), h2 = MeshData.Hash(seed + 7, i), s = h1 * 40 + i * 2.1f, turn = (seed + i) % 2 == 0 ? 1 : -1, a = s + turn * now * (.4f + .16f * h2), r = wide * (.55f + .5f * h2) + .25f * Mathf.Sin(now * .23f + s), px = x + Mathf.Cos(a) * r, py = y + Mathf.Sin(a) * r * .85f, h = high * (.8f + .4f * h1) + .2f * Mathf.Sin(now * .5f + s);
                float slot = (now + s * 3) / 12; int n = Mathf.FloorToInt(slot); float u = (slot - n) * 12; bool dive = MeshData.Hash(seed + i, n) < .45f && u < 2.6f; if (dive) { float k = Mathf.Sin(Mathf.Pi * u / 2.6f); h = Mathf.Lerp(h, Terrain.WaterLevel + .12f, k * k); if (u > 1.25f && u < 2.1f && Wet(px, py)) Ring(px, py, (u - 1.25f) / .85f, .24f, .5f); }
                float yaw = Mathf.Atan2(-Mathf.Sin(a) * turn, Mathf.Cos(a) * .85f * turn), flap = Mathf.SmoothStep(0, 1, Util.Clamp01((dive ? 1 : Mathf.Sin(now * .37f + s * 2)) * 4)), beat = Mathf.Lerp(.2f + .04f * Mathf.Sin(now * 1.7f + s), .1f + .5f * Mathf.Sin(now * 8.5f + s), flap), tip = Mathf.Lerp(-.3f, -.18f + .55f * Mathf.Sin(now * 8.5f + s - .9f), flap); var body = new Transform3D(new Basis(Vector3.Up, -yaw) * new Basis(Vector3.Back, turn * .38f) * Basis.FromScale(Vector3.One * 1.15f), Util.At(px, h, py));
                gull.Add(body); for (int q = 0; q < 2; q++) { float side = q == 0 ? 1 : -1; var arm = body * new Transform3D(new Basis(Vector3.Back, beat * side), new Vector3(.016f * side, .012f, 0)); wings[q * 2].Add(arm); wings[q * 2 + 1].Add(arm * new Transform3D(new Basis(Vector3.Back, tip * side), new Vector3(.115f * side, 0, 0))); }
            }
        }
        /// <summary>Ist das Feld schon entdeckt und im Bild?</summary>
        bool Spot(float x, float y) => InView(Util.At(x, 0, y)) && Vision.Explored((int)x, (int)y);
        void Wildlife()
        {
            bool day = Sky.Night < .6f && Distance < 44;
            for (int i = shoals.Count - 1; i >= 0; i--)
            {
                var e = shoals[i]; if (e.Dead) { shoals.RemoveAt(i); continue; } float x = e.X * Util.F, y = e.Y * Util.F; if (!Spot(x, y)) continue; bool deep = e.Kind == Kind.Shoal; float full = Util.Clamp01(e.Amount / (deep ? 350f : 200f)); if (!deep) { if (!inlets.TryGetValue(e.Id, out var to)) { float low = Land.Height(x, y); for (int k = 0; k < 8; k++) { var q = new Vector2(Mathf.Cos(k * .7854f), Mathf.Sin(k * .7854f)) * .42f; float h = Land.Height(x + q.X * 1.4f, y + q.Y * 1.4f); if (h < low) { low = h; to = q; } } inlets[e.Id] = to; } x += to.X; y += to.Y; }
                if (deep) Swarm(x, y, e.Id % 9973, 5 + (int)(15 * full), 1.0f, .36f, .62f); else Swarm(x, y, e.Id % 9973, 4 + (int)(8 * full), .52f, .25f, .6f); if (Distance < 40) Leap(x, y, e.Id % 9973, deep ? .7f : .35f, deep ? 3.4f : 5.2f); if (day && deep && e.Id % 3 == 0 && Vision.Visible(e.X, e.Y)) Flock(x, y, e.Id % 9973, 2, 1.7f, 1.3f);
            }
            if (Distance < 46) foreach (var r in scape.Skerries) if (InView(Util.At(r.X, 0, r.Y))) { float wash = Mathf.Sin(now * .9f + r.X * 1.7f + r.Y); Ring(r.X + .04f * wash, r.Y, .18f + .1f * wash, r.Z * (1.5f + .16f * wash), .85f, true); }
            foreach (var b in W.Buildings)
            {
                if (b.Kind != Kind.Harbor && b.Kind != Kind.Weir || !b.Built || !visuals.TryGetValue(b.Id, out var v) || !v.Seen || v.Go == null || !InView(v.Go.Position)) continue;
                if (b.Kind == Kind.Weir) { var c = v.Go.Transform * new Vector3(0, 0, .46f); Swarm(c.X, -c.Z, b.Id, 5, .24f, .17f, .7f); Leap(c.X, -c.Z, b.Id, .1f, 6.5f); } else if (day && Shown(b)) { var c = v.Go.Transform * new Vector3(0, 0, -1.2f); Flock(c.X, -c.Z, b.Id, 3, 2.3f, 1.9f); }
            }
            if (day) foreach (var u in W.Units) if (u.Kind == Kind.FishingBoat && u.Working && Vision.Visible(u.X, u.Y) && InView(Util.At(u.X * Util.F, 0, u.Y * Util.F))) Flock(u.X * Util.F, u.Y * Util.F, u.Id, 2, 1.55f, .9f);
        }
        /// <summary>Uferfischer: Schnur von der Rutenspitze zum Schwimmer; beim Anschlag hängt ein Fisch daran.</summary>
        void Angling(Visual v)
        {
            if (Distance > 32 || v.Act.HideTool) return; var tip = v.Pose * Util.V(v.Act.Skin[Bones.HandR].At(Models.RodTip)); float k = v.Act.Beat, up = Ease(k / .04f) * (1 - Ease((k - .24f) / .07f)); var f = v.Pose * new Vector3(.03f, 0, -1.42f); float x = f.X + .05f * Mathf.Sin(now * .4f + v.E.Id), y = -f.Z; if (!Wet(x, y)) { f = v.Pose * new Vector3(0, 0, -1.05f); x = f.X; y = -f.Z; }
            var end = Util.At(x, Sea(x, y) + .012f + .012f * Mathf.Sin(now * 2.3f), y).Lerp(tip + new Vector3(.05f * Mathf.Sin(now * 5), -.52f, .05f * Mathf.Cos(now * 4)), up); var dir = end - tip; float len = dir.Length(); if (len < .01f) return; Put(thread, new Transform3D(Basis.LookingAt(dir / len, Mathf.Abs(dir.Y / len) > .98f ? Vector3.Right : Vector3.Up).ScaledLocal(new Vector3(1, 1, len)), tip));
            if (up > .3f && k < .3f) Put(leaper, new Transform3D(new Basis(Vector3.Up, now * 2.2f) * new Basis(Vector3.Right, -1.45f + .25f * Mathf.Sin(now * 21)) * Basis.FromScale(Vector3.One * .8f), end)); else { Ring(x, y, (now * .55f + v.E.Id * .3f) % 1, .16f, .45f); Put(flotsam[Models.Bobber], new Transform3D(Basis.Identity, end)); } if (k < .16f) Ring(x, y, k / .16f, .34f, .9f);
        }

        // ------------------------------------------------------------ Hafen
        /// <summary>Zimmerleute an der Helling, solange ein Schiff gebaut wird. Liefert dessen Bauanteil.</summary>
        float Yard(Visual v, float dt)
        {
            var e = v.E; if (e.Queue == null || e.Queue.Count == 0 || !e.Queue[0].Kind.Mobile() || !Shown(e)) return 0; float done = 1 - e.Queue[0].Left / (float)Mathf.Max(1, e.Queue[0].Total); if (Distance > 36) return done;
            if (v.Party == null) { v.Party = new Guest[Models.Shipwrights.Length]; for (int i = 0; i < v.Party.Length; i++) v.Party[i] = new Guest { Model = ModelCache.Get(Kind.Settler, e.Owner, W.Players[e.Owner].Faction, e.Id + i), Act = new Act { Kind = Kind.Settler, Seed = e.Id * 7 + i, Job = Models.Job.Hammer, Working = true } }; }
            for (int i = 0; i < v.Party.Length; i++) { var g = v.Party[i]; var (x, y, z, yaw) = Models.Shipwrights[i]; var a = g.Act; a.Time = now; a.Dt = dt; a.Beat = (now * (1.05f + .08f * i) + i * .37f) % 1; a.Step(g.Model.Source.Rig); crowd.Draw(g.Model, new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw + yaw)), v.Go.Transform * Util.V(new V3(x, y, z))), a, Distance > 21); }
            return done;
        }

        /// <summary>Von wo an Bord ein Geschoss abgeht: Kastelle der Kogge, Rohr der Donnerkogge, Hand der Ruderer, Platz der Fahrgäste.</summary>
        bool Aloft(Projectile p, out Vector3 at)
        {
            if (FromKeep(p, out at)) return true; at = default; Visual best = null; float bd = .9f; foreach (var v in visuals.Values) if (v.E.Owner == p.Owner && v.Shown && (v.E.IsShip ? v.E.Kind == p.Source || v.E.Crew != null : false)) { float d = new Vector2(v.E.X - p.X0, v.E.Y - p.Y0).Length() * Util.F; if (d < bd) { bd = d; best = v; } } if (best == null) return false;
            if (best.E.Kind == p.Source) { int n = p.Id % 4; var o = p.Source == Kind.Cog ? new V3(.16f - .1f * n, 1.12f, n % 2 == 0 ? .92f : -.86f) : p.Source == Kind.ThunderCog ? new V3(0, 1.1f, 1.7f) : p.Source == Kind.Drekkar ? new V3(.2f - .2f * (p.Id % 3), .66f, .98f - .42f * (p.Id % 3)) : new V3(.16f - .11f * n, .62f, .55f - .3f * n); at = best.Pose * (p.Source == Kind.ThunderCog ? Util.V(best.Act.Skin[Spars.Gun].At(o)) : Util.V(o)); return true; }
            foreach (var u in best.E.Crew) if (u.Kind == p.Source && visuals.TryGetValue(u.Id, out var g) && g.Berth != Vector3.Zero) { at = best.Pose * (g.Berth + Vector3.Up * .34f); if (W.Tick - u.LastAttackTick < 3) return true; } return at != Vector3.Zero;
        }

        // ------------------------------------------------------------ Wirkungen auf dem Wasser
        static readonly Color Spray = new Color(.86f, .92f, .94f, .9f), Mist = new Color(.8f, .87f, .9f);
        /// <summary>Etwas schlägt ins Wasser.</summary>
        public void Splash(float x, float y, float size)
        {
            if (foam == null || !Spot(x, y)) return; var at = Util.At(x, Sea(x, y) + .04f, y); Jet(at, Vector3.Up, 16 + 10 * size, Spray, Mist, (int)(14 + 26 * size), .55f + .4f * size, 1.7f + 2.4f * size, .07f + .05f * size, 6.5f); if (size > .7f) Jet(at, Vector3.Up, 7, new Color(.85f, .91f, .93f, .55f), Mist, 12, .9f, 3.1f * size, .3f, 5); Ripples(x, y, .5f + 1.1f * size, 1.6f + size, .9f); Ripples(x, y, .3f + .5f * size, 1.2f, .8f, true);
        }
        /// <summary>Feuer, das eine Weile brennt: auf dem Wasser, an Trümmern.</summary>
        void Burn(float x, float y, float size, float life)
        {
            if (flares.Count > 12) return; var go = new Node3D { Position = Util.At(x, Top(x, y) + .03f, y) }; AddChild(go); go.AddChild(Blazes.Pyre(Vector3.Zero, .34f * size, .46f * size + .12f, 6, (int)(x * 37 + y * 53) & 1023, lit)); var s = Particles(go, Vector3.Up * .4f, new Color(.12f, .11f, .11f, .5f), new Color(.3f, .29f, .28f), 9, 2.4f, .8f, .7f * size, false); s.Preprocess = 0; flares.Add((go, x, y, now, life));
        }
        /// <summary>Griechisches Feuer: ein Strahl aus dem Bugrohr, das Wasser brennt noch nach.</summary>
        public void Flame(int tx, int ty, int player)
        {
            Visual from = null; foreach (var v in visuals.Values) if (v.E.Kind == Kind.Dromon && v.E.Owner == player && v.Shown && W.Tick - v.E.LastAttackTick < 4 && W.Get(v.E.Target) is Entity t && t.X == tx && t.Y == ty) from = v; if (from == null || !InView(from.Last)) return;
            var nozzle = from.Pose * Util.V(from.Act.Skin[Spars.Gun].At(from.Model.Source.Fire[0])); float x = tx * Util.F, y = ty * Util.F; var way = Util.At(x, Top(x, y) + .3f, y) - nozzle; float far = Mathf.Max(.6f, way.Length()); way /= far; const float Life = .52f;
            void Spout(Color a, Color b, int n, float life, float speed, float size, float spread, bool add) { if (bursts > 40) return; bursts++; var p = Particles(this, nozzle, a, b, n, life, speed, size, add, true); p.Direction = way; p.Spread = spread; p.Explosiveness = 0; p.Gravity = Vector3.Up * .8f; p.EmissionSphereRadius = .03f; var grow = new Curve(); grow.AddPoint(new Vector2(0, .22f)); grow.AddPoint(new Vector2(1, 1)); p.ScaleAmountCurve = grow; GetTree().CreateTimer(life * 2.2f).Timeout += () => { bursts--; if (IsInstanceValid(p)) p.QueueFree(); }; }
            Spout(new Color(1, .9f, .55f, .95f), new Color(1, .34f, .06f), 54, Life, far / Life, .52f, 7, true); Spout(new Color(1, .62f, .2f, .9f), new Color(.85f, .14f, .03f), 34, Life * 1.25f, far / Life * .85f, .72f, 11, true); Spout(new Color(.16f, .14f, .13f, .35f), new Color(.3f, .29f, .28f), 14, 1.4f, far / Life * .5f, .8f, 12, false);
            float side = MeshData.Hash(W.Tick, 3) - .5f; if (W.Tick % 2 == 0 || flares.Count < 5) Burn(x + side * .9f, y + (MeshData.Hash(W.Tick, 4) - .5f) * .9f, .75f, 1.6f + 1.4f * MeshData.Hash(W.Tick, 5)); if (Wet(x, y)) Ripples(x, y, .8f, 1.3f, .5f, true);
        }
        /// <summary>Ein Brander fliegt auf.</summary>
        public void Exploded(float x, float y)
        {
            var at = Util.At(x, Top(x, y) + .25f, y); Burst(at, new Color(1, .95f, .75f, 1), new Color(1, .5f, .12f), 14, .28f, 2.2f, 2.6f, true); for (int i = 0; i < 5; i++) { float a = i * 1.257f, r = i == 0 ? 0 : .55f; Jet2(at + new Vector3(Mathf.Cos(a) * r, .1f, Mathf.Sin(a) * r)); }
            void Jet2(Vector3 o) { if (bursts > 36) return; bursts++; var p = Particles(this, o, new Color(1, .74f, .28f, .95f), new Color(.8f, .14f, .03f), 20, 1.1f, 2.3f, 1.25f, true, true); p.Gravity = Vector3.Up * .9f; p.Spread = 65; GetTree().CreateTimer(1.8f).Timeout += () => { bursts--; if (IsInstanceValid(p)) p.QueueFree(); }; }
            Jet(at, Vector3.Up, 48, new Color(.1f, .09f, .09f, .9f), new Color(.26f, .25f, .24f), 46, 3.6f, 2.5f, 2.1f, -.35f); Jet(at, Vector3.Up, 62, new Color(1, .8f, .4f, 1), new Color(1, .3f, .06f), 44, 1.3f, 5.6f, .11f, 6.5f); Jet(at, Vector3.Up, 55, new Color(.24f, .17f, .11f, 1), new Color(.2f, .15f, .1f), 34, 1.5f, 5f, .13f, 7);
            if (Wet(x, y)) { Ripples(x, y, 3.2f, 2.4f, 1); Ripples(x, y, 2.1f, 2.8f, .9f, false, .25f); Ripples(x, y, 1.6f, 4, 1, true); } for (int i = 0; i < 5; i++) { float a = i * 1.257f + x, r = .35f + .8f * MeshData.Hash(i, (int)(y * 9)); Burn(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, .95f, 3.2f + 2.5f * MeshData.Hash(i, 8)); }
            var glow = new OmniLight3D { Position = at + Vector3.Up * 1.1f, LightColor = new Color(1, .62f, .28f), LightEnergy = 7, OmniRange = 9 }; AddChild(glow); var fade = CreateTween(); fade.TweenProperty(glow, "light_energy", 0f, .9f); fade.TweenCallback(Callable.From(glow.QueueFree));
        }
        public void Caught(float x, float y, bool boat) { if (foam == null || Distance > 34 || !Spot(x, y)) return; if (boat) { Ripples(x, y, .7f, 1.5f, .6f); Jet(Util.At(x, Sea(x, y) + .15f, y), Vector3.Up, 50, Spray, Mist, 10, .5f, 1.1f, .045f, 5); } }
        /// <summary>Alles, was je Bild auf dem Wasser zu tun ist.</summary>
        void AtSea()
        {
            scape.Water.SetShaderParameter("clock", now); if (foam == null) return;
            wakeMat.SetShaderParameter("clock", now); fishMat.SetShaderParameter("clock", now); Wildlife(); Flotsam(); Foam(); school.Flush(); gull.Flush(); foreach (var b in wings) b.Flush();
        }
    }
}

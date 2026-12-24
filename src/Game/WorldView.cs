using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Bildet die Simulation in der Szene ab. Liest nur, schreibt nie in die Welt.</summary>
    sealed partial class WorldView : Node3D
    {
        sealed class Visual
        {
            public Entity E; public Node3D Go; public MeshInstance3D[] Parts; public ModelCache.Baked Model;
            public float Yaw, Phase, DeadAt; public int Owner; public bool Seen;
        }
        /// <summary>Alle gleichen Bäume/Felsen in einem Zeichenaufruf.</summary>
        sealed class Herd { public MultiMesh Mesh; public readonly List<Entity> Items = new List<Entity>(); }

        public World W; public Vision Vision; public Terrain Land; public int Me;
        readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();
        readonly List<Visual> dying = new List<Visual>(); readonly List<int> gone = new List<int>(); readonly HashSet<int> alive = new HashSet<int>();
        readonly List<Herd> herds = new List<Herd>(); int nodeCount;
        readonly Dictionary<int, MeshInstance3D> shots = new Dictionary<int, MeshInstance3D>(); readonly List<MeshInstance3D> rings = new List<MeshInstance3D>();
        ShaderMaterial lit; StandardMaterial3D ringMat, pingMat; ArrayMesh ring, wide, arrow, stone; MeshInstance3D ping, rally;
        ImageTexture fog; Image fogImg; byte[] fogPx; float[] fogNow; float now, pingAt = -9; int lastVision = -99;

        public void Init(GameClient c)
        {
            W = c.World; Me = c.Slot; Vision = new Vision(W, W.TeamOf(Me)); Land = new Terrain(W);
            lit = Util.Lit(); ringMat = Util.Overlay(new Color(1, 1, .85f, .85f)); pingMat = Util.Overlay(Colors.White);
            fogPx = new byte[W.Size * W.Size]; fogNow = new float[fogPx.Length];
            fogImg = Image.CreateFromData(W.Size, W.Size, false, Image.Format.R8, fogPx); fog = ImageTexture.CreateFromImage(fogImg);
            lit.SetShaderParameter("fog_map", fog); lit.SetShaderParameter("fog_scale", 1f / W.Size);
            AddChild(new MeshInstance3D { Mesh = Util.ToMesh(Land.Build(), null), MaterialOverride = lit });
            ring = Util.Ring(.44f, .5f, 28); wide = Util.Ring(.482f, .5f, 48);
            var a = new MeshData(); a.At(0, 0, -.25f, 0, 90).Box(.03f, .5f, .03f, new Rgb(0x6E4B33)); a.At(0, 0, .25f, 0, 90).Cone(.05f, 0, .12f, 4, new Rgb(0x9AA5AD)); arrow = Util.ToMesh(a, null);
            stone = Util.ToMesh(new MeshData().Blob(.17f, .16f, .17f, new Rgb(0x8C867A), 4, .2f), null);
            ping = Flat(pingMat); rally = Flat(Util.Overlay(new Color(.4f, 1, .9f, .8f)));

            var groups = new Dictionary<int, Herd>();
            foreach (var e in W.Nodes)
            {
                int key = (int)e.Kind << 8 | e.Id % 9;
                if (!groups.TryGetValue(key, out var h)) { groups[key] = h = new Herd(); herds.Add(h); }
                h.Items.Add(e);
            }
            foreach (var h in herds)
            {
                var first = h.Items[0];
                h.Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = ModelCache.Get(first.Kind, -1, Faction.Talweber, first.Id).Meshes[0], InstanceCount = h.Items.Count };
                for (int i = 0; i < h.Items.Count; i++) h.Mesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, PosOf(h.Items[i], 1)));
                AddChild(new MultiMeshInstance3D { Multimesh = h.Mesh, MaterialOverride = lit });
            }
            nodeCount = W.Nodes.Count;
            Refresh();
        }
        MeshInstance3D Flat(Material m)
        {
            var g = new MeshInstance3D { Mesh = ring, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(g); return g;
        }

        public Vector3 PosOf(Entity e, float alpha)
        {
            float x = Mathf.Lerp((float)e.PX, e.X, alpha) * Util.F, y = Mathf.Lerp((float)e.PY, e.Y, alpha) * Util.F;
            return Util.At(x, Mathf.Max(Land.Height(x, y), -.1f), y);
        }
        public bool Shown(Entity e) => e.Owner < 0 || W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.RevealAll || Vision.Visible(e) || e.Kind == Kind.Marker && Vision.Explored(e.TX, e.TY)
            || e.IsBuilding && visuals.TryGetValue(e.Id, out var v) && v.Seen;
        public void Ping(Vector2 p, bool hostile) { ping.Position = Util.At(p.X, Land.Height(p.X, p.Y) + .06f, p.Y); pingAt = now; pingMat.AlbedoColor = hostile ? new Color(1, .35f, .2f, .9f) : new Color(.5f, 1, .5f, .9f); }

        void Refresh()
        {
            if (W.Nodes.Count != nodeCount)
            {
                nodeCount = W.Nodes.Count;
                foreach (var h in herds)
                    for (int i = h.Items.Count - 1; i >= 0; i--)
                        if (h.Items[i].Dead)
                        {
                            // Letzten Eintrag in die Lücke ziehen
                            int last = h.Items.Count - 1; h.Items[i] = h.Items[last]; h.Items.RemoveAt(last);
                            if (i < last) h.Mesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, PosOf(h.Items[i], 1)));
                            h.Mesh.VisibleInstanceCount = last;
                        }
            }
            alive.Clear(); Sync(W.Markers); Sync(W.Buildings); Sync(W.Units);
            gone.Clear(); foreach (var kv in visuals) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { var v = visuals[id]; visuals.Remove(id); if (v.Go.Visible) { v.DeadAt = now; dying.Add(v); } else v.Go.QueueFree(); }
        }
        void Sync(List<Entity> list)
        {
            foreach (var e in list)
            {
                alive.Add(e.Id);
                if (visuals.TryGetValue(e.Id, out var v)) { if (v.Owner == e.Owner) continue; v.Go.QueueFree(); }
                v = new Visual { E = e, Owner = e.Owner, Go = new Node3D(), Yaw = e.IsUnit ? e.Id * 77 % 360 : e.IsBuilding ? 180 : 0, Phase = e.Id };
                AddChild(v.Go);
                v.Model = ModelCache.Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Talweber : W.Players[e.Owner].Faction, e.Id);
                v.Parts = ModelCache.Spawn(v.Model, v.Go, lit); v.Go.Position = PosOf(e, 1); v.Go.Rotation = Util.Yaw(v.Yaw);
                visuals[e.Id] = v;
            }
        }

        public void Tick(float dt, float alpha, List<Entity> selection)
        {
            now += dt;
            if (W.Tick - lastVision >= 4 || W.Tick < lastVision) { lastVision = W.Tick; Vision.Update(); }
            UpdateFog(dt); Refresh();
            foreach (var v in visuals.Values)
            {
                var e = v.E;
                if (e.IsUnit) { bool show = Shown(e); if (v.Go.Visible != show) v.Go.Visible = show; if (show) Animate(v, alpha, dt); }
                else if (e.IsBuilding)
                {
                    if (!v.Seen && (W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.Visible(e))) v.Seen = true;
                    if (v.Go.Visible != v.Seen) v.Go.Visible = v.Seen;
                    float grow = e.Built ? 1 : .12f + .8f * e.Progress / e.Def.BuildTicks;
                    if (!Mathf.IsEqualApprox(v.Go.Scale.Y, grow)) v.Go.Scale = new Vector3(1, grow, 1);
                }
            }
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var v = dying[i]; float t = now - v.DeadAt;
                if (t > 1.6f) { v.Go.QueueFree(); dying.RemoveAt(i); continue; }
                if (v.E.IsUnit) { v.Go.Basis = Basis.FromEuler(Util.Yaw(v.Yaw)) * new Basis(Vector3.Back, Mathf.Min(1, t * 3) * 1.48f); if (t > .8f) v.Go.Position += Vector3.Down * (dt * .5f); }
                else v.Go.Scale = new Vector3(1, Mathf.Max(.02f, 1 - t / 1.2f), 1);
            }
            Shots(alpha); Rings(alpha, selection);
        }

        void Animate(Visual v, float alpha, float dt)
        {
            var e = v.E; float dx = e.X - e.PX, dy = e.Y - e.PY, want = v.Yaw; bool moving = e.Moving && dx * dx + dy * dy > 60;
            if (moving) want = Mathf.RadToDeg(Mathf.Atan2(dx, dy));
            else if (e.Target != 0) { var t = W.Get(e.Target); if (t != null && (t.X != e.X || t.Y != e.Y)) want = Mathf.RadToDeg(Mathf.Atan2(t.X - e.X, t.Y - e.Y)); }
            v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-12 * dt)));
            v.Go.Position = PosOf(e, alpha); v.Go.Rotation = Util.Yaw(v.Yaw);
            bool horse = (e.Def.Tags & Tag.Mounted) != 0; v.Phase += dt * (moving ? horse ? 15 : 11 : 0);
            float swing = moving ? Mathf.Sin(v.Phase) * 38 : 0, since = W.Tick + alpha - e.LastAttackTick, strike = since < 9 ? Mathf.Sin(since / 9 * Mathf.Pi) : 0;
            for (int i = 1; i < v.Parts.Length; i++)
            {
                float a = 0; var motion = v.Model.Source.Parts[i].Motion;
                switch (motion)
                {
                    case Motion.LegA: a = swing; break;
                    case Motion.LegB: a = -swing; break;
                    case Motion.Arm:
                        if (e.Kind == Kind.Ram) { v.Parts[i].Position = Util.V(v.Model.Source.Parts[i].Pivot) + new Vector3(0, 0, -strike * .45f); break; }
                        a = e.Working ? e.Kind == Kind.Healer ? 12 * Mathf.Sin(now * 5) : -35 + 45 * Mathf.Sin(now * 9 + e.Id) : horse ? strike * 12 : e.Def.Pierce ? -strike * 25 : strike * 75 - swing * .3f; break;
                    case Motion.Throw: a = strike * 85; break;
                }
                v.Parts[i].Rotation = new Vector3(-Mathf.DegToRad(a), 0, 0);
            }
        }

        void Shots(float alpha)
        {
            alive.Clear();
            foreach (var p in W.Projectiles)
            {
                if (!Vision.Visible(p.X1, p.Y1) && !Vision.Visible(p.X0, p.Y0)) continue;
                alive.Add(p.Id); bool big = p.Source == Kind.Catapult;
                if (!shots.TryGetValue(p.Id, out var t)) { shots[p.Id] = t = new MeshInstance3D { Mesh = big ? stone : arrow, MaterialOverride = lit }; AddChild(t); }
                float k = Util.Clamp01((W.Tick + alpha - p.Born) / Mathf.Max(1, p.Lands - p.Born));
                float d = new Vector2(p.X1 - p.X0, p.Y1 - p.Y0).Length() * Util.F, h0 = p.Source == Kind.Tower ? 2.1f : p.Source == Kind.Hall ? 2.4f : .6f;
                Vector3 At(float q) => Util.At(Mathf.Lerp((float)p.X0, p.X1, q) * Util.F, Mathf.Lerp(h0, .4f, q) + d * (big ? .9f : .35f) * q * (1 - q), Mathf.Lerp((float)p.Y0, p.Y1, q) * Util.F);
                var pos = At(k); var dir = At(k + .03f) - pos; t.Position = pos;
                if (dir.LengthSquared() > 1e-6f && Mathf.Abs(dir.Normalized().Y) < .99f) t.Basis = Basis.LookingAt(dir);
            }
            gone.Clear(); foreach (var kv in shots) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { shots[id].QueueFree(); shots.Remove(id); }
        }

        void Rings(float alpha, List<Entity> sel)
        {
            for (int i = 0; i < Mathf.Max(rings.Count, sel.Count); i++)
            {
                if (i >= rings.Count) rings.Add(Flat(ringMat));
                rings[i].Visible = i < sel.Count; if (i >= sel.Count) continue;
                var e = sel[i]; rings[i].Position = PosOf(e, alpha) + Vector3.Up * .07f;
                rings[i].Mesh = e.IsUnit ? ring : wide; float s = e.IsUnit ? (e.Def.Tags & (Tag.Mounted | Tag.Siege)) != 0 ? 1.25f : .8f : e.Size * 1.35f; rings[i].Scale = new Vector3(s, 1, s);
            }
            rally.Visible = sel.Count == 1 && sel[0].HasRally && sel[0].Owner == Me;
            if (rally.Visible) { float x = sel[0].RallyX * Util.F, y = sel[0].RallyY * Util.F; rally.Position = Util.At(x, Land.Height(x, y) + .08f, y); rally.Scale = Vector3.One * (.7f + .1f * Mathf.Sin(now * 5)); }
            float t = now - pingAt; ping.Visible = t < .45f; if (ping.Visible) ping.Scale = Vector3.One * (1.3f - t * 2.4f);
        }

        void UpdateFog(float dt)
        {
            float k = 1 - Mathf.Exp(-6 * dt); var s = Vision.State;
            for (int i = 0; i < s.Length; i++) { float want = s[i] == 2 ? 1 : s[i] == 1 ? .62f : 0; fogNow[i] += (want - fogNow[i]) * k; fogPx[i] = (byte)(fogNow[i] * 255); }
            fogImg.SetData(W.Size, W.Size, false, Image.Format.R8, fogPx); fog.Update(fogImg);
        }
    }
}

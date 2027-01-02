using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>Bewachte Gebiete als Ring auf dem Boden und die Besatzung von Wachturm und Feste, die oben sichtbar Wache steht.</summary>
    sealed partial class WorldView
    {
        // ------------------------------------------------------------ Gebiete
        sealed class Zone { public MeshInstance3D Near, Behind; public Vector3 At; public float Born; public int Seen; }
        readonly Dictionary<Vector3I, Zone> zones = new Dictionary<Vector3I, Zone>(); readonly List<Vector3I> bygone = new List<Vector3I>(); ShaderMaterial zoneNear, zoneBehind; static readonly Vector3I Draft = new Vector3I(-1, -1, -1);
        /// <summary>Punkt über dem Boden oder dem Wehrgang.</summary>
        public Vector3 Over(float x, float y, float h) => Util.At(x, Stand(new Vector2(x, y)) + h, y);
        /// <summary>Gebiet, das gerade ausgesucht wird: Mitte und Umkreis in Feldern.</summary>
        public Vector3? Planned;

        /// <summary>Zeigt die Gebiete aller ausgewählten eigenen Einheiten und das, das gerade ausgesucht wird.</summary>
        void Zones(List<Entity> sel)
        {
            if (zoneNear == null)
            {
                zoneNear = new ShaderMaterial { Shader = Util.Shade("zone") }; zoneBehind = new ShaderMaterial { Shader = Util.Shade("zone", true) };
                var c = Util.Team(Me).Lerp(Colors.White, .35f); zoneNear.SetShaderParameter("paint", c with { A = .95f }); zoneBehind.SetShaderParameter("paint", c with { A = .16f }); zoneBehind.RenderPriority = -1;
            }
            foreach (var e in sel) if (W.Commands(Me, e) && e.Watch == Watch.Guard) Show(new Vector3I(e.WardX, e.WardY, e.WardR), new Vector3(e.WardX * Util.F, e.WardY * Util.F, e.WardR * Util.F)); if (Planned is Vector3 p) Show(Draft, p);
            bygone.Clear(); foreach (var (key, z) in zones) if (z.Seen != frame) { z.Near.QueueFree(); z.Behind.QueueFree(); bygone.Add(key); } foreach (var key in bygone) zones.Remove(key);
        }
        void Show(Vector3I key, Vector3 at)
        {
            MeshInstance3D New(Material m) { var g = new MeshInstance3D { MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(g); return g; }
            if (!zones.TryGetValue(key, out var z)) zones[key] = z = new Zone { Near = New(zoneNear), Behind = New(zoneBehind), Born = now, At = Vector3.Down }; if (z.Seen == frame) return; z.Seen = frame;
            // Neu gesetzt, läuft der Ring von innen auf seine Größe
            float grow = key == Draft ? 1 : Ease((now - z.Born) / .28f); var want = at with { Z = at.Z * (.55f + .45f * grow) }; if ((z.At - want).LengthSquared() < 1e-5f) return; z.At = want; z.Near.Mesh = z.Behind.Mesh = Rim(want.X, want.Y, want.Z);
        }
        static readonly float[] bands = { 0, .1f, .22f, .55f, .9f, 1.3f };
        /// <summary>Ring über Berg und Tal, nach innen auslaufend.</summary>
        ArrayMesh Rim(float cx, float cy, float r)
        {
            int k = Mathf.Max(24, Mathf.CeilToInt(r * Mathf.Tau / .4f)), n = bands.Length, dashes = Mathf.Max(6, Mathf.RoundToInt(r * Mathf.Tau / .85f)); var v = new Vector3[(k + 1) * n]; var uv = new Vector2[v.Length]; var index = new int[k * (n - 1) * 6];
            for (int i = 0; i <= k; i++) { float a = Mathf.Tau * i / k, s = Mathf.Sin(a), c = Mathf.Cos(a); for (int j = 0; j < n; j++) { float q = Mathf.Max(.05f, r - bands[j]), x = Mathf.Clamp(cx + s * q, 0, W.Size), y = Mathf.Clamp(cy + c * q, 0, W.Size); v[i * n + j] = Util.At(x, Top(x, y) + .1f, y); uv[i * n + j] = new Vector2(dashes * i / (float)k, bands[j]); } }
            int o = 0; for (int i = 0; i < k; i++) for (int j = 0; j < n - 1; j++) { int q = i * n + j; index[o++] = q; index[o++] = q + 1; index[o++] = q + n + 1; index[o++] = q; index[o++] = q + n + 1; index[o++] = q + n; }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Index] = index; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }

        // ------------------------------------------------------------ Besatzung
        /// <summary>Wer oben auf welchem Platz steht, je Bauwerk. Ein Platz bleibt dem, der ihn hat, auch wenn andere gehen.</summary>
        readonly Dictionary<int, int[]> watches = new Dictionary<int, int[]>();
        /// <summary>Oben zu sehen sind Schützen zu Fuß; wer Pfeile reicht oder zu Pferd kam, bleibt drinnen.</summary>
        static bool OnTop(Entity e) => e.Def.Pierce && (e.Def.Tags & Tag.Mounted) == 0;
        int Watchplace(Visual v, Visual host)
        {
            var b = host.E; var e = v.E; int n = Models.Lookouts(b.Kind).Length, mine = -1, free = -1; if (!watches.TryGetValue(b.Id, out var l)) watches[b.Id] = l = new int[n];
            for (int i = 0; i < n; i++)
            {
                // Wo inzwischen eine Mauer anschließt, räumt er den Platz und kommt an einem anderen wieder heraus
                if (b.Kind == Kind.Fortress && Models.Blocked(host.Ties, host.Yaw, i)) { if (l[i] == e.Id) v.Open = .001f; l[i] = 0; continue; }
                if (l[i] == e.Id) mine = i; else if (l[i] != 0 && !b.Crew.Exists(c => c.Id == l[i])) l[i] = 0; if (l[i] == 0 && free < 0) free = i;
            }
            if (mine < 0 && free >= 0) l[mine = free] = e.Id; return mine;
        }
        static Art.V3[] Way(Visual host, int post, out bool hatch, out int exit) => Models.Ascent(host.E.Kind, post, out hatch, out exit, host.E.Kind == Kind.Fortress && Models.Detour(host.Ties, host.Yaw, post));
        /// <summary>Wartet am selben Ausgang noch jemand, der weiter hinten steht? Der geht vor, sonst müsste er sich nachher vorbeidrängen.</summary>
        bool Yields(Visual host, int post, int exit) { var l = watches[host.E.Id]; for (int i = 0; i < post; i++) if (l[i] != 0 && visuals.TryGetValue(l[i], out var o) && o.Open > 0 && o.Open < 1 && !o.Shown) { Way(host, i, out _, out int other); if (other == exit) return true; } return false; }
        /// <summary>Geht hinein, steigt drinnen hinauf, kommt oben heraus und tritt an die Brüstung.</summary>
        void InKeep(Visual v, Visual host, float alpha, float dt)
        {
            var e = v.E; var b = host.E; var at = new Transform3D(host.Go.Basis.Orthonormalized(), host.Go.Position); float half = b.Kind == Kind.Tower ? .34f : b.Size * .5f - .35f;
            if (v.Open == 0)
            {
                // Zur Wand; wer drinnen ist, verschwindet
                var way = host.Go.Position - v.At; way.Y = 0; float far = Mathf.Max(Mathf.Abs(way.X), Mathf.Abs(way.Z)); if (b.Kind == Kind.Tower) far = way.Length(); if (far <= half + .02f || v.Wait > 1.6f) { v.Open = .001f; v.Wait = 0; return; }
                v.Wait += dt; v.At += way.Normalized() * (dt * 1.5f); v.At.Y = Mathf.Max(Land.Height(v.At.X, -v.At.Z), Terrain.Wade); v.Lift = 0; v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.Atan2(way.X, -way.Z), 1 - Mathf.Exp(-10 * dt))); Place(v, v.At, alpha, dt, false, true); return;
            }
            int post = OnTop(e) ? Watchplace(v, host) : -1; if (post < 0) { v.Open = .001f; v.Last = host.Go.Position + Vector3.Up * 1.2f; v.Hp = e.Hp; return; }
            var p = Models.Lookouts(b.Kind)[post]; var stand = Local(at, p.X, p.Y, p.Z); bool rises = v.Open < 1, rung = false; float want = host.Yaw + p.W;
            if (rises)
            {
                // Eine Weile drinnen auf der Treppe, dann durch die Luke herauf oder aus dem Eckturm, einer nach dem anderen, und hinüber an den Platz
                const float Stairs = .7f, Pace = 1.05f; var way = Way(host, post, out bool hatch, out int exit); float climb = hatch ? .65f : 0, all = Stairs + climb; for (int i = 1; i < way.Length; i++) all += (way[i] - way[i - 1]).Length() / Pace;
                float t = v.Open * all; host.Exits ??= new float[8]; bool steps = t < Stairs && t + dt >= Stairs, waits = steps && (now < host.Exits[exit] || Yields(host, post, exit)); if (steps && !waits) host.Exits[exit] = now + climb + .35f; if (!waits) v.Open = Mathf.Min(1, v.Open + dt / all);
                t = v.Open * all - Stairs; int leg = 1; float Leg() => (way[leg] - way[leg - 1]).Length(); float gone = Mathf.Max(0, t - climb) * Pace; while (leg < way.Length - 1 && gone > Leg()) { gone -= Leg(); leg++; } var ahead = way[leg] - way[leg - 1]; want = host.Yaw + Mathf.RadToDeg(Mathf.Atan2(ahead.X, ahead.Z));
                if (t <= 0) { v.Last = Local(at, way[0].X, way[0].Y - .72f, way[0].Z); v.Yaw = want; return; } var on = way[leg - 1] + ahead * Mathf.Min(1, gone / Mathf.Max(.001f, Leg())); rung = t < climb; if (rung) on.Y -= .72f * (1 - t / climb); if (v.Open < 1) stand = Local(at, on.X, on.Y, on.Z); else want = host.Yaw + p.W;
            }
            var foe = !rises && e.Target != 0 ? W.Get(e.Target) : null; bool aims = foe != null && !foe.Dead; float sway = Mathf.Sin(now * .23f + e.Id * 1.7f); if (aims) want = Bearing(foe.X * Util.F - stand.X, foe.Y * Util.F + stand.Z); else if (!rises) want += 34 * Mathf.Clamp(sway * 2.2f, -1, 1);
            v.Lift = stand.Y; v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-(aims || rises ? 10 : 2.2f) * dt))); Place(v, stand, alpha, dt, rung, rises);
        }
        /// <summary>Ist jemand von der Besatzung gerade zu sehen? Liefert die Stelle im Maß des Bauwerks: rechts, Höhe, vorn. Für den Probelauf.</summary>
        public bool Seen(Entity e, out Vector3 at)
        {
            at = default; if (!visuals.TryGetValue(e.Id, out var v) || !v.Shown || !visuals.TryGetValue(e.Inside, out var host) || host.Go == null) return false; at = new Transform3D(host.Go.Basis.Orthonormalized(), host.Go.Position).AffineInverse() * v.Last; at.Z = -at.Z; return true;
        }
        /// <summary>Woher ein Schuss aus einem bemannten Bauwerk kommt: vom Bogen dessen, der ihn abgegeben hat.</summary>
        bool FromKeep(Projectile p, out Vector3 at)
        {
            at = default; if (!p.High) return false;
            foreach (var b in W.Buildings)
            {
                if (b.Crew == null || b.Crew.Count == 0 || b.X != p.X0 || b.Y != p.Y0 || !World.Manned(b.Kind) || !visuals.TryGetValue(b.Id, out var host) || host.Go == null) continue; at = host.Go.Position + Vector3.Up * (b.Kind == Kind.Tower ? Models.TowerTop + .36f : b.Kind == Kind.Hall ? 2.4f : 2.7f);
                foreach (var u in b.Crew) if (u.Kind == p.Source && visuals.TryGetValue(u.Id, out var g) && g.Shown && W.Tick - u.LastAttackTick < 4) { at = g.Last + Vector3.Up * .42f; if (u.Target == p.Target) break; } return true;
            }
            return false;
        }
    }
}

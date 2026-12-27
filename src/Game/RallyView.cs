using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>
    /// Sammelpunkte: Eine Fahne steht dort, wohin die Neuen eines Gebäudes gehen, auch wenn es gerade nicht ausgewählt ist. Ist es ausgewählt, führt vom Ausgang ein Weg dorthin;
    /// ohne Sammelpunkt zeigt eine kleine Fahne, wo die Neuen herauskommen. Zu sehen sind nur die eigenen.
    /// </summary>
    sealed partial class WorldView
    {
        sealed class Pennon { public Node3D Go; public MeshInstance3D Lance, Ring; public bool Wet, Set, Landed; public Vector2 At; public float Since = -9, Size; public int Seen; }
        sealed class Trail { public MeshInstance3D Near, Behind; public Vector2 A, B; public int Seen; }
        readonly Dictionary<int, Pennon> pennons = new Dictionary<int, Pennon>(); readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>(); readonly List<Vector2> taken = new List<Vector2>(); readonly List<int> stale = new List<int>();
        ArrayMesh lance, buoy; ShaderMaterial trailNear, trailBehind; StandardMaterial3D target; const float Drop = .2f;

        /// <summary>Netze und Farben für Fahnen und Wege; einmal beim Start, damit später nichts stockt.</summary>
        void Muster()
        {
            var c = Util.Team(Me).Lerp(Colors.White, .3f); target = Util.Overlay(c with { A = .85f }); Dye();
            // Was hinter Häusern liegt, schimmert schwach durch
            var shade = GD.Load<Shader>("res://shaders/trail.gdshader"); trailNear = new ShaderMaterial { Shader = shade }; trailBehind = new ShaderMaterial { Shader = new Shader { Code = shade.Code.Replace("render_mode unshaded,", "render_mode unshaded, depth_test_disabled,") } };
            trailNear.SetShaderParameter("paint", c with { A = .95f }); trailBehind.SetShaderParameter("paint", c with { A = .2f }); trailBehind.RenderPriority = -1;
            var home = W.Players[Me]; var a = new Vector2(home.StartX, home.StartY); var early = new Node3D { Position = Vector3.Down * 3 }; AddChild(early); var strip = Strip(a, a + Vector2.One * 3); foreach (var m in new[] { trailNear, trailBehind }) early.AddChild(new MeshInstance3D { Mesh = strip, MaterialOverride = Unseen(m), ExtraCullMargin = 50 });
            GetTree().CreateTimer(3).Timeout += () => { if (IsInstanceValid(early)) early.QueueFree(); };
        }

        /// <summary>Dieselbe Farbe, nur durchsichtig: So wird sie beim Start vorbereitet, ohne dass etwas zu sehen ist.</summary>
        static ShaderMaterial Unseen(ShaderMaterial m) { var c = (ShaderMaterial)m.Duplicate(); c.SetShaderParameter("paint", Colors.Transparent); return c; }
        /// <summary>Fahnen und Wege in der Farbe des Spielers, dessen Befehle zu sehen sind.</summary>
        void Dye()
        {
            var team = Models.SignalColor(Me); lance = Util.ToMesh(Models.RallyMark(team, false)); buoy = Util.ToMesh(Models.RallyMark(team, true)); var c = Util.Team(Me).Lerp(Colors.White, .3f); target.AlbedoColor = c with { A = .85f };
            trailNear?.SetShaderParameter("paint", c with { A = .95f }); trailBehind?.SetShaderParameter("paint", c with { A = .2f }); foreach (var p in pennons.Values) { p.Go.QueueFree(); p.Ring.QueueFree(); } pennons.Clear();
        }
        /// <summary>Beim Zusehen: zeigt die Partie aus der Sicht dieses Spielers. all: Nichts bleibt verborgen; sonst nur, was seine Seite in diesem Augenblick sah und kannte.</summary>
        public void Regard(int player, bool all, Witness past)
        {
            if (player != Me) { Me = player; Dye(); } int team = W.TeamOf(Me); Vision.RevealAll = all; Vision.Take(team, past.Known(team)); lastVision = W.Tick; foreach (var v in visuals.Values) if (v.E.IsBuilding) v.Seen = all || W.TeamOf(v.E.Owner) == team || past.Spotted(team, v.E.Id, W.Tick);
        }

        /// <summary>Steht hier etwas, durch das niemand gehen kann? Felder, Wehrgänge, Tore und Brücken zählen nicht.</summary>
        public static bool Solid(Entity b) => b.IsBuilding && !b.Def.Tilled && !b.Def.Deck && !b.Def.Work && b.Kind != Kind.Drawbridge && b.Kind != Kind.Stair && b.Kind != Kind.Weir;
        /// <summary>Freie Stelle vor der Tür eines Gebäudes; ist dort zugebaut, die nächste Seite im Uhrzeigersinn. afloat: im Fahrwasser.</summary>
        public Vector2 Threshold(Entity b, bool afloat)
        {
            Vector2 At(int side) => new Vector2(b.X * Util.F + DX[side] * (b.Size * .5f + .7f), b.Y * Util.F + DY[side] * (b.Size * .5f + .7f));
            for (int i = 0, side = b.Facing; i < 4; i++, side = World.Clockwise(side)) { var p = At(side); int x = Mathf.FloorToInt(p.X), y = Mathf.FloorToInt(p.Y); if (W.InMap(x, y) && (afloat ? W.Sea : W.Block)[y * W.Size + x] == 0) return p; }
            return At(b.Facing);
        }
        /// <summary>Wo die Fahne dieses Gebäudes steht: am Sammelpunkt oder, ohne einen, an seinem Ausgang.</summary>
        Vector2 FlagAt(Entity b)
        {
            if (!b.HasRally) return Threshold(b, b.Kind == Kind.Harbor); float x = b.RallyX * Util.F, y = b.RallyY * Util.F; int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y);
            var o = W.InMap(tx, ty) ? W.Get(W.Occ[ty * W.Size + tx]) : null; if (o == null || !Shown(o) || o.Kind.Fishy()) return new Vector2(x, y);
            // Weder im Haus noch mitten im Baum: vor der Tür oder auf der Seite, von der die Leute kommen, damit man sie sieht
            if (o.IsBuilding) return Solid(o) ? Threshold(o, b.Kind == Kind.Harbor) : new Vector2(x, y); var c = new Vector2(o.X * Util.F, o.Y * Util.F); var to = new Vector2(b.X * Util.F, b.Y * Util.F) - c; return c + to.LimitLength(.72f);
        }
        /// <summary>Höhe, auf der etwas Flaches dieses Halbmessers überall über dem Boden liegt.</summary>
        public float Lay(float x, float y, float r) => Mathf.Max(Top(x, y), Mathf.Max(Mathf.Max(Top(x - r, y - r), Top(x + r, y - r)), Mathf.Max(Top(x - r, y + r), Top(x + r, y + r))));
        float Stand(Vector2 p) => Vision.Explored(Mathf.FloorToInt(p.X), Mathf.FloorToInt(p.Y)) && Models.Standing(W, p.X, p.Y) is float up && up > 0 ? Base + up : Top(p.X, p.Y);

        void Rallies(float dt, List<Entity> sel)
        {
            taken.Clear(); float far = Mathf.Clamp(Distance / 22, 1, 1.9f);
            // Erst die ausgewählten, damit an gemeinsamen Punkten deren Fahne steht
            for (int pass = 0; pass < 2; pass++) foreach (var b in W.Buildings)
                {
                    if (b.Owner != Me || W.TrainsOf(b.Kind).Length == 0 || b.Dead) continue; bool chosen = sel.Contains(b); if (chosen != (pass == 0) || !chosen && !b.HasRally) continue;
                    var at = FlagAt(b); if (chosen && b.HasRally) Lead(b, at); bool twin = false; foreach (var q in taken) twin |= (q - at).LengthSquared() < .16f; if (twin) continue; taken.Add(at);
                    bool first = !pennons.TryGetValue(b.Id, out var p); if (first) { pennons[b.Id] = p = new Pennon { Go = new Node3D(), Landed = true }; p.Lance = new MeshInstance3D { MaterialOverride = lit }; p.Ring = new MeshInstance3D { Mesh = ring, MaterialOverride = target, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; p.Go.AddChild(p.Lance); AddChild(p.Go); AddChild(p.Ring); }
                    if (first || (p.At - at).LengthSquared() > .003f || p.Set != b.HasRally)
                    {
                        // Neu gesetzt: Sie fährt von oben in den Boden und schwingt nach
                        p.At = at; p.Set = b.HasRally; p.Wet = Wet(at.X, at.Y); p.Lance.Mesh = p.Wet ? buoy : lance; if (!first && b.HasRally) { p.Since = now; p.Landed = false; }
                    }
                    p.Seen = frame; float t = now - p.Since, want = (chosen ? b.HasRally ? 1.15f : .72f : .82f) * far; p.Size = Mathf.Lerp(p.Size, want, 1 - Mathf.Exp(-14 * dt)); if (dt == 0) p.Size = want;
                    float h = p.Wet ? Sea(at.X, at.Y) : Stand(at), fall = t < Drop ? 1 - t / Drop : 0; p.Go.Position = Util.At(at.X, h + 1.6f * fall * (2 - fall), at.Y); p.Go.Scale = Vector3.One * Mathf.Max(.01f, p.Size); float shake = t < Drop ? 0 : Mathf.Exp(-5.5f * (t - Drop)) * Mathf.Sin(26 * (t - Drop)) * .2f, roll = p.Wet ? .07f * Mathf.Sin(now * 1.6f + at.X) : 0; p.Go.Rotation = new Vector3(shake + roll, 0, shake * .5f + (p.Wet ? .06f * Mathf.Sin(now * 1.23f + at.Y) : 0));
                    if (!p.Landed && t >= Drop) { p.Landed = true; if (p.Wet) Splash(at.X, at.Y, .45f); else Burst(p.Go.Position + Vector3.Up * .06f, Earth, Haze, 12, .8f, .9f, .32f, false); }
                    p.Ring.Visible = chosen; if (chosen) { float beat = .5f + .5f * Mathf.Sin(now * 4.2f); p.Ring.Position = Util.At(at.X, (p.Wet ? h : Mathf.Max(h, Lay(at.X, at.Y, .3f))) + .07f, at.Y); p.Ring.Scale = Vector3.One * ((b.HasRally ? .95f : .7f) + .16f * beat) * Mathf.Sqrt(far); }
                }
            stale.Clear(); foreach (var (id, p) in pennons) if (p.Seen != frame) { p.Go.QueueFree(); p.Ring.QueueFree(); stale.Add(id); } foreach (int id in stale) pennons.Remove(id);
            stale.Clear(); foreach (var (id, t) in trails) if (t.Seen != frame) { t.Near.QueueFree(); t.Behind.QueueFree(); stale.Add(id); } foreach (int id in stale) trails.Remove(id);
        }
        /// <summary>Weg vom Ausgang eines ausgewählten Gebäudes zu seiner Fahne.</summary>
        void Lead(Entity b, Vector2 to) => Lead(b.Id, new Vector2(b.X * Util.F + DX[b.Facing] * (b.Size * .5f + .1f), b.Y * Util.F + DY[b.Facing] * (b.Size * .5f + .1f)), to);
        void Lead(int key, Vector2 from, Vector2 to)
        {
            MeshInstance3D New(Material m) { var g = new MeshInstance3D { MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(g); return g; }
            if (!trails.TryGetValue(key, out var t)) trails[key] = t = new Trail { Near = New(trailNear), Behind = New(trailBehind), A = new Vector2(-9, -9) }; t.Seen = frame; if (t.B == to && (t.A - from).LengthSquared() < (key < 0 ? .03f : 1e-6f)) return;
            t.A = from; t.B = to; t.Near.Mesh = t.Behind.Mesh = Strip(from, to);
        }
        /// <summary>Schmales Band über Berg und Tal von a nach b.</summary>
        ArrayMesh Strip(Vector2 a, Vector2 b)
        {
            const float half = .17f; var d = b - a; float len = d.Length(); var m = new ArrayMesh(); if (len < .8f) return m; d /= len; var n = new Vector2(-d.Y, d.X) * half; int k = Mathf.Max(3, Mathf.CeilToInt(len / .34f));
            var v = new Vector3[(k + 1) * 2]; var uv = new Vector2[v.Length]; var rest = new Vector2[v.Length]; var index = new int[k * 6];
            for (int i = 0; i <= k; i++) { float t = len * i / k; for (int s = 0; s < 2; s++) { var p = a + d * t + n * (s * 2 - 1); v[i * 2 + s] = Util.At(p.X, Top(p.X, p.Y) + .1f, p.Y); uv[i * 2 + s] = new Vector2(t, s); rest[i * 2 + s] = new Vector2(len - t, 0); } }
            for (int i = 0; i < k; i++) { int o = i * 6, q = i * 2; index[o] = q; index[o + 1] = q + 1; index[o + 2] = q + 3; index[o + 3] = q; index[o + 4] = q + 3; index[o + 5] = q + 2; }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.TexUV2] = rest; arr[(int)Mesh.ArrayType.Index] = index; m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
    }
}

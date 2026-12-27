using System;
using System.Collections.Generic;
using Godot;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>Zeichen der Verbündeten: eine Lichtsäule, die von weitem zu sehen ist, und Ringe, die sich am Boden ausbreiten.</summary>
    sealed partial class WorldView
    {
        sealed class Call_ { public Node3D Go; public MeshInstance3D Beam; public MeshInstance3D[] Rings; public ShaderMaterial Light; public StandardMaterial3D[] Ink; public Vector2 At; public float Since; }
        readonly List<Call_> calls = new List<Call_>(); ArrayMesh beam, hoop; Shader glare; const float Early = 60;

        /// <summary>Netze und Farben einmal beim Start, damit das erste Zeichen nichts stocken lässt.</summary>
        void Kindle()
        {
            glare = GD.Load<Shader>("res://shaders/flare.gdshader"); hoop = Util.Ring(.9f, 1, 56); beam = Shaft(.5f, .3f, 11); var home = W.Players[Me]; var f = Lit_(new Vector2(home.StartX, home.StartY), Colors.White); f.Since = now - Early; f.Go.Position += Vector3.Down * 16; f.Beam.ExtraCullMargin = 50; foreach (var r in f.Rings) r.ExtraCullMargin = 50;
        }
        /// <summary>Offene Säule; UV.y läuft von unten nach oben.</summary>
        static ArrayMesh Shaft(float low, float high, float tall)
        {
            const int n = 24; var v = new List<Vector3>(); var no = new List<Vector3>(); var uv = new List<Vector2>(); void P(int i, int up) { float a = Mathf.Tau * i / n, r = up == 0 ? low : high; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * r + Vector3.Up * (tall * up)); no.Add(d); uv.Add(new Vector2(i / (float)n, up)); }
            for (int i = 0; i < n; i++) { P(i, 0); P(i, 1); P(i + 1, 1); P(i, 0); P(i + 1, 1); P(i + 1, 0); }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = no.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
        Call_ Lit_(Vector2 at, Color c)
        {
            var f = new Call_ { At = at, Since = now, Go = new Node3D { Position = Util.At(at.X, Stand(at), at.Y) }, Light = new ShaderMaterial { Shader = glare }, Rings = new MeshInstance3D[3], Ink = new StandardMaterial3D[3] }; f.Light.SetShaderParameter("paint", c); const GeometryInstance3D.ShadowCastingSetting none = GeometryInstance3D.ShadowCastingSetting.Off;
            f.Go.AddChild(f.Beam = new MeshInstance3D { Mesh = beam, MaterialOverride = f.Light, CastShadow = none }); for (int i = 0; i < 3; i++) { f.Ink[i] = Util.Overlay(c); f.Ink[i].RenderPriority = 3; f.Go.AddChild(f.Rings[i] = new MeshInstance3D { Mesh = hoop, MaterialOverride = f.Ink[i], CastShadow = none }); }
            AddChild(f.Go); calls.Add(f); return f;
        }
        public void Flare(Vector2 at, Color c)
        {
            if (calls.Count > 7) { calls[0].Go.QueueFree(); calls.RemoveAt(0); } Lit_(at, c); Burst(Util.At(at.X, Stand(at) + .3f, at.Y), c.Lerp(Colors.White, .5f), c, 20, .9f, 2.4f, .3f, true);
        }
        void Flares()
        {
            for (int i = calls.Count - 1; i >= 0; i--)
            {
                var f = calls[i]; float t = now - f.Since; if (t > Match.FlareTime) { if (t >= Early && t < Early + 3) continue; f.Go.QueueFree(); calls.RemoveAt(i); continue; }
                // Aufflammen, ruhig brennen, verlöschen; aus der Höhe wächst die Säule mit
                float a = Mathf.SmoothStep(0, .25f, t) * Util.Clamp01((Match.FlareTime - t) * .8f), wide = Mathf.Clamp(Distance / 20, 1, 2.6f); f.Light.SetShaderParameter("power", a * (1 + .8f * Mathf.Exp(-t * 3))); f.Beam.Scale = new Vector3(wide, Mathf.Clamp(Distance / 26, .8f, 2) * Mathf.SmoothStep(-.05f, .35f, t), wide);
                for (int k = 0; k < 3; k++) { float q = (t * .62f + k / 3f) % 1, r = .35f + 2.5f * wide * q; f.Rings[k].Scale = new Vector3(r, 1, r); f.Rings[k].Position = Vector3.Up * (Mathf.Max(0, Lay(f.At.X, f.At.Y, r * .7f) - f.Go.Position.Y) + .08f); f.Ink[k].AlbedoColor = f.Ink[k].AlbedoColor with { A = a * (1 - q) * .95f }; f.Rings[k].Visible = t * .62f + k / 3f >= 1 || k == 0; }
            }
        }
    }
}

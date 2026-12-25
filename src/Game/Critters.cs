using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Kleingetier zur Belebung: Hühner, Enten, Vogelschwärme, Falter und Glühwürmchen. Hat keinen Einfluss auf die Partie.</summary>
    sealed partial class Critters : Node3D
    {
        readonly World w; readonly Terrain land; readonly Vision vision; readonly Material lit; readonly int n;
        readonly Batch[] hens = new Batch[3], ducks = new Batch[2]; readonly Batch bird, birdWing; readonly Batch[] moth = new Batch[3]; readonly Batch glow;
        struct Spot { public float X, Y, R, P; public int V; }
        readonly List<Spot> pond = new List<Spot>(), meadow = new List<Spot>(), dusk = new List<Spot>();
        float now;

        public Critters(World world, Terrain terrain, Vision v, Material mat)
        {
            w = world; land = terrain; vision = v; lit = mat; n = w.Size;
            Batch B(MeshData d, Material m = null) => new Batch(this, Util.ToMesh(d), m ?? lit);
            for (int i = 0; i < 3; i++) hens[i] = B(Models.Hen(i)); for (int i = 0; i < 2; i++) ducks[i] = B(Models.Duck(i));
            var dark = new Rgb(0x4A4440, Mat.Fur); bird = B(Models.Bird(dark)); birdWing = B(Models.Wing(dark));
            for (int i = 0; i < 3; i++) { var m = (ShaderMaterial)Util.Lit(i == 0 ? new Color(1, .95f, .8f) : i == 1 ? new Color(1, .62f, .2f) : new Color(.5f, .66f, 1)); foreach (var q in new[] { "fog_map", "fog_scale" }) m.SetShaderParameter(q, ((ShaderMaterial)lit).GetShaderParameter(q)); moth[i] = B(Models.Moth(), m); }
            glow = B(new MeshData().Blob(.022f, .022f, .022f, new Rgb(0xD8FF6A, Mat.Glow), 0, 0, 5));
            var rng = new Random(23); float R() => (float)rng.NextDouble();
            bool Open(int x, int y) { for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (!w.InMap(x + a, y + b) || w.Ground[(y + b) * n + x + a] != Ground.Water || w.Occ[(y + b) * n + x + a] != 0) return false; return true; }
            for (int i = 0; i < 4000 && pond.Count < 60 && !w.Setup.Maritime; i++)
            {
                int x = rng.Next(1, n - 1), y = rng.Next(1, n - 1); if (!Open(x, y)) continue; bool near = false; foreach (var q in pond) near |= Mathf.Abs(q.X - x) + Mathf.Abs(q.Y - y) < 9 && q.P < 0; if (near) continue;
                int c = 2 + rng.Next(3); for (int j = 0; j < c; j++) pond.Add(new Spot { X = x + .5f, Y = y + .5f, R = .35f + .22f * j, P = j == 0 ? -1 - R() * 6 : R() * 6, V = j % 2 });
            }
            for (int i = 0; i < 6000 && meadow.Count < 420; i++) { float x = 1 + R() * (n - 2), y = 1 + R() * (n - 2); int t = (int)y * n + (int)x; if (w.Ground[t] == Ground.Water || w.Ground[t] == Ground.Dirt || w.Occ[t] != 0) continue; meadow.Add(new Spot { X = x, Y = y, R = .5f + R(), P = R() * 40, V = rng.Next(3) }); }
            foreach (var e in w.Nodes) if (e.Kind == Kind.Tree && e.Id % 4 == 0) dusk.Add(new Spot { X = e.TX + R() * 2 - .5f, Y = e.TY + R() * 2 - .5f, R = .4f + .6f * R(), P = R() * 40 });
        }
        bool See(float x, float y) => vision.RevealAll || vision.Visible((int)(x * 1024), (int)(y * 1024));
        static Transform3D Pose(float x, float h, float y, float yaw, float pitch = 0, float s = 1) => new Transform3D(new Basis(Vector3.Up, -yaw) * new Basis(Vector3.Right, pitch) * Basis.FromScale(Vector3.One * s), Util.At(x, h, y));

        public void Tick(float dt, Vector2 focus, float distance)
        {
            now += dt; float range = distance * .75f + 6; bool Near(float x, float y) => Mathf.Abs(x - focus.X) < range && Mathf.Abs(y - focus.Y) < range && See(x, y);
            // Hühner picken vor Hütten und Hallen
            if (distance < 34)
                foreach (var b in w.Buildings)
                {
                    if (b.Kind != Kind.Hut && b.Kind != Kind.Hall || !b.Built || Sky.Night > .6f) continue; float fx = World.SX[b.Facing], fy = World.SY[b.Facing], door = b.Size * .5f + .42f, cx = b.X * Util.F + fx * door, cy = b.Y * Util.F + fy * door; if (!Near(cx, cy)) continue;
                    for (int i = 0; i < (b.Kind == Kind.Hall ? 4 : 2 + b.Id % 2); i++)
                    {
                        float p = now * .13f + b.Id * 1.7f + i * 2.3f, step = Mathf.Floor(p), k = Mathf.SmoothStep(0, 1, Mathf.Min(1, (p - step) * 3.4f)); Vector2 At(float q) { float along = (MeshData.Hash(b.Id * 7 + i, (int)q) - .5f) * (b.Size + .4f), off = .55f * MeshData.Hash(b.Id * 7 + i + 3, (int)q); return new Vector2(cx - fy * along + fx * off, cy + fx * along + fy * off); }
                        var from = At(step); var to = At(step + 1); var at = from.Lerp(to, k); int t = (int)at.Y * n + (int)at.X; if (!w.InMap(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y)) || w.Occ[t] != 0 || w.Ground[t] == Ground.Water) continue; bool walk = k < 1; float peck = walk ? 0 : Mathf.Max(0, Mathf.Sin(now * 7 + i * 2)) * Mathf.Max(0, Mathf.Sin(now * 1.1f + i)) * .75f; var d = to - from;
                        hens[(b.Id + i) % 3].Add(Pose(at.X, land.Height(at.X, at.Y) + (walk ? .008f * Mathf.Abs(Mathf.Sin(now * 16 + i)) : 0), at.Y, Mathf.Atan2(d.X, d.Y), -peck));
                    }
                }
            foreach (var h in hens) h.Flush();
            foreach (var s in pond) { if (!Near(s.X, s.Y)) continue; float a = now * .11f / s.R + s.P, x = s.X + Mathf.Cos(a) * s.R, y = s.Y + Mathf.Sin(a * .9f) * s.R * .8f; if (land.Height(x, y) > Terrain.WaterLevel - .04f) continue; ducks[s.V].Add(Pose(x, Terrain.WaterLevel + .004f * Mathf.Sin(now * 2 + s.P), y, Mathf.Atan2(-Mathf.Sin(a) * s.R, Mathf.Cos(a * .9f) * s.R * .72f), 0, 1.15f)); }
            foreach (var d in ducks) d.Flush();
            // Schwärme ziehen in Keilform über die Karte
            if (Sky.Night < .5f)
                for (int f = 0; f < 4; f++)
                {
                    float t = now * 1.7f + f * 47, len = n + 30, run = t % len - 15; int lap = (int)(t / len); float dir = MeshData.Hash(f, lap) * 6.283f; var o = new Vector2(n / 2f + (MeshData.Hash(f + 9, lap) - .5f) * n * .7f, n / 2f + (MeshData.Hash(f + 19, lap) - .5f) * n * .7f); var fwd = new Vector2(Mathf.Sin(dir), Mathf.Cos(dir)); var side = new Vector2(fwd.Y, -fwd.X); int c = 5 + f % 3 * 2;
                    for (int i = 0; i < c; i++)
                    {
                        int row = (i + 1) / 2; var at = o + fwd * (run - n / 2f - row * .55f) + side * ((i % 2 * 2 - 1) * row * .5f + .1f * Mathf.Sin(now * .8f + i)); if (!Near(at.X, at.Y)) continue; float h = 5.2f + f * .5f + .15f * Mathf.Sin(now * 1.1f + i * 1.7f), beat = Mathf.Sin(now * 9 + i * 1.3f) * (Mathf.Sin(now * .7f + i) > -.3f ? .75f : .12f); var body = Pose(at.X, h, at.Y, dir);
                        bird.Add(body); birdWing.Add(body * new Transform3D(new Basis(Vector3.Back, beat), new Vector3(.02f, .01f, 0))); birdWing.Add(body * new Transform3D(new Basis(Vector3.Up, Mathf.Pi) * new Basis(Vector3.Back, beat), new Vector3(-.02f, .01f, 0)));
                    }
                }
            bird.Flush(); birdWing.Flush();
            if (distance < 26 && Sky.Night < .4f)
                foreach (var s in meadow)
                {
                    if (!Near(s.X, s.Y)) continue; float a = now * .5f + s.P, x = s.X + s.R * Mathf.Sin(a) + .2f * Mathf.Sin(a * 3.7f), y = s.Y + s.R * Mathf.Cos(a * .83f) + .2f * Mathf.Cos(a * 4.1f), h = land.Height(x, y) + .3f + .14f * Mathf.Sin(a * 2.9f), beat = .25f + .85f * Mathf.Abs(Mathf.Sin(now * 13 + s.P)); var body = Pose(x, h, y, a * 1.3f);
                    moth[s.V].Add(body * new Transform3D(new Basis(Vector3.Back, beat), Vector3.Zero)); moth[s.V].Add(body * new Transform3D(new Basis(Vector3.Up, Mathf.Pi) * new Basis(Vector3.Back, beat), Vector3.Zero));
                }
            foreach (var m in moth) m.Flush();
            if (Sky.Night > .5f && distance < 34)
                foreach (var s in dusk) { if (!Near(s.X, s.Y)) continue; float a = now * .35f + s.P, blink = Mathf.Sin(now * 1.6f + s.P * 3); if (blink < 0) continue; float x = s.X + s.R * Mathf.Sin(a), y = s.Y + s.R * Mathf.Cos(a * 1.2f); glow.Add(Pose(x, land.Height(x, y) + .35f + .25f * Mathf.Sin(a * 2.1f), y, 0, 0, blink)); }
            glow.Flush();
        }
    }
}

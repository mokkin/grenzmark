using System;
using System.IO;
using System.IO.Compression;
using Grenzmark.Art;
using Grenzmark.Sim;

/// <summary>Kleiner Software-Renderer, um Modelle ohne Unity-Lizenz ansehen zu können. Ersetzt keinen Test in Unity.</summary>
sealed class Preview
{
    readonly int W, H; readonly float[] z; readonly byte[] px; V3 eye, right, up, fwd; float focal;
    public Preview(int w, int h, V3 target, float dist, float yaw, float pitch, float fov = 35)
    {
        W = w; H = h; z = new float[w * h]; Array.Fill(z, 1e9f); px = new byte[w * h * 3];
        for (int i = 0; i < w * h; i++) { px[i * 3] = 150; px[i * 3 + 1] = 176; px[i * 3 + 2] = 190; }
        float y = yaw * MathF.PI / 180, p = pitch * MathF.PI / 180;
        fwd = new V3(MathF.Sin(y) * MathF.Cos(p), -MathF.Sin(p), MathF.Cos(y) * MathF.Cos(p)); eye = target - fwd * dist;
        right = V3.Cross(new V3(0, 1, 0), fwd).Normalized(); up = V3.Cross(fwd, right); focal = h / 2f / MathF.Tan(fov * MathF.PI / 360);
    }
    public void Draw(MeshData m, float x, float y, float zz, float yaw = 0)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); var L = new V3(-.45f, .8f, -.35f).Normalized();
        for (int i = 0; i < m.Pos.Count; i += 3)
        {
            var n = R(m.Nor[i]); V3 a = R(m.Pos[i]) + new V3(x, y, zz), b = R(m.Pos[i + 1]) + new V3(x, y, zz), d = R(m.Pos[i + 2]) + new V3(x, y, zz);
            if (V3.Dot(n, a - eye) > 0) continue;
            if (V3.Dot(V3.Cross(b - a, d - a), n) < -1e-6f) throw new Exception("Falsche Dreiecksrichtung");
            float l = .45f + .65f * Math.Max(0, V3.Dot(n, L)); var col = Rgb.Mix(Rgb.Mix(m.Col[i], m.Col[i + 1], .5f), m.Col[i + 2], .33f) * l;
            Tri(P(a), P(b), P(d), col);
        }
        V3 R(V3 v) => new V3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
    }
    V3 P(V3 v) { v = v - eye; float d = V3.Dot(v, fwd); return new V3(W / 2f + V3.Dot(v, right) * focal / d, H / 2f - V3.Dot(v, up) * focal / d, d); }
    void Tri(V3 a, V3 b, V3 c, Rgb col)
    {
        if (a.Z < .1f || b.Z < .1f || c.Z < .1f) return;
        int x0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), x1 = Math.Min(W - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)) + 1), y0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), y1 = Math.Min(H - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)) + 1);
        float ar = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); if (MathF.Abs(ar) < 1e-6f) return;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float px_ = x + .5f, py = y + .5f, u = ((b.X - px_) * (c.Y - py) - (b.Y - py) * (c.X - px_)) / ar, v = ((c.X - px_) * (a.Y - py) - (c.Y - py) * (a.X - px_)) / ar, w = 1 - u - v;
                if (u < 0 || v < 0 || w < 0) continue;
                float d = u * a.Z + v * b.Z + w * c.Z; int i = y * W + x; if (d >= z[i]) continue; z[i] = d;
                px[i * 3] = (byte)(col.R * 255); px[i * 3 + 1] = (byte)(col.G * 255); px[i * 3 + 2] = (byte)(col.B * 255);
            }
    }
    public void Draw(Model m, float x, float y, float zz, float yaw = 0)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
        foreach (var p in m.Parts) Draw(p.Mesh, x + p.Pivot.X * c + p.Pivot.Z * s, y + p.Pivot.Y, zz - p.Pivot.X * s + p.Pivot.Z * c, yaw);
    }
    public void Save(string f)
    {
        var raw = new MemoryStream(); for (int y = 0; y < H; y++) { raw.WriteByte(0); raw.Write(px, y * W * 3, W * 3); }
        var comp = new MemoryStream(); using (var d = new ZLibStream(comp, CompressionLevel.Optimal, true)) d.Write(raw.ToArray());
        using var o = File.Create(f); o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string t, byte[] d)
        {
            var b = new byte[d.Length + 4]; System.Text.Encoding.ASCII.GetBytes(t).CopyTo(b, 0); d.CopyTo(b, 4);
            uint crc = 0xffffffff; foreach (byte q in b) { crc ^= q; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; } crc = ~crc;
            o.Write(Be(d.Length)); o.Write(b); o.Write(Be((int)crc));
        }
        byte[] Be(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
        var h = new MemoryStream(); h.Write(Be(W)); h.Write(Be(H)); h.Write(new byte[] { 8, 2, 0, 0, 0 }); Chunk("IHDR", h.ToArray()); Chunk("IDAT", comp.ToArray()); Chunk("IEND", Array.Empty<byte>());
    }

    public static void Run()
    {
        Directory.CreateDirectory("out");
        var p = new Preview(1500, 1000, new V3(8, 0, 5), 21, 0, 45);
        Kind[] bs = { Kind.Hall, Kind.Barracks, Kind.Range, Kind.Stable, Kind.Workshop, Kind.Hut, Kind.Depot, Kind.Smithy, Kind.Field, Kind.Tower, Kind.Wall, Kind.Gate, Kind.Marker, Kind.Market };
        for (int i = 0; i < bs.Length; i++) p.Draw(Models.Build(bs[i], i % 4, (Faction)(i % 4)), 1 + (i % 5) * 3.8f - (i / 5) * .0f, 0, 9.5f - i / 5 * 3.9f, MathF.PI);
        p.Save("out/gebaeude.png");
        p = new Preview(1500, 700, new V3(4.6f, .4f, 0), 9, 0, 25);
        Kind[] us = { Kind.Healer, Kind.Thresher, Kind.Hammerer, Kind.Harpooner, Kind.Stalker, Kind.HorseArcher, Kind.SunRider, Kind.Ram };
        for (int i = 0; i < us.Length; i++) p.Draw(Models.Build(us[i], i, 0), i * 1.35f, 0, 0, 2.5f);
        Kind[] ns = { Kind.Tree, Kind.Tree, Kind.Tree, Kind.Berries, Kind.StoneRock, Kind.SilverRock };
        for (int i = 0; i < ns.Length; i++) p.Draw(Models.Build(ns[i], -1, 0, i), i * 1.35f + .5f, 0, 2.4f);
        p.Save("out/einheiten.png");
        var setup = Program.Setup(8, 11, MapType.Freiland); var w = new World(setup); while (w.Tick < 12500) { w.Step(null); w.Events.Clear(); }
        int busy = 0; for (int i = 0; i < 8; i++) if (!w.Players[i].Defeated && w.Players[i].Pop > w.Players[busy].Pop) busy = i;
        Scene(w, w.Players[busy].StartX, w.Players[busy].StartY, 30, "out/szene.png"); Scene(w, w.Size / 2, w.Size / 2, 130, "out/karte.png");
    }
    static void Scene(World w, float cx, float cy, float dist, string file)
    {
        var p = new Preview(1600, 900, new V3(cx, 0, cy), dist, 45, 48); var t = new Terrain(w); p.Draw(t.Build(), 0, 0, 0);
        void E(Entity e, float yaw) { if (dist < 60 && (MathF.Abs(e.X / 1024f - cx) > 32 || MathF.Abs(e.Y / 1024f - cy) > 32)) return; p.Draw(Models.Build(e.Kind, e.Owner, e.Owner < 0 ? 0 : w.Players[e.Owner].Faction, e.Id), e.X / 1024f, t.Height(e.X / 1024f, e.Y / 1024f), e.Y / 1024f, yaw); }
        foreach (var e in w.Nodes) E(e, 0); foreach (var e in w.Markers) E(e, 0); foreach (var e in w.Buildings) E(e, MathF.PI); foreach (var e in w.Units) E(e, e.Id);
        p.Save(file);
    }
}

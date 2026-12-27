using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Grenzmark.Art
{
    /// <summary>Fertiges Bauteil aus der Werkstatt: Ecken mit Richtung, Bildlage, vier freien Werten und auf Wunsch zwei Knochen; je drei Einträge in Tri sind ein Dreieck.</summary>
    public sealed class Piece
    {
        public string Name = ""; public V3 Low, High; public V3[] Pos = Array.Empty<V3>(), Nor = Array.Empty<V3>(); public (float u, float v)[] Uv = Array.Empty<(float, float)>();
        /// <summary>Vier Werte je Ecke; was sie bedeuten, legt die Werkstatt je Datei fest.</summary>
        public byte[] Col = Array.Empty<byte>(); public (byte a, byte b, float w)[] Skin = Array.Empty<(byte, byte, float)>();
        /// <summary>Lage in der Faltenkarte: ganzer Teil von f = Stofflage, Rest und g = Ort darin. Leer = ohne Karte.</summary>
        public (float f, float g)[] Fold = Array.Empty<(float, float)>(); internal Piece Rough; public ushort[] Tri = Array.Empty<ushort>();
        public (byte r, byte g, byte b, byte a) At(int i) => (Col[i * 4], Col[i * 4 + 1], Col[i * 4 + 2], Col[i * 4 + 3]);
    }

    /// <summary>Netze aus dem Ordner „formen“, entstanden in „Werkstatt“ (Aufbau siehe Werkstatt/netz.py).</summary>
    public static class Shapes
    {
        /// <summary>Holt den Inhalt einer Datei; das Spiel liest hier aus seinem Paket.</summary>
        public static Func<string, byte[]> Open = name =>
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) { string p = Path.Combine(d.FullName, "formen", name + ".netz"); if (File.Exists(p)) return File.ReadAllBytes(p); }
            throw new FileNotFoundException("Form fehlt: " + name);
        };
        static readonly Dictionary<string, Dictionary<string, Piece>> files = new Dictionary<string, Dictionary<string, Piece>>();

        public static Dictionary<string, Piece> All(string file) { lock (files) { if (!files.TryGetValue(file, out var d)) files[file] = d = Parse(Open(file)); return d; } }
        public static Piece Get(string file, string name) => All(file).TryGetValue(name, out var p) ? p : throw new KeyNotFoundException($"Form fehlt: {file}/{name}");
        public static bool Has(string file, string name) => All(file).ContainsKey(name);

        /// <summary>Grobe Fassung für entfernte Figuren, falls es eine gibt.</summary>
        public static Piece Rough(Piece p) => p.Rough;

        static Dictionary<string, Piece> Parse(byte[] packed)
        {
            using var z = new ZLibStream(new MemoryStream(packed), CompressionMode.Decompress); var all = new MemoryStream(); z.CopyTo(all); all.Position = 0; using var r = new BinaryReader(all);
            var o = new Dictionary<string, Piece>(); int count = r.ReadInt32();
            for (int k = 0; k < count; k++)
            {
                var p = new Piece { Name = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())) }; int n = r.ReadInt32(), m = r.ReadInt32(); V3 Three() => new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                p.Low = Three(); p.High = Three(); float u0 = r.ReadSingle(), v0 = r.ReadSingle(), u1 = r.ReadSingle(), v1 = r.ReadSingle(); int marks = r.ReadByte(); bool bones = (marks & 1) != 0; var w = p.High - p.Low;
                p.Pos = new V3[n]; for (int i = 0; i < n; i++) { float x = r.ReadUInt16() / 65535f, y = r.ReadUInt16() / 65535f, q = r.ReadUInt16() / 65535f; p.Pos[i] = new V3(p.Low.X + w.X * x, p.Low.Y + w.Y * y, p.Low.Z + w.Z * q); }
                p.Nor = new V3[n]; for (int i = 0; i < n; i++) { float x = r.ReadSByte(), y = r.ReadSByte(), q = r.ReadSByte(); p.Nor[i] = new V3(x, y, q).Normalized(); }
                p.Uv = new (float, float)[n]; for (int i = 0; i < n; i++) { float x = r.ReadUInt16() / 65535f, y = r.ReadUInt16() / 65535f; p.Uv[i] = (u0 + (u1 - u0) * x, v0 + (v1 - v0) * y); }
                p.Col = r.ReadBytes(n * 4); if (bones) { p.Skin = new (byte, byte, float)[n]; for (int i = 0; i < n; i++) { byte a = r.ReadByte(), b = r.ReadByte(); p.Skin[i] = (a, b, r.ReadByte() / 255f); } }
                if ((marks & 2) != 0) { int sheet = r.ReadByte(); p.Fold = new (float, float)[n]; for (int i = 0; i < n; i++) { float x = r.ReadUInt16() / 65535f, y = r.ReadUInt16() / 65535f; p.Fold[i] = (sheet + Math.Min(x, .9999f), y); } }
                p.Tri = new ushort[m]; for (int i = 0; i < m; i++) p.Tri[i] = r.ReadUInt16(); o[p.Name] = p;
            }
            foreach (var p in o.Values) if (o.TryGetValue(p.Name + "~", out var far)) p.Rough = far;
            return o;
        }
    }
}

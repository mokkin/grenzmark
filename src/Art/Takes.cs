using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace Grenzmark.Art
{
    /// <summary>
    /// Aufgenommene Bewegung eines Menschen: Haltungen in gleichen Abständen, dazwischen weich verbunden.
    /// Sie stammen aus frei verwendbaren Aufnahmen (mocap.cs.cmu.edu) und wurden in „Werkstatt/regungen.py“ auf die Maße der Figuren übertragen.
    /// </summary>
    public sealed class Take
    {
        const int Wide = 47;
        /// <summary>Die Reihe schließt sich (Gangart, Arbeitstakt) oder läuft einmal ab.</summary>
        public readonly bool Ring;
        /// <summary>Dauer in Sekunden. Gangarten: Weg eines Doppelschritts in Feldern und Anteil, den ein Fuß am Boden steht. Arbeit: Zahl der Takte. Hiebe: Sekunden bis zum Treffer. Fallen: Richtung in Grad.</summary>
        public readonly float Long, Way, Duty; readonly float[] key; readonly int count;
        /// <summary>Gesetzte Hiebe: Achse, um die das Werkzeug schwingt; danach richtet sich die Schneide.</summary>
        public V3 Side;
        /// <summary>Mittlere Haltung der ganzen Reihe.</summary>
        public readonly Stance Rest; public V3 R => Rest.R; public V3 L => Rest.L;

        Take(BinaryReader r)
        {
            count = r.ReadInt32(); Ring = r.ReadByte() != 0; Long = r.ReadSingle(); Way = r.ReadSingle(); Duty = r.ReadSingle(); key = new float[count * Wide];
            for (int i = 0; i < key.Length; i++) { int c = i % Wide; key[i] = r.ReadInt16() / (c >= 3 && c < 12 || c >= 18 && c < 22 || c == 46 ? 80f : 16000f); }
            Span<float> mean = stackalloc float[Wide]; mean.Clear(); for (int i = 0; i < key.Length; i++) mean[i % Wide] += key[i] / count; Rest = Read(mean);
        }

        Take(int n, bool ring, float length, float way, float duty, Func<float, Stance> at)
        {
            count = n; Ring = ring; Long = length; Way = way; Duty = duty; key = new float[n * Wide]; Span<float> mean = stackalloc float[Wide]; mean.Clear();
            for (int i = 0; i < n; i++) { Write(at(ring ? i / (float)n : i / (float)(n - 1)), key.AsSpan(i * Wide, Wide)); for (int c = 0; c < Wide; c++) mean[c] += key[i * Wide + c] / n; } Rest = Read(mean);
        }
        /// <summary>Reihe aus gesetzten statt aufgenommenen Haltungen; at liefert die Haltung zur Zeit 0 bis 1.</summary>
        public static Take Make(int n, bool ring, float length, float way, float duty, Func<float, Stance> at) => new Take(n, ring, length, way, duty, at);
        static void Write(in Stance s, Span<float> v)
        {
            static void T(Span<float> v, int i, V3 p) { v[i] = p.X; v[i + 1] = p.Y; v[i + 2] = p.Z; } T(v, 0, s.Hip); v[3] = s.HipP; v[4] = s.HipY; v[5] = s.HipR; v[6] = s.ChestP; v[7] = s.ChestY; v[8] = s.ChestR; v[9] = s.HeadP; v[10] = s.HeadY; v[11] = s.HeadR;
            T(v, 12, new V3(s.FootR.X * Act.Feet, s.FootR.Y, s.FootR.Z)); T(v, 15, new V3(s.FootL.X * Act.Feet, s.FootL.Y, s.FootL.Z)); v[18] = s.ToeR; v[19] = s.ToeL; v[20] = s.TurnR; v[21] = s.TurnL; T(v, 22, s.KR); T(v, 25, s.KL); T(v, 28, s.R); T(v, 31, s.L); T(v, 34, s.RD); T(v, 37, s.LD); T(v, 40, s.ER); T(v, 43, s.EL); v[46] = s.Tilt;
        }

        /// <summary>Haltung zur Zeit t: 0 bis 1 über die ganze Reihe.</summary>
        public Stance At(float t) { Span<float> v = stackalloc float[Wide]; v.Clear(); Add(v, t, 1); return Read(v); }
        /// <summary>Zwei Reihen im gleichen Takt gemischt.</summary>
        public static Stance At(Take a, Take b, float t, float mix) { if (mix <= .001f) return a.At(t); if (mix >= .999f) return b.At(t); Span<float> v = stackalloc float[Wide]; v.Clear(); a.Add(v, t, 1 - mix); b.Add(v, t, mix); return Read(v); }
        void Add(Span<float> o, float t, float w)
        {
            float x = Ring ? (t - MathF.Floor(t)) * count : Math.Clamp(t, 0, 1) * (count - 1); int i = Math.Min((int)x, count - 1); float u = x - i, u2 = u * u, u3 = u2 * u;
            int K(int j) => (Ring ? ((j % count) + count) % count : Math.Clamp(j, 0, count - 1)) * Wide; int a = K(i - 1), b = K(i), c = K(i + 1), d = K(i + 2);
            float wa = w * (-.5f * u3 + u2 - .5f * u), wb = w * (1.5f * u3 - 2.5f * u2 + 1), wc = w * (-1.5f * u3 + 2 * u2 + .5f * u), wd = w * (.5f * u3 - .5f * u2); var k = key;
            for (int q = 0; q < Wide; q++) o[q] += wa * k[a + q] + wb * k[b + q] + wc * k[c + q] + wd * k[d + q];
        }
        static Stance Read(ReadOnlySpan<float> v)
        {
            static V3 T(ReadOnlySpan<float> v, int i) => new V3(v[i], v[i + 1], v[i + 2]); static V3 Wide1(V3 p) => new V3(p.X / Act.Feet, p.Y, p.Z);
            return new Stance
            {
                Hip = T(v, 0), HipP = v[3], HipY = v[4], HipR = v[5], ChestP = v[6], ChestY = v[7], ChestR = v[8], HeadP = v[9], HeadY = v[10], HeadR = v[11], FootR = Wide1(T(v, 12)), FootL = Wide1(T(v, 15)), ToeR = v[18], ToeL = v[19], TurnR = v[20], TurnL = v[21],
                KR = T(v, 22), KL = T(v, 25), R = T(v, 28), L = T(v, 31), RD = T(v, 34), LD = T(v, 37), ER = T(v, 40), EL = T(v, 43), Tilt = v[46], Fix = 1
            };
        }

        static Dictionary<string, Take> all; static readonly object door = new object();
        public static Take Get(string name)
        {
            lock (door)
            {
                if (all == null)
                {
                    using var z = new ZLibStream(new MemoryStream(Shapes.Open("regungen")), CompressionMode.Decompress); var m = new MemoryStream(); z.CopyTo(m); m.Position = 0; using var r = new BinaryReader(m);
                    var d = new Dictionary<string, Take>(); int n = r.ReadInt32(); for (int i = 0; i < n; i++) { string s = System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); d[s] = new Take(r); } all = d;
                }
                return all.TryGetValue(name, out var t) ? t : throw new KeyNotFoundException("Regung fehlt: " + name);
            }
        }
        public static IEnumerable<string> Names { get { Get("gehen"); return all.Keys; } }
    }
}

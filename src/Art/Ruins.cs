using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Schutthaufen eingestürzter Bauwerke.</summary>
    public static partial class Models
    {
        /// <summary>Was von einem Bauwerk übrig bleibt: 0 Steine, 1 Balken und Putz, 2 Pfähle, -1 nichts.</summary>
        public static int RubbleOf(Kind k)
        {
            switch (k)
            {
                case Kind.Wall: case Kind.Gate: case Kind.Bastion: case Kind.Stair: case Kind.Tower: case Kind.Fortress: case Kind.Abbey: case Kind.Wonder: return 0;
                case Kind.Palisade: case Kind.Tunnel: return 2;
                case Kind.Harbor: case Kind.Weir: return -1;     // davon treiben nur Trümmer auf dem Wasser
                default: return k.Structure() && !Defs.Get(k).Work && !Defs.Get(k).Tilled && k != Kind.Brazier && k != Kind.Cauldron && k != Kind.Drawbridge ? 1 : -1;
            }
        }
        static float RubbleTop(int size, int stuff) => (stuff == 0 ? .2f : stuff == 1 ? .13f : .06f) * (.8f + .2f * size);
        /// <summary>Höhe des Haufens an einer Stelle, gemessen von seiner Mitte: So hoch steht, wer darüber steigt.</summary>
        public static float RubbleAt(int size, int stuff, float x, float z)
        {
            float r = size * .5f + .14f, q = MathF.Cbrt(MathF.Pow(MathF.Abs(x / r), 3) + MathF.Pow(MathF.Abs(z / r), 3)); if (q >= 1) return 0; q = 1 - q; return RubbleTop(size, stuff) * MathF.Min(1, q * q * (3 - 2 * q) * 1.5f);
        }
        public static MeshData Rubble(int size, int stuff, int seed)
        {
            var b = new MeshData(); float reach = size * .5f + .2f; float H(int i, int j) => MeshData.Hash(seed * 97 + i, j + stuff * 13); float Rough(float x, float z) => .5f + .25f * MathF.Sin(x * 11 + seed) * MathF.Cos(z * 9 + seed * 2) + .25f * MathF.Sin(x * 23 + z * 17 + seed * 5);
            float Top(float x, float z) => RubbleAt(size, stuff, x, z) * (.75f + .35f * Rough(x, z)); var dust = stuff == 0 ? new Rgb(0x958B7B, Mat.Dirt) : stuff == 1 ? new Rgb(0x71604A, Mat.Dirt) : new Rgb(0x6B5338, Mat.Dirt); int n = 6 + 5 * size;
            b.At(0, 0, 0).Relief(n, n, (u, v) => { float x = (u - .5f) * 2 * reach, z = (v - .5f) * 2 * reach; float q = MathF.Pow(MathF.Pow(MathF.Abs(x) / reach, 2.6f) + MathF.Pow(MathF.Abs(z) / reach, 2.6f), 1 / 2.6f), out_ = Math.Clamp((q - .74f) / .26f, 0, 1); return P(x, Top(x, z) - .035f + .02f * Rough(x * 1.7f, z * 1.7f) - .2f * out_ * out_ * (.35f + 1.3f * Rough(x * .5f, z * .5f)), z); }, (u, v) => dust * (.82f + .3f * Rough(u * 5, v * 5)));
            // Zufälliger Ort auf dem Haufen, zur Mitte hin dichter
            V3 Spot(int i, float wide) { float x = (H(i, 1) + H(i, 2) - 1) * wide, z = (H(i, 3) + H(i, 4) - 1) * wide; return P(x, Top(x, z), z); }
            int area = size * size; float half = size * .5f; var stone = new Rgb(0xA9A296, Mat.Rock);
            void Stones(int count, float from, float to, int k) { for (int i = 0; i < count; i++) { var p = Spot(k + i, half * 1.25f); float w = from + (to - from) * H(k + i, 5) * H(k + i, 6); b.At(p.X, p.Y - w * .32f, p.Z, 360 * H(k + i, 7), 44 * (H(k + i, 8) - .5f)).Block(w * (1 + .5f * H(k + i, 9)), w * .72f, w * .85f, stone * (.78f + .34f * H(k + i, 10)), k + i, .2f); } }
            void Timbers(int count, float len, float thick, Rgb c, int k) { for (int i = 0; i < count; i++) { var p = Spot(k + i, half); float a = 6.283f * H(k + i, 7), l = len * (.55f + .45f * H(k + i, 5)), dx = MathF.Cos(a) * l / 2, dz = MathF.Sin(a) * l / 2, up = .3f * l * (H(k + i, 8) - .35f); float y = p.Y + thick * .4f; b.At(0, 0, 0).Beam(P(p.X - dx, MathF.Max(thick * .4f, y - up * .5f), p.Z - dz), P(p.X + dx, MathF.Max(thick * .4f, y + up), p.Z + dz), thick, thick * .9f, c * (.7f + .4f * H(k + i, 9))); } }
            if (stuff == 0)
            {
                Stones(20 * area, .1f, .3f, 0); Stones(16 * area, .04f, .09f, 300); Timbers(1 + area, .55f, .05f, DarkWood, 600);
                // Noch zusammenhängende Brocken der Mauer
                for (int i = 0; i < 1 + size; i++) { var p = Spot(700 + i, half * .7f); b.At(p.X, p.Y - .07f, p.Z, 360 * H(i, 40), 18 + 16 * H(i, 41)).Box(.3f + .12f * H(i, 42), .2f, .26f, Stone * .92f, .93f); }
            }
            else if (stuff == 1)
            {
                Timbers(9 * area, .75f, .06f, DarkWood, 0); Timbers(8 * area, .5f, .03f, Wood, 100); Stones(4 * area, .07f, .16f, 300);
                for (int i = 0; i < 6 * area; i++) { var p = Spot(400 + i, half); b.At(p.X, p.Y, p.Z, 360 * H(400 + i, 7), 24 * (H(400 + i, 8) - .5f)).Block(.12f + .1f * H(400 + i, 5), .028f, .1f + .07f * H(400 + i, 6), new Rgb(0xCFC3AC, Mat.Plaster) * (.7f + .3f * H(400 + i, 9)), i, .3f); }
                for (int i = 0; i < 4 * area; i++) { var p = Spot(500 + i, half); b.At(p.X, p.Y, p.Z, 360 * H(500 + i, 7)).Blob(.12f, .035f, .09f, new Rgb(0xA98D52, Mat.Straw) * (.75f + .3f * H(500 + i, 9)), i, .35f, 8); }
            }
            else
            {
                for (int i = 0; i < 6; i++) { var p = Spot(i, half * .8f); float a = 6.283f * H(i, 7), l = .4f + .3f * H(i, 5); var dir = P(MathF.Cos(a), .12f * (H(i, 8) - .3f), MathF.Sin(a)); var c = new Rgb(0x7C5C40, Mat.Bark) * (.8f + .3f * H(i, 9)); var from = P(p.X, p.Y + .035f, p.Z) - dir * (l / 2); b.At(0, 0, 0).Limb(from, from + dir * l, .045f, .042f, c, 7); b.Limb(from + dir * l, from + dir * (l + .1f), .042f, .006f, Wood * 1.1f, 7); }
                Timbers(3, .35f, .025f, Wood, 60); Stones(4, .05f, .1f, 80);
            }
            return b;
        }
    }
}

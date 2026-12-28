using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    static partial class Models
    {
        /// <summary>Schauplatte der Völkertafel, oben auf Höhe 0: Rasen in einem Kranz aus Randsteinen, davor Pflaster. pond: rechts ein Teich für das Schiff.</summary>
        public static MeshData Stand(bool pond)
        {
            const float A = 8.7f, D = 5.15f; var b = new MeshData(); var rock = new Rgb(0x8B877C, Mat.Rock); var grass = new Rgb(0x7F9C4E, Mat.Grass);
            b.At(0, -.62f, 0).Lathe(72, rock * .7f, A - .1f, D - .1f, (0, 0), (1, 0), (1, .5f)); b.At(0, 0, 0).Lathe(72, grass, A - .1f, D - .1f, (1, -.05f), (.97f, 0), (0, .012f));
            // Randsteine in gleichem Abstand auf der Ellipse
            const int fine = 720; var length = new float[fine + 1]; V3 On(float a) => new V3(MathF.Cos(a) * A, 0, MathF.Sin(a) * D); for (int i = 0; i < fine; i++) length[i + 1] = length[i] + (On((i + 1) * MathF.PI * 2 / fine) - On(i * MathF.PI * 2 / fine)).Length();
            const int stones = 58; int at = 0; for (int i = 0; i < stones; i++)
            {
                float want = length[fine] * i / stones; while (length[at + 1] < want) at++; float a = at * MathF.PI * 2 / fine; var p = On(a); float yaw = MathF.Atan2(MathF.Cos(a) / A, MathF.Sin(a) / D) * 180 / MathF.PI, h = MeshData.Hash(i, 61);
                b.At(p.X, -.66f, p.Z, yaw).Block(length[fine] / stones * .97f, .7f + .07f * h, .42f, rock * (.86f + .3f * h), i + 300, .05f); b.At(p.X * 1.012f, -.78f, p.Z * 1.012f, yaw).Block(length[fine] / stones * 1.01f, .2f, .58f, rock * (.74f + .2f * MeshData.Hash(i, 62)), i + 400, .04f);
            }
            Paving(b, -6.9f, -3.1f, pond ? 2.2f : 6.9f, -2.35f, 88, .42f);
            if (pond)
            {
                var sand = new Rgb(0xC2AB7E, Mat.Dirt); b.At(5.05f, 0, -.55f).Lathe(48, sand, 1, .86f, (2.86f, -.03f), (2.7f, .035f), (2.5f, .05f), (2.36f, .0f)); b.At(5.05f, 0, -.55f).Lathe(48, new Rgb(.040f, .086f, .080f, Mat.Water), 1, .86f, (2.46f, .018f), (0, .019f));
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = 2.62f + .2f * MeshData.Hash(i, 63); b.At(5.05f + MathF.Cos(a) * r, -.03f, -.55f + MathF.Sin(a) * r * .86f, i * 50).Block(.22f + .16f * MeshData.Hash(i, 64), .16f, .2f, rock * (.9f + .3f * MeshData.Hash(i, 65)), i + 500, .16f); }
                for (int i = 0; i < 7; i++) { float a = 1.1f + i * .16f, r = 2.52f; float x = 5.05f + MathF.Cos(a) * r, z = -.55f + MathF.Sin(a) * r * .86f; for (int k = 0; k < 4; k++) { float q = MeshData.Hash(i * 5 + k, 66) - .5f, s = MeshData.Hash(i * 5 + k, 67) - .5f, h = .3f + .22f * MeshData.Hash(i * 5 + k, 68); b.At(0, 0, 0).Limb(new V3(x + q * .2f, 0, z + s * .2f), new V3(x + q * .5f, h, z + s * .5f), .012f, .005f, new Rgb(0x6E8C3E), 4); } }
            }
            foreach (var (x, z, r) in new[] { (-7.3f, 1.3f, .3f), (-6.9f, 1.9f, .24f), (-2.75f, 1.9f, .26f), (2.75f, 2.4f, .28f), (-3.1f, 2.6f, .34f), (7.5f, 1.2f, .26f) }) if (!pond || x < 2 || z > 1.9f) Bush(b, x, z, r, (int)(x * 7) + 90);
            return b;
        }
    }
}

using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Wo die Besatzung oben auf Wachturm und Feste steht und wie sie dorthin kommt: durch eine Bodenluke oder aus dem Eckturm auf die Ringmauer.</summary>
    public static partial class Models
    {
        static readonly (float X, float Y, float Z, float W)[] onTower = Round(5, .46f), onFortress =
        {
            (0, 1.84f, 1.49f, 0), (-.47f, 1.84f, 1.47f, -14), (.47f, 1.84f, 1.47f, 14), (1.40f, 1.37f, .05f, 90), (-1.40f, 1.37f, .05f, -90), (0, 1.37f, -1.40f, 180),
            (1.40f, 1.37f, .62f, 80), (-1.40f, 1.37f, .62f, -80), (1.40f, 1.37f, -.55f, 100), (-1.40f, 1.37f, -.55f, -100), (.56f, 1.37f, -1.40f, 170), (-.56f, 1.37f, -1.40f, -170)
        };
        static (float, float, float, float)[] Round(int n, float r) { var l = new (float, float, float, float)[n]; for (int i = 0; i < n; i++) { float a = (i % 2 == 0 ? i / 2 : -(i + 1) / 2) * MathF.PI * 2 / n; l[i] = (MathF.Sin(a) * r, TowerTop, MathF.Cos(a) * r, a * 57.296f); } return l; }
        /// <summary>Plätze der Besatzung auf Wachturm und Feste in der Reihenfolge, in der sie besetzt werden: rechts, Höhe, vorn, Blickrichtung zur Vorderseite. Unter dem Dach der Markthalle sieht man niemanden.</summary>
        public static (float X, float Y, float Z, float W)[] Lookouts(Kind k) => k == Kind.Tower ? onTower : k == Kind.Fortress ? onFortress : Array.Empty<(float, float, float, float)>();

        /// <summary>Halbe Weite der Luke; Höhe des Ringwegs der Feste; Türen der Ecktürme: Abstand von der Mitte der Feste und Mitte der Öffnung; Weg an der Innenkante entlang.</summary>
        public const float HatchHalf = .1f; const float RingTop = 1.37f, ExitAt = 1.035f, ExitMid = 1.40f, InnerEdge = 1.27f;
        // Auf dem Wachturm liegt die Luke hinter den Dachstützen, auf dem Torhaus der Feste zwischen zwei Plätzen
        static readonly V3 towerHatch = new V3(0, TowerTop, -.255f), gateHatch = new V3(.235f, 1.84f, 1.39f);
        /// <summary>Weg an den Platz. Er beginnt in der Luke, durch die man heraufsteigt (hatch), oder hinter der Tür eines Eckturms. exit zählt die Ausgänge, denn durch jeden passt nur einer auf einmal; around = aus dem anderen Eckturm.</summary>
        public static V3[] Ascent(Kind k, int post, out bool hatch, out int exit, bool around = false)
        {
            var p = Lookouts(k)[post]; var stand = P(p.X, p.Y, p.Z); exit = 0; hatch = k == Kind.Tower || post < 3;
            if (k == Kind.Tower)
            {
                // Um die Dachstützen in der Mitte herum
                float end = MathF.Atan2(p.X, -p.Z); int n = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(end) / .7f)); var l = new V3[n + 1]; l[0] = towerHatch; for (int i = 1; i < n; i++) l[i] = P(MathF.Sin(end * i / n) * .30f, TowerTop, -MathF.Cos(end * i / n) * .30f); l[n] = stand; return l;
            }
            if (hatch) return post == 1 ? new[] { gateHatch, P(.05f, p.Y, 1.34f), P(-.25f, p.Y, 1.36f), stand } : new[] { gateHatch, stand };
            bool side = MathF.Abs(p.X) > 1.3f; int sx = p.X >= 0 ? 1 : -1, sz = p.Z >= 0 ? 1 : -1; if (around) { if (side) sz = -sz; else sx = -sx; } V3 At(float along, float across) => side ? P(sx * across, RingTop, sz * along) : P(sx * along, RingTop, sz * across);
            exit = side ? sx * sz > 0 ? sx > 0 ? 1 : 2 : sx > 0 ? 3 : 4 : sx > 0 ? 5 : 6; return new[] { At(ExitAt + .14f, ExitMid), At(ExitAt - .12f, InnerEdge), At(MathF.Abs(side ? p.Z : p.X) + .12f, InnerEdge), stand };
        }

        /// <summary>Steht dort auf der Ringmauer der Vorbau, in dem ein Wehrgang endet? x und z im Maß der Feste, ties nach <see cref="Ties"/>, yaw nach <see cref="Front"/>.</summary>
        public static bool Porched(long ties, float yaw, float x, float z)
        {
            if (ties == 0) return false; float s = MathF.Sin(yaw / Deg), c = MathF.Cos(yaw / Deg), dx = x * c + z * s, dy = z * c - x * s; for (int d = 0; d < 4; d++) for (int i = 1; i < 3; i++) if ((ties >> 2 * (d * 4 + i) & 3) != 0 && (d < 2 ? dx * DX[d] : dy * DY[d]) > 1.1f && MathF.Abs((d < 2 ? dy : dx) - i + 1.5f) < .4f) return true; return false;
        }
        /// <summary>Kann dieser Platz auf der Feste nicht besetzt werden? Auf dem Torhaus zählt auch, ob die Luke frei ist.</summary>
        public static bool Blocked(long ties, float yaw, int post) => Porched(ties, yaw, onFortress[post].X, onFortress[post].Z) || post < 3 && Porched(ties, yaw, gateHatch.X, gateHatch.Z);
        /// <summary>Muss man aus dem anderen Eckturm kommen, weil auf dem kurzen Weg ein Vorbau steht? Das betrifft nur die Plätze in der Mitte einer Seite.</summary>
        public static bool Detour(long ties, float yaw, int post) => post is 3 or 4 ? Porched(ties, yaw, onFortress[post].X, .5f) && !Porched(ties, yaw, onFortress[post].X, -.5f) : post == 5 && Porched(ties, yaw, .5f, onFortress[post].Z) && !Porched(ties, yaw, -.5f, onFortress[post].Z);

        /// <summary>Bodenluke mit Rahmen, dunklem Schacht und hochgeklapptem Deckel, der nach hinten lehnt.</summary>
        static void Hatch(MeshData b, Style s, V3 at, float lean, int seed)
        {
            const float H = HatchHalf; MeshData L(float x, float z) => b.At(at.X + x, at.Y, at.Z + z); L(0, 0).Box(H * 2, .014f, H * 2, Dark * .12f); foreach (int q in new[] { -1, 1 }) { L(q * (H + .012f), 0).Box(.026f, .030f, H * 2 + .05f, s.Timber * .92f); L(0, q * (H + .012f)).Box(H * 2, .028f, .026f, s.Timber * .98f); }
            b.At(0, 0, 0); float up = MathF.Sqrt(1 - lean * lean); V3 Lid(float x, float u, float o) => P(at.X + x, at.Y + .022f + u * up + o * lean, at.Z - H - .02f - u * lean + o * up); for (int i = -1; i < 2; i++) b.Beam(Lid(i * .067f, 0, 0), Lid(i * .067f, .19f, 0), .063f, .018f, s.Timber * (1.06f + .18f * MeshData.Hash(seed, i + 1)));
            foreach (float u in new[] { .045f, .145f }) b.Beam(Lid(-.092f, u, .015f), Lid(.092f, u, .015f), .016f, .024f, s.Timber * .8f);
        }
        /// <summary>Türen aus den Ecktürmen der Feste auf die Ringmauer.</summary>
        static void Exits(MeshData b, Style s)
        {
            float face = -(ExitAt - (s.Manner == Manner.Plain ? 0 : .042f)); foreach (int q in new[] { -1, 1 }) { Archway(b, s, 3, q * ExitMid, RingTop, face, .66f, 3 + q, false); Archway(b, s, 2, q * ExitMid, RingTop, face, .70f, 7 + q, false); Archway(b, s, q > 0 ? 1 : 0, -ExitMid, RingTop, face, .70f, 11 + q, false); }
        }
    }
}

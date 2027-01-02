using System;

namespace Grenzmark.Art
{
    /// <summary>
    /// Arme: Die Hand kommt dorthin, wo sie gebraucht wird, aber nur so weit, wie ein Mensch reicht, und nie hinter oder in den eigenen Leib.
    /// Der Ellbogen liegt, wo er bei dieser Handlage natürlich hängt; die Faust knickt am Schaft nicht ab.
    /// Alles ist im Raum des aufrechten Oberkörpers beschrieben (Schultern auf Höhe .553), links gespiegelt.
    /// </summary>
    public sealed partial class Act
    {
        static readonly float[] sideways = { -.20f, -.10f, -.05f, 0, .05f, .085f, .115f, .15f, .20f, .26f, .35f }, upward = { .30f, .38f, .46f, .56f, .62f, .70f, .80f };
        /// <summary>So weit hinten darf eine Hand höchstens liegen: je Höhe (Zeile) und Abstand von der Mitte nach außen (Spalte). Vor dem Bauch liegt sie davor, neben der Hüfte darf sie zurückschwingen.</summary>
        static readonly float[,] behind =
        {
            { .05f, .085f, .095f, .10f, .095f, .06f, -.09f, -.13f, -.14f, -.14f, -.12f },
            { .05f, .095f, .105f, .11f, .105f, .08f, -.02f, -.08f, -.12f, -.14f, -.12f },
            { .05f, .095f, .110f, .115f, .11f, .09f, .04f, -.01f, -.06f, -.12f, -.12f },
            { .05f, .085f, .105f, .11f, .105f, .09f, .05f, .00f, -.05f, -.10f, -.12f },
            { .04f, .065f, .080f, .085f, .075f, .05f, .01f, -.02f, -.05f, -.09f, -.11f },
            { .03f, .040f, .080f, .105f, .08f, .02f, -.02f, -.04f, -.07f, -.09f, -.11f },
            { -.02f, -.02f, -.02f, -.02f, -.02f, -.02f, -.03f, -.04f, -.06f, -.08f, -.10f },
        };
        static float Hindmost(float x, float y)
        {
            static int Spot(float[] at, float v, out float t) { int i = 0; while (i < at.Length - 2 && v > at[i + 1]) i++; t = Math.Clamp((v - at[i]) / (at[i + 1] - at[i]), 0, 1); return i; }
            int i = Spot(sideways, x, out float u), j = Spot(upward, y, out float v); return Lerp(Lerp(behind[j, i], behind[j, i + 1], u), Lerp(behind[j + 1, i], behind[j + 1, i + 1], u), v);
        }
        /// <summary>Armlänge von der Schulter bis zur Griffmitte und wie nah die Faust der Schulter kommt.</summary>
        const float ArmSpan = .300f, ArmFold = .098f;
        /// <summary>Nächste Lage, die ein Arm zwanglos erreicht; loose = 1 lässt die Hand hinter den Rücken greifen (Köcher, Gürtel).</summary>
        static V3 Within(V3 p, float side, float loose = 0)
        {
            const float Soft = .02f; float x = p.X * side, y = p.Y, z = p.Z, least = Hindmost(x, y) - .4f * loose; if (z < least + Soft) z = least + Soft * MathF.Exp((z - least - Soft) / Soft);
            var d = P(x - .094f, y - .553f, z); float l = d.Length(); if (l < ArmFold) d = (d + P(.1f, -.3f, 1) * ((ArmFold - l) * 1.1f)).Normalized() * ArmFold; else if (l > ArmSpan + .018f) d *= (ArmSpan + .018f) / l; return P((d.X + .094f) * side, d.Y + .553f, d.Z);
        }
        /// <summary>Ein Schaft in beiden Händen: Er rückt und dreht sich, bis beide Hände zwanglos hinreichen. two = Abstand der linken Hand von der rechten, am Schaft entlang gemessen.</summary>
        static void Grasp(in Xf chest, ref V3 right, ref V3 way, float two, out V3 left)
        {
            var inv = chest.Inv(); V3 a = inv.Dir(way).Normalized(), r = inv.At(right), l = r + a * two; float gap = MathF.Abs(two), sign = MathF.Sign(two);
            for (int k = 0; k < 5; k++)
            {
                V3 nr = Within(r, 1), nl = Within(l, -1); var mid = (nr + nl) * .5f; if (gap > .07f) { var d = nl - nr; if (d.Length() > .02f) a = d.Normalized() * sign; } r = mid - a * (two * .5f); l = mid + a * (two * .5f);
            }
            right = chest.At(r); left = chest.At(l); way = chest.Dir(a);
        }
        // Zeigt vom Arm zum Ellbogen: angepasst an 40 000 Armhaltungen aus den Aufnahmen; Beiträge von 1, x, y, z, xx, yy, xy, xz, yz, xxx, yyy, xyy, yyz, xyz der Richtung Schulter-Hand
        static readonly V3[] hang2 =
        {
            P(.78f, -.36f, .03f), P(-.29f, -.67f, -.44f), P(.13f, .19f, .75f), P(-.16f, -.32f, -.17f), P(-.67f, -.35f, .22f), P(-.30f, .54f, -.06f), P(.83f, -.40f, .05f),
            P(.40f, .68f, -.16f), P(-.05f, .27f, .11f), P(.16f, .45f, -.03f), P(-.01f, -.33f, .07f), P(-.24f, .45f, .13f), P(-.13f, -.85f, .36f), P(-.45f, .19f, .19f),
        };
        /// <summary>Wohin der Ellbogen zeigt, wenn die Hand von der Schulter aus in Richtung d liegt (x nach außen).</summary>
        static V3 Elbow(V3 d)
        {
            float x = d.X, y = d.Y, z = d.Z; var w = hang2; var p = w[0] + w[1] * x + w[2] * y + w[3] * z + w[4] * (x * x) + w[5] * (y * y) + w[6] * (x * y) + w[7] * (x * z) + w[8] * (y * z) + w[9] * (x * x * x) + w[10] * (y * y * y) + w[11] * (x * y * y) + w[12] * (y * y * z) + w[13] * (x * y * z);
            p -= d * V3.Dot(p, d); return p.Length() < .05f ? P(.5f, -.6f, -.4f) : p.Normalized();
        }
        /// <summary>Faust um einen Schaft: Zeigt der Schaft am Unterarm entlang, liegt er schräg in der Hand, statt dass das Gelenk abknickt. along = Unterarm zur Hand hin, thumb = wohin der Daumen ohne Schaft zeigte.</summary>
        static Xf Clasp(V3 shaft, V3 along, V3 thumb)
        {
            float c = V3.Dot(shaft, along); thumb = (thumb - along * V3.Dot(thumb, along)).Normalized(); var ideal = (shaft - along * c + thumb * (.25f * c * c * c * c)).Normalized(); float off = MathF.Acos(Math.Clamp(V3.Dot(shaft, ideal), -1, 1)), turn = .785f * (1 - MathF.Exp(-1.15f * off / .785f));
            var z = off < .01f ? shaft : (shaft * (MathF.Sin(off - turn) / MathF.Sin(off)) + ideal * (MathF.Sin(turn) / MathF.Sin(off))).Normalized(); return Xf.Look(z, along * -1);
        }
        /// <summary>Ein Arm: grip = Griffmitte, dir = Richtung des Schafts, up = Oberseite dessen, was die Hand hält (null = nach dem Unterarm, kürzer als 1 = anteilig), hint = Ellbogen nach der Aufnahme, tied = am Unterarm festgeschnallt wie ein Schild.</summary>
        void Arm(Rig r, int o, int side, in Xf chest, V3 grip, V3 dir, V3 up, V3 hint = default, bool tied = false)
        {
            var J = r.Joint; int a = o + (side > 0 ? Bones.ArmR : Bones.ArmL); V3 g = P(Bones.Grip.X * side, Bones.Grip.Y, Bones.Grip.Z), q = chest.Inv().At(grip) - J[a]; float l1 = (J[a + 1] - J[a]).Length(), l2 = (J[a + 2] - J[a + 1]).Length();
            // Das Schulterblatt geht mit: hebt sich mit dem Arm und schiebt sich beim Ausgreifen vor
            V3 sh = chest.At(J[a] + P(-side * .010f * S01(.02f, .22f, -q.X * side), .020f * S01(.04f, .28f, q.Y), .016f * S01(.15f, .30f, q.Z))), far = grip - sh; float over = far.Length() - (l1 + l2 + .026f); if (over > 0) sh += far.Normalized() * MathF.Min(over, .03f);
            dir = dir.Normalized(); var h = Xf.Id; V3 wrist = grip, el = grip, en = grip, ax = P(1, 0, 0);
            for (int k = 0; k < 4; k++)
            {
                var d = chest.Inv().Dir(wrist - sh).Normalized(); var e = Elbow(P(d.X * side, d.Y, d.Z)); var pole = chest.Dir(P(e.X * side, e.Y, e.Z));
                if (V3.Dot(hint, hint) > .01f)
                {
                    // Die Aufnahme darf den Ellbogen verschieben, aber nicht verdrehen
                    var axis = chest.Dir(d); var want = hint - axis * V3.Dot(hint, axis); if (want.Length() > .15f * hint.Length()) { want = want.Normalized(); float turn = MathF.Atan2(V3.Dot(V3.Cross(pole, want), axis), V3.Dot(pole, want)); turn = .6f * MathF.Tanh(turn / .6f) * MathF.Min(1, hint.Length()); pole = pole * MathF.Cos(turn) + V3.Cross(axis, pole) * MathF.Sin(turn); }
                }
                Bend(sh, wrist, l1, l2, pole, out el, out en, out ax); var along = (en - el).Normalized(); V3 thumb = V3.Cross(ax, along) * -1; if (V3.Dot(thumb, pole) > 0) thumb *= -1;
                h = tied ? Xf.Look(thumb, along * -1) : Clasp(dir, along, thumb); wrist = grip + h.Dir(J[a + 2] - g);
            }
            Bend(sh, wrist, l1, l2, V3.Cross(ax, wrist - sh), out el, out en, out ax); h.O = en + h.Dir(g - J[a + 2]); var fist = h * Xf.Move(g * -1);
            // Was die Hand hält, folgt genau der Vorgabe; die Faust darum herum ihrem eigenen Gelenk
            float told = MathF.Min(1, up.Length()); var held = Xf.Look(dir, ((el - en).Normalized() + P(0, .22f, 0) + (side > 0 ? lay : default)) * (1 - told) + up); held.O = h.O; Skin[a + 2] = held * Xf.Move(g * -1); int f = o == r.Man ? r.Fist : r.MateFist; if (f >= 0) Skin[f + (side > 0 ? 0 : 1)] = fist;
            // Drehung der Hand verteilt sich auf den Unterarm
            Skin[a] = Bone(sh, el, ax, J[a], J[a + 1], P(1, 0, 0)); var tw = V3.Mix(ax, V3.Dot(h.X, ax) < 0 ? h.X * -1 : h.X, .5f); Skin[a + 1] = Bone(el, en, tw, J[a + 1], J[a + 2], P(1, 0, 0));
        }
    }
}

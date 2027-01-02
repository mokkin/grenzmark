using System;
using System.Collections.Generic;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Zieht die Menschen an: Körper, Haar, Kleider und Rüstung aus der Kleiderkammer (formen/leute.netz, entstanden in „Werkstatt“).</summary>
    public static partial class Models
    {
        static Piece Stock(string name) => Shapes.Get("leute", name);
        static readonly Rgb Mailed = new Rgb(0x8C949A, Mat.Mail), Strapped = new Rgb(0x6B4630, Mat.Leather), Waxed = new Rgb(0x8A5E3A, Mat.Leather), Woad = new Rgb(0x4E6272, Mat.Wool), Undyed = new Rgb(0xA89878, Mat.Wool), Umber = new Rgb(0x7A5E44, Mat.Wool), Lichen = new Rgb(0x7E7C5A, Mat.Wool);
        /// <summary>Haarfarben: braun, blond, dunkel, rot, grau, hellbraun.</summary>
        static readonly Rgb[] Tresses = { new Rgb(0x6B4A33, Mat.Hair), new Rgb(0xC49C66, Mat.Hair), new Rgb(0x453A34, Mat.Hair), new Rgb(0x9C5838, Mat.Hair), new Rgb(0xB8B2A6, Mat.Hair), new Rgb(0x94704A, Mat.Hair) };
        static readonly Rgb[] Tones = { new Rgb(0xBB8E6E, Mat.Skin), new Rgb(0xA87A5B, Mat.Skin), new Rgb(0x936549, Mat.Skin), new Rgb(0xB18565, Mat.Skin) };

        /// <summary>
        /// Ein Mensch, Stück für Stück angezogen. Reihenfolge: Kleid, Rüstung, Beine, Arme, Kopfbedeckung, zuletzt der Kopf; jedes Stück lässt weg, was darunter verschwindet.
        /// Bereiche der Stücke: 0 Stoff, 1 Rand oder Borte, 2 Gürtel, 3 Schürze oder das, was durch die Armlöcher schaut.
        /// </summary>
        sealed class Folk
        {
            public readonly Model M; public readonly MeshData B; public readonly int O, V; public Rgb Skin; string torso = "kittelkurz", shell, cowl; float cowlWide = 1, hem = .185f, plated = 9, rim = 9; bool hooded, faceless; int drape = -1; Func<V3, V3> cloak; (int a, int b, float w) hit; readonly System.Collections.Generic.List<(int from, int to)> sleeves = new System.Collections.Generic.List<(int, int)>();
            public Folk(Model m, int v, int tone = -1) { m.Rig ??= new Rig(); M = m; B = m.Parts[0].Mesh; V = v; O = AddMan(m.Rig); if (m.Rig.Man < 0) m.Rig.Man = O; else m.Rig.Mate = O; Skin = Tones[(tone < 0 ? v * 3 + 1 : tone) % Tones.Length]; }
            static Func<int, Rgb?> Dye(Rgb cloth, Rgb? trim = null, Rgb? belt = null, Rgb? extra = null) => z => z == 1 ? trim ?? cloth : z == 2 ? belt ?? cloth : z == 3 ? extra ?? cloth : cloth;
            /// <summary>Beide Seiten: links genäht, rechts gespiegelt.</summary>
            void Pair(string cut, Func<int, Rgb?> dye, Func<V3, bool> keep = null, Func<V3, V3> to = null) { B.Wear(Stock(cut), O, dye, false, keep, to); B.Wear(Stock(cut), O, dye, true, keep, to); }
            /// <summary>Unter einem langen Schoß wird das Bein schmaler, damit nirgends ein Knie durch den Stoff schaut.</summary>
            V3 Under(V3 p) { float t = Step(hem + .004f, hem + .045f, p.Y) * .30f; return P(Lerp(p.X, p.X < 0 ? -.050f : .050f, t), p.Y, Lerp(p.Z, .004f, t)); }

            // ---- Rumpf
            /// <summary>Kleid vom Saum bis zum Hals; skirt = nur der Schoß, wenn darüber eine Rüstung liegt.</summary>
            public Folk Gown(string cut, Rgb cloth, Rgb trim, Rgb? belt = null, Rgb? extra = null, bool skirt = false)
            {
                torso = cut; hem = cut switch { "kittel" or "kittelschurz" => .125f, "robe" or "kleid" => -.06f, "rock" => .085f, "kaftan" => .02f, "wams" => .175f, "kette" => .15f, _ => .185f };
                int from = B.Pos.Count; B.Wear(Stock(cut), O, Dye(cloth, trim, belt ?? Strapped, extra), false, skirt ? p => p.Y < .345f : (Func<V3, bool>)null);
                // Lange Gewänder hängen in vier zweigliedrigen Bahnen am Gürtel; im Sattel folgt der Schoß den Beinen
                if (hem < .11f && M.Rig.Horse < 0 && !Astride) { drape = M.Rig.Count; if (O == M.Rig.Man) { M.Rig.Skirt = drape; M.Rig.Hem = hem; } else { M.Rig.MateSkirt = drape; M.Rig.MateHem = hem; } foreach (var h in Rig.Hinge) M.Rig.Add(h.X, h.Y, h.Z); for (int i = from; i < B.Pos.Count; i++) if (B.Pos[i].Y < .341f) { var w = Hanging(B.Pos[i]); B.Skin[i] = ((byte)w.a, (byte)w.b, w.w); } }
                B.Lining(from, .45f, p => p.Y < hem + .13f); return this;
            }
            /// <summary>Reiter: vor dem Anziehen gesetzt, weil das Pferd erst danach entsteht.</summary>
            public static bool Astride { set => riding = value; get => riding; } [ThreadStatic] static bool riding;
            /// <summary>Stoffbahnen, an denen eine Stelle unterhalb des Gürtels hängt.</summary>
            (int a, int b, float w) Hanging(V3 p) { float u = MathF.Atan2(p.X / .088f, (p.Z - .010f) / .064f) * 2 / MathF.PI - .5f; if (u < 0) u += 4; int i = Math.Min(3, (int)u), low = drape + (p.Y < Rig.Fold ? 4 : 0); return (low + i, low + (i + 1) % 4, Step(.10f, .90f, u - i)); }
            /// <summary>Brustpanzer, Lamellen oder Lederharnisch über dem Kleid; under schaut durch die Armlöcher.</summary>
            public Folk Armor(string cut, Rgb plate, Rgb trim, Rgb belt, Rgb under) { shell = cut; plated = .23f; B.Wear(Stock(cut), O, Dye(plate, trim, belt, under)); return this; }
            // ---- Beine
            public Folk Legs(Rgb hose, string shoe, Rgb boot, Rgb? cuff = null, string cut = "hose", Rgb? wraps = null)
            {
                float top = torso == "rock" ? drape < 0 ? .20f : .158f : hem + .030f; bool tall = shoe == "stiefel"; Func<V3, V3> to = drape < 0 ? null : Under; int from = B.Pos.Count; if (top > .0f) Pair(cut, Dye(hose, hose), p => p.Y < top && (!tall || p.Y > .028f) && (wraps == null || p.Y > .108f), to);
                // Im Stiefelschaft wird das Beinkleid schmal, so ragt nichts über den Rand
                if (tall) for (int i = from; i < B.Pos.Count; i++) { var p = B.Pos[i]; float t = 1 - Step(.062f, .092f, p.Y); if (t <= 0 || p.X == 0) continue; float x = MathF.Sign(p.X) * .0512f, q = 1 - .20f * t; B.Pos[i] = P(x + (p.X - x) * q, p.Y, -.0105f + (p.Z + .0105f) * q); } if (wraps is Rgb w && hem > .05f) Pair("wickel", Dye(w), null, to); Pair(shoe, Dye(boot, cuff ?? boot * 1.15f), null, to); return this;
            }
            /// <summary>Beinschienen; das Beinkleid darunter liegt enger an, damit es nicht durch das Blech sticht.</summary>
            public Folk Greaves(Rgb iron)
            {
                for (int i = 0; i < B.Pos.Count; i++) { int k = B.Skin[i].a - O; if (k != Bones.LegR && k != Bones.LegL && k != Bones.ShinR && k != Bones.ShinL) continue; var p = B.Pos[i]; float t = Step(.030f, .070f, p.Y) * (1 - Step(.250f, .300f, p.Y)); if (t <= 0 || p.X == 0) continue; float x = MathF.Sign(p.X) * .0500f, q = 1 - .13f * t; B.Pos[i] = P(x + (p.X - x) * q, p.Y, -.004f + (p.Z + .004f) * q); }
                int from = B.Pos.Count; Pair("beinschiene", Dye(iron)); B.Lining(from, .45f); return this;
            }
            // ---- Arme
            /// <summary>Ärmel samt Hand; glove = Handschuh statt bloßer Haut.</summary>
            public Folk Sleeves(string cut, Rgb cloth, Rgb? trim = null, Rgb? glove = null) { int from = B.Pos.Count; Pair(cut, Dye(cloth, trim)); Plug(from); sleeves.Add((from, B.Pos.Count)); if (cut == "krempel" || cut == "aermelweit" || cut == "kettenarm") Pair("unterarm", Dye(glove ?? Skin), cut == "krempel" ? p => p.Y < .396f : cut == "kettenarm" ? p => p.Y < .322f : p => p.Y < .305f); Fists(glove ?? Skin); return this; }
            /// <summary>Verschließt die Ärmel zum Hals hin, sonst schaut man durch einen weiten Ausschnitt in ein dunkles Loch.</summary>
            void Plug(int from)
            {
                if (MeshData.Coarse) return; static (int, int, int) At(V3 p) => ((int)MathF.Round(p.X * 9000), (int)MathF.Round(p.Y * 9000), (int)MathF.Round(p.Z * 9000)); var open = new Dictionary<((int, int, int), (int, int, int)), (int a, int b)>(); int to = B.Pos.Count;
                for (int i = from; i < to; i++) { int j = i % 3 == 2 ? i - 2 : i + 1; var a = At(B.Pos[i]); var b = At(B.Pos[j]); if (a.Equals(b)) continue; if (!open.Remove((b, a))) open[(a, b)] = (i, j); }
                foreach (int s in new[] { -1, 1 })
                {
                    V3 mid = default; int n = 0; foreach (var (a, _) in open.Values) { var p = B.Pos[a]; if (p.X * s > 0 && p.X * s < .080f && p.Y > .520f) { mid += p; n++; } } if (n < 3) continue; mid *= 1f / n;
                    foreach (var (a, b) in open.Values) { var p = B.Pos[a]; if (p.X * s <= 0 || p.X * s >= .080f || p.Y <= .520f) continue; var d = P(-s, .25f, 0).Normalized(); void Corner(V3 q, int i) => B.Set(q, d, B.Col[i], B.Uv[i], B.Skin[i].a, B.Skin[i].b, B.Skin[i].w); Corner(B.Pos[b], b); Corner(B.Pos[a], a); Corner(mid, a); }
                }
            }
            /// <summary>Kürzerer oder weiterer Ärmel über dem ersten, um grow vom Arm abgehoben.</summary>
            public Folk Over(string cut, Rgb cloth, Rgb? trim = null, float grow = .004f)
            { Func<V3, V3> Off(float s) => p => { float t = Math.Clamp((.553f - p.Y) / .275f, 0, 1); V3 c = P(s * Lerp(.094f, .113f, t), p.Y, 0), d = p - c; return p + d.Normalized() * (grow * Step(.60f, .56f, p.Y)); }; int from = B.Pos.Count; B.Wear(Stock(cut), O, Dye(cloth, trim), false, null, Off(-1)); B.Wear(Stock(cut), O, Dye(cloth, trim), true, null, Off(1)); sleeves.Add((from, B.Pos.Count)); return this; }
            public Folk Bare() { Pair("nacktarm", Dye(Skin)); Fists(Skin); return this; }
            /// <summary>Fäuste; innen gefüllt, damit sie auch ohne Schaft geschlossen aussehen.</summary>
            void Fists(Rgb c) { Pair("faust", Dye(c)); B.Group(); B.Fitted = true; foreach (int s in new[] { -1, 1 }) { B.Bone = O + (s > 0 ? Bones.HandR : Bones.HandL); var g = Bones.Grip; B.At(g.X * s, g.Y, g.Z).Limb(P(0, 0, -.0125f), P(0, 0, .0125f), .0092f, .0092f, c * .8f, 6); } B.Fitted = false; B.Group(); }
            public Folk Shoulders(Rgb iron) { Pair("schulter", Dye(iron)); return this; }
            public Folk Bracers(Rgb c, Rgb? trim = null, bool left = true, bool right = true) { if (left) B.Wear(Stock("armschiene"), O, Dye(c, trim)); if (right) B.Wear(Stock("armschiene"), O, Dye(c, trim), true); return this; }
            public Folk Cuffs(Rgb c) { Pair("stulpe", Dye(c)); return this; }
            // ---- Schultern
            /// <summary>Kragen, Kettenkragen oder Pelz über den Schultern; wide drückt ihn über eine Rüstung hinaus.</summary>
            public Folk Cowl(string cut, Rgb cloth, Rgb? trim = null, float wide = 1) { Tuck(); cowl = cut; cowlWide = wide; B.Wear(Stock(cut), O, Dye(cloth, trim), false, null, Widened(wide)); return this; }
            /// <summary>Unter einem Kragen liegen die Ärmel an der Schulter flach an, damit sie auch bei erhobenem Arm darunter bleiben.</summary>
            void Tuck()
            {
                foreach (var (from, to) in sleeves) for (int i = from; i < to; i++) { V3 p = B.Pos[i], n = B.Nor[i]; float t = Step(.455f, .508f, p.Y); if (t <= 0) continue; float side = p.X < 0 ? -.090f : .090f, thin = 1 - .44f * t, slim = 1 - .10f * t; B.Pos[i] = P(side + (p.X - side) * slim, p.Y - .006f * Step(.540f, .585f, p.Y), .004f + (p.Z - .004f) * thin); B.Nor[i] = P(n.X / slim, n.Y, n.Z / thin).Normalized(); }
                sleeves.Clear();
            }
            /// <summary>Zurückgeschlagene Kapuze.</summary>
            public Folk Cast(Rgb cloth) { B.Wear(Stock("gugelab"), O, Dye(cloth)); return this; }
            public Folk Cape(Rgb cloth, Rgb? trim = null, float wide = 1, float length = 1) { var w = Widened(wide); cloak = p => { p = w(p); if (length != 1 && p.Y < .5f) p.Y = .5f - (.5f - p.Y) * length; return p; }; int from = B.Pos.Count; Slip(from); B.Wear(Stock("umhang"), O, Dye(cloth, trim), false, null, cloak).Lining(from, .62f); return this; }
            /// <summary>Rücken von Kleid und Harnisch liegen unter dem Umhang flach an, statt durch das Tuch zu stechen.</summary>
            void Slip(int to)
            {
                var seen = new Dictionary<(float, float, float), float>(); var cape = Stock("umhang"); for (int i = 0; i < to; i++)
                {
                    var p = B.Pos[i]; if (p.Z > -.030f || p.Y < .350f || p.Y > .600f || MathF.Abs(p.X) > .125f || B.Skin[i].a != O + Bones.Hips && B.Skin[i].a != O + Bones.Chest) continue; if (!seen.TryGetValue((p.X, p.Y, p.Z), out float z)) { float best = -1; V3 d = P(0, 0, -1), n = d, from = P(p.X, p.Y, -.010f); Cast(cape, cloak, from, d, ref best, ref n); seen[(p.X, p.Y, p.Z)] = z = best > 0 ? MathF.Max(p.Z, MathF.Min(-.026f, .0065f - .010f - best)) : p.Z; }
                    if (z != p.Z) B.Pos[i] = P(p.X, p.Y, z);
                }
            }
            static Func<V3, V3> Widened(float w) => p => { p.X *= w; p.Z = .012f + (p.Z - .012f) * w; if (w > 1 && p.Y > .55f) p.Y += .010f * (w - 1) * 6 * Step(.55f, .60f, p.Y); return p; };
            // ---- Kopf
            /// <summary>Kapuze oder Kettenhaube: Nur das Gesicht bleibt frei.</summary>
            public Folk Hood(string cut, Rgb cloth, Rgb? trim = null) { hooded = true; B.Wear(Stock(cut), O, Dye(cloth, trim)); B.Wear(Stock(cut + ".a"), O, Dye(cloth, trim)); return this; }
            public Folk Cap(string cut, Rgb cloth, Rgb? trim = null)
            {
                rim = cut switch { "lederkappe" => .679f, "nasalhelm" or "spangenhelm" => .680f, "pelzmuetze" => .684f, "eisenhut" => .694f, _ => .692f }; if (cut == "topfhelm") faceless = true; if (cut == "bundhaube" || cut == "kopftuch") hooded = true; if (cut == "strohhut") cloth = Rgb.Mix(cloth, new Rgb(0xB49A68), .62f).As(Mat.Plain); B.Wear(Stock(cut), O, Dye(cloth, trim));
                if (cut == "nasalhelm") B.Wear(Stock("nasalhelm.a"), O, Dye(cloth)); if (cut == "spangenhelm") Pair("spangenhelm.a", Dye(cloth)); return this;
            }
            /// <summary>Gesicht 0 bis 3 (jung, wettergegerbt, kantig, alt) oder 5 (Frau) mit Haar und Bart; hue zählt die Farben in <see cref="Tresses"/>.</summary>
            float Rim(V3 p) => rim + .15f * (p.Z - .0145f);
            public Folk Head(int face, string hair = "", string beard = "", int hue = 0)
            {
                if (faceless) return this; var c = Tresses[hue % Tresses.Length]; bool cap = rim < 1; bool covered = hooded || hair != "";
                B.Wear(Stock("kopf" + face), O, _ => Skin, false, p => hooded ? p.Z > .012f && (MathF.Abs(p.X) < .0405f || p.Z > .040f) && p.Y < (cap ? Rim(p) + .014f : .712f) || p.Y < .636f : cap ? p.Y < Rim(p) + .012f : !covered || p.Y < .684f || p.Y < .716f && p.Z > .044f);
                if (hair != "" && !hooded) B.Wear(Stock(hair), O, z => z == 1 ? Skin : c, false, p => p.Y < Rim(p) + .004f); if (beard != "") B.Wear(Stock(beard), O, _ => c); return this;
            }
            /// <summary>Teile in den alten Maßen des Kopfes (Kronen, Büsche, Fellköpfe), auf den Schädel gepasst.</summary>
            public Folk Atop(Action<MeshData> a)
            {
                int from = B.Pos.Count; On(B, O + Bones.Head); a(B); B.Group(); for (int i = from; i < B.Pos.Count; i++) { V3 p = B.Pos[i], n = B.Nor[i]; B.Pos[i] = P(p.X * .54f, .593f + (p.Y - .635f) * .64f, .0205f + p.Z * .565f); B.Nor[i] = P(n.X / .54f, n.Y / .64f, n.Z / .565f).Normalized(); var l = B.Uv[i]; B.Uv[i] = new Lay(l.u, l.v, l.f, l.g, true); } return this;
            }

            // ---- Zubehör, liegt auf dem Stoff auf
            /// <summary>Stelle auf der Kleidung in Richtung deg (0 vorn, 90 zur rechten Hand, 180 hinten) auf Höhe y, dazu die Richtung nach außen.</summary>
            public V3 Touch(float deg, float y, out V3 n)
            {
                float a = deg * MathF.PI / 180, best = -1; V3 d = P(MathF.Sin(a), 0, MathF.Cos(a)), from = P(0, y, .012f); n = d; Cast(Stock(shell != null && y > plated ? shell : torso), null, from, d, ref best, ref n); if (cowl != null && y > .50f) Cast(Stock(cowl), Widened(cowlWide), from, d, ref best, ref n); var q = from + d * (best < 0 ? .08f : best); if (drape >= 0 && y < .341f && (shell == null || y < plated)) hit = Hanging(q); return q;
            }
            /// <summary>Stelle außen auf dem Umhang.</summary>
            public V3 Back(float x, float y, out V3 n) { float best = -1; V3 d = P(0, 0, -1), from = P(x, y, -.01f); n = d; Cast(Stock("umhang"), cloak, from, d, ref best, ref n); if (n.Z > 0) n = n * -1; return from + d * (best < 0 ? .1f : best); }
            /// <summary>Äußerster Treffer eines Strahls; merkt sich dazu die Knochen der Stelle.</summary>
            void Cast(Piece p, Func<V3, V3> bend, V3 from, V3 d, ref float best, ref V3 n)
            {
                for (int k = 0; k < p.Tri.Length; k += 3)
                {
                    int i0 = p.Tri[k], i1 = p.Tri[k + 1], i2 = p.Tri[k + 2]; V3 q = p.Pos[i0], r = p.Pos[i1], z = p.Pos[i2]; if (bend != null) { q = bend(q); r = bend(r); z = bend(z); } float y = from.Y; if (q.Y < y && r.Y < y && z.Y < y || q.Y > y && r.Y > y && z.Y > y) continue; V3 e1 = r - q, e2 = z - q, h = V3.Cross(d, e2); float det = V3.Dot(e1, h); if (MathF.Abs(det) < 1e-12f) continue;
                    V3 s = from - q; float u = V3.Dot(s, h) / det; if (u < -.001f || u > 1.001f) continue; V3 c = V3.Cross(s, e1); float v = V3.Dot(d, c) / det; if (v < -.001f || u + v > 1.001f) continue; float t = V3.Dot(e2, c) / det; if (t <= best) continue; best = t; n = (p.Nor[i0] * (1 - u - v) + p.Nor[i1] * u + p.Nor[i2] * v).Normalized(); if (p.Skin.Length > 0) { var w = p.Skin[u > v && u > 1 - u - v ? i1 : v > 1 - u - v ? i2 : i0]; hit = (O + w.a, O + w.b, w.w); }
                }
            }
            /// <summary>Schmuck an der Stelle, die Touch oder Back zuletzt getroffen hat; er bewegt sich mit dem Stoff.</summary>
            public Folk Stud(V3 p, V3 n, Action<MeshData> a) { var w = hit; B.Group(p.X, p.Y, p.Z, MathF.Atan2(n.X, n.Z) * 180 / MathF.PI); B.Fitted = true; B.Weigh = _ => w; a(B); B.Fitted = false; B.Weigh = null; B.Group(); return this; }
            /// <summary>Ein Teil, das entlang +Z gebaut ist (Schneide nach −Y), beliebig gedreht an einem Knochen.</summary>
            public Folk Stick(int bone, V3 at, V3 along, V3 edge, Action<MeshData> a, float s = 1) { int from = B.Pos.Count; Placed(B, O + bone, at, along, edge, a, s); for (int i = from; i < B.Pos.Count; i++) { var l = B.Uv[i]; B.Uv[i] = new Lay(l.u, l.v, l.f, l.g, true); } return this; }
            /// <summary>Hängende Stoffbahn am Gürtel: Schurz, Lendentuch, Arschleder. w0 und w1 sind die Breiten oben und unten.</summary>
            public Folk Flap(float deg, float y0, float y1, float w0, float w1, Rgb cloth, Rgb? trim = null, float off = .004f, float flare = .018f, float ragged = 0)
            {
                int o = O; B.Group(); B.Fitted = true; B.Weigh = p => { if (drape >= 0) return p.Y < .341f ? Hanging(p) : (o + Bones.Hips, o + Bones.Hips, 0f); float t = Step(.335f, .20f, p.Y) * .92f * Step(0, .03f, MathF.Abs(p.X)); return (o + Bones.Hips, o + (p.X > 0 ? Bones.LegR : Bones.LegL), t); }; float a = deg * MathF.PI / 180; V3 side = P(MathF.Cos(a), 0, -MathF.Sin(a)), out_ = P(MathF.Sin(a), 0, MathF.Cos(a)); const int NU = 8, NV = 7; var lie = new float[NU + 1, NV + 1];
                // Wie weit das Kleid darunter an jeder Stelle nach außen reicht
                for (int j = 0; j <= NV; j++) for (int i = 0; i <= NU; i++) { float v = j / (float)NV, x = (i / (float)NU - .5f) * Lerp(w0, w1, v); var k = P(0, .0f, .012f) + side * x + out_ * .09f; var q = Touch(MathF.Atan2(k.X, k.Z - .012f) * 180 / MathF.PI, y0 + (y1 - y0) * v, out _); float d = V3.Dot(q - P(0, q.Y, .012f), out_); lie[i, j] = MathF.Max(d, j > 0 ? lie[i, j - 1] - .010f : 0); }
                float Lies(float u, float t) { float a = Math.Clamp(u, 0, 1) * NU, b = Math.Clamp(t, 0, 1) * NV; int i = Math.Min(NU - 1, (int)a), j = Math.Min(NV - 1, (int)b); a -= i; b -= j; return Lerp(Lerp(lie[i, j], lie[i + 1, j], a), Lerp(lie[i, j + 1], lie[i + 1, j + 1], a), b); }
                float Out(float u, float t) => (2 * Lies(u, t) + Lies(u - .09f, t) + Lies(u + .09f, t)) * .25f;
                V3 F(float u, float t)
                {
                    float x = (u - .5f) * Lerp(w0, w1, t), y = y0 + (y1 - y0) * t + (t > .99f ? ragged * (MeshData.Hash((int)(u * 8 + .5f), 7) - .3f) : 0), d = MathF.Max(Out(u, t), Lies(u, t)) + off + flare * .35f * t + .0022f * MathF.Cos(x * 260) * t; return P(0, y, .012f) + side * x + out_ * d;
                }
                B.At(0, 0, 0).Sheet(8, 7, F, cloth, cloth * .7f); if (trim is Rgb c) for (int i = 0; i < 8; i++) B.Limb(F(i / 8f, .985f), F((i + 1) / 8f, .985f), .0032f, .0032f, c, 5); B.Fitted = false; B.Weigh = null; return this;
            }
            /// <summary>Reif um ein Glied: cut ist das Stück, das er umschließt.</summary>
            public Folk Hoop(string cut, bool right, float y, float w, float t, Rgb c, float off = .0006f)
            {
                var q = Stock(cut); float cx = 0, cz = 0; int m = 0; for (int i = 0; i < q.Pos.Length; i++) if (MathF.Abs(q.Pos[i].Y - y) < .014f) { cx += q.Pos[i].X; cz += q.Pos[i].Z; m++; } if (m == 0) return this; cx /= m; cz /= m; const int N = 18; var p = new V3[N]; var n = new V3[N]; int far = 0; float sum = 0;
                for (int i = 0; i < N; i++) { float a = i * MathF.PI * 2 / N, best = -1; V3 d = P(MathF.Sin(a), 0, MathF.Cos(a)), k = d; Cast(q, null, P(cx, y, cz), d, ref best, ref k); if (best < 0) best = .025f; else far++; p[i] = P(cx, y, cz) + d * (best + off); n[i] = d; sum += best; } if (far == 0) return this;
                var h = hit; int Side(int x) => x - O >= 6 && x - O < 9 || x - O >= 12 && x - O < 15 ? x - 3 : x; if (right) { h = (Side(h.a), Side(h.b), h.w); for (int i = 0; i < N; i++) { p[i].X = -p[i].X; n[i].X = -n[i].X; } } B.Group(); B.Fitted = true; B.Weigh = _ => h; B.Band(p, n, w, t, c, true); B.Fitted = false; B.Weigh = null; return this;
            }
            /// <summary>Haarsträhne, die flach auf der Fläche liegt und sich zur Spitze hin leicht abhebt.</summary>
            void Lock(V3 p, V3 n, float len, float r, Rgb c)
            {
                var down = P(.12f * (MeshData.Hash((int)(p.X * 9000), 3) - .5f), -1, .0001f); var d = down - n * V3.Dot(down, n); if (V3.Dot(d, d) < .01f) d = P(n.X, 0, n.Z) - n * .5f; d = d.Normalized(); var side = V3.Cross(d, n).Normalized();
                B.At(0, 0, 0).Shell(2, 2, (u, t) => p + d * (len * t) + side * ((u - .5f) * 2 * r * (1 - .92f * t * t)) + n * (-.0015f + r * (.55f * MathF.Sin(t * 2.6f) + .30f * (1 - 4 * (u - .5f) * (u - .5f)) * (1 - t) + .22f * t)), (u, t) => c * (.72f + .34f * t));
            }
            /// <summary>Goldene Spangen über die Kuppe der Pelzmütze.</summary>
            public Folk Staves()
            {
                var q = Stock("pelzmuetze"); On(B, O + Bones.Head); B.Fitted = true; for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.0472f + .5236f; V3 d = P(MathF.Sin(a), 0, MathF.Cos(a)); var p = new V3[7]; var n = new V3[7]; for (int k = 0; k < 7; k++) { float best = -1; V3 m = d, from = P(0, .7245f + .0115f * k, .0178f); Cast(q, null, from, d, ref best, ref m); p[k] = from + d * (best < 0 ? .006f : best) + m * .0012f; n[k] = m; }
                    B.At(0, 0, 0).Band(p, n, .0088f, .0024f, Gilded); for (int k = 1; k < 6; k += 2) { var g = p[k] + n[k] * .0026f; B.At(g.X, g.Y, g.Z, a * 57.3f).Blob(.0030f, .0036f, .0020f, Jewel(i + k), 0, 0, 7); }
                }
                B.Fitted = false; B.Group(); return At(Bones.Head, HordeHat);
            }
            /// <summary>Zotteln auf einem Stück: rough ihre Farbe, len ihre Länge; where wählt nach Lage und Richtung aus.</summary>
            public Folk Tufts(string cut, int count, int seed, Rgb c, float len, float r, Func<V3, V3, bool> where = null)
            {
                var q = Stock(cut); var w = cut == "umhang" ? cloak : cut == cowl ? Widened(cowlWide) : null; if (MeshData.Coarse) return this; for (int i = 0; i < count; i++)
                {
                    int k = (int)(MeshData.Hash(i, seed) * (q.Pos.Length - 1)); V3 p = q.Pos[k], n = q.Nor[k]; if (where != null && !where(p, n)) continue; if (w != null) p = w(p); var s = q.Skin[k]; hit = (O + s.a, O + s.b, s.w); float h = MeshData.Hash(i, seed + 1); B.Group(); B.Fitted = true; var o = hit; B.Weigh = _ => o; Lock(p, n, len * (.7f + .7f * h), r * (1.2f + .6f * MeshData.Hash(i, seed + 2)), c * (.74f + .46f * h)); if (q.Name is "wickel" or "nacktarm" or "aermel") { int Side(int x) => x - O >= 6 && x - O < 9 || x - O >= 12 && x - O < 15 ? x - 3 : x; o = (Side(o.Item1), Side(o.Item2), o.Item3); Lock(P(-p.X, p.Y, p.Z), P(-n.X, n.Y, n.Z), len * (.7f + .7f * h), r * 1.4f, c * (.74f + .46f * h)); } B.Fitted = false; B.Weigh = null;
                }
                return this;
            }
            /// <summary>Hermelinschwänzchen in Reihen auf dem Pelzkragen.</summary>
            public Folk Ermined(int rows = 3, float top = .598f, float step = .017f)
            { if (MeshData.Coarse) return this; for (int k = 0; k < rows; k++) for (int i = 0; i < 12; i++) { float deg = (i + (k % 2) * .5f) * 30 + 15, y = top - step * k - .006f * MathF.Abs(MathF.Sin(deg * MathF.PI / 180)); var p = Touch(deg, y, out var n); if (p.Y > 0 && n.Y > -.3f) Stud(p, n, b => b.Limb(P(0, .004f, .001f), P(0, -.009f, .0035f), .0021f, .0006f, Tail, 4)); } return this; }
            /// <summary>Geflochtener Zopf am Bart, von at abwärts, mit goldenem Ring.</summary>
            public Folk Braid(V3 at, int n, float r, Rgb c, Rgb ring) => At(Bones.Head, b => { for (int i = 0; i < n; i++) b.At(at.X * (1 + .06f * i), at.Y - r * 1.25f * i, at.Z - .0005f * i, 0, 12).Blob(r * (1 - .07f * i), r * .95f, r * .85f * (1 - .07f * i), c * (.86f + .14f * (i % 2)), 0, 0, 7); var e = P(at.X * (1 + .06f * n), at.Y - r * 1.25f * (n - .3f), at.Z - .0005f * n); b.At(e.X, e.Y, e.Z).Lathe(8, ring, 1, 1, (r * .55f, -r * .45f), (r * .82f, -r * .4f), (r * .82f, r * .4f), (r * .55f, r * .45f)); b.At(0, 0, 0).Limb(e, e + P(0, -r * 2.4f, 0), r * .62f, r * .15f, c, 5); });
            void Torso() { B.Group(); B.Fitted = true; int o = O; B.Weigh = p => drape >= 0 && p.Y < .341f && (shell == null || p.Y < plated) ? Hanging(p) : (o + Bones.Hips, o + Bones.Chest, Step(.355f, .47f, p.Y)); }
            /// <summary>Baut a in Menschenmaß an einen Knochen.</summary>
            public Folk At(int bone, Action<MeshData> a) { On(B, O + bone); B.Fitted = true; a(B); B.Fitted = false; B.Group(); return this; }
            /// <summary>Riemen über Brust und Rücken; side = Schulter, über die er läuft (1 rechts).</summary>
            public Folk Strap(float side, float w, Rgb c, float off = .0010f, float high = .597f, float low = .352f)
            {
                const int N = 40; var p = new V3[N]; var n = new V3[N]; for (int i = 0; i < N; i++) { float a = i * 360f / N; p[i] = Touch(a, (high + low) / 2 + (high - low) / 2 * MathF.Cos((a - side * 90) * MathF.PI / 180), out n[i]) + n[i] * off; }
                // Über Mulden gespannt statt hineingedrückt
                for (int k = 0; k < 3; k++) { var q = (V3[])p.Clone(); for (int i = 0; i < N; i++) { var m = (q[(i + 1) % N] + q[(i + N - 1) % N]) * .5f; if (V3.Dot(m - q[i], n[i]) > 0) p[i] = V3.Mix(q[i], m, .7f); } }
                Torso(); B.Band(p, n, w, .0028f, c, true); B.Fitted = false; B.Weigh = null; return this;
            }
            /// <summary>Senkrechtes oder waagerechtes Band auf dem Kleid, etwa ein aufgenähtes Kreuz.</summary>
            public Folk Stripe(float deg0, float y0, float deg1, float y1, float w, Rgb c, float off = .0008f, float t = .0012f)
            { int N = 9; var p = new V3[N]; var n = new V3[N]; for (int i = 0; i < N; i++) { float k = i / (N - 1f); p[i] = Touch(deg0 + (deg1 - deg0) * k, y0 + (y1 - y0) * k, out n[i]) + n[i] * off; } Torso(); B.Band(p, n, w, t, c); B.Fitted = false; B.Weigh = null; return this; }
            /// <summary>Schnalle vorn am Gürtel und das herabhängende Riemenende.</summary>
            public Folk Buckle(Rgb metal, Rgb leather, float tail = .075f)
            {
                var p = Touch(0, .352f, out var n); Torso(); B.At(p.X, .3385f, p.Z + .001f).Box(.0265f, .027f, .0045f, metal, .94f); B.At(p.X, .3455f, p.Z + .003f).Box(.014f, .013f, .0045f, leather * .7f); B.Fitted = false; B.Weigh = null; if (tail > 0) { Stripe(9, .346f, 13, .346f - tail, .0135f, leather, .0015f, .0022f); var e = Touch(13, .346f - tail, out _); Torso(); B.At(e.X, e.Y, e.Z + .003f).Blob(.0068f, .0075f, .0028f, metal, 0, 0, 6); B.Fitted = false; B.Weigh = null; } B.Group(); return this;
            }
            /// <summary>Beutel mit Überschlag am Gürtel.</summary>
            public Folk Pouch(float deg, float s, Rgb c)
            {
                var p = Touch(deg, .335f, out _); return At(Bones.Hips, b =>
                {
                    b.Group(p.X, .300f - .012f * s, p.Z, deg, s); float Pow(float x, float e) => MathF.Sign(x) * MathF.Pow(MathF.Abs(x), e);
                    b.At(0, 0, .010f).Hull(12, 6, (u, t) => { float a = u * MathF.PI * 2, g = MathF.Sin(MathF.PI * (.08f + .84f * t)), w = .025f * MathF.Pow(g, .35f) * (1.08f - .22f * t); return P(Pow(MathF.Cos(a), .65f) * w, -.024f + .052f * t, Pow(MathF.Sin(a), .8f) * .0125f * MathF.Pow(g, .55f)); }, (u, t) => c * (t > .42f ? .8f : 1.05f));
                    b.At(0, 0, .010f).Shell(5, 3, (u, t) => P((u - .5f) * .049f * (1 - .25f * t * t), .027f - .034f * t, .0118f + .0035f * MathF.Sin(t * 2.4f) - 4.5f * (u - .5f) * (u - .5f) * .003f), (u, t) => c * .78f, true); b.At(0, -.005f, .0255f).Blob(.0042f, .0042f, .0028f, Brass, 0, 0, 5);
                });
            }
            /// <summary>Messer in der Scheide.</summary>
            public Folk Knife(float deg, Rgb c, float s = 1) { var p = Touch(deg, .345f, out var n); var q = p + n * .008f; return At(Bones.Hips, b => { b.Limb(q + P(0, .006f, 0), q + P(n.X * .006f, -.075f * s, n.Z * .006f - .012f), .0072f, .0035f, c, 6); b.Limb(q + P(0, .009f, 0), q + P(-.002f, .043f * s, .006f), .0052f, .0060f, DarkWood * 1.2f, 6); b.At(q.X, q.Y + .009f, q.Z).Blob(.0085f, .0030f, .0060f, Brass, 0, 0, 6); }); }
            /// <summary>Leere Schwertscheide an der linken Hüfte.</summary>
            public Folk Scabbard(Rgb c, Rgb metal, float len = .36f)
            {
                var p = Touch(-78, .345f, out _) + P(-.012f, 0, 0); V3 d = P(-.10f, -.92f, -.42f).Normalized(), e = p + d * len; return At(Bones.Hips, b => { b.Limb(p, e, .0125f, .0085f, c, 7); foreach (float t in new[] { .02f, .22f, .97f }) { var m = V3.Mix(p, e, t); b.Limb(m - d * .007f, m + d * .007f, .0140f - .0035f * t, .0138f - .0035f * t, metal, 7); } }).Stripe(-96, .352f, -62, .349f, .012f, c * .8f, .006f);
            }
            /// <summary>Krummsäbel an der linken Hüfte; full = mit Griff, sonst nur die leere Scheide.</summary>
            public Folk Curved(Rgb c, Rgb metal, bool full)
            {
                var h = Touch(-74, .350f, out _) + P(-.011f, .006f, 0); V3 At(float t) => h + P(-.030f * t, -.300f * t + .045f * t * t, -.075f * t - .150f * t * t); return this.At(Bones.Hips, b => { const int n = 8; for (int i = 0; i < n; i++) b.Limb(At(i / (float)n), At((i + 1f) / n), .0128f - .0050f * i / n, .0128f - .0050f * (i + 1f) / n, c, 7); foreach (float t in new[] { .02f, .30f, .95f }) { V3 p = At(t - .02f), q = At(t + .025f); b.Limb(p, q, .0144f - .0048f * t, .0142f - .0048f * t, metal, 7); }
                    if (!full) return; V3 g = At(0), d = (At(0) - At(.1f)).Normalized(), e = g + d * .052f + P(0, 0, .012f); b.Limb(g - P(0, 0, .024f), g + P(0, .004f, .026f), .0040f, .0040f, metal, 6); b.Limb(g, e, .0072f, .0076f, Bone, 7); b.Limb(e, e + P(.002f, .004f, .018f), .0084f, .0062f, Bone * .95f, 7); });
            }
            /// <summary>Köcher auf dem Rücken oder (hip) an der Hüfte.</summary>
            public Folk Quiver(Rgb team, bool hip = false) { int bone = hip ? Bones.Hips : Bones.Chest; return At(bone, b => { if (hip) b.Group(.098f, .262f, -.020f, 0, .62f); else b.Group(-.012f, .425f, -.083f, 0, .70f); Models.Quiver(b, 0, 0, 0, team); }); }
            /// <summary>Fibel; z misst von der Oberfläche.</summary>
            public Folk Brooch(float deg, float y, float r, Rgb metal, Rgb? gem = null) { var p = Touch(deg, y, out var n); return At(Bones.Chest, b => { b.At(p.X + n.X * .008f, p.Y, p.Z + n.Z * .008f, deg, 80).Lathe(10, metal, 1, 1, (0, 0), (r, .001f), (r, .0045f), (r * .6f, .007f), (0, .0075f)); if (gem is Rgb g) b.At(p.X + n.X * .017f, p.Y + .001f, p.Z + n.Z * .017f).Blob(r * .4f, r * .4f, r * .25f, g, 0, 0, 6); }); }
            /// <summary>In der Hand Gehaltenes, Griff im Ursprung; slim macht es schlanker, length kürzer.</summary>
            public Folk Hold(bool right, Action<MeshData> a, float slim = 1, float length = 1)
            {
                int from = B.Pos.Count; InHand(B, O, right, a); var g = right ? GripR : GripL; if (slim != 1 || length != 1) for (int i = from; i < B.Pos.Count; i++) { V3 p = B.Pos[i] - g, n = B.Nor[i]; B.Pos[i] = g + P(p.X * slim, p.Y * slim, p.Z * length); B.Nor[i] = P(n.X / slim, n.Y / slim, n.Z / length).Normalized(); } return this;
            }
        }
    }
}

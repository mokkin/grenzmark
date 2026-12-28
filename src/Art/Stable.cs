using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Haarkleid eines Tieres. Dark: wie stark Beine, Maul und Ohren dunkel werden; Blaze: Blesse; Socks: weiße Beine (ein Bit je Bein); Shade: Anteil der natürlichen Helligkeitsflecken.</summary>
    public sealed class Coat
    {
        public Rgb Body, Points, Mane, Tail, Hoof = new Rgb(.115f, .085f, .065f, Mat.Plain), Bare = new Rgb(.055f, .042f, .040f, Mat.Plain), Horn = new Rgb(.30f, .22f, .13f, Mat.Bark), White = new Rgb(.72f, .69f, .62f, Mat.Plain);
        /// <summary>Tine: blanke Enden eines Geweihs. Wild: Die helle Zeichnung gilt am ganzen Tier, nicht nur als Blesse und an den Beinen.</summary>
        public Rgb? Tine; public bool Wild; public float Dark = 1, Blaze, Shade = .42f; public int Socks;
        public Coat(Rgb body, Rgb points, Rgb mane) { Body = body.As(Mat.Plain); Points = points.As(Mat.Plain); Mane = mane.As(Mat.Hair); Tail = Mane; }
        /// <summary>Farbe einer Ecke; die vier Werte erklärt Werkstatt/tiere.py.</summary>
        public Rgb At(int bone, (byte r, byte g, byte b, byte a) q)
        {
            float light = q.a / 255f; if (q.r > 240) return (Tine is Rgb t ? Rgb.Mix(Horn, t, q.b / 255f) : Horn) * light; if (q.r > 220) return Rgb.Mix(Bare, White, (Wild ? 1 : Blaze) * .35f * q.g / 255f) * light; if (q.r > 205) return Hoof * light;
            var c = Rgb.Mix(Body * (1 + (q.b / 128f - 1) * Shade), Points, Dark * MathF.Min(1, q.r / 200f)); float w = q.g / 255f; if (w > 0) { if (!Wild) { int leg = (bone - Bones.Legs) / Bones.Leg; w *= bone >= Bones.Legs ? (Socks >> leg & 1) : Blaze; } c = Rgb.Mix(c, White, w); }
            return c * light;
        }
        static Coat Of(float r, float g, float b, float pr, float pg, float pb, float mr, float mg, float mb) => new Coat(new Rgb(r, g, b), new Rgb(pr, pg, pb), new Rgb(mr, mg, mb));
        // Farben der Pferde (Reflexionsgrad, kein Bildschirmwert)
        public static Coat Bay(int v) { var c = Of(.205f, .098f, .050f, .024f, .019f, .016f, .020f, .016f, .014f); c.Blaze = v % 3 == 0 ? 1 : 0; c.Socks = v % 3 == 0 ? 4 : v % 3 == 1 ? 8 : 0; return c; }
        public static Coat DarkBay(int v) { var c = Of(.108f, .058f, .036f, .020f, .016f, .014f, .017f, .014f, .013f); c.Blaze = v % 2; c.Socks = v % 2 == 0 ? 12 : 0; return c; }
        public static Coat Chestnut(int v) { var c = Of(.250f, .118f, .056f, .19f, .088f, .043f, .29f, .150f, .075f); c.Dark = .5f; c.Blaze = 1; c.Socks = v % 2 == 0 ? 12 : 3; return c; }
        public static Coat Dun(int v) { var c = Of(.385f, .265f, .150f, .048f, .036f, .028f, .034f, .027f, .022f); c.Blaze = v % 3 == 2 ? 1 : 0; return c; }
        public static Coat Grey(int v) { var c = Of(.45f, .435f, .40f, .16f, .156f, .15f, .38f, .367f, .345f); c.Dark = .55f; c.Shade = .8f; if (v % 2 == 1) { c.Body = new Rgb(.335f, .325f, .305f); c.Mane = new Rgb(.11f, .107f, .102f, Mat.Hair); c.Tail = new Rgb(.36f, .35f, .33f, Mat.Hair); } return c; }
        public static Coat Black(int v) { var c = Of(.040f, .034f, .031f, .020f, .018f, .017f, .016f, .015f, .015f); c.Blaze = v % 3 == 1 ? 1 : 0; c.Socks = v % 3 == 1 ? 12 : 0; return c; }
        public static Coat Palomino(int v) { var c = Of(.405f, .262f, .130f, .29f, .19f, .105f, .62f, .56f, .45f); c.Dark = .5f; c.Blaze = v % 2; c.Socks = 12; return c; }
    }

    /// <summary>Was ein Reitpferd trägt. Ohne Angabe bleibt ein Teil weg.</summary>
    public sealed class Tack
    {
        /// <summary>Decke unter dem Sattel, Rosskleid aus Tuch, Lamellenpanzer, Rossstirn, Kanz (Halsplatten); jeweils Grundfarbe, daneben Saum und Zier.</summary>
        public Rgb? Blanket, Dress, Scales, Face, Crest; public Rgb BlanketHem, DressHem, DressSign, Trim, Leather, Metal, Saddle, Pommel, Team; public bool War, Straps, Pendants, Roll, Bags, Loose; public Rgb RollCloth;
    }

    /// <summary>Pferde: Körper, Langhaar und Augen aus der Werkstatt, dazu Zaumzeug, Sattel und Panzer.</summary>
    public static partial class Models
    {
        /// <summary>Hängt das Skelett eines Tieres an und liefert seinen ersten Knochen; seat ist der Sitzpunkt des Reiters.</summary>
        static int Creature(Model m, string name, float stride, out V3 seat)
        {
            m.Rig ??= new Rig(); var g = Shapes.Get("tiere", name + ".gelenke"); int o = m.Rig.Count; for (int i = 0; i < Bones.Quad; i++) { var p = g.Pos[g.Tri[i]]; m.Rig.Add(p.X, p.Y, p.Z); } seat = g.Pos[g.Tri[Bones.Quad]]; for (int i = 0; i < 8; i++) m.Rig.Tread[i] = g.Pos[g.Tri[Bones.Quad + 1 + i]]; m.Rig.Stride = stride; return o;
        }
        static void Locks(MeshData b, string piece, int o, Rgb c) { if (Shapes.Has("tiere", piece)) b.Wear(Shapes.Get("tiere", piece), o, _ => c.As(Mat.Hair)); }
        static void Gaze(MeshData b, string name, int o) => b.Wear(Shapes.Get("tiere", name + ".auge"), o, z => z == 0 ? new Rgb(.022f, .012f, .008f) : new Rgb(.95f, .93f, .90f));

        static Piece Gear(string name) => Shapes.Get("tiere", name);
        /// <summary>Farben der Riemenstücke: Leder, Metall, Farbe des Spielers, Holz.</summary>
        static Func<int, Rgb?> Straps(Rgb leather, Rgb metal, Rgb team) => z => z == 1 ? metal : z == 2 ? team : z == 3 ? Wood : leather;
        static Func<int, Rgb?> Three(Rgb a, Rgb b, Rgb c) => z => z == 1 ? b : z == 2 ? c : a;
        /// <summary>Schnur zwischen zwei Punkten, die an verschiedenen Knochen hängen.</summary>
        static void Cord(MeshData b, int bone, V3 p, int bone2, V3 q, float r, Rgb c) { b.Weigh = x => (x - p).Length() < (x - q).Length() ? (bone, bone, 0) : (bone2, bone2, 0); b.At(0, 0, 0).Limb(p, q, r, r, c, 4); b.Weigh = null; }
        static V3 Side(V3 p, int s) => P(MathF.Abs(p.X) * s, p.Y, p.Z);

        /// <summary>Reitpferd samt Geschirr; hängt Zügel und Steigbügel an den Reiter, wenn er schon da ist.</summary>
        static int Steed(Model m, Coat coat, Tack t, int v)
        {
            int o = Creature(m, "ross", 1.3f, out var seat), man = m.Rig.Man; m.Rig.Horse = o; m.Rig.Seat = seat; var b = m.Parts[0].Mesh; b.Group(); bool wrapped = t.Dress != null || t.Scales != null;
            if (wrapped) { m.Rig.Dress = m.Rig.Count; m.Rig.DressHem = t.Dress != null ? .24f : .38f; m.Rig.DressStiff = t.Dress != null ? 0 : 1; foreach (var p in Rig.Drop) m.Rig.Add(p.X, p.Y, p.Z); }
            b.Hide(Gear(t.Dress != null ? "ross.unterkleid" : t.Scales != null ? "ross.unterpanzer" : "ross"), o, coat.At); Gaze(b, "ross", o); if (!wrapped && t.Crest == null) Locks(b, "ross.maehne", o, coat.Mane); if (t.Face == null) Locks(b, "ross.schopf", o, coat.Mane); Locks(b, "ross.schweif", o, coat.Tail);
            var straps = Straps(t.Leather, t.Metal, t.Team); b.Wear(Gear("ross.zaum"), o, straps).Wear(Gear("ross.gurt"), o, straps); if (t.Straps) b.Wear(Gear(t.Pendants ? "ross.schmuck" : "ross.riemen"), o, straps);
            if (t.Dress is Rgb cloth) { int from = b.Pos.Count; foreach (var part in new[] { "ross.kleid.v", "ross.kleid.h" }) b.Wear(Gear(part), o, Three(cloth, t.DressHem, t.DressSign)); b.Lining(from, .42f, p => p.Y < .52f); }
            if (t.Scales is Rgb plate) { int from = b.Pos.Count; foreach (var part in new[] { "ross.panzer.v", "ross.panzer.h" }) b.Wear(Gear(part), o, Three(plate, t.Leather, plate)); b.Lining(from, .35f, p => p.Y < .50f); }
            if (t.Crest is Rgb lames) b.Wear(Gear("ross.kanz"), o, Three(lames, t.Trim, t.Team)); if (t.Face is Rgb face) b.Wear(Gear("ross.stirn"), o, Three(face, t.Trim, t.Team)); if (t.Blanket is Rgb felt) b.Wear(Gear("ross.decke"), o, Three(felt, t.BlanketHem, t.Team));
            b.Wear(Gear(t.War ? "ross.sattel" : "ross.reitsattel"), o, Three(t.Saddle, t.Pommel, t.Metal)); if (t.Roll) b.Wear(Gear("ross.rolle"), o, Three(t.RollCloth, Rope, t.Metal)); if (t.Bags) foreach (bool right in new[] { false, true }) Flank(b, Gear("ross.tasche"), o, Three(t.Leather * 1.15f, t.Metal, t.Team), right);
            if (man < 0) return o; var spot = Gear("ross.punkte"); V3 ring = spot.Pos[spot.Tri[0]]; var rein = t.Leather * .85f; const float thin = .0042f; m.Rig.Tie = m.Rig.Count; foreach (int k in new[] { Bones.HandL, Bones.FootR, Bones.FootL }) { var j = m.Rig.Joint[man + k]; m.Rig.Add(j.X, j.Y, j.Z); }
            foreach (int s in new[] { -1, 1 })
            {
                // Zügel: vom Gebissring am Hals entlang zur linken Hand; Bogenschützen legen sie verknotet auf den Widerrist
                V3 a = P(s * .073f, .848f, .478f), c = P(s * .054f, .884f, .372f); b.Bone = o + Bones.Skull; Cord(b, o + Bones.Skull, Side(ring, s), o + Bones.Neck2, a, thin, rein); if (t.Loose) { Cord(b, o + Bones.Neck2, a, o + Bones.Neck, P(s * .055f, .815f, .335f), thin, rein); Cord(b, o + Bones.Neck, P(s * .055f, .815f, .335f), o + Bones.Neck, P(0, .802f, .262f), thin, rein); } else { Cord(b, o + Bones.Neck2, a, o + Bones.Neck2, c, thin, rein); Cord(b, o + Bones.Neck2, c, m.Rig.Tie, P(-Bones.Grip.X + s * .008f, Bones.Grip.Y, Bones.Grip.Z), thin, rein); }
                // Steigbügel am Fuß, Riemen zum Sattel
                int foot = m.Rig.Tie + (s > 0 ? 1 : 2); float x = s * .0560f; On(b, foot); var iron = t.Metal * .9f; b.At(0, 0, 0).Beam(P(x - .027f, -.0915f, .036f), P(x + .027f, -.0915f, .036f), .030f, .006f, iron); V3 Arch(int i) { float w = MathF.PI * i / 6; return P(x - .029f * MathF.Cos(w), -.090f + .088f * MathF.Pow(MathF.Max(0, MathF.Sin(w)), .8f), .036f); } for (int i = 0; i < 6; i++) b.Limb(Arch(i), Arch(i + 1), .0042f, .0042f, iron, 4); Cord(b, o, P(s * .150f, .60f, seat.Z + .035f), foot, P(x, -.002f, .036f), .0075f, t.Leather * .8f);
            }
            b.Bone = 0; b.At(0, 0, 0); return o;
        }
        /// <summary>Teil der linken Seite; rechts gespiegelt (Rumpf und Kruppe bleiben dieselben Knochen, die Beine tauschen).</summary>
        static void Flank(MeshData b, Piece p, int o, Func<int, Rgb?> dye, bool right)
        {
            if (!right) { b.Wear(p, o, dye); return; } int from = b.Pos.Count; b.Wear(p, o, dye); V3 T(V3 q) => P(-q.X, q.Y, q.Z); for (int i = from; i < b.Pos.Count; i++) { b.Pos[i] = T(b.Pos[i]); b.Nor[i] = T(b.Nor[i]); var k = b.Skin[i]; b.Skin[i] = (Other(k.a), Other(k.b), k.w); } byte Other(byte x) { int l = x - o - Bones.Legs; return l < 0 || l >= 4 * Bones.Leg ? x : (byte)(o + Bones.Legs + (l / Bones.Leg ^ 1) * Bones.Leg + l % Bones.Leg); } for (int i = from; i + 2 < b.Pos.Count; i += 3) b.Swap(i + 1, i + 2);
        }
        /// <summary>Zugpferd mit Kumt, Sielen und Scheuklappen; liefert den ersten Knochen. ring und eye: Gebissring und Zügelauge links.</summary>
        static int DraughtHorse(Model m, Coat coat, Rgb team, out V3 ring, out V3 eye, out V3 hook)
        {
            int o = Creature(m, "gaul", 1.2f, out var seat); m.Rig.Horse = o; m.Rig.Seat = seat; m.Rig.ManeSide = -1; var b = m.Parts[0].Mesh; b.Weigh = null; b.Group(); b.Hide(Gear("gaul"), o, coat.At); Gaze(b, "gaul", o); Locks(b, "gaul.maehne", o, coat.Mane); Locks(b, "gaul.schopf", o, coat.Mane); Locks(b, "gaul.schweif", o, coat.Tail); Locks(b, "gaul.koeten", o, coat.Socks != 0 ? coat.White : coat.Points * 1.6f);
            var leather = Leather * .75f; b.Wear(Gear("gaul.zaum"), o, Straps(leather, Brass, team)).Wear(Gear("gaul.sielen"), o, Straps(leather, Brass, team)).Wear(Gear("gaul.kumt"), o, Three(Leather * .9f, leather, team)); var s = Gear("gaul.punkte"); ring = s.Pos[s.Tri[0]]; eye = s.Pos[s.Tri[1]]; hook = s.Pos[s.Tri[2]]; return o;
        }
    }
}

using System.Linq;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Völkertafel für die Wahl vor der Partie und für die Hilfe: links alle Völker, rechts das Schaustück mit Stärken und Sondertruppen.</summary>
    static class Folks
    {
        /// <summary>Wie sich jedes Volk am besten spielt, der Reihe nach wie Defs.FactionNames.</summary>
        static readonly string[] Ways =
        {
            "Wächst schnell und ersetzt Verluste leicht. Gut für lange Partien mit viel Fußvolk.",
            "Zähes Fußvolk und volle Silberkammern. Rückt langsam vor und hält, was es hat.",
            "Schnelle, günstige Reiter: zuschlagen, verschwinden und anderswo wieder auftauchen.",
            "Weit reichende Bögen und billige Türme: Land nehmen und befestigen.",
            "Heilkundige halten das Heer am Leben, der Handelsplatz gleicht jeden Mangel aus.",
            "Braucht wenig Holz und baut früh viel. Greift aus dem Hinterhalt an.",
            "Ritter, die mehr aushalten, und günstige Festen: von dort aus das Land beherrschen.",
            "Schnelles Fußvolk und günstige Schiffe: an Küsten landen, wo niemand wacht.",
            "Donnerrohre ohne teure Forschung und rascher Nachschub: jede Mauer sturmreif schießen."
        };
        static int shown, aim = -1; static float since; public const float Grid = 400;
        public static string Name(Faction f) => f == GameSetup.Lot ? "Zufall" : Defs.FactionNames[(int)f];
        public static string Info(Faction f) => f == GameSetup.Lot ? "Wird beim Start ausgelost." : Defs.FactionInfo[(int)f];
        /// <summary>Was die Tafel als Erstes zeigt.</summary>
        public static void Show(Faction f) { shown = Mathf.Min((int)f, Defs.FactionNames.Length); aim = -1; }

        /// <summary>Knopf mit Bild und Namen des Volkes; öffnet die Tafel.</summary>
        public static bool Button(Rect r, int owner, Faction f, bool enabled)
        {
            bool hit = Ui.SlotBtn(r, enabled); if (f == GameSetup.Lot) Ui.Die(new Vector2(r.x + 18, r.y + r.height / 2), 11); else Ui.Image(new Rect(r.x + 3, r.y + 2, 28, 28), Icons.Get(Showpiece.Own(f).troop, owner, f));
            Ui.Label(new Rect(r.x + 37, r.y, r.width - 50, r.height), Name(f), Ui.Entry, enabled ? Ui.Text.Color : new Color(.55f, .52f, .47f)); if (enabled) Ui.Arrow(new Vector2(r.xMax - 12, r.y + r.height / 2), 4.5f, false, Ui.Gold); if (hit) Sound.I.Play(Sfx.Click); return hit;
        }

        /// <summary>Zeichnet die Tafel und gibt das angeklickte Volk zurück. pick: zur Wahl, dann gibt es auch „Zufall“; sonst nur zum Nachlesen.</summary>
        public static Faction? Table(Rect r, int owner, Faction chosen, bool pick)
        {
            Faction? hit = null; const float T = 128, G = 8; int n = Defs.FactionNames.Length, over = -1; float lot = pick ? 48 : 0, tall = (r.height - (pick ? lot + G : 0) - 2 * G) / 3;
            for (int i = 0; i < n; i++)
            {
                var c = new Rect(r.x + i % 3 * (T + G), r.y + i / 3 * (tall + G), T, tall); bool on = pick ? chosen == (Faction)i : shown == i; if (Ui.SlotBtn(c, true, on)) { hit = (Faction)i; shown = i; } if (Ui.Hover(c)) over = i;
                float s = Mathf.Min(T - 2, tall - 32); Ui.Image(new Rect(c.x + (T - s) / 2, c.y + 4 + (tall - 32 - s) / 2, s, s), Icons.Get(Showpiece.Own((Faction)i).troop, owner, (Faction)i)); Ui.Label(new Rect(c.x, c.yMax - 28, T, 24), Defs.FactionNames[i], Ui.Label16, on || over == i ? Colors.White : Ui.Text.Color);
            }
            if (pick) { var c = new Rect(r.x, r.yMax - lot, Grid, lot); if (Ui.SlotBtn(c, true, chosen == GameSetup.Lot)) hit = GameSetup.Lot; if (Ui.Hover(c)) over = n; Ui.Die(new Vector2(c.x + 36, c.y + lot / 2), 15); Ui.Label(new Rect(c.x + 66, c.y, c.width - 70, lot), "Zufall: Das Los entscheidet beim Start", Ui.Entry); }
            // Erst wer kurz verweilt, wechselt die Ansicht
            if (over != aim) { aim = over; since = App.Now; } if (over >= 0 && App.Now - since > .12f) shown = over; if (hit != null) Sound.I.Play(Sfx.Click);
            About(new Rect(r.x + Grid + 18, r.y, r.width - Grid - 18, r.height), owner); return hit;
        }
        /// <summary>Beschreibung einer Truppe, darunter ihre Werte, wenn der Platz reicht.</summary>
        static void Tell(Rect r, Def d)
        {
            Ui.Label(r, d.Info, Ui.Text); if (Ui.Height(d.Info, Ui.Text, r.width) > r.height - 18) return;
            string cost = string.Join(", ", Enumerable.Range(0, 4).Where(i => d.Cost[i] > 0).Select(i => d.Cost[i] + " " + Defs.ResNames[i]));
            string line = $"Leben {d.Hp}   Angriff {d.Attack}{(d.Volley > 1 ? " × " + d.Volley : "")}   Rüstung {d.Armor}/{d.PierceArmor}" + (d.Pierce ? $"   Reichweite {d.Range / (float)Defs.One:0.#}" : "") + $"   {cost}   ab {Defs.EraNames[d.Era]}";
            Ui.Label(new Rect(r.x, r.yMax - 17, r.width + 8, 18), Ui.Width(line, Ui.Small) > r.width ? line.Replace("   ", "  ") : line, Ui.Small);
        }
        static readonly Style tune = new Style { Size = 12, Align = HorizontalAlignment.Right };
        static void About(Rect r, int owner)
        {
            if (shown >= Defs.FactionNames.Length)
            {
                var all = new Rect(r.x, r.y, r.width, r.height); Ui.Dusk(all); Ui.Die(new Vector2(r.x + r.width / 2, r.y + r.height * .4f), 88); Ui.Label(new Rect(r.x, r.y + r.height * .66f, r.width, 34), "Zufall", Ui.CenterHead); Ui.Label(new Rect(r.x + 60, r.y + r.height * .66f + 40, r.width - 120, 80), "Beim Start wird ein Volk ausgelost, das sonst niemand spielt. Bis dahin weiß keiner, gegen wen es geht.", new Style { Align = HorizontalAlignment.Center }); return;
            }
            var f = (Faction)shown; var (troop, ship) = Showpiece.Own(f); const float B = 112; float low = 32 + 65 + B + (ship != Kind.None ? B + 8 : 0) + 6, y = r.yMax - low; var top = new Rect(r.x, r.y, r.width, r.height - low - 6); float see = Showpiece.Show(f, owner);
            void Picture(Rect q, Showpiece.View v) { Ui.Dusk(q); Ui.Image(q, Showpiece.Picture(v, new Vector2(q.width, q.height) * Ui.Scale), new Color(1, 1, 1, see)); Ui.Brass(q); }
            Picture(top, Showpiece.View.All); Showpiece.Handle(top); var pale = new Color(.95f, .92f, .84f, .9f); if (Ui.Hover(top)) Ui.Shadow(new Rect(top.x + 10, top.yMax - 22, 300, 18), "Ziehen dreht, das Mausrad holt heran.", Ui.Small, pale);
            Ui.Shadow(new Rect(top.xMax - 270, top.yMax - 22, 260, 18), "Musik: " + Songs.List[Songs.Anthems[shown]].name, tune, pale);
            Ui.Label(new Rect(r.x, y, 260, 28), Defs.FactionNames[shown], Ui.Head); Ui.Label(new Rect(r.x + 200, y, r.width - 200, 28), "Wunder: " + Defs.WonderNames[shown], Ui.Right); y += 32;
            string told = Defs.FactionInfo[shown]; int cut = told.IndexOf(" Einzigartig"); float half = r.width * .46f, line = y; foreach (string s in told[..cut].TrimEnd('.').Split(", ")) { Ui.Fill_(new Rect(r.x + 3, line + 8, 5, 5), Ui.Gold); Ui.Label(new Rect(r.x + 16, line, half - 16, 20), char.ToUpper(s[0]) + s[1..], Ui.Text); line += 19; }
            Ui.Label(new Rect(r.x + half + 8, y, r.width - half - 8, 60), Ways[shown], Ui.Text); y += 65;
            foreach (var (k, v) in new[] { (troop, Showpiece.View.Troop), (ship, Showpiece.View.Ship) }) if (k != Kind.None) { var d = Defs.Get(k); Picture(new Rect(r.x, y, B, B), v); Ui.Label(new Rect(r.x + B + 12, y, 300, 22), d.Name, Ui.Entry, Ui.Gold); Tell(new Rect(r.x + B + 12, y + 25, r.width - B - 12, B - 25), d); y += B + 8; }
        }
    }
}

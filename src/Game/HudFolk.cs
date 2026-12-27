using System.Linq;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Wer man ist: kurze Ansage zu Beginn der Partie.</summary>
    sealed partial class Hud
    {
        float herald = -1;
        /// <summary>Verbündete oder Gegner mit ihrem Volk; sind es viele, nur die Völker.</summary>
        string Side(bool mine)
        {
            var l = W.Players.Where(p => p.Active && p.Id != m.Me && p.Team == m.P.Team == mine).ToArray(); string folk(Player p) => Defs.FactionNames[(int)p.Faction]; return string.Join(", ", l.Select(p => (l.Length < 4 ? $"{p.Name} ({folk(p)})" : folk(p)).Replace(' ', '\u00A0')));
        }
        /// <summary>Nennt acht Sekunden lang das eigene Volk und seine Stärken, darunter alle Mitspieler; wichtig vor allem, wenn das Los entschieden hat.</summary>
        void Herald()
        {
            if (herald < 0) herald = App.Now; float t = App.Now - herald, a = Mathf.SmoothStep(.3f, 1.1f, t) * (1 - Mathf.SmoothStep(7, 8, t)); if (a <= .01f) return;
            var f = m.P.Faction; string told = Defs.FactionInfo[(int)f]; int cut = told.IndexOf(" Einzigartig"); bool lot = Options.Folk == (int)GameSetup.Lot && W.Tick < 600; Color Ink(Color c) => new Color(c, c.A * a);
            const float w = 760; string pals = Side(true), foes = Side(false); if (pals != "") pals = "Verbündet: " + pals; if (foes != "") foes = (Raid ? "Angreifer: " : "Gegner: ") + foes;
            // Lange Namen brauchen zwei Zeilen
            float Tall(string s) => s == "" ? 0 : Mathf.Max(20, Ui.Height(s, Ui.Center, w - 80) - 2); float more = Tall(pals) + Tall(foes); if (more > 0) more += 8;
            float x = (Ui.W - w) / 2, y = Mathf.Max(Mathf.Max(178, 92 + Below + Crest), haltBox.yMax + 12) - 10 * (1 - Mathf.SmoothStep(.3f, 1.1f, t)); Ui.Band(new Rect(x, y, w, 136 + more), a);
            Ui.Image(new Rect(x + 60, y + 8, 120, 120), Icons.Get(Showpiece.Own(f).troop, m.Me, f), new Color(1, 1, 1, a)); float tx = x + 170, tw = w - 340;
            Ui.Shadow(new Rect(tx, y + 8, tw, 22), lot ? "Das Los ist gefallen: Du führst die" : "Du führst die", Ui.Center, Ink(Ui.Text.Color)); Ui.Shadow(new Rect(tx, y + 28, tw, 52), Defs.FactionNames[(int)f], Ui.Big, Ink(Ui.Gold));
            string gift = told[..cut].TrimEnd('.'); Ui.Shadow(new Rect(tx - 60, y + 85, tw + 120, 20), gift, Ui.Width(gift, Ui.Center) > tw + 118 ? Ui.Middle : Ui.Center, Ink(Ui.Text.Color)); Ui.Shadow(new Rect(tx - 60, y + 106, tw + 120, 20), told[(cut + 1)..].TrimEnd('.'), Ui.Center, Ink(new Color(.8f, .76f, .66f)));
            float line = y + 134; if (more > 0) Ui.Fill_(new Rect(x + w / 2 - 150, line - 1, 300, 1), new Color(Ui.Gold, .5f * a)); foreach (string s in new[] { pals, foes }) { Ui.Shadow(new Rect(x + 40, line + 4, w - 80, Tall(s)), s, Ui.Center, Ink(Ui.Text.Color)); line += Tall(s); }
        }
    }
}

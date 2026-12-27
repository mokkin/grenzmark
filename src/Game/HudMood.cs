using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Stimmungsfeld: Steuern und Rationen einstellen, sehen, was die Leute bewegt, was im Lager liegt und welche Werkstatt stillsteht.</summary>
    sealed partial class Hud
    {
        public const float MoodW = 416;
        public bool ShowMood; float moodH = 470; int stuck;
        Rect MoodBox => new Rect(Ui.W - MoodW - 8, 76 + (m.Watching ? Below - 26 : 0), MoodW, moodH);
        static readonly Color Good = new Color(.56f, .86f, .45f), Bad = new Color(1, .52f, .42f), Warn = new Color(1, .84f, .5f);
        public static Color Temper(float mood) => mood < 50 ? Mix(new Color(.86f, .27f, .2f), new Color(.93f, .76f, .32f), mood / 50) : Mix(new Color(.93f, .76f, .32f), new Color(.45f, .8f, .36f), (mood - 50) / 50);
        static string Name(Res r) => Defs.ResNames[(int)r];
        /// <summary>Halbe Stücke ohne unnötige Nachkommastelle.</summary>
        static string Half(int halves) => halves % 2 == 0 ? (halves / 2).ToString() : halves / 2 + ",5";

        /// <summary>Knopf in der Kopfleiste: Gesicht, Zahl und die Richtung, in die es gerade geht.</summary>
        void MoodButton(float x)
        {
            var p = m.P; var r = new Rect(x, 4, 154, 26); int goal = W.SwayOf(p).Goal; if (Ui.SlotBtn(r, on: ShowMood)) { ShowMood = !ShowMood; Sound.I.Play(Sfx.Click); }
            Ui.Face_(new Vector2(r.x + 15, r.y + 13), 9.5f, p.Mood / 100f, Temper(p.Mood)); Ui.Label(new Rect(r.x + 31, r.y, 122, r.height), $"Stimmung {p.Mood}", Ui.Entry, Ui.Text.Color); if (goal != p.Mood) Ui.Arrow(new Vector2(r.xMax - 11, r.y + 13), 5, goal > p.Mood, goal > p.Mood ? Good : Bad);
        }

        void MoodPanel()
        {
            if (!ShowMood) return;
            var p = m.P; var box = MoodBox; Ui.Panel(box); float x = box.x + 16, y = box.y + 12, w = box.width - 32; var sway = W.SwayOf(p); int goal = sway.Goal, folk = W.SettlersOf(m.Me);
            Ui.Face_(new Vector2(x + 13, y + 13), 13, p.Mood / 100f, Temper(p.Mood)); Ui.Label(new Rect(x + 36, y, 220, 26), $"Stimmung {p.Mood}", Ui.Head); if (Ui.Btn(new Rect(box.xMax - 40, y - 2, 28, 26), "×")) ShowMood = false; y += 36;
            Ui.Fill_(new Rect(x, y, w, 12), new Color(.05f, .045f, .04f)); Ui.Fill_(new Rect(x + 1, y + 1, (w - 2) * p.Mood / 100, 10), Temper(p.Mood)); foreach (int q in new[] { World.Leaving, World.Joining }) Ui.Fill_(new Rect(x + w * q / 100, y, 1, 12), new Color(1, 1, 1, .45f)); Ui.Fill_(new Rect(x + w * goal / 100 - 1.5f, y - 4, 3, 20), Ui.Gold); y += 18;
            Ui.Label(new Rect(x, y, w, 18), (goal == p.Mood ? "Bleibt so" : (goal > p.Mood ? "Steigt" : "Sinkt") + " auf " + goal) + $"   ·   Arbeitstempo {W.Vigor(m.Me)} %", Ui.Small); y += 26;

            // Eine Zeile mit vier Stufen, darunter, was die gewählte bewirkt
            void Step(string name, string[] levels, int now, Cmd cmd, string effect, int mood)
            {
                Ui.Label(new Rect(x, y, 80, 28), name, Ui.Entry, Ui.Gold); int pick = Ui.Choice(new Rect(x + 78, y, w - 78, 28), levels, now); if (pick != now) m.Client.Issue(new Command { Type = cmd, Arg = (byte)pick }); y += 32;
                Ui.Label(new Rect(x + 78, y, w - 78, 18), effect, Ui.Small); Ui.Label(new Rect(x + w - 60, y - 1, 60, 18), Signed(mood), Ui.Right, Tint(mood)); y += 26;
            }
            Step("Steuern", World.TaxNames, p.Tax, Cmd.Tax, p.Tax == 0 ? "Kein Silber" : $"+{Half(folk * World.TaxHalves[p.Tax])} Silber je Minute", sway.Tax);
            int eat = p.Pop * World.RationHalves[p.Ration]; Step("Rationen", World.RationNames, p.Ration, Cmd.Ration, p.Ration == 0 ? "Niemand bekommt zu essen" : $"{Half(eat)} Rationen je Minute für {p.Pop} Köpfe", sway.Food); y += 2;

            // Links, was die Leute bewegt, rechts die Waren
            float half = w / 2 - 10, top = y; void Row(string a, string b, Color c, float at) { Ui.Label(new Rect(at, y, half, 18), a, Ui.Text); Ui.Label(new Rect(at, y - 1, half, 20), b, Ui.Right, c); y += 19; }
            Ui.Label(new Rect(x, y, half, 20), "Was sie bewegt", Ui.Text, Ui.Gold); y += 22; Row("Grundstimmung", "50", Ui.Text.Color, x);
            foreach (var (name, v) in new[] { ("Steuern", sway.Tax), ("Rationen", sway.Food), ("Frisches Brot", sway.Bread), ("Bier", sway.Beer), ("Marksteine", sway.Marks), ("Reliquien, Wunder", sway.Faith), ("Trauer", sway.Grief), ("Wohnungsnot", sway.Crowd) }) Row(name, Signed(v), Tint(v), x);
            float end = y; y = top; float right = x + w / 2 + 10; Ui.Label(new Rect(right, y, half, 20), "Waren im Lager", Ui.Text, Ui.Gold); y += 22; for (var r = Res.Grain; r <= Res.Beer; r++) Row(Name(r), p.Stock[(int)r].ToString(), Ui.Text.Color, right);
            int guests = W.GuestsOf(m.Me); y += 3; void Lasts(string what, int stock, int per) { if (per > 0 && stock > 0) { Ui.Label(new Rect(right, y, half, 18), $"{what} reicht {Math.Min(99, stock / per)} min", Ui.Small); y += 16; } }
            Lasts("Brot", p.Stock[(int)Res.Bread] * World.BreadRations * 2, eat); Lasts("Bier", p.Stock[(int)Res.Beer] * World.HeadsPerBeer, guests); y = Mathf.Max(end, y) + 6;

            // Woran es gerade hakt
            void Hint(string s, Color c) { float h = Ui.Height(s, Ui.Small, w); Ui.Label(new Rect(x, y, w, h + 2), s, Ui.Small, c); y += h + 4; }
            if (p.Fed < 100 && p.Ration > 0) Hint($"Nur {p.Fed} % der Rationen kommen auf den Tisch: Es fehlt Nahrung.", Bad); if (p.Mood < World.Leaving) Hint($"Unter {World.Leaving} packen Leute ihr Bündel und gehen.", Bad);
            else if (p.Mood >= World.Joining) Hint(p.Pop >= p.PopCap ? "Leute wollen zuziehen, aber es fehlt Wohnraum: Baue Hütten." : folk >= World.JoinLimit ? "Die Siedlung ist groß genug, von selbst zieht niemand mehr zu." : "Neue Siedler ziehen von selbst zu.", p.Pop >= p.PopCap ? Warn : Good);
            var idle = new List<Entity>(); string wait = ""; bool any = false, tavern = false; foreach (var b in W.Buildings) { if (b.Owner != m.Me || b.Dead || !b.Built) continue; tavern |= b.Def.Guests > 0; if (!b.Def.Crafts) continue; any = true; if (W.WorkerOf(b) == null) { if (!p.Alarm) idle.Add(b); } else if (Starved(b) && !wait.Contains(b.Def.Name)) wait += (wait == "" ? "" : ", ") + b.Def.Name + " auf " + Name(b.Def.In); }
            if (idle.Count > 0)
            {
                string names = ""; foreach (var b in idle) if (!names.Contains(b.Def.Name)) names += (names == "" ? "" : ", ") + b.Def.Name; Ui.Label(new Rect(x, y + 4, w - 84, 18), "Ohne Arbeiter: " + names, Ui.Small, Warn);
                if (Ui.Btn(new Rect(x + w - 78, y, 78, 24), "Zeigen")) { var b = idle[stuck++ % idle.Count]; m.Selection.Clear(); m.Selection.Add(b); m.Rig.JumpTo(b.X * Util.F, b.Y * Util.F); } y += 28;
            }
            if (wait != "") Hint("Es wartet: " + wait + ".", Warn); if (tavern && p.Stock[(int)Res.Beer] == 0) Hint("Die Schenke hat kein Bier.", Warn);
            if (!any) Hint($"Ein Brot sättigt so viele wie {World.BreadRations} Nahrung: Weizenfeld, Mühle und Bäckerei stehen im Baumenü unter „Versorgung“.", Ui.Small.Color); moodH = y + 8 - box.y;
        }
        static string Signed(int v) => v == 0 ? "0" : v > 0 ? "+" + v : "−" + -v;
        static Color Tint(int v) => v > 0 ? Good : v < 0 ? Bad : Ui.Small.Color;
        /// <summary>Steht der Arbeiter mit leeren Händen da, weil die Zutat fehlt?</summary>
        bool Starved(Entity b) => b.Amount == 0 && W.WorkerOf(b) is { CarryAmount: 0 } && W.Players[b.Owner].Stock[(int)b.Def.In] < World.Batch;

        /// <summary>Zustand von Feld, Werkstatt, Schenke und Lager für die Auswahlanzeige.</summary>
        string Trade(Entity b)
        {
            var d = b.Def; var p = m.P; string Has(Res r) => Name(r) + " " + p.Stock[(int)r];
            if (d.Crafts) return $"\nMacht aus {Name(d.In)} {Name(d.Out)}.   Im Lager: {Has(d.In)}, {Has(d.Out)}\n" + (W.WorkerOf(b) == null ? "Kein Arbeiter: Wähle einen Siedler und klicke mit rechts hierher." : Starved(b) ? $"Wartet auf {Name(d.In)}." : "In Betrieb.");
            if (b.Kind == Kind.Weir) return $"\nBringt {Name(b.Yields)}. " + (W.WorkerOf(b) == null ? "Niemand leert sie: Schicke einen Fischerkahn mit rechts hierher." : "Wird regelmäßig geleert.");
            if (d.Tilled) return $"\nBringt {Name(b.Yields)}. " + (W.WorkerOf(b) == null ? "Liegt brach: Schicke einen Siedler mit rechts hierher." : "Wird bestellt.");
            if (d.Guests > 0) return $"\nPlatz für {d.Guests} Gäste.   Bier im Lager: {p.Stock[(int)Res.Beer]}\n" + (p.Stock[(int)Res.Beer] == 0 && p.Merry == 0 ? "Es gibt kein Bier." : $"{p.Merry} % deiner Leute bekommen Bier.");
            if (d.IsDropOff) return $"\n{Has(Res.Grain)}   {Has(Res.Flour)}   {Has(Res.Bread)}   {Has(Res.Hops)}   {Has(Res.Beer)}";
            return "";
        }
    }
}

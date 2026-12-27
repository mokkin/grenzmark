using System;
using System.Collections.Generic;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Anzeige beim Zusehen: Tabelle der Spieler; in Aufzeichnungen dazu die Zeitleiste mit Gefechten und Wendepunkten und der Einstieg ins eigene Spiel. Die Leiste der Zuschauer im Netz steht in HudNet.cs.</summary>
    sealed partial class Hud
    {
        float ReelW => m.Live ? 690 : 880; float ReelH => m.Live ? 44 : 86; Rect ReelBox => new Rect((Ui.W - ReelW) / 2, 42, ReelW, ReelH);
        Rect ReelBar { get { var b = ReelBox; return new Rect(b.x + 12, b.y + 46, b.width - 24, 30); } }
        /// <summary>So viel weiter unten beginnt alles andere, wenn oben die Zeitleiste liegt.</summary>
        float Below => m.Watching ? ReelH + 8 : 0;
        static string When(int ticks) { int s = Math.Max(0, ticks / Defs.TicksPerSecond); return s < 3600 ? $"{s / 60}:{s % 60:00}" : $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}"; }
        float[] hills = Array.Empty<float>(); int hillsAt = -1; float leapAt, overAt; string reelNote; float reelX; int heir;

        public void Inherit(Hud old) { ShowMood = old.ShowMood; hills = old.hills; hillsAt = old.hillsAt; overAt = App.Now; }
        /// <summary>Alles, was beim Zusehen über dem Bild liegt.</summary>
        void Viewing()
        {
            if (!m.Arrived && m.Live) { Loading(); return; } bool leap = m.Client.CatchingUp && m.Replay; if (!leap) leapAt = App.Now; Ui.Live = !Modal; reelNote = null; Shadowed(); if (!leap) { HealthBars(); Heads(); Steps(); DragBox(); Beacons(); }
            TopBar(); if (!leap) { Terms(); Floats(); LogLines(); MoodPanel(); } Points(); if (m.Live) Gallery(); else Reel(); Standstill();
            Ui.Panel(Bottom); Roster(); if (!leap) Info(); Minimap();
            float under = ReelBox.yMax + 6; if (note != null) { reelNote = note; reelX = noteX; if (noteY > 40) under = noteY; note = null; noteY = 40; }
            float drop = 0; if (reelNote != null) { var part = reelNote.Split('\n'); float w = 0; foreach (string s in part) w = Mathf.Max(w, Ui.Width(s, Ui.Text)); w = Mathf.Min(400, w + 4); float h = Ui.Height(reelNote, Ui.Text, w) + 16; var r = new Rect(Mathf.Clamp(reelX, 8, Ui.W - w - 30), under, w + 22, h); Ui.Panel(r); Ui.Label(new Rect(r.x + 11, r.y + 8, w, h), reelNote, Ui.Text); drop = h + 6; }
            Chat(); if (m.Live) { if (m.Client.Adrift) Banner(Stranded, drop); else if (m.Client.CatchingUp && !m.Standing) Banner("Dein Spiel holt auf …", drop); else if (W.Over && !ShowEnd) Banner(Verdict(), drop); else if (W.Tick == 0 && m.Client.Eyes == Net.Eyes.Later && !Raid && !m.Standing) Banner("Du siehst alles zwei Minuten später. Gleich geht es los …", drop); }
            else if (leap) { if (App.Now - leapAt > .25f) Banner($"Springe zu {When(m.Client.Goal)} …", drop); } else if (m.Client.Ended) Banner(W.Over ? Verdict() : "Hier endet die Aufzeichnung.", drop); else if (!W.Over) overAt = App.Now; else if (App.Now - overAt < 7) Banner(Verdict(), drop);
            Ui.Live = true; if (ask != Question.None) Ask(); else if (ShowHelp) Help(() => { ShowHelp = false; Halt(); }); else if (options || menu) Menu(); else if (Gathering) Gather(); else if (ShowEnd) End();
        }
        /// <summary>Leichter Schatten hinter der Leiste, damit sie sich auch vor hellem Boden abhebt.</summary>
        void Shadowed() { var b = ReelBox; for (int i = 1; i < 5; i++) Ui.Fill_(new Rect(b.x - i * 1.5f, b.yMax, b.width + i * 3, i * 1.5f), new Color(0, 0, 0, .07f)); }

        // ------------------------------------------------------------ Zeitleiste
        void Hint(Rect r, string s) { if (Ui.Hover(r)) { reelNote = s; reelX = r.x; } }
        void Reel()
        {
            var c = m.Client; var b = ReelBox; Ui.Panel(b); float x = b.x + 12, y = b.y + 10; const float H = 28;
            Rect Next(float w, float gap = 3) { var r = new Rect(x, y, w, H); x += w + gap; return r; }
            bool Key_(Rect r, Ui.Reel what, string tip, bool on = false) { bool hit = Ui.SlotBtn(r, on: on); Ui.Sign(new Vector2(r.x + r.width / 2, r.y + H / 2), 8, what, Ui.Text.Color); Hint(r, tip); return hit; }
            if (Key_(Next(40), Ui.Reel.Back, "30 Sekunden zurück\nTaste Bild auf")) m.Wind(-30);
            if (Key_(Next(48), c.Paused || c.Ended ? Ui.Reel.Play : Ui.Reel.Pause, c.Ended ? "Noch einmal von vorn\nLeertaste" : c.Paused ? "Weiter\nLeertaste" : "Anhalten\nLeertaste")) m.PlayPause();
            if (Key_(Next(40, 12), Ui.Reel.Forward, "30 Sekunden vor\nTaste Bild ab")) m.Wind(30);
            foreach (float p in Match.Paces) { var r = Next(p < 1 ? 38 : 32, p == 8 ? 12 : 3); if (Ui.SlotBtn(r, on: Mathf.IsEqualApprox(c.Speed, p))) { c.Speed = p; Sound.I.Play(Art.Sfx.Click); } Ui.Label(r, p < 1 ? "½×" : $"{p:0}×", Ui.Middle); Hint(r, p < 1 ? "Halbes Tempo\nTasten Plus und Minus" : p == 1 ? "Wie damals gespielt\nTasten Plus und Minus" : $"{p:0}-faches Tempo\nTasten Plus und Minus"); }
            Ui.Label(Next(128, 8), $"{When(W.Tick)} / {When(c.Length)}", Ui.Label16, Ui.Gold);
            var fight = Next(44); if (Ui.SlotBtn(fight, c.Past.Fights.Count > 0)) m.ToFight(In.Shift); Ui.Swords(new Vector2(fight.x + 22, fight.y + 14), 8, new Color(.95f, .9f, .8f, c.Past.Fights.Count > 0 ? 1 : .35f)); Hint(fight, "Zum nächsten Gefecht springen\nTaste N, mit Umschalt zum vorigen");
            var play = new Rect(b.xMax - 12 - 138, y, 138, H); Sight(new Rect(play.x - 6 - 184, y, 184, H), "sah und kannte");
            if (Ui.Btn(play, "Ab hier spielen", CanFork)) { heir = m.P.Defeated ? W.Players[Array.FindIndex(W.Players, Heirs)].Id : m.Me; ask = Question.Fork; Halt(); } Hint(play, CanFork ? "Die Partie an dieser Stelle selbst übernehmen\nDie Aufzeichnung bleibt erhalten." : "Die Partie ist hier schon entschieden.");
            Bar(ReelBar);
        }
        bool CanFork => !W.Over && !m.Client.CatchingUp && Array.Exists(W.Players, Heirs);
        /// <summary>Wen kann man an dieser Stelle übernehmen? Angreifer im Überfallmodus nicht.</summary>
        static bool Heirs(Player p) => p.Active && !p.Raider && !p.Defeated;
        /// <summary>Kürzt eine Zeile, bis sie passt.</summary>
        static string Clip(string s, Style st, float w) { if (Ui.Width(s, st) <= w) return s; while (s.Length > 1 && Ui.Width(s + "…", st) > w) s = s[..^1]; return s.TrimEnd() + "…"; }

        void Bar(Rect r)
        {
            var c = m.Client; var past = c.Past; int now = c.Goal >= 0 ? c.Goal : W.Tick; float all = Mathf.Max(1, c.Length); float At(int tick) => r.x + r.width * Util.Clamp01(tick / all);
            Ui.Fill_(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), new Color(.04f, .03f, .025f)); Ui.Fill_(r, new Color(.15f, .125f, .1f)); Ui.Fill_(new Rect(r.x, r.y, At(now) - r.x, r.height), new Color(.27f, .215f, .15f));
            // Je höher, desto mehr Verluste: Wurzel, damit kleine Gefechte neben großen Schlachten sichtbar bleiben
            if (hillsAt != past.Tick) { hillsAt = past.Tick; int n = (int)(r.width / 3); var h = new float[n]; float top = 0; for (int i = 0; i < past.Heat.Length; i++) { int k = Math.Min(n - 1, (int)((i + .5f) * Chronicle.Span / all * n)); h[k] += past.Heat[i]; } foreach (float v in h) top = Mathf.Max(top, v); for (int i = 0; i < n; i++) h[i] = h[i] <= 0 ? 0 : .12f + .88f * Mathf.Sqrt(h[i] / Mathf.Max(8, top)); hills = h; }
            Ui.Hills(new Rect(r.x, r.y + 3, r.width, r.height - 3), hills, Util.Clamp01(now / all), new Color(.93f, .45f, .22f), new Color(.6f, .27f, .15f));
            for (int step = c.Length > 72000 ? 12000 : c.Length > 24000 ? 6000 : 1200, t = step; t < c.Length; t += step) Ui.Fill_(new Rect(At(t), r.y, 1, 5), new Color(1, .95f, .8f, .28f));
            if (!past.Ready) { float x = At(past.Tick); Ui.Fill_(new Rect(x, r.y, r.xMax - x, r.height), new Color(0, 0, 0, .42f)); if (r.xMax - x > 190) Ui.Label(new Rect(x, r.y, r.xMax - x, r.height), past.Fault ?? "Verlauf wird berechnet …", new Style { Size = 12, Align = HorizontalAlignment.Center, Middle = true }, new Color(.8f, .75f, .66f)); }

            // Wendepunkte und Gefechte; das nächste unter dem Zeiger erklärt sich
            object under = null; float near = 11, mx = Ui.Mouse.X; bool over = Ui.Hover(new Rect(r.x - 6, r.y - 8, r.width + 12, r.height + 14)); void Try(float x, object what) { float d = Mathf.Abs(mx - x); if (over && d < near) { near = d; under = what; } }
            float last = -99; foreach (var f in past.Fights) { float x = At(f.From); if (x - last < 13 && f.Dead < 30) continue; last = x; Try(x, f); }
            foreach (var n in past.Notes) Try(At(n.Tick), n);
            foreach (var n in past.Notes)
            {
                float x = At(n.Tick); var col = Util.Team(n.Player).Lerp(Colors.White, .15f); bool hot = ReferenceEquals(under, n); if (n.What == Chronicle.What.Victory) Ui.Crown(new Vector2(Mathf.Min(x, r.xMax - 9), r.y + 9), hot ? 9.5f : 8, col); else if (n.What == Chronicle.What.Fallen) Ui.Fallen(new Vector2(x, r.y + 8), hot ? 5.5f : 4.5f, col);
                else if (n.What == Chronicle.What.Era) Ui.Pennon(new Vector2(x, r.yMax), hot ? 15 : 12, col); else if (n.What == Chronicle.What.Wave) Ui.Invader(new Vector2(x, r.yMax - 1), hot ? 7.5f : 6, 180, col); else Ui.Pennon(new Vector2(x, r.yMax), hot ? 25 : 22, col);
            }
            last = -99; foreach (var f in past.Fights) { float x = At(f.From); if (x - last < 13 && f.Dead < 30) continue; last = x; bool hot = ReferenceEquals(under, f); Ui.Swords(new Vector2(x, r.y + 8), (hot ? 1.25f : 1) * Mathf.Clamp(4.6f + Mathf.Sqrt(f.Dead) * .5f, 5, 9), hot ? Colors.White : new Color(1, .93f, .8f)); }

            float here = At(now); Ui.Fill_(new Rect(here - 2, r.y - 4, 4, r.height + 8), new Color(.05f, .04f, .03f)); Ui.Fill_(new Rect(here - 1, r.y - 3, 2, r.height + 6), Ui.Gold); Ui.Arrow(new Vector2(here, r.y - 4), 5, false, Ui.Gold);
            bool grip = Ui.Grip(r); if (!over && !grip || !Ui.Live) return; int tick = (int)(Util.Clamp01((mx - r.x) / r.width) * all); bool moved = Ui.Dragged > 4;
            if (grip && moved) under = null; float at = grip || under == null ? Mathf.Clamp(mx, r.x, r.xMax) : -9; if (at >= 0) Ui.Fill_(new Rect(at, r.y - 2, 1, r.height + 4), new Color(1, 1, 1, .75f));
            reelNote = under is Chronicle.Fight g ? Report(g) : under is Chronicle.Note q ? $"{When(q.Tick)}  {q.Text}" : When(tick); reelX = (under is Chronicle.Fight g2 ? At(g2.From) : under is Chronicle.Note q2 ? At(q2.Tick) : mx) - 30;
            if (!Ui.Release(r)) return; Sound.I.Play(Art.Sfx.Click); if (under is Chronicle.Fight go) m.Visit(go); else if (under is Chronicle.Note to) m.Visit(to); else c.Seek(tick);
        }
        /// <summary>Wen ein Gefecht wie viele Leute gekostet hat.</summary>
        string Report(Chronicle.Fight f)
        {
            var who = new List<int>(); for (int i = 0; i < f.Lost.Length; i++) if (f.Lost[i] > 0) who.Add(i); who.Sort((a, b) => f.Lost[b].CompareTo(f.Lost[a])); string s = $"{When(f.From)} bis {When(f.To)}  Gefecht, {f.Dead} Verluste"; foreach (int i in who) s += $"\n{W.Players[i].Name}: {f.Lost[i]}"; return s;
        }

        // ------------------------------------------------------------ Spieler
        static readonly string[] romans = { "I", "II", "III", "IV" };
        static readonly Style cellLeft = new Style { Size = 13, Middle = true }, cellRight = new Style { Size = 13, Middle = true, Align = HorizontalAlignment.Right }, headRight = new Style { Size = 11, Middle = true, Align = HorizontalAlignment.Right }, headLeft = new Style { Size = 11, Middle = true };
        readonly int[] folkOf = new int[GameSetup.MaxPlayers], armyOf = new int[GameSetup.MaxPlayers];
        /// <summary>Alle Spieler auf einen Blick, dort, wo sonst die Befehlsfelder liegen.</summary>
        void Roster()
        {
            Array.Clear(folkOf); Array.Clear(armyOf); foreach (var u in W.Units) { if (u.Owner < 0 || u.Hp <= 0) continue; if (u.Kind == Kind.Settler) folkOf[u.Owner]++; else if (u.IsMilitary) armyOf[u.Owner]++; }
            float x = 10, y = Bottom.y + 6, w = 292, row = 18.4f; var dim = new Color(.72f, .66f, .56f); float[] col = { x + 140, x + 184, x + 234, x + w - 4 }; void Head(float to, string s) => Ui.Label(new Rect(to - 60, y, 60, 17), s, headRight, dim);
            Ui.Label(new Rect(x + 22, y, 90, 17), "Spieler", headLeft, dim); Head(col[0], "Epoche"); Head(col[1], "Siedler"); Head(col[2], "Krieger"); Head(col[3], "Verluste"); y += 18;
            foreach (var p in W.Players)
            {
                if (!p.Active) continue; var r = new Rect(x, y, w, row - 1); bool me = p.Id == m.Me, hot = !p.Raider && Ui.Hover(r);     // Angreifer haben nichts, was sich aus ihrer Sicht zu sehen lohnte
                 Ui.Fill_(r, me ? new Color(.16f, .34f, .32f, .85f) : hot ? new Color(.46f, .36f, .22f, .7f) : new Color(0, 0, 0, .18f)); if (me) Ui.Fill_(new Rect(r.x, r.y, 2, r.height), Ui.Gold);
                var ink = p.Defeated ? new Color(.6f, .56f, .5f) : Ui.Text.Color; Ui.Fill_(new Rect(x + 6, y + 3.5f, 10, 10), Util.Team(p.Id) with { A = p.Defeated ? .5f : 1 }); Ui.Label(new Rect(x + 22, y, 104, r.height), Clip(p.Name, cellLeft, 94), cellLeft, ink);
                void Cell(float to, string s) => Ui.Label(new Rect(to - 60, y, 60, r.height), s, cellRight, ink); Cell(col[0], romans[Mathf.Clamp(p.Era - 1, 0, 3)]);
                if (p.Defeated) Ui.Label(new Rect(col[1] - 40, y, 90, r.height), "besiegt", cellRight, ink); else { Cell(col[1], p.Raider ? "–" : folkOf[p.Id].ToString()); Cell(col[2], armyOf[p.Id].ToString()); } Cell(col[3], p.Losses.ToString());
                if (hot && In.Up(MouseButton.Left)) m.Follow(p.Id); y += row;
            }
        }

        // ------------------------------------------------------------ Ab hier selbst spielen
        void AskToFork()
        {
            var r = Window(560, 252); Ui.Label(new Rect(r.x, r.y + 18, r.width, 34), $"Ab {When(W.Tick)} selbst spielen?", Ui.CenterHead); Ui.Label(new Rect(r.x + 30, r.y + 58, r.width - 60, 48), "Die Partie geht von hier an weiter, alle anderen führt der Computer. Die Aufzeichnung bleibt, wie sie ist.", Ui.Center);
            var able = new List<Player>(); foreach (var p in W.Players) if (Heirs(p)) able.Add(p); int at = Math.Max(0, able.FindIndex(p => p.Id == heir)); Ui.Label(new Rect(r.x + 70, r.y + 120, 130, 34), "Du übernimmst", Ui.Entry); int pick = Ui.Next(new Rect(r.x + 200, r.y + 120, 290, 34), able.ConvertAll(p => p.Name + " · " + Defs.FactionNames[(int)p.Faction]).ToArray(), at); heir = able[pick].Id; Ui.Fill_(new Rect(r.x + 212, r.y + 130, 14, 14), Util.Team(heir));
            if (Ui.Btn(new Rect(r.x + 50, r.yMax - 64, 220, 42), "Nein, weiter ansehen")) { Resume(); return; } if (Ui.Btn(new Rect(r.xMax - 270, r.yMax - 64, 220, 42), "Ja, übernehmen")) App.I.Fork(heir);
        }
    }
}

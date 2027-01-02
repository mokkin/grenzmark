using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    sealed partial class Hud
    {
        readonly Match m; World W => m.W;
        public bool ShowHelp, ShowEnd; bool menu, options, chat, focusChat; string chatText = "";
        public bool Typing => chat || Gathering && Ui.Focused; public bool Modal => menu || App.I.Inviting || ShowHelp || ShowEnd || Gathering || ask != Question.None;
        ImageTexture map; Image mapImg; byte[] px; float mapAt = -9;
        internal const float BottomH = 178, MapR = 118;
        static readonly Key[] Slots = { Key.Q, Key.E, Key.R, Key.T, Key.Z, Key.F, Key.G, Key.J, Key.K, Key.U, Key.Y, Key.X, Key.C, Key.V, Key.B };
        sealed class Card { public string Label, Info; public Kind Icon; public Tech Tech; public Cost Cost; public bool HasCost, Enabled = true, On; public Watch Sign; public Action<Rect, Color> Art; public Action Do; }
        readonly List<Card> cards = new List<Card>();
        /// <summary>Taste des Befehlsfelds mit dieser Aufschrift.</summary>
        public Key KeyOf(string label) { int i = cards.FindIndex(c => c != null && c.Label == label); return i < 0 ? Key.None : Slots[i]; }

        public Hud(Match match) { m = match; Folks.Show(m.P.Faction); px = new byte[W.Size * W.Size * 3]; mapImg = Image.CreateFromData(W.Size, W.Size, false, Image.Format.Rgb8, px); map = ImageTexture.CreateFromImage(mapImg); }
        static Color Mix(Color a, Color b, float t) => a.Lerp(b, t);

        Rect Bottom => new Rect(0, Ui.H - BottomH, Ui.W, BottomH);
        Vector2 MapCenter => new Vector2(Ui.W - MapR - 12, Ui.H - MapR - 8);
        public bool MouseOver
        {
            get
            {
                var p = Ui.Mouse;
                return p.Y < 36 || Bottom.Contains(p) || ShowMood && MoodBox.Contains(p) || ShowAid && AidBox.Contains(p) || (p - MapCenter).Length() < MapR + 6 || !m.Watching && new Rect(Ui.W - 196, 40, 196, 34).Contains(p) || wide > 0 && VacantBox.Contains(p) || OverTerms || m.Watching && ReelBox.Contains(p) || haltBox.Contains(p) || m.Allied && MarkBox.Contains(p);
            }
        }
        public void ToggleMenu()
        {
            if (App.I.Inviting) return;     // Die Tafel schließt sich selbst
            if (ask != Question.None) { if (menu) Resume(); else ask = Question.None; return; }
            if (options) { options = false; return; }
            if (ShowHelp) { ShowHelp = false; Halt(); return; }
            menu = !menu; Halt();
        }

        /// <summary>Seiten des Baumenüs; das letzte Feld schaltet weiter.</summary>
        static readonly (string name, Kind icon, string info, Kind[] list)[] pages =
        {
            ("Siedlung", Kind.Hut, "Häuser, Lager und Kriegsgebäude.", Defs.Buildable), ("Versorgung", Kind.Mill, "Felder, Mühle, Bäckerei, Brauhaus und Schenke.", Defs.Supply), ("Burg", Kind.Bastion, "Mauern, Türme, Gräben, Fallen und Pech.", Defs.Castle)
        };
        int page;

        // ------------------------------------------------------------ Befehlskarten
        void BuildCards()
        {
            cards.Clear();
            var sel = m.Selection; if (!sel.Exists(e => e.Kind == Kind.Settler && e.Owner == m.Me)) page = 0; if (sel.Count == 0 || m.P.Defeated) return; if (!W.Commands(m.Me, sel[0])) { Lodgers(sel[0]); return; }
            var p = m.P;
            if (sel.Exists(e => e.Kind == Kind.Settler))
            {
                // Ohne schiffbares Wasser bleibt der Platz des Hafens leer
                foreach (var k in pages[page].list) if (k == Kind.Harbor && !W.Nautical || !W.Offers(k)) cards.Add(null); else Build(k);
                // Umschalter und Halt liegen auf allen Seiten an derselben Stelle
                while (cards.Count < 13) cards.Add(null);
                cards.Add(new Card { Label = "Halt", Info = "Alle Tätigkeiten abbrechen.", Do = () => m.Issue(Cmd.Stop) });
                int next = (page + 1) % pages.Length; cards.Add(new Card { Label = "Weiter: " + pages[next].name, Icon = pages[next].icon, Info = pages[next].info, Do = () => { page = next; Sound.I.Play(Sfx.Click); } });
            }
            else if (sel[0].IsUnit)
            {
                if (sel.Exists(e => e.Kind == Kind.FishingBoat)) foreach (var k in Defs.Afloat) Build(k);
                if (W.Rules > 6 && sel.TrueForAll(e => e.Kind == Kind.Healer)) cards.Add(new Card { Label = "Be-\nkehren", Info = "Auf einen Gegner einreden, bis er die Seite wechselt; ein Rechtsklick auf ihn tut dasselbe. Mehrere zusammen sind schneller, teure Krieger brauchen länger. Danach sind alle Beteiligten eine Weile in Andacht. Geräte, Schiffe, Gebäude, Heilkundige und Anführer hören nicht zu.", Do = m.BeginAttack });
                if (sel.Exists(e => e.Def.Attack > 0 || e.Crew != null)) cards.Add(new Card { Label = "Angriffs-\nmarsch", Info = "Zum Ziel ziehen und unterwegs jeden Feind bekämpfen." + (sel.Exists(e => e.IsShip && e.Crew != null) ? " Schiffe mit Kriegern an Bord landen an der Küste, und die Mannschaft greift an." : ""), Do = m.BeginAttack });
                cards.Add(new Card { Label = "Halt", Info = "Stehen bleiben.", Do = () => m.Issue(Cmd.Stop) }); Keeping(sel);
                if (sel.Exists(e => e.IsShip && e.Crew != null))
                {
                    cards.Add(new Card { Label = "Ein-\nschiffen", Info = "Krieger ohne Auftrag aus der Nähe an Bord rufen; das Schiff kommt ans Ufer. Einzelne schickst du mit Rechtsklick auf das Schiff, auch Siedler.", Enabled = sel.Exists(e => e.IsShip && e.Crew != null && World.Room(e) > 0), Do = m.Embark });
                    cards.Add(new Card { Label = "An\nLand", Info = "Am nächsten Ufer alle absetzen. Ein Rechtsklick auf Land bringt sie genau dorthin.", Enabled = sel.Exists(e => e.IsShip && e.Crew != null && e.Crew.Count > 0), Do = () => m.Issue(Cmd.Unload, who: e => e.IsShip) });
                }
                if (sel.Exists(e => e.Kind == Kind.SiegeTower))
                {
                    cards.Add(new Card { Label = "Be-\nmannen", Info = "Fußvolk aus der Nähe einsteigen lassen: drei Schützen für die Plattform, sonst Nahkämpfer. Einzelne schickst du mit Rechtsklick auf den Turm hinein.", Enabled = sel.Exists(e => e.Crew != null && World.Room(e) > 0), Do = m.ManTowers });
                    cards.Add(new Card { Label = "Aus-\nsteigen", Info = "Alle verlassen den Turm. Liegt er an der Mauer an, stürmen auch die Schützen hinaus.", Enabled = sel.Exists(e => e.Crew != null && e.Crew.Count > 0), Do = () => m.Issue(Cmd.Unload, who: e => e.Kind == Kind.SiegeTower) });
                }
                if (W.Rules > 2 && sel.Exists(World.Watches))
                {
                    // Zweite Reihe, für alle Truppen an derselben Stelle
                    while (cards.Count < 5) cards.Add(null); bool all = sel.TrueForAll(e => !World.Watches(e) || e.Watch == Watch.Hold);
                    cards.Add(new Card { Label = "Stellung\nhalten", Sign = Watch.Hold, On = all, Info = "Stehen bleiben und nur bekämpfen, was in Reichweite kommt; niemand setzt einem Feind nach. Ein Marschbefehl verlegt die Stellung." + (all ? " Noch einmal drücken hebt den Befehl auf." : ""), Do = () => { m.Issue(Cmd.Hold, arg: (byte)(all ? 0 : 1), append: !all && In.Shift, who: World.Watches); Sound.I.Play(Sfx.Order, .5f); } });
                    cards.Add(new Card { Label = "Gebiets-\nwache", Sign = Watch.Guard, On = sel.TrueForAll(e => !World.Watches(e) || e.Watch == Watch.Guard), Info = $"Ein Gebiet zuweisen: Klick setzt die Mitte, Ziehen bestimmt den Umkreis ({World.GuardMin} bis {World.GuardMax} Felder). Die Truppe verteilt sich darin, bekämpft jeden Feind, der es betritt, und kehrt danach auf ihre Plätze zurück.", Do = m.BeginGuard });
                }
                Drill(sel); Garrison(sel);
            }
            else if (sel[0].Kind == Kind.Tunnel) cards.Add(new Card { Label = "Auf-\ngeben", Info = "Den Stollen aufgeben. Die Mineure kommen wieder heraus.", Do = () => m.Issue(Cmd.Delete) });
            else if (sel[0].Built)
            {
                var b = sel[0]; if (b.Kind == Kind.Pitch && b.Burn == 0) cards.Add(new Card { Label = "An-\nzünden", Info = "Das Pech in Brand stecken. Das Feuer springt auf angrenzende Pechfelder über und trifft alle, die darin stehen.", Do = () => m.Issue(Cmd.Ignite) });
                foreach (var k in m.W.TrainsOf(b.Kind))
                {
                    if (!W.Knows(m.Me, k)) continue;
                    var d = Defs.Get(k); var kk = k;
                    cards.Add(new Card { Label = d.Name, Icon = k, Cost = W.CostOf(m.Me, k), HasCost = true, Enabled = p.Era >= d.Era && W.Learned(m.Me, k), Info = d.Info + Stats(d) + (p.Era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : W.Learned(m.Me, k) ? "" : "\nBenötigt Forschung: " + Defs.Get(d.Needs).Name), Do = () => m.Train(kk) });
                }
                if (b.Kind == Kind.Market)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        int from = i < 3 ? i : 3, to = i < 3 ? 3 : i - 3;
                        cards.Add(new Card { Label = to == 3 ? Defs.ResNames[from] + "\n> Silber" : "Silber >\n" + Defs.ResNames[to], Info = $"{World.TradeLot} {Defs.ResNames[from]} gegen {W.TradeYield(m.Me)} {Defs.ResNames[to]} tauschen.", Do = () => m.Trade(from, to) });
                    }
                    foreach (var g in new[] { Res.Bread, Res.Beer }) { var r = g; cards.Add(new Card { Label = Name(r) + "\n> Silber", Info = $"{World.TradeLot} {Name(r)} für {W.GoodsYield(m.Me)} Silber verkaufen.", Do = () => m.Sell(r) }); }
                }
                foreach (var t in m.W.TechsOf(b.Kind))
                {
                    if (p.Has(t)) continue; var d = Defs.Get(t); var tt = t;
                    if (d.Requires != Tech.None && !p.Has(d.Requires)) continue;
                    cards.Add(new Card { Label = d.Name, Tech = t, Cost = d.Cost, HasCost = true, Enabled = W.TechAvailable(m.Me, t), Info = d.Info + (p.Era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : ""), Do = () => m.Research(tt) });
                }
                if (b.Kind == Kind.Market) Aid(b); Keeping(sel); if (World.Manned(b.Kind) && b.Crew != null) Posting(b, sel);
            }
        }
        /// <summary>Karte für ein Gebäude, das die Auswahl errichten kann.</summary>
        void Build(Kind k)
        {
            var d = Defs.Get(k); int era = m.P.Era; bool glory = k == Kind.Wonder, once = glory && W.WonderOf(m.Me) != null; string about = !glory ? d.Info : Defs.WonderNames[(int)m.P.Faction] + ". " + d.Info + (once ? "\nDu hast schon eins begonnen." : "");
            cards.Add(new Card { Label = d.Name, Icon = k, Cost = W.CostOf(m.Me, k), HasCost = true, Enabled = era >= d.Era && !once, Info = about + (era < d.Era ? "\nBenötigt Epoche: " + Defs.EraNames[d.Era] : ""), Do = () => m.BeginPlace(k) });
        }
        static string Stats(Def d) => $"\nLeben {d.Hp}  Angriff {d.Attack}  Rüstung {d.Armor}/{d.PierceArmor}" + (d.Range > 2000 ? $"  Reichweite {d.Range / 1024f:0.#}" : "") + (d.Crew > 0 ? $"  Plätze {d.Crew}" : "") + $"  Bevölkerung {d.Pop}";
        public void Hotkeys()
        {
            if (In.Ctrl) return;
            BuildCards();
            for (int i = 0; i < cards.Count && i < Slots.Length; i++)
                if (cards[i] != null && In.Pressed(Slots[i])) { if (cards[i].Enabled) cards[i].Do(); else m.Denied("Noch nicht verfügbar."); return; }
        }

        // ------------------------------------------------------------ Zeichnen
        public void Draw()
        {
            if (m.Watching) { if (!App.Clean) Viewing(); return; }
            if (!m.Arrived) { Loading(); return; }
            if (App.Clean) return;
            Ui.Live = !Modal;
            Vacancies(); HealthBars(); Heads(); Steps(); DragBox(); Beacons(); Herald(); TopBar(); Terms(); Floats(); LogLines(); MoodPanel(); AidPanel(); Standstill();
            Ui.Panel(Bottom);
            BuildCards(); string tip = CardGrid(); Info(); Minimap(); Points();
            if (tip != null) { float h = Ui.Height(tip, Ui.Text, 340) + 18; var r = new Rect(8, Bottom.y - h - 6, 360, h); Ui.Panel(r); Ui.Label(new Rect(r.x + 10, r.y + 8, 340, h), tip, Ui.Text); }
            Chat(); Prompting();
            if (m.Marking) Banner("Was willst du deinen Verbündeten zeigen? Rechtsklick bricht ab");
            else if (!m.Solo && m.Client.Adrift) Banner(Stranded); else if (!m.Solo && !m.Standing && m.Client.CatchingUp) Banner("Dein Spiel holt auf …"); else if (!m.Solo && !m.Standing && m.Client.WaitingFor != "") Banner("Warte auf " + m.Client.WaitingFor + " …");
            else if (m.Client.Paused && !held) Banner("Pause (P)");
            else if (m.Aligning) Banner("Loslassen: So tritt die Truppe an"); else if (m.AttackMode) Banner(m.Selection.Count > 0 && m.Selection.TrueForAll(e => e.Kind == Kind.Healer) ? "Wen sollen sie bekehren?" : "Ziel für den Angriffsmarsch wählen"); else if (m.PatrolMode) Banner("Wohin soll die Patrouille gehen? Mit Umschalt mehrere Punkte"); else if (m.GuardMode) Banner(m.Warding ? $"Umkreis {m.WardSize} Felder – loslassen zum Bestätigen" : "Gebiet wählen: Klick setzt die Mitte, Ziehen den Umkreis");
            else if (m.Lining && m.Planning > 0) { var c = W.CostOf(m.Me, m.Placing); string k = ""; for (int j = 0; j < 4; j++) if (c[j] > 0) k += (k == "" ? ": " : ", ") + c[j] * m.Planning + " " + Defs.ResNames[j]; Banner(m.Planning + " × " + Defs.Get(m.Placing).Name + k); }
            else if (m.Placing != Kind.None && Defs.Get(m.Placing).Line) Banner(Defs.Get(m.Placing).Name + ": mit gedrückter Maustaste eine Linie ziehen"); else if (m.TurnHint is string turn) Banner(turn);
            if (note != null) { float w = 0; foreach (string line in note.Split('\n')) w = Mathf.Max(w, Ui.Width(line, Ui.Text)); w = Mathf.Min(noteW, w + 4); float h = Ui.Height(note, Ui.Text, w) + 16; var r = new Rect(Mathf.Min(noteX, Ui.W - w - 30), noteY, w + 22, h); Ui.Panel(r); Ui.Label(new Rect(r.x + 11, r.y + 8, w, h), note, Ui.Text); note = null; noteY = 40; noteW = 330; }
            Ui.Live = true;
            if (App.I.Inviting) App.I.InviteBoard(); else if (ask != Question.None) Ask(); else if (ShowHelp) Help(() => ShowHelp = false); else if (menu) Menu(); else if (Gathering) Gather(); else if (ShowEnd) End(); Halt();
        }
        void Banner(string s, float drop = 0)
        {
            var r = new Rect(Ui.W / 2 - 300, Mathf.Max(120, 50 + Below + Crest + (haltBox.height > 0 ? haltBox.height + 4 : 0)) + drop, 600, 40); float w = Mathf.Min(600, Ui.Width(s, Ui.Center)) + 28, h = Mathf.Max(26, Ui.Height(s, Ui.Center, 600) + 6);
            Ui.Fill_(new Rect(Ui.W / 2 - w / 2, r.y + 20 - h / 2, w, h), new Color(.04f, .03f, .02f, .42f)); Ui.Shadow(r, s, Ui.Center, Ui.Gold);
        }

        void TopBar()
        {
            Ui.Panel(new Rect(-6, -6, Ui.W + 12, 42));
            var p = m.P; var dots = new[] { new Color(.9f, .35f, .45f), new Color(.6f, .42f, .25f), new Color(.72f, .7f, .64f), new Color(.8f, .9f, 1f) };
            float x = 12, step = Mathf.Clamp((Ui.W - 640) / 4, 128, 158);
            for (int i = 0; i < 4; i++)
            {
                int on = 0; foreach (var u in W.Units) if (u.Owner == m.Me && (u.Def.Tags & Tag.Worker) != 0 && (u.Order == Order.Gather || u.Order == Order.Return) && (int)u.Carry == i) on++;
                string has = $"{Defs.ResNames[i]} {p.Stock[i]}"; float w = Ui.Width(has, Ui.Text); Ui.Fill_(new Rect(x, 11, 12, 12), dots[i]); Ui.Label(new Rect(x + 18, 8, 200, 24), has, Ui.Text);
                var shade = on > 0 ? Ui.Text.Color : new Color(.6f, .57f, .52f); Ui.Folk(new Vector2(x + w + 34, 17), 13, shade); Ui.Label(new Rect(x + w + 43, 8, 40, 24), on.ToString(), Ui.Text, shade); float wide = w + 47 + Ui.Width(on.ToString(), Ui.Text);
                Explain(new Rect(x, 4, wide, 28), $"{Defs.ResNames[i]}: {p.Stock[i]} auf Vorrat\n" + (on == 0 ? "Zurzeit sammelt das niemand." : i > 0 ? $"Siedler bei dieser Arbeit: {on}" : W.Nautical ? $"Siedler und Fischerkähne bei dieser Arbeit: {on}" : $"Siedler bei dieser Arbeit: {on}")); x += Mathf.Max(step, wide + 12);
            }
            var pop = p.Pop >= p.PopCap ? new Color(1, .5f, .4f) : Colors.White;
            Ui.Shadow(new Rect(x, 8, 160, 24), $"Bevölkerung {p.Pop}/{p.PopCap}", Ui.Text, pop); Explain(new Rect(x, 4, step, 28), $"Bevölkerung: {p.Pop} von {p.PopCap} Plätzen belegt\nMehr Platz schaffen Hütten, Markthallen und die Feste, höchstens {Defs.MaxPop}."); x += step + 7; MoodButton(x); x += 166;
            string era = "Epoche: " + Defs.EraNames[p.Era]; if (x + Ui.Width(era, Ui.Text) > Ui.W - 200) era = Defs.EraNames[p.Era]; Ui.Label(new Rect(x, 8, 260, 24), era, Ui.Text);
            int s = W.Tick / 20; string sp = m.Client.Speed != 1 ? $"  x{m.Client.Speed:0.#}" : "";
            Ui.Label(new Rect(Ui.W - 240, 5, 130, 24), $"{s / 60:00}:{s % 60:00}{sp}", Ui.Right);
            if (Ui.Btn(new Rect(Ui.W - 98, 4, 92, 26), "Menü")) ToggleMenu();
            if (m.Watching) { wide = 0; return; } int idle = m.IdleCount;
            if (idle > 0 && !p.Alarm && Ui.Btn(new Rect(Ui.W - 186, 42, 140, 28), $"Untätig: {idle} (Tab)")) m.SelectIdle(); VacantButton(); BellButton();
        }
        /// <summary>Merkt sich die Erklärung zu dem Eintrag der Kopfleiste, auf dem die Maus steht; gezeichnet wird sie zuletzt.</summary>
        void Explain(Rect r, string s) { if (Ui.Hover(r)) { note = s; noteX = r.x; } }
        string note; float noteX, noteY = 40, noteW = 330;
        float pointsLow;
        /// <summary>Alle Seiten oben links, mit Siegpunkten, wenn sie zählen. Zuschauer haben dafür ihre Tabelle; bei Überfällen stehen nur im Netz Menschen auf der Mauer, deren Entfernung man wissen will.</summary>
        void Points()
        {
            int limit = W.Setup.PointLimit; pointsLow = 0; if (limit <= 0 && (m.Watching || Raid && m.Solo)) return;
            float y = 44 + (ReelBox.x < 250 ? Below : 0), wide = raidH > 0 ? Mathf.Min(210, RaidBox.x - 20) : 210; var done = new bool[GameSetup.MaxPlayers];
            foreach (var p in W.Players)
            {
                if (!p.Active || p.Raider || done[p.Team]) continue; done[p.Team] = true; bool gone = System.Array.TrueForAll(W.Players, q => !q.Active || q.Team != p.Team || q.Defeated);
                float f = limit > 0 ? Util.Clamp01(W.TeamPoints[p.Team] / (float)limit) : 0; var r = new Rect(12, y, wide, 18);
                Ui.Fill_(r, new Color(0, 0, 0, .55f)); Ui.Fill_(new Rect(r.x, r.y, r.width * f, r.height), Util.Team(p.Id) * new Color(1, 1, 1, .75f));
                string names = ""; float nx = 17; foreach (var q in W.Players) if (q.Active && q.Team == p.Team) { names += (names == "" ? "" : " + ") + q.Name; Ui.Fill_(new Rect(nx, y + 5, 8, 8), Util.Team(q.Id)); nx += 10; }
                string tail = limit > 0 ? $": {W.TeamPoints[p.Team]}/{limit}" : gone ? ": besiegt" : ""; Ui.Shadow(new Rect(nx + 3, y + 1, wide + 22 - nx, 18), Ui.Clip(names, Ui.Small, wide + 4 - nx - Ui.Width(tail, Ui.Small)) + tail, Ui.Small, gone ? new Color(1, 1, 1, .5f) : Colors.White);
                if (Ui.Hover(r)) { note = ""; foreach (var q in W.Players) if (q.Active && q.Team == p.Team) note += $"{q.Name} · {Defs.FactionNames[(int)q.Faction]} · {(q.Defeated ? "besiegt" : Defs.EraNames[q.Era])}{(!q.IsAi && m.Client.Pings[q.Id] > 0 ? " · " + App.I.Distance(q.Id) : "")}\n"; note = limit > 0 ? note + $"Punkte bringt jeder Markstein in der Hand. Bei {limit} ist die Partie gewonnen." : note.TrimEnd('\n'); noteX = r.xMax + 10; }
                y += 21;
            }
            pointsLow = y;
        }
        /// <summary>Oberkante und Breite der Meldungen, die gerade zu lesen sind.</summary>
        float logTop, logWide;
        void LogLines()
        {
            float y = Bottom.y - 8; logTop = y; logWide = 0;
            for (int i = m.Log.Count - 1; i >= 0; i--)
            {
                var (t, at, c) = m.Log[i]; float age = App.Now - at; if (age > 10) break;
                c.A = Util.Clamp01(10 - age); float w = Mathf.Min(900, Ui.W - 540), h = Ui.Height(t, Ui.Center, w); y -= Mathf.Max(22, h + 2); float wide = Mathf.Min(w, Ui.Width(t, Ui.Center)) + 24; Ui.Fill_(new Rect((Ui.W - wide) / 2, y, wide, Mathf.Max(22, h + 2)), new Color(.04f, .03f, .02f, .42f * c.A)); Ui.Shadow(new Rect((Ui.W - w) / 2, y, w, Mathf.Max(22, h)), t, Ui.Center, c); logTop = y; logWide = Mathf.Max(logWide, wide);
            }
        }
        void HealthBars()
        {
            foreach (var e in m.Selection) if (e.Owner >= 0 && e.Kind != Kind.Marker) { Bar(e); if (!W.Commands(m.Me, e)) continue; bool round = World.Patrols(e); if ((e.Watch != Watch.None || round) && Screen_(e, out var at)) { at += new Vector2(0, -9); if (round) Ui.Swirl(at, 6, true, new Color(.96f, .93f, .82f)); else Sign(e.Watch, at, 6); } }
            Wards();
            foreach (var u in W.Units) if (u.Hp < u.MaxHp && !m.Selection.Contains(u) && m.View.Shown(u)) Bar(u);
            foreach (var a in W.Animals) if (a.Hp > 0 && a.Hp < a.MaxHp && m.View.Shown(a)) Bar(a);
            foreach (var b in W.Markers)
                if (b.Capture > 0 && m.View.Shown(b) && Screen_(b, out var p)) { Ui.Fill_(new Rect(p.X - 31, p.Y - 1, 62, 8), Colors.Black); Ui.Fill_(new Rect(p.X - 30, p.Y, .6f * b.Capture, 6), Util.Team(b.CaptureBy)); }
        }
        static void Sign(Watch w, Vector2 at, float r) { if (w == Watch.Hold) Ui.Shield(at, r, new Color(.95f, .78f, .35f)); else Ui.Eye(at, r * 1.1f, new Color(.96f, .93f, .82f)); }
        readonly HashSet<(int, int)> seenWards = new HashSet<(int, int)>();
        /// <summary>Ein Auge in der Mitte jedes Gebiets, das die Auswahl bewacht.</summary>
        void Wards()
        {
            seenWards.Clear(); foreach (var e in m.Selection) if (e.Watch == Watch.Guard && W.Commands(m.Me, e) && seenWards.Add((e.WardX, e.WardY)) && m.Rig.Project(m.View.Over(e.WardX * Util.F, e.WardY * Util.F, .1f), out var s)) Ui.Eye(s / Ui.Scale, 11, Util.Team(m.Me).Lerp(Colors.White, .55f));
        }
        bool Screen_(Entity e, out Vector2 p)
        {
            bool front = m.Rig.Project(m.View.PosOf(e, m.Client.Alpha) + Vector3.Up * (ModelCache.Height(e, W) + .2f), out var s);
            p = s / Ui.Scale; return front;
        }
        void Bar(Entity e)
        {
            if (!Screen_(e, out var p)) return;
            float w = e.IsUnit || e.IsAnimal ? 26 : 26 + e.Size * 14, f = Util.Clamp01(e.Hp / (float)e.MaxHp);
            Ui.Fill_(new Rect(p.X - w / 2 - 1, p.Y - 1, w + 2, 6), new Color(0, 0, 0, .7f)); Ui.Fill_(new Rect(p.X - w / 2, p.Y, w * f, 4), Mix(new Color(.9f, .25f, .2f), new Color(.4f, .85f, .35f), f));
        }
        void DragBox()
        {
            if (!m.Dragging) return;
            Vector2 a = m.DragStart / Ui.Scale, b = Ui.Mouse; if ((a - b).Length() < 6) return;
            var r = Rect.MinMax(a, b); var c = new Color(1, 1, .8f, .9f);
            Ui.Fill_(r, new Color(1, 1, .8f, .1f)); Ui.Fill_(new Rect(r.x, r.y, r.width, 1), c); Ui.Fill_(new Rect(r.x, r.yMax, r.width, 1), c); Ui.Fill_(new Rect(r.x, r.y, 1, r.height), c); Ui.Fill_(new Rect(r.xMax, r.y, 1, r.height), c);
        }

        string CardGrid()
        {
            string tip = null; const float S = 54;
            for (int i = 0; i < cards.Count && i < 15; i++)
            {
                var c = cards[i]; if (c == null) continue; var r = new Rect(10 + i % 5 * (S + 3), Bottom.y + 6 + i / 5 * (S + 2), S, S);
                bool pay = !c.HasCost || W.CanPay(m.Me, c.Cost);
                if (Ui.SlotBtn(r, c.Enabled, c.On)) c.Do();
                var tint = !c.Enabled ? new Color(1, 1, 1, .3f) : pay ? Colors.White : new Color(1, .55f, .5f);
                if (c.Art != null) { c.Art(r, tint); int rows = c.Label.Contains('\n') ? 2 : 1; Ui.Label(new Rect(r.x + 1, r.y + S - 4 - 14 * rows, S - 2, 14 * rows + 2), c.Label, Ui.Tiny, tint); } else if (c.Icon != Kind.None || c.Tech != Tech.None) Ui.Image(new Rect(r.x + 3, r.y + 3, S - 6, S - 6), c.Tech != Tech.None ? Icons.Of(c.Tech, m.Me) : Icons.Get(c.Icon, m.Me, m.P.Faction), tint); else Ui.Label(new Rect(r.x + 2, r.y + (c.Sign != Watch.None ? 13 : 8), S - 4, S - 10), c.Label, Ui.Tiny, tint);
                Ui.Shadow(new Rect(r.x + 4, r.y + 2, 20, 14), Slots[i].ToString(), Ui.Small, Ui.Gold); if (c.Sign != Watch.None) Sign(c.Sign, new Vector2(r.x + S - 13, r.y + 12), 7);
                if (Ui.Hover(r))
                {
                    tip = c.Label.Replace("-\n", "").Replace("\n", " ") + $"  [{Slots[i]}]\n";
                    if (c.HasCost) { string k = ""; for (int j = 0; j < 4; j++) if (c.Cost[j] > 0) k += (k == "" ? "" : ", ") + c.Cost[j] + " " + Defs.ResNames[j]; tip += "Kosten: " + k + "\n"; }
                    tip += c.Info;
                }
            }
            return tip;
        }

        void Info()
        {
            var sel = m.Selection; float x = 312, y = Bottom.y + 10; if (sel.Count == 0) { Ui.Label(new Rect(x, y, 420, 60), m.Watching ? "Nichts ausgewählt.\nEin Klick auf Leute oder Gebäude zeigt, was sie gerade tun. F1: Hilfe" : "Nichts ausgewählt.\nLinksklick wählt aus, Rechtsklick erteilt Befehle. F1: Hilfe", Ui.Small); return; }
            if (sel.Count > 1)
            {
                var kinds = new SortedDictionary<Kind, List<Entity>>(); foreach (var e in sel) { if (!kinds.TryGetValue(e.Kind, out var l)) kinds[e.Kind] = l = new List<Entity>(); l.Add(e); }
                Ui.Label(new Rect(x, y, 300, 24), sel.Count + " ausgewählt", Ui.Head); int i = 0;
                foreach (var kv in kinds)
                {
                    var r = new Rect(x + i++ * 68, y + 34, 64, 78);
                    bool hit = Ui.SlotBtn(r); Ui.Label(new Rect(r.x, r.y + 58, r.width, 18), kv.Value.Count.ToString(), Ui.Tiny);
                    if (hit) { bool drop = In.Shift; var k = kv.Key; sel.RemoveAll(e => (e.Kind == k) == drop); return; }
                    var who = kv.Value[0].Owner; Ui.Image(new Rect(r.x + 5, r.y + 3, 54, 54), Icons.Get(kv.Key, who, who < 0 ? Faction.Boehmen : W.Players[who].Faction));
                }
                Ui.Label(new Rect(x, y + 120, 420, 20), "Klick: nur diese Art, Umschalt+Klick: diese Art abwählen", Ui.Small);
                return;
            }
            var s = sel[0]; var f = s.Owner < 0 ? Faction.Boehmen : W.Players[s.Owner].Faction;
            Ui.Image(new Rect(x, y, 90, 90), Icons.Get(s.Kind, s.Owner, f));
            Ui.Label(new Rect(x + 102, y, 330, 26), Title(s), Ui.Head);
            string t = s.Owner >= 0 ? W.Players[s.Owner].Name + " · " + Defs.FactionNames[(int)f] : s.Kind == Kind.Marker ? "Noch in niemandes Hand" : s.IsAnimal ? (s.Hp > 0 ? $"Leben {s.Hp}/{s.MaxHp}   Nahrung: {s.Amount}\n" : $"Erlegt – noch {s.Amount} Nahrung, verdirbt langsam.\n") + s.Def.Info : s.Kind == Kind.Relic ? s.Def.Info : $"Vorrat: {s.Amount}" + (s.Kind.Fishy() ? "\n" + s.Def.Info : "");
            if (s.Kind == Kind.Marker) t += "\nZum Einnehmen Krieger in die Nähe stellen. Bringt laufend Silber" + (W.Setup.PointLimit > 0 ? " und Siegpunkte." : " und hebt die Stimmung.");
            else if (s.Owner >= 0)
            {
                t += $"\nLeben {s.Hp}/{s.MaxHp}" + (World.Raging(s) ? " (in Raserei)" : "");
                if (s.Def.Attack > 0) t += $"   Angriff {W.AttackOf(s)}   Rüstung {W.ArmorOf(s, false)}/{W.ArmorOf(s, true)}" + (s.Def.Pierce || s.Def.Lob ? $"   Reichweite {W.RangeOf(s) / 1024f:0.#}" : "");
                if (s.CarryAmount > 0) t += $"\nTrägt {s.CarryAmount} {Defs.ResNames[(int)s.Carry]}";
                t += Tale(s) + Creed(s); if (s.Up) t += "\nSteht auf dem Wehrgang."; if (s.Watch != Watch.None && W.Commands(m.Me, s)) t += s.Watch == Watch.Hold ? "\nHält die Stellung und setzt niemandem nach." : $"\nBewacht ein Gebiet, Umkreis {s.WardR / Defs.One} Felder."; if (s.Plan != null && W.Commands(m.Me, s)) t += World.Patrols(s) ? "\nGeht Patrouille." : s.Plan.Count == 1 ? "\nDanach steht noch ein Befehl an." : $"\nDanach stehen noch {s.Plan.Count} Befehle an.";
                if (s.Crew != null && s.Owner == m.Me)
                {
                    t += $"\n{(s.Kind == Kind.Tunnel ? "Mineure" : s.IsShip ? "An Bord" : "Besatzung")} {s.Crew.Count}/{s.Def.Crew}"; if (s.Kind == Kind.SiegeTower && s.RampAt >= 0) t += "   Liegt an: eigenes Fußvolk kann hier hinauf.";
                    if (s.Kind == Kind.Tunnel) { var wall = W.Get(s.Target); t += $"   Stollen zu {Math.Min(100, 100L * s.WorkAcc / Math.Max(1, s.Amount))} % unter: {wall?.Def.Name}\nEinsturz in etwa {World.Remaining(s) / 20 + 1} Sekunden"; }
                }
                if (W.Shares(s, m.Me) && s.Built && s.Crew != null && !m.Watching) t += "\nDeine Leute finden hier Platz: Rechtsklick auf das Bauwerk schickt sie hinein.";
                // Die Markthalle hat viel zu sagen: Dort steht der Vorrat gleich hinter der Besatzung, sonst lägen die Bilder über der letzten Zeile
                bool hall = s.Kind == Kind.Hall && s.Crew != null && s.Owner == m.Me; if (World.Manned(s.Kind) && s.Crew != null && s.Owner == m.Me && !hall) t += Tip(s.Crew.Count == 0 ? "   Rechtsklick mit Schützen auf das Bauwerk besetzt es." : "   Klick auf ein Bild holt ihn heraus.");
                if (s.Kind == Kind.Ferry && s.Owner == m.Me) t += Tip(s.Crew.Count == 0 ? "   Rechtsklick mit Einheiten auf den Kahn bringt sie an Bord." : "   Rechtsklick auf Land setzt sie dort ab.");
                if (s.IsShip && s.Owner == m.Me && s.Hp < s.MaxHp) t += "\nWird am Hafen für Holz ausgebessert."; if (W.Rules > 8 && World.Mendable(s) && s.Owner == m.Me && s.Hp < s.MaxHp) t += "\nSiedler bessern es mit Rechtsklick aus, neben einem Werkhof geschieht es von selbst.";
                if (W.Lit(s)) t += World.Manned(s.Kind) && s.Crew != null ? "   Verschießt Brandpfeile." : "\nVerschießt Brandpfeile (Feuerkorb in der Nähe).";
                if (s.Kind == Kind.Pitch && s.Burn > 0) t += "\nBrennt!";
                if (!s.Built) t += $"\nIm Bau: {100 * s.Progress / s.Def.BuildTicks} %"; else if (s.IsBuilding && s.Owner == m.Me) t += hall ? Trade(s).Replace("\n", "   ") : Trade(s);
                if (s.IsBuilding && s.Owner == m.Me && m.W.TrainsOf(s.Kind).Length > 0 && !m.Watching) t += "\n" + (hall && s.Crew.Count > 0 ? "Klick auf ein Bild holt ihn heraus." : Rally(s));
                if (s.Order == Order.Leave) t += "\nVerlässt die Siedlung."; else if (s.Order == Order.Work && s.Owner == m.Me) t += "\nArbeitet: " + W.Get(s.Target)?.Def.Name;
            }
            Ui.Label(new Rect(x + 102, y + 30, s.Kind == Kind.Relic ? 430 : 640, 80), t, Ui.Text);
            if (s.Crew != null && (s.Owner == m.Me || W.Lodged(m.Me, s))) Berths(s, x, y, f);
            if (s.Queue != null && s.Owner == m.Me && s.Queue.Count > 0)
            {
                for (int i = 0; i < s.Queue.Count; i++)
                {
                    var q = s.Queue[i]; var r = new Rect(x + i * 46, y + 110, 42, 42);
                    if (Ui.SlotBtn(r)) m.Issue(Cmd.CancelQueue, arg: (byte)i);
                    Ui.Image(new Rect(r.x + 2, r.y + 2, 38, 38), q.Kind == Kind.None ? Icons.Of(q.Tech, m.Me) : Icons.Get(q.Kind, m.Me, f));
                }
                var h = s.Queue[0]; float d = 1 - h.Left / (float)h.Total; Ui.Fill_(new Rect(x, y + 153, 300, 7), Colors.Black); Ui.Fill_(new Rect(x, y + 153, 300 * d, 7), Ui.Gold);
                Ui.Label(new Rect(x + 308, y + 148, 240, 20), (h.Kind != Kind.None ? Defs.Get(h.Kind).Name : Defs.Get(h.Tech).Name) + $" {d * 100:0} %", Ui.Small);
            }
        }

        /// <summary>Plätze und Insassen. In Turm und Feste holt ein Klick den Einzelnen heraus; bildet die Feste gerade aus, rücken die Plätze zur Seite.</summary>
        void Berths(Entity s, float x, float y, Faction f)
        {
            bool posts = World.Manned(s.Kind), aside = s.Queue != null && s.Queue.Count > 0; float S = aside ? 29 : 44; int cols = s.Def.Crew > 12 ? 8 : 6; float off = Mathf.Min(474, Ui.W - 2 * MapR - 30 - x - cols * 31); Entity called = null;
            for (int i = 0; i < s.Def.Crew; i++)
            {
                var r = aside ? new Rect(x + off + i % cols * 31, y + 98 + i / cols * 31, S, S) : new Rect(x + i * 46, y + 116, S, S); var who = i < s.Crew.Count ? s.Crew[i] : null;
                if (who == null || !posts || s.Owner != m.Me && !W.Commands(m.Me, who)) Ui.Fill_(r, new Color(0, 0, 0, .3f)); else if (Ui.SlotBtn(r)) called = who; if (who == null) continue;
                Ui.Image(new Rect(r.x + 3, r.y + 2, S - 6, S - 6), Icons.Get(who.Kind, who.Owner, W.Players[who.Owner].Faction)); float hp = Util.Clamp01(who.Hp / (float)who.MaxHp); if (hp < 1) { Ui.Fill_(new Rect(r.x + 3, r.yMax - 5, S - 6, 3), new Color(0, 0, 0, .7f)); Ui.Fill_(new Rect(r.x + 3, r.yMax - 5, (S - 6) * hp, 3), Mix(new Color(.9f, .25f, .2f), new Color(.4f, .85f, .35f), hp)); }
            }
            if (called != null) { m.Vacate(s, called.Id); Sound.I.Play(Sfx.Order, .45f); }
        }
        /// <summary>Hinweis zur Bedienung; beim Zusehen gibt es nichts zu bedienen.</summary>
        string Tip(string s) => m.Watching ? "" : s;
        /// <summary>Wohin gehen die Neuen dieses Gebäudes?</summary>
        string Rally(Entity b)
        {
            if (!b.HasRally) return "Rechtsklick auf die Karte setzt den Sammelpunkt für Neue."; var t = W.Get(b.RallyTarget); string at = t == null || t.IsUnit && !t.IsShip ? "" : t.Kind == Kind.Tree ? " am Wald" : ": " + t.Def.Name;
            return "Sammelpunkt" + (at == "" ? " gesetzt" : at) + ". Rechtsklick auf das Gebäude selbst hebt ihn auf.";
        }

        // ------------------------------------------------------------ Übersichtskarte
        /// <summary>Karte drehen: runde Pfeile in den unteren Ecken, das N an der Nordkante führt zurück zur üblichen Ansicht. true: Der Zeiger liegt auf einem davon.</summary>
        bool Compass(Vector2 c, float side)
        {
            float y = Ui.H - 41; var left = new Rect(Ui.W - MapR * 2 - 18, y, 34, 34); var right = new Rect(Ui.W - 40, y, 34, 34); Turner(left, false, 45, "Karte nach links drehen\nTaste Komma oder Strg + Mausrad"); Turner(right, true, -45, "Karte nach rechts drehen\nTaste Punkt oder Strg + Mausrad");
            void Turner(Rect r, bool clockwise, float by, string tip) { if (Ui.SlotBtn(r)) { m.Rig.Turn(by); Sound.I.Play(Sfx.Click); } Ui.Swirl(new Vector2(r.x + 17, r.y + 17), 9.5f, clockwise, Ui.Text.Color); if (Ui.Hover(r)) mapNote = tip; }
            // Norden: immer an der oberen Kante der Karte, wohin auch immer sie gerade zeigt
            var n = c + Spin(new Vector2(0, -side * .5f - 9), -m.Rig.Yaw); var hit = new Rect(n.X - 12, n.Y - 12, 24, 24); bool over = Ui.Hover(hit), askew = m.Rig.Askew;
            Ui.Badge(n, 8.5f, "N", -m.Rig.Yaw, over ? Ui.Gold : askew ? new Color(.86f, .66f, .3f) : new Color(.5f, .4f, .26f), new Color(.1f, .07f, .05f));
            if (over) { mapNote = "Hier ist Norden\n" + (askew ? "Klick rückt die Ansicht wieder gerade (Pos1)" : "Die Pfeile unten drehen die Karte"); if (In.Up(MouseButton.Left) && askew) { m.Rig.Straighten(); Sound.I.Play(Sfx.Click); } }
            return over || Ui.Hover(left) || Ui.Hover(right);
        }
        string mapNote;
        void Minimap()
        {
            if (App.Now - mapAt > .3f) { mapAt = App.Now; PaintMap(); }
            var c = MapCenter; float side = MapR * 1.41f;
            Ui.Panel(new Rect(Ui.W - MapR * 2 - 24, Bottom.y, MapR * 2 + 24, BottomH));
            Ui.ImageTurned(c, side, -m.Rig.Yaw, map, new Color(.45f, .38f, .26f));
            // Sichtausschnitt bleibt am Bildschirm ausgerichtet
            var f = m.Rig.Focus / W.Size - new Vector2(.5f, .5f); float w = m.Rig.Distance * 1.1f / W.Size * side, h = w * .6f;
            var fc = Spin(new Vector2(f.X, -f.Y) * side, -m.Rig.Yaw) + c; var v = new Rect(fc.X - w / 2, fc.Y - h / 2, w, h); var col = new Color(1, 1, 1, .8f);
            Ui.Fill_(new Rect(v.x, v.y, w, 1), col); Ui.Fill_(new Rect(v.x, v.yMax, w, 1), col); Ui.Fill_(new Rect(v.x, v.y, 1, h), col); Ui.Fill_(new Rect(v.xMax, v.y, 1, h), col);

            // Sammelpunkte der ausgewählten Gebäude
            foreach (var b in m.Selection) if (b.IsBuilding && b.Owner == m.Me && b.HasRally && m.W.TrainsOf(b.Kind).Length > 0) Ui.Pennon(Spin(new Vector2(b.RallyX * Util.F / W.Size - .5f, .5f - b.RallyY * Util.F / W.Size) * side, -m.Rig.Yaw) + c, 13, Util.Team(m.Me).Lerp(Colors.White, .15f));

            Vector2 On(Vector2 p) => Spin(new Vector2(p.X / W.Size - .5f, .5f - p.Y / W.Size) * side, -m.Rig.Yaw) + c; Tracks(On); Invaders(On); Flares(On);
            // Gebiete, die die Auswahl bewacht
            seenWards.Clear(); foreach (var e in m.Selection) if (e.Watch == Watch.Guard && W.Commands(m.Me, e) && seenWards.Add((e.WardX, e.WardY))) Ui.Circle(Spin(new Vector2(e.WardX * Util.F / W.Size - .5f, .5f - e.WardY * Util.F / W.Size) * side, -m.Rig.Yaw) + c, e.WardR * Util.F / W.Size * side, 1.6f, Util.Team(m.Me).Lerp(Colors.White, .5f));

            bool compass = Compass(c, side); Beckon(); if (mapNote != null) { float tw = 0; foreach (var line in mapNote.Split('\n')) tw = Mathf.Max(tw, Ui.Width(line, Ui.Text)); tw += 4; float high = Ui.Height(mapNote, Ui.Text, tw) + 16; var box = new Rect(Ui.W - tw - 30, Ui.H - MapR * 2 - 24 - high, tw + 22, high); Ui.Panel(box); Ui.Label(new Rect(box.x + 11, box.y + 8, tw, high), mapNote, Ui.Text); mapNote = null; }
            if (In.Down(MouseButton.Left)) mapDrag = false; if (compass) return;
            bool left = In.Down(MouseButton.Left), right = In.Down(MouseButton.Right);
            if (Modal || !(left || right || mapDrag && In.Hold(MouseButton.Left))) return;
            var q = Spin(Ui.Mouse - c, m.Rig.Yaw) / side; if (Mathf.Abs(q.X) > .5f || Mathf.Abs(q.Y) > .5f) return;
            var spot = new Vector2((q.X + .5f) * W.Size, (.5f - q.Y) * W.Size);
            if (m.Marking && (left || right)) { if (left) m.MarkNear(spot); else m.Marking = false; return; } if (left && m.GuardMode) { m.Assign(spot, World.GuardUsual); return; } if (right && m.GuardMode) { m.GuardMode = false; return; }
            if (left && (m.AttackMode || m.PatrolMode)) { m.Strike(spot, null); return; } if (right && (m.AttackMode || m.PatrolMode)) { m.AttackMode = m.PatrolMode = false; return; } if (right) m.Context(spot, null); else { mapDrag = true; m.Rig.JumpTo(spot.X, spot.Y); }
        }
        bool mapDrag;
        static Vector2 Spin(Vector2 v, float deg) { float a = Mathf.DegToRad(deg), c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c); }
        Color[] deep;
        /// <summary>Wasserfarbe je Feld: am Ufer hell, zur offenen See hin dunkler. Der Boden ändert sich nie, einmal genügt.</summary>
        Color[] Depths()
        {
            int n = W.Size; var far = new byte[n * n]; for (int i = 0; i < far.Length; i++) far[i] = W.Ground[i] == Ground.Water ? (byte)9 : (byte)0;
            for (int pass = 0; pass < 2; pass++) for (int j = 0; j < far.Length; j++) { int i = pass == 0 ? j : far.Length - 1 - j, x = i % n, y = i / n, d = far[i]; foreach (var (a, b) in pass == 0 ? new[] { (x - 1, y), (x, y - 1), (x - 1, y - 1), (x + 1, y - 1) } : new[] { (x + 1, y), (x, y + 1), (x + 1, y + 1), (x - 1, y + 1) }) if (a >= 0 && b >= 0 && a < n && b < n) d = Math.Min(d, far[b * n + a] + 1); far[i] = (byte)d; }
            var c = new Color[n * n]; for (int i = 0; i < c.Length; i++) c[i] = Mix(new Color(.33f, .64f, .72f), new Color(.13f, .35f, .5f), Util.Clamp01((far[i] - 1) / 6f)); return c;
        }
        void PaintMap()
        {
            var st = m.View.Vision.State; int n = W.Size; deep ??= Depths();
            void Put(int i, Color c) { int o = ((n - 1 - i / n) * n + i % n) * 3; px[o] = (byte)(c.R * 255); px[o + 1] = (byte)(c.G * 255); px[o + 2] = (byte)(c.B * 255); }
            for (int i = 0; i < n * n; i++)
            {
                if (st[i] == 0) { Put(i, new Color(.05f, .05f, .055f)); continue; }
                var g = W.Ground[i]; Color c = g == Ground.Water ? deep != null ? deep[i] : new Color(.25f, .55f, .68f) : g == Ground.Dirt ? new Color(.62f, .53f, .36f) : new Color(.45f, .6f, .3f);
                var o = W.Get(W.Occ[i]);
                if (o != null) { if (o.Kind == Kind.Tree) c = new Color(.16f, .36f, .22f); else if (o.Kind == Kind.SilverRock) c = new Color(.85f, .92f, 1); else if (o.Kind == Kind.StoneRock) c = new Color(.7f, .68f, .62f); else if (o.Kind == Kind.Berries) c = new Color(.85f, .3f, .5f); else if (o.Kind.Fishy()) c = new Color(.8f, .93f, .9f); else if (o.IsBuilding && m.View.Shown(o)) c = o.Kind == Kind.Moat ? new Color(.2f, .36f, .4f) : o.Kind == Kind.Pitch ? new Color(.14f, .11f, .1f) : Util.Team(o.Owner); }
                Put(i, st[i] == 1 ? c * .6f : c);
            }
            void Dot(int x, int y, int r, Color c) { for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) if (a >= 0 && b >= 0 && a < n && b < n) Put(b * n + a, c); }
            foreach (var k in W.Markers) if (m.View.Shown(k) && m.View.Vision.Explored(k.TX, k.TY)) { Dot(k.TX, k.TY, 2, Colors.Black); Dot(k.TX, k.TY, 1, Util.Team(k.Owner)); }
            foreach (var a in W.Animals) if (m.View.Shown(a)) Dot(a.X >> 10, a.Y >> 10, 0, new Color(.95f, .86f, .62f));
            foreach (var u in W.Units) if (m.View.Shown(u)) { int x = u.X >> 10, y = u.Y >> 10; if (u.IsShip && u.Kind != Kind.FishingBoat) Dot(x, y, 1, Util.Team(u.Owner)); Dot(x, y, 0, Mix(Util.Team(u.Owner), Colors.White, .35f)); }
            PaintGlory(Dot); mapImg.SetData(n, n, false, Image.Format.Rgb8, px); map.Update(mapImg);
        }

        // ------------------------------------------------------------ Fenster

        static Rect Window(float w, float h) { Ui.Fill_(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, .5f)); var r = new Rect((Ui.W - w) / 2, (Ui.H - h) / 2, w, h); Ui.Panel(r); return r; }
        void Menu()
        {
            if (!m.Solo && !m.Replay && !options) { NetMenu(); return; }
            if (m.Watching && !options)
            {
                var q = Window(340, 280); Ui.Label(new Rect(q.x, q.y + 14, q.width, 34), "Wiederholung", Ui.CenterHead); float at = q.y + 62; bool P(string s) { bool h = Ui.Btn(new Rect(q.x + 40, at, 260, 40), s); at += 50; return h; }
                if (P("Weiter ansehen")) Resume(); if (P("Optionen")) options = true; if (P("Steuerung")) ShowHelp = true; if (P("Zurück zur Liste")) App.I.LeaveTape(); return;
            }
            if (options) { var o = Window(560, 558); App.DrawOptions(new Rect(o.x + 30, o.y + 20, 500, 468)); if (Ui.Btn(new Rect(o.x + 180, o.yMax - 54, 200, 38), "Zurück")) options = false; return; }
            var r = Window(340, 380); Ui.Label(new Rect(r.x, r.y + 14, r.width, 34), "Pause", Ui.CenterHead); float y = r.y + 62;
            bool B(string s, bool on = true) { bool h = Ui.Btn(new Rect(r.x + 40, y, 260, 40), s, on); y += 50; return h; }
            if (B("Weiterspielen")) Resume();
            if (B("Spiel speichern (F5)")) App.I.SaveGame();
            if (B("Optionen")) options = true;
            if (B("Steuerung")) ShowHelp = true;
            if (B("Aufgeben", !m.P.Defeated && !W.Over)) ask = Question.Resign;
            if (B("Zum Hauptmenü")) AskToQuit();
        }
        void End()
        {
            var r = Window(760, 540); bool won = W.Over && (m.Live && Raid ? W.WonBy == Triumph.Held : W.WinnerTeam == m.P.Team);
            Ui.Label(new Rect(r.x, r.y + 16, r.width, 60), m.Live && !Raid ? "Die Partie ist entschieden" : Raid ? won ? "Die Burg hat gehalten!" : W.Over ? "Die Burg ist gefallen" : "Du bist ausgeschieden" : won ? "Sieg!" : W.Over ? "Niederlage" : "Du bist besiegt", Ui.Big); string how = Verdict(); float lines = Ui.Height(how, Ui.Center, r.width - 40); Ui.Label(new Rect(r.x + 20, r.y + 74, r.width - 40, lines), how, Ui.Center); float y = r.y + 88 + Mathf.Max(24, lines);
            void Row(string a, string b, string c, string d, string e, Color col) { Ui.Shadow(new Rect(r.x + 30, y, 230, 24), a, Ui.Text, col); Ui.Label(new Rect(r.x + 270, y, 130, 24), b, Ui.Text); Ui.Label(new Rect(r.x + 400, y, 100, 24), c, Ui.Text); Ui.Label(new Rect(r.x + 500, y, 100, 24), d, Ui.Text); Ui.Label(new Rect(r.x + 600, y, 130, 24), e, Ui.Text); y += 32; }
            if (Raid) { string sum = RaidTable(Row); Ui.Label(new Rect(r.x + 20, r.yMax - 90, r.width - 40, 22), sum, Ui.Center, Ui.Gold); } else Row("Spieler", "Epoche", "Besiegt", "Verluste", W.Setup.PointLimit > 0 ? "Siegpunkte" : "Volk", Ui.Gold);
            if (!Raid) foreach (var p in W.Players) if (p.Active) Row(Ui.Clip(p.Name, Ui.Text, 228, p.Defeated ? " (besiegt)" : ""), Defs.EraNames[p.Era], p.Kills.ToString(), p.Losses.ToString(), W.Setup.PointLimit > 0 ? W.TeamPoints[p.Team].ToString() : Defs.FactionNames[(int)p.Faction], Util.Ink(p.Id));
            if (Ui.Btn(new Rect(r.x + 30, r.yMax - 60, 220, 40), m.Live || m.P.Defeated || Raid && W.Over && !won ? "Weiter zusehen" : "Weiterspielen")) ShowEnd = false; if (Ui.Btn(new Rect(r.x + 510, r.yMax - 60, 220, 40), "Zum Hauptmenü")) { if (W.Over || m.Solo) App.I.Leave(); else AskToQuit(); return; }
            if (Ui.Btn(new Rect(r.x + 270, r.yMax - 60, 220, 40), "Wiederholung ansehen", App.I.Worth && (W.Over || m.Solo))) App.I.Rewatch();
        }
        static readonly string[] helpTabs = { "Steuerung", "Regeln", "Versorgung", "Burgbau", "Wachen", "Truppen", "Belagerung", "Seefahrt", "Wunder", "Überfälle", "Völker", "Wiederholung", "Im Netz", "Gemeinsam" }; static int helpPage;
        const float HelpW = 1100;
        public const int RaidTab = 9, FolkTab = 10, ReelTab = 11, NetTab = 12, MateTab = 13;
        public static void ShowTab(int page) => helpPage = page;
        /// <summary>Reiter so breit wie ihre Aufschrift, zusammen über die ganze Breite.</summary>
        static float TabWidth(int i) { float all = 0; foreach (string s in helpTabs) all += Ui.TabText(s); return Ui.TabText(helpTabs[i]) + (HelpW - 60 - 5 * (helpTabs.Length - 1) - all) / helpTabs.Length; }
        /// <summary>Mitte eines Reiters, von der Mitte des Fensters aus.</summary>
        public static float TabAt(int page) { float x = 30 - HelpW / 2; for (int i = 0; i < page; i++) x += TabWidth(i) + 5; return x + TabWidth(page) / 2; }
        public static void Help(Action close)
        {
            var r = Window(HelpW, 740); Ui.Label(new Rect(r.x + 30, r.y + 16, 700, 34), "Hilfe", Ui.Head); const float wide = 505;
            float tx = r.x + 30; for (int i = 0; i < helpTabs.Length; i++) { var q = new Rect(tx, r.y + 58, TabWidth(i), 34); tx += q.width + 5; if (Ui.Tab(q, helpTabs[i], i == helpPage)) helpPage = i; }
            // Absätze, die mit # beginnen, haben eine Überschrift
            void Column(float x, string text)
            {
                float y = r.y + 110; foreach (var part in text.Split("\n\n"))
                {
                    string t = part; if (t[0] == '#') { int n = t.IndexOf('\n'); Ui.Label(new Rect(x, y, wide, 22), t[1..n], Ui.Text, Ui.Gold); y += 21; t = t[(n + 1)..]; }
                    float h = Ui.Height(t, Ui.Text, wide); Ui.Label(new Rect(x, y, wide, h + 4), t, Ui.Text); y += h + 13;
                }
                if (y - 13 > r.yMax - 51) Ui.Spills?.Add($"Hilfe, {helpTabs[helpPage]}: {y - 13 - r.yMax + 51:0} zu lang");
            }
            void Columns(string a, string b) { Column(r.x + 30, a); Column(r.x + 565, b); }
            if (helpPage == 0) Columns(
                "#Maus und Befehle\nLinksklick / Rahmen – auswählen\nDoppelklick – alle dieser Art im Bild\nUmschalt – Auswahl erweitern\nRechtsklick – gehen, sammeln, bauen, angreifen\nUmschalt + Rechtsklick – Befehl hinten anstellen\nQ E R T Z / F G J K U / Y X C V B – Befehlsfelder\nEntf – ausgewähltes abreißen / entlassen\nStrg+Zahl, Zahl – Gruppe setzen, wählen\n\n#Kamera und Tasten\nW A S D oder Pfeiltasten – Karte bewegen\nBildrand, mittlere Maustaste – ebenso\nMausrad – Abstand\nTab – Untätige (Siedler, Kähne, Karren),  H – Markthalle\nO – Sturmglocke läuten und Entwarnung geben\nUmschalt+Tab – Felder und Werkstätten ohne Arbeiter\nL – Stimmung, Steuern und Rationen\nLeertaste – letzter Angriff, noch einmal: der nächste\nEnter – Nachricht, mit Umschalt nur ans Team\nM – Verbündeten etwas auf der Karte zeigen\nF1 – diese Hilfe,  Esc – abbrechen / Menü\n\n#Karte drehen\nStrg halten und mit gedrückter linker Maustaste ziehen. Oder Komma und Punkt, Strg + Mausrad, die runden Pfeile an der Übersichtskarte. Das N dort zeigt nach Norden; ein Klick darauf oder Pos1 rückt die Ansicht wieder gerade.",
                "#Bauen\nSiedler auswählen, Gebäude anklicken, Platz wählen. Das letzte Feld (B) schaltet weiter: Siedlung, Versorgung, Burg.\n\n#Drehen\nR dreht das Gebäude am Zeiger, Umschalt+R zurück. Oder du hältst die linke Maustaste und ziehst: Die Vorderseite folgt dem Zeiger, Loslassen baut. Mauern, Tore und Treppen passen sich an.\n\n#Mehrere auf einmal\nMauer, Palisade, Graben und Pechfeld ziehst du mit gedrückter linker Maustaste als Linie. Mit gehaltener Umschalttaste baust du mehrere Gebäude nacheinander.\n\n#Auf die Mauer\nSchützen auswählen und mit rechts auf ein Mauerstück klicken: Sie nehmen die nächste Treppe oder den nächsten Turm.\n\n#Kopfleiste\nDer kleine Siedler hinter jedem Vorrat zeigt, wie viele Leute ihn gerade sammeln. Die Maus darauf zeigt mehr.\n\n#Anhalten und speichern\nP – Pause, im Netz für alle\nF5 – speichern,  + / − – Tempo (nur allein)");
            else if (helpPage == 1) Columns(
                "#Ziel\nJeder gegen jeden oder in Teams: Besiege alle Gegner. Auch ein Wunder oder alle Reliquien bringen den Sieg, wenn das vor dem Start eingeschaltet wurde; voreingestellt ist es aus.\n\nEinen Markstein nimmst du ein, indem nur deine Krieger in seiner Nähe stehen. Er bringt laufend Silber. Sind Siegpunkte eingestellt, gewinnt auch, wer sie mit Marksteinen zuerst beisammen hat.\n\n#Wirtschaft\nSiedler sammeln Nahrung, Holz, Stein und Silber und bringen alles zur Markthalle oder zum Lagerhaus. Kurze Wege lohnen sich. Schafe, Rotwild und Wildschweine liefern viel Nahrung – Schweine wehren sich. Beeren sind schnell, aber endlich; Äcker bleiben. Hütten schaffen Wohnraum.\n\n#Handel\nDer Handelsplatz tauscht Rohstoffe gegen Silber und zurück und kauft Brot und Bier.\n\n#Epochen\nIn der Markthalle steigst du auf: Siedlung, Mark, Reich, Großreich.",
                "#Kampf\nSpeerträger schlagen Berittene, Berittene schlagen Schützen, Schützen und Schildkämpfer schlagen Speerträger.\n\nArmbrüste durchschlagen Rüstung, Panzerreiter überrennen Fußvolk. Bolzenwerfer lichten Reihen.\n\nRammbock, Steinwerfer und Donnerrohr brechen Mauern, Belagerungsturm und Mineure gehen darüber und darunter hinweg: siehe „Belagerung“. Das Donnerrohr braucht die Forschung Schießpulver im Werkhof, außer bei den Osmanen.\n\nHeilkundige aus dem Kloster versorgen Verletzte.\n\n#Bekehren\nRechtsklick mit Heilkundigen auf einen Gegner: Sie reden auf ihn ein, bis er die Seite wechselt; mehrere schaffen es schneller. Danach sind sie eine Weile in Andacht. Geräte, Schiffe, Gebäude, Heilkundige und Anführer hören nicht zu.\n\n#Forschung\nDie Schmiede verbessert Waffen und Rüstungen in drei Stufen, das Lagerhaus die Werkzeuge der Siedler. Kaserne, Schießstand, Reiterhof und Werkhof stärken ihre eigenen Truppen.\n\nIm Großreich kommen die Meisterstufen: Fechtmeister, Stahlbögen, Ritterschlag und Büchsenmeister, in der Feste Leibgarde und Wehrtürme, im Hafen die Kriegsflotte.");
            else if (helpPage == 2) Columns(
                "#Stimmung\nZufriedene Leute arbeiten schneller: bei 100 um ein Fünftel, bei 0 um ein Fünftel langsamer. Das gilt fürs Sammeln, in den Werkstätten und bei der Ausbildung.\n\nAb 80 ziehen von selbst Siedler zu, solange Wohnraum frei ist. Unter 25 packen Leute ihr Bündel und gehen. Der Knopf oben oder die Taste L zeigt, was sie bewegt.\n\n#Steuern\nBringen Silber für jeden Siedler, drücken aber auf die Stimmung.\n\n#Rationen\nJeder Kopf isst mit, auch das Heer. Halbe Rationen sparen Vorräte, doppelte heben die Stimmung. Ist das Lager leer, wird gehungert.\n\n#Was sonst noch zählt\nMarksteine heben die Stimmung. Erschlagene Siedler und fehlender Wohnraum drücken sie.",
                "#Brot\nWeizenfeld, Mühle, Bäckerei: Aus Weizen wird Mehl, aus Mehl wird Brot. Ein Brot sättigt so viele wie drei Nahrung und macht zufriedener.\n\n#Bier\nHopfengarten, Brauhaus und Schenke, ab der Epoche Mark. Jede Schenke hat Platz für 40 Gäste.\n\n#Wer arbeitet wo?\nWer ein Feld oder eine Werkstatt baut, fängt dort gleich an; andere schickst du mit Rechtsklick hin. Jeder Arbeitsplatz beschäftigt einen Siedler; fehlt er, schwebt ein Schild darüber. Er holt die Zutaten selbst aus dem nächsten Lager und bringt die Ware zurück; ein Lagerhaus daneben spart Wege.\n\n#Verkaufen\nDer Handelsplatz nimmt Brot und Bier gegen Silber.");
            else if (helpPage == 3) Columns(
                "#Mauer\nFußtruppen steigen über eine Mauertreppe oder durch einen Turm hinauf. Oben schießen Schützen weiter und sind besser gedeckt. Bricht die Mauer, stürzen sie ab.\n\n#Turm und Feste in der Mauer\nDer Wehrgang führt durch sie hindurch, drinnen liegt eine Treppe. Unten öffnet sich die Tür zum Hof; beim Bauen legt R sie auf die andere Seite.\n\n#In die Mauer setzen\nTurm, Tor, Bastion, Pechkessel und Feste passen auch auf eine Mauer, die schon steht: einfach auf das Mauerstück zeigen. Bis der Neubau fertig ist, bleibt es stehen und begehbar.\n\n#Palisade\nSchnell und billig, aber nicht begehbar.\n\n#Tor und Zugbrücke\nLassen nur dich und Verbündete durch. Die Zugbrücke kommt auf ein fertiges Grabenstück.",
                "#Bastion\nBreiter Turm für die Mauerlinie, oben begehbar.\n\n#Wassergraben\nHält alle auf, auch Reiter und Rammböcke. Kostet nur Arbeit. Fußtruppen können ihn zuschütten.\n\n#Feuerkorb\nSchützen, Türme und Bastionen im Umkreis von vier Feldern verschießen Brandpfeile: stark gegen Belagerungsgerät und Holzbauten.\n\n#Pech\nEin Pechfeld brennt auf Befehl, durch Brandpfeile oder von selbst, wenn genug Feinde darauf vorrücken. Vorsicht: Feuer trifft auch eigene Leute. Der Pechkessel in der Mauer gießt siedendes Pech auf alle, die davorstehen.\n\n#Fallgrube\nFür Gegner unsichtbar, nur Späher erkennen sie.");
            else if (helpPage == 4) Columns(
                "#Wachturm und Feste besetzen\nEinheiten auswählen und mit rechts auf den eigenen Turm klicken, oder den Turm auswählen und „Besetzen“ drücken. Der Wachturm fasst fünf zu Fuß, die Markthalle fünfzehn, die Feste zwölf, auch Reiter. Ist er voll, gehen die Übrigen in den nächsten. Auch bei Verbündeten finden deine Leute Platz. Schließt eine Mauer an, geht es auch vom Wehrgang aus hinein.\n\nSchützen schießen von oben mit und reichen weiter als am Boden. Siedler und Nahkämpfer reichen Pfeile zu: Der Turm schießt schneller. Verletzte erholen sich, mit Heilkundigen rascher.\n\nDrinnen kann niemandem etwas geschehen. Fällt der Turm, stehen alle verletzt im Freien.\n\n#Wieder heraus\n„Alle heraus“ leert das Bauwerk, ein Klick auf ein einzelnes Bild holt nur diesen. „Auf die Mauer“ schickt die Besatzung oben auf den Wehrgang, ein Rechtsklick auf ein Mauerstück genau dorthin. Ein Sammelpunkt auf dem Turm schickt Neue gleich hinein.\n\n#Sturmglocke (O)\nEin Klick auf die Glocke oben rechts, und alle Siedler flüchten in Markthalle, Türme und Festen. Ein zweiter schickt jeden zurück an die Arbeit, die er liegen ließ. Wer keinen Platz findet, wartet vor der Halle.",
                "#Stellung halten (F)\nDie Truppe bleibt stehen und bekämpft nur, was in Reichweite kommt. Niemand setzt einem Feind nach. Ein Marschbefehl verlegt die Stellung; Angriffsmarsch oder ein zweiter Druck heben sie auf.\n\n#Gebiet bewachen (G)\nKlick setzt die Mitte, Ziehen mit gedrückter Maustaste den Umkreis. Die Truppe verteilt sich darin: Schützen innen, Nahkämpfer außen. Sie bekämpft jeden, der das Gebiet betritt, verlässt es nicht und kehrt danach auf ihre Plätze zurück. Geht auch auf der Übersichtskarte.\n\nEin Angriffsbefehl geht vor; danach kehrt jeder zurück. Ein Marschbefehl beendet die Wache.\n\n#Siedler wehren sich\nAngegriffene Siedler schlagen zurück und arbeiten danach weiter. Gegen Truppen richten sie wenig aus, Belagerungsgerät aber zerlegen sie aus der Nähe: Fährt ein Geschütz ohne Geleit neben ihnen auf, gehen sie von selbst darauf los.");
            else if (helpPage == 5) Columns(
                "#Formationen (Y X C V B)\nTruppe auswählen und eine Aufstellung drücken: Von da an zieht sie geschlossen im Tempo des Langsamsten und tritt am Ziel in Reih und Glied an. „Frei“ hebt die Ordnung wieder auf.\n\n#Welche wofür?\nLinie – breite Front, Schützen hinter den Nahkämpfern\nKarree – Schützen und Heilkundige geschützt in der Mitte\nKeil – schmal, Reiter voran, stößt tief in den Gegner\nLocker – weite Abstände gegen Steine und Bolzen\n\n#Front ausrichten\nRechte Maustaste am Ziel halten und ziehen: Die Plätze erscheinen am Boden, und die Truppe schaut dorthin, wohin du ziehst. Im Angriffsmarsch (Q) geht das mit der linken Taste.",
                "#Befehle anstellen\nUmschalt halten und mehrere Ziele nacheinander mit rechts anklicken: Wege, Angriffe, Baustellen, Rohstoffe. Zahlen zeigen die Reihenfolge. Ein Befehl ohne Umschalt oder „Halt“ (E) verwirft, was noch ansteht.\n\nSo setzen Siedler mehrere Gebäude nacheinander und gehen danach gleich ans Sammeln.\n\n#Patrouille (J)\nPunkt anklicken: Die Truppe pendelt zwischen hier und dort und bekämpft jeden Feind, der sich zeigt. Mit gehaltener Umschalttaste nimmt die Runde weitere Punkte auf.\n\n#Rohstoffe für Verbündete\nHandelsplatz auswählen und „Hilfe schicken“ drücken. Ein Klick sendet 100, mit Umschalt 500. Ein Teil geht unterwegs verloren.");
            else if (helpPage == 6) Columns(
                "#Belagerungsturm\nFasst acht Fußsoldaten: mit rechts auf den Turm klicken oder „Bemannen“. Dann mit dem Turm rechts auf die Mauer: Er legt an, die Brücke fällt, und die Besatzung stürmt den Wehrgang. Drei Schützen feuern währenddessen von der Plattform.\n\nEin angelegter Turm bleibt Aufgang für dein ganzes Fußvolk und das deiner Verbündeten. Pfeile richten kaum etwas aus, Gräben halten ihn auf.\n\n#Mineure\nRechtsklick auf Mauer, Tor, Turm oder Feste: Sie heben drei bis acht Felder davor einen Eingang aus und graben sich darunter. Am Ende bricht der Stollen ein und reißt das Mauerstück samt Nachbarn mit. Fünf graben knapp dreimal so schnell wie einer. Schütze den Eingang, bis sie fertig sind.",
                "#Sturmleitern\nForschung im Werkhof. Nahkämpfer zu Fuß steigen damit von außen auf jede Mauer. Das dauert, und unterwegs können sie sich nicht wehren.\n\n#Mauern brechen\nDer Rammbock muss heran, Steinwerfer und Donnerrohr treffen aus der Ferne.\n\n#Geräte und Geschütze ausbessern\nSiedler auswählen und mit rechts auf das beschädigte Gerät klicken. Sie hämmern, bis es wieder heil ist, und nehmen sich dann das nächste in der Nähe vor. Steht es neben deinem Werkhof, geschieht es von selbst. Das kostet Holz und Silber, höchstens den halben Kaufpreis.\n\n#Gräben zuschütten\nFußvolk mit rechts auf ein Grabenstück schicken. Erst dann kommen Türme und Rammböcke hinüber.\n\n#Gegenwehr\nEin Wassergraben hält Türme fern und flutet Stollen. Brandpfeile, Pech und Ausfälle setzen Türmen zu. Bebt der Boden, suche den Eingang des Stollens und zerstöre ihn: Dann ist die ganze Arbeit verloren.");
            else if (helpPage == 7) Columns(
                "#Hafen\nKommt ans Ufer eines größeren Gewässers und dreht sich von selbst zum Wasser. Er baut Schiffe, nimmt Fang und Rohstoffe an und bessert eigene Schiffe aus, die in der Nähe liegen; das kostet etwas Holz.\n\n#Fischerei\nFischerkähne holen Schwärme auf offener See ein. Fische am Ufer fangen auch Siedler. Sind die Gründe leer, setzt der Kahn Fischreusen: Jede ernährt einen Kahn, und sie versiegt nie.\n\n#Übersetzen\nEinheiten mit rechts auf den Lastkahn schicken: Er kommt ihnen ans Ufer entgegen und fasst zehn, auch Reiter und Belagerungsgerät. Dann mit dem Kahn rechts auf Land klicken: Er legt dort an, und alle ziehen zum Ziel weiter. Mit dem Angriffsmarsch greifen sie nach der Landung an.\n\nSinkt ein Kahn fern vom Ufer, ertrinken alle an Bord.",
                "#Kriegsschiffe\nAb der Epoche Mark. Die Kriegskogge schießt aus den Kastellen und hält Abstand. Der Brander legt sich längsseits und geht in Flammen auf: verheerend, wenn er durchkommt, also am besten vorher beschießen. Die Donnerkogge zerschlägt ab der Epoche Reich mit Schießpulver Häfen, Türme und Mauern von See aus.\n\nLangschiffe der Normannen und Drachenschiffe der Wikinger tragen auch Krieger, Dromonen der Byzantiner speien Griechisches Feuer.\n\n#Schiffe und Land\nVom Ufer aus treffen nur Schützen, Türme und Geschütze ein Schiff, Nahkämpfer nicht.\n\n#Forschung im Hafen\nSchleppnetze, Geteerter Rumpf, Neue Takelage und Kriegsflotte.\n\n#Karten\nBinnenmeer: ein Meer in der Mitte. Küste: ein Festland, ringsum die See. Inseln: Jeder hat seine eigene, ohne Schiffe erreicht man niemanden.");
            else if (helpPage == 8) Columns(
                "#Reliquien\nAuf der Karte stehen goldene Schreine. Baue ein Kloster, bilde Heilkundige aus und schicke sie mit Rechtsklick hin: Einer nimmt die Reliquie auf und trägt sie von selbst ins nächste Kloster.\n\nJede Reliquie dort bringt 30 Silber in der Minute und hebt die Stimmung um 3, höchstens um 9. Die Forschung Pilgerwege steigert die Spenden um die Hälfte.\n\nStirbt der Träger, liegt die Reliquie am Boden und gehört dem, der sie zuerst holt. Fällt ein Kloster, liegen alle frei, die es barg.\n\n#Sieg durch Reliquien\nRuhen alle Reliquien der Karte in den Klöstern einer Seite, beginnt eine Frist von acht Minuten. Alle sehen sie oben in der Mitte. Geht eine Reliquie verloren, ist die Frist gebrochen.\n\n#Kloster\nAb der Epoche Mark. Mit Kräuterkunde erholen sich alle Leute außerhalb von Kämpfen, mit Inbrunst bekehren Heilkundige schneller und von weiter weg, und Standhaftigkeit schützt deine Leute vor fremden Predigern.",
                "#Wunder\nSind Wunder vor dem Start eingeschaltet, errichten deine Siedler im Großreich das größte Bauwerk deines Volkes: je 1000 Holz, Stein und Silber und viel Arbeit, also schicke viele hin. Jeder baut höchstens eins zur gleichen Zeit.\n\nSteht es, läuft eine Frist von sechs Minuten. Hält es so lange stand, hat deine Seite gewonnen. Alle erfahren davon und sehen den Ort; ein Klick auf die Frist springt hin.\n\n#Handelskarren\nDer Handelsplatz baut sie ab der Epoche Mark. Sie pendeln von selbst zum Handelsplatz eines Verbündeten und bringen Silber heim: je weiter der Weg, desto mehr. Ohne Verbündete fahren sie zwischen zwei eigenen Handelsplätzen, für den halben Ertrag.\n\nMit Rechtsklick auf einen Handelsplatz legst du die Strecke fest. Karren sind wehrlos, und wer einen überfällt, bekommt die Ladung. Die Forschung Karawanen macht sie um 40 % schneller.\n\n#Abschalten\nVor der Partie lässt sich der Sieg durch Wunder und Reliquien ausschalten.");
            else if (helpPage == RaidTab) Columns(
                "#Gemeinsam eine Burg halten\nBis zu fünf Verteidiger, Menschen oder Computer, stehen gegen Angriffswellen, die von Mal zu Mal stärker werden. Jede fünfte ist ein Großangriff unter einem Heerführer. Ist die letzte abgewehrt, habt ihr gewonnen. Ohne Ende zählt, wie viele ihr schafft.\n\n#Der Burgherr\nFällt er, ist die Burg verloren. In der Feste ist er sicher, solange sie steht. Jeder Verteidiger darf ihn führen. Umschalt+H oder ein Klick auf sein Bild springt zu ihm.\n\n#Die Tafel oben\nSie zeigt, wann die nächste Welle kommt, aus welcher Richtung und womit: So bleibt Zeit, die richtige Seite zu rüsten. Pfeile auf der Übersichtskarte zeigen dasselbe. Ein Klick auf eine Zeile springt dorthin, wo sich der Haufen sammelt.\n\n#Jetzt rufen\nIst eine Welle abgewehrt, könnt ihr die nächste früher rufen. Jede gesparte Sekunde bringt jedem ein Silber. Spielen mehrere, müssen alle es wollen.",
                "#So greifen sie an\nJeder Haufen zieht zu seinem Sammelplatz, tritt dort an und wartet auf sein Gerät. Dann stürmt er geschlossen. Beschießt ihr ihn schon vorher, stürmt er sofort, auch ohne das Gerät.\n\nFußvolk, Schützen und Reiter dringen durch jedes Loch in der Mauer. Rammböcke brechen Tore, Sturmleitern und Belagerungstürme führen über die Mauer, Mineure untergraben sie, Geschütze zerschießen sie von weitem.\n\nFällt der Heerführer, fliehen seine Leute.\n\n#Zwischen den Wellen\nJede abgewehrte Welle bringt allen Silber und Stein. Bessert die Mauern aus, zieht Gräben, legt Pech und besetzt Türme und Feste. Außerhalb der Mauern liegen die reicheren Vorkommen: Läutet rechtzeitig die Sturmglocke (O).\n\n#Zu mehreren\nJeder baut seine eigene Siedlung in der Burg, und die Feste bietet allen Wohnraum. Wer aufgibt oder nichts mehr hat, dessen Leute, Gebäude und Vorräte übernimmt ein anderer Verteidiger.");
            else if (helpPage == ReelTab) Columns(
                "#Noch einmal ansehen\nJede Partie wird von selbst aufgezeichnet. Im Hauptmenü unter „Wiederholungen“ oder gleich nach dem Ende siehst du sie noch einmal, mit freier Kamera. Die letzten zwanzig bleiben erhalten, mit „Behalten“ auch länger.\n\n#Zeitleiste\nEin Klick springt an die Stelle, vor wie zurück. Die Säulen zeigen Verluste, die Schwerter ein Gefecht, Fähnchen eine neue Epoche oder ein Wunder, Pfeile eine Angriffswelle, ein Kreuz einen besiegten Spieler. Ein Klick auf ein Zeichen springt kurz davor und rückt die Karte an den Ort.\n\n#Wessen Sicht?\nZu Anfang ist alles aufgedeckt. „Sicht“ zeigt nur, was ein Spieler sah und kannte. Die Tabelle unten links vergleicht alle: Ein Klick wechselt den Spieler, ein zweiter springt zu seiner Markthalle.",
                "#Tasten beim Ansehen\nLeertaste – anhalten und weiter\n+ / − – Tempo\nBild auf, Bild ab – 30 Sekunden zurück, vor\nN – nächstes Gefecht, mit Umschalt das vorige\n1 bis 8, Tab – Spieler,  H – seine Markthalle\nV – alles aufdecken oder nur seine Sicht\nL – Stimmung in seiner Siedlung\n\n#Ab hier spielen\nÜbernimm die Partie an jeder Stelle selbst, auch auf dem Platz eines anderen. Alle Übrigen führt der Computer.\n\n#Automatisch gesichert\nNach einem Absturz, oder wenn du ohne zu speichern gehst, ist nichts verloren: Die Partie steht unter „Spiel laden“ und geht dort weiter, wo sie aufhörte, auch gemeinsam im Netz.");
            else if (helpPage == NetTab) Columns(
                "#Im selben Netz\nEiner eröffnet unter „Mehrspieler“ eine Partie. Bei den anderen erscheint sie dort von selbst in der Liste.\n\n#Übers Internet\nDer Gastgeber klickt im Warteraum auf „Übers Internet einladen“, kopiert die Einladung und schickt sie weiter, etwa per Messenger. Der Gast kopiert die Nachricht, öffnet „Mehrspieler“ und klickt neben „Einladung“ auf „Einfügen“.\n\nOft ist das alles. Lässt der Router des Gastgebers niemanden herein, zeigt das Spiel dem Gast eine Antwort. Er schickt sie zurück, der Gastgeber fügt sie auf seiner Tafel ein, und beide finden sich.\n\nEine Einladung gilt für alle Gäste, solange die Partie offen ist. Gib sie nur Leuten, die mitspielen sollen.",
                "#Später einsteigen oder zurückkommen\nWer einer laufenden Partie beitritt, übernimmt einen Platz, den gerade der Computer führt, nach einem Abbruch wieder den eigenen. Dafür gilt dieselbe Einladung. Der Gastgeber kann auch aus dem Menü der Partie einladen.\n\n#Wenn es nicht klappt\nVersucht es andersherum: Der Gast eröffnet die Partie. Hilft das nicht, braucht ihr einen Vermittler, ein kleines Programm auf einem Rechner, den alle erreichen. Der Gastgeber trägt dessen Adresse auf der Einladungstafel ein.\n\n#Gut zu wissen\nAlle brauchen dieselbe Fassung des Spiels. Fragt Windows beim Eröffnen oder Beitreten nach der Firewall, erlaube den Zugriff: Nur so kann dein Rechner die Partie weiterführen, wenn der Gastgeber geht. Wie weit jemand entfernt ist, steht im Warteraum unter dem Namen, in der Partie oben links, wenn die Maus auf seinem Namen steht.");
            else if (helpPage == MateTab) Columns(
                "#Anhalten\nP hält die Partie für alle an, noch einmal P lässt sie weiterlaufen. Vorher zählt es herunter; wer mehr Zeit braucht, drückt dabei wieder P. Befehle kannst du schon in der Pause geben. In freien Partien darf jeder fünfmal anhalten, bei Überfällen so oft ihr wollt.\n\n#Wenn eine Verbindung abreißt\nDie Partie wartet eine halbe Minute. Wer in dieser Zeit zurückkommt, spielt weiter, als wäre nichts gewesen. „Länger warten“ hebt die Frist auf. Kommt niemand, übernimmt der Computer, bis derjenige wieder da ist.\n\n#Wenn der Gastgeber geht\nEin anderer Mitspieler führt die Partie weiter, und alle finden von selbst zu ihm. Auch der frühere Gastgeber kann zurückkommen, über die Liste der Partien oder mit einer neuen Einladung.\n\n#Speichern und später weiterspielen\nF5 speichert, das darf jeder. Beim nächsten Mal wählt einer unter „Spiel laden“ die Partie und klickt auf „Im Netz weiter“. Dort wartet sie, bis die anderen von damals wieder da sind. Jeder findet auf seinen Platz zurück, und wer fehlt, den vertritt der Computer.",
                "#Zeichen auf der Karte\nTaste M, dann die Stelle anklicken, im Gelände oder auf der Übersichtskarte: Deine Verbündeten sehen dort ein Licht. Ein Klick auf einen Gegner ruft zum Angriff, ein Klick auf etwas Eigenes bittet um Hilfe. Die Leertaste führt zum letzten Zeichen.\n\nAuch verbündete Computer achten darauf. Sie schicken Truppen, wenn sie welche übrig haben, und bitten selbst um Hilfe.\n\n#Nachrichten\nEnter schreibt an alle, Umschalt+Enter nur ans Team. Beim Schreiben schaltet Tab um.\n\n#Zuschauer\n„Nur zusehen“ steht unter „Mehrspieler“ neben dem Namen und gilt für die Liste, Einladungen und Adressen. In freien Partien legt der Gastgeber im Warteraum fest, ob Zuschauer alles sofort, zwei Minuten später oder gar nicht sehen. Was sie schreiben, lesen bis zum Ende nur andere Zuschauer.\n\nBei Überfällen darf jeder zusehen und mitreden. Mit „Mitspielen“ übernimmt ein Zuschauer einen Platz, den gerade der Computer führt.");
            else Folks.Table(new Rect(r.x + 30, r.y + 108, HelpW - 60, 568), App.I.Match?.Me ?? 0, Faction.Boehmen, false);
            if (Ui.Btn(new Rect(r.x + HelpW / 2 - 100, r.yMax - 52, 200, 38), "Schließen")) close();
        }
    }
}

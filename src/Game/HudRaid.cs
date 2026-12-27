using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Überfälle: Tafel mit Burgherr, Welle und Angreifern, Pfeile auf der Übersichtskarte, Endstand. Dazu Sturmglocke und Bekehrung, die es in jeder Partie gibt.</summary>
    sealed partial class Hud
    {
        bool Raid => W.Setup.Raid; bool Endless => W.Setup.Waves == GameSetup.Endless;

        // ------------------------------------------------------------ Wellentafel
        const float RaidW = 660, RaidLine = 27; float raidH; readonly bool[] willing = new bool[GameSetup.MaxPlayers];
        /// <summary>Oben in der Mitte; auf schmalen Bildschirmen rückt sie nach links, damit rechts Platz für die Knöpfe bleibt.</summary>
        Rect RaidBox => new Rect(m.Watching ? (Ui.W - RaidW) / 2 : Mathf.Min((Ui.W - RaidW) / 2, Ui.W - 340 - RaidW), 42 + Below, RaidW, raidH);
        /// <summary>So viel Platz nimmt oben in der Mitte ein, was gerade zu sehen ist: Wellentafel oder Fristen.</summary>
        float Crest => raidH > 0 ? raidH + 4 : terms * (TermH + 4);
        static readonly Style corner = new Style { Size = 12, Align = HorizontalAlignment.Right, Middle = true, Bold = true };
        static readonly (int X, int Y)[] SideWays = { (0, -1), (1, 0), (0, 1), (-1, 0) };
        static readonly string[] PhaseNames = { "rücken an", "treten an", "stürmen" };
        /// <summary>Wohin eine Strecke auf der Karte im Bild zeigt: 0 = oben, im Uhrzeigersinn.</summary>
        float Heading(float dx, float dy) { var v = Spin(new Vector2(dx, -dy), -m.Rig.Yaw); return Mathf.RadToDeg(Mathf.Atan2(v.X, -v.Y)); }
        void Tell(Rect r, string s) { if (Ui.Hover(r)) { note = s; noteX = r.x; noteY = RaidBox.yMax + 5; noteW = 430; } }
        static string Many(int n, string one, string more) => n == 1 ? one : n + " " + more;
        /// <summary>„3 Speerträger, 2 Rammböcke“</summary>
        static string Muster(Threat t) { string s = ""; foreach (var (k, n) in t.Troops) s += (s == "" ? "" : ", ") + (k == Kind.Lord ? "der Heerführer" : n + " " + (n == 1 ? Single(k) : Plural(k))); return s; }
        static string Single(Kind k) => k == Kind.Healer ? "Heilkundiger" : Defs.Get(k).Name;
        static string Plural(Kind k)
        {
            string s = Defs.Get(k).Name; switch (k)
            {
                case Kind.Ram: return "Rammböcke"; case Kind.SiegeTower: return "Belagerungstürme"; case Kind.Janissary: case Kind.Cataphract: return s + "en"; case Kind.Archer: case Kind.Crossbow: return s + "n"; case Kind.Sapper: case Kind.Harpooner: case Kind.Cannon: return s + "e"; default: return s;
            }
        }

        void Onslaught()
        {
            raidH = 0; var lord = W.Lord; if (W.Over || lord == null || lord.Dead) return;
            int left = W.WaveAt - W.Tick, foes = 0; foreach (var b in W.Bands) foreach (var u in b.Men) if (!u.Dead) foes++; bool fight = W.Bands.Count > 0, next = W.WaveAt > 0 && (!fight || left < 1200);
            int lines = W.Bands.Count + (next ? W.Threats.Count : 0); raidH = Mathf.Max(96, 45 + lines * RaidLine + (Endless ? 6 : 14)); var r = RaidBox; Ui.Panel(r);

            // Der Burgherr: Bild, Leben und das Haus, in dem er sitzt
            var face = new Rect(r.x + 9, r.y + 9, 60, 60); var home = lord.Inside != 0 ? W.Get(lord.Inside) : null; float hp = Util.Clamp01(lord.Hp / (float)lord.MaxHp), roof = home == null ? 1 : Util.Clamp01(home.Hp / (float)home.MaxHp); bool grave = hp < .34f || roof < .34f;
            if (Ui.SlotBtn(face)) m.SeekLord(); Ui.Image(new Rect(face.x + 2, face.y + 2, 56, 56), Icons.Get(Kind.Lord, lord.Owner, W.Players[lord.Owner].Faction));
            if (home != null) { var q = new Rect(face.xMax - 25, face.yMax - 25, 25, 25); Ui.Fill_(q, new Color(.05f, .04f, .03f, .75f)); Ui.Image(q, Icons.Get(home.Kind, home.Owner, W.Players[home.Owner].Faction)); }
            if (grave) { float a = .45f + .4f * Mathf.Sin(App.Now * 7); foreach (var q in new[] { new Rect(face.x, face.y, 60, 3), new Rect(face.x, face.yMax - 3, 60, 3), new Rect(face.x, face.y, 3, 60), new Rect(face.xMax - 3, face.y, 3, 60) }) Ui.Fill_(q, new Color(1, .25f, .15f, a)); }
            void Gauge(float y, float f) { Ui.Fill_(new Rect(face.x, y, 60, 7), new Color(0, 0, 0, .7f)); Ui.Fill_(new Rect(face.x + 1, y + 1, 58 * f, 5), Mix(new Color(.9f, .25f, .2f), new Color(.4f, .85f, .35f), f)); }
            Gauge(face.yMax + 4, hp); Tell(face, $"Burgherr: Leben {lord.Hp} von {lord.MaxHp}" + (home == null ? ", er steht im Freien" : $", in Deckung ({home.Def.Name}, Leben {100L * home.Hp / Math.Max(1, home.MaxHp)} %)") + "\n" + (m.Watching ? "Ein Klick springt zu ihm." : "Fällt er, ist die Burg verloren. Klick oder Umschalt+H springt zu ihm. Jeder Verteidiger darf ihn führen."));

            // Kopfzeile: Welle, Zeit oder Zahl der Feinde
            float x = face.xMax + 13, y = r.y + 9; string of = Endless ? "" : " von " + W.Setup.Waves; bool last = W.Wave == W.Setup.Waves, hurry = !fight && left <= World.Notice * 20; var flash = Bad.Lerp(Colors.White, .3f + .3f * Mathf.Sin(App.Now * 6));
            string head = !fight ? $"Welle {W.Wave + 1}{of} in" : last ? "Letzte Welle" : $"Welle {W.Wave}{of}"; Ui.Label(new Rect(x, y, 380, 28), head, Ui.Head, Ui.Gold); float after = x + Ui.Width(head, Ui.Head) + 8;
            if (!fight) Ui.Label(new Rect(after, y, 90, 28), Clock(left), Ui.Head, hurry ? flash : Colors.White); else { Ui.Label(new Rect(after + 4, y - 1, 200, 18), Many(foes, "noch ein Angreifer", "Angreifer"), Ui.Small, Colors.White); if (W.WaveAt > 0) Ui.Label(new Rect(after + 4, y + 13, 200, 18), "die nächste in " + Clock(left), Ui.Small, left < 1200 ? flash : Ui.Small.Color); }
            Call(r, left); y = r.y + 43;

            void Line(int side, int player, string what, string tip, Vector2 goal, Action<float, float> more)
            {
                var q = new Rect(x - 4, y, r.xMax - x - 6, RaidLine - 2); var c = Util.Team(player).Lerp(Colors.White, .18f); bool hot = Ui.Hover(q); Ui.Fill_(q, hot ? new Color(.46f, .36f, .22f, .7f) : new Color(0, 0, 0, .22f)); var (dx, dy) = SideWays[side]; Ui.Quarter(new Vector2(q.x + 14, q.y + 12.5f), 9, Heading(dx, dy), c);
                Ui.Label(new Rect(q.x + 30, q.y, 62, q.height), World.SideNames[side], Ui.Entry); Ui.Label(new Rect(q.x + 98, q.y, 130, q.height), what, Ui.Entry, c.Lerp(Colors.White, .45f)); more(q.x + 224, q.y); Tell(q, tip); if (hot && In.Up(MouseButton.Left)) { m.Rig.JumpTo(goal.X, goal.Y); Sound.I.Play(Sfx.Click); } y += RaidLine;
            }
            Vector2 Camp(int spot) => new Vector2(W.Camps[spot].X, W.Camps[spot].Y); string Who(int p) => $"{W.Players[p].Name} ({Defs.FactionNames[(int)W.Players[p].Faction]})";
            foreach (var b in W.Bands)
            {
                int men = 0; foreach (var u in b.Men) if (!u.Dead) men++; var goal = b.Phase == Phase.March ? Camp(b.Spot) : Center(b); bool inside = b.Open && b.Phase == Phase.Storm;
                Line(b.Side, b.Player, World.RuseNames[(int)b.Ruse], $"{Who(b.Player)}: {World.RuseNames[(int)b.Ruse]} aus dem {World.SideNames[b.Side]}, noch {men} von {b.Heads}\n" + (b.Phase == Phase.March ? "Sie ziehen zum Sammelplatz vor der Burg." : b.Phase == Phase.Array ? "Sie treten an und warten auf ihr Gerät. Beschießt ihr sie, stürmen sie sofort." : inside ? "Der Weg zum Burgherrn steht ihnen offen!" : "Sie berennen die Burg.") + " Ein Klick springt hin.", goal, (lx, ly) =>
                    {
                        Ui.Label(new Rect(lx, ly, 96, RaidLine - 2), inside ? "sind drin!" : PhaseNames[(int)b.Phase], Ui.Entry, inside ? flash : b.Phase == Phase.Storm ? Bad.Lerp(Colors.White, .35f) : Ui.Text.Color); float w = r.xMax - lx - 168, k = men / (float)Math.Max(1, b.Heads);
                        Ui.Fill_(new Rect(lx + 98, ly + 9, w, 8), new Color(0, 0, 0, .6f)); Ui.Fill_(new Rect(lx + 99, ly + 10, (w - 2) * k, 6), Util.Team(b.Player).Lerp(Colors.White, .15f)); Ui.Label(new Rect(lx + 98 + w + 8, ly, 50, RaidLine - 2), men.ToString(), Ui.Entry);
                    });
            }
            if (next) foreach (var t in W.Threats)
                {
                    var f = W.Players[t.Player].Faction; bool host = t.Ruse == Ruse.Host;
                    Line(t.Side, t.Player, World.RuseNames[(int)t.Ruse], $"{Who(t.Player)} kommt aus dem {World.SideNames[t.Side]}\n{Muster(t)}.{(t.Tough > 104 ? $" Jeder von ihnen hält {t.Tough - 100} % mehr aus als sonst." : "")}{(host ? " Fällt der Heerführer, fliehen seine Leute." : "")} Ein Klick zeigt, wo sie antreten.", Camp(t.Spot), (lx, ly) =>
                    {
                        float step = Mathf.Min(46, (r.xMax - 12 - lx) / t.Troops.Count); for (int i = 0; i < t.Troops.Count; i++) { var (k, n) = t.Troops[i]; float at = lx + i * step; Ui.Image(new Rect(at, ly, 25, 25), Icons.Get(k, t.Player, f)); if (k == Kind.Lord) continue; if (step > 40) Ui.Label(new Rect(at + 25, ly, 30, 25), n.ToString(), cellLeft); else Ui.Shadow(new Rect(at, ly + 11, 25, 14), n.ToString(), corner, Colors.White); }
                    });
                }

            // Ein Feld je Welle: abgewehrt, im Gang, noch vor uns; jede fünfte ist ein Großangriff
            if (Endless) return; int all = W.Setup.Waves; float each = (r.width - 18) / all; for (int i = 0; i < all; i++)
            {
                bool big = (i + 1) % 5 == 0, on = fight && i == W.Wave - 1; float h = big ? 6 : 4; var c = i < W.Survived ? Ui.Gold : on ? flash : big ? new Color(.62f, .3f, .24f) : new Color(.33f, .28f, .22f); Ui.Fill_(new Rect(r.x + 9 + i * each, r.yMax - 5 - h, each - 2, h), c);
            }
        }
        static Vector2 Center(Warband b) { long x = 0, y = 0; int n = 0; foreach (var u in b.Men) if (!u.Dead) { x += u.X; y += u.Y; n++; } return n == 0 ? Vector2.Zero : new Vector2(x / (float)n, y / (float)n) * Util.F; }

        /// <summary>Die nächste Welle früher rufen, wenn die letzte abgewehrt ist. Spielen mehrere, kommt sie, sobald alle es wollen.</summary>
        void Call(Rect r, int left)
        {
            int humans = 0, keen = 0; string who = "", wait = ""; foreach (var p in W.Players)
            {
                if (!p.Active || p.Raider || p.Defeated || p.IsAi) continue; humans++; if (p.Eager) { keen++; who += (who == "" ? "" : ", ") + p.Name; } else wait += (wait == "" ? "" : ", ") + p.Name;
                if (p.Eager && !willing[p.Id] && p.Id != m.Me && !m.Watching) { m.Note($"{p.Name} will die nächste Welle rufen.", Util.Ink(p.Id)); Sound.I.Play(Sfx.Chat); } willing[p.Id] = p.Eager;
            }
            if (m.Watching || m.P.Defeated || W.Embattled || W.WaveAt == 0 || left <= (World.Hurry + 2) * 20) return;
            var b = new Rect(r.xMax - 182, r.y + 9, 172, 28); int gain = left / 20 - World.Hurry; bool on = m.P.Eager; if (Ui.SlotBtn(b, on: on)) { m.Client.Issue(new Command { Type = Cmd.Summon, Arg = (byte)(on ? 0 : 1) }); Sound.I.Play(Sfx.Click); }
            Ui.Label(new Rect(b.x + 10, b.y, 106, b.height), on ? "Doch warten" : "Jetzt rufen", Ui.Entry); Ui.Coin(new Vector2(b.x + 121, b.y + 14), 6.5f); Ui.Label(new Rect(b.x + 131, b.y, 41, b.height), "+" + gain, Ui.Entry, Ui.Gold);
            if (humans > 1 && keen > 0) Ui.Label(new Rect(b.x - 118, b.y, 110, b.height), $"{keen} von {humans} wollen", cellRight, Ui.Gold);
            Tell(b, (humans < 2 ? "Die nächste Welle sofort rufen" : "Die nächste Welle früher rufen, sobald alle es wollen") + $"\nSie kommt dann in {World.Hurry} Sekunden. Jede gesparte Sekunde bringt {(humans < 2 && !Mates ? "dir" : "jedem Verteidiger")} ein Silber." + (humans > 1 && keen > 0 ? $" Bereit: {who}. Es fehlt noch: {wait}." : ""));
        }
        bool Mates { get { foreach (var p in W.Players) if (p.Active && !p.Raider && p.Id != m.Me && !p.Defeated) return true; return false; } }

        /// <summary>Übersichtskarte: Pfeile, wo sie kommen, und eine Krone, wo der Burgherr ist.</summary>
        void Invaders(Func<Vector2, Vector2> on)
        {
            if (!Raid || W.Over) return; float beat = .5f + .5f * Mathf.Sin(App.Now * 5); var keep = on(new Vector2(W.KeepX, W.KeepY));
            void Mark(Vector2 from, int player, float size, float a) { var p = on(from); var way = keep - p; if (way.Length() < 1) return; Ui.Invader(p + way.Normalized() * (size * 1.5f + 3 * beat), size, Mathf.RadToDeg(Mathf.Atan2(way.X, -way.Y)), Util.Team(player).Lerp(Colors.White, .3f + .2f * beat) with { A = a }); }
            foreach (var b in W.Bands) if (b.Phase != Phase.Storm) Mark(Center(b), b.Player, 8.5f, 1);
            if (W.WaveAt > 0 && (W.Bands.Count == 0 || W.WaveAt - W.Tick < 1200)) foreach (var t in W.Threats) Mark(new Vector2(W.Spots[t.Spot].X, W.Spots[t.Spot].Y), t.Player, t == W.Threats[0] ? 9.5f : 8, .92f);
            var lord = W.Lord; if (lord == null || lord.Dead) return; var at = lord.Inside != 0 ? W.Get(lord.Inside) ?? lord : lord; Ui.Crown(on(new Vector2(at.X, at.Y) * Util.F), 5.5f, Ui.Gold);
        }

        // ------------------------------------------------------------ Zeichen über den Köpfen
        /// <summary>Krone über Burgherr und Heerführern, Herz über dem, auf den jemand einredet, Zifferblatt über Heilkundigen in Andacht, Glocke über den Hallen.</summary>
        void Heads()
        {
            foreach (var u in W.Units)
            {
                if (u.Inside != 0 || u.Dead) continue; int sway = u.Sway == 0 ? 0 : W.SwayPercent(u); bool rests = u.Kind == Kind.Healer && u.Owner == m.Me && u.Devout > W.Tick, crown = u.Kind == Kind.Lord; if (sway == 0 && !rests && !crown || !m.View.Shown(u) || !Screen_(u, out var at)) continue;
                if (crown) Ui.Crown(at + new Vector2(0, -10), 7, W.Players[u.Owner].Raider ? Util.Team(u.Owner).Lerp(Colors.White, .2f) : Ui.Gold); if (sway > 0) Ui.Heart(at + new Vector2(0, -13 - 1.5f * Mathf.Sin(App.Now * 9)), 11, .14f + .86f * sway / 100f, Util.Team(u.SwayBy).Lerp(Colors.White, .22f));
                if (rests) Ui.Dial(at + new Vector2(0, -10), 5.5f, Util.Clamp01((u.Devout - W.Tick) / (float)W.DevotionOf(u.Owner)), new Color(.93f, .88f, .72f));
            }
            var lord = W.Lord; if (lord != null && lord.Inside != 0 && !lord.Dead && W.Get(lord.Inside) is Entity home && m.View.Shown(home) && Screen_(home, out var top)) Ui.Crown(top + new Vector2(0, m.Selection.Contains(home) || home.Hp < home.MaxHp ? -14 : -8), 9, Ui.Gold);
            if (!m.P.Alarm) return;
            foreach (var b in W.Buildings)
            {
                if (b.Dead || !b.Built || !World.Manned(b.Kind) || b.Crew == null || b.Owner != m.Me && !W.Lodged(m.Me, b) || !Screen_(b, out var p)) continue; p += new Vector2(0, lord != null && lord.Inside == b.Id ? -34 : -18); if (b.Kind == Kind.Hall && b.Owner == m.Me) { Ui.Bell(p + new Vector2(0, -16), 12, Mathf.Sin(App.Now * 8.5f), Ui.Gold); }
                if (b.Crew.Count == 0) continue; string s = $"{b.Crew.Count}/{b.Def.Crew}"; float w = Ui.Width(s, Ui.Text) + 18; Ui.Fill_(new Rect(p.X - w / 2 - 4, p.Y - 1, w + 8, 20), new Color(0, 0, 0, .55f)); Ui.Folk(new Vector2(p.X - w / 2 + 6, p.Y + 9), 13, Ui.Text.Color); Ui.Label(new Rect(p.X - w / 2 + 15, p.Y, w, 20), s, Ui.Text, World.Room(b) == 0 ? Ui.Gold : Ui.Text.Color);
            }
        }

        // ------------------------------------------------------------ Sturmglocke
        /// <summary>Immer an derselben Stelle rechts oben. Hat sie geläutet, wird daraus der Knopf für die Entwarnung.</summary>
        Rect BellBox => m.P.Alarm ? new Rect(Ui.W - 212, 42, 206, 28) : new Rect(Ui.W - 40, 42, 34, 28);
        void BellButton()
        {
            if (W.Setup.Rules < 7 || m.P.Defeated) return; bool on = m.P.Alarm; var r = BellBox; if (Ui.SlotBtn(r, on: on)) m.Toll(); Ui.Bell(new Vector2(r.x + 17, r.y + 14.5f), 9, on ? Mathf.Sin(App.Now * 8.5f) : Ui.Hover(r) ? .35f * Mathf.Sin(App.Now * 7) : 0, on ? new Color(1, .9f, .55f) : new Color(.86f, .74f, .46f));
            if (on) Ui.Label(new Rect(r.x + 36, r.y, r.width - 40, r.height), "Entwarnung geben", Ui.Entry, Colors.White); int all = 0, safe = 0; if (on) foreach (var u in W.Units) if (u.Owner == m.Me && u.Kind == Kind.Settler) all++; if (on) foreach (var b in W.Buildings) if (b.Crew != null) foreach (var c in b.Crew) if (c.Owner == m.Me && c.Kind == Kind.Settler) { all++; safe++; }
            Explain(r, on ? $"Die Sturmglocke hat geläutet: {safe} von {all} Siedlern sind in Deckung\nEin Klick oder O schickt alle zurück an die Arbeit, die sie liegen ließen." : "Sturmglocke läuten (O)\nAlle Siedler lassen die Arbeit liegen und flüchten in Markthalle, Türme und Festen. Ein zweiter Klick schickt sie zurück."); if (Ui.Hover(r)) noteY = r.yMax + 5;
        }

        // ------------------------------------------------------------ Auswahl
        /// <summary>Was Burgherr, Heerführer, Heilkundige und Bekehrte zu berichten haben.</summary>
        string Creed(Entity s)
        {
            string t = ""; if (s.Kind == Kind.Lord) t += W.Players[s.Owner].Raider ? "\nFührt den Großangriff. Fällt er, fliehen seine Leute." : W.TeamOf(s.Owner) == m.P.Team ? "\nFällt er, ist die Burg verloren. In Feste, Turm und Halle ist er sicher, solange sie stehen." : "";
            int sway = s.IsUnit ? W.SwayPercent(s) : 0; if (sway > 0) t += $"\nWird bekehrt: {sway} %"; if (s.Kind != Kind.Healer || s.Owner != m.Me || W.Setup.Rules < 7 || s.Relic != 0) return t; int rest = s.Devout - W.Tick;
            return t + (rest > 0 ? $"\nIn Andacht: bekehrt erst in {(rest + 19) / 20} Sekunden wieder." : s.Order == Order.Convert ? "\nRedet auf einen Gegner ein." : Tip("\nRechtsklick auf Gegner bekehrt sie, auf Verletzte heilt sie."));
        }

        // ------------------------------------------------------------ Endstand
        string RaidVerdict()
        {
            string held = W.Survived == 0 ? "Noch keine Welle war abgewehrt." : W.Survived == 1 ? "Eine Welle war abgewehrt." : W.Survived + " Wellen waren abgewehrt."; if (W.WonBy == Triumph.Held) return $"Alle {W.Setup.Waves} Wellen sind abgewehrt, und der Burgherr lebt.";
            return (W.WonBy == Triumph.Slain ? "Der Burgherr ist gefallen. " : "Niemand hält die Burg mehr. ") + held;
        }
        /// <summary>Tabelle der Endtafel: erst die Verteidiger, dann die Angreifer. Liefert die Zeile darunter: Stärke und Bestwert.</summary>
        string RaidTable(Action<string, string, string, string, string, Color> row)
        {
            row("Verteidiger", "Volk", "Epoche", "Besiegt", "Verluste", Ui.Gold); foreach (bool raiders in new[] { false, true })
            {
                if (raiders) row("Angreifer", "", "", "", "", Ui.Gold); foreach (var p in W.Players) if (p.Active && p.Raider == raiders) row(Ui.Clip(p.Name, Ui.Text, 228, p.Defeated && !raiders ? " (ausgeschieden)" : ""), Defs.FactionNames[(int)p.Faction], Defs.EraNames[p.Era], p.Kills.ToString(), p.Losses.ToString(), Util.Ink(p.Id));
            }
            string s = $"Angreifer: {World.FuryNames[W.Setup.Fury]}"; if (!Endless) return s; int best = Options.Best(W.Setup.Fury); return s + $"   ·   Bestwert auf dieser Stufe: {Many(best, "eine Welle", "Wellen")}" + (m.Record ? ", eben erreicht!" : "");
        }
    }
}

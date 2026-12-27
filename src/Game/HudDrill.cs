using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Befehlsfelder für Formation und Patrouille, Nummern an den Stationen einer Route und das Fenster für Hilfslieferungen.</summary>
    sealed partial class Hud
    {
        /// <summary>Legt eine Karte auf ein bestimmtes Befehlsfeld; ist es belegt, kommt sie ans Ende.</summary>
        void Put(int slot, Card c) { while (cards.Count <= slot) cards.Add(null); if (cards[slot] == null) cards[slot] = c; else cards.Add(c); }

        // ------------------------------------------------------------ Formation und Patrouille
        static readonly (string Name, string Info)[] ranks =
        {
            ("Frei", "Ohne Formation: Jeder geht im eigenen Tempo und sucht sich am Ziel einen Platz."),
            ("Linie", "Breite Front: Nahkämpfer vorn, Schützen dahinter, Reiter auf den Flügeln."),
            ("Karree", "Dichtes Viereck: Nahkämpfer außen, Schützen und Heilkundige in der Mitte."),
            ("Keil", "Die Spitze voran, Reiter zuerst. Schmal genug für Engpässe, stößt tief in den Gegner."),
            ("Locker", "Weite Abstände in versetzten Reihen: Steine, Kugeln und Bolzen treffen weniger auf einmal.")
        };
        void Drill(List<Entity> sel)
        {
            if (W.Setup.Rules < 5) return;
            if (sel.Exists(World.Roams)) Put(7, new Card { Label = "Patrou-\nille", On = sel.TrueForAll(e => !World.Roams(e) || World.Patrols(e)), Art = (r, c) => Ui.Swirl(new Vector2(r.xMax - 14, r.y + 13), 8, true, c), Info = "Patrouille: zwischen hier und einem Punkt hin und her ziehen und jeden Feind bekämpfen, der sich zeigt. Mit gehaltener Umschalttaste nimmt die Runde weitere Punkte auf.", Do = m.BeginPatrol });
            if (m.Rankers < 2) return; var now = m.Form;
            for (int i = 0; i < ranks.Length; i++)
            {
                var form = (Ranks)i; Put(10 + i, new Card { Label = ranks[i].Name, On = now == form, Art = (r, c) => Ui.Muster(new Vector2(r.x + r.width / 2 + 2, r.y + 22), 13, form, c), Info = ranks[i].Info + (i == 0 ? "" : " Alle ziehen im Tempo des Langsamsten.\nRechte Maustaste am Ziel halten und ziehen: So legst du fest, wohin die Truppe schaut."), Do = () => m.FallIn(form) });
            }
        }

        // ------------------------------------------------------------ Stationen
        /// <summary>Nummern an den angestellten Befehlen, ein runder Pfeil an den Punkten einer Patrouille.</summary>
        void Steps()
        {
            foreach (var s in m.View.Stops)
            {
                if (!m.Rig.Project(m.View.Over(s.At.X, s.At.Y, .1f), out var p)) continue; p /= Ui.Scale; if (p.X < -20 || p.Y < 0 || p.X > Ui.W + 20 || p.Y > Ui.H) continue; bool war = s.Type == Cmd.Attack || s.Type == Cmd.AttackMove;
                Ui.Token(p, 9.5f, s.Loop ? "" : s.Number.ToString(), s.Loop ? Util.Team(m.Me).Lerp(Colors.White, .25f) : war ? new Color(.96f, .5f, .34f) : Ui.Gold); if (s.Loop) Ui.Swirl(p, 6.2f, true, new Color(.1f, .07f, .05f));
            }
        }
        /// <summary>Die Routen der Auswahl auf der Übersichtskarte.</summary>
        void Tracks(Func<Vector2, Vector2> at)
        {
            var c = Util.Team(m.Me).Lerp(Colors.White, .55f); foreach (var (a, b) in m.View.Legs) Ui.Stroke(at(a), at(b), 1.6f, c); foreach (var s in m.View.Stops) Ui.Circle(at(s.At), 2.4f, 1.6f, c);
        }

        // ------------------------------------------------------------ Hilfslieferungen
        public bool ShowAid; const float AidW = 640; float aidH = 200;
        Rect AidBox => new Rect((Ui.W - AidW) / 2, Bottom.y - aidH - 10, AidW, aidH);
        /// <summary>Hat der Spieler überhaupt Verbündete?</summary>
        bool Allied { get { foreach (var q in W.Players) if (q.Id != m.Me && q.Active && q.Team == m.P.Team) return true; return false; } }
        void Aid(Entity market)
        {
            if (W.Setup.Rules < 5 || !Allied) return;
            Put(14, new Card { Label = "Hilfe\nschicken", On = ShowAid, Info = $"Rohstoffe an Verbündete schicken. {W.AidLoss(m.Me)} % gehen unterwegs verloren.", Do = () => { ShowAid = !ShowAid; Sound.I.Play(Sfx.Click); } });
        }
        void AidPanel()
        {
            if (!ShowAid) return; if (m.P.Defeated || !W.Buildings.Exists(b => b.Kind == Kind.Market && b.Owner == m.Me && b.Built && !b.Dead)) { ShowAid = false; return; }
            var box = AidBox; Ui.Panel(box); float x = box.x + 18, y = box.y + 12; int loss = W.AidLoss(m.Me), lot = In.Shift ? 500 : 100;
            Ui.Label(new Rect(x, y, 400, 26), "Hilfe für Verbündete", Ui.Head); if (Ui.Btn(new Rect(box.xMax - 42, y, 28, 26), "×")) ShowAid = false; y += 34;
            Ui.Label(new Rect(x, y, box.width - 36, 20), $"{loss} % gehen unterwegs verloren: Von 100 kommen {100 - loss} an. Mit Umschalt schickst du 500.", Ui.Small); y += 26;
            foreach (var q in W.Players)
            {
                if (q.Id == m.Me || !q.Active || q.Team != m.P.Team) continue; bool can = W.CanAid(m.Me, q.Id); Ui.Label(new Rect(x, y + 6, 146, 22), Ui.Clip(q.Name, Ui.Text, 144), Ui.Text, Util.Team(q.Id).Lerp(Colors.White, .4f)); Ui.Label(new Rect(x, y + 25, 146, 16), q.Defeated ? "besiegt" : Defs.EraNames[q.Era], Ui.Small);
                for (int i = 0; i < 4; i++)
                {
                    var r = new Rect(x + 152 + i * 113, y + 4, 108, 26); if (Ui.Btn(r, $"{lot} {Defs.ResNames[i]}", can && m.P.Stock[i] >= lot)) m.Aid(q, i, lot);
                    if (!q.Defeated) Ui.Label(new Rect(r.x, r.yMax + 1, r.width, 16), "hat " + q.Stock[i], Ui.Tiny, q.Stock[i] < 100 ? Warn : Ui.Small.Color);
                }
                y += 52;
            }
            aidH = y + 8 - box.y;
        }
    }
}

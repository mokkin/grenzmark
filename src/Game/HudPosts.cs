using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Befehlskarten für Türme und Festen und der Hinweis neben dem Mauszeiger.</summary>
    sealed partial class Hud
    {
        void Posting(Entity b, List<Entity> sel)
        {
            bool Post(Entity e) => World.Manned(e.Kind) && e.Crew != null; while (cards.Count < 5) cards.Add(null);
            cards.Add(new Card { Label = "Be-\nsetzen", Info = "Freie Schützen aus der Nähe hineinrufen. Sie schießen von oben mit und sind geschützt, solange das Bauwerk steht. Andere schickst du mit Rechtsklick hinein: Siedler und Nahkämpfer reichen Pfeile zu, Verletzte erholen sich.", Enabled = sel.Exists(e => Post(e) && World.Room(e) > 0), Do = m.ManPosts });
            cards.Add(new Card { Label = "Alle\nheraus", Info = "Die ganze Besatzung verlässt das Bauwerk durch die Tür unten. Ein Klick auf ein einzelnes Bild rechts daneben holt nur diesen heraus.", Enabled = sel.Exists(e => Post(e) && e.Crew.Count > 0), Do = () => { m.Issue(Cmd.Unload, who: Post); Sound.I.Play(Sfx.Order, .5f); } });
            if (W.Rules > 8 && sel.Exists(e => World.Keeps(e.Kind))) cards.Add(new Card
            {
                Label = "Auf die\nMauer", Enabled = sel.Exists(m.Ready), Do = () => m.Sally(null, default),
                Info = sel.Exists(W.Sallies) ? "Die Besatzung tritt oben hinaus und verteilt sich auf dem Wehrgang." + (W.TrainsOf(b.Kind).Length == 0 ? " Ein Rechtsklick auf eine Mauer schickt sie genau dorthin." : "") + " Zurück geht es mit Rechtsklick auf das Bauwerk, auch von der Mauer aus." : "An dieses Bauwerk schließt keine Mauer an. Baue ein Mauerstück direkt daneben, dann führt oben eine Tür auf den Wehrgang."
            });
        }
        /// <summary>Karte für eine Truppe: in den nächsten eigenen Turm.</summary>
        void Garrison(List<Entity> sel)
        {
            if (W.Rules < 3 || !m.HasPosts) return;
            Put(8, new Card { Label = "Turm\nbesetzen", Info = "In die nächsten eigenen Wachtürme und Festen gehen, in denen Platz ist. Ein Rechtsklick auf ein Bauwerk schickt die Truppe genau dorthin. Schützen schießen von oben mit, alle anderen reichen Pfeile zu; drinnen trifft sie niemand, solange das Bauwerk steht.", Do = m.TakePosts });
        }

        /// <summary>Hinweis neben dem Zeiger, was ein Rechtsklick hier bewirkt.</summary>
        void Prompting()
        {
            if (m.Prompt == null || Modal || MouseOver) return; var p = Ui.Mouse; float w = Ui.Width(m.Prompt, Ui.Text) + 18, x = Mathf.Min(p.X + 18, Ui.W - w - 4), y = Mathf.Min(p.Y + 16, Bottom.y - 28);
            Ui.Fill_(new Rect(x, y, w, 24), new Color(.05f, .04f, .03f, .72f)); Ui.Fill_(new Rect(x, y, 2, 24), m.Refused ? new Color(1, .5f, .35f) : Ui.Gold); Ui.Shadow(new Rect(x + 10, y + 3, w, 20), m.Prompt, Ui.Text, m.Refused ? new Color(1, .72f, .6f) : new Color(1, .95f, .82f));
        }
    }
}

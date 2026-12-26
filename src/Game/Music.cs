using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Hintergrundmusik. Wählt Stücke passend zu Tageszeit, Ort und Lage, blendet weich über und lässt zwischen zwei Stücken Ruhe.
    /// Eine Partie beginnt mit dem Stück des eigenen Volkes, und im Menü wechselt es sich mit der Titelmusik ab.
    /// Das nächste Stück wird im Hintergrund geladen; die Kampfmusik liegt immer bereit, denn ein Angriff wartet nicht.
    /// </summary>
    sealed partial class Music : Node
    {
        public static Music I;
        const float Level = -2;      // Musik liegt etwas unter den Geräuschen
        AudioStreamPlayer now, old; readonly Dictionary<int, AudioStream> shelf = new(); readonly HashSet<int> asked = new();
        Songs.Mood mood = Songs.Mood.Title, aim = Songs.Mood.Title; Match seen;
        int last = -1, next = -1, turn, whose = -1; float pause = .4f, heat, calm, fade; bool closing, sea, opening;
        /// <summary>Laufendes Stück oder -1.</summary>
        public int Playing { get; private set; } = -1;
        public string Title => Playing < 0 ? "" : Songs.List[Playing].name;

        public override void _Ready()
        {
            I = this; int b = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(b, "Musik"); AudioServer.SetBusSend(b, "Master"); turn = (int)(GD.Randi() % 97);
            now = new AudioStreamPlayer { Bus = "Musik" }; old = new AudioStreamPlayer { Bus = "Musik" }; AddChild(now); AddChild(old);
        }
        /// <summary>Kampfgeschehen in Hörweite oder ein Angriff auf eigene Leute: hebt die Stimmung zur Kampfmusik.</summary>
        public void Fight(float amount) { heat = Mathf.Min(1.5f, heat + amount); }
        /// <summary>Spielt zum Ende der Partie Sieg oder Niederlage; false, wenn die Musik abgeschaltet ist.</summary>
        public bool Finale(bool won)
        {
            int id = Array.FindIndex(Songs.List, s => s.mood == (won ? Songs.Mood.Win : Songs.Mood.Lose)); if (Options.Music <= .001f || id < 0 || GD.Load<AudioStream>(Songs.Path(id)) is not { } s) return false;
            Fade(); Begin(id, s); closing = true; heat = 0; return true;
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta; heat = Mathf.Max(0, heat - dt * .05f); if (old.Playing) { fade -= dt; if (fade <= 0) old.Stop(); else old.VolumeDb = Level + Mathf.LinearToDb(Mathf.Clamp(fade / 3.5f, .0001f, 1)); }
            if (Options.Music <= .001f) { if (now.Playing) now.Stop(); Playing = -1; closing = false; return; }
            var match = App.I.Match; if (match != seen)
            {
                // Beim Springen in einer Wiederholung entsteht dieselbe Partie neu: Dann läuft die Musik einfach weiter
                bool fresh = match != null && (seen == null || seen.W.Setup.Seed != match.W.Setup.Seed); seen = match; closing = false; next = -1; sea = match != null && match.W.Setup.Maritime; if (sea) turn = Array.FindIndex(Songs.List, s => s.mood == Songs.Mood.Sea);
                opening = fresh || opening && match != null; if (fresh) { Fade(); Playing = -1; pause = 3; calm = 0; mood = aim = Sky.Night > .5f ? Songs.Mood.Night : Songs.Mood.Day; }
            }
            bool battle = mood == Songs.Mood.Battle ? heat > .12f : heat > .8f; var want = match == null ? Songs.Mood.Title : battle ? Songs.Mood.Battle : Sky.Night > .5f ? Songs.Mood.Night : Songs.Mood.Day;
            int own = Own; if (own != whose) { whose = own; next = -1; }
            // Erst wechseln, wenn die Lage anhält; Menü und Kampf unterbrechen, Tag und Nacht warten auf das Ende des Stücks
            calm = want == aim ? calm + dt : 0; aim = want;
            if (!closing && want != mood && calm > (want == Songs.Mood.Battle ? 1.5f : 4)) { bool cut = want == Songs.Mood.Battle || mood == Songs.Mood.Battle || want == Songs.Mood.Title || mood == Songs.Mood.Title; mood = want; next = -1; if (cut) { Fade(); pause = want == Songs.Mood.Battle ? 0 : 3; } }
            if (Playing >= 0 && !now.Playing) { Playing = -1; pause = closing ? 10 : mood == Songs.Mood.Battle ? 1.5f : mood == Songs.Mood.Title ? 6 : (float)GD.RandRange(14.0, 32.0); closing = false; }
            if (match != null) for (int i = 0; i < Songs.List.Length; i++) if (Songs.List[i].mood == Songs.Mood.Battle) Fetch(i);
            if (next < 0) next = Choose(); if (next < 0) return; var s = Fetch(next); if (Playing >= 0 || (pause -= dt) > 0) return; if (s != null) { Begin(next, s); next = -1; } else if (shelf.ContainsKey(next)) next = -1;
        }
        void Begin(int id, AudioStream s) { now.Stream = s; now.VolumeDb = Level; now.Play(); Playing = last = id; }
        void Fade() { if (!now.Playing) return; (now, old) = (old, now); now.Stop(); fade = 3.5f; Playing = -1; }
        /// <summary>Das Stück des eigenen Volkes; im Menü das des Volkes, dessen Dorf dort zu sehen ist.</summary>
        int Own { get { int f = seen != null ? (int)seen.W.Players[seen.Me].Faction : App.I.Town is { } t ? (int)t : -1; return f >= 0 && f < Songs.Anthems.Length ? Songs.Anthems[f] : -1; } }
        bool Lost(int id) => shelf.TryGetValue(id, out var s) && s == null;
        /// <summary>Ob ein Stück jetzt an die Reihe kommen darf; an der Küste gehört das Seestück zum Tag.</summary>
        bool Fits(int id, int own)
        {
            var m = Songs.List[id].mood; if (Lost(id)) return false; if (m == mood || sea && m == Songs.Mood.Sea && mood == Songs.Mood.Day) return true;
            return id == own && (mood == Songs.Mood.Title ? last >= 0 : m == Songs.Mood.Folk && (mood == Songs.Mood.Day || mood == Songs.Second(id)));
        }
        /// <summary>Nächstes Stück zur Stimmung, reihum und möglichst nicht dasselbe zweimal; das erste einer Partie ist das des eigenen Volkes.</summary>
        int Choose()
        {
            int n = Songs.List.Length, own = Own; if (opening && (mood == Songs.Mood.Day || mood == Songs.Mood.Night)) { opening = false; if (own >= 0 && !Lost(own)) { if (!sea) turn = own + 1; return own; } }
            for (int i = 0; i < n * 2; i++) { int k = (turn + i) % n; if (Fits(k, own) && (k != last || i >= n)) { turn = k + 1; return k; } } return -1;
        }
        /// <summary>Holt ein Stück. Beim ersten Mal wird es im Hintergrund geladen und ist erst etwas später da; bleibt es aus, wird es übergangen.</summary>
        AudioStream Fetch(int id)
        {
            if (shelf.TryGetValue(id, out var s)) return s; string path = Songs.Path(id); if (asked.Add(id) && ResourceLoader.LoadThreadedRequest(path) == Error.Ok) return null;
            switch (ResourceLoader.LoadThreadedGetStatus(path))
            {
                case ResourceLoader.ThreadLoadStatus.InProgress: return null;
                case ResourceLoader.ThreadLoadStatus.Loaded: return shelf[id] = ResourceLoader.LoadThreadedGet(path) as AudioStream;
                default: GD.PushWarning("Musikstück fehlt: " + path); return shelf[id] = null;
            }
        }
    }
}

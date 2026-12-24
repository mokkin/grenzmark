using System;
using System.Threading;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Hintergrundmusik. Wählt Stücke passend zu Tageszeit und Lage, blendet weich über und lässt zwischen zwei Stücken Ruhe.
    /// Das jeweils nächste Stück wird im Hintergrund errechnet; im Speicher liegen höchstens das laufende, das nächste und die Kampfmusik.
    /// </summary>
    sealed partial class Music : Node
    {
        public static Music I;
        sealed class Piece { public int Id; public byte[] Data; }
        AudioStreamPlayer now, old;
        volatile Piece ready, war; volatile bool busy; volatile int failed;      // war: Kampfmusik liegt bereit, denn ein Angriff wartet nicht
        Songs.Mood mood = Songs.Mood.Title; Songs.Mood aim = Songs.Mood.Title;
        int last = -1, turn; float pause = .4f, heat, calm, fade;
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

        public override void _Process(double delta)
        {
            float dt = (float)delta; bool off = Options.Music <= .001f; heat = Mathf.Max(0, heat - dt * .05f);
            if (old.Playing) { fade -= dt; if (fade <= 0) old.Stop(); else old.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(fade / 3.5f, .0001f, 1)); }
            if (off) { if (now.Playing) now.Stop(); Playing = -1; ready = null; return; }
            var match = App.I.Match; bool battle = mood == Songs.Mood.Battle ? heat > .12f : heat > .8f;
            var want = match == null ? Songs.Mood.Title : battle ? Songs.Mood.Battle : Sky.Night > .5f ? Songs.Mood.Night : Songs.Mood.Day;
            // Erst wechseln, wenn die Lage anhält; Menü und Kampf unterbrechen, Tag und Nacht warten auf das Ende des Stücks
            calm = want == aim ? calm + dt : 0; aim = want;
            if (want != mood && calm > (want == Songs.Mood.Battle ? 1.5f : 4)) { bool cut = want == Songs.Mood.Battle || mood == Songs.Mood.Battle || want == Songs.Mood.Title || mood == Songs.Mood.Title; mood = want; if (ready != null && Songs.List[ready.Id].mood != mood) ready = null; if (cut) { Fade(); pause = want == Songs.Mood.Battle ? 0 : 3; } }
            if (Playing >= 0 && !now.Playing) { Playing = -1; pause = mood == Songs.Mood.Battle ? 1.5f : mood == Songs.Mood.Title ? 6 : (float)GD.RandRange(14.0, 32.0); }
            if (mood == Songs.Mood.Battle && ready == null && war != null) ready = war;
            if (!busy && failed < 5) { if (ready == null && mood != Songs.Mood.Battle) Compose(Choose()); else if (war == null) Compose(Array.FindIndex(Songs.List, s => s.mood == Songs.Mood.Battle)); }
            if (Playing >= 0 || (pause -= dt) > 0 || ready == null) return;
            var p = ready; ready = null; if (Songs.List[p.Id].mood != mood) return;
            now.Stream = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Tones.Rate, Stereo = true, Data = p.Data }; now.VolumeDb = 0; now.Play(); Playing = last = p.Id;
        }
        void Fade() { if (!now.Playing) return; (now, old) = (old, now); now.Stop(); fade = 3.5f; Playing = -1; }
        int Choose()
        {
            int n = Songs.List.Length; for (int i = 0; i < n * 2; i++) { int k = (turn + i) % n; if (Songs.List[k].mood == mood && (k != last || i >= n)) { turn = k + 1; return k; } }
            return 0;
        }
        void Compose(int id)
        {
            busy = true;
            new Thread(() =>
            {
                try { var f = Songs.Render(id); var d = new byte[f.Length * 2]; for (int k = 0; k < f.Length; k++) { short q = (short)(f[k] * 32767); d[k * 2] = (byte)q; d[k * 2 + 1] = (byte)(q >> 8); } var p = new Piece { Id = id, Data = d }; if (Songs.List[id].mood == Songs.Mood.Battle) war = p; else ready = p; }
                catch (Exception e) { failed++; GD.PushWarning($"Musikstück {id}: {e.Message}"); }     // lieber Stille als ein beendetes Spiel
                finally { busy = false; }
            }) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Musik" }.Start();
        }
    }
}

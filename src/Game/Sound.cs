global using Sfx = Grenzmark.Art.Sfx;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Godot;
using Grenzmark.Art;

namespace Grenzmark.Game
{
    /// <summary>
    /// Spielt die in <see cref="Tones"/> errechneten Geräusche und die eingespielten Signale ab. Geschehen auf der Karte klingt aus der Richtung, in der es zu sehen ist,
    /// und wird mit dem Abstand der Kamera dumpfer; ein Begrenzer am Ausgang verhindert, dass große Schlachten übersteuern.
    /// </summary>
    sealed partial class Sound : Node
    {
        public static Sound I;
        const int Sides = 7;        // Richtungen von ganz links bis ganz rechts
        sealed class Voice { public AudioStreamPlayer Player; public Sfx Kind; public ulong Began; public float Loud; }
        readonly Dictionary<Sfx, AudioStream[]> clips = new Dictionary<Sfx, AudioStream[]>();
        readonly ConcurrentQueue<(Sfx s, int v, byte[] d)> made = new ConcurrentQueue<(Sfx, int, byte[])>();
        readonly Dictionary<Sfx, ulong> last = new Dictionary<Sfx, ulong>();
        readonly Dictionary<Sfx, int> previous = new Dictionary<Sfx, int>();
        readonly List<Voice> pool = new List<Voice>();
        AudioEffectLowPassFilter air;
        volatile bool stop;
        int left;
        /// <summary>Alle Fassungen sind errechnet.</summary>
        public bool Complete => left == 0;

        public override void _Ready()
        {
            I = this; Buses();
            for (int i = 0; i < 28; i++) { var p = new AudioStreamPlayer(); AddChild(p); pool.Add(new Voice { Player = p }); }
            // Bedienung und Häufiges zuerst: Fassung 0 von allem, dann der Rest. Rechnet im Hintergrund und erst nach den Oberflächen, das Menü wartet nicht darauf.
            var jobs = new ConcurrentQueue<(Sfx, int)>(); foreach (Sfx s in Enum.GetValues(typeof(Sfx))) clips[s] = new AudioStream[Tones.Variants(s)];
            for (int v = 0; v < 16; v++) foreach (var c in clips) if (v < c.Value.Length) { jobs.Enqueue((c.Key, v)); left++; }
            // Signale spielt die Kapelle; Sieg und Niederlage erklingen hier nur, wenn die Musik abgeschaltet ist
            foreach (var (tone, file, takes) in Songs.Calls) { clips[tone] = new AudioStream[takes]; for (int v = 0; v < takes; v++) clips[tone][v] = GD.Load<AudioStream>(Songs.Path(file, v)); }
            for (int i = 0; i < Songs.List.Length; i++) if (Songs.List[i].mood is Songs.Mood.Win or Songs.Mood.Lose) clips[Songs.List[i].mood == Songs.Mood.Win ? Sfx.Win : Sfx.Lose] = new[] { GD.Load<AudioStream>(Songs.Path(i)) };
            for (int i = 0; i < Math.Clamp(System.Environment.ProcessorCount - 1, 1, 4); i++)
                Fabrics.Later(() =>
                {
                    Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
                    while (!stop && jobs.TryDequeue(out var j))
                    {
                        // Ein misslungener Ton darf nie das Spiel beenden: noch einmal rechnen, sonst bleibt er stumm
                        float[] f = null; for (int go = 0; go < 3 && f == null; go++) try { f = Tones.Render(j.Item1, j.Item2); } catch (Exception e) { GD.PushWarning($"Geräusch {j.Item1} {j.Item2}: {e.Message}"); }
                        f ??= new float[2]; var d = new byte[f.Length * 2];
                        for (int k = 0; k < f.Length; k++) { short q = (short)(f[k] * 32767); d[k * 2] = (byte)q; d[k * 2 + 1] = (byte)(q >> 8); }
                        made.Enqueue((j.Item1, j.Item2, d));
                    }
                });
        }
        public override void _ExitTree() => stop = true;
        public override void _Process(double delta)
        {
            while (made.TryDequeue(out var m)) { clips[m.s][m.v] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Tones.Rate, Stereo = true, Data = m.d }; left--; }
        }

        void Buses()
        {
            int Bus(string name, string to) { int b = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(b, name); AudioServer.SetBusSend(b, to); return b; }
            AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -.6f, Release = .18f });
            int world = Bus("Karte", "Master"); air = new AudioEffectLowPassFilter { CutoffHz = 18000, Resonance = .5f, Db = AudioEffectFilter.FilterDB.Filter6Db }; AudioServer.AddBusEffect(world, air);
            // Drückt dichtes Getümmel sanft zusammen, damit einzelne Schläge erkennbar bleiben.
            AudioServer.AddBusEffect(world, new AudioEffectCompressor { Threshold = -17, Ratio = 3, Gain = 8, AttackUs = 6000, ReleaseMs = 220 });
            for (int i = 0; i < Sides; i++) { int b = Bus("Karte" + i, "Karte"); AudioServer.AddBusEffect(b, new AudioEffectPanner { Pan = (i / (Sides - 1f) * 2 - 1) * .75f }); }
        }

        float until = 3, swell = 1, cry = 4;
        /// <summary>
        /// Vereinzelte Tierstimmen, dazu die Luft zwischen Kamera und Boden: von weit oben klingt alles dumpfer.
        /// Am Meer (shore = Anteil Wasser im Bild, side = wo es liegt) laufen Wellen auf und Möwen rufen.
        /// </summary>
        public void Nature(float dt, float distance, float shore = 0, float side = 0)
        {
            if (shore > .04f)
            {
                float near = Util.Clamp01(24 / distance), surf = Mathf.Min(1, shore * 5) * (1 - .55f * Util.Clamp01((shore - .55f) / .45f));       // draußen auf See ruhiger als am Strand
                if ((swell -= dt) <= 0) { swell = (float)GD.RandRange(2.6, 5.2); Play(Sfx.Waves, near * surf * (float)GD.RandRange(.5, .85), side * .7f + (float)GD.RandRange(-.25, .25), true); }
                if ((cry -= dt) <= 0) { cry = (float)GD.RandRange(6.0, 17.0); if (Sky.Night < .5f) Play(Sfx.Gull, near * (float)GD.RandRange(.35, .8), (float)GD.RandRange(-.9, .9), true); }
            }
            air.CutoffHz = Mathf.Lerp(17000, 3800, Util.Clamp01((distance - 10) / 42));
            if ((until -= dt) > 0) return; bool dark = Sky.Night > .55f;
            until = (float)GD.RandRange(dark ? 2.2 : 4, dark ? 4.5 : 12); Play(dark ? Sfx.Cricket : Sfx.Chirp, Util.Clamp01(18 / distance), (float)GD.RandRange(-.9, .9), true);
        }

        static int Most(Sfx s) => s switch { Sfx.Peal or Sfx.Chant or Sfx.Handbell or Sfx.Horn or Sfx.Fanfare or Sfx.Tocsin or Sfx.Knell or Sfx.Sermon => 1, Sfx.Clash => 6, Sfx.Bow or Sfx.Musket => 5, Sfx.Chop or Sfx.Dig => 4, Sfx.Boulder or Sfx.Cannon or Sfx.Death => 4, Sfx.Creak or Sfx.Waves or Sfx.Timber or Sfx.Oars or Sfx.Splash or Sfx.Mallet => 3, _ => 2 };
        /// <summary>side: -1 links bis 1 rechts; world: Geschehen auf der Karte statt Meldung.</summary>
        public void Play(Sfx s, float volume = 1, float side = 0, bool world = false)
        {
            if (volume < .03f) return;
            ulong now = Time.GetTicksMsec(); if (last.TryGetValue(s, out ulong l) && now - l < (s == Sfx.Alarm ? 10000u : 45u)) return;
            var set = clips[s]; int n = set.Length, v = (int)(GD.Randi() % n); previous.TryGetValue(s, out int before); if (n > 1 && v == before - 1) v = (v + 1) % n;
            for (int i = 0; i < n && set[v] == null; i++) v = (v + 1) % n; if (set[v] == null) return;
            // Freien Platz suchen; sonst weicht das leiseste, älteste Geräusch.
            Voice free = null, weak = null; int same = 0; Voice oldest = null;
            foreach (var p in pool) { if (!p.Player.Playing) { free ??= p; continue; } if (p.Kind == s) { same++; if (oldest == null || p.Began < oldest.Began) oldest = p; } if (weak == null || p.Loud / (1 + (now - p.Began) * .002f) < weak.Loud / (1 + (now - weak.Began) * .002f)) weak = p; }
            if (same >= Most(s)) { if (now - oldest.Began < 140) return; free = oldest; }
            free ??= weak; last[s] = now; previous[s] = v + 1; free.Kind = s; free.Began = now; free.Loud = volume; var a = free.Player;
            a.Stream = set[v]; a.Bus = world ? "Karte" + (int)Mathf.Round((Mathf.Clamp(side, -1, 1) + 1) * .5f * (Sides - 1)) : "Master"; a.VolumeDb = Mathf.LinearToDb(volume) - (world && same > 1 ? same * .5f : 0);
            a.PitchScale = s >= Sfx.Built && s <= Sfx.Lose || s == Sfx.Order || s == Sfx.Chat || s >= Sfx.Tavern && s <= Sfx.Gloom || s == Sfx.Peal || s == Sfx.Chant || s >= Sfx.Horn && s <= Sfx.Knell || s == Sfx.Signal ? 1 : (float)GD.RandRange(.95, 1.05); a.Play();
        }
    }
}

using System;
using System.Collections.Generic;
using Godot;

namespace Grenzmark.Game
{
    enum Sfx { Click, Order, Chop, Dig, Clash, Bow, Boulder, Death, Collapse, Built, Ready, Research, Alarm, Capture, Win, Lose, Denied, Chat, Cannon, Bleat, Grunt, Chirp, Cricket }

    /// <summary>Alle Geräusche werden beim Start berechnet; es gibt keine Audiodateien.</summary>
    sealed partial class Sound : Node
    {
        public static Sound I;
        const int Rate = 32000;
        readonly Dictionary<Sfx, AudioStreamWav> clips = new Dictionary<Sfx, AudioStreamWav>();
        readonly Dictionary<Sfx, ulong> last = new Dictionary<Sfx, ulong>();
        readonly List<AudioStreamPlayer> pool = new List<AudioStreamPlayer>();
        int next;
        uint noise = 12345;

        float N() { noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; return noise / 2147483648f - 1; }
        void Make(Sfx id, float len, Func<float, float> f)
        {
            int n = (int)(len * Rate); var d = new byte[n * 2];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; short v = (short)(Mathf.Clamp(f(t), -1f, 1f) * Mathf.Min(1f, (n - i) / 300f) * 32000);
                d[i * 2] = (byte)v; d[i * 2 + 1] = (byte)(v >> 8);
            }
            clips[id] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false, Data = d };
        }
        static float Sin(float f, float t) => Mathf.Sin(2 * Mathf.Pi * f * t);
        static float Env(float t, float k) => Mathf.Exp(-t * k);
        /// <summary>Einfacher Hornton aus Obertönen.</summary>
        static float Horn(float f, float t, float len) { if (t < 0 || t > len) return 0; float e = Mathf.Min(1, t * 18) * Mathf.Min(1, (len - t) * 10); return e * (.5f * Sin(f, t) + .25f * Sin(2 * f, t) + .14f * Sin(3 * f, t) + .07f * Sin(4 * f, t)); }
        static float Pluck(float f, float t) => t < 0 ? 0 : Env(t, 6) * (.6f * Sin(f, t) + .25f * Sin(2.01f * f, t) + .1f * Sin(3.98f * f, t));

        public override void _Ready()
        {
            I = this;
            for (int i = 0; i < 16; i++) { var s = new AudioStreamPlayer(); AddChild(s); pool.Add(s); }
            float lp = 0;
            Make(Sfx.Click, .06f, t => .4f * Sin(900, t) * Env(t, 80));
            Make(Sfx.Order, .16f, t => .35f * (Pluck(520, t) + Pluck(780, t - .05f)));
            Make(Sfx.Chop, .14f, t => .5f * N() * Env(t, 60) + .4f * Sin(190, t) * Env(t, 40));
            Make(Sfx.Dig, .16f, t => .25f * N() * Env(t, 90) + .3f * Sin(1750, t) * Env(t, 45) + .15f * Sin(2630, t) * Env(t, 60));
            Make(Sfx.Clash, .3f, t => .2f * N() * Env(t, 50) + .2f * (Sin(1230, t) + Sin(1877, t) + .6f * Sin(3120, t)) * Env(t, 16));
            Make(Sfx.Bow, .22f, t => { lp += (N() - lp) * .35f; return .5f * lp * Env(t, 14) + .25f * Sin(240 - 300 * t, t) * Env(t, 30); });
            Make(Sfx.Boulder, .7f, t => { lp += (N() - lp) * .08f; return 1.6f * lp * Env(t, 6) + .5f * Sin(60, t) * Env(t, 7); });
            Make(Sfx.Death, .35f, t => .35f * Sin(260 - 330 * t, t) * Env(t, 7) + .1f * N() * Env(t, 12));
            Make(Sfx.Collapse, 1.5f, t => { lp += (N() - lp) * .1f; return 1.8f * lp * Env(t, 2.6f) * (.6f + .4f * Sin(9, t)); });
            Make(Sfx.Built, .6f, t => .4f * (Pluck(392, t) + Pluck(523, t - .12f) + Pluck(659, t - .24f)));
            Make(Sfx.Ready, .3f, t => .4f * (Pluck(440, t) + Pluck(660, t - .08f)));
            Make(Sfx.Research, 1f, t => .35f * (Pluck(330, t) + Pluck(415, t - .12f) + Pluck(494, t - .24f) + Pluck(659, t - .36f)));
            Make(Sfx.Alarm, .9f, t => .7f * (Horn(233, t, .35f) + Horn(233, t - .42f, .45f)));
            Make(Sfx.Capture, 1.1f, t => .6f * (Horn(196, t, .3f) + Horn(294, t - .3f, .75f)));
            Make(Sfx.Win, 2.4f, t => .5f * (Horn(262, t, .4f) + Horn(330, t - .4f, .4f) + Horn(392, t - .8f, .4f) + Horn(523, t - 1.2f, 1.1f) + .6f * Horn(330, t - 1.2f, 1.1f)));
            Make(Sfx.Lose, 2.2f, t => .5f * (Horn(262, t, .6f) + Horn(233, t - .6f, .6f) + Horn(175, t - 1.2f, .95f)));
            Make(Sfx.Denied, .2f, t => .3f * Mathf.Sign(Sin(150, t)) * Env(t, 16));
            Make(Sfx.Cannon, 1.3f, t => { lp += (N() - lp) * .16f; return 2.2f * lp * Env(t, 5) + .8f * Sin(74 - 26 * t, t) * Env(t, 5) + .5f * N() * Env(t, 55); });
            Make(Sfx.Bleat, .55f, t => { float f = 520 + 26 * Sin(8.5f, t); return .22f * (Sin(f, t) + .7f * Sin(2 * f, t) + .5f * Sin(3 * f, t)) * Mathf.Min(1, t * 25) * Mathf.Min(1, (.55f - t) * 9) * (.7f + .3f * Sin(8.5f, t)); });
            Make(Sfx.Grunt, .3f, t => { lp += (N() - lp) * .12f; return (1.1f * lp + .3f * Sin(92, t)) * Mathf.Min(1, t * 30) * Env(t, 8) * (.6f + .4f * Sin(27, t)); });
            Make(Sfx.Chirp, .7f, t => { float v = 0; for (int i = 0; i < 4; i++) { float q = t - i * .15f; if (q > 0 && q < .09f) v += Sin(3100 + 900 * Mathf.Sin(q * 70 + i), q) * Mathf.Sin(q / .09f * Mathf.Pi); } return .16f * v; });
            Make(Sfx.Cricket, .9f, t => .07f * Sin(4300, t) * Mathf.Max(0, Sin(24, t)) * Mathf.Max(0, Sin(2.2f, t)));
            Make(Sfx.Chat, .15f, t => .3f * Pluck(990, t));
        }
        float until = 3;
        /// <summary>Vereinzelte Vogelrufe am Tag, Grillen bei Nacht.</summary>
        public void Nature(float dt, float distance)
        {
            if ((until -= dt) > 0) return; bool dark = Sky.Night > .55f;
            until = (float)GD.RandRange(dark ? 1.2 : 2.5, dark ? 3 : 8); Play(dark ? Sfx.Cricket : Sfx.Chirp, .5f * Util.Clamp01(18 / distance));
        }
        public void Play(Sfx s, float volume = 1)
        {
            if (volume < .03f) return;
            last.TryGetValue(s, out ulong l);
            ulong now = Time.GetTicksMsec();
            if (last.ContainsKey(s) && now - l < (s == Sfx.Alarm ? 10000u : 60u)) return;
            last[s] = now;
            var a = pool[next++ % pool.Count];
            a.Stream = clips[s]; a.VolumeDb = Mathf.LinearToDb(volume); a.PitchScale = (float)GD.RandRange(.94, 1.06); a.Play();
        }
    }
}

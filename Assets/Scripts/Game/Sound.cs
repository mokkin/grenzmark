using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grenzmark.Game
{
    enum Sfx { Click, Order, Chop, Dig, Clash, Bow, Boulder, Death, Collapse, Built, Ready, Research, Alarm, Capture, Win, Lose, Denied, Chat }

    /// <summary>Alle Geräusche werden beim Start berechnet; es gibt keine Audiodateien.</summary>
    sealed class Sound : MonoBehaviour
    {
        public static Sound I;
        const int Rate = 32000;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<Sfx, float> last = new Dictionary<Sfx, float>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;
        uint noise = 12345;

        float N() { noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; return noise / 2147483648f - 1; }
        void Make(Sfx id, float len, Func<float, float> f)
        {
            int n = (int)(len * Rate); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)Rate; d[i] = Mathf.Clamp(f(t), -1, 1) * Mathf.Min(1, (n - i) / 300f); }
            var c = AudioClip.Create(id.ToString(), n, 1, Rate, false); c.SetData(d, 0); clips[id] = c;
        }
        static float Sin(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Env(float t, float k) => Mathf.Exp(-t * k);
        /// <summary>Einfacher Hornton aus Obertönen.</summary>
        static float Horn(float f, float t, float len) { if (t < 0 || t > len) return 0; float e = Mathf.Min(1, t * 18) * Mathf.Min(1, (len - t) * 10); return e * (.5f * Sin(f, t) + .25f * Sin(2 * f, t) + .14f * Sin(3 * f, t) + .07f * Sin(4 * f, t)); }
        static float Pluck(float f, float t) => t < 0 ? 0 : Env(t, 6) * (.6f * Sin(f, t) + .25f * Sin(2.01f * f, t) + .1f * Sin(3.98f * f, t));

        void Awake()
        {
            I = this;
            for (int i = 0; i < 16; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; pool.Add(s); }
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
            Make(Sfx.Chat, .15f, t => .3f * Pluck(990, t));
        }
        public void Play(Sfx s, float volume = 1)
        {
            if (volume < .03f) return;
            last.TryGetValue(s, out float l);
            if (Time.unscaledTime - l < (s == Sfx.Alarm ? 10 : .06f)) return;
            last[s] = Time.unscaledTime;
            var a = pool[next++ % pool.Count];
            a.clip = clips[s]; a.volume = volume; a.pitch = UnityEngine.Random.Range(.94f, 1.06f); a.Play();
        }
    }
}

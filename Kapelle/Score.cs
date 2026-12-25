using System;
using System.Collections.Generic;

namespace Grenzmark.Kapelle
{
    /// <summary>Ton: Höhe in Halbtönen (a4 = 69), Beginn und Länge in Achteln, dazu Zeichen für die Ausführung.</summary>
    public struct Note { public int Key; public float At, Len; public string Marks; public bool Has(char c) { return Marks != null && Marks.IndexOf(c) >= 0; } }
    /// <summary>Akkord: Töne über c und Basston.</summary>
    public struct Chord { public int Root, Third, Fifth, Bass; /// <summary>Nur Grundton und Quinte: Bordun, über dem die Melodie frei läuft.</summary>
        public bool Open => Third == Fifth; public bool Holds(int key) { int k = ((key % 12) + 12) % 12; return k == Root || k == Third || k == Fifth; } }

    /// <summary>Abschnitt eines Stücks: Melodie mit je einem Akkord im Takt, dazu auf Wunsch Unterstimme, Bass und ausgezierte Melodie.</summary>
    public sealed class Part
    {
        public readonly string Tune, Alto, Bass, Vary; public readonly Chord[] Chords; public readonly float Length;
        public Part(string chords, string tune, string alto = null, string bass = null, string vary = null)
        { Tune = tune; Alto = alto; Bass = bass; Vary = vary ?? tune; Score.Read(tune, out Length); var c = chords.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); Chords = new Chord[c.Length]; for (int i = 0; i < c.Length; i++) Chords[i] = Score.Chord(c[i]); }
        /// <summary>Alle ausgeschriebenen Stimmen mit Namen, für die Prüfung.</summary>
        public IEnumerable<(string name, string text)> Voices() { yield return ("Melodie", Tune); if (Vary != Tune) yield return ("Auszierung", Vary); if (Alto != null) yield return ("Unterstimme", Alto); if (Bass != null) yield return ("Bass", Bass); }
    }

    /// <summary>
    /// Notenschrift der Stücke: "d5.3 e5.1 -.2" heißt Ton, Oktave, Länge in Achteln; '-' ist eine Pause, '|' nur zum Lesen, '#' und 'b' nach dem Buchstaben
    /// sind Vorzeichen. Hinter der Länge stehen Zeichen: ~ gebunden zum nächsten Ton, ' kurz, &gt; betont, ^ Vorschlag von oben, _ Vorschlag von unten,
    /// * Mordent, % Pralltriller, + Triller, &amp; Doppelschlag, . neu angesetzt.
    /// </summary>
    public static partial class Score
    {
        public static List<Note> Read(string text, out float length)
        {
            var l = new List<Note>(); float at = 0;
            foreach (var w in text.Split(new[] { ' ', '|', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int dot = w.IndexOf('.'), end = dot + 1; while (end < w.Length && (char.IsDigit(w[end]) || w[end] == '.' && end + 1 < w.Length && char.IsDigit(w[end + 1]))) end++;
                float len = float.Parse(w.Substring(dot + 1, end - dot - 1), System.Globalization.CultureInfo.InvariantCulture); if (w[0] != '-') l.Add(new Note { Key = Tone(w.Substring(0, dot - 1)) + 12 * (w[dot - 1] - '0' + 1), At = at, Len = len, Marks = w.Substring(end) }); at += len;
            }
            length = at; return l;
        }
        /// <summary>Ton ohne Oktave: "d", "f#", "bb" als Halbtöne über c.</summary>
        public static int Tone(string s) { int k; switch (char.ToLowerInvariant(s[0])) { case 'c': k = 0; break; case 'd': k = 2; break; case 'e': k = 4; break; case 'f': k = 5; break; case 'g': k = 7; break; case 'a': k = 9; break; case 'b': k = 11; break; default: throw new ArgumentException("Ton " + s); } if (s.Length > 1) k += s[1] == '#' ? 1 : s[1] == 'b' ? -1 : 0; return (k + 12) % 12; }
        /// <summary>Name eines Tons mit Oktave, Umkehrung von Read.</summary>
        public static string Name(int key) { return "c c# d eb e f f# g g# a bb b".Split(' ')[key % 12] + (key / 12 - 1); }
        /// <summary>Akkord wie "Dm", "C", "Bb", "F#m", "G5" (ohne Terz) oder "C/e" (Bass e).</summary>
        public static Chord Chord(string s)
        {
            var c = new Chord(); int slash = s.IndexOf('/'); string body = slash < 0 ? s : s.Substring(0, slash); int cut = body.Length > 1 && (body[1] == '#' || body[1] == 'b') ? 2 : 1; c.Root = Tone(body.Substring(0, cut)); string kind = body.Substring(cut);
            c.Fifth = (c.Root + 7) % 12; c.Third = kind == "5" ? c.Fifth : (c.Root + (kind == "m" ? 3 : 4)) % 12; c.Bass = slash < 0 ? c.Root : Tone(s.Substring(slash + 1)); return c;
        }
    }
}

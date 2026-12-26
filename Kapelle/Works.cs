using System;
using System.Collections.Generic;
using System.Linq;

namespace Grenzmark.Kapelle
{
    /// <summary>Die Bühne: Hier holt sich jedes Stück seine Musiker. Pegel in dB gegenüber der Hauptstimme.</summary>
    sealed class Stage
    {
        public readonly Ensemble E; public Stage(Ensemble e) { E = e; }
        public Picker Lute(float gain, float angle = -22, int top = 69) => E.Add(new Picker("Laute", Bank.Lute, angle, 2.6f, gain, true, 2.2f, .05f, 38, top, 7));
        public Picker Harp(float gain, float angle = 34, int low = 36, int top = 76) => E.Add(new Picker("Harfe", Bank.Harp, angle, 3.4f, gain, false, 0, .4f, low, top, 14));
        public Picker Cittern(float gain, float angle = 30) => E.Add(new Picker("Cister", Bank.Cittern, angle, 2.8f, gain, true, 0, .035f, 50, 74, 7, -2));
        public Picker Psaltery(float gain, float angle = 40) => E.Add(new Picker("Psalter", Bank.Psaltery, angle, 3.6f, gain, false, 0, .5f, 69, 88, 10, -3));
        public Picker Pluck(float gain, float angle = 22) => E.Add(new Picker("Bassgambe gezupft", Bank.ViolPluck, angle, 3, gain - 1.5f, false, 0, .12f, 34, 60, 6));
        public Picker Spikes(float gain, float angle = 26) => E.Add(new Picker("Celli kurz", Bank.CelliShort, angle, 4.2f, gain, false, 0, .05f, 36, 60, 20));
        public Singer Fiddle(float gain, float angle = -10, float far = 3) => E.Add(new Singer("Fidel", Bank.Fiddle, Touch.Bow, angle, far, gain) { Brief = Bank.FiddleShort });
        public Singer Viol(float gain, float angle = 24) => E.Add(new Singer("Gambe", Bank.Viol, Touch.Bow, angle, 3.4f, gain - 2, Bank.ViolSoft, 6));
        public Singer Celli(float gain, float angle = 28) => E.Add(new Singer("Celli", Bank.Celli, Touch.Bow, angle, 4.8f, gain - 2, null, 22));
        public Singer Violas(float gain, float angle = -30) => E.Add(new Singer("Bratschen", Bank.Violas, Touch.Bow, angle, 4.8f, gain, null, 24));
        public Singer Psalter(float gain, float angle = -14) => E.Add(new Singer("Streichpsalter", Bank.BowedPsaltery, new Touch { Gap = .01f, Fall = .35f, Tie = .06f, Flex = .7f, Belly = 2, Pairs = .3f }, angle, 4, gain, null, 8));
        public Singer Flute(float gain, float angle = 12, float far = 3) => E.Add(new Singer("Altflöte", Bank.Alto, Touch.Breath, angle, far, gain, Bank.AltoWarm) { Brief = Bank.AltoShort });
        public Singer Tenor(float gain, float angle = 10, float far = 3) => E.Add(new Singer("Tenorflöte", Bank.Tenor, Touch.Breath, angle, far, gain));
        public Singer Soprano(float gain, float angle = 16, float far = 4) => E.Add(new Singer("Sopranflöte", Bank.Soprano, Touch.Breath, angle, far, gain));
        public Singer Bass(float gain, float angle = 18, float far = 3.2f) => E.Add(new Singer("Bassflöte", Bank.Bass, Touch.Breath, angle, far, gain));
        public Singer Horn(float gain, float angle = 24, float far = 6.5f) => E.Add(new Singer("Horn", Bank.Horn, Touch.Brass, angle, far, gain, null, 8));
        public Singer Sackbut(float gain, float angle = -26, float far = 6) => E.Add(new Singer("Posaune", Bank.Sackbut, Touch.Brass, angle, far, gain, null, 8));
        public Singer Organ(float gain, float angle = 0, float far = 7) => E.Add(new Singer("Orgelpositiv", Bank.Organ, Touch.Pipes, angle, far, gain - 2, null, 30));
        public Singer Pipe(float gain, float angle = -6, float far = 4.5f) => E.Add(new Singer("Sackpfeife", Bank.Pipe, Touch.Bag, angle, far, gain));
        public Singer Hum(float gain, float angle = 4, float far = 4.5f) => E.Add(new Singer("Bordunpfeifen", Bank.PipeDrone, Touch.Bag, angle, far, gain, null, 10));
        /// <summary>Zurna, die Schalmei des Orients: eine Oboe mit weniger Grundton und viel mehr Schärfe; off verstimmt sie leicht gegen die anderen.</summary>
        public Singer Zurna(float gain, float angle = -10, float far = 4, float off = 0) => E.Add(new Singer("Zurna", Bank.Shawm, Touch.Reed, angle, far, gain) { Brief = Bank.ShawmShort, Off = off, Voice = new[] { Dsp.Biquad.Shelf(700, -6, false), Dsp.Biquad.Peak(1500, 3, 1), Dsp.Biquad.Peak(3000, 8, .8), Dsp.Biquad.Shelf(6500, 4, true) } });
        /// <summary>Boru, die gerade Trompete der Heermusik.</summary>
        public Singer Boru(float gain, float angle = 30, float far = 6.5f) => E.Add(new Singer("Boru", Bank.Trumpet, Touch.Brass, angle, far, gain, null, 6));
        /// <summary>Rahmentrommeln: D tief, d tief und leise, t gedämpft am Rand, T hell, s Handschlag.</summary>
        public Drummer Frame(float gain, float angle = 6) => E.Add(new Drummer("Rahmentrommeln", angle, 3.4f, gain - 2.5f, 16, ('D', new(Bank.FrameDeep, 0)), ('d', new(Bank.FrameDeep, -7)), ('t', new(Bank.FrameTap, -9, 0, false)), ('T', new(Bank.FrameHigh, -5)), ('s', new(Bank.FrameSlap, -5))));
        /// <summary>Schellentrommel und Schellenkranz: x Schlag, o Schütteln, b Schellen.</summary>
        public Drummer Jingles(float gain, float angle = 42) => E.Add(new Drummer("Schellen", angle, 3.8f, gain, 10, ('x', new(Bank.Tambourine.Where(t => t.Name.Contains("Hit")).ToList(), 0)), ('o', new(Bank.Tambourine.Where(t => t.Name.Contains("Shake")).ToList(), -5)), ('b', new(Bank.Bells, -4))));
        /// <summary>Heerpauken und Landsknechtstrommeln: O große Trommel, D und d tiefe, t hohe Trommel, r Wirbel.</summary>
        public Drummer War(float gain, float angle = 0) => E.Add(new Drummer("Kriegstrommeln", angle, 6, gain, 34, ('O', new(Bank.Great, 3)), ('D', new(Bank.Field, 0)), ('d', new(Bank.Field, -6)), ('t', new(Bank.FieldHigh, -5)), ('S', new(Bank.Snare, -3)), ('r', new(Bank.Snare, -6, 0, false))));
        /// <summary>Kesselpauken der Janitscharen: K und k die großen Kös auf a und d, e auf e; n und m die kleinen Nakkare auf e und a.</summary>
        public Drummer Kettles(float gain, float angle = 20) => E.Add(new Drummer("Kesselpauken", angle, 5.5f, gain, 26, ('K', new(Bank.Kettle(2), 2, -1.8f)), ('k', new(Bank.Kettle(3), -1, .5f)), ('e', new(Bank.Kettle(4), -1, -.4f)), ('n', new(Bank.Kettle(5), -9, 9.4f)), ('m', new(Bank.Kettle(4), -7, 4.6f)), ('r', new(Bank.Kettle(2), -9, -1.8f, false))));
        /// <summary>Zil, die Becken: Z ausklingend, z kurz.</summary>
        public Drummer Zil(float gain, float angle = 38) => E.Add(new Drummer("Becken", angle, 6, gain, 12, ('Z', new(Bank.Clash, 0)), ('z', new(Bank.ClashShort, -3))));
        /// <summary>Zimmerleute: k Klöpfel auf dem Balken, c Schlag auf die Bretter.</summary>
        public Drummer Timber(float gain, float angle = 8) => E.Add(new Drummer("Zimmerleute", angle, 3.2f, gain, 12, ('k', new(Bank.Block, -5, -10)), ('c', new(Bank.Box, 0, 3))));
        /// <summary>Handglocke am Tor.</summary>
        public Drummer Hand(float gain, float angle = -8) => E.Add(new Drummer("Handglocke", angle, 4, gain, 8, ('b', new(Bank.Hand, 0, -3)), ('B', new(Bank.Hand, 0, -5))));
        /// <summary>Ferne Glocke.</summary>
        public Picker Bell(float gain, float angle = -36) => E.Add(new Picker("Glocke", Bank.Chimes, angle, 11, gain, false, 0, 2.5f, 48, 76, 6, -5));
    }

    /// <summary>Besetzung und Aufbau der Stücke. Reihenfolge wie in Songs.List.</summary>
    static class Works
    {
        static readonly string[] Six = { "0 2 3 4 3 2", "0 3 2 4 3 2" }, Eight = { "0 2 3 4 1 3 4 3", "0 3 2 4 1 2 4 2" }, Waves = { "0 1 2 3 4 3 2 1", "0 1 2 4 3 2 3 1" }, Waves6 = { "0 1 2 4 3 2", "0 1 3 4 2 3" }, Calm8 = { "0 . 2 . 3 . 4 .", "0 . 3 . 2 . 4 ." }, Calm6 = { "0 . 2 . 4 .", "0 . 3 . 2 ." }, Jig = { "0 . 432 1 . 234", "0 . 234 1 . 432" }, March = { "0 . 234 . 1 . 432 2", "0 . 234 . 1 3 432 ." };
        static int[] Every(int bars, int four) => Enumerable.Range(0, bars / four + 1).Select(i => i * four).ToArray();

        public static (Ensemble e, Hall hall, float lufs) Arrange(int id)
        {
            var (bar, p) = Score.Piece(id); Part A = p[0], B = p.Length > 1 ? p[1] : null, C = p.Length > 2 ? p[2] : null;
            switch (id)
            {
                case 0:   // Laute allein, dann Flöte, Fidel, alle; zum Schluss wieder die Laute
                    {
                        var e = new Ensemble(101, .30f, bar, 60, "c d e f g a b", 1, null, 5); var s = new Stage(e); e.Swell(0, 12, -1.5f, -1).Swell(12, 28, -1, 0).Swell(28, 36, 0, .5f).Swell(36, 44, .5f, 2).Swell(44, 52, 2.5f, 1).Swell(52, 60, -1, -3);
                        var lute = s.Lute(-1.5f); lute.Pattern("Dm Dm C Dm", 0, -3, Six).Tune(A.Tune, 4).Pattern(A, 4, -8, "0 . 2 . 1 .", "0 . 2 . 3 .").Pattern(A, 12, -4.5f, Six).Pattern(B, 20, -4.5f, Six).Pattern(A, 28, -4.5f, Six).Pattern(B, 36, -4, "0 23 4 3 1 2", "0 23 4 2 1 3").Pattern(A, 44, -4, "0 23 4 3 1 2", "0 23 4 2 1 3").Tune(A.Vary, 52, -.5f).Pattern(A, 52, -8, "0 . 2 . 1 .", "0 . 2 . 3 .").Strike("D5", 60, -3);
                        var flute = s.Flute(0); flute.Play(A.Tune, 12).Play(A.Vary, 28).Play(B.Alto, 36, -2).Play(A.Vary, 44); var fiddle = s.Fiddle(0); fiddle.Play(B.Tune, 20).Play(A.Alto, 28, -3).Play(B.Vary, 36, 1).Play(A.Tune, 44, 1).Play(A.Alto, 52, -5); s.Fiddle(-4, -30, 4).Play(B.Tune, 36).Play(A.Alto, 44);
                        s.Viol(-5).Play(B.Bass, 20).Play(A.Bass, 28).Play(B.Bass, 36).Play(A.Bass, 44).Play(A.Bass, 52, -4); s.Harp(-8).Pattern(B, 20, 0, Calm6).Pattern(A, 28, 0, Waves6).Pattern(B, 36, 1, Waves6).Pattern(A, 44, 1, Waves6).Strike("D5", 60, -1);
                        s.Horn(-7).Play(B.Alto, 36, 0, -12).Play(A.Tune, 44, 0, -12); s.Celli(-7).Play(B.Bass, 36).Play(A.Bass, 44); s.Violas(-9).Play(B.Alto, 36).Play(A.Alto, 44); s.Frame(-9).Beat(20, 8, -5, "D..... D...d. | D...tt").Beat(28, 8, -3, "D...d. D..td. | D.t.dt").Beat(36, 16, 0, "D..td. D.t.dt | D.tDdt"); return (e, new Hall(13, 22, 9, 2.1f, .5f), -21);
                    }
                case 1:   // Harfe und Vogelruf, dann wachen die anderen auf
                    {
                        var e = new Ensemble(202, .345f, bar, 40, "g a b c d e f", 1, null, 5); var s = new Stage(e); e.Swell(0, 12, -1, 0).Swell(12, 28, 0, 1).Swell(28, 36, 1.5f, 1).Swell(36, 40, -1, -3);
                        var harp = s.Harp(-1); harp.Pattern("G G F G", 0, -3, Waves).Tune(A.Tune, 4, 0, 0, true).Pattern(A, 4, -6, Calm8).Pattern(B, 12, -5, Waves).Pattern(A, 20, -5, Waves).Pattern(B, 28, -5, Waves).Pattern("G C F G", 36, -4, Waves).Strike("G", 40, -2); var lute = s.Lute(-6); lute.Pattern(B, 12, 0, Calm8).Pattern(A, 20, 0, Eight).Pattern(B, 28, 0, Eight);
                        s.Flute(0, 14).Play(B.Tune, 12).Play(A.Vary, 20, 0, 12).Play(B.Alto, 28, -2); s.Fiddle(-.5f).Play(A.Alto, 20, -3.5f).Play(B.Vary, 28); s.Pluck(-7).Tune(B.Bass, 12).Tune(A.Bass, 20).Tune(B.Bass, 28).Tune(A.Bass, 36, -3); s.Soprano(-9, 44, 9).Play("-.3 d6.1^ b5.2 -.2 | -.5 d6.0.5 e6.0.5 d6.2* | -.8 | -.2 b5.1 d6.1^ b5.3 -.1", 0).Play("-.6 d6.0.5 e6.0.5 d6.1 | -.8 | -.8 | -.5 a5.1 f5.2", 8).Play("-.2 d6.1^ b5.2 -.3 | -.6 d6.0.5 e6.0.5 d6.1* | -.8 | -.8", 36);
                        s.Viol(-8).Play(A.Bass, 20).Play(B.Bass, 28); s.Tenor(-7, 34).Play(A.Tune, 36, -2); return (e, new Hall(11, 18, 8, 1.6f, .45f), -21);
                    }
                case 2:   // Tanz auf dem Markt
                    {
                        var e = new Ensemble(303, .178f, bar, 84, "d e f# g a b c", .12f, new[] { 1.05f, .97f, .98f }, 3) { Group = 3 }; var s = new Stage(e); e.Swell(0, 28, 0, 0).Swell(60, 64, -1, -1).Swell(64, 84, 0, 1.5f);
                        var drum = s.Frame(-6); drum.Beat(0, 4, 0, "D..t.t D.td.t | D.tdtt").Beat(4, 24, 0, "D..t.t D.td.t").Beat(28, 32, 1, "D.td.t D.tdtt D.td.t DttdtT").Beat(64, 20, 1.5f, "D.td.t D.tdtt D.td.t DttdtT | D.tdTT"); s.Jingles(-12).Beat(2, 26, 0, "x..o.. x.oo..").Beat(28, 32, 1, "x.ox.o x..x.o").Beat(64, 20, 2, "x.ox.o xoox.o");
                        var c = s.Cittern(-6); c.Pattern("D5 D5", 2, 0, Jig); var l = s.Lute(-8); void Round(Part q, int at) { c.Pattern(q, at, 0, Jig); l.Pattern(q, at, 0, "0 2 3 1 3 4", "0 2 4 1 4 3"); } foreach (var (q, at) in new[] { (A, 4), (A, 12), (B, 20), (C, 28), (C, 36), (A, 44), (B, 52), (C, 60), (A, 68), (B, 76) }) Round(q, at);
                        var pipe = s.Pipe(-1); pipe.Play(C.Tune, 28).Play(C.Vary, 36).Play(A.Tune, 44).Play(A.Vary, 68); s.Hum(-10).Drone(50, 28, 24, 0, 2).Drone(50, 68, 16, 0, 2); s.Fiddle(0).Play(A.Alto, 12, -2).Play(B.Tune, 20).Play(A.Vary, 44, -1).Play(B.Alto, 52, -2).Play(C.Vary, 60, 0, 12).Play(A.Vary, 68).Play(B.Vary, 76, 1); s.Fiddle(-3, -34, 3.6f).Play(C.Alto, 36).Play(C.Tune, 60).Play(A.Alto, 68).Play(B.Tune, 76);
                        s.Soprano(-2, 18, 3.4f).Play(A.Tune, 4).Play(A.Vary, 12).Play(C.Tune, 36, -2, 12).Play(B.Vary, 52).Play(B.Vary, 76); s.Pluck(-7).Tune(A.Bass, 12).Tune(B.Bass, 20).Tune(C.Bass, 28).Tune(C.Bass, 36).Tune(A.Bass, 44).Tune(B.Bass, 52).Tune(C.Bass, 60).Tune(A.Bass, 68).Tune(B.Bass, 76); return (e, new Hall(16, 24, 9, 1.1f, .32f), -19.5f);
                    }
                case 3:   // Flöte über Harfe, darüber ein Hauch Streichpsalter wie Licht zwischen Stämmen
                    {
                        var e = new Ensemble(404, .40f, bar, 34, "a b c d e f g", 1, new[] { 1f }, 6, new[] { 0, 2, 6, 10, 14, 18, 22, 26, 30 }); var s = new Stage(e); e.Swell(0, 10, -1.5f, -.5f).Swell(10, 18, 0, 0).Swell(18, 26, 0, 1).Swell(26, 34, 1.5f, -2);
                        s.Organ(-13).Drone(45, 0, 34, 0, 2).Drone(52, 1, 33, -2, 2); s.Harp(-5).Pattern("Am Am", 0, -1, Calm8).Pattern(A, 2, 0, Calm8).Pattern(B, 10, 0, Waves).Pattern(A, 18, 0, Waves).Pattern(B, 26, 0, Waves).Strike("A5", 34, 0); s.Psalter(-11, -30).Play(A.Tune, 2, 0, 12).Play(A.Alto, 18, 1, 12).Play(B.Tune, 26, 0, 12); s.Flute(-.5f, -8).Play(A.Tune, 2, 0, 12).Play(A.Alto, 18, -2, 12);
                        s.Tenor(0).Play(B.Tune, 10).Play(B.Alto, 26, -2); s.Fiddle(-.5f).Play(B.Alto, 10, -5).Play(A.Vary, 18, 0, -12).Play(B.Vary, 26); s.Viol(-6).Play(B.Bass, 10).Play(A.Bass, 18).Play(B.Bass, 26); s.Frame(-13).Beat(18, 16, 0, "D....... D.....d."); s.Lute(-10).Pattern(A, 18, 0, "0 . . 2 . 3 . 4").Pattern(B, 26, 0, "0 . . 2 . 3 . 4"); return (e, new Hall(15, 26, 12, 2.8f, .62f), -21.5f);
                    }
                case 4:   // Am Feuer: Laute und Fidel, ganz nah
                    {
                        var e = new Ensemble(505, .285f, bar, 58, "a b c d e f# g", 1, new[] { 1.03f, .98f, .99f }, 4, new[] { 0, 2, 6, 10, 14, 18, 22, 26, 30, 34, 38, 42, 46, 50, 54 }) { Group = 3 }; var s = new Stage(e); e.Swell(0, 18, -1, 0).Swell(18, 34, .5f, .5f).Swell(34, 50, .5f, 1.5f).Swell(50, 58, -.5f, -3);
                        string[] six = { "0 2 3 4 3 2", "0 3 2 4 2 3" }; var lute = s.Lute(-1); lute.Pattern("Am G", 0, -4, six).Tune(A.Tune, 2).Pattern(A, 2, -8, "0 . . 1 . 2", "0 . . 1 . .").Pattern(A, 10, -5, six).Pattern(B, 18, -5, six).Tune(B.Tune, 26, 0).Pattern(B, 26, -8, "0 . . 1 . 2", "0 . . 1 . .").Pattern(A, 34, -5, six).Pattern(B, 42, -5, "0 23 4 1 3 4", "0 23 4 1 4 3").Tune(A.Vary, 50, -1).Pattern(A, 50, -9, "0 . . 1 . 2", "0 . . 1 . .").Strike("A5", 58, -3);
                        s.Fiddle(0, 14, 2.6f).Play(A.Tune, 10).Play(B.Vary, 18).Play(A.Alto, 34, -3).Play(B.Tune, 42, 0, -12).Play(A.Alto, 50, -6); s.Tenor(0, 30).Play(A.Vary, 34).Play(B.Tune, 42, -2); s.Pluck(-7).Tune(B.Bass, 18).Tune(B.Bass, 26, -2).Tune(A.Bass, 34).Tune(B.Bass, 42); s.Harp(-10, 44).Pattern(B, 26, 0, "0 . 2 1 . 3").Pattern(A, 34, 0, "0 1 2 3 4 3").Pattern(B, 42, 0, "0 1 2 3 4 3"); s.Frame(-14).Beat(34, 16, 0, "D..d.t D..d.."); return (e, new Hall(8, 11, 5, .95f, .34f, .72f), -21.5f);
                    }
                case 5:   // Kampf
                    {
                        var e = new Ensemble(606, .178f, bar, 60, "d e f g a bb c", .05f, null, 3); var s = new Stage(e); e.Swell(0, 4, -4, 0).Swell(4, 20, 0, .5f).Swell(20, 28, 1, 1).Swell(28, 32, -1.5f, 1).Swell(32, 60, 1, 2.5f);
                        s.War(-1).Beat(0, 4, 0, "O..dD.t. O.tdD.tt | O.td~~~~").Beat(4, 8, 0, "O..dD.t. O.tdD.tt").Beat(12, 16, 1, "O.tdD.tt O.tdDdtt O.tdD.tt OdtdD~D~").Beat(28, 4, 1.5f, "OdtDdtDd O.dDtdDt | O~D~D~D~").Beat(32, 16, 1.5f, "O.tdDdtt OdtdD.tt O.tdDdtt OdtdD~D~").Beat(48, 8, 2.5f, "OdtdDdtt OdtdD~tt").Beat(56, 4, 2, "O..dD.t. O.tdD.tt O.tdD.tt | O...O...");
                        var spikes = s.Spikes(-4); void Low(Part q, float at) => spikes.Tune(q.Bass, at); foreach (var (q, at) in new[] { (A, 4), (A, 12), (B, 20), (A, 32), (B, 40), (A, 48) }) Low(q, at); spikes.Tune("d3.2 d3.1 d3.1 a2.2 d3.2 | c3.2 c3.1 c3.1 g2.2 c3.2 | bb2.2 bb2.1 bb2.1 f2.2 bb2.2 | c3.2 c3.1 c3.1 c3.2 c3.2", 28).Tune("d3.2 d3.1 d3.1 a2.2 d3.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | d3.4> d3.4>", 56);
                        s.Celli(-9).Drone(38, 0, 4, 0, 2).Play("d2.8 | a2.8 | bb2.8 | c3.8 | d2.8 | f2.8 | c3.8 | d2.8", 12).Play("f2.8 | c3.8 | bb2.8 | a2.8 | bb2.8 | d3.8 | c3.8 | d2.8", 20).Play("d2.8 | a2.8 | bb2.8 | c3.8 | d2.8 | f2.8 | c3.8 | d2.8", 32).Play("f2.8 | c3.8 | bb2.8 | a2.8 | bb2.8 | d3.8 | c3.8 | d2.8", 40).Play("d2.8 | a2.8 | bb2.8 | c3.8 | d2.8 | f2.8 | c3.8 | d2.8", 48).Drone(38, 56, 4, 0, 2);
                        s.Horn(0).Play(A.Tune, 4, 0, -12).Play(A.Vary, 12, 0, -12).Play(B.Alto, 20, -1, -12).Play(A.Alto, 32, -2, -12).Play(B.Tune, 40, 1, -12).Play(A.Tune, 48, 1.5f, -12).Play("d4.4> d4.2 a3.2 | d4.8 | d4.4> a3.2 d4.2 | d4.8>", 56); s.Sackbut(-1.5f).Play(A.Alto, 12, 0, -12).Play(B.Tune, 20, 1, -12).Play(B.Alto, 40, 0, -12).Play(A.Alto, 48, 0, -12).Play("a3.4> a3.2 a3.2 | a3.8 | a3.4> a3.2 a3.2 | a3.8>", 56);
                        s.Violas(-4).Play(A.Tune, 12).Play(B.Alto, 20).Play(A.Alto, 32).Play(B.Alto, 40).Play(A.Alto, 48); s.Fiddle(-3, -16, 4).Play(B.Tune, 20).Play(A.Vary, 32).Play(B.Tune, 40).Play(A.Vary, 48); s.Fiddle(-4, -40, 4.4f).Play(A.Tune, 32).Play(B.Tune, 40).Play(A.Tune, 48); s.Pipe(-3, 8, 6).Play(A.Tune, 32).Play(A.Vary, 48); s.Hum(-11).Drone(50, 30, 28, 0, 2); return (e, new Hall(20, 32, 13, 1.7f, .42f), -18);
                    }
                case 6:   // Unterwegs, im Schritt
                    {
                        var e = new Ensemble(707, .255f, bar, 52, "e f# g a b c d", .6f, new[] { 1.02f, .98f }, 4, new[] { 0, 2, 6, 10, 14, 18, 22, 26, 30, 34, 38, 42, 46, 50 }); var s = new Stage(e); e.Swell(0, 18, -.5f, 0).Swell(18, 34, .5f, 1).Swell(34, 42, -.5f, 0).Swell(42, 50, 1.5f, 2).Swell(50, 52, 0, -2);
                        s.Frame(-8).Beat(0, 10, -2, "D..d..t. D..d.tt.").Beat(18, 16, 0, "D.td..t. D.td.tt.").Beat(42, 9, 1.5f, "D.td.dt. DttdT.tt | D......."); var lute = s.Lute(-2); lute.Pattern("Em D", 0, -2, Eight).Pattern(A, 2, -4.5f, Eight).Tune(B.Tune, 10).Pattern(B, 10, -8, "0 . . . 1 . 2 .", "0 . . . 1 . . .").Pattern(A, 18, -4.5f, Eight).Pattern(B, 26, -4.5f, Eight).Tune(A.Tune, 34, 0).Pattern(A, 34, -8, "0 . . . 1 . 2 .", "0 . . . 1 . . .").Pattern(B, 42, -4, Eight).Pattern("G Em", 50, -4, Eight).Strike("E5", 52, -3);
                        s.Cittern(-9, 34).Pattern(B, 10, -1, "0 . 34 . 1 . 34 .").Pattern(A, 18, 0, March).Pattern(B, 26, 0, March).Pattern(B, 42, 1, March); s.Flute(0, 12).Play(A.Tune, 2, 0, 12).Play(A.Alto, 18, -2.5f, 12).Play(B.Vary, 42); s.Fiddle(0).Play(A.Vary, 18).Play(B.Tune, 26).Play(B.Alto, 42, -1); s.Harp(-7).Pattern(A, 34, 0, Calm8).Pattern(B, 42, -1, Waves); s.Tenor(-4, 34).Play(A.Alto, 34);
                        s.Viol(-6).Play(A.Bass, 2, -2).Play(A.Bass, 18).Play(B.Bass, 26).Play(B.Bass, 42).Play("g2.8 | e2.8", 50); s.Horn(-9, 30, 9).Play(B.Alto, 26, 0, -12).Play(B.Tune, 42, 0, -12); return (e, new Hall(13, 20, 8, 1.5f, .42f), -20.5f);
                    }
                case 7:   // Nachtwache: Glocke, tiefe Flöten, Harfe
                    {
                        var e = new Ensemble(808, .42f, bar, 42, "d e f g a b c", 1, null, 7, new[] { 0, 2, 6, 10, 14, 18, 22, 26, 30, 34, 38 }); var s = new Stage(e); e.Swell(0, 10, -1, -.5f).Swell(10, 26, 0, .5f).Swell(26, 34, 1, .5f).Swell(34, 42, -1, -3);
                        s.Bell(-11).Tune("d4.6", 0).Tune("d4.6", 10, -2).Tune("d4.6", 26, -1).Tune("d4.6 | -.6 | d4.6", 40, -2); s.Harp(-4).Pattern("Dm Dm", 0, 0, "0 . 1 2 . 3").Pattern(A, 2, 0, Calm6).Pattern(B, 10, 0, Waves6).Pattern(A, 18, 0, Waves6).Pattern(B, 26, 0, Waves6).Tune(A.Tune, 34, 2, 12, true).Pattern(A, 34, -2, Calm6).Strike("D5", 42, 0);
                        s.Bass(-1, 12).Play(A.Tune, 2).Play(B.Alto, 10, -3).Play(A.Alto, 18, -2).Play(B.Alto, 26, -2); s.Fiddle(-.5f, -14, 3.6f).Play(B.Tune, 10).Play(A.Alto, 26, -4, 0); s.Tenor(0, 0).Play(A.Vary, 18).Play(B.Vary, 26); s.Viol(-7).Play(B.Bass, 10).Play(A.Bass, 18).Play(B.Bass, 26).Play(A.Bass, 34, -2); s.Organ(-13).Drone(38, 18, 24, 0, 2).Drone(45, 18, 24, -1, 2).Drone(50, 26, 16, -3, 2); return (e, new Hall(15, 28, 13, 3, .62f), -22);
                    }
                case 8:   // Seefahrt: Fidel und Sackpfeife über wiegender Trommel
                    {
                        var e = new Ensemble(909, .207f, bar, 76, "d e f g a b c", .3f, new[] { 1.05f, .96f, .99f }, 4) { Group = 3 }; var s = new Stage(e); e.Swell(0, 4, -2, -1).Swell(4, 28, 0, .5f).Swell(28, 36, -.5f, 0).Swell(36, 52, 1, 1.5f).Swell(52, 60, 0, 1).Swell(60, 72, 2, 2.5f).Swell(72, 76, 0, -3);
                        s.Frame(-6).Beat(0, 28, 0, "D..d.t D..dtt").Beat(28, 8, -5, "D..... D..d..").Beat(36, 16, 1, "D.td.t D.tdtt").Beat(52, 8, -2, "D..d.. D..d.t | D.tdTT").Beat(60, 13, 1.5f, "D.td.t DttdtT | D....."); var c = s.Cittern(-6); var l = s.Lute(-7); c.Pattern("D5 C5 D5 D5", 0, 0, Jig);
                        foreach (var (q, at) in new[] { (A, 4), (A, 12), (B, 20), (A, 36), (B, 44), (A, 60) }) { c.Pattern(q, at, 0, Jig); l.Pattern(q, at, 0, "0 2 3 1 3 4", "0 2 4 1 4 3"); } l.Pattern(C, 28, 0, Six).Pattern(C, 52, 0, Six).Pattern("D5 C5 D5 D5", 68, 0, "0 2 3 1 3 4").Pattern("D5 C5 D5 D5", 72, 0, Six).Strike("D5", 76, -1); c.Pattern("D5 C5 D5 D5", 68, 1, Jig); s.Harp(-8).Pattern(C, 28, 0, Waves6).Pattern(C, 52, 0, Waves6).Pattern("D5 C5 D5 D5", 72, 0, Waves6);
                        s.Fiddle(0).Play(A.Tune, 4).Play(A.Alto, 12, -2.5f).Play(B.Tune, 20).Play(C.Tune, 28, 0, -12).Play(A.Vary, 36, -1).Play(B.Vary, 44, 1).Play(C.Tune, 52).Play(A.Vary, 60, 1).Play("d5.6 | c5.3 e5.3 | d5.6 | -.6 | d5.6 | c5.6 | a4.6 | d4.6", 68, -1); s.Fiddle(-4, -36, 3.6f).Play(B.Alto, 44).Play(C.Alto, 52).Play(A.Alto, 60); s.Soprano(-2.5f, 20, 3.6f).Play(A.Vary, 12, 0, 0).Play(B.Alto, 20, -3).Play(B.Tune, 44, -1).Play(A.Tune, 60, 0, 12);
                        s.Tenor(-3, 26).Play(C.Alto, 28); s.Pipe(-1.5f, 4).Play(A.Tune, 36).Play(A.Tune, 60); s.Hum(-10).Drone(50, 36, 8, 0, 2).Drone(50, 60, 12, 0, 2); s.Viol(-5).Play(B.Bass, 20).Play(C.Bass, 28).Play(C.Bass, 52); s.Pluck(-6).Tune(A.Bass, 4).Tune(A.Bass, 12).Tune(A.Bass, 36).Tune(B.Bass, 44).Tune(A.Bass, 60); s.Horn(-5, 30, 9).Play(C.Tune, 52, 0, -12).Play(A.Alto, 60, -1, -12); s.Celli(-8).Play(B.Bass, 44).Play(C.Bass, 52).Play(A.Bass, 60).Drone(38, 68, 8, -2, 2); s.Jingles(-13).Beat(36, 16, 0, "x..o..").Beat(60, 12, 1, "x.ox.o"); return (e, new Hall(16, 24, 10, 1.4f, .4f), -20);
                    }
                case 9:   // Trotto: zwei Durchgänge
                    {
                        var starts = new List<int> { 0 }; int at0 = 4; int[] len = { 6, 6, 9, 10, 9, 10 }; for (int r = 0; r < 2; r++) foreach (int n in len) { starts.Add(at0); at0 += n; } starts.Add(at0); var e = new Ensemble(110, .172f, bar, at0 + 2, "a b c d e f# g", .04f, new[] { 1.05f, .97f, .98f }, 3, starts.ToArray()) { Group = 3 }; var s = new Stage(e); e.Swell(54, at0 + 2, .5f, 2);
                        s.Frame(-5).Beat(0, 4, 0, "D..t.t D.tdtt").Beat(4, 50, 0, "D.td.t D.tdtt").Beat(54, 51, 1.5f, "D.tdtt DttdtT D.tdtT DttdTT").Beat(104, 2, 2, "D.tdTT D....."); s.Jingles(-12).Beat(2, 52, 0, "x..x.. x.ox..").Beat(54, 51, 1, "x.ox.o xoox.o"); var c = s.Cittern(-6); c.Pattern("A5 A5 A5 A5", 0, 0, Jig); var pipe = s.Pipe(0); var fiddle = s.Fiddle(-1); var high = s.Soprano(-2, 20, 3.4f); var low = s.Fiddle(-4, -36, 3.6f); var pluck = s.Pluck(-7); var viola = s.Viol(-8);
                        s.Hum(-10).Drone(45, 2, 12, 0, 2).Drone(45, 54, 50, 0, 2); viola.Drone(45, 16, 38, 0, 2); int at = 4; for (int r = 0; r < 2; r++) for (int k = 0; k < 6; k++)
                            {
                                var q = p[k]; c.Pattern(q, at, 0, Jig); pluck.Tune(string.Join(" ", Enumerable.Range(0, len[k]).Select(i => q.Chords[i].Root == 7 ? "g2.3 d3.3" : "a2.3 e3.3")), at);
                                if (r == 0) { if (k == 0) fiddle.Play(q.Tune, at); else if (k == 1) { fiddle.Play(q.Tune, at); high.Play(q.Tune, at, -1, 12); } else if (k == 2) high.Play(q.Tune, at, 0, 12); else if (k == 3) { high.Play(q.Tune, at, 0, 12); fiddle.Play(q.Tune, at, -2); } else if (k == 4) fiddle.Play(q.Tune, at, 1); else { fiddle.Play(q.Tune, at, 1); low.Play(q.Tune, at, 0, -12); high.Play(q.Tune, at, -1, 0); } }
                                else { if (k != 3) pipe.Play(q.Tune, at); if (k == 1 || k >= 3) fiddle.Play(q.Tune, at, k == 3 ? 1 : 0, k == 3 ? 0 : k == 4 ? -12 : 0); if (k == 3 || k == 5) high.Play(q.Tune, at, 0, k == 5 ? 0 : 12); if (k >= 2) low.Play(q.Tune, at, 0, -12); } at += len[k];
                            }
                        pipe.Play("a4.6 | -.6", at0); fiddle.Play("a4.6 | -.6", at0); c.Pattern("A5", at0, 0, "0 . 234 0 . .").Strike("A5", at0 + 1, 1, "01234", 1); return (e, new Hall(16, 24, 9, 1.1f, .32f), -19.5f);
                    }
                case 10:  // Stella splendens: Kehrvers, Strophe, Kehrvers, Strophe, Kehrvers
                    {
                        Part R1 = A, R2 = B, S = C; var plan = new[] { R1, R2, S, S, R1, R2, S, S, R1, R2 }; var starts = new List<int> { 0 }; int t = 2; foreach (var q in plan) { starts.Add(t); t += q.Chords.Length; } var e = new Ensemble(111, .305f, bar, t, "d e f g a b c", .8f, null, 7, starts.ToArray()); var s = new Stage(e); e.Swell(0, 20, -1.5f, -.5f).Swell(20, 34, 0, .5f).Swell(34, 52, 1, 1).Swell(52, 66, 0, 1).Swell(66, t, 2, .5f);
                        var harp = s.Harp(-6); harp.Pattern("Dm Dm", 0, 0, "0 1 2 3"); var organ = s.Organ(-9); var tenor = s.Tenor(0, 8); var fiddle = s.Fiddle(-1); var flute = s.Flute(-1, 24); var viol = s.Viol(-6); var psalter = s.Psaltery(-8); var bass = s.Bass(-4, -26); var lute = s.Lute(-8); var frame = s.Frame(-12); var bell = s.Bell(-12); int at = 2, k = 0;
                        foreach (var q in plan)
                        {
                            int n = q.Chords.Length; if (k != 0) harp.Pattern(q, at, k > 3 ? 0 : -1, k % 2 == 0 ? "0 1 2 3" : "0 2 1 3"); if (k == 0) tenor.Play(q.Tune, at); if (k == 1) { tenor.Play(q.Vary, at); bass.Play(q.Alto, at); viol.Play(q.Bass, at, -2); }
                            if (k == 2) { fiddle.Play(q.Tune, at); viol.Play(q.Bass, at); } if (k == 3) { fiddle.Play(q.Tune, at); tenor.Play(q.Alto, at, -3); viol.Play(q.Bass, at); lute.Pattern(q, at, 0, "0 2 3 2"); }
                            if (k == 4 || k == 5) { flute.Play(q.Vary, at, 0, 12); fiddle.Play(q.Tune, at, -1); bass.Play(q.Alto, at); viol.Play(q.Bass, at); lute.Pattern(q, at, 0, "0 2 3 2"); } if (k == 6) { tenor.Play(q.Tune, at); psalter.Tune(q.Tune, at, 0, 12); viol.Play(q.Bass, at, -2); } if (k == 7) { flute.Play(q.Tune, at, 0, 12); tenor.Play(q.Alto, at, -2, 0); fiddle.Play(q.Tune, at, -2); viol.Play(q.Bass, at); lute.Pattern(q, at, 0, "0 2 3 2"); }
                            if (k >= 8) { flute.Play(q.Vary, at, 0, 12); fiddle.Play(q.Tune, at); tenor.Play(q.Tune, at, -1); bass.Play(q.Alto, at); viol.Play(q.Bass, at); organ.Play(q.Tune, at, -4).Play(q.Alto, at, -3).Play(q.Bass, at, -2); psalter.Tune(q.Tune, at, 0, 12); lute.Pattern(q, at, 1, "0 2 3 2"); } if (k == 4 || k == 5) organ.Play(q.Bass, at, -3); if (k >= 4) frame.Beat(at, n, k > 7 ? 1 : 0, "D... D.d."); at += n; k++;
                        }
                        organ.Drone(38, 0, 20, -4, 4).Drone(45, 0, 20, -5, 4); bell.Tune("d4.4", 2).Tune("d4.4", 34).Tune("d4.4", 66, 1).Tune("d4.4", t - 1); harp.Strike("D5", t, 0); return (e, new Hall(17, 34, 16, 3.4f, .66f), -21.5f);
                    }
                case 11:  // L'homme armé: Posaunen, dann Sackpfeifen, dann das ganze Heer
                    {
                        var starts = new List<int> { 0 }; for (int r = 0; r < 3; r++) foreach (int o in new[] { 0, 4, 6, 9, 11, 15, 19, 23, 27, 29 }) starts.Add(4 + r * 32 + o); starts.Add(100); var e = new Ensemble(112, .163f, bar, 102, "g a bb c d e f", .04f, null, 3, starts.ToArray()); var s = new Stage(e); e.Swell(0, 4, -3, -1).Swell(4, 36, -.5f, 0).Swell(36, 68, .5f, 1).Swell(68, 102, 1.5f, 2.5f);
                        s.War(-2).Beat(0, 4, 0, "O.dD.d O.dDtt O.dD.d | O.D~D~").Beat(4, 32, 0, "O.dD.d O.dDtt O.dD.d O.tDdt").Beat(36, 32, 1, "O.dDdt O.dDtt OtdDdt O.D~D~").Beat(68, 32, 2, "OtdDdt OtdDtt OtdDdt OtD~D~").Beat(100, 2, 3, "O..O.. O....."); var spikes = s.Spikes(-5); var celli = s.Celli(-8); var horn = s.Horn(-.5f); var bone = s.Sackbut(0); var violas = s.Violas(-4); var one = s.Fiddle(-2, -14, 4); var two = s.Fiddle(-5, -40, 4.4f); var pipe = s.Pipe(-1.5f, 8, 5.5f); var flute = s.Soprano(-6, 40, 5);
                        string Pulse(Part q)
                        {
                            // Klopfende Celli: Tonhöhe aus dem Bass, Rhythmus abwechselnd lang-kurz-kurz-lang und lang-lang-kurz-kurz
                            var l = Score.Read(q.Bass, out float whole); var o = new List<string>(); for (int b = 0; b * bar < whole; b++) foreach (int k in b % 2 == 0 ? new[] { 0, 2, 3, 4 } : new[] { 0, 2, 4, 5 }) { float t = b * bar + k; var n = l.LastOrDefault(x => x.At <= t + .01f); int len = b % 2 == 0 ? k == 2 || k == 3 ? 1 : 2 : k >= 4 ? 1 : 2; o.Add(n.Key == 0 ? "-." + len : Score.Name(n.Key) + "." + len); } return string.Join(" ", o);
                        }
                        spikes.Tune("g2.2 g2.1 g2.1 g2.2 | g2.2 g2.2 g2.1 g2.1 | g2.2 g2.1 g2.1 g2.2 | g2.2 g2.2 g2.2", 0);
                        int at = 4; for (int r = 0; r < 3; r++) foreach (var q in p)
                            {
                                spikes.Tune(Pulse(q), at); celli.Play(q.Bass, at, r - 1); if (r == 0) { bone.Play(q.Tune, at, 0, -12); if (q != A) horn.Play(q.Alto, at, -1, -12); if (q == C) violas.Play(q.Tune, at); } if (r == 1) { if (q != B) pipe.Play(q.Tune, at); else { one.Play(q.Tune, at, 1); two.Play(q.Tune, at); flute.Play(q.Tune, at); } violas.Play(q.Alto, at); horn.Play(q.Alto, at, -3, -12); if (q == C) { one.Play(q.Tune, at); bone.Play(q.Bass, at, -3); } }
                                if (r == 2) { bone.Play(q.Tune, at, 1, -12); horn.Play(q.Alto, at, 0, -12); one.Play(q.Tune, at, 1); two.Play(q.Tune, at); violas.Play(q.Alto, at); if (q != B) pipe.Play(q.Tune, at); else flute.Play(q.Tune, at); } at += q.Chords.Length;
                            }
                        s.Hum(-11).Drone(55, 34, 13, 0, 2).Drone(55, 59, 20, 0, 2).Drone(55, 91, 11, 0, 2); foreach (var x in new[] { bone, horn }) x.Play("g3.3> g3.3> | g3.6>", 100, 2); celli.Play("g2.3> g2.3> | g2.6", 100); one.Play("g4.3 d5.3 | g5.6", 100); violas.Play("d4.3 g4.3 | bb4.6", 100); return (e, new Hall(20, 32, 13, 1.8f, .44f), -18);
                    }
                case 12:  // Sieg
                    {
                        var e = new Ensemble(121, .2f, bar, 6, "d e f# g a b c", .3f, null, 5, new[] { 0, 1 }); var s = new Stage(e); s.War(-3).Beat(0, 1, 0, "O.D~D~D~").Beat(1, 4, 1, "O.dDd.dD O.tdDdtt O.dDd~D~ | O~D~D~D~").Beat(5, 1, 2, "O......."); s.Horn(0).Play(A.Tune, 1, 0, -12).Play("d4.8", 5, 1); s.Sackbut(-1).Play(A.Alto, 1, 0, -12).Play("a3.8", 5, 1); s.Horn(-4, 40).Play(A.Tune, 1).Play("d5.8", 5); s.Celli(-5).Play(A.Bass, 1).Play("d2.8", 5); s.Violas(-4).Play(A.Tune, 1).Play("f#4.8", 5); s.Fiddle(-3).Play(A.Tune, 1).Play("d5.8", 5); s.Jingles(-10).Beat(1, 4, 0, "x.oxx.ox").Beat(5, 1, 2, "x......."); s.Bell(-6).Tune("d4.8 | d4.8 | d4.8 | d4.4 a4.4 | d4.8", 1); s.Cittern(-8).Pattern(A, 1, 0, "0 234 . 234 1 234 . 432").Strike("D", 5, 2, "01234", 1); return (e, new Hall(20, 32, 13, 2.1f, .5f), -18);
                    }
                case 14:  // Ut queant laxis: eine Stimme über dem Orgelpunkt, dann zwei in Quarten und Quinten, am Ende die ganze Pfalzkapelle
                    {
                        var starts = new List<int> { 0, 30, 34, 66 }; foreach (int at in new[] { 2, 16, 38, 52 }) foreach (int o in new[] { 0, 4, 8, 12 }) starts.Add(at + o); starts.Sort(); var e = new Ensemble(115, .328f, bar, 68, "c d e f g a b", .9f, null, 7, starts.ToArray()); var s = new Stage(e);
                        e.Swell(0, 16, -1, 0).Swell(16, 30, -.5f, .5f).Swell(30, 38, .5f, .5f).Swell(38, 52, 0, 1).Swell(52, 66, 1.5f, 3).Swell(66, 68, 1.5f, -1);
                        var organ = s.Organ(-9); organ.Drone(50, 0, 30, -4, 2).Drone(57, 0, 30, -7, 2).Play(A.Tune, 52, 0).Play(A.Alto, 52, -2).Play(A.Bass, 52, 0).Play(A.Bass, 38, -5).Drone(50, 66, 2, 0, 2).Drone(57, 66, 2, -1, 2).Drone(62, 66, 2, -1, 2);
                        s.Tenor(0, 4).Play(A.Tune, 2).Play(A.Tune, 16).Play(B.Alto, 30, -3); s.Bass(-1.5f, -24).Play(A.Alto, 16).Play(A.Alto, 38, -2); s.Viol(-6).Play(A.Bass, 16, -2).Play(B.Bass, 30).Play(A.Bass, 38); s.Fiddle(-.5f).Play(B.Tune, 30).Play(A.Tune, 38, -2).Play(A.Tune, 52, 0, 12).Play("d5.6 | d5.4 -.2", 66); s.Flute(-1, 14).Play(A.Vary, 38, 0, 12).Play(A.Vary, 52, 0, 12);
                        s.Violas(-8).Play(B.Alto, 30).Play(A.Alto, 52, 1).Play("a3.6 | a3.4 -.2", 66); s.Horn(-1).Play(A.Tune, 52).Play("d4.6 | d4.4 -.2", 66); s.Sackbut(-3.5f).Play(A.Alto, 52).Play("a3.6 | a3.4 -.2", 66); s.Celli(-6).Play(A.Bass, 52).Play("d3.6 | d3.4 -.2", 66);
                        s.Harp(-6).Pattern("D5 D5", 0, -2, Calm6).Pattern(A, 16, -3, Calm6).Pattern(B, 30, 0, Waves6).Pattern(A, 38, 0, Waves6).Pattern(A, 52, 1, Waves6).Strike("D5", 66, 1); s.Lute(-8).Pattern(A, 38, 0, Six).Pattern(A, 52, 1, Six); s.Psaltery(-9).Tune(A.Tune, 52, 0, 12);
                        s.Bell(-9).Tune("d4.6", 0).Tune("d4.6", 16, -3).Tune("a4.6", 30, -4).Tune("d4.6", 38, -2).Tune("d4.6 | -.6 | -.6 | -.6 | a4.6 | -.6 | -.6 | -.6 | d5.6 | -.6 | -.6 | -.6 | a4.6 | -.6 | d4.6", 52, 1); s.Frame(-13).Beat(38, 14, 0, "D..... D...d."); s.War(-9).Beat(52, 14, 0, "O..... D..... O..... D...d. | O~D~D~").Beat(66, 1, 3, "O....."); return (e, new Hall(16, 30, 18, 3.5f, .64f), -21);
                    }
                case 15:  // Drømte mig en drøm: Streichleier über dem Bordun; Hörner, Ruderschlag und Trommeln kommen dazu, zuletzt ist sie wieder allein
                    {
                        var e = new Ensemble(116, .262f, bar, 76, "d e f g a bb c", .35f, new[] { 1.04f, .97f, .99f }, 5.5f) { Group = 3 }; var s = new Stage(e); const string Fifths = "D5 D5 F5 D5 D5 Bb5 F5 D5";
                        e.Swell(0, 4, -1, -.5f).Swell(4, 20, -.5f, .5f).Swell(20, 28, 1, 1.5f).Swell(28, 44, 0, 1).Swell(44, 60, 1, 2).Swell(60, 68, 2.5f, 3).Swell(68, 76, -.5f, -3);
                        var lyre = s.Fiddle(0, -6, 2.6f); lyre.Play(A.Tune, 4).Play(A.Alto, 12, -3).Play(B.Tune, 28).Play(A.Vary, 36).Play(B.Vary, 44).Play(C.Tune, 52, -1, 12).Play(A.Vary, 60, 0, 12).Play(A.Tune, 68, 0); s.Fiddle(-9, -14, 2.8f).Drone(57, 4, 8, 0, 2).Drone(57, 68, 8, 0, 2); s.Fiddle(-3.5f, -36, 3.8f).Play(B.Alto, 44).Play(C.Alto, 52, 0, 12).Play(A.Vary, 60);
                        s.Celli(-9).Drone(38, 0, 20, 0, 2).Play(C.Bass, 20, 2).Play(C.Bass, 52, 2).Play("d3.6 | d3.6 | f2.6 | d3.6 | d3.6 | bb2.6 | f2.3 c3.3 | d3.6", 60, 2).Drone(38, 68, 8, 0, 2); s.Viol(-7).Drone(50, 0, 12, -2, 2).Play(A.Bass, 12).Play(B.Bass, 28).Play(A.Bass, 36).Play(B.Bass, 44).Play(A.Bass, 60).Drone(50, 68, 8, -2, 2);
                        s.Horn(0, 34, 8).Play("-.6 | a3.3 d4.3> | d4.6 | -.6", 0, -5).Play(C.Tune, 20).Play(B.Alto, 44, -4, -12).Play(C.Tune, 52, 1).Play(A.Tune, 60, 1).Play("a3.3 d4.3 | d4.6", 74, -6); s.Horn(-3, 48, 9).Play(C.Alto, 20).Play(C.Tune, 52).Play(A.Alto, 60); s.Sackbut(-3).Play(C.Alto, 20, -1).Play(C.Alto, 52).Play(A.Alto, 60);
                        s.Tenor(0, 18).Play(A.Vary, 12).Play(B.Alto, 28, -3); s.Flute(-3, 24, 3.6f).Play(B.Tune, 44).Play(A.Vary, 60, 0, 12); s.Pipe(-1.5f, 6).Play(A.Tune, 36, 0, 12).Play(A.Tune, 60, 0, 12); s.Hum(-11).Drone(50, 36, 8, 0, 2).Drone(50, 60, 8, 0, 2);
                        var harp = s.Harp(-6, 30, 38, 72); harp.Pattern(Fifths, 12, 0, "0 . 2 1 . 3", "0 . 3 1 . 2").Pattern(Fifths, 68, -1, "0 . 2 1 . 3", "0 . . 1 . .").Strike("D5", 76, 0); var c = s.Cittern(-7, -28); c.Pattern(B, 28, 0, Jig).Pattern(Fifths, 36, 0, Jig).Pattern(B, 44, 0, Jig).Pattern(Fifths, 60, 1, Jig);
                        s.Frame(-9).Beat(12, 8, -3, "D..... D..d..").Beat(28, 8, 0, "D..d.t D..dtt").Beat(36, 16, 1, "D.td.t D.tdtt").Beat(60, 8, 1, "D.td.t DttdtT").Beat(68, 7, -4, "D..... D..d.."); s.War(-3).Beat(0, 4, -5, "O.....").Beat(20, 8, 0, "O..D.. O..D.d O..D.. O.dDtt").Beat(36, 16, -5, "O..... O..d..").Beat(52, 8, 1, "O..D.d O.dD.t O..D.d OtdDtt").Beat(60, 8, 2, "O.dD.t O.dDtt O.dD.t OtdDtt | O.D~D~").Beat(68, 1, 2, "O....."); return (e, new Hall(14, 26, 9, 2, .5f), -20);
                    }
                case 16:  // Marsch der Janitscharen: Zurnas, Trompeten, Pauken, Becken; in der Mitte schweigen sie, und Ney, Ud und Kanun spielen
                    {
                        var e = new Ensemble(117, .268f, bar, 64, "a bb c# d e f g", .04f, null, 4.5f, new[] { 0, 4, 8, 12, 16, 20, 24, 28, 29, 33, 37, 41, 45, 47, 51, 55, 59, 63 }); var s = new Stage(e); e.Swell(0, 4, -1.5f, 0).Swell(4, 28, 0, 1).Swell(28, 29, 0, -3).Swell(29, 45, -1, 0).Swell(45, 47, -3, 1).Swell(47, 64, 1.5f, 3);
                        const string Hit = "a4.6> -.2", Call = "a3.2> a3.1 a3.1 e4.2 a3.2 | e4.4> a3.4 | d4.2> d4.1 d4.1 a3.2 d4.2 | a3.4> a3.2> -.2 | a3.2> a3.1 a3.1 e4.2 e4.2 | d4.4> a3.4 | a3.2 a3.1 a3.1 e4.2 e4.2 | a3.4> a3.2> -.2", High = "d4.2> d4.1 d4.1 a3.2 d4.2 | d4.4> g3.4 | d4.2 d4.1 d4.1 a3.2 d4.2 | e4.4> a3.4 | a3.2> a3.1 a3.1 e4.2 a4.2 | g4.4> d4.4 | d4.2 d4.1 d4.1 a3.2 d4.2 | a3.4> a3.2> -.2";
                        s.Zurna(0, -8).Play(A.Tune, 4).Play(B.Tune, 12).Play(A.Vary, 20).Play(B.Tune, 47).Play(A.Vary, 55).Play(Hit, 63, 1); s.Zurna(-1.5f, -26, 4.6f, .09f).Play(A.Tune, 4).Play(B.Vary, 12).Play(A.Tune, 20).Play(B.Vary, 47).Play(A.Tune, 55).Play(Hit, 63, 1); s.Zurna(-2, 14, 4.8f, -.08f).Play(A.Vary, 4).Play(B.Tune, 12).Play(A.Vary, 20).Play(B.Tune, 47).Play(A.Vary, 55).Play(Hit, 63, 1);
                        s.Pipe(-6, 2, 5).Play(A.Tune, 20).Play(B.Tune, 47).Play(A.Tune, 55); s.Horn(-5, -34, 7).Play(A.Tune, 20, 0, -12).Play(B.Tune, 47, 0, -12).Play(A.Tune, 55, 0, -12).Play("a3.6> -.2", 63);
                        s.Boru(-3).Play("a3.4> e4.4> | a4.8> | -.8 | a3.2> a3.1 a3.1 e4.4>", 0).Play(High, 12, -2).Play(Call, 20).Play("a3.4> e4.4> | a3.2> a3.1 a3.1 e4.4>", 45, 1).Play(High, 47).Play(Call, 55, 1).Play("a3.6> -.2", 63, 1); s.Boru(-4.5f, -40, 7).Play("-.8 | e4.8> | -.8 | a3.2> a3.1 a3.1 a3.4>", 0).Play(Call, 20, 0).Play("-.8 | e4.2> e4.1 e4.1 a4.4>", 45).Play(High, 47).Play(Call, 55).Play("e4.6> -.2", 63, 1);
                        s.Spikes(-8).Tune(B.Bass, 12).Tune(A.Bass, 20).Tune(B.Bass, 47).Tune(A.Bass, 55); s.Sackbut(-7, 40, 7).Play(B.Bass, 47).Play(A.Bass, 55).Play("a2.6> -.2", 63);
                        s.Kettles(-3).Beat(0, 4, 0, "K....... K...k... K....... K.nnk.nn | K~K~k~k~").Beat(4, 8, 0, "K.nmk.nm K.nmk.n. K.nmk.nm K...K...").Beat(12, 8, 1, "K.nnk.nm K.nmk.nn K.nnk.nm KnnmK.nm").Beat(20, 8, 1, "K.nmk.nm KnnmK.nm K.nmk.nm K...K... | K...K...").Beat(45, 2, 0, "r~r~r~r~ K~K~k~K~").Beat(47, 8, 2, "K.nnk.nm KnnmK.nn K.nnk.nm KnnmKnnm").Beat(55, 8, 2, "K.nmk.nm KnnmK.nm K.nmk.nm K...K...").Beat(63, 1, 3, "K.......");
                        s.War(-4, -14).Beat(2, 2, -2, "O..dD.d. O.tdD.dd").Beat(4, 8, 0, "O.tdD.t. O.tdD.dd O.tdD.t. O...D...").Beat(12, 8, .5f, "O.tdD.td O.tdD.dd O.tdD.td OtddD.dd").Beat(20, 8, .5f, "O.tdD.t. O.tdD.dd O.tdD.t. O...D...").Beat(46, 1, 0, "O.D.O~D~").Beat(47, 8, 2, "O.tdD.td OtddDtdd O.tdD.td OtddDtdd").Beat(55, 8, 2, "O.tdD.td O.tdD.dd O.tdD.td O...D...").Beat(63, 1, 3, "O.......");
                        s.Zil(-13).Beat(3, 1, 0, "....Z...").Beat(4, 8, 0, "Z...z... z...z...").Beat(12, 8, 1, "Z...z...").Beat(20, 8, 1, "Z...z... z...z...").Beat(47, 8, 2, "Z...z.z.").Beat(55, 8, 2, "Z...z...").Beat(63, 1, 4, "Z......."); s.Jingles(-13, -42).Beat(4, 24, 0, "b...b.b.").Beat(47, 16, 1, "b.b.b.b.").Beat(63, 1, 2, "b.......");
                        s.Tenor(1, -4, 2.8f).Play(C.Tune, 29).Play(C.Alto, 37, -3); s.Fiddle(0, 18, 3).Play(C.Vary, 37, 0, 0); s.Lute(-3, -24).Pattern(C, 29, 0, "0 . 0 2 1 . 3 2", "0 . 0 3 1 . 2 3").Pattern(C, 37, 0, "0 2 0 3 1 2 4 3", "0 3 0 2 1 3 4 2").Strike("A5", 45, 0); s.Psaltery(-7, 38).Tune(C.Vary, 37, 0); s.Viol(-8).Drone(45, 29, 8, 0, 2).Play(C.Bass, 37); s.Frame(-9).Beat(29, 8, -2, "D..tD.t. D..tD.tt").Beat(37, 8, 0, "D.ttD.t. D.ttD.tt");
                        return (e, new Hall(24, 38, 13, 1.6f, .36f), -19);
                    }
                default:  // Niederlage
                    {
                        var e = new Ensemble(131, .33f, bar, 5, "d e f g a bb c", 1, null, 6, new[] { 0 }); var s = new Stage(e); s.Viol(0, -6).Play(A.Tune, 0, 1, -12).Play("d3.8", 4, -3); s.Violas(-6).Play(A.Alto, 0, 0).Play("a3.8", 4, -2); s.Celli(-6).Play(A.Bass, 0, 0, -12).Play("d2.8", 4, -2); s.Tenor(-3, 20, 5).Play("-.8 | -.8 | -.4 f5.2 d5.2 | a4.8", 0); s.Bell(-6).Tune("d4.8 | -.8 | d4.8 | -.8 | d4.8", 0); s.Frame(-9).Beat(0, 5, 0, "D...d..."); s.Horn(-9, 36, 11).Play("-.8 | -.8 | -.8 | d4.4 a3.4 | d3.8", 0); return (e, new Hall(17, 32, 15, 3.2f, .62f), -20.5f);
                    }
            }
        }
    }
}

using Grenzmark.Art;

namespace Grenzmark.Kapelle
{
    /// <summary>
    /// Kurze Signale für Meldungen im Spiel, gespielt von denselben Musikern wie die Stücke. Die häufigen haben mehrere Fassungen,
    /// damit sich ein hundertmal gehörter Ton nicht abnutzt.
    /// </summary>
    static class Signals
    {
        /// <summary>Besetzung eines Signals; loud ist die Lautheit seiner lautesten Stelle in LUFS.</summary>
        public static (Ensemble e, Hall hall, float loud) Arrange(Sfx what, int take)
        {
            Stage On(float unit, int bar, int bars, float ring, string scale = "d e f# g a b c#") => new(new Ensemble(700 + (int)what * 16 + take, unit, bar, bars, scale, 0, null, ring, new[] { 0 })); Stage s; Hall room = new(9, 12, 4.5f, .8f, .30f), yard = new(24, 40, 14, 1.7f, .42f, .62f);
            switch (what)
            {
                case Sfx.Order:      // ein gezupfter Ton, sofort wieder gedämpft
                    s = On(.36f, 2, 1, .5f); s.Lute(0, -6).Tune(new[] { "d3.2'", "e3.2'", "f#3.2'", "g3.2'", "a3.2'" }[take], 0); return (s.E, room, -29);
                case Sfx.Chat:
                    s = On(.11f, 4, 1, 1); s.Lute(0, -8).Tune("d4.1 a4.3", 0, 0, 0, true); return (s.E, room, -26);
                case Sfx.Ready:      // zwei Schläge auf die Rahmentrommel, die Laute antwortet
                    s = On(.155f, 4, 1, 1.4f); s.Frame(-2).Beat(0, 1, 0, new[] { "D.t.", "Dt..", "D.tt", "Dd.t" }[take]); s.Lute(0, -12).Tune(new[] { "d4.1 a4.3", "a3.1 d4.3", "g3.1 b3.1 d4.2", "a3.1 d4.1 f#4.2" }[take], 0, 0, 0, true); s.Harp(-7).Tune(new[] { "d3.4", "a2.4", "g2.4", "d3.4" }[take], 0, 0, 0, true); return (s.E, room, -18.5f);
                case Sfx.Built:      // die letzten Hammerschläge, dann ein voller Griff
                    s = On(.105f, 4, 2, 2); s.Timber(1).Beat(0, 1, 0, new[] { "k.k.", "k.kk", "kk.k" }[take]).Beat(0, 1, 0, new[] { "c.c.", "c..c", "c..c" }[take]); { string c = new[] { "D", "G", "A" }[take]; s.Lute(-1, -14).Strike(c, 1, 0, "01234", 1.2f); s.Harp(-4, 24).Strike(c, 1, -1, "01234", 2); } return (s.E, room, -19);
                case Sfx.Research:   // die Harfe steigt hinauf, oben glänzt der Psalter
                    s = On(.135f, 8, 2, 2.6f); s.Harp(0, 10).Tune(new[] { "d3.1 a3.1 d4.1 f#4.1 a4.1 d5.3 | d3.8", "g3.1 b3.1 d4.1 g4.1 b4.1 d5.3 | g2.8" }[take], 0, 0, 0, true); s.Psaltery(-5, 34).Tune(new[] { "-.5 d5.1 f#5.1 a5.1 | d6.8", "-.5 d5.1 g5.1 b5.1 | d6.8" }[take], 0, 0, 0, true); s.Lute(-3, -20).Strike(take == 0 ? "D" : "G", .75f, 0, "01234", 1.5f); return (s.E, new Hall(13, 18, 7, 1.5f, .42f), -17.5f);
                case Sfx.Alarm:      // Hornruf vom Turm, ein zweites Horn trägt ihn weiter
                    {
                        s = On(.165f, 8, 2, 2.4f); string call = new[] { "d4.1> a4.2> d4.1> a4.4> | -.8", "a3.1 a3.1 d4.1> a4.5> | -.8" }[take]; s.Horn(0, 6, 5).Play(call, 0, 1, -12); s.Horn(-3, -18, 6).Play(call, 0, 0, -12); s.Horn(-13, 52, 18).Play(call, .625f, -2, -12); s.War(-7, 0).Beat(0, 1, 0, new[] { "D.d.D~~~", "d.d.D~~~" }[take]); return (s.E, yard, -14.5f);
                    }
                case Sfx.Capture:    // Trommeln und tiefes Blech: Das gehört jetzt jemand anderem
                    {
                        s = On(.17f, 8, 2, 3); string high = new[] { "d4.2> d4.1 d4.1 a4.2> g4.2 | a4.8>", "a3.2> d4.1 d4.1 f#4.2> e4.2 | d4.8>" }[take], low = new[] { "d3.2> d3.1 d3.1 d3.2> g3.2 | d3.8>", "d3.2> d3.1 d3.1 d3.2> a3.2 | a3.8>" }[take];
                        s.Horn(0, 18, 6).Play(high, 0, 0, -12); s.Sackbut(-1, -20, 6).Play(low, 0, 0, -12); s.Sackbut(-4, 34, 7).Play(high, 0, 0, -12); s.Celli(-7).Play(low, 0, 0, -12); s.War(-1).Beat(0, 1, 0, "O.dDO.D~").Beat(1, 1, 2, "O......."); return (s.E, new Hall(18, 30, 12, 2, .46f), -14.5f);
                    }
                case Sfx.Gloom:      // die Gambe sinkt, eine dumpfe Trommel dazu
                    {
                        s = On(.25f, 4, 2, 2.6f, "d e f g a bb c"); string sink = new[] { "a3.1~ g3.1~ f3.1~ e3.1 | d3.4", "f3.1~ e3.1~ d3.1~ c3.1 | a2.4" }[take]; s.Viol(0, 8).Play(sink, 0); s.Lute(-5, -18).Tune(take == 0 ? "d3.4 | d3.4" : "d3.4 | a2.4", 0, 0, 0, true); s.Celli(-9).Play(take == 0 ? "d3.4 | d3.4" : "d3.4 | a2.4", 0, 0, -12); s.Frame(-6).Beat(0, 2, 0, "D... | D..."); return (s.E, new Hall(13, 18, 7, 1.7f, .46f), -18);
                    }
                case Sfx.Horn:       // Kriegshorn der Angreifer: ein tiefer, langer Stoß, ein zweites antwortet aus der Ferne, darunter die große Trommel
                    {
                        s = On(.21f, 8, 2, 2.4f, "d e f g a bb c"); string blast = new[] { "d3.8> | d3.2 f3.5> -.1", "a2.2> d3.6> | d3.3 c3.4> -.1" }[take], reply = new[] { "-.5 d3.3> | d3.7 -.1", "-.6 a3.2> | d3.7 -.1" }[take];
                        s.Horn(0, -6, 6).Play(blast, 0, 2); s.Sackbut(-1, 10, 7).Play(blast, 0, 1, -12); s.Sackbut(-5, -24, 9).Play(blast, 0, 0); s.Horn(-9, 48, 20).Play(reply, 0, 0); s.War(-4).Beat(0, 1, 0, "O...O...").Beat(1, 1, 1, "O.O.O..."); return (s.E, yard, -14);
                    }
                case Sfx.Fanfare:    // Hörner vom Tor: abgewehrt
                    {
                        s = On(.145f, 8, 2, 2.4f); string high = new[] { "d4.1> d4.1 f#4.1> a4.1 d5.2> a4.1 f#4.1 | a4.2> d5.6>", "a4.1> a4.1 d5.2> a4.1 f#4.1 a4.2> | b4.1 a4.1 d5.6>" }[take], low = new[] { "d4.2> d4.2 f#4.2> d4.2 | e4.2> f#4.6>", "f#4.2> f#4.2 d4.2 e4.2> | g4.2 f#4.6>" }[take], deep = new[] { "d3.4> d3.4> | a2.2> d3.6>", "d3.4> d3.2 a2.2> | g2.2> d3.6>" }[take];
                        s.Horn(0, 14, 5).Play(high, 0, 1, -12); s.Horn(-2, -20, 6).Play(low, 0, 0, -12); s.Sackbut(-3, 30, 7).Play(deep, 0, 0); s.War(-4).Beat(0, 1, 0, "D.ddD.dd").Beat(1, 1, 1, "O.O~~~~."); return (s.E, yard, -15);
                    }
                default:             // Handglocke am Tor: Jemand möchte herein
                    s = On(.13f, 4, 1, 1.6f); s.Hand(0).Beat(0, 1, 0, take == 0 ? "b.b." : "B.BB"); return (s.E, new Hall(12, 18, 6, 1, .34f), -24);
            }
        }
    }
}

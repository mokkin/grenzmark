using System;

namespace Grenzmark.Kapelle
{
    /// <summary>
    /// Die Noten. Reihenfolge wie in Songs.List. Eigene Stücke in alten Kirchentonarten; dazu drei überlieferte Weisen:
    /// Trotto (Italien, 14. Jahrhundert), Stella splendens (Llibre Vermell de Montserrat, um 1399) und L'homme armé (Burgund, 15. Jahrhundert);
    /// für die Völker Ut queant laxis (Johannes-Hymnus, Weise bei Guido von Arezzo, um 1025) und Drømte mig en drøm (Codex Runicus, um 1300).
    /// Unterstimmen, Bässe und Auszierungen sind für dieses Spiel gesetzt.
    /// </summary>
    public static partial class Score
    {
        /// <summary>Achtel je Takt und Abschnitte eines Stücks.</summary>
        public static (int bar, Part[] parts) Piece(int id)
        {
            switch (id)
            {
                case 0: return (6, new[] {   // Am Grenzstein, d-dorisch
                    new Part("Dm Am G Am Dm C Am Dm",
                        "d5.3 e5.1 f5.2% | e5.2 c5.2 a4.2 | b4.3 c5.1 d5.2 | a4.6* | d5.3 e5.1 f5.2 | g5.2^ f5.2 e5.2 | f5.1 e5.1 d5.2 c5.2% | d5.6",
                        "f4.3 g4.1 a4.2 | c5.2 a4.2 e4.2 | g4.3 a4.1 b4.2 | e4.2 c4.2 e4.2 | f4.3 g4.1 a4.2 | e5.2 d5.2 c5.2 | d5.1 c5.1 b4.2 a4.2 | a4.6",
                        "d3.4 c3.2 | a2.4 a2.2 | g2.4 g2.2 | a2.4 c3.2 | d3.4 d3.2 | c3.4 c3.2 | a2.4 a2.2 | d3.6",
                        "d5.2 e5.1 d5.1 e5.1 f5.1 | e5.2^ d5.1 c5.1 a4.2 | b4.2 a4.1 b4.1 c5.1 d5.1 | a4.6& | d5.1 c5.1 d5.1 e5.1 f5.2% | g5.2 a5.1 g5.1 f5.1 e5.1 | f5.1 e5.1 d5.1 e5.1 c5.2% | d5.6"),
                    new Part("F C Dm Am F C Am Dm",
                        "a5.3 g5.1 f5.2 | g5.3 f5.1 e5.2 | f5.2 d5.2 f5.2 | e5.4 c5.2 | f5.3 g5.1 a5.2 | g5.2 e5.2 c5.2 | d5.1 e5.1 f5.1 e5.1 c5.2% | d5.6",
                        "c5.3 b4.1 a4.2 | e5.3 d5.1 c5.2 | a4.2 f4.2 a4.2 | c5.4 a4.2 | a4.3 b4.1 c5.2 | e5.2 c5.2 g4.2 | f4.1 g4.1 a4.1 g4.1 e4.2 | a4.4 f4.2",
                        "f2.4 a2.2 | c3.4 b2.2 | d3.4 c3.2 | a2.4 g2.2 | f2.4 a2.2 | c3.4 c3.2 | a2.4 a2.2 | d3.6",
                        "a5.2 b5.1 a5.1 g5.1 f5.1 | g5.2% a5.1 f5.1 e5.2 | f5.1 e5.1 d5.2 e5.1 f5.1 | e5.4& c5.2 | f5.2 e5.1 f5.1 g5.1 a5.1 | g5.1 f5.1 e5.2 d5.1 c5.1 | d5.1 e5.1 f5.1 e5.1 c5.2% | d5.6") });
                case 1: return (8, new[] {   // Morgen in der Mark, g-mixolydisch
                    new Part("G C F Dm G C F G",
                        "g4.2 b4.1 c5.1 d5.4* | e5.2 d5.1 c5.1 g4.4 | c5.2 b4.1 a4.1 f4.2 a4.2 | a4.2 f4.2 d4.4 | g4.2 b4.1 c5.1 d5.4 | g5.2^ e5.1 d5.1 c5.2 e5.2 | c5.2 b4.1 c5.1 a4.2 f4.2 | g4.8*",
                        "d4.2 g4.1 a4.1 b4.4 | c5.2 b4.1 a4.1 e4.4 | a4.2 g4.1 f4.1 c4.2 f4.2 | f4.2 d4.2 a3.4 | d4.2 g4.1 a4.1 b4.4 | e5.2 c5.1 b4.1 g4.2 c5.2 | a4.2 g4.1 a4.1 f4.2 c4.2 | b3.4 d4.4",
                        "g2.4 b2.4 | c3.4 e3.4 | f3.4 c3.4 | d3.4 d3.2 a2.2 | g2.4 b2.4 | c3.4 c3.4 | f2.4 a2.4 | g2.8",
                        "g4.2 a4.1 b4.1 c5.1 d5.3 | e5.1 f5.1 d5.1 c5.1 g4.4 | c5.1 d5.1 b4.1 a4.1 f4.2 g4.1 a4.1 | a4.2% g4.1 f4.1 d4.4 | g4.1 a4.1 b4.1 c5.1 d5.3 e5.1 | g5.2 f5.1 e5.1 d5.1 c5.1 e5.2 | c5.1 d5.1 b4.1 c5.1 a4.1 g4.1 f4.2 | g4.8&"),
                    new Part("Dm C G F C G F G",
                        "d5.3 e5.1 f5.2 a5.2 | g5.3 f5.1 e5.4* | d5.3 c5.1 b4.2 g5.2 | f5.2 e5.2 c5.4 | e5.2 g5.2 e5.2 c5.2 | d5.2 e5.2 d5.2 b4.2 | a4.2 b4.1 c5.1 a4.2 f4.2 | g4.8",
                        "a4.3 c5.1 d5.2 f5.2 | e5.3 d5.1 c5.4 | b4.3 a4.1 g4.2 b4.2 | a4.2 c5.2 a4.4 | c5.2 e5.2 c5.2 g4.2 | b4.2 c5.2 b4.2 g4.2 | f4.2 g4.1 a4.1 f4.2 c4.2 | d4.8",
                        "d3.4 a2.4 | c3.4 c3.2 e3.2 | g2.4 g2.2 b2.2 | f2.4 a2.4 | c3.4 c3.4 | g2.4 g2.2 b2.2 | f2.4 a2.2 f2.2 | g2.8",
                        "d5.2 e5.1 d5.1 f5.1 g5.1 a5.2 | g5.2% a5.1 f5.1 e5.4 | d5.2 e5.1 c5.1 b4.2 g5.2 | f5.1 g5.1 e5.1 d5.1 c5.4& | e5.1 f5.1 g5.2 e5.1 d5.1 c5.2 | d5.2 e5.1 f5.1 d5.2 b4.2 | a4.1 g4.1 b4.1 c5.1 a4.2 f4.2 | g4.8") });
                case 2: return (6, new[] {   // Markttag, d-mixolydisch, Tanz
                    new Part("D C D C D G Am D",
                        "d5.2 e5.1 f#5.2 d5.1 | e5.2 c5.1 g4.3 | d5.2 e5.1 f#5.1 g5.1 a5.1 | g5.2 e5.1 c5.3 | d5.2 e5.1 f#5.2 d5.1 | d5.2 c5.1 b4.1 a4.1 g4.1 | a4.2 b4.1 c5.2 e5.1 | d5.3 d5.3",
                        "f#4.2 g4.1 a4.2 f#4.1 | c5.2 g4.1 e4.3 | a4.2 c5.1 d5.1 e5.1 f#5.1 | e5.2 c5.1 g4.3 | f#4.2 g4.1 a4.2 f#4.1 | b4.2 a4.1 g4.1 f#4.1 d4.1 | e4.2 g4.1 a4.2 c5.1 | a4.3 f#4.3",
                        "d3.3 d3.3 | c3.3 c3.3 | d3.3 d3.3 | c3.3 e3.3 | d3.3 d3.3 | g2.3 b2.3 | a2.3 c3.3 | d3.3 d3.3",
                        "d5.1 e5.1 d5.1 f#5.1 e5.1 d5.1 | e5.1 d5.1 c5.1 g4.2 a4.1 | d5.1 c5.1 e5.1 f#5.1 g5.1 a5.1 | g5.1 f#5.1 e5.1 c5.2 e5.1 | d5.1 e5.1 d5.1 f#5.1 e5.1 d5.1 | d5.2 c5.1 b4.1 a4.1 g4.1 | a4.1 g4.1 b4.1 c5.1 d5.1 e5.1 | d5.3 d5.3"),
                    new Part("G D C Am Am D C D",
                        "b5.2 a5.1 b5.2 g5.1 | a5.2 f#5.1 d5.3 | g5.2 f#5.1 e5.2 c5.1 | e5.1 f#5.1 g5.1 a5.3 | a5.2 b5.1 c6.2 b5.1 | a5.2 f#5.1 d5.3 | g5.1 f#5.1 e5.1 c5.2 e5.1 | d5.6",
                        "g5.2 f#5.1 g5.2 d5.1 | f#5.2 d5.1 a4.3 | e5.2 d5.1 c5.2 g4.1 | c5.1 d5.1 e5.1 c5.3 | e5.2 g5.1 a5.2 g5.1 | f#5.2 d5.1 a4.3 | e5.1 d5.1 c5.1 g4.2 c5.1 | a4.6",
                        "g2.3 g2.3 | d3.3 d3.3 | c3.3 c3.3 | a2.3 a2.3 | a2.3 a2.3 | d3.3 d3.3 | c3.3 e3.3 | d3.3 d3.3",
                        "b5.1 c6.1 a5.1 b5.1 a5.1 g5.1 | a5.1 g5.1 f#5.1 d5.2 f#5.1 | g5.1 a5.1 f#5.1 e5.1 d5.1 c5.1 | e5.1 f#5.1 g5.1 a5.2 g5.1 | a5.1 b5.1 a5.1 c6.1 a5.1 b5.1 | a5.1 g5.1 f#5.1 d5.2 f#5.1 | g5.1 f#5.1 e5.1 c5.1 d5.1 e5.1 | d5.6"),
                    new Part("D G C D D G Am D",
                        "f#4.2 g4.1 a4.3 | b4.2 a4.1 g4.3 | g4.2 a4.1 c5.3 | b4.1 a4.1 g4.1 a4.3 | f#4.2 g4.1 a4.3 | b4.2 a4.1 g4.2 b4.1 | c5.1 b4.1 a4.1 e5.2 c5.1 | d5.6",
                        "d4.2 e4.1 f#4.3 | g4.2 f#4.1 d4.3 | e4.2 f#4.1 g4.3 | g4.1 f#4.1 e4.1 f#4.3 | d4.2 e4.1 f#4.3 | g4.2 f#4.1 d4.2 g4.1 | a4.1 g4.1 e4.1 c5.2 a4.1 | a4.6",
                        "d3.3 d3.3 | g2.3 g2.3 | c3.3 c3.3 | d3.3 d3.3 | d3.3 d3.3 | g2.3 g2.3 | a2.3 a2.3 | d3.6",
                        "f#4.1 a4.1 g4.1 a4.3 | b4.1 c5.1 a4.1 g4.3 | g4.1 b4.1 a4.1 c5.3 | b4.1 a4.1 g4.1 a4.1 b4.1 a4.1 | f#4.1 a4.1 g4.1 a4.3 | b4.1 c5.1 a4.1 g4.1 a4.1 b4.1 | c5.1 b4.1 a4.1 e5.1 d5.1 c5.1 | d5.6") });
                case 3: return (8, new[] {   // Alte Wälder, a-äolisch
                    new Part("Am Am F G Am Dm Em Am",
                        "a4.4 b4.2 c5.2 | e5.6 d5.2 | c5.4 b4.2 a4.2 | g4.6 a4.2 | a4.4 c5.2 e5.2 | f5.4 e5.2 d5.2 | b4.2 c5.2 b4.2 g4.2 | a4.8",
                        "e4.4 g4.2 a4.2 | c5.6 b4.2 | a4.4 g4.2 f4.2 | d4.6 e4.2 | e4.4 a4.2 c5.2 | d5.4 c5.2 a4.2 | g4.2 a4.2 g4.2 e4.2 | e4.8",
                        "a2.8 | a2.4 c3.4 | f2.8 | g2.4 b2.4 | a2.8 | d3.4 d3.4 | e3.4 e2.4 | a2.8",
                        "a4.4 b4.1 a4.1 b4.1 c5.1 | e5.5 f5.1 d5.2 | c5.3 d5.1 b4.2 a4.2 | g4.5 f4.1 g4.1 a4.1 | a4.3 b4.1 c5.2 e5.2 | f5.3 g5.1 e5.2 d5.2 | b4.1 c5.1 d5.1 c5.1 b4.2 g4.2 | a4.8"),
                    new Part("C G F G Am Dm G Am",
                        "e5.4 g5.2 e5.2 | d5.6 c5.2 | f5.4 e5.2 c5.2 | d5.4 b4.4 | a5.4 g5.2 e5.2 | f5.3 e5.1 d5.2 c5.2 | b4.2 c5.2 d5.2 b4.2 | a4.8",
                        "c5.4 e5.2 c5.2 | b4.6 a4.2 | a4.4 c5.2 a4.2 | b4.4 g4.4 | c5.4 e5.2 c5.2 | d5.3 c5.1 a4.2 a4.2 | g4.2 a4.2 b4.2 g4.2 | e4.8",
                        "c3.8 | g2.4 b2.4 | f2.4 a2.4 | g2.8 | a2.4 c3.4 | d3.4 d3.4 | g2.4 g2.4 | a2.8",
                        "e5.3 f5.1 g5.2 e5.2 | d5.5 e5.1 c5.2 | f5.3 g5.1 e5.2 c5.2 | d5.3 c5.1 b4.4 | a5.3 b5.1 g5.2 e5.2 | f5.2 e5.1 f5.1 d5.2 c5.2 | b4.1 a4.1 c5.2 d5.2 b4.2 | a4.8") });
                case 4: return (6, new[] {   // Abendfeuer, a-dorisch
                    new Part("Am G Am G Am G Em Am",
                        "a4.2 c5.1 e5.3* | d5.2 c5.1 b4.3 | c5.2 d5.1 e5.2 f#5.1 | g5.2 e5.1 d5.3 | e5.2 d5.1 c5.2 a4.1 | b4.2 c5.1 d5.3 | b4.1 a4.1 g4.1 e4.2 g4.1 | a4.6",
                        "e4.2 a4.1 c5.3 | b4.2 a4.1 g4.3 | a4.2 b4.1 c5.2 d5.1 | b4.2 c5.1 b4.3 | c5.2 b4.1 a4.2 e4.1 | g4.2 a4.1 b4.3 | g4.1 f#4.1 e4.1 b3.2 e4.1 | e4.6",
                        "a2.3 a2.3 | g2.3 g2.3 | a2.3 c3.3 | g2.3 b2.3 | a2.3 a2.3 | g2.3 g2.3 | e2.3 e3.3 | a2.6",
                        "a4.1 b4.1 c5.1 e5.3 | d5.1 e5.1 c5.1 b4.2 g4.1 | c5.1 b4.1 d5.1 e5.2 f#5.1 | g5.1 f#5.1 e5.1 d5.3 | e5.1 f#5.1 d5.1 c5.2 a4.1 | b4.1 a4.1 c5.1 d5.3 | b4.1 a4.1 g4.1 e4.1 f#4.1 g4.1 | a4.6"),
                    new Part("Em D C G Am D Em Am",
                        "e5.2 f#5.1 g5.3 | a5.2 g5.1 f#5.2 d5.1 | e5.2 g5.1 e5.2 c5.1 | d5.3 b4.3* | c5.2 e5.1 a5.3 | f#5.2 e5.1 d5.2 f#5.1 | e5.1 d5.1 c5.1 b4.2 g4.1 | a4.6",
                        "g4.2 a4.1 b4.3 | f#5.2 e5.1 d5.2 a4.1 | c5.2 e5.1 c5.2 g4.1 | b4.3 g4.3 | a4.2 c5.1 c5.3 | d5.2 c5.1 a4.2 d5.1 | g4.1 b4.1 a4.1 g4.2 e4.1 | e4.6",
                        "e3.3 e3.3 | d3.3 d3.3 | c3.3 c3.3 | g2.3 g2.3 | a2.3 a2.3 | d3.3 d3.3 | e3.3 e2.3 | a2.6",
                        "e5.1 d5.1 f#5.1 g5.3 | a5.1 b5.1 g5.1 f#5.2 d5.1 | e5.1 f#5.1 g5.1 e5.2 c5.1 | d5.2 c5.1 b4.3 | c5.1 d5.1 e5.1 a5.3 | f#5.1 g5.1 e5.1 d5.2 f#5.1 | e5.1 d5.1 c5.1 b4.2 g4.1 | a4.6") });
                case 5: return (8, new[] {   // Schilde, d-äolisch, Kampf
                    new Part("Dm Am Bb C Dm F C Dm",
                        "d5.2> d5.1 e5.1 f5.2 e5.2 | e5.2> c5.2 a4.4 | bb4.2> c5.2 d5.2 f5.2 | e5.4 c5.4 | d5.2> d5.1 e5.1 f5.2 g5.2 | a5.4> g5.2 f5.2 | e5.2 f5.1 e5.1 c5.2 e5.2 | d5.8>",
                        "a4.2 a4.1 c5.1 d5.2 c5.2 | c5.2 a4.2 e4.4 | f4.2 a4.2 bb4.2 d5.2 | c5.4 g4.4 | a4.2 a4.1 c5.1 d5.2 e5.2 | f5.4 e5.2 d5.2 | c5.2 d5.1 c5.1 g4.2 c5.2 | a4.8",
                        "d3.2 d3.1 d3.1 a2.2 d3.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | bb2.2 bb2.1 bb2.1 f2.2 bb2.2 | c3.2 c3.1 c3.1 g2.2 c3.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | f2.2 f2.1 f2.1 c3.2 f2.2 | c3.2 c3.1 c3.1 g2.2 c3.2 | d3.2 d3.1 d3.1 d3.2 d3.2",
                        "d5.2> d5.1 e5.1 f5.1 g5.1 e5.2 | e5.2> d5.1 c5.1 a4.4 | bb4.2> c5.1 bb4.1 d5.2 f5.2 | e5.4 c5.2 d5.2 | d5.2> d5.1 e5.1 f5.1 e5.1 g5.2 | a5.3> bb5.1 g5.2 f5.2 | e5.2 f5.1 e5.1 c5.2 e5.2 | d5.8>"),
                    new Part("F C Bb Am Bb Dm C Dm",
                        "f5.3> e5.1 f5.2 a5.2 | g5.4 c5.4 | d5.3> c5.1 d5.2 f5.2 | e5.6 c5.2 | f5.3> g5.1 a5.2 bb5.2 | a5.2 g5.2 f5.2 d5.2 | e5.2 d5.2 e5.1 d5.1 c5.2 | d5.8>",
                        "a4.3 g4.1 a4.2 c5.2 | e5.4 g4.4 | bb4.3 a4.1 bb4.2 d5.2 | c5.6 a4.2 | d5.3 e5.1 f5.2 g5.2 | f5.2 e5.2 d5.2 a4.2 | c5.2 bb4.2 c5.1 bb4.1 g4.2 | a4.8",
                        "f2.2 f2.1 f2.1 c3.2 f2.2 | c3.2 c3.1 c3.1 g2.2 c3.2 | bb2.2 bb2.1 bb2.1 f2.2 bb2.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | bb2.2 bb2.1 bb2.1 f2.2 bb2.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | c3.2 c3.1 c3.1 g2.2 c3.2 | d3.2 d3.1 d3.1 d3.2 d3.2") });
                case 6: return (8, new[] {   // Der lange Weg, e-dorisch
                    new Part("Em D Em G Em C D Em",
                        "e4.2 g4.2 b4.3 a4.1 | f#4.2 a4.2 d5.4* | e5.2 d5.1 b4.1 g4.2 b4.2 | d5.3 b4.1 g4.4 | e5.3 d5.1 b4.2 g4.2 | c5.2 b4.1 a4.1 g4.2 e4.2 | f#4.2 a4.2 d4.2 f#4.2 | e4.8*",
                        "b3.2 e4.2 g4.3 f#4.1 | d4.2 f#4.2 a4.4 | g4.2 b4.1 g4.1 e4.2 g4.2 | b4.3 g4.1 d4.4 | g4.3 b4.1 g4.2 e4.2 | e4.2 g4.1 f#4.1 e4.2 c4.2 | d4.2 f#4.2 a3.2 d4.2 | b3.8",
                        "e2.4 b2.4 | d3.4 a2.4 | e3.4 b2.4 | g2.4 b2.4 | e3.4 e2.4 | c3.4 g2.4 | d3.4 a2.4 | e2.8",
                        "e4.2 g4.1 a4.1 b4.3 a4.1 | f#4.2 g4.1 a4.1 d5.4 | e5.1 f#5.1 d5.1 b4.1 g4.2 b4.2 | d5.2 e5.1 b4.1 g4.4 | e5.2 f#5.1 d5.1 b4.2 g4.2 | c5.1 d5.1 b4.1 a4.1 g4.2 e4.2 | f#4.1 g4.1 a4.2 d4.2 f#4.2 | e4.8&"),
                    new Part("G D C D G Am D Em",
                        "g4.2 b4.2 d5.4 | a4.2 d5.2 f#5.4* | g5.3 f#5.1 e5.2 c5.2 | d5.6 a4.2 | b4.2 d5.2 g5.3 f#5.1 | e5.2 c5.2 a4.4 | a4.1 b4.1 d5.2 f#4.2 a4.2 | e4.8",
                        "d4.2 g4.2 b4.4 | f#4.2 a4.2 d5.4 | e5.3 d5.1 c5.2 g4.2 | a4.6 f#4.2 | g4.2 b4.2 b4.3 d5.1 | c5.2 a4.2 e4.4 | f#4.1 g4.1 a4.2 d4.2 f#4.2 | b3.8",
                        "g2.4 d3.4 | d3.4 a2.4 | c3.4 e3.4 | d3.4 d3.4 | g2.4 b2.4 | a2.4 c3.4 | d3.4 d3.4 | e3.4 e2.4",
                        "g4.2 a4.1 b4.1 d5.4 | a4.2 b4.1 d5.1 f#5.4 | g5.2 a5.1 f#5.1 e5.2 c5.2 | d5.4 e5.1 d5.1 a4.2 | b4.2 c5.1 d5.1 g5.3 f#5.1 | e5.2 d5.1 c5.1 a4.4 | a4.1 b4.1 d5.1 a4.1 f#4.2 a4.2 | e4.8") });
                case 7: return (6, new[] {   // Mondwacht, d-dorisch
                    new Part("Dm Dm C Dm F C Am Dm",
                        "a4.4 g4.2 | f4.3 e4.1 d4.2 | e4.2 g4.2 c5.2 | a4.6 | c5.4 a4.2 | g4.3 a4.1 g4.2 | e4.2 c4.2 e4.2 | d4.6",
                        "f4.4 e4.2 | d4.3 c4.1 a3.2 | c4.2 e4.2 e4.2 | f4.6 | a4.4 f4.2 | e4.3 f4.1 e4.2 | c4.2 a3.2 c4.2 | a3.6",
                        "d3.6 | d3.4 a2.2 | c3.6 | d3.6 | f2.4 a2.2 | c3.6 | a2.6 | d3.6",
                        "a4.3 b4.1 g4.2 | f4.3 e4.1 d4.2 | e4.1 f4.1 g4.2 c5.2 | a4.6& | c5.3 d5.1 a4.2 | g4.2 f4.1 g4.1 a4.1 g4.1 | e4.1 d4.1 c4.2 e4.2 | d4.6"),
                    new Part("F C Dm Am Dm G C Dm",
                        "c5.3 d5.1 f5.2 | e5.4 c5.2 | d5.2 a4.2 f4.2 | e4.6 | d5.3 c5.1 a4.2 | b4.2 a4.2 g4.2 | e4.2 g4.2 c5.2 | d5.6",
                        "a4.3 b4.1 a4.2 | c5.4 g4.2 | f4.2 f4.2 d4.2 | c4.6 | f4.3 e4.1 f4.2 | g4.2 f4.2 d4.2 | c4.2 e4.2 g4.2 | a4.6",
                        "f2.4 a2.2 | c3.6 | d3.6 | a2.6 | d3.4 c3.2 | g2.4 b2.2 | c3.4 e3.2 | d3.6",
                        "c5.2 b4.1 d5.1 f5.2 | e5.3 d5.1 c5.2 | d5.1 c5.1 a4.2 f4.2 | e4.6 | d5.2 e5.1 c5.1 a4.2 | b4.2 c5.1 a4.1 g4.2 | e4.1 f4.1 g4.2 c5.2 | d5.6") });
                case 8: return (6, new[] {   // Salzwind, d-dorisch, wiegend wie ein Boot
                    new Part("Dm C Dm Dm G F Am Dm",
                        "d5.3 a4.2 d5.1 | e5.2 f5.1 g5.3* | a5.2 g5.1 f5.2 e5.1 | d5.3 a4.3 | b4.2 c5.1 d5.2 e5.1 | f5.2 e5.1 d5.2 c5.1 | e5.2 c5.1 a4.2 c5.1 | d5.6",
                        "f4.3 f4.2 a4.1 | c5.2 d5.1 e5.3 | f5.2 e5.1 d5.2 c5.1 | a4.3 f4.3 | g4.2 a4.1 b4.2 c5.1 | a4.2 c5.1 b4.2 a4.1 | c5.2 a4.1 e4.2 a4.1 | a4.6",
                        "d3.3 a2.3 | c3.3 e3.3 | d3.3 d3.3 | d3.3 a2.3 | g2.3 b2.3 | f2.3 a2.3 | a2.3 a2.3 | d3.6",
                        "d5.1 e5.1 d5.1 a4.2 d5.1 | e5.1 d5.1 f5.1 g5.3 | a5.1 b5.1 g5.1 f5.2 e5.1 | d5.2 e5.1 a4.3 | b4.1 a4.1 c5.1 d5.2 e5.1 | f5.1 g5.1 e5.1 d5.2 c5.1 | e5.1 d5.1 c5.1 a4.2 c5.1 | d5.6"),
                    new Part("F C G Dm F C Am Dm",
                        "a5.3 c6.2 a5.1 | g5.2 a5.1 g5.2 e5.1 | d5.2 g5.1 b5.2 g5.1 | a5.3 f5.3 | a5.3 c6.2 a5.1 | g5.2 f5.1 e5.2 g5.1 | f5.1 e5.1 d5.1 e5.2 c5.1 | d5.6",
                        "f5.3 a5.2 f5.1 | e5.2 f5.1 e5.2 c5.1 | b4.2 d5.1 g5.2 d5.1 | f5.3 d5.3 | f5.3 a5.2 f5.1 | e5.2 d5.1 c5.2 e5.1 | d5.1 c5.1 b4.1 c5.2 a4.1 | a4.6",
                        "f2.3 a2.3 | c3.3 c3.3 | g2.3 b2.3 | d3.3 d3.3 | f2.3 a2.3 | c3.3 c3.3 | a2.3 a2.3 | d3.6",
                        "a5.2 b5.1 c6.2 a5.1 | g5.1 a5.1 f5.1 e5.2 g5.1 | d5.1 e5.1 g5.1 b5.2 g5.1 | a5.2 g5.1 f5.3 | a5.1 g5.1 a5.1 c6.2 a5.1 | g5.1 a5.1 f5.1 e5.2 g5.1 | f5.1 e5.1 d5.1 e5.1 d5.1 c5.1 | d5.6"),
                    new Part("Dm Am F G Dm C Am Dm",
                        "d5.6 | c5.2 b4.1 a4.3 | c5.6 | b4.2 a4.1 g4.3 | f4.2 g4.1 a4.3 | c5.2 b4.1 c5.3 | e5.2 d5.1 c5.2 e5.1 | d5.6",
                        "a4.6 | e4.2 g4.1 e4.3 | a4.6 | g4.2 f4.1 d4.3 | d4.2 e4.1 f4.3 | g4.2 g4.1 e4.3 | c5.2 b4.1 a4.2 c5.1 | a4.6",
                        "d3.6 | a2.6 | f2.6 | g2.6 | d3.6 | c3.6 | a2.6 | d3.6") });
                case 9: return (6, new[] {   // Trotto: drei Abschnitte, jeder mit offenem und geschlossenem Schluss
                    new Part("A5 A5 G5 G5 A5 A5", "a4.2 a4.1 e5.1 a4.1 e5.1 | e5.2 d5.1 c5.1 b4.1 c5.1 | a4.1 g4.1 a4.1 b4.1 a4.1 b4.1 | g4.3 a4.2 b4.1 | c5.1 b4.1 a4.1 b4.2 f#4.1 | b4.3 -.3"),
                    new Part("A5 A5 G5 G5 G5 A5", "a4.2 a4.1 e5.1 a4.1 e5.1 | e5.2 d5.1 c5.1 b4.1 c5.1 | a4.1 g4.1 a4.1 b4.1 a4.1 b4.1 | g4.3 a4.2 b4.1 | d5.2 e5.1 d5.2 c5.1 | b4.0.5 a4.0.5 b4.1 g4.1 a4.3"),
                    new Part("G5 A5 G5 A5 A5 A5 G5 A5 A5", "d5.0.5 c5.0.5 b4.1 c5.1 d5.2 e5.1 | d5.0.5 c5.0.5 b4.1 c5.1 a4.1 g4.1 a4.1 | d5.0.5 c5.0.5 b4.1 c5.1 d5.2 e5.1 | d5.0.5 c5.0.5 b4.1 c5.1 a4.2 a4.1 | e5.1 a4.1 e5.1 e5.2 d5.1 | c5.1 b4.1 c5.1 a4.1 g4.1 a4.1 | b4.1 a4.1 b4.1 g4.3 | a4.2 b4.1 c5.1 b4.1 a4.1 | b4.2 f#4.1 b4.3"),
                    new Part("G5 A5 G5 A5 A5 A5 G5 G5 G5 A5", "d5.0.5 c5.0.5 b4.1 c5.1 d5.2 e5.1 | d5.0.5 c5.0.5 b4.1 c5.1 a4.1 g4.1 a4.1 | d5.0.5 c5.0.5 b4.1 c5.1 d5.2 e5.1 | d5.0.5 c5.0.5 b4.1 c5.1 a4.2 a4.1 | e5.1 a4.1 e5.1 e5.2 d5.1 | c5.1 b4.1 c5.1 a4.1 g4.1 a4.1 | b4.1 a4.1 b4.1 g4.3 | a4.2 b4.1 d5.2 e5.1 | d5.2 c5.1 b4.0.5 a4.0.5 b4.1 g4.1 | a4.3 -.3"),
                    new Part("A5 A5 A5 A5 A5 A5 G5 A5 A5", "a5.2 g5.0.5 f#5.0.5 e5.2 f#5.0.5 g5.0.5 | a5.2 g5.0.5 f#5.0.5 e5.3 | a5.2 g5.1 f#5.3 | a5.0.5 g5.0.5 f#5.1 g5.1 e5.3 | e5.1 a4.1 e5.1 e5.2 d5.1 | c5.1 b4.1 c5.1 a4.1 g4.1 a4.1 | b4.1 a4.1 b4.1 g4.3 | a4.2 b4.1 c5.1 b4.1 a4.1 | b4.2 f#4.1 b4.3"),
                    new Part("A5 A5 A5 A5 A5 A5 G5 G5 G5 A5", "a5.2 g5.0.5 f#5.0.5 e5.2 f#5.0.5 g5.0.5 | a5.2 g5.0.5 f#5.0.5 e5.3 | a5.2 g5.1 f#5.3 | a5.0.5 g5.0.5 f#5.1 g5.1 e5.3 | e5.1 a4.1 e5.1 e5.2 d5.1 | c5.1 b4.1 c5.1 a4.1 g4.1 a4.1 | b4.1 a4.1 b4.1 g4.3 | a4.2 b4.1 d5.2 e5.1 | d5.2 c5.1 b4.0.5 a4.0.5 b4.1 g4.1 | a4.3 -.3") });
                case 10: return (4, new[] {  // Stella splendens: Kehrvers mit zwei Schlüssen und Strophe
                    new Part("Dm Dm Dm C Gm C F G C", "a4.2 a4.1 g4.1 | a4.2 f4.2 | d4.2 f4.2 | g4.4 | bb4.1 a4.1 f4.1 g4.1 | e4.2 d4.2 | f4.2 g4.2 | g4.1 f4.1 d4.2 | c4.4",
                        "d4.2 d4.1 e4.1 | d4.2 d4.2 | d4.2 a3.2 | c4.4 | g4.1 f4.1 d4.1 c4.1 | c4.2 d4.2 | a3.2 c4.2 | c4.1 d4.1 b3.2 | c4.4",
                        "d3.4 | d3.4 | d3.2 a2.2 | c3.4 | g2.4 | c3.2 d3.2 | f2.2 c3.2 | g2.4 | c3.4",
                        "a4.2 a4.1 g4.1 | a4.1 g4.1 f4.2 | d4.1 e4.1 f4.2 | g4.4 | bb4.1 a4.1 f4.1 g4.1 | e4.2% d4.2 | f4.1 e4.1 g4.2 | g4.1 f4.1 d4.2 | c4.4"),
                    new Part("Dm Dm Dm C Gm C F C Dm", "a4.2 a4.1 g4.1 | a4.2 f4.2 | d4.2 f4.2 | g4.4 | bb4.1 a4.1 f4.1 g4.1 | e4.2 d4.2 | f4.2 g4.2 | g4.1 f4.1 d4.1 e4.0.5 c4.0.5 | d4.4",
                        "d4.2 d4.1 e4.1 | d4.2 d4.2 | d4.2 a3.2 | c4.4 | g4.1 f4.1 d4.1 c4.1 | c4.2 d4.2 | a3.2 c4.2 | c4.1 a3.1 a3.1 c4.1 | d4.4",
                        "d3.4 | d3.4 | d3.2 a2.2 | c3.4 | g2.4 | c3.2 d3.2 | f2.2 c3.2 | c3.4 | d3.4",
                        "a4.2 a4.1 g4.1 | a4.1 g4.1 f4.2 | d4.1 e4.1 f4.2 | g4.4 | bb4.1 a4.1 f4.1 g4.1 | e4.2% d4.2 | f4.1 e4.1 g4.2 | g4.1 f4.1 d4.1 e4.0.5 c4.0.5 | d4.4"),
                    new Part("Dm Am G C G F Dm", "d4.2 d4.2 | a4.2 b4.2 | d5.2 b4.2 | c5.1 a4.1 g4.2 | b4.2 c5.2 | a4.2 g4.1 f4.1 | f4.1 e4.1 d4.2",
                        "d4.2 a3.2 | c4.2 d4.2 | g4.2 g4.2 | e4.1 f4.1 e4.2 | g4.2 e4.2 | f4.2 e4.1 d4.1 | d4.1 c4.1 d4.2",
                        "d3.4 | a2.2 b2.2 | g2.4 | c3.4 | g2.2 c3.2 | f2.4 | d3.4") });
                case 11: return (6, new[] {  // L'homme armé, g-dorisch
                    new Part("Gm F Dm Gm Gm Gm F Dm Gm Dm Gm", "g4.4> g4.2 | c5.4> c5.2 | bb4.2 a4.4 | g4.6 | d5.2> d5.2 g4.2 | -.2 d5.2 d5.2 | d5.2 c5.4 | bb4.2 a4.4 | g4.6 | d5.2> d5.2 d5.2 | g4.6",
                        "d4.4 d4.2 | a4.4 a4.2 | g4.2 f4.4 | d4.6 | bb4.2 bb4.2 d4.2 | -.2 bb4.2 bb4.2 | bb4.2 a4.4 | g4.2 f4.4 | d4.6 | a4.2 a4.2 f4.2 | d4.6",
                        "g2.4 g2.2 | f2.4 f2.2 | g2.2 d3.4 | g2.6 | g2.4 g2.2 | g2.4 g2.2 | bb2.2 f2.4 | g2.2 d3.4 | g2.6 | d3.4 d3.2 | g2.6"),
                    new Part("Gm Bb Gm Dm Gm Bb Gm Gm F C Dm Dm", "g5.4> g5.2 | f5.4 f5.2 | g5.4 g5.2 | d5.6 | g5.4> g5.2 | f5.4 f5.2 | g5.4 g5.2 | d5.4 g5.2 | a5.4> g5.2 | f5.2 e5.4 | d5.6 | -.6",
                        "bb4.4 bb4.2 | d5.4 d5.2 | bb4.4 bb4.2 | a4.6 | bb4.4 bb4.2 | d5.4 d5.2 | bb4.4 bb4.2 | bb4.4 d5.2 | f5.4 e5.2 | d5.2 c5.4 | a4.6 | -.6",
                        "g2.4 g2.2 | bb2.4 bb2.2 | g2.4 g2.2 | d3.6 | g2.4 g2.2 | bb2.4 bb2.2 | g2.4 g2.2 | g2.4 g2.2 | f2.4 f2.2 | c3.2 c3.4 | d3.6 | d3.2 d3.2 d3.2"),
                    new Part("Gm F Dm Gm Gm Gm F Dm Gm", "g4.4> g4.2 | c5.4> c5.2 | bb4.2 a4.4 | g4.6 | d5.2> d5.2 g4.2 | -.2 d5.2 d5.2 | d5.2 c5.4 | bb4.2 a4.4 | g4.6",
                        "d4.4 d4.2 | a4.4 a4.2 | g4.2 f4.4 | d4.6 | bb4.2 bb4.2 d4.2 | -.2 bb4.2 bb4.2 | bb4.2 a4.4 | g4.2 f4.4 | d4.6",
                        "g2.4 g2.2 | f2.4 f2.2 | g2.2 d3.4 | g2.6 | g2.4 g2.2 | g2.4 g2.2 | bb2.2 f2.4 | g2.2 d3.4 | g2.6") });
                case 12: return (8, new[] {  // Sieg
                    new Part("D G C D", "d5.2> d5.1 d5.1 f#5.2 a5.2 | b5.3> a5.1 g5.2 b5.2 | c6.2> b5.1 a5.1 g5.4 | a5.8>",
                        "a4.2 a4.1 a4.1 d5.2 f#5.2 | g5.3 f#5.1 d5.2 g5.2 | g5.2 g5.1 f#5.1 e5.4 | f#5.8", "d3.4 d3.4 | g2.4 g2.4 | c3.4 c3.4 | d3.8") });
                case 14: return (6, new[] {  // Ut queant laxis, Hymnus der Franken: Jede Halbzeile setzt eine Stufe höher an. Danach ein eigener Lobgesang
                    new Part("F Dm Dm G C G F G C Dm Am F C Dm",
                        "c4.2 d4.2 f4.2 | d4.1 e4.1 d4.4 | d4.2 d4.2 c4.2 | d4.2 e4.4 | e4.1 f4.1 g4.2 e4.2 | d4.2 e4.1 c4.1 d4.2 | f4.2 g4.2 a4.2 | g4.2 f4.1 d4.1 d4.2 | g4.1 a4.1 g4.2 e4.2 | f4.2 g4.2 d4.2 | a4.2 g4.2 a4.2 | f4.2 g4.1 a4.1 a4.2 | g4.1 f4.1 d4.2 c4.2 | e4.2 d4.4",
                        "f3.2 a3.2 c4.2 | a3.1 b3.1 a3.4 | a3.2 a3.2 g3.2 | g3.2 b3.4 | c4.2 c4.2 g3.2 | b3.2 g3.2 g3.2 | c4.2 d4.2 e4.2 | d4.2 a3.1 b3.1 g3.2 | c4.2 c4.2 c4.2 | d4.2 d4.2 a3.2 | e4.2 d4.2 e4.2 | c4.2 d4.1 e4.1 f4.2 | e4.1 d4.1 a3.2 g3.2 | a3.2 a3.4",
                        "f2.4 c3.2 | d3.6 | d3.4 a2.2 | g2.6 | c3.4 e3.2 | g2.4 b2.2 | f2.4 a2.2 | g2.4 b2.2 | c3.4 c3.2 | d3.4 d3.2 | a2.4 c3.2 | f2.4 a2.2 | c3.4 g2.2 | d3.6",
                        "c4.2 d4.1 e4.1 f4.2 | d4.1 e4.1 d4.4* | d4.1 e4.1 d4.2 c4.2 | d4.2 e4.4% | e4.1 f4.1 g4.2 f4.1 e4.1 | d4.2 e4.1 c4.1 d4.2 | f4.2 g4.1 f4.1 a4.2 | g4.2% f4.1 d4.1 d4.2 | g4.1 a4.1 b4.1 g4.1 e4.2 | f4.2 g4.1 e4.1 d4.2 | a4.1 b4.1 g4.2 a4.2 | f4.2 g4.1 a4.1 a4.2 | g4.1 f4.1 d4.2 c4.2 | e4.2 d4.4&"),
                    new Part("F Am G Dm F C F Dm",
                        "a4.3 g4.1 a4.2 | c5.4 a4.2 | b4.2 a4.2 g4.2 | a4.6 | f4.2 g4.2 a4.2 | g4.3 f4.1 e4.2 | f4.2 e4.1 d4.1 c4.2 | d4.6",
                        "f4.3 e4.1 f4.2 | e4.4 e4.2 | d4.2 d4.2 b3.2 | d4.6 | c4.2 d4.2 e4.2 | e4.3 d4.1 c4.2 | a3.2 g3.2 g3.2 | a3.6",
                        "f2.4 c3.2 | a2.6 | g2.4 g2.2 | d3.6 | f2.4 a2.2 | c3.4 c3.2 | f2.4 a2.2 | d3.6",
                        "a4.2 b4.1 g4.1 a4.2 | c5.3 b4.1 a4.2 | b4.1 c5.1 a4.2 g4.2 | a4.6+ | f4.1 e4.1 g4.2 a4.2 | g4.2 a4.1 f4.1 e4.2 | f4.1 g4.1 e4.1 d4.1 c4.2 | d4.6") });
                case 15: return (6, new[] {  // Drømte mig en drøm, Weise der Wikinger; dazu eine eigene Antwort und ein Ruderlied
                    new Part("Dm Dm F Dm Dm Bb F Dm",
                        "f4.2 a4.1 g4.2 a4.1 | f4.2 e4.1 d4.2 f4.1 | a4.1 a4.1 a4.1 a4.2 f4.1 | d4.4 -.2 | f4.2 a4.1 g4.2 a4.1 | f4.2 e4.1 d4.2 f4.1 | a4.1 a4.1 a4.1 a4.2 f4.1 | d4.6",
                        "d4.2 f4.1 d4.2 f4.1 | d4.2 c4.1 a3.2 d4.1 | f4.1 f4.1 f4.1 f4.2 c4.1 | a3.4 -.2 | d4.2 f4.1 d4.2 f4.1 | d4.2 c4.1 bb3.2 d4.1 | f4.1 f4.1 f4.1 f4.2 c4.1 | a3.6",
                        "d3.3 d3.3 | d3.3 a2.3 | f2.3 f2.3 | d3.6 | d3.3 d3.3 | bb2.3 bb2.3 | f2.3 c3.3 | d3.6",
                        "f4.1 g4.1 a4.1 g4.2 a4.1 | f4.1 g4.1 e4.1 d4.2 f4.1 | a4.1 g4.1 a4.1 c5.1 a4.1 f4.1 | d4.4 -.2 | f4.2 a4.1 g4.1 a4.1 c5.1 | f4.2 e4.1 d4.1 e4.1 f4.1 | a4.1 a4.1 c5.1 a4.1 g4.1 f4.1 | d4.6"),
                    new Part("Dm C Dm Am F C Am Dm",
                        "d5.3> c5.1 a4.2 | g4.2 a4.1 c5.3 | d5.2 e5.1 f5.2 e5.1 | c5.2 a4.1 a4.3 | c5.2 d5.1 c5.2 a4.1 | g4.2 e4.1 g4.3 | a4.1 g4.1 a4.1 c5.2 a4.1 | d4.6",
                        "a4.3 g4.1 f4.2 | e4.2 f4.1 g4.3 | a4.2 c5.1 d5.2 c5.1 | a4.2 e4.1 e4.3 | a4.2 a4.1 a4.2 f4.1 | e4.2 c4.1 e4.3 | e4.1 e4.1 e4.1 g4.2 e4.1 | a3.6",
                        "d3.3 d3.3 | c3.3 c3.3 | d3.3 d3.3 | a2.3 a2.3 | f2.3 f2.3 | c3.3 c3.3 | a2.3 a2.3 | d3.3 d3.3",
                        "d5.2> e5.1 c5.1 a4.2 | g4.1 f4.1 a4.1 c5.3 | d5.1 c5.1 e5.1 f5.1 g5.1 e5.1 | c5.1 d5.1 c5.1 a4.3 | c5.1 d5.1 f5.1 c5.2 a4.1 | g4.1 f4.1 e4.1 g4.3 | a4.1 g4.1 a4.1 c5.1 d5.1 a4.1 | d4.6"),
                    new Part("Dm Am C Dm F F C Dm",
                        "d4.3> a4.3> | a4.6 | g4.3 f4.1 e4.2 | d4.6 | f4.3> c5.3> | c5.4 a4.2 | g4.2 a4.1 g4.1 e4.2 | d4.6",
                        "a3.3 d4.3 | e4.6 | e4.3 d4.1 c4.2 | a3.6 | a3.3 f4.3 | a4.4 f4.2 | e4.2 f4.1 e4.1 c4.2 | a3.6",
                        "d3.6 | a2.6 | c3.6 | d3.6 | f2.6 | f2.6 | c3.6 | d3.6") });
                case 16: return (8, new[] {  // Marsch der Janitscharen, eigener Satz im Makam Hicaz auf a: Marsch, hoher Teil, Ruhe mit Ney und Ud
                    new Part("A5 A5 D5 A5 A5 D5 A5 A5",
                        "a4.2> a4.1 bb4.1 c#5.2 d5.2 | e5.2 f5.1 e5.1 d5.2 c#5.2 | d5.2 e5.1 d5.1 c#5.2 bb4.2 | a4.4> a4.2> -.2 | e5.2> e5.1 f5.1 g5.2 f5.2 | e5.2 d5.1 e5.1 f5.1 e5.1 d5.2 | c#5.2 d5.1 c#5.1 bb4.2 c#5.2 | a4.4> a4.2> -.2", null,
                        "a2.2 a2.1 a2.1 e3.2 a2.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | a2.2 a2.2 a2.2 -.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | a2.2 a2.2 a2.2 -.2",
                        "a4.1> bb4.1 a4.1 bb4.1 c#5.1 d5.1 d5.2 | e5.1 f5.1 g5.1 f5.1 e5.1 d5.1 c#5.2 | d5.1 e5.1 f5.1 d5.1 c#5.1 d5.1 bb4.2 | a4.4> a4.2> -.2 | e5.1> d5.1 e5.1 f5.1 g5.2 f5.1 g5.1 | e5.1 f5.1 d5.1 e5.1 f5.1 e5.1 d5.2 | c#5.1 d5.1 e5.1 c#5.1 bb4.1 a4.1 c#5.2 | a4.4> a4.2> -.2"),
                    new Part("D5 G5 D5 A5 A5 G5 D5 A5",
                        "a5.3> g5.1 f5.2 e5.2 | g5.2 f5.1 g5.1 e5.4% | f5.2 e5.1 f5.1 d5.2 e5.2 | c#5.2 d5.1 c#5.1 bb4.2 a4.2 | e5.3> f5.1 g5.2 a5.2 | g5.2 f5.1 e5.1 f5.2 e5.2 | d5.1 e5.1 f5.1 e5.1 d5.1 c#5.1 bb4.2 | a4.4> a4.2> -.2", null,
                        "d3.2 d3.1 d3.1 a2.2 d3.2 | g2.2 g2.1 g2.1 d3.2 g2.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | a2.2 a2.1 a2.1 e3.2 a2.2 | g2.2 g2.1 g2.1 d3.2 g2.2 | d3.2 d3.1 d3.1 a2.2 d3.2 | a2.2 a2.2 a2.2 -.2",
                        "a5.2> g5.1 a5.1 g5.1 f5.1 e5.2 | g5.1 a5.1 g5.1 f5.1 e5.4+ | f5.1 g5.1 e5.1 f5.1 d5.2 e5.2 | c#5.1 d5.1 e5.1 c#5.1 bb4.2 a4.2 | e5.2> d5.1 e5.1 f5.1 g5.1 a5.2 | g5.1 a5.1 f5.1 e5.1 f5.1 g5.1 e5.2 | d5.1 e5.1 f5.1 e5.1 d5.1 c#5.1 bb4.2 | a4.4> a4.2> -.2"),
                    new Part("A A A A Dm Gm A A",
                        "e5.4 d5.1 e5.1 f5.2 | e5.6* d5.2 | c#5.3 d5.1 e5.2 d5.1 c#5.1 | bb4.2 c#5.2 a4.4 | a4.2 c#5.2 d5.2 e5.2 | g5.3 f5.1 e5.2 d5.2 | e5.1 d5.1 c#5.1 d5.1 c#5.2 bb4.2 | a4.8",
                        "c#5.4 a4.2 a4.2 | c#5.6 a4.2 | a4.3 a4.1 c#5.2 a4.2 | g4.2 g4.2 e4.4 | f4.2 a4.2 a4.2 c#5.2 | d5.3 d5.1 c#5.2 bb4.2 | c#5.2 a4.2 a4.2 g4.2 | e4.8",
                        "a2.8 | a2.8 | a2.4 e3.4 | a2.4 a2.4 | d3.4 a2.4 | g2.4 d3.4 | e3.4 a2.4 | a2.8",
                        "e5.3 f5.1 d5.1 e5.1 f5.2 | e5.4* g5.1 f5.1 e5.1 d5.1 | c#5.3 d5.1 e5.1 f5.1 d5.1 c#5.1 | bb4.1 c#5.1 d5.1 c#5.1 a4.4* | a4.1 bb4.1 c#5.2 d5.1 c#5.1 e5.2 | g5.3 a5.1 f5.1 e5.1 d5.2 | e5.1 f5.1 d5.1 e5.1 c#5.1 d5.1 bb4.2 | a4.8+") });
                default: return (8, new[] {  // Niederlage
                    new Part("Dm Am Bb Dm", "a4.4 g4.2 f4.2 | e4.4 c4.4 | d4.3 e4.1 f4.2 d4.2 | d4.8", "f4.4 e4.2 d4.2 | c4.4 a3.4 | bb3.3 c4.1 d4.2 bb3.2 | a3.8", "d3.8 | a2.8 | bb2.8 | d3.8") });
            }
        }
    }
}

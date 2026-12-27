# Kapelle

Mit diesem Werkzeug entsteht die Musik des Spiels. Es setzt die Stücke Ton für Ton aus Aufnahmen echter Instrumente zusammen, stellt die Musiker in einen gemeinsamen Raum und schreibt fertige Ogg-Dateien nach `../musik`. Das Spiel selbst braucht diesen Ordner nicht.

    ./holen.sh                                    # Aufnahmen holen (knapp 1 GB, einmalig; braucht git, curl, 7z)
    dotnet run -c Release -- spielen              # alle Stücke neu einspielen (braucht ffmpeg mit libvorbis)
    dotnet run -c Release -- spielen ../musik 8   # nur Stück 8
    dotnet run -c Release -- signale              # die kurzen Signale nach ../musik/signale

Umgebungsvariablen: `KAPELLE_TOENE` zeigt auf einen anderen Ordner mit den Aufnahmen, `WAV=1` behält die unkomprimierte Fassung, `STIMMEN=1` legt zusätzlich jede Stimme einzeln ab.
Danach das Projekt einmal in Godot öffnen (oder `godot --headless --path .. --import`), damit die Dateien übernommen werden. `cd ../Tests && dotnet run -c Release -- musik` prüft Satz und Dateien.

| Datei | Inhalt |
|---|---|
| `Pieces.cs`, `Score.cs` | Die Noten aller Stücke: Melodie, Unterstimme, Bass, Akkorde, Verzierungen |
| `Works.cs` | Besetzung: Wer spielt was, wo sitzt er, wie laut |
| `Signals.cs` | Kurze Signale: Hornruf bei einem Angriff, Kriegshorn und Fanfare für die Angriffswellen, ein Lautenton für jeden Befehl und mehr |
| `Players.cs`, `Pickers.cs` | Spielweise: Bogenwechsel, Atem, Bindungen, Anschlag, Zupfmuster, kleine Schwankungen in Einsatz und Stärke |
| `Bank.cs` | Liest die Aufnahmen ein, misst Tonhöhe und Lautheit |
| `Hall.cs` | Raum: frühe Rückwürfe, Nachhall, Endfassung |
| `Dsp.cs` | Filter, Faltung, Tonhöhenmessung |

## Quellen der Aufnahmen

Alle Aufnahmen stehen unter [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/deed.de): Ihre Urheber haben auf alle Rechte verzichtet, eine Nennung ist nicht verlangt. Hier stehen sie trotzdem, mit Dank.

| Sammlung | Aufgenommen von | Klingt hier als |
|---|---|---|
| [VSCO 2 Community Edition](https://github.com/sgossner/VSCO-2-CE), Versilian Studios | Sam Gossner, Simon Dalzell | Fidel, Gambe, tiefe und mittlere Streicher, Horn, Posaune, Boru (Trompete), Zurna (Oboe, geschärft), Kesselpauken, Feldtrommel, große Trommel |
| [Versilian Community Sample Library](https://github.com/sgossner/VCSL), Versilian Studios | Sam Gossner und Beitragende | Blockflöten (Sopran bis Bass), Renaissance-Orgel, Harfe, Cister, Psalter, Rahmentrommeln, Schnarrtrommel, Tamburin, Schellen, Becken, Glocken, Hammerschläge auf Holz |
| [FreePats: Spanish Classical Guitar](https://freepats.zenvoid.org/Guitar/acoustic-guitar.html), Fassung 2019-06-18 | FreePats-Projekt | Laute |
| [FreePats: Bagpipe](https://github.com/freepats/bagpipe), Fassung 2026-08-06 | Gilles Sadowski | Dudelsack mit Bordunen |

## Herkunft der Stücke

Zwölf Stücke und alle Begleitsätze sind eigens für dieses Spiel geschrieben. Fünf beruhen auf überlieferten, gemeinfreien Weisen:

- *Trotto*: Tanz aus einer italienischen Handschrift des 14. Jahrhunderts (London, British Library, Add. 29987)
- *Stella splendens*: Pilgertanz aus dem Llibre Vermell de Montserrat, Ende des 14. Jahrhunderts
- *L’homme armé*: Lied des 15. Jahrhunderts, Vorlage vieler Messen
- *Ut queant laxis*: Hymnus auf Johannes den Täufer; den Text schreibt man Paulus Diaconus zu, der eine Zeit lang am Hof Karls des Großen lebte. Die Weise steht bei Guido von Arezzo, 11. Jahrhundert, und gab den Tonsilben ihre Namen. Der zweite Teil ist neu.
- *Drømte mig en drøm*: Schluss des Codex Runicus, einer dänischen Runenhandschrift um 1300, ältestes weltliches Lied des Nordens, dessen Weise erhalten ist. Antwort und Ruderlied dazwischen sind neu.

Der *Marsch der Janitscharen* ist ein eigener Satz in der Tonleiter Hicaz, besetzt wie eine Heereskapelle der Osmanen: Zurnas, Boru, Kesselpauken, große Trommel, Becken und Schellen, im Mittelteil Flöte, Laute und Psalter anstelle von Ney, Ud und Kanun.

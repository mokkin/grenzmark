# Grenzmark

Eigenständiges Echtzeit-Strategiespiel für Linux und Windows, gebaut mit Godot 4.6 (.NET). Freie Partien ohne Kampagne für bis zu acht Spieler, jeder gegen jeden oder in Teams.
Name, Völker, Einheiten, Karten, Modelle, Regeln, Geräusche und Musik sind eigens für dieses Projekt entstanden; Modelle, Texturen, Töne und Musik werden im Code erzeugt, es gibt keine fremden Dateien.

## Spielen

Fertige Programme liegen nach dem Export in `Build/Linux/Grenzmark.x86_64` und `Build/Windows/Grenzmark.exe`. Eine Installation ist nicht nötig, .NET ist enthalten.
Beim ersten Start packt eine neue Fassung .NET in den Zwischenspeicher des Benutzers aus. Bis das Titelbild erscheint, darf dabei weder eine ältere Fassung noch ein zweites Fenster offen sein; sonst bricht der Start ab (`Failed to load hostfxr`). Danach laufen auf einem Rechner auch mehrere Fenster zugleich.
Unter Linux trägt `Grenzmark-einrichten.sh` aus dem Spielordner das Spiel samt Symbol ins Anwendungsmenü ein (`--entfernen` macht das rückgängig); unter Windows trägt die Programmdatei das Symbol selbst.
Voraussetzung ist eine Grafikkarte mit OpenGL 3.3. Läuft es zu langsam: *Optionen → Grafik* auf mittel oder niedrig, Schatten aus. `-- --probelauf=ORDNER --abschnitt=tempo` misst die Zeit je Bild mit verschiedenen Einstellungen.
Spielstände und Einstellungen: Linux `~/.local/share/godot/app_userdata/Grenzmark`, Windows `%APPDATA%\Godot\app_userdata\Grenzmark`.

## Bearbeiten und bauen

1. [Godot 4.6.3 **.NET**](https://godotengine.org/download) und das .NET 8 SDK installieren.
2. `project.godot` in Godot öffnen, F5 startet das Spiel.
3. Export: im Editor *Projekt → Exportieren* (Export-Vorlagen einmal herunterladen lassen) oder ohne Oberfläche:

       godot --headless --path . --export-release Linux Build/Linux/Grenzmark.x86_64
       godot --headless --path . --export-release Windows Build/Windows/Grenzmark.exe

## Mehrspieler

- *Mehrspieler → Freie Partie eröffnen* startet den Server im Spiel. Im lokalen Netz erscheint die Partie automatisch (UDP 47810).
- Über das Internet: TCP **47811** am Router zum Gastgeber weiterleiten oder ein VPN nutzen; Mitspieler geben Adresse und Port ein.
- Alle brauchen dieselbe Spielversion.
- **Einstieg in laufende Partien:** Wer beitritt, übernimmt einen Platz, den gerade der Computer führt. Dafür im Warteraum *Offene Plätze: Computer* wählen; offene Plätze schließen beim Start.
- Bricht eine Verbindung ab, übernimmt der Computer den Spieler. Beendet der Gastgeber, endet die Partie.
- Der Verkehr ist unverschlüsselt und es gibt kein Passwort. Lockstep heißt auch: jeder Rechner kennt den ganzen Spielstand,
  ein veränderter Client könnte den Kriegsnebel umgehen. Für Partien unter Bekannten gedacht.

## Spiel

- Rohstoffe: Nahrung, Holz, Stein, Silber; dazu Weizen, Mehl, Brot, Hopfen und Bier aus eigener Herstellung. Drei Epochen: Siedlung, Mark, Reich.
- Sechs Völker des 11. bis 15. Jahrhunderts mit eigener Bauweise, dazu 15 gemeinsame Einheiten, 20 Gebäude, 9 Burgteile, 20 Forschungen, Teams:

  | Volk | Vorteil | Spezialtruppe |
  |---|---|---|
  | Böhmen | Nahrung und Holz +15 % | Dreschflegler |
  | Sachsen | Stein und Silber +20 %, Fußtruppen +10 % Leben | Hammerträger |
  | Mongolen | Berittene 10 % schneller und günstiger | Bogenreiter |
  | Normannen | Bogenschützen +1 Reichweite, Türme 25 % günstiger | Harpunier |
  | Byzantiner | Heilung doppelt so schnell, besserer Tauschkurs | Kataphrakt |
  | Schotten | Gebäude kosten 15 % weniger Holz | Dickichtjäger |

- **Stimmung:** Steuern bringen Silber, drücken aber auf die Laune; Rationen, frisches Brot, Bier und Marksteine heben sie. Zufriedene Leute arbeiten bis zu 20 % schneller, und ab Stimmung 80 ziehen neue Siedler zu. Unter 25 packen welche ihr Bündel und gehen. Eingestellt wird alles im Stimmungsfeld (Knopf in der Kopfleiste oder Taste L).
- **Versorgung:** Weizenfeld, Mühle und Bäckerei liefern Brot, das dreimal so viele Leute sättigt wie dieselbe Menge Nahrung. Hopfengarten, Brauhaus und Schenke sorgen für Bier. Jeder Arbeitsplatz beschäftigt einen Siedler: Wer ihn baut, fängt dort gleich an, andere schickt ein Rechtsklick hin. Überschuss kauft der Handelsplatz.
- **Burgbau:** begehbare Mauern mit Treppen, Toren und Bastionen, Palisaden, Wassergräben mit Zugbrücke, Fallgruben, Pechfelder und Pechkessel. Feuerkörbe geben Schützen, Türmen und Bastionen Brandpfeile. Angreifer brechen Mauern, schütten Gräben zu oder steigen mit Sturmleitern hinauf.
- **Belagerungstürme** fassen acht Fußsoldaten. An der Mauer fällt die Brücke, die Besatzung stürmt den Wehrgang, drei Schützen geben von der Plattform Deckung. Ein angelegter Turm bleibt Aufgang für alle eigenen Fußtruppen. Gräben halten ihn auf.
- **Mineure** graben sich drei bis acht Felder vor der Mauer ein und bringen sie von unten zum Einsturz. Wer das Beben bemerkt, zerstört den Eingang oder gräbt einen Wassergraben über den Stollen: Dann läuft er voll.
- Schwierigkeitsgrad je Computergegner: *friedlich*, *leicht*, *mittel*, *schwer*, *meisterlich*. Bis *schwer* spielt der Computer nach denselben Regeln wie Menschen, nur *meisterlich* sammelt 20 % mehr. Ab *mittel* backt er Brot und umgibt sein Dorf mit einer Palisade. Ab *schwer* braut er auch Bier, baut eine Steinmauer samt Bastion und Wachen und greift Burgen mit Belagerungstürmen und Mineuren an. Werte in `src/Sim/Skill.cs`.
- Heer: Fußvolk, Schützen (Bogen, Armbrust), Reiterei (Lanzenreiter, Panzerreiter), Belagerung (Rammbock, Belagerungsturm, Mineur, Bolzenwerfer, Steinwerfer, Donnerrohr nach *Schießpulver*) und die Feste als stärkstes Bollwerk.
- Tiere: Schafe sind zahm, Rotwild flieht, Wildschweine wehren sich. Siedler jagen sie per Rechtsklick; Erlegtes verdirbt langsam. Sie halten Abstand voneinander und vom Wasser und gehen Vorbeikommenden aus dem Weg.
- Tag und Nacht wechseln etwa alle 14 Minuten, nur fürs Auge; abschaltbar unter *Optionen*.
- Vier Kartentypen; *Freiland* ist die große offene Karte mit reichen Vorkommen in der Mitte.
- Sieg durch Eroberung oder durch **Marksteine**: fünf Steine auf der Karte bringen dem Halter laufend Silber und Siegpunkte.
- Acht Musikstücke für Menü, Tag, Nacht und Kampf; eigener Regler unter *Optionen*.
- Steuerung: F1 im Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `src/Sim` | Deterministische Simulation (nur Ganzzahlen, ohne Engine): Regeln, Wegsuche, Karten, KI. Werte in `Defs.cs`, Stimmung in `WorldMood.cs`, Werkstätten in `WorldCraft.cs`. |
| `src/Net` | TCP-Lockstep, Warteraum, LAN-Suche, Spielstände (ohne Engine) |
| `src/Art` | Modelle (`Models.cs`, `Figures.cs`, `Machines.cs`, `Siege.cs`, `Ruins.cs`, `Animals.cs`), Felder und Werkstätten (`Supply.cs`), Skelett und Bewegungen (`Rig.cs`, `Motion*.cs`), Geräusche (`Tones.cs`), Musik (`Songs.cs`), bewegte Gebäudeteile (`Moving.cs`), Bauteile und Bauweise der Völker (`Kit.cs`), Oberflächentexturen (`Textures.cs`), Gelände (ohne Engine) |
| `src/Game` | Godot: Darstellung, Landschaft, Tageslauf, Kleingetier, Eingabe, Oberfläche, Ton |
| `shaders` | Oberflächen, Laub, Boden, Gras, Wasser |
| `Starter` | Symbol und Einrichtungsskript für Linux |
| `Tests` | Tests ohne Engine (.NET 8) |

In `Sim` niemals Gleitkommazahlen, Uhrzeit, Zufall der Engine oder die Reihenfolge von Dictionaries verwenden, sonst laufen die Rechner auseinander.

## Tests

    cd Tests
    dotnet run -c Release            # alles
    dotnet run -c Release -- net     # nur Netzwerk und Spielstände
    dotnet run -c Release -- musik ORDNER   # Musik als WAV ablegen, ebenso: toene ORDNER

Einzelne Gruppen: `net`, `regeln`, `versorgung`, `burg`, `belagerung`, `kisturm` (Computergegner erobern eine Burg), `tiere`, `figuren`, `bauten`, `toene`, `musik`, `kiburg1` bis `kiburg8` (Computergegner baut eine Burg), `stufen1` bis `stufen4` (Zweikämpfe der Schwierigkeitsgrade), `sim1` bis `sim7`. `duell 2 3 5` zeigt einen Zweikampf Minute für Minute (niedrigere Stufe, höhere Stufe, Partie).

Probelauf des echten Programms mit Maus- und Tastatureingaben, legt Bildschirmfotos ab:

    Grenzmark.x86_64 -- --probelauf=ORDNER --abschnitt=partie

Abschnitte: `menue`, `partie`, `spaet`, `schau`, `nacht`, `burg`, `kiburg`, `sturm`, `leitern`, `turm`, `mineure`, `ufer`, `siedlung`, `galerie`, `bewegung`, `klang`, `kampfklang`, `musik`, `tempo`; zusammen gestartet: `gastgeber`, `gast`, `nachzuegler`. In `galerie` und `bewegung` beschränkt die Umgebungsvariable `NUR=g18` den Lauf auf Blätter, deren Name das enthält; `NAH=x,y,z,Abstand` rückt in der Galerie näher heran.

## Geplant

1. Schiffe, Häfen und Fischerei
2. Reliquien, Handelskarren zwischen Verbündeten und Wunder als weiterer Weg zum Sieg

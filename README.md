# Grenzmark

Eigenständiges Echtzeit-Strategiespiel für Linux und Windows, gebaut mit Godot 4.6 (.NET). Freie Partien ohne Kampagne für bis zu acht Spieler, jeder gegen jeden oder in Teams.
Name, Völker, Einheiten, Karten, Modelle, Regeln, Geräusche und Musik sind eigens für dieses Projekt entstanden. Modelle, Texturen und Geräusche entstehen beim Start im Code. Die Musik und die kurzen Signale liegen als Ogg-Dateien in `musik`: eigene Sätze, eingespielt aus gemeinfreien Aufnahmen echter Instrumente (CC0, Quellen in [`Kapelle/README.md`](Kapelle/README.md)).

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
- Sechs Völker des 11. bis 15. Jahrhunderts mit eigener Bauweise, dazu 15 gemeinsame Einheiten, 5 gemeinsame Schiffe, 22 Gebäude, 9 Burgteile, 23 Forschungen, Teams:

  | Volk | Vorteil | Spezialtruppe |
  |---|---|---|
  | Böhmen | Nahrung und Holz +15 % | Dreschflegler |
  | Sachsen | Stein und Silber +20 %, Fußtruppen +10 % Leben | Hammerträger |
  | Mongolen | Berittene 10 % schneller und günstiger | Bogenreiter |
  | Normannen | Bogenschützen +1 Reichweite, Türme 25 % günstiger | Harpunier, Langschiff |
  | Byzantiner | Heilung doppelt so schnell, besserer Tauschkurs | Kataphrakt, Dromone |
  | Schotten | Gebäude kosten 15 % weniger Holz | Dickichtjäger |

- **Ausrichten:** Beim Platzieren dreht *R* das Gebäude (Umschalt+R zurück), oder man hält die Maustaste und zieht: Die Vorderseite folgt dem Zeiger, Loslassen baut. Aus der Vorderseite treten die Neuen heraus. Mauern, Tore, Treppen und Häfen richten sich nach ihrer Umgebung.
- **Sammelpunkt:** Rechtsklick mit einem ausgewählten Gebäude setzt eine Fahne, zu der alle neu Ausgebildeten gehen; solange es ausgewählt ist, führt ein Weg dorthin. Ein Rechtsklick auf das Gebäude selbst hebt den Sammelpunkt auf.
- **Karte drehen:** Strg halten und mit gedrückter linker Maustaste ziehen; ebenso Komma und Punkt, Strg + Mausrad oder die Pfeile an der Übersichtskarte; das N dort oder *Pos1* rückt die Ansicht wieder gerade.
- **Stimmung:** Steuern bringen Silber, drücken aber auf die Laune; Rationen, frisches Brot, Bier und Marksteine heben sie. Zufriedene Leute arbeiten bis zu 20 % schneller, und ab Stimmung 80 ziehen neue Siedler zu. Unter 25 packen welche ihr Bündel und gehen. Eingestellt wird alles im Stimmungsfeld (Knopf in der Kopfleiste oder Taste L).
- **Versorgung:** Weizenfeld, Mühle und Bäckerei liefern Brot, das dreimal so viele Leute sättigt wie dieselbe Menge Nahrung. Hopfengarten, Brauhaus und Schenke sorgen für Bier. Jeder Arbeitsplatz beschäftigt einen Siedler: Wer ihn baut, fängt dort gleich an, andere schickt ein Rechtsklick hin. Über unbesetzten Feldern und Werkstätten schwebt ein Schild, das sich anklicken lässt; der Knopf *Unbesetzt* oder Umschalt+Tab springt zum nächsten. Überschuss kauft der Handelsplatz.
- **Burgbau:** begehbare Mauern mit Treppen, Toren und Bastionen, Palisaden, Wassergräben mit Zugbrücke, Fallgruben, Pechfelder und Pechkessel. Feuerkörbe geben Schützen, Türmen und Bastionen Brandpfeile. Angreifer brechen Mauern, schütten Gräben zu oder steigen mit Sturmleitern hinauf.
- **Wachen:** Wer auf der eigenen Mauer steht, bleibt oben. Liegt ein befohlenes Ziel außer Reichweite, rücken Schützen auf dem Wehrgang nach. Nahkämpfer verlassen die Mauer nur auf Befehl und kehren danach auf ihren Posten zurück.
- **Besatzung:** Der Wachturm fasst fünf Leute zu Fuß, die Feste zwölf, auch Reiter. Rechtsklick auf das Bauwerk oder *Besetzen* schickt sie hinein. Schützen schießen sichtbar von oben mit und reichen weiter, Siedler und Nahkämpfer reichen Pfeile zu, Verletzte erholen sich. *Alle heraus* leert es, ein Klick auf ein Bild holt einen Einzelnen. Fällt das Bauwerk, stehen alle verletzt im Freien.
- **Stellung halten** (A): Die Truppe bekämpft nur, was in Reichweite kommt, und setzt niemandem nach. **Gebiet bewachen** (S): Klick setzt die Mitte, Ziehen den Umkreis. Die Truppe verteilt sich darin, bekämpft jeden Eindringling, verlässt das Gebiet nicht und kehrt danach auf ihre Plätze zurück.
- **Siedler** schlagen zurück, wenn sie angegriffen werden, und arbeiten danach weiter. Gegen Truppen richten sie wenig aus, Belagerungsgerät ohne Geleit zerlegen sie aus der Nähe.
- **Rammböcke** stellen sich gerade vor die Wand, bis zu drei Schulter an Schulter an derselben Bresche. Steht eine Mauer zwischen ihnen und dem befohlenen Ziel, brechen sie erst diese und ziehen dann weiter.
- **Belagerungstürme** fassen acht Fußsoldaten. An der Mauer fällt die Brücke, die Besatzung stürmt den Wehrgang, drei Schützen geben von der Plattform Deckung. Ein angelegter Turm bleibt Aufgang für alle eigenen Fußtruppen. Gräben halten ihn auf.
- **Mineure** graben sich drei bis acht Felder vor der Mauer ein und bringen sie von unten zum Einsturz. Wer das Beben bemerkt, zerstört den Eingang oder gräbt einen Wassergraben über den Stollen: Dann läuft er voll.
- **Seefahrt:** Der Hafen am Ufer baut Fischerkahn, Lastkahn, Kriegskogge, Brander und Donnerkogge, nimmt Fang und Rohstoffe an und bessert Schiffe aus. Fischerkähne holen Schwärme ein und setzen Reusen, die nie versiegen. Lastkähne bringen zehn Einheiten samt Reitern und Belagerungsgerät über das Wasser und landen an jedem Ufer. Vom Land aus treffen nur Schützen, Türme und Geschütze ein Schiff.
- Schwierigkeitsgrad je Computergegner: *friedlich*, *leicht*, *mittel*, *schwer*, *meisterlich*. Bis *schwer* spielt der Computer nach denselben Regeln wie Menschen, nur *meisterlich* sammelt 20 % mehr. Ab *mittel* backt er Brot und umgibt sein Dorf mit einer Palisade. Ab *schwer* braut er auch Bier, baut eine Steinmauer samt Bastion und Wachen und greift Burgen mit Belagerungstürmen und Mineuren an. Auf Seekarten fischt er, baut eine Flotte und landet mit Lastkähnen. Werte in `src/Sim/Skill.cs`.
- Heer: Fußvolk, Schützen (Bogen, Armbrust), Reiterei (Lanzenreiter, Panzerreiter), Belagerung (Rammbock, Belagerungsturm, Mineur, Bolzenwerfer, Steinwerfer, Donnerrohr nach *Schießpulver*) und die Feste als stärkstes Bollwerk.
- Tiere: Schafe sind zahm, Rotwild flieht, Wildschweine wehren sich. Siedler jagen sie per Rechtsklick; Erlegtes verdirbt langsam. Sie halten Abstand voneinander und vom Wasser und gehen Vorbeikommenden aus dem Weg.
- Tag und Nacht wechseln etwa alle 14 Minuten, nur fürs Auge; abschaltbar unter *Optionen*.
- Sieben Kartentypen: *Flusstal*, *Hochwald*, *Heide* und *Freiland* (große offene Karte mit reichen Vorkommen in der Mitte), dazu drei Seekarten: *Binnenmeer* (ein Meer in der Mitte), *Küste* (ein Festland, ringsum die See) und *Inseln* (jeder auf seiner eigenen).
- Sieg durch Eroberung oder durch **Marksteine**: fünf Steine auf der Karte bringen dem Halter laufend Silber und Siegpunkte.
- Zwölf Musikstücke für Menü, Tag, Nacht, See und Kampf, dazu je eines für Sieg und Niederlage; eigener Regler unter *Optionen*.
- Steuerung: F1 im Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `src/Sim` | Deterministische Simulation (nur Ganzzahlen, ohne Engine): Regeln, Wegsuche, Karten, KI. Werte in `Defs.cs`, Stimmung in `WorldMood.cs`, Werkstätten in `WorldCraft.cs`, Seefahrt in `WorldSea.cs`. |
| `src/Net` | TCP-Lockstep, Warteraum, LAN-Suche, Spielstände (ohne Engine) |
| `src/Art` | Modelle (`Models.cs`, `Figures.cs`, `Machines.cs`, `Siege.cs`, `Ruins.cs`, `Animals.cs`), Felder und Werkstätten (`Supply.cs`), Schiffe und Häfen (`Ships.cs`, `Warships.cs`, `Harbor.cs`), Skelett und Bewegungen (`Rig.cs`, `Motion*.cs`), Geräusche (`Tones.cs`), Verzeichnis der Musik (`Songs.cs`), bewegte Gebäudeteile (`Moving.cs`), Bauteile und Bauweise der Völker (`Kit.cs`), Oberflächentexturen (`Textures.cs`), Gelände (ohne Engine) |
| `src/Game` | Godot: Darstellung, Landschaft, Tageslauf, Kleingetier, Eingabe (`Match.cs`, Bauplatz in `MatchBuild.cs`), Oberfläche (`Hud*.cs`), Ton |
| `musik` | Die fertig eingespielten Stücke, in `signale` die kurzen Signale für Meldungen |
| `Kapelle` | Werkzeug, das die Musik einspielt: Noten, Musiker, Raumklang. Das Spiel braucht es nicht. |
| `shaders` | Oberflächen, Laub, Boden, Gras, Wasser |
| `Starter` | Symbol und Einrichtungsskript für Linux |
| `Tests` | Tests ohne Engine (.NET 8) |

In `Sim` niemals Gleitkommazahlen, Uhrzeit, Zufall der Engine oder die Reihenfolge von Dictionaries verwenden, sonst laufen die Rechner auseinander.

## Tests

    cd Tests
    dotnet run -c Release            # alles
    dotnet run -c Release -- net     # nur Netzwerk und Spielstände
    dotnet run -c Release -- toene ORDNER   # alle Geräusche als WAV ablegen

Einzelne Gruppen: `net`, `netzsee` (Netzpartie auf einer Seekarte), `regeln`, `richtung` (Ausrichtung der Gebäude, Sammelpunkte), `versorgung`, `karten` (Seekarten), `schiffe`, `landung` (zufällige Befehle auf See, nachgerechnet), `burg`, `wache` (Wachen auf der Mauer, Rammböcke davor), `posten` (Besatzung, Siedler, Stellung und Gebiet), `kiposten` (Computergegner und ihre Türme), `belagerung`, `kisturm` (Computergegner erobern eine Burg), `tiere`, `figuren`, `bauten`, `toene`, `musik`, `kiburg1` bis `kiburg8` (Computergegner baut eine Burg), `kisee1` bis `kisee8` (Computergegner auf See), `stufen1` bis `stufen4` (Zweikämpfe der Schwierigkeitsgrade), `sim1` bis `sim11`. `duell 2 3 5` zeigt einen Zweikampf Minute für Minute (niedrigere Stufe, höhere Stufe, Partie).

Probelauf des echten Programms mit Maus- und Tastatureingaben, legt Bildschirmfotos ab:

    Grenzmark.x86_64 -- --probelauf=ORDNER --abschnitt=partie

Abschnitte: `menue`, `symbole`, `partie`, `spaet`, `schau`, `nacht`, `burg`, `kiburg`, `sturm`, `leitern`, `turm`, `mineure`, `ufer`, `siedlung`, `bau`, `drehen`, `seiten`, `wache`, `posten`, `gebiet`, `seefahrt`, `see`, `seeschlacht`, `werft`, `ende`, `galerie`, `bewegung`, `klang`, `kampfklang`, `musik`, `tempo`; zusammen gestartet: `gastgeber`, `gast`, `nachzuegler`. In `galerie`, `bewegung`, `werft`, `see` und `seeschlacht` beschränkt die Umgebungsvariable `NUR=g18` den Lauf auf Blätter, deren Name das enthält; `NAH=x,y,z,Abstand` rückt in der Galerie näher heran.

## Geplant

Reliquien, Handelskarren zwischen Verbündeten und Wunder als weiterer Weg zum Sieg.

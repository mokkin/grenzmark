# Grenzmark

Eigenständiges Echtzeit-Strategiespiel für Linux und Windows, gebaut mit Godot 4.6 (.NET). Freie Partien ohne Kampagne für bis zu acht Spieler, jeder gegen jeden oder in Teams.
Name, Völker, Einheiten, Karten, Modelle, Regeln, Geräusche und Musik sind eigens für dieses Projekt entstanden; Modelle, Texturen, Töne und Musik werden im Code erzeugt, es gibt keine fremden Dateien.

## Spielen

Fertige Programme liegen nach dem Export in `Build/Linux/Grenzmark.x86_64` und `Build/Windows/Grenzmark.exe`. Eine Installation ist nicht nötig, .NET ist enthalten.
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

- Rohstoffe: Nahrung, Holz, Stein, Silber. Drei Epochen: Siedlung, Mark, Reich.
- Sechs Völker mit eigener Bauweise, eigenen Vorteilen und je einer Spezialtruppe, 13 gemeinsame Einheiten, 14 Gebäude, 19 Forschungen, Teams.
- Schwierigkeitsgrad je Computergegner: *friedlich*, *leicht*, *mittel*, *schwer*, *meisterlich*. Bis *schwer* spielt der Computer nach denselben Regeln wie Menschen, nur *meisterlich* sammelt 20 % mehr. Werte in `src/Sim/Skill.cs`.
- Heer: Fußvolk, Schützen (Bogen, Armbrust), Reiterei (Lanzenreiter, Panzerreiter), Belagerung (Rammbock, Bolzenwerfer, Steinwerfer, Donnerrohr nach *Schießpulver*) und die Feste als stärkstes Bollwerk.
- Tiere: Schafe sind zahm, Rotwild flieht, Wildschweine wehren sich. Siedler jagen sie per Rechtsklick; Erlegtes verdirbt langsam.
- Tag und Nacht wechseln etwa alle 14 Minuten, nur fürs Auge; abschaltbar unter *Optionen*.
- Vier Kartentypen; *Freiland* ist die große offene Karte mit reichen Vorkommen in der Mitte.
- Sieg durch Eroberung oder durch **Marksteine**: fünf Steine auf der Karte bringen dem Halter laufend Silber und Siegpunkte.
- Acht Musikstücke für Menü, Tag, Nacht und Kampf; eigener Regler unter *Optionen*.
- Steuerung: F1 im Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `src/Sim` | Deterministische Simulation (nur Ganzzahlen, ohne Engine): Regeln, Wegsuche, Karten, KI. Werte in `Defs.cs`. |
| `src/Net` | TCP-Lockstep, Warteraum, LAN-Suche, Spielstände (ohne Engine) |
| `src/Art` | Modelle (`Models.cs`, `Figures.cs`, `Machines.cs`, `Animals.cs`), Skelett und Bewegungen (`Rig.cs`, `Motion*.cs`), Geräusche (`Tones.cs`), Musik (`Songs.cs`), Bauteile und Bauweise der Völker (`Kit.cs`), Oberflächentexturen (`Textures.cs`), Gelände (ohne Engine) |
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

Einzelne Gruppen: `net`, `regeln`, `figuren`, `toene`, `musik`, `stufen1` bis `stufen4` (Zweikämpfe der Schwierigkeitsgrade), `sim1` bis `sim7`.

Probelauf des echten Programms mit Maus- und Tastatureingaben, legt Bildschirmfotos ab:

    Grenzmark.x86_64 -- --probelauf=ORDNER --abschnitt=partie

Abschnitte: `menue`, `partie`, `spaet`, `schau`, `nacht`, `galerie`, `bewegung`, `klang`, `kampfklang`, `musik`, `tempo`; zusammen gestartet: `gastgeber`, `gast`, `nachzuegler`.

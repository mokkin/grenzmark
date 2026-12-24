# Grenzmark

Eigenständiges Echtzeit-Strategiespiel für Linux und Windows (Unity 6000.0 LTS), freie Partien ohne Kampagne für bis zu acht Spieler, jeder gegen jeden oder in Teams.
Name, Völker, Einheiten, Karten, Modelle, Regeln und Geräusche sind eigens für dieses Projekt entstanden; Modelle und Töne werden im Code erzeugt, es gibt keine fremden Dateien.

## Starten

1. Im Unity Hub **6000.0.85f1** (oder neuere 6000.0 LTS) installieren, dazu die Module
   *Linux Build Support (Mono)* bzw. *Windows Build Support (Mono)* für das jeweils andere System.
2. Ordner als Projekt öffnen. Beim ersten Öffnen wird die Szene `Assets/Scenes/Grenzmark.unity` angelegt.
3. Play drücken.

Fertige Programme: Menü **Grenzmark → Bauen**, oder ohne Oberfläche:

    <Unity> -batchmode -quit -projectPath . -executeMethod Grenzmark.EditorTools.Builder.BuildAll -logFile -

Ergebnis: `Build/Linux/Grenzmark.x86_64` und `Build/Windows/Grenzmark.exe`.
Nach dem ersten Öffnen die von Unity erzeugten `.meta`-Dateien, `ProjectSettings/` und `Packages/packages-lock.json` mit einchecken.

## Mehrspieler

- *Mehrspieler → Partie eröffnen* startet den Server im Spiel. Im lokalen Netz erscheint die Partie automatisch (UDP 47810).
- Über das Internet: TCP **47811** am Router zum Gastgeber weiterleiten oder ein VPN nutzen; Mitspieler geben Adresse und Port ein.
- Linux und Windows spielen zusammen, alle brauchen dieselbe Spielversion.
- **Einstieg in laufende Partien:** Wer beitritt, übernimmt einen Platz, den gerade der Computer führt. Der Rechner holt die bisherige Partie im Schnelldurchlauf nach.
- Bricht eine Verbindung ab, übernimmt der Computer den Spieler. Beendet der Gastgeber, endet die Partie.
- Der Verkehr ist unverschlüsselt und es gibt kein Passwort. Lockstep heißt auch: jeder Rechner kennt den ganzen Spielstand,
  ein veränderter Client könnte den Kriegsnebel umgehen. Für Partien unter Bekannten gedacht.

## Spiel

- Rohstoffe: Nahrung, Holz, Stein, Silber. Drei Epochen: Siedlung, Mark, Reich.
- Sechs Völker mit eigenen Vorteilen und je einer Spezialtruppe, 9 gemeinsame Einheiten, 13 Gebäude, 11 Forschungen, drei KI-Stärken, Teams.
- Vier Kartentypen; *Freiland* ist die große offene Karte mit reichen Vorkommen in der Mitte.
- Heilkundige, Rammböcke und ein Handelsplatz zum Tauschen von Rohstoffen.
- Sieg durch Eroberung oder durch **Marksteine**: fünf Steine auf der Karte bringen dem Halter laufend Silber und Siegpunkte.
- Steuerung: F1 im Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `Assets/Scripts/Sim` | Deterministische Simulation (nur Ganzzahlen, ohne Unity): Regeln, Wegsuche, Karten, KI. Werte in `Defs.cs`. |
| `Assets/Scripts/Net` | TCP-Lockstep, Warteraum, LAN-Suche, Spielstände (ohne Unity) |
| `Assets/Scripts/Art` | Modelle und Gelände als Code (ohne Unity) |
| `Assets/Scripts/Game` | Unity: Darstellung, Eingabe, Oberfläche, Ton |
| `Assets/Editor` | Einrichtung und Builds |
| `Tests` | Tests ohne Unity (.NET 8) |

In `Sim` niemals Gleitkommazahlen, Uhrzeit, `UnityEngine.Random` oder die Reihenfolge von Dictionaries verwenden, sonst laufen die Rechner auseinander.

## Tests

    cd Tests
    dotnet run -c Release            # alles
    dotnet run -c Release -- net     # nur Netzwerk und Spielstände
    dotnet run -c Release -- bilder  # Vorschaubilder nach Tests/out

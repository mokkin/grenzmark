# Grenzmark

Eigenständiges Echtzeit-Strategiespiel für Linux und Windows, gebaut mit Godot 4.6 (.NET). Freie Partien ohne Kampagne für bis zu acht Spieler, jeder gegen jeden oder in Teams; oder gemeinsam: bis zu fünf halten eine Burg gegen Angriffswellen des Computers.
Name, Völker, Einheiten, Karten, Modelle, Regeln, Geräusche und Musik sind eigens für dieses Projekt entstanden. Modelle und Geräusche entstehen beim Start im Code. Die Oberflächen (`stoffe`) und viele Formen (`formen`) sind aus gemeinfreien Aufnahmen und Scans gewonnen (CC0), Gang, Arbeit und Kampf der Figuren aus Bewegungsaufnahmen der Carnegie Mellon University (Quellen in [`Werkstatt/README.md`](Werkstatt/README.md)). Die Musik und die kurzen Signale liegen als Ogg-Dateien in `musik`: eigene Sätze, eingespielt aus gemeinfreien Aufnahmen echter Instrumente (CC0, Quellen in [`Kapelle/README.md`](Kapelle/README.md)).

## Spielen

Die fertigen Pakete stehen unter [Releases](https://github.com/mokkin/grenzmark/releases): `Grenzmark-…-Linux.zip` oder `Grenzmark-…-Windows.zip` ganz entpacken, im Ordner `Grenzmark` das Programm `Grenzmark.x86_64` oder `Grenzmark.exe` starten. Eine Installation ist nicht nötig, .NET ist enthalten: Es liegt im Ordner `data_Grenzmark_…` neben dem Programm, beide gehören zusammen. Auf einem Rechner laufen auch mehrere Fenster zugleich.
Fassungen bis 0.10 haben .NET beim ersten Start ausgepackt, unter Linux nach `~/.cache/data_Grenzmark_linuxbsd_x86_64`, unter Windows nach `%LOCALAPPDATA%\data_Grenzmark_windows_x86_64`. Wer sie nicht mehr spielt, kann diesen Ordner löschen.
Unter Linux trägt `Grenzmark-einrichten.sh` aus dem Spielordner das Spiel samt Symbol ins Anwendungsmenü ein (`--entfernen` macht das rückgängig); unter Windows trägt die Programmdatei das Symbol selbst.
Voraussetzung ist eine Grafikkarte mit OpenGL 3.3. Vor dem ersten Titelbild bereitet das Spiel die Grafik für diesen Rechner vor, ein Balken zeigt, wie weit es ist; ab dem zweiten Start geht das schnell, erst nach einem neuen Grafiktreiber oder einer neuen Fassung dauert es noch einmal. Beim ersten Start richtet sich die Grafikstufe nach der Karte: *hoch* auf eigenständigen Karten, *mittel* auf Grafikeinheiten im Prozessor. Läuft es zu langsam: *Optionen → Grafik* eine Stufe tiefer, Schatten aus. `-- --probelauf=ORDNER --abschnitt=tempo` misst die Zeit je Bild mit verschiedenen Einstellungen.
Spielstände, Aufzeichnungen und Einstellungen: Linux `~/.local/share/godot/app_userdata/Grenzmark`, Windows `%APPDATA%\Godot\app_userdata\Grenzmark`.

## Bearbeiten und bauen

1. [Godot 4.6.3 **.NET**](https://godotengine.org/download) und das .NET 8 SDK installieren.
2. `project.godot` in Godot öffnen, F5 startet das Spiel.
3. Export: im Editor *Projekt → Exportieren* (Export-Vorlagen einmal herunterladen lassen) oder ohne Oberfläche:

       godot --headless --path . --export-release Linux Build/Linux/Grenzmark.x86_64
       godot --headless --path . --export-release Windows Build/Windows/Grenzmark.exe

   `python3 Starter/packen.py` macht daraus die ZIP-Dateien in `Build`.

### Neue Version

GitHub baut die Pakete bei jeder neuen Version selbst ([`pakete.yml`](.github/workflows/pakete.yml)):

1. Nummer in `project.godot` (`config/version`) und zweimal in `export_presets.cfg` setzen, dort mit `.0` am Ende, und in [`Neuigkeiten.md`](Neuigkeiten.md) einen Abschnitt mit dieser Nummer anlegen.
2. Beides nach `main` hochladen. Danach entstehen beide Pakete und der Vermittler, und das Spiel wird unter Linux und Windows kurz angespielt. Die Pakete hängen zwei Wochen lang am Lauf unter *Actions → Pakete*.
3. Zum Veröffentlichen auf GitHub unter *Releases → Draft a new release* das Schild `v0.17.1` anlegen und auf *Publish release* klicken. Der Ablauf legt die Pakete dann dauerhaft dazu, mit dem Text aus `Neuigkeiten.md`, wenn man selbst nichts schreibt.

## Mehrspieler

- *Mehrspieler → Partie eröffnen* startet den Server im Spiel. Im lokalen Netz erscheint die Partie automatisch (UDP 47810).
- **Über das Internet:** Im Warteraum *Übers Internet einladen* anklicken, die Einladung kopieren und verschicken. Mitspieler kopieren die Nachricht und klicken unter *Mehrspieler* neben „Einladung“ auf *Einfügen*. Am Router muss niemand etwas einstellen; mehr dazu unten.
- Mit *Adresse und Port* geht es weiterhin von Hand: TCP **47811** am Router zum Gastgeber weiterleiten oder ein VPN nutzen.
- Alle brauchen dieselbe Spielversion.
- **Überfälle zu mehreren:** Im Warteraum schaltet der Gastgeber oben von *Freie Partie* auf *Überfälle* um. Bis zu fünf verteidigen dieselbe Burg, freie Plätze übernimmt auf Wunsch der Computer.
- **Einstieg in laufende Partien:** Wer beitritt, übernimmt einen Platz, den gerade der Computer führt. Dafür im Warteraum *Offene Plätze: Computer* wählen; offene Plätze schließen beim Start.
- **Anhalten** (P): Die Partie steht für alle, bis jemand sie weiterlaufen lässt; vorher zählt es drei Sekunden herunter. Befehle lassen sich in der Pause schon erteilen. In freien Partien darf jeder fünfmal anhalten, bei Überfällen beliebig oft.
- **Abgerissene Verbindung:** Die Partie wartet eine halbe Minute auf die Rückkehr, mit *Länger warten* auch ohne Frist. Danach führt der Computer den Platz, bis derjenige wieder da ist.
- **Ohne den Gastgeber weiter:** Geht der Gastgeber oder fällt sein Rechner aus, führt ein anderer Mitspieler die Partie weiter, und alle Programme finden von selbst zu ihm, auch übers Internet. Der frühere Gastgeber kann als Gast zurückkommen. Fragt Windows beim Beitreten nach der Firewall, den Zugriff erlauben, sonst kommt der eigene Rechner dafür nicht in Frage.
- **Speichern und gemeinsam fortsetzen:** F5 speichert, das darf jeder. Später eröffnet einer die Partie mit *Spiel laden → Im Netz weiter*. Sie wartet, bis die Mitspieler von damals wieder da sind, und jeder findet auf seinen Platz zurück. Wer fehlt, den vertritt der Computer.
- **Zeichen** (M): Ein Klick ins Gelände oder auf die Übersichtskarte zeigt den Verbündeten eine Stelle, ein Klick auf einen Gegner ruft zum Angriff, einer auf etwas Eigenes bittet um Hilfe. Verbündete Computer schicken Truppen, wenn sie welche übrig haben, und bitten selbst um Hilfe.
- **Nachrichten:** Enter schreibt an alle, Umschalt+Enter nur ans Team.
- **Zuschauer:** Mit *Nur zusehen* unter *Mehrspieler* kommt man ohne eigene Siedlung in eine Partie. In freien Partien legt der Gastgeber fest, ob Zuschauer alles sofort, zwei Minuten später oder gar nicht sehen. Bei Überfällen sind sie immer willkommen. *Mitspielen* übernimmt einen Platz, den der Computer führt.
- Der Verkehr ist unverschlüsselt und es gibt kein Passwort. Lockstep heißt auch: jeder Rechner kennt den ganzen Spielstand,
  ein veränderter Client könnte den Kriegsnebel umgehen. Für Partien unter Bekannten gedacht.
- Damit die Partie auch ohne den Gastgeber weitergeht, erfahren alle Mitspieler voneinander, unter welchen Adressen ihre Rechner zu erreichen sind.

### Wie die Partie durchs Internet kommt

1. Gastgeber und Gast fragen STUN-Server (Cloudflare, Google, sipgate, Nextcloud), unter welcher Adresse sie von außen zu sehen sind. Die Server erfahren dabei nur die IP-Adresse. Das geschieht erst, wenn der Gastgeber die Tafel öffnet oder der Gast eine Einladung einfügt. Danach fragen auch die übrigen Mitspieler dieser Partie, denn jeder von ihnen könnte sie später weiterführen. Die Umgebungsvariable `GRENZMARK_STUN=server:port,server:port` ersetzt die Liste, `GRENZMARK_STUN=keine` schaltet die Abfrage ab.
2. Der Gastgeber bittet seinen Router um eine Freigabe für einen UDP-Anschluss (NAT-PMP oder UPnP), bevorzugt **47811**. Klappt das, genügt die Einladung. Kommt der Gast trotzdem nicht herein, versucht sein Spiel dasselbe an seinem Router. Am Ende nimmt das Spiel die Freigabe zurück.
3. Sonst klopfen beide Seiten gleichzeitig beieinander an, dann halten beide Router die Pakete für erwartet. Dafür schickt der Gast dem Gastgeber eine kurze Antwort zurück, die ihm sein Spiel anzeigt.
4. Wechseln beide Router ständig den Anschluss oder sperrt ein Netz UDP, bleibt der Vermittler: ein kleines eigenes Programm im Ordner [`Vermittler`](Vermittler/README.md), das der Gastgeber mit seiner Adresse einträgt.

Die Einladung enthält einen Schlüssel; ohne ihn antwortet das Spiel nicht. Darin und in der Antwort stehen die öffentliche und die eigene Adresse im Heimnetz, also nur an Leute geben, die mitspielen sollen.

## Spiel

- Rohstoffe: Nahrung, Holz, Stein, Silber; dazu Weizen, Mehl, Brot, Hopfen und Bier aus eigener Herstellung. Vier Epochen: Siedlung, Mark, Reich, Großreich. Die letzte bringt die dritten Stufen der Schmiede, Meisterstufen für alle Truppengattungen, den Ausbau der Festungen und das Wunder.
- Neun Völker des 8. bis 15. Jahrhunderts mit eigener Bauweise, dazu 16 gemeinsame Einheiten, 5 gemeinsame Schiffe, 24 Gebäude, 9 Burgteile, 42 Forschungen, Teams:

  | Volk | Vorteil | Spezialtruppe | Wunder |
  |---|---|---|---|
  | Böhmen | Nahrung und Holz +15 % | Dreschflegler | Veitsdom zu Prag |
  | Sachsen | Stein und Silber +20 %, Fußtruppen +10 % Leben | Hammerträger | Kaiserpfalz zu Goslar |
  | Mongolen | Berittene 10 % schneller und günstiger | Bogenreiter | Palast von Karakorum |
  | Normannen | Bogenschützen +1 Reichweite, Türme 25 % günstiger | Harpunier, Langschiff | Abtei Mont-Saint-Michel |
  | Byzantiner | Heilung doppelt so schnell, besserer Tauschkurs | Kataphrakt, Dromone | Hagia Sophia |
  | Schotten | Gebäude kosten 15 % weniger Holz | Dickichtjäger | Wasserburg Caerlaverock |
  | Franken | Berittene +15 % Leben, Festen 25 % günstiger | Axtwerfer | Pfalzkapelle zu Aachen |
  | Wikinger | Fußtruppen 10 % schneller, Schiffe 20 % günstiger | Berserker, Drachenschiff | Stabkirche zu Borgund |
  | Osmanen | Ausbildung 15 % schneller, Pulverwaffen 20 % günstiger und ohne Forschung | Janitschar | Üç-Şerefeli-Moschee zu Edirne |

- **Überfälle:** eine zweite Spielart, allein oder zu mehreren. Eine fertige Burg steht in der Mitte der Karte, der Computer greift in immer stärkeren Wellen aus vier Himmelsrichtungen an: 10, 15, 20 oder ohne Ende, in vier Stärken. Fällt der **Burgherr**, ist die Burg verloren; in der Feste ist er am sichersten, und jeder Verteidiger darf ihn führen. Eine Tafel oben nennt die nächste Welle samt Richtung, Mittel und Truppen, Pfeile auf der Übersichtskarte zeigen dasselbe. Jeder Haufen tritt erst vor der Burg an, dann stürmt er mit Rammböcken, Leitern, Türmen, Mineuren oder Geschützen. Jede fünfte Welle ist ein Großangriff unter einem Heerführer: Fällt er, fliehen seine Leute. Abgewehrte Wellen bringen allen Silber und Stein, und danach lässt sich die nächste früher rufen; jede gesparte Sekunde bringt Silber. Zahlen und Zeiten in `src/Sim/WorldRaid.cs`.
- **Bekehren:** Heilkundige ziehen feindliche Leute auf die eigene Seite: auswählen, Rechtsklick auf den Gegner. Ein Herz über ihm füllt sich, bis er überläuft; teure Krieger brauchen länger, mehrere Heilkundige sind schneller. Danach sind alle Beteiligten 40 Sekunden in Andacht, bei den Byzantinern 25. Geschütze, Schiffe, Heilkundige, Burgherr und Heerführer hören nicht zu. Im Kloster gibt es dazu *Inbrunst* (schneller und weiter) und *Standhaftigkeit* (die eigenen Leute sind schwerer zu bekehren).
- **Sturmglocke** (O oder die Glocke oben rechts): Alle Siedler lassen die Arbeit liegen und flüchten in Markthalle, Türme und Festen; was sie tragen, kommt gleich ins Lager. *Entwarnung* schickt jeden dorthin zurück, wo er aufgehört hat.
- **Völkerwahl:** Im Einzelspiel und im Warteraum öffnet der Knopf mit dem Volk eine Tafel: alle neun zum Anklicken, daneben ein Schaustück mit Bauten und Truppen, das sich mit der Maus drehen und heranholen lässt. *Zufall* lost beim Start ein Volk aus, das sonst niemand spielt; zu Beginn der Partie stehen das eigene und die Völker der Gegner kurz auf dem Bildschirm. Danach genügt ein Blick auf die Liste oben links: Die Maus darauf nennt Volk und Epoche. Die Wahl bleibt fürs nächste Mal gemerkt, und das Hauptmenü zeigt ein Dorf dieses Volkes. Dieselbe Tafel steht in der Hilfe unter *Völker*.
- **Axtwerfer** schleudern Äxte, die wie Hiebe wirken: Schutz gegen Pfeile hilft wenig, die Klingen der Schmiede machen sie stärker. **Berserker** heilen von selbst und schlagen unter halbem Leben anderthalbmal so hart zu. **Janitschare** durchschlagen mit jedem Schuss Rüstungen, laden aber lange. Das **Drachenschiff** trägt zehn Krieger und wirft drei Speere je Salve.
- **Ausrichten:** Beim Platzieren dreht *R* das Gebäude (Umschalt+R zurück), oder man hält die Maustaste und zieht: Die Vorderseite folgt dem Zeiger, Loslassen baut. Aus der Vorderseite treten die Neuen heraus. Mauern, Tore, Treppen und Häfen richten sich nach ihrer Umgebung.
- **Sammelpunkt:** Rechtsklick mit einem ausgewählten Gebäude setzt eine Fahne, zu der alle neu Ausgebildeten gehen; solange es ausgewählt ist, führt ein Weg dorthin. Ein Rechtsklick auf das Gebäude selbst hebt den Sammelpunkt auf.
- **Karte bewegen:** W, A, S, D oder die Pfeiltasten, der Bildrand oder die mittlere Maustaste. Die Tasten der Befehlsfelder stehen auf den Feldern.
- **Karte drehen:** Strg halten und mit gedrückter linker Maustaste ziehen; ebenso Komma und Punkt, Strg + Mausrad oder die Pfeile an der Übersichtskarte; das N dort oder *Pos1* rückt die Ansicht wieder gerade.
- **Stimmung:** Steuern bringen Silber, drücken aber auf die Laune; Rationen, frisches Brot, Bier und Marksteine heben sie. Zufriedene Leute arbeiten bis zu 20 % schneller, und ab Stimmung 80 ziehen neue Siedler zu. Unter 25 packen welche ihr Bündel und gehen. Eingestellt wird alles im Stimmungsfeld (Knopf in der Kopfleiste oder Taste L).
- **Versorgung:** Weizenfeld, Mühle und Bäckerei liefern Brot, das dreimal so viele Leute sättigt wie dieselbe Menge Nahrung. Hopfengarten, Brauhaus und Schenke sorgen für Bier. Jeder Arbeitsplatz beschäftigt einen Siedler: Wer ihn baut, fängt dort gleich an, andere schickt ein Rechtsklick hin. Über unbesetzten Feldern und Werkstätten schwebt ein Schild, das sich anklicken lässt; der Knopf *Unbesetzt* oder Umschalt+Tab springt zum nächsten. Überschuss kauft der Handelsplatz.
- **Burgbau:** begehbare Mauern mit Treppen, Toren, Türmen und Bastionen, Palisaden, Wassergräben mit Zugbrücke, Fallgruben, Pechfelder und Pechkessel. Feuerkörbe geben Schützen, Türmen und Bastionen Brandpfeile. Angreifer brechen Mauern, schütten Gräben zu oder steigen mit Sturmleitern hinauf.
- **Wachen:** Wer auf der eigenen Mauer steht, bleibt oben. Liegt ein befohlenes Ziel außer Reichweite, rücken Schützen auf dem Wehrgang nach. Nahkämpfer verlassen die Mauer nur auf Befehl und kehren danach auf ihren Posten zurück.
- **Besatzung:** Der Wachturm fasst fünf Leute zu Fuß, die Feste zwölf, auch Reiter, die Markthalle fünfzehn. Rechtsklick auf das Bauwerk oder *Besetzen* schickt sie hinein. Schützen schießen sichtbar von oben mit und reichen weiter, Siedler und Nahkämpfer reichen Pfeile zu, Verletzte erholen sich. *Alle heraus* leert es, ein Klick auf ein Bild holt einen Einzelnen. Fällt das Bauwerk, stehen alle verletzt im Freien.
- **Türme und Festen in der Mauer:** Der Wehrgang führt durch sie hindurch, drinnen liegt eine Treppe, unten öffnet sich die Tür zum Hof (beim Bauen legt *R* sie auf die andere Seite). *Auf die Mauer* schickt die Besatzung oben hinaus, ein Rechtsklick auf ein Mauerstück genau dorthin, und vom Wehrgang geht es ebenso wieder hinein. Turm, Tor, Bastion, Pechkessel und Feste lassen sich auch in eine Mauer setzen, die schon steht.
- **Ausbessern:** Siedler auswählen, Rechtsklick auf ein beschädigtes Gebäude, Geschütz oder Belagerungsgerät. Gerät neben dem eigenen Werkhof wird von selbst ausgebessert. Das kostet Holz und Silber, höchstens den halben Kaufpreis.
- **Stellung halten** (F): Die Truppe bekämpft nur, was in Reichweite kommt, und setzt niemandem nach. **Gebiet bewachen** (G): Klick setzt die Mitte, Ziehen den Umkreis. Die Truppe verteilt sich darin, bekämpft jeden Eindringling, verlässt das Gebiet nicht und kehrt danach auf ihre Plätze zurück.
- **Formationen** (Y X C V B): *Linie*, *Karree*, *Keil* oder *Locker*. Die Truppe zieht geschlossen im Tempo des Langsamsten und tritt am Ziel in Reih und Glied an: Nahkämpfer vorn, Schützen gedeckt. Wer die rechte Maustaste am Ziel hält und zieht, legt fest, wohin die Front schaut; die Plätze erscheinen dabei am Boden.
- **Befehle anstellen:** Mit gehaltener Umschalttaste reiht ein Rechtsklick Wege, Angriffe, Baustellen und Rohstoffe aneinander; Zahlen am Boden zeigen die Folge. Der Angriffsmarsch lässt sich ebenso anstellen.
- **Patrouille** (J): Die Truppe pendelt zwischen zwei Punkten, mit Umschalt über beliebig viele, und bekämpft jeden Feind, der sich zeigt.
- **Hilfe für Verbündete:** Vom Handelsplatz aus gehen Nahrung, Holz, Stein und Silber an Mitspieler im selben Team. Ein Fünftel geht unterwegs verloren, mit Karawanen ein Zehntel.
- **Siedler** schlagen zurück, wenn sie angegriffen werden, und arbeiten danach weiter. Gegen Truppen richten sie wenig aus, Belagerungsgerät ohne Geleit zerlegen sie aus der Nähe.
- **Rammböcke** stellen sich gerade vor die Wand, bis zu drei Schulter an Schulter an derselben Bresche. Steht eine Mauer zwischen ihnen und dem befohlenen Ziel, brechen sie erst diese und ziehen dann weiter.
- **Belagerungstürme** fassen acht Fußsoldaten. An der Mauer fällt die Brücke, die Besatzung stürmt den Wehrgang, drei Schützen geben von der Plattform Deckung. Ein angelegter Turm bleibt Aufgang für alle eigenen Fußtruppen. Gräben halten ihn auf.
- **Mineure** graben sich drei bis acht Felder vor der Mauer ein und bringen sie von unten zum Einsturz. Wer das Beben bemerkt, zerstört den Eingang oder gräbt einen Wassergraben über den Stollen: Dann läuft er voll.
- **Seefahrt:** Der Hafen am Ufer baut Fischerkahn, Lastkahn, Kriegskogge, Brander und Donnerkogge, nimmt Fang und Rohstoffe an und bessert Schiffe aus. Fischerkähne holen Schwärme ein und setzen Reusen, die nie versiegen. Lastkähne bringen zehn Einheiten samt Reitern und Belagerungsgerät über das Wasser und landen an jedem Ufer. Vom Land aus treffen nur Schützen, Türme und Geschütze ein Schiff.
- Computergegner heißen ab dem Start nach einem Herrscher oder Heerführer ihres Volkes, zum Beispiel *Harald Blauzahn* oder *Sultan Murad*. Schwierigkeitsgrad je Gegner: *friedlich*, *leicht*, *mittel*, *schwer*, *meisterlich*. Bis *schwer* spielt der Computer nach denselben Regeln wie Menschen, nur *meisterlich* sammelt 20 % mehr. Ab *mittel* backt er Brot und umgibt sein Dorf mit einer Palisade. Ab *schwer* braut er auch Bier, baut eine Steinmauer samt Bastion und Wachen und greift Burgen mit Belagerungstürmen und Mineuren an. Ab *leicht* holt er Reliquien, ab *mittel* handelt er mit Verbündeten und baut in langen Partien ein Wunder; droht ein fremdes zu entscheiden, greift er es an. Auf Seekarten fischt er, baut eine Flotte und landet mit Lastkähnen. Werte in `src/Sim/Skill.cs`.
- **Reliquien:** Auf der Karte stehen goldene Schreine. Heilkundige aus dem Kloster tragen sie per Rechtsklick heim. Jede bringt dort 30 Silber in der Minute und hebt die Stimmung. Stirbt der Träger oder fällt das Kloster, liegen sie wieder frei. Hütet eine Seite alle acht Minuten lang, gewinnt sie.
- **Handelskarren** pendeln vom Handelsplatz zu dem eines Verbündeten (oder für den halben Ertrag zu einem zweiten eigenen) und bringen Silber heim: je weiter der Weg, desto mehr. Wer einen überfällt, bekommt die Ladung.
- **Wunder:** Im Großreich baut jedes Volk sein größtes Bauwerk, für je 1000 Holz, Stein und Silber. Steht es sechs Minuten lang, ist die Partie gewonnen; alle sehen die Frist und den Ort. Wunder und der Sieg durch Reliquien sind voreingestellt aus und lassen sich vor der Partie einschalten.
- Heer: Fußvolk, Schützen (Bogen, Armbrust), Reiterei (Lanzenreiter, Panzerreiter), Belagerung (Rammbock, Belagerungsturm, Mineur, Bolzenwerfer, Steinwerfer, Donnerrohr nach *Schießpulver*, das die Osmanen von selbst beherrschen) und die Feste als stärkstes Bollwerk.
- Tiere: Schafe sind zahm, Rotwild flieht, Wildschweine wehren sich. Siedler jagen sie per Rechtsklick; Erlegtes verdirbt langsam. Sie halten Abstand voneinander und vom Wasser und gehen Vorbeikommenden aus dem Weg.
- Tag und Nacht wechseln etwa alle 14 Minuten, nur fürs Auge; abschaltbar unter *Optionen*.
- Sieben Kartentypen: *Flusstal*, *Hochwald*, *Heide* und *Freiland* (große offene Karte mit reichen Vorkommen in der Mitte), dazu drei Seekarten: *Binnenmeer* (ein Meer in der Mitte), *Küste* (ein Festland, ringsum die See) und *Inseln* (jeder auf seiner eigenen).
- Sieg durch Eroberung, auf Wunsch auch durch Wunder und Reliquien (vor der Partie einschalten). Wer vor dem Start statt *nur Eroberung* Siegpunkte einstellt, gewinnt auch mit **Marksteinen**: Fünf Steine auf der Karte bringen dem Halter laufend Silber und dann auch Punkte.
- **Wiederholungen:** Jede Partie wird von selbst aufgezeichnet und lässt sich aus dem Hauptmenü noch einmal ansehen, mit freier Kamera, bis zu achtfachem Tempo und aus der Sicht jedes Spielers. Die Zeitleiste zeigt Gefechte, Verluste und Wendepunkte, ein Klick springt vor oder zurück. *Ab hier spielen* übernimmt die Partie an jeder Stelle selbst. Die letzten zwanzig bleiben erhalten, mit *Behalten* auch länger. Eine Aufzeichnung ist nur einige hundert Kilobyte groß und lässt sich weitergeben: in den Ordner `wiederholungen` neben den Spielständen legen.
- **Automatisch gesichert:** Nach einem Absturz oder wenn man ohne zu speichern geht, steht die Partie unter *Spiel laden* und geht dort weiter, wo sie aufhörte, allein oder wieder gemeinsam im Netz.
- Zwölf Musikstücke für Menü, Tag, Nacht, See und Kampf, dazu je eines für Sieg und Niederlage; eigener Regler unter *Optionen*.
- Jede Partie beginnt mit dem Stück des eigenen Volkes, und im Menü wechselt es sich mit der Titelmusik ab. Drei Völker haben Musik, die nur sie hören: die Franken *Ut queant laxis*, die Wikinger *Drømte mig en drøm*, die Osmanen den *Marsch der Janitscharen*. Woher die Weisen stammen, steht in [`Kapelle/README.md`](Kapelle/README.md).
- Steuerung: F1 im Spiel.

## Aufbau

| Ordner | Inhalt |
|---|---|
| `src/Sim` | Deterministische Simulation (nur Ganzzahlen, ohne Engine): Regeln, Wegsuche, Karten, KI. Werte in `Defs.cs`, Stimmung in `WorldMood.cs`, Werkstätten in `WorldCraft.cs`, Seefahrt in `WorldSea.cs`, Reliquien und Wunder in `WorldGlory.cs`, Handelskarren und Hilfslieferungen in `WorldTrade.cs`, Formationen in `WorldSquad.cs`, Befehlsketten und Patrouille in `WorldErrands.cs`, Bekehren in `WorldFaith.cs`, Sturmglocke in `WorldBell.cs`, Zeichen für Verbündete in `WorldSignal.cs` und `AiSignal.cs`; Überfälle: Wellen in `WorldRaid.cs`, Vorgehen der Angreifer in `WorldAssault.cs`, Burgkarte in `MapGenRaid.cs`, der Computer als Verteidiger in `AiRaid.cs`. |
| `src/Net` | Lockstep über TCP, UDP (`Strand.cs`, `Gate.cs`) oder Vermittler (`Ferry.cs`), Einladungen (`Invite.cs`, `Online.cs`), Freigabe am Router (`Router.cs`), Warteraum, laufende Partie mit Anhalten und Fristen (`ServerMatch.cs`), Suche nach dem nächsten Gastgeber (`Search.cs`), LAN-Suche, Spielstände, was Zuschauer sehen (`Witness.cs`), Aufzeichnung (`Tape.cs`), Zwischenstände (`Snapshot.cs`) und Verlauf (`Chronicle.cs`) für die Wiedergabe (ohne Engine) |
| `src/Art` | Modelle (`Models.cs`, `Machines.cs`, `Siege.cs`, `Ruins.cs`), Figuren (`Figures*.cs`) mit Kleiderkammer (`Wardrobe.cs`) und Waffen (`Weapons.cs`), Tiere (`Animals.cs`, `Stable.cs`, `Fowl.cs`), Pflanzen (`Flora.cs`), Dächer (`Roofs.cs`, `Reed.cs`), Steinbauten (`Castle.cs`, `Ashlar.cs`), Felder und Werkstätten (`Supply.cs`), Wunder und Kloster (`Wonders.cs`, `WondersWest.cs`, `Abbey.cs`), Schiffe und Häfen (`Ships.cs`, `Shipwright.cs`, `Warships.cs`, `Harbor.cs`), Skelett und Bewegungen (`Rig.cs`, `Motion*.cs`), Aufnahmen aus der Werkstatt (`Takes.cs`, `Shapes.cs`), Geräusche (`Tones.cs`), Verzeichnis der Musik (`Songs.cs`), bewegte Gebäudeteile (`Moving.cs`), Bauteile und Bauweise der Völker (`Kit.cs`), alles Eigene der Franken, Wikinger und Osmanen (`*Folk.cs`), Platte der Völkertafel (`Stand.cs`), Oberflächentexturen (`Textures.cs`, `Blocks.cs`), Gelände (ohne Engine) |
| `src/Game` | Godot: Vorbereitung der Grafik beim Start (`Prelude.cs`, `Fabrics.cs`), Darstellung, Landschaft, Tageslauf, Kleingetier, Eingabe (`Match.cs`, Bauplatz in `MatchBuild.cs`), Oberfläche (`Hud*.cs`), Völkertafel (`Folks.cs`, `Showpiece.cs`), Ton |
| `musik` | Die fertig eingespielten Stücke, in `signale` die kurzen Signale für Meldungen |
| `Kapelle` | Werkzeug, das die Musik einspielt: Noten, Musiker, Raumklang. Das Spiel braucht es nicht. |
| `shaders` | Oberflächen, Laub, Boden, Gras, Wasser, Flammen, Lichtsäule der Zeichen |
| `stoffe` | Oberflächen aus Aufnahmen: Farbe und Relief je Lage, als WebP; dazu `titel.farbe`, das Bild beim Start |
| `formen` | Fertige Netze und Bewegungen: Kleider und Köpfe, Pferde und Wild, Felsen, Schritte und Hiebe |
| `Werkstatt` | Werkzeuge, die `stoffe` und `formen` aus frei verwendbaren Aufnahmen und Scans erzeugen, mit Quellen. Das Spiel braucht sie nicht. |
| `Vermittler` | Eigenes kleines Programm für Anschlüsse, die sich nicht direkt erreichen |
| `Starter` | Symbol und Einrichtungsskript für Linux, `packen.py` für die ZIP-Dateien |
| `.github` | Ablauf, mit dem GitHub bei jeder neuen Version die Pakete baut |
| `Tests` | Tests ohne Engine (.NET 8) |

In `Sim` niemals Gleitkommazahlen, Uhrzeit, Zufall der Engine oder die Reihenfolge von Dictionaries verwenden, sonst laufen die Rechner auseinander.

## Tests

    cd Tests
    dotnet run -c Release            # alles
    dotnet run -c Release -- net     # nur Netzwerk und Spielstände
    dotnet run -c Release -- toene ORDNER   # alle Geräusche als WAV ablegen

Partien zwischen nachgebauten Heimnetzen mit echten Routerregeln (Linux, root, `iproute2`, `iptables`, `miniupnpd`):

    dotnet build -c Release Tests && python3 Tests/heimnetze.py

Einzelne Gruppen: `net`, `netzsee` (Netzpartie auf einer Seekarte), `strecke` (verlässlicher Strom über UDP), `einladung`, `ferne` (weite, schlechte Leitungen), `vermittler`, `fassungen` (alte und neue Fassung treffen sich), `anhalten` (Pause, Abriss und Rückkehr), `fortsetzen` (Spielstände mit denselben Leuten), `nachfolge` und `ausfall` (der Gastgeber geht oder verschwindet), `ferne nachfolge` (dasselbe übers Internet), `zuschauer`, `zeichen`, `regeln`, `voelker` (Franken, Wikinger, Osmanen, Auslosung), `richtung` (Ausrichtung der Gebäude, Sammelpunkte), `versorgung`, `karten` (Seekarten), `schiffe`, `landung` (zufällige Befehle auf See, nachgerechnet), `burg`, `wache` (Wachen auf der Mauer, Rammböcke davor), `posten` (Besatzung, Siedler, Stellung und Gebiet), `turmgang` (Türme und Festen in der Mauer, Neubauten darin), `ausguck` (Plätze und Aufstieg der Besatzung am Modell), `ausbessern`, `kiposten` (Computergegner und ihre Türme), `glanz` (Reliquien, Handelskarren, Wunder, vierte Epoche), `kiglanz` (zehn lange Partien unter Computergegnern), `burgkarten` (Burg und Umland für Überfälle), `ueberfaelle` (Wellen, Burgherr, Sieg und Niederlage), `kiueberfall` (der Computer als Verteidiger), `netzburg` (Überfallpartie zu mehreren, mit Abbruch, Nachzüglern und Aufgabe), `burgband` (Spielstände und Aufzeichnungen von Überfallpartien), `bekehren`, `glocke` (Sturmglocke), `formation`, `kette` (angestellte Befehle, Patrouille, Hilfslieferungen), `band` (Zwischenstände der Simulation), `wiedergabe` (Aufzeichnung, Sprünge, Verlauf, ab hier spielen), `belagerung`, `kisturm` (Computergegner erobern eine Burg), `tiere`, `figuren`, `haltung` (Arme und Hände in allen Bewegungen), `bauten`, `toene`, `musik`, `kivolk1` bis `kivolk3` (Computergegner führt Franken, Wikinger und Osmanen), `kiburg1` bis `kiburg8` (Computergegner baut eine Burg), `kisee1` bis `kisee8` (Computergegner auf See), `stufen1` bis `stufen4` (Zweikämpfe der Schwierigkeitsgrade), `sim1` bis `sim11`. `duell 2 3 5` zeigt einen Zweikampf Minute für Minute (niedrigere Stufe, höhere Stufe, Partie). `voelkerkampf 4` lässt jedes Volk gegen jedes antreten und zählt die Siege. `wellen 1 1 3 4` misst, wie viele Wellen der Computer als Verteidiger abwehrt (Verteidiger, Stärke der Angreifer, Spielstufe, Partien), `ueberfall` und `sturm` zeigen eine Überfallpartie oder einen einzelnen Angriff Schritt für Schritt.

Probelauf des echten Programms mit Maus- und Tastatureingaben, legt Bildschirmfotos ab:

    Grenzmark.x86_64 -- --probelauf=ORDNER --abschnitt=partie

Abschnitte: `anlauf` (misst Start, Vorbereitung der Grafik und das erste Bild einer Partie), `menue`, `namen` (alle heißen so lang, wie es erlaubt ist), `voelkerwahl`, `voelker` (neue Truppen im Kampf), `symbole`, `partie`, `spaet`, `schau`, `nacht`, `burg`, `kiburg`, `sturm`, `leitern`, `turm`, `mineure`, `ufer`, `siedlung`, `bau`, `drehen`, `seiten`, `wache`, `posten`, `anschluss` (Türme und Festen in der Mauer), `bemannen` (ebenso, mit Befehlen, Bauen und Ausbessern; `TEIL=1` bis `7` einzeln, 7 zeigt den Aufstieg der Besatzung), `gebiet`, `formation`, `kette`, `bekehren`, `glocke`, `ueberfallmenue`, `ueberfall`, `grossangriff`, `ausgang` (Sieg, Niederlage und Wiederholung bei Überfällen), `hilfe`, `hilfeseiten`, `wiederholung`, `absturz` (zweimal starten: bricht ab, setzt fort), `reliquien`, `handel`, `wunder`, `seefahrt`, `see`, `seeschlacht`, `werft`, `ende`, `galerie`, `bewegung`, `klang`, `kampfklang`, `musik`, `tempo`; mit Mitspielern im selben Programm: `netzspiel` (anhalten, Zeichen, Nachrichten), `netzabriss` (Abriss, Rückkehr, gemeinsam fortsetzen), `netzgast` (der Gastgeber verschwindet), `netzzuschauer`; zusammen gestartet: `gastgeber`, `gast`, `nachzuegler`, dasselbe mit Einladungen: `einladen`, `eingeladen`, `spaetgast`. Mit der Umgebungsvariable `SPIELART=ueberfall` halten die drei gemeinsam eine Burg. 

Umgebungsvariablen für Probeläufe: `NUR=g18|g19` legt nur Bilder ab, deren Name eines davon enthält (geprüft wird trotzdem alles). `DETAIL=0`, `1` oder `2` stellt die Grafik auf niedrig, mittel oder hoch. `SAAT=7` nimmt immer dieselbe Karte. `STUNDE=.6` stellt die Tageszeit (0 bis 1). `NAH=x,y,z,Abstand` rückt in der Galerie näher heran. `TITELBILD=x,y,z,Abstand,Neigung,Drehung,Stunde;…` macht im Abschnitt `burg` Aufnahmen ohne Bedienung; so ist das Bild beim Start entstanden. `FILM=25` lässt die Schauszenen in `siedlung`, `land`, `see`, `burg`, `sturm` und `gefecht` mit bewegter Kamera laufen, statt sie anzuhalten. Aufgenommen wird im Projektordner mit `--write-movie ZIEL.avi --fixed-fps 25`, die Zeilen „Schnitt“ im Protokoll nennen erstes und letztes Bild jeder Einstellung.


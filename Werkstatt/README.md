# Werkstatt

Mit diesen Werkzeugen entstehen die Oberflächen, Pflanzen, fertigen Formen und viele Bewegungen des Spiels aus frei verwendbaren Aufnahmen und Scans. Sie schreiben nach `../stoffe` und `../formen`. Das Spiel selbst braucht diesen Ordner nicht.

    python -m venv umgebung && . umgebung/bin/activate
    pip install bpy numpy pillow scipy            # bpy ist Blender als Python-Paket
    python stoffe.py                              # Böden, Mauerwerk, Holz, Gewebe, Metall
    python pflanzen.py                            # Zweige, Halme, Kräuter und Feldfrüchte
    python felsen.py                              # Findlinge
    python leute.py                               # Körper, Kleider, Haare und Rüstungen
    python tiere.py                               # Pferde samt Geschirr, Rotwild, Wildschwein und Schaf
    python regungen.py                            # Gehen, Arbeiten, Kämpfen und Fallen

`stoffe.py` und `pflanzen.py` rechnen auf Wunsch nur einzelne Lagen: `python stoffe.py wiese mauer`, `leute.py` ebenso einzelne Stücke: `python leute.py kittel haar1`, `tiere.py` einzelne Tiere: `python tiere.py --eins eber`. `python regungen.py axt` rechnet eine einzelne Regung nur zur Probe. Umgebungsvariablen: `WERKSTATT_LAGER` ist der Ordner für die heruntergeladenen Vorlagen (sonst `~/.cache/grenzmark-werkstatt`), `KERNE` die Zahl der Rechenkerne.

| Datei | Inhalt |
|---|---|
| `quellen.py` | Holt die Vorlagen und legt sie ins Lager |
| `stoffe.py` | Kachelbare Oberflächen: Farbe im Verhältnis zur mittleren, Neigung, Glanz oder Höhe |
| `pflanzen.py` | Setzt aus einzelnen Blättern, Nadeln und Halmen ganze Zweige und Büschel zusammen und zeichnet sie als Kacheln für die Laubkarten; Ähren, Garben und Hopfendolden für die Feldfrüchte (Lage 50) sind modelliert |
| `felsen.py` | Verkleinert gescannte Felsen auf wenige hundert Dreiecke |
| `mensch.py` | Bringt die Körpervorlage auf das Maß der Figuren und verteilt sie auf deren Gelenke |
| `schneider.py` | Schneidet Kleider zu und lässt den Stoff mit Blenders Tuchrechnung über den Körper fallen |
| `leute.py` | Alle Stücke der Kleiderkammer: vom Kittel bis zum Topfhelm, dazu Köpfe, Haare und Bärte |
| `tiere.py` | Pferde: Körper, Mähne, Schweif und Gelenke; packt am Ende alle Tiere |
| `geschirr.py` | Sattel, Zaumzeug, Rosskleid und Kummet, dem Pferd angepasst |
| `wild.py` | Hirsch, Hirschkuh, Wildschwein und Schaf |
| `relief.py` | Überträgt Falten, Nähte und Gesichtszüge der feinen Netze auf Reliefkarten für die groben |
| `aufnahme.py` | Liest Bewegungsaufnahmen und rechnet daraus Lage und Drehung der Gelenke |
| `regungen.py` | Schneidet Schritte, Hiebe, Würfe und Stürze aus den Aufnahmen, überträgt sie auf das Maß der Figuren und führt Hände und Waffen |
| `netz.py` | Schreibt Netze im Format, das `src/Art/Shapes.cs` liest |

Die Nummern der Lagen stehen in `src/Game/Fabrics.cs` und `shaders/common.gdshaderinc`.

## Quellen

Die Vorlagen für Oberflächen und Formen stehen unter [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/deed.de): Ihre Urheber haben auf alle Rechte verzichtet, eine Nennung ist nicht verlangt. Hier stehen sie trotzdem, mit Dank.

| Sammlung | Vorlagen |
|---|---|
| [ambientCG](https://ambientcg.com) | Bark012, Bricks113A, Chainmail004, Fabric044, Fabric066, FlowerSet001, Foliage001 bis 003, Grass004, Ground003, Ground072, Ground080, LeafSet010, LeafSet014, LeafSet016, LeafSet024, LeafSet025, Leather033A, Metal055A, Planks012, Plaster006, Rock026, ThatchedRoof001A, Wicker011B, Wood051 |
| [Poly Haven](https://polyhaven.com) | brown_mud_03, brown_mud_dry, celandine_01, curly_teddy_natural, fern_02, fir_tree_01, forest_leaves_02, ganges_river_pebbles, medieval_blocks_03, pine_bark, pine_tree_01, reed_roof_04, rock_boulder_dry, rock_moss_set_02, roof_09, roof_slates_02 |
| [Human Base Meshes](https://www.blender.org/download/demo-files/) des Blender Studios | Körper und Köpfe der Fassung 1.4.1 |
| [OpenGameArt](https://opengameart.org) | [Old Deer Male](https://opengameart.org/content/old-deer-male) und [Deer Female](https://opengameart.org/content/deer-female) von CDmir, das Pferd aus [Realtime Rancher's 3D Model Pack](https://opengameart.org/content/realtime-ranchers-3d-model-pack) von Lyndon Daniels |

Die Bewegungen stammen aus der [Graphics Lab Motion Capture Database](http://mocap.cs.cmu.edu) der Carnegie Mellon University, in der BVH-Fassung von Bruce Hahne. Die Aufnahmen dürfen frei verwendet werden, auch in kommerziellen Vorhaben. Verwendet sind 02_05, 02_07, 02_08, 02_09, 07_08, 07_12, 33_01, 35_17, 79_01, 80_34, 80_71, 90_18, 124_07, 139_02, 139_16, 139_18 und 140_08.

> The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.

#!/usr/bin/env python3
"""Packt die exportierten Programme zu den fertigen ZIP-Dateien, Aufruf im Projektordner:

    python3 Starter/packen.py

Erwartet werden Build/Linux und Build/Windows aus dem Export und, wenn vorhanden, Build/Vermittler/<System>/.
Heraus kommen Build/Grenzmark-<Version>-Linux.zip, Build/Grenzmark-<Version>-Windows.zip und Build/Grenzmark-Vermittler.zip.
Die Version steht in project.godot und muss in export_presets.cfg dieselbe sein; --version zeigt sie nur an.
"""
import re, sys, time, zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
BUILD = ROOT / "Build"
NOW = time.localtime()[:6]


def version():
    """Die Nummer aus project.godot; Windows zeigt die aus export_presets.cfg, beide müssen zusammenpassen."""
    number = re.search(r'^config/version="([^"]+)"', (ROOT / "project.godot").read_text("utf-8"), re.M).group(1)
    shown = re.findall(r'^application/(?:file|product)_version="([^"]*)"', (ROOT / "export_presets.cfg").read_text("utf-8"), re.M)
    if len(shown) != 2 or any(s != number + ".0" for s in shown):
        sys.exit(f"In project.godot steht {number}, in export_presets.cfg {' und '.join(shown)}. Dort muss es {number}.0 heißen.")
    return number


class Package:
    """Eine ZIP-Datei mit genau einem Ordner darin. Rechte gehören dazu, sonst startet unter Linux nichts."""

    def __init__(self, path, folder):
        self.path, self.folder = path, folder
        self.zip = zipfile.ZipFile(path, "w")
        self.add_folder("")

    def add_folder(self, name):
        entry = zipfile.ZipInfo(f"{self.folder}/{name}/".replace("//", "/"), NOW)
        entry.external_attr = 0o40755 << 16 | 0x10
        self.zip.writestr(entry, b"")

    def add(self, source, name=None, program=False):
        entry = zipfile.ZipInfo(f"{self.folder}/{name or source.name}", NOW)
        entry.external_attr = (0o100755 if program else 0o100644) << 16
        self.zip.writestr(entry, source.read_bytes(), zipfile.ZIP_DEFLATED, 9)

    def add_runtime(self, exported):
        """Der Ordner mit .NET, den Godot neben das Programm legt. Fehlt er, startet das Spiel nicht."""
        data = [d for d in exported.iterdir() if d.is_dir() and d.name.startswith("data_")]
        if len(data) != 1:
            sys.exit(f"In {exported} fehlt der Ordner data_Grenzmark_…")
        self.add_folder(data[0].name)
        for file in sorted(data[0].iterdir()):
            self.add(file, f"{data[0].name}/{file.name}", file.name == "createdump")

    def close(self):
        self.zip.close()
        if zipfile.ZipFile(self.path).testzip():
            sys.exit(f"{self.path} ist beschädigt.")
        print(f"{self.path.relative_to(ROOT)}  {self.path.stat().st_size / 1e6:.1f} MB")


def main():
    number = version()
    if "--version" in sys.argv:
        print(number)
        return
    linux = Package(BUILD / f"Grenzmark-{number}-Linux.zip", "Grenzmark")
    linux.add(BUILD / "Linux/Grenzmark.x86_64", program=True)
    linux.add(ROOT / "README.md")
    linux.add(ROOT / "Starter/Grenzmark-einrichten.sh", program=True)
    linux.add(ROOT / "Starter/Grenzmark.png")
    linux.add_runtime(BUILD / "Linux")
    linux.close()

    windows = Package(BUILD / f"Grenzmark-{number}-Windows.zip", "Grenzmark")
    windows.add(ROOT / "README.md")
    windows.add(BUILD / "Windows/Grenzmark.exe")
    windows.add_runtime(BUILD / "Windows")
    windows.close()

    systems = sorted(d for d in (BUILD / "Vermittler").glob("*") if d.is_dir())
    if systems:
        broker = Package(BUILD / "Grenzmark-Vermittler.zip", "Grenzmark-Vermittler")
        broker.add(ROOT / "Vermittler/README.md")
        broker.add(ROOT / "Vermittler/grenzmark-vermittler.service")
        for system in systems:
            broker.add_folder(system.name)
            for file in sorted(system.glob("grenzmark-vermittler*")):
                broker.add(file, f"{system.name}/{file.name}", program=True)
        broker.close()


if __name__ == "__main__":
    main()

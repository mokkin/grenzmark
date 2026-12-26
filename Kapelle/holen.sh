#!/usr/bin/env bash
# Holt die gemeinfreien Aufnahmen (CC0), aus denen die Kapelle spielt, in den Ordner „toene“ (knapp 1 GB).
# Nur nötig, wer die Musik selbst neu einspielen will: Das Spiel braucht allein die fertigen Stücke in ../musik.
# Voraussetzungen: git, curl und 7z; zum Einspielen außerdem ffmpeg mit libvorbis.
set -euo pipefail
ziel="${1:-$(cd "$(dirname "$0")" && pwd)/toene}"
mkdir -p "$ziel"; cd "$ziel"

# aus_repo NAME ORDNER…: nur die genannten Ordner aus github.com/sgossner/NAME
aus_repo() {
    local name="$1"; shift
    [ -d "$name" ] && { echo "$name liegt schon da."; return; }
    echo "Hole $name …"
    git clone -q --depth 1 --filter=blob:none --no-checkout "https://github.com/sgossner/$name.git" "$name.teil"
    git -C "$name.teil" sparse-checkout set --no-cone "$@"
    git -C "$name.teil" checkout -q
    rm -rf "$name.teil/.git"
    mv "$name.teil" "$name"
}
# archiv NAME URL: entpackt nach NAME, ohne den obersten Ordner des Archivs
archiv() {
    [ -d "$1" ] && { echo "$1 liegt schon da."; return; }
    echo "Hole $1 …"
    rm -rf "$1.teil"; mkdir "$1.teil"
    curl -fsSL --retry 3 -o "$1.teil/paket.7z" "$2"
    7z x -bso0 -bsp0 -o"$1.teil/inhalt" "$1.teil/paket.7z"
    mv "$1.teil/inhalt"/* "$1"; rm -rf "$1.teil"
}

aus_repo VSCO-2-CE \
    "/LICENSE*" "/README*" \
    "/Strings/Solo Violin/Arco Vib/" "/Strings/Solo Violin/spic/" "/Strings/Viola Section/susvib/" \
    "/Strings/Cello Section/susvib/" "/Strings/Cello Section/spic/" \
    "/Strings/Solo Contrabass/SusNV/" "/Strings/Solo Contrabass/SusVib/" "/Strings/Solo Contrabass/Pizz/" \
    "/Brass/F Horn/sus/" "/Brass/Tenor Trombone/sus/" "/Brass/Trumpet/sus/" "/Woodwinds/Oboe/Sus/" "/Woodwinds/Oboe/Stacc/" \
    "/Percussion/Timpani/" "/VSCO 1 Percussion/drums/tenor/" "/VSCO 1 Percussion/drums/other/ethnic/giant/"
aus_repo VCSL \
    "/LICENSE*" "/README*" \
    "/Aerophones/Edge-blown Aerophones/Baroque * Recorder/" "/Aerophones/Edge-blown Aerophones/Renaissance Organ/8'/" \
    "/Chordophones/Composite Chordophones/Folk Harp/" "/Chordophones/Composite Chordophones/Strumstick/" "/Chordophones/Zithers/Psaltery, Bowed and Plucked/" \
    "/Membranophones/Struck Membranophones/Frame Drum/" "/Membranophones/Struck Membranophones/Snare Drum, Rope Tension/" \
    "/Idiophones/Struck Idiophones/Tambourine 1/" "/Idiophones/Struck Idiophones/Sleigh Bells/" "/Idiophones/Struck Idiophones/Tubular Bells 1/" \
    "/Idiophones/Struck Idiophones/Hand Bells, Nepalese/" "/Idiophones/Struck Idiophones/Woodblock/" "/Idiophones/Struck Idiophones/Cajon/" \
    "/Idiophones/Struck Idiophones/Clash Cymbals 1/"
archiv Gitarre "https://freepats.zenvoid.org/Guitar/SpanishClassicalGuitar/SpanishClassicalGuitar-SFZ+FLAC-20190618.7z"
archiv Dudelsack "https://github.com/freepats/bagpipe/releases/download/2026-08-06/Bagpipe-SFZ+FLAC-20260806.7z"
echo "Fertig: $ziel"

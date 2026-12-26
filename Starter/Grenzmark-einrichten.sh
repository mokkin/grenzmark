#!/bin/sh
# Trägt Grenzmark mit Symbol ins Anwendungsmenü ein (nur für das eigene Benutzerkonto, ohne Administratorrechte).
# Entfernen: ./Grenzmark-einrichten.sh --entfernen
set -e
ordner=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
daten=${XDG_DATA_HOME:-$HOME/.local/share}
starter=$daten/applications/grenzmark.desktop
symbol=$daten/icons/hicolor/256x256/apps/grenzmark.png
frisch() {
    if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database "$daten/applications" 2>/dev/null || true; fi
    touch "$daten/icons/hicolor" 2>/dev/null || true
    if [ -f "$daten/icons/hicolor/icon-theme.cache" ] && command -v gtk-update-icon-cache >/dev/null 2>&1; then gtk-update-icon-cache -q -t "$daten/icons/hicolor" 2>/dev/null || true; fi
}
if [ "$1" = "--entfernen" ]; then
    rm -f "$starter" "$symbol"; frisch
    echo "Grenzmark steht nicht mehr im Anwendungsmenü. Spiel und Spielstände sind unverändert."
    exit 0
fi
for teil in Grenzmark.x86_64 data_Grenzmark_linuxbsd_x86_64; do
    if [ ! -e "$ordner/$teil" ]; then echo "$teil fehlt neben diesem Skript." >&2; exit 1; fi
done
chmod +x "$ordner/Grenzmark.x86_64"
mkdir -p "$daten/applications" "$daten/icons/hicolor/256x256/apps"
cp "$ordner/Grenzmark.png" "$symbol"
# In der Exec-Zeile müssen \ " ` $ und % im Pfad geschützt werden
pfad=$(printf '%s' "$ordner/Grenzmark.x86_64" | sed 's/[\\"`$]/\\\\&/g; s/%/%%/g')
cat > "$starter" <<EOF
[Desktop Entry]
Type=Application
Name=Grenzmark
Comment=Aufbau und Schlachten im Mittelalter, allein oder im Netzwerk
Exec="$pfad"
Icon=grenzmark
Terminal=false
Categories=Game;StrategyGame;
StartupWMClass=Grenzmark
EOF
chmod +x "$starter"; frisch
echo "Fertig: Grenzmark steht jetzt im Anwendungsmenü."
echo "Wird der Ordner verschoben, dieses Skript dort einfach noch einmal starten."

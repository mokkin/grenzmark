# Vermittler

Manche Anschlüsse lassen zwei Rechner nicht direkt zueinander, etwa wenn beide Router für jede Gegenstelle den Anschluss wechseln oder ein Firmennetz UDP sperrt.
Dann hilft ein Dritter, den beide erreichen: dieses kleine Programm. Es bringt Gast und Gastgeber zusammen; geht es danach direkt, läuft die Partie an ihm vorbei,
sonst reicht es sie durch. Es versteht nichts von der Partie, speichert nichts und braucht kein .NET.

Nötig ist es nur, wenn es ohne nicht geht. Für einen eigenen Server mit öffentlicher Adresse genügt das kleinste Angebot: Je Gast fallen nur wenige Kilobyte in der Sekunde an.

## Einrichten

    ./grenzmark-vermittler --port 47812 --pfad ein-eigenes-wort

- Den TCP-Anschluss 47812 in der Firewall des Servers öffnen.
- `--pfad` ist ein Geheimwort in der Adresse. Ohne es kann jeder den Dienst benutzen, der die Adresse kennt.
- Der Gastgeber trägt auf der Tafel *Übers Internet einladen* ein: `beispiel.de:47812/ein-eigenes-wort`. Die Gäste brauchen nichts einzustellen, die Einladung enthält alles.
- Ein Aufruf von `http://beispiel.de:47812/ein-eigenes-wort` im Browser zeigt, ob er läuft.

Als Dienst unter Linux: Programm nach `/opt/grenzmark` legen, in `grenzmark-vermittler.service` das Geheimwort ändern, die Datei nach `/etc/systemd/system` kopieren und mit
`systemctl enable --now grenzmark-vermittler` starten.

## Verschlüsselt über einen Webserver

Der Vermittler spricht WebSocket und kann hinter einem Webserver stehen, der die Verschlüsselung übernimmt. Mit [Caddy](https://caddyserver.com) genügt:

    spiel.beispiel.de {
        reverse_proxy localhost:47812
    }

Im Spiel dann ohne Port eintragen: `spiel.beispiel.de/ein-eigenes-wort`. Verschlüsselte Verbindungen auf dem üblichen Anschluss 443 lassen auch strenge Netze meist zu.

## Selbst bauen

    dotnet publish -c Release -r linux-x64      # auch linux-arm64, win-x64

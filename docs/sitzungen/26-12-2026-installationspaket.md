# Installationspaket und Programme in der ISO

**Stand:** 26-12-2026 04:57:53

## Thema
Vorgemerkte Programme, Tweaks und Apps sollen sich als fertige .bat speichern lassen, die ohne WUT auf einem anderen PC läuft. Dieselben Programme sollen auch direkt nach einer Installation mit eigener ISO kommen. Teil von 0.7.0.

## Lösung
Ein Erzeuger für beides: `src/Paket.cs` schlägt die vorgemerkten Kennungen in den eingebauten Listen nach, `src/Paket.ps1` ist die Vorlage mit dem Ablauf. Befehle für WinGet, das Entfernen von Apps, Dienste, Registry-Werte und das Einrichten von WinGet kommen aus denselben Stellen wie in WUT.

### Die .bat
- Eine lesbare Datei: Kommentarkopf, ein kurzer Batch-Teil in reinem ASCII, danach PowerShell. Kein `EncodedCommand`.
- Zeigt, was sie tut, fragt einmal nach (`/S` überspringt das), prüft Windows 11 und holt sich dann Adminrechte.
- Für die Adminrechte legt sie eine Kopie in den Temp-Ordner, weil Netzlaufwerke im erhöhten Fenster fehlen. Der erhöhte Teil prüft den SHA-256 und führt genau die geprüften Bytes aus.
- Installiert nacheinander, überspringt Vorhandenes und macht bei Fehlern weiter. Ohne Internet oder WinGet laufen Tweaks und Apps trotzdem.
- Alte Registry-Werte und die Startart der Dienste landen vorher in einer .reg-Datei. Lässt sie sich nicht schreiben, ändert das Paket nichts an der Registry. Bei Befehlen (Ruhezustand) nennt das Log den Rückweg.
- Log und Sicherung liegen unter `%ProgramFiles%\WUT Package`, dort können nur Administratoren schreiben.
- Startet den PC nie neu, sondern weist nur darauf hin.
- Rückgabewert: 0 alles gut, 1 etwas ging schief, 2 abgebrochen, 3 kein Windows 11.

### Was nicht hineinkommt
WUT zeigt es vor dem Speichern mit Grund.

| Art | Grund |
|---|---|
| Programme von GitHub oder direkt vom Hersteller | WUT prüft Download und Signatur selbst. Ihre Installer öffnen außerdem eigene Fenster. |
| Autostart, Deinstallieren, Updates, Aufräumen | betrifft nur diesen PC |
| Tweak rückgängig machen | braucht die Sicherung auf diesem PC |
| Windows Update „Standard“ | gilt auf einem neuen PC schon |

Werkzeuge lassen sich in WUT nicht vormerken. Schon installierte Programme und schon aktive Tweaks auch nicht, sie können deshalb nicht ins Paket.

### In der ISO
- Neue Option „Vorgemerkte Programme installieren“, anfangs aus. Tweaks und Apps bleiben bei ihren eigenen Optionen und stehen nicht doppelt drin.
- Das gepackte Skript steht in kurzen Befehlen direkt in der `Autounattend.xml` (Abschnitt specialize). Sie legen es unter `%ProgramFiles%\WUT Package` ab und packen es aus. Eine Datei vom Medium ist nicht nötig, deshalb hängt es nicht vom Laufwerksbuchstaben oder vom Werkzeug für den Stick ab.
- Der letzte Befehl der ersten Anmeldung startet es in einem eigenen Fenster. Die Anmeldung wartet nicht darauf.
- Es wartet je bis zu 10 Minuten auf Internet und WinGet. Solange etwas fehlt, bleibt auf dem Desktop die Verknüpfung „WUT Einrichtung fortsetzen“.
- `$OEM$` ist verworfen: Laut Microsoft wird der Ordner nur mit einem Configuration Set kopiert, und dann landet der ganze Inhalt des Mediums auf dem PC.

### Eigene Entscheidungen
- Der Knopf steht als Verweis unter „Anwenden“, damit dieser Knopf der wichtigste bleibt.
- Meldet WinGet „installiert, Neustart nötig“ (0x8A150109), gilt das im Paket als Erfolg mit Hinweis. WUT selbst zeigt es weiter als Meldung.
- Wird mit einem anderen Konto bestätigt, warnt das Paket, weil persönliche Einstellungen dann dort landen.
- Kennungen dürfen jetzt auch in WUT keinen Zeilenumbruch am Ende mehr haben.

## Quellen
Am 26-12-2026 gelesen. Unter `learn.microsoft.com/en-us/`:
- `windows/package-manager/winget/`: WinGet kommt erst nach der ersten Anmeldung, Befehl zum Anstoßen
- `windows-hardware/customize/desktop/unattend/microsoft-windows-deployment-runsynchronous`, dazu `-runsynchronouscommand-path`: Systemkontext, nacheinander, höchstens 259 Zeichen
- `windows-hardware/customize/desktop/unattend/microsoft-windows-shell-setup-firstlogoncommands`: mit Adminrechten, vor dem Desktop
- `windows-hardware/customize/desktop/wsim/distribution-shares-and-configuration-sets-overview`: `$OEM$`
- `windows-hardware/manufacture/desktop/windows-setup-automation-overview`: Windows übernimmt die Antwortdatei selbst

Außerdem `returnCodes.md` in github.com/microsoft/winget-cli und das ChangeLog von github.com/pbatard/rufus: Rufus fragt nicht nach eigenen Anpassungen, wenn schon eine Antwortdatei da ist.

## Geänderte Dateien
- **Neu:** src/Paket.cs, src/Paket.ps1, tests/PaketTests.cs
- **Geändert:** build.ps1, src/Fenster.cs, src/Iso.cs, src/IsoSeite.cs, src/Kern.cs, src/System.cs, src/Unten.cs, tests/Tests.cs, tests/ZugangTests.cs, README.md, README.de.md, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- Erst nacheinander mit niedriger Priorität, nach Freigabe bis zu vier Bildläufe zugleich mit hoher.
- **Schnelle Tests:** 39508 bestanden, 0 fehlgeschlagen (vorher 38142).
- **Bildläufe:** alle 16 ohne Fehler, Bilder in allen drei Stilen angesehen. `ablauf-de` brach einmal ab, weil es gleichzeitig mit `ablauf` dieselbe Bilddatei schrieb. Einzeln wiederholt ohne Fehler.
- **Die .bat wirklich ausgeführt, aber nachgestellt:** WinGet ist eine Attrappe, die Registry liegt unter `HKCU\Software\WUT-Test`, Dienste, Apps und Ruhezustand sind ersetzt, Adminrechte werden nicht angefordert. Geprüft in beiden Sprachen: alle Tweaks, Fehler mitten im Lauf, zweiter Start, ohne Internet, ohne WinGet, später erscheinendes WinGet, kein Windows 11, Abbruch, abgelehnte Rechte, ausgetauschte Kopie, Pfad mit Leerzeichen, Klammern, `&`, `%`, `!` und Umlauten.
- **Einschleusen:** erfundene Kennungen lehnt der Erzeuger ab. 15 schwierige Texte kommen unverändert an, nichts davon wird ausgeführt.
- **ISO:** mit und ohne Paket, Konto und die übrigen Optionen. Die Befehle zum Ablegen liefen wirklich, in einen Testordner, das Skript kam Byte für Byte an.
- **Echtes WinGet:** nur die Suche nach installierten Paketen, ihre Rückgabewerte passen.
- **Defender:** findet in der Beispieldatei nichts.
- **Geänderter vorhandener Test:** Die Zahl der Boxen auf der ISO-Seite ist um die neue Zeile höher.
- **Normalbau** 0.7.0 mit Setup und ZIP ohne Fehler.
- `pruefen.sh`: Version überall gleich, nur die bekannten Platzhalter offen.

**Meldung von Defender:** Um 04:40:15 hat Defender `Trojan:PowerShell/PsAttack.B` gemeldet. Auslöser war eine Befehlszeile dieser Sitzung mit einem Hilfsskript für die Prüfung, nicht das Paket. Sie wurde blockiert und lief nicht. Der Weg wurde verworfen, das Beispiel erzeugt jetzt `Tests.exe --paket-beispiel <Datei>`.

## Nicht geprüft
- Ein Lauf mit echten Adminrechten samt Rückfrage von Windows, auch der Rückgabewert aus dem erhöhten Fenster.
- Echte Installationen, echte Tweaks und echtes Entfernen von Apps durch das Paket.
- Eine echte Windows-Installation mit dem Paket in der ISO, ob WinGet dort rechtzeitig kommt, und ein mit Rufus erstellter Stick.
- Start von einem echten USB-Stick oder Netzlaufwerk und die Warnung von SmartScreen.
- Andere Virenscanner als Defender.

## Schritte für Nils in einer VM
1. In einer VM mit Windows 11 ein Paket mit zwei Programmen, einer App und zwei Tweaks von einem Netzlaufwerk starten. Einmal die Rückfrage von Windows ablehnen, einmal bestätigen.
2. Log und .reg-Datei unter `C:\Program Files\WUT Package` ansehen, die .reg-Datei doppelklicken und die alten Werte prüfen.
3. Das Paket noch einmal starten. Alles muss übersprungen werden. Dann mit `/S` starten und `echo %errorlevel%` ansehen.
4. Eine ISO mit lokalem Konto, Tweaks und Programmen erstellen und installieren. Nach der ersten Anmeldung öffnet sich das Fenster, am Ende ist die Verknüpfung weg.
5. Dasselbe ohne Netzwerkkarte: Die Verknüpfung bleibt. Netzwerk verbinden und sie starten.
6. Schritt 4 mit einem Rufus-Stick wiederholen.

## Commits
- a74403d Installation package: save the queue as a .bat and install queued programs from the ISO
- ddf373d Website: installation package in the 0.7.0 changelog

Nur lokal auf `main`, nicht gepusht.

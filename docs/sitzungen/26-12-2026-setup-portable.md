# Setup und portable Version

**Stand:** 26-12-2026 01:06:30

## Thema
Nils wünschte sich eine setup.exe zum Installieren und eine portable Version. Teil von 0.7.0. Bisher gab es nur die einzelne `WinUtilityTools.exe` und `start.ps1`.

## Lösung
- **`WinUtilityTools-Setup.exe`** (selbst geschrieben, `setup/`): legt WUT nach `%ProgramFiles%\Win Utility Tools`, trägt es ins Startmenü und unter „Installierte Apps“ ein, auf Wunsch mit Symbol auf dem Desktop. Erneutes Ausführen aktualisiert. Bricht etwas ab, wird der vorige Stand wiederhergestellt.
- **Deinstallieren:** entfernt nur, was das Setup angelegt hat. Fremde Dateien bleiben. Einstellungen, Protokolle und Sicherungen nur auf Wunsch.
- **Still:** `/S`, Ordner mit `/D=C:\Ordner` am Ende, bei beiden. Rückgabewerte: 0 gut, 87 falsche Angaben, 1602 abgebrochen, 1603 Fehler, 1605 nicht installiert, 1618 WUT läuft noch.
- **`WinUtilityTools-Portable.zip`:** dieselbe .exe mit der Markierung `WinUtilityTools.portable` und einer Liesmich-Datei in beiden Sprachen. Alles Eigene liegt in `WUT-Data` daneben, nichts in Registry oder AppData. Verlauf und Sicherungen sind je PC getrennt, Einstellungen gelten überall. In einem schreibgeschützten Ordner kommt eine verständliche Meldung.
- **Einstellungen:** Der Abschnitt „Diese Kopie“ zeigt die Art und wo die Daten liegen.
- **Selbst-Update:** geht für alle drei Arten. Bei einer installierten WUT wird auch die Version unter „Installierte Apps“ angepasst.
- **Bauen und Release:** `build.ps1` baut alle drei Dateien und `SHA256.txt`, der Workflow lädt sie hoch.
- **Webseite und README:** Setup als Hauptdownload, darunter portable Version und einzelne Datei.

### Eigene Entscheidungen
- Das Setup kopiert sich als `Uninstall.exe` in den Programmordner. So klappt das Deinstallieren auch nach einem Wechsel auf 0.4.0 bis 0.6.0.
- Installieren geht nur auf eingebauten Laufwerken mit NTFS oder ReFS und nur dort, wo ausschließlich Administratoren schreiben dürfen. WUT läuft mit Adminrechten, sonst könnte jemand die .exe austauschen.
- Ein anderer Ordner geht erst nach dem Deinstallieren. Ordner mit fremden Dateien lehnt das Setup ab.
- Verknüpfungen gelten für alle Benutzer. Das Desktop-Symbol ist beim ersten Mal vorgewählt, danach bleibt es, wie es ist.
- Die stille Deinstallation behält die Daten immer. Sicherungen anderer Windows-Konten bleiben auch beim Löschen der Daten.
- Die portable Version wechselt nur bis 0.7.0 zurück, weil ältere die Markierung nicht kennen und auf dem PC speichern würden.
- Die Kennung eines PCs ist eine Prüfsumme aus Windows-Kennung und Konto. Auf dem Stick steht sie nur so, auch zwei Konten an einem PC sind getrennt.
- Eine WUT aus `start.ps1` in `%LOCALAPPDATA%\Programs` bleibt unangetastet und benutzt dieselben Einstellungen wie eine installierte.
- Herausgeber unter „Installierte Apps“ ist „nilszh“, wie in der Lizenz.

### Grenze
Der Ordner der portablen Version ist meist für jeden beschreibbar. Der Hinweis steht in der Liesmich-Datei.

## Geänderte Dateien
- **Neu:** setup/Setup.cs, setup/SetupFenster.cs, portabel/WinUtilityTools.portable, portabel/README - LIESMICH.txt, src/Lage.cs, tests/SetupTests.cs
- **Geändert:** .github/workflows/build.yml, build.ps1, src/Autostart.cs, src/Fenster.cs, src/Iso.cs, src/Kern.cs, src/Programm.cs, src/Seiten.cs, src/Sprache.cs, src/System.cs, src/Wartung.cs, tests/Tests.cs, README.md, README.de.md, webseite (beide Startseiten, beide Changelogs, stil.css)

## Tests
- 20120 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Danach änderte sich nur noch ein Abstand auf der Seite zum Deinstallieren, dafür liefen die 4815 Prüfungen von `Tests.exe setup` und die Bildläufe `setup` und `setup-de` noch einmal ohne Fehler.
- Alle acht Bildläufe. `technik-de` und `win-de` meldeten zuerst 4 und 5 Fehler, alle bei der Bedienung des Zahnrads mit der Leertaste. Einzeln wiederholt bestanden beide mit derselben Testdatei. Vermutlich nahm ein anderes Fenster den Tastaturfokus, sicher belegt ist das nicht. Dieselbe Stelle steht schon im Log zu Overwolf und Blitz.
- Abbruch vor jeder einzelnen Änderung beim Installieren, Aktualisieren und Deinstallieren, dazu gesperrte Datei, laufende WUT, fremde Dateien, still, zwei PCs, schreibgeschützt und Updates aller drei Arten, jeweils auf Englisch und Deutsch.
- Dabei gefunden und behoben: Nach einem Abbruch ganz am Ende ließ sich die Deinstallation nicht noch einmal starten.
- Das fertige Setup installierte und entfernte in einem Temp-Ordner mit Probe-Schlüssel. Beide Dateien waren gleich den gebauten, danach blieb nichts übrig.
- Eine portable Testkopie (nur mit anderen Sperrnamen, ohne Adminrechte und ohne Netz) lief 25 Sekunden. Die Registry-Schlüssel und AppData-Ordner von WUT blieben unverändert.
- `sha256sum -c SHA256.txt` bestätigt alle drei Dateien. `webseite/pruefen.sh` läuft durch, offen sind nur die bekannten Platzhalter. Startseiten im internen Browser angesehen, Englisch am Desktop, Deutsch in Handybreite.

## Nicht geprüft
- Eine echte Installation mit Adminrechten nach `Program Files`, samt Startmenü, „Installierte Apps“ und Deinstallation aus Windows heraus.
- SmartScreen und ein echter USB-Stick an zwei PCs.
- Der geänderte Workflow auf GitHub.
- Ein Update über das echte GitHub.

## Schritte für Nils
In einer virtuellen Maschine:
1. `WinUtilityTools-Setup.exe` starten, installieren und WUT aus dem Startmenü öffnen.
2. Unter „Installierte Apps“ Name, Version, Symbol und Größe ansehen.
3. Das Setup noch einmal starten, einmal bei offener WUT und einmal bei geschlossener.
4. Eine eigene Datei in den Programmordner legen und WUT aus Windows heraus deinstallieren. Die Datei muss bleiben.
5. Die ZIP auf einen USB-Stick entpacken, an zwei PCs starten und den Verlauf vergleichen.

Die Download-Links auf der Webseite und in den READMEs stimmen erst, wenn 0.7.0 auf GitHub erschienen ist. Webseite deshalb erst danach aktualisieren.

## Commits
- 929bc7d Add a setup and a portable version, self-update for all three kinds
- ac18b2d Website and README: setup as main download, portable version and single file

Nur lokal auf `main`, nicht gepusht.

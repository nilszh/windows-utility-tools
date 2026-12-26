# Windows 11 direkt bei Microsoft herunterladen

**Stand:** 26-12-2026 05:54:00

## Thema
Nils wünschte sich auf der Seite „Windows-ISO“ einen Download, der die ISO direkt über WUT von Microsoft holt. Letzter Teil für 0.7.0.

## Ursache
- Der ISO-Link auf der Webseite von Microsoft hat eine Bot-Erkennung. Die umgeht WUT nicht.
- Der Weg des Media Creation Tools geht ohne Anmeldung. Er liefert aber eine ESD, keine ISO. WUT baut das Installationsmedium deshalb selbst.

## Lösung
- **Auswahl:** „Herunterladen“ neben „Datei wählen“. Sprache und x64 oder ARM64 sind wie bei Windows vorgewählt. Version, Build, Größe, nötiger und freier Platz, Ziel, Lizenzhinweis und Link zu den Lizenzbedingungen stehen im selben Fenster. Der Weg über die Webseite von Microsoft bleibt.
- **Katalog:** WUT fragt den Update-Dienst von Microsoft nach `products.cab`, prüft Größe und SHA-256 und liest die Liste. Mitgeschickt werden nur feste Werte, nichts über den PC. Angeboten werden die 38 Sprachen für x64 und ARM64, keine Fassungen für Firmen oder China.
- **Download:** Nur Hosts von Microsoft, bei jeder Weiterleitung geprüft. Fortschritt mit Tempo und Restzeit. Anhalten und Fortsetzen geht auch nach einem Neustart von WUT, kurze Aussetzer überbrückt WUT selbst. Hat Microsoft die Datei geändert, beginnt der Download neu. Verwendet wird die ESD erst nach bestandener Prüfsumme und bleibt beim Bauen gegen Änderungen gesperrt.
- **Bauen:** Welches Abbild was ist, liest WUT aus der Beschreibung in der ESD. `wimgapi.dll` aus Windows packt um: `boot.wim` (Windows PE und Setup, Setup startet) und `install.wim` mit allen Editionen. Eingehängt wird nichts. Das Setup-Medium liest ein eigener kleiner Leser direkt in die ISO. Am Ende läuft dieselbe Prüfung wie bei jeder gewählten ISO.
- **Danach:** Übrig bleibt nur die ISO, sie ist gleich gewählt. Scheitert das Bauen, bleibt der Download erhalten.

### Eigene Entscheidungen
- `install.wim` mit LZX statt `install.esd`: Das Packen als ESD dauerte in der Probe viermal so lange und braucht mehrere GB Arbeitsspeicher. Die ISO wird dadurch größer, geschätzt etwa 8,4 GB.
- Platz: das Vierfache der Downloadgröße, also etwa 25 GB (6,3 bis 6,7 GB Download je nach Sprache, in WUT als 5,9 bis 6,2 GB angezeigt).
- Vorgeschlagen wird der Ordner „Downloads“. Der PC bleibt wach, der Bildschirm darf ausgehen. Beim Bauen läuft WUT mit niedrigerem Vorrang.
- Während des Downloads bleiben alle Seiten bedienbar, auch Tweaks lassen sich anwenden. Nur das Update von WUT wartet.
- Der große Knopf bleibt „Datei wählen“.

### Dabei gefunden
- **IMAPI:** Der ISO-Schreiber von Windows benutzt immer dieselben Namen im Temp-Ordner. Zwei gleichzeitige Vorgänge scheiterten mit 0xC0AAB138, auch bei der schon vorhandenen Funktion „ISO erstellen“. Jeder Vorgang hat jetzt einen eigenen Ordner, und das Anlegen wird bei genau diesem Fehler kurz wiederholt.
- **Test für AMD Software:** Er hing davon ab, ob das Programm auf dem PC installiert ist, und wie schnell das Einlesen war. Für diesen Test gilt jetzt eine feste Erkennung. Geprüft wird dasselbe.

## Quellen
- Microsoft Learn: die Seiten zu `wimgapi` (Windows Imaging Interface). Lizenzseite von Microsoft.
- Antworten des Dienstes und der Aufbau echter Dateien, gelesen über Teilabrufe von wenigen MB. Kein fremder Code.

## Geänderte Dateien
- Neu: src/IsoLaden.cs, src/IsoLadenSeite.cs, tests/DownloadTests.cs, tests/TestWim.cs
- Geändert: src/Iso.cs, src/IsoSeite.cs, src/Fenster.cs, src/Seiten.cs, src/Direkt.cs, src/Stil.xaml (Auswahlliste), tests/Tests.cs, tests/ZugangTests.cs
- Texte: README.md, README.de.md, webseite/index.html, webseite/changelog.html, webseite/de/index.html, webseite/de/neuerungen.html

## Tests
- 40336 schnelle Prüfungen bestanden, 0 fehlgeschlagen, gestartet aus PowerShell. Alle 16 Bildläufe ohne Fehler, höchstens vier gleichzeitig.
- Neu, mit lokalem Server: Katalog gut, beschädigt, falscher Digest, unbekannter Aufbau, fremder Host; Weiterleitungen, falsche Prüfsumme, Abbruch, Fortsetzen, geänderte Datei, Server ohne Teilabruf, zu wenig Platz, FAT32. Ganzer Bau aus kleinen selbst erzeugten ESDs für x64 und ARM64, dazu acht unerwartete Inhalte. Alles in beiden Sprachen. Nur dieser Teil: `Tests.exe iso`.
- Zwei Erwartungen in vorhandenen Tests angepasst: der umbenannte Knopf „Webseite von Microsoft“ und die Zahl der Rahmen auf der Seite, weil der erste Abschnitt jetzt zwei Karten hat.
- Einmal echt mit dem Code von WUT: Katalog mit 76 Fassungen gelesen. Die echten Beschreibungen für x64 (6 Editionen) und ARM64 (3 Editionen) ergeben den richtigen Bauplan. Das echte Verzeichnis des Setup-Mediums (1068 Dateien) enthält alle Startdateien.
- Normalbau 0.7.0 und `webseite/pruefen.sh` laufen durch, offen sind nur die bekannten Platzhalter. Bilder in allen drei Stilen angesehen.

## Nicht geprüft
- **Der ganze Weg mit der echten Datei.** Sie wurde nicht geladen (über 6 GB, nicht freigegeben). Offen sind damit Dauer, tatsächlicher Platz und die Größe der ISO.
- Ob die fertige ISO startet und das Windows Setup durchläuft, x64 wie ARM64.
- Mit Administratorrechten: Die Tests liefen ohne, WUT selbst läuft mit.
- Eine echte Sprachausgabe. Namen und Meldungen für Vorleseprogramme sind geprüft.

## Schritte für Nils
1. Freigeben, dass die echte Datei einmal geladen wird, oder es selbst in WUT tun: „Windows-ISO“, „Herunterladen“. Etwa 25 GB müssen frei sein.
2. Zwischendurch einmal anhalten, WUT schließen und fortsetzen.
3. Die ISO in einer virtuellen Maschine starten und Windows bis zum Desktop installieren. Am besten vor dem Release von 0.7.0.

## Commits
- 28591ae Windows ISO: download Windows 11 from Microsoft and build the ISO
- 982fe06 Website and README: Windows 11 download

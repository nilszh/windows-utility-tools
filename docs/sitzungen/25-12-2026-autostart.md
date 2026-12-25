# Autostart aufräumen (0.6.0)

**Stand:** 25-12-2026 23:23:08

## Thema
Auf der Seite „Autostart“ ließen sich Einträge nur ein- und ausschalten. Übrig gebliebene Einträge, deren Programm fehlt, wurden nicht erkannt oder gar nicht angezeigt und konnten nicht gelöscht werden.

## Lösung
- **Defekte erkennen:** Fehlt die Datei oder das Ziel einer Verknüpfung oder ist der Befehl leer, steht der Eintrag mit „Defekt“ und Grund oben. Früher übersprungene Einträge erscheinen, wenn sie defekt sind.
- **Keine Fehlalarme:** Netzwerk, fehlende Laufwerke und fehlende Rechte gelten als „Nicht prüfbar“, nie als defekt. Netzwerkpfade werden nicht angefasst. Geprüft wird im Hintergrund mit Zeitgrenze, das Fenster bleibt bedienbar.
- **Löschen:** Jeder Eintrag lässt sich einzeln zum Löschen vormerken (rot, „Wird gelöscht“). „Defekte Einträge aufräumen“ merkt alle defekten auf einmal vor. Bei intakten Einträgen erklärt die Nachfrage, dass das Programm installiert bleibt.
- **Genau nur dieser Eintrag:** Gelöscht werden der Wert und sein StartupApproved-Wert oder die eine Datei im Autostart-Ordner. Direkt davor wird noch einmal verglichen. Hat sich etwas geändert, wird nichts gelöscht.
- **Rückgängig:** Über den Verlauf, mit den ursprünglichen Rohdaten und dem Schaltzustand. Dateien liegen mit Prüfsumme in `%LOCALAPPDATA%\Win Utility Tools\Startup`. Gleichnamiges wird nie überschrieben.
- **Popup:** „2 Einträge löschen“. Export und Import übertragen Löschungen nie.

### Eigene Entscheidungen
- Das Schild „Defekt“ ist gelb, damit es nicht wie eine vorgemerkte Löschung aussieht.
- Löschen ersetzt ein vorgemerktes Umschalten. Solange die Löschung vorgemerkt ist, ist der Schalter gesperrt.
- Der namenlose Standardwert eines Schlüssels erscheint nur, wenn er defekt ist. Sein Schalter ist gesperrt.
- Geht ein defekter Eintrag inzwischen wieder oder wurde er geändert, fällt er aus der Vormerkung.
- Gelöschte Dateien kommen in den eigenen Ordner statt in den Papierkorb. Fällt ein Eintrag aus dem Verlauf (200 Einträge), verschwindet auch seine Sicherung.
- Die Übersicht nennt die Zahl defekter Einträge, zählt sie aber nicht als aktiv.
- Die alte Hilfsfunktion `ExeAus` ist weg, ihre Prüfung wurde mit echten Probedateien übertragen.

## Geänderte Dateien
src/Autostart.cs (neu), src/Fenster.cs, src/Kern.cs, src/Seiten.cs, src/Stil.xaml, src/System.cs, src/Unten.cs, tests/Tests.cs, README.md, README.de.md, webseite/index.html, webseite/de/index.html, webseite/changelog.html, webseite/de/neuerungen.html, webseite/bilder (14 Bilder `-060` statt `-050`)

## Tests
- 10504 Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe (technik, win, kompakt, ablauf, auch mit `-de`) ohne Fehler.
- Löschen und Rückgängig nur mit Probe-Schlüsseln und Probe-Ordnern.
- Nur lesend auf die echten Einträge dieses PCs angewendet: 24 Einträge, 23 in Ordnung, 1 defekt, 0 nicht prüfbar. Der defekte fehlt wirklich.
- Eigenes Lesen von Verknüpfungen an 157 Startmenü-Verknüpfungen mit Windows verglichen: kein Fehlalarm.
- Bilder in allen drei Stilen stichprobenartig angesehen, auch im kleinsten Fenster.
- Startseite in beiden Sprachen und schmal im internen Browser angesehen, `pruefen.sh` läuft durch.

## Nicht geprüft
- Bedienung mit echter Maus und Tastatur, Vorleseprogramm, Windows-Skalierung über 100 %.
- Löschen echter Einträge, auch nicht unter HKLM oder im gemeinsamen Autostart-Ordner.
- Ein echtes Netzlaufwerk.

## Schritte für Nils
1. Seite „Autostart“ öffnen und den als defekt gemeldeten Eintrag ansehen. Zum Ausprobieren löschen und im Verlauf rückgängig machen.
2. Pushen und Release erst, wenn alles für 0.6.0 fertig ist. Dann das Datum eintragen.

## Commits
- 50c57cf Startup page: detect broken entries, delete entries with undo through the history, and clean up all broken ones at once
- 8d678f7 READMEs and website: cleaning up startup entries in 0.6.0
- d32f3c5 Website: new app screenshots in the 0.6.0 look

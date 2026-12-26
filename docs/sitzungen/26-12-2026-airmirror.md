# AirMirror in der Programmliste

**Stand:** 26-12-2026 06:00:10

- **Thema:** Nils möchte sein Programm AirMirror (AirPlay-Empfänger, veränderte Version von AirGlass, GPL-3.0) in WUT haben, sobald es veröffentlicht ist.
- **Lösung:** Eintrag unter „Medien“, Installation und Updates über das Release auf GitHub wie bei BatteryHub. Der Installer wird mit der Prüfsumme von GitHub verglichen und geöffnet. Erkannt wird das Programm am Uninstall-Schlüssel und am Hersteller „AirMirror“.
- **Hinweis:** Im Installationspaket (.bat) fehlt es, weil dort nur Programme von WinGet hineinkommen.
- **Geänderte Dateien:** daten/programme.json, daten/icons.json, src/System.cs, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html
- **Tests:** zusammen mit dem Windows-Download 40384 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Bildläufe technik, technik-de, win-de und kompakt-de ohne Fehler. Das Release 1.0.0 enthält den Installer mit Prüfsumme, das Icon ist erreichbar.
- **Nicht geprüft:** die echte Installation über WUT und ein Update auf eine neuere Version
- **Schritte für Nils:** AirMirror nach dem Release von 0.7.0 einmal über WUT installieren.
- **Commit:** b97bc1e Add AirMirror to the program list

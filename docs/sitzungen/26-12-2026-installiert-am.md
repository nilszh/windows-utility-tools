# Deinstallieren: „Installiert am“ und Sortieren nach Datum

**Stand:** 26-12-2026 01:35:02

## Thema
Nils wünschte sich auf der Seite „Deinstallieren“ das Installationsdatum. Teil von 0.7.0. Nebenbei geklärt: Woher kommen die 17 Dateien `wut-<32 Zeichen>.json` im Temp-Ordner?

## Lösung
- **Datum je Eintrag:** „Installiert am TT-MM-JJJJ“ klein unter dem Namen, in „kompakt“ daneben. Es steht auch in den Details im Popup und in der Nachfrage.
- **Quelle:** `InstallDate` in drei Schreibweisen (JJJJMMTT, Sekunden seit 1970, M/TT/JJJJ). Unmögliche Daten, Daten vor 1995 und in der Zukunft zählen nicht.
- **Ersatz:** letzte Änderung des Uninstall-Schlüssels, nur gelesen, mit „Zuletzt geändert am“ beschriftet. Bei zusammengefassten Einträgen gilt das älteste brauchbare `InstallDate`.
- **Store-Apps:** Installationszeit aus der Paketverwaltung von Windows, sonst die letzte Änderung des Paketordners. Ohne jede Quelle steht nichts da.
- **Sortieren:** „Name“ oder „Neueste zuerst“ neben dem Suchfeld, Vorgabe Name. Die Wahl bleibt gespeichert, auch portabel. Ohne Datum steht ein Eintrag hinten, bei gleichem Tag gilt der Name. Suche, Haken und Vorgemerktes bleiben.
- **Bedienung:** Tab und Eingabetaste gehen, Vorleseprogramme erfahren die gewählte Reihenfolge und das Datum je Programm.

### Temp-Dateien
- **Ursache:** Die Datei ist die Programmliste, die WinGet für WUT schreibt. Endet der Prozess, während WinGet noch arbeitet, schreibt WinGet sie erst danach, und niemand löscht sie. Alle 17 stammen aus Testläufen vom 25-12-2026 zwischen 16:51 und 23:02 Uhr, das zeigen die Protokolle. Wer WUT während des Ladens schließt, konnte dasselbe auslösen.
- **Behoben:** Beim Beenden stoppt WUT dieses WinGet (es liest nur) und löscht die Datei.
- Die 17 vorhandenen Dateien liegen noch da.

### Eigene Entscheidungen
- Ohne `InstallDate` in allen zusammengefassten Einträgen gilt die neueste Änderung, passend zu „zuletzt geändert“.
- Die Grenzen 1995 und Zukunft gelten auch für den Ersatz.
- Der Hersteller steht weiter nur in den Details, damit die Zeilen ruhig bleiben.

### Grenzen
- Bei Store-Apps nennt Windows den Tag, an dem die jetzige Version installiert wurde. Nach einem Update der App ist das der Tag des Updates.
- Manche Programme setzen `InstallDate` bei einem Update neu.
- Wird WUT gewaltsam beendet (Task-Manager, Absturz), kann weiter eine Temp-Datei liegen bleiben. Die portable Version räumt sie beim nächsten Start weg.

## Geänderte Dateien
- **Neu:** tests/DatumTests.cs
- **Geändert:** src/System.cs, src/Seiten.cs, src/Kern.cs, src/Unten.cs, src/Stil.xaml, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- 20330 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Neu: alle Schreibweisen, ungültige Daten, Ersatz, zusammengefasste Einträge, Store-Apps, Reihenfolge, Details, beide Sprachen.
- Alle acht Bildläufe ohne Fehler, höchstens vier gleichzeitig. Neu: Datum, Sortieren mit Suche und Vorgemerktem, Eingabetaste, Vorleseprogramm, Sprachwechsel, kleinstes Fenster, Speichern in Registry und portabler Datei.
- In den ersten Anläufen schlugen zwei neue Prüfungen fehl. Sie zählten den Buchstaben im Ersatzsymbol und ein leeres Versionsfeld mit. Berichtigt wurden die Prüfungen, nicht die Seite.
- `ablauf-de` scheiterte einmal an der Nachfrage ohne Wiederherstellungspunkt. Der ältere Test wartete fest 400 ms, vermutlich zu kurz bei vier gleichzeitigen Läufen. Er wartet jetzt auf den Zustand, wie die Zeile darunter seit 13f3a6c, und prüft zusätzlich, dass vorher nichts geändert wird. Danach liefen beide Abläufe durch.
- Zwischendatei: Ein eigener Testprozess endet, bevor das fremde Programm schreibt. Ohne die Korrektur bleibt die Datei liegen, mit ihr nicht. Nach allen Läufen lagen weiter genau 17 Dateien im Temp-Ordner.
- Tempo auf diesem PC: Die 316 Uninstall-Einträge lesen dauert etwa 35 bis 50 ms, die Änderungszeiten machen davon höchstens 6 ms aus. Die Store-Apps laden im Hintergrund, 40 Pakete brauchen 0,2 bis 0,5 Sekunden.
- Bilder in allen drei Stilen angesehen, auch im kleinsten Fenster. Normalbau 0.7.0 und `pruefen.sh` ohne Fehler, offen sind nur die bekannten Platzhalter.

## Nicht geprüft
- Fertige .exe mit echter Maus und Tastatur, echtes Vorleseprogramm, Leertaste auf den neuen Knöpfen, Windows-Skalierung über 100 %.
- Store-Apps unter einem anderen Administratorkonto. Dort fehlt das Datum vermutlich.
- WUT während des Ladens wirklich schließen, geprüft ist nur der nachgestellte Prozess.
- Neuerungen-Seiten im Browser.

## Schritte für Nils
1. Die Seite „Deinstallieren“ in der fertigen .exe ansehen und einmal „Neueste zuerst“ wählen.
2. Die 17 Dateien `wut-<32 Zeichen>.json` in `%TEMP%` kannst du löschen, WUT braucht sie nicht mehr.
3. Beim Release die App-Bilder der Webseite erneuern.

## Commits
- 13b5a9b Uninstall page: show install dates and sort by newest, clean up the WinGet export file on exit
- f6d7cef Website: install dates in the 0.7.0 changelog

Nur lokal auf `main`, nicht gepusht.

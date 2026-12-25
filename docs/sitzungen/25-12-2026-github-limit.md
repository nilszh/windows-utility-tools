# Meldung beim GitHub-Abfragelimit und weniger Abfragen (0.4.1)

**Stand:** 25-12-2026 16:53:23

## Problem
0.4.0 meldete nach dem Start „GitHub can't be reached: … (403) Forbidden.“, obwohl GitHub erreichbar war.

## Ursache
GitHub erlaubt ohne Anmeldung 60 API-Abfragen je Stunde und Internetanschluss. Sie waren aufgebraucht. WUT hielt jeden Fehler außer 404 für „nicht erreichbar“ und fragte bei jedem Start und nach jeder angewendeten Änderung neu.

## Lösung
- **Meldung:** Beim Limit (403 oder 429) nennt WUT Datum und Uhrzeit, ab wann es wieder geht. Das gilt für Selbst-Update, ältere Versionen, Programm-Updates und das Installieren von GitHub-Programmen. Anderes 403, 404, Zeitüberschreitung und „nicht erreichbar“ haben eigene Texte.
- **Zeitpunkt:** aus `Retry-After` und `X-RateLimit-Reset`, der spätere zählt. Gerechnet wird mit der Uhr von GitHub, damit eine falsche PC-Uhr nicht stört. Ohne Angabe wartet WUT eine Minute, wie es die GitHub-Doku verlangt.
- **Sperre:** Bis dahin fragt WUT nicht weiter, auch nicht per Klick und nach einem Neustart.
- **Merken:** je Projekt 1 Stunde in `HKCU\Software\Win Utility Tools\GitHub`. So fragt WUT von selbst im Normalfall höchstens viermal je Stunde (WUT und drei Programme; nach einem Fehler oder ohne passenden Installer früher wieder), und ein neues Release bleibt höchstens eine Stunde verborgen. „Nach Updates suchen“ und „Neu suchen“ fragen immer neu. „Neu suchen“ gibt es jetzt auch, wenn alles aktuell ist.
- **Fehler:** Sie überschreiben nichts Gemerktes. Ein schon bekanntes Update bleibt sichtbar.

### Warum so und nicht mit ETag
Laut GitHub-Doku zählt eine Antwort „unverändert“ (304) nur mit Anmeldung nicht zum Limit. Ohne Anmeldung spart sie nichts. Ein Zeitpunkt mit Versionsnummer ist einfacher und spart wirklich.

### Sicherheit
- HKCU kann jedes Programm ohne Adminrechte ändern. Gemerkt werden deshalb nur Zeitpunkt und Version, nie Prüfsumme, Adresse oder Versionstext. Gemerktes lässt sich technisch nicht installieren.
- Vor jedem Wechsel holt WUT genau die gewählte Version frisch von GitHub, vor der Rückfrage. Prüfsumme und Adresse werden wie bisher geprüft.
- Wer den Speicher fälscht, kann höchstens eine falsche Version anzeigen oder die Suche verzögern.

### Wackeliger Test „Import aus der anderen Sprache“
Die Vermutung stimmte nur halb. Die Programmliste war nicht zu langsam: Laut Protokoll von 16:36:14 lieferte WinGet bei vier Läufen zugleich gar keine. Längeres Warten hätte nicht geholfen. Der Test benutzt jetzt eine feste Liste und prüft zusätzlich, dass WUT den Import ohne Liste ablehnt.

## Geänderte Dateien
src/System.cs, src/Wartung.cs, src/Seiten.cs, tests/Tests.cs, README.md, README.de.md, webseite/ (index.html, changelog.html, de/index.html, de/neuerungen.html)

Der Hinweis für 0.3.1 und älter nennt jetzt „die neueste Version“ statt 0.4.0, weil der Download-Knopf immer die neueste lädt. „Ältere Versionen ab 0.4.0“ stimmt weiter.

## Tests
- 8090 Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe (technik, win, kompakt, ablauf, auch mit `-de`) ohne Fehler, je vier zugleich.
- Die GitHub-API ist in allen Läufen durch einen kleinen Webserver auf diesem PC ersetzt. Tests verbrauchen das Stundenlimit nicht mehr.
- Meldung auf Deutsch und Englisch in den Bildern angesehen, auch im kleinsten Fenster: nichts abgeschnitten.
- Normaler Build mit 0.4.1 und `webseite/pruefen.sh` laufen durch.
- Nicht geprüft: das echte Limit bei GitHub, ein echtes Update oder eine echte Installation über GitHub, der Start der fertigen .exe.

## Aufgefallen, nicht geändert
- Scheitert die Programmliste, sagt WUT beim Import weiter „wird noch geladen“.
- `start.ps1` zeigt beim Limit noch die rohe 403-Meldung.

## Schritte für Nils
1. Push und Version 0.4.1 freigeben.
2. Vor dem Release das Datum in `webseite/changelog.html` und `webseite/de/neuerungen.html` eintragen.

## Commits
- 4b33d7a GitHub: explain the request limit, remember versions for an hour, and fetch fresh data before installing
- a0f9d02 Website: add the 0.4.1 changelog and update the download version

# Falsche Einträge bei Programm-Updates

**Stand:** 25-12-2026 01:12:26

## Problem
BatteryHub 1.1.5 (GitHub krisgfx9) war aktuell, trotzdem bot die Seite 2.1.2 an. Das ist die Version des fremden Pakets DORON177.BatteryHub. Beim Aktualisieren wäre ein anderes Programm installiert worden.

## Ursache
WinGet kennt BatteryHub nicht und ordnet es nach Name und Hersteller zu. Die Hersteller heißen „BatteryHub contributors“ und „Battery Hub contributors“, das hält WinGet offenbar für gleich.

## Lösung
- Die drei Programme mit `github:`-Kennung werden am Uninstall-Schlüssel oder am genauen Hersteller mit Namen erkannt. Die Kennzeichen stehen in `GitHubUpdates.Kennzeichen` in src/System.cs. Ein neues GitHub-Programm braucht dort einen Eintrag, sonst schlägt ein Test fehl.
- WinGet-Zeilen, die einen solchen Eintrag meinen, fallen weg. Das echte fremde Battery Hub bleibt. Im Zweifel erscheint kein Update.
- Updates dieser Programme kommen von GitHub: nur für installierte, gleichzeitig, höchstens 12 Sekunden. Angezeigt wird nur eine neuere Version mit passendem Installer und Prüfsumme.
- Klappt GitHub nicht, bleibt die übrige Liste da und ein Hinweis nennt die nicht geprüften Programme.

## Geänderte Dateien
src/System.cs, src/Seiten.cs, tests/Tests.cs

## Tests
- 604 Prüfungen bestanden, dazu die drei Läufe technik, win und kompakt ohne Fehler
- Mit echten Daten nur gelesen: BatteryHub erscheint nicht mehr, GitHub war erreichbar
- Nicht geprüft: ein echtes Update über GitHub und ein installierter Sidekick Monitor. Dessen Schlüssel ist aus der appId berechnet, die Rechnung stimmt beim fremden Battery Hub mit dem WinGet-Manifest überein.

## Schritte für Nils
Keine. Push und Version gibst du selbst frei.

## Commits
- e33f928 Programm-Updates: GitHub-Programme nicht mehr fremden WinGet-Paketen zuordnen

<img src="marke/wut-schriftzug.svg" alt="WUT – Windows Utility Tools" width="465">

# WUT – Windows Utility Tools

Programme installieren, Windows anpassen, aufräumen und Treiber finden. Alles in einem Fenster, auf Deutsch, für Windows 11.

## Starten

Entweder `WindowsUtilityTools.exe` unter [Releases](https://github.com/nilszh/windows-utility-tools/releases/latest) herunterladen, oder in PowerShell:

```powershell
irm https://raw.githubusercontent.com/nilszh/windows-utility-tools/main/start.ps1 | iex
```

Das Programm braucht Administratorrechte. Die .exe ist nicht signiert, deshalb kann Windows SmartScreen beim ersten Start warnen. Die SHA256-Prüfsumme steht bei jedem Release.

## Funktionen

- **Übersicht und Hardware:** Mainboard, Grafikkarte, Prozessor, RAM und mehr, mit Knopf zur Treiberseite des Herstellers
- **Programme:** installieren und aktualisieren über WinGet, Auswahl als Datei speichern und laden. Was schon installiert ist, ist ausgegraut.
- **Deinstallieren:** alle Programme auf dem PC, auch solche, die nicht in der Liste stehen
- **Tweaks:** Datenschutz, Werbung, Explorer, Taskleiste, Spiele und System
- **Windows-Apps, Autostart, Windows Update, Werkzeuge und Aufräumen**
- **Wiederherstellung:** Wiederherstellungspunkte erstellen, laden und löschen. Vor jeder Änderung am System legt das Programm einen Punkt an, wenn du den Haken in der Bestätigung nicht entfernst.
- **Updates:** Das Programm sucht beim Start auf GitHub nach einer neuen Version und installiert sie auf Wunsch. Die Suche lässt sich ausschalten. Ein Klick auf die Version unten links sucht von Hand, installiert das Update oder wechselt zu einer älteren Version (ab 0.2.0). Darunter führen drei Symbole zum GitHub-Projekt, zur Webseite und zu Ko-Fi.
- **Verlauf:** vor jedem Tweak werden die bisherigen Werte gesichert und lassen sich zurückholen

Nichts wird sofort geändert. Alles sammelt sich unten rechts als Auftrag und wird vor dem Anwenden mit altem und neuem Wert angezeigt. Ausnahme sind die Werkzeuge, sie starten einzeln nach einer Rückfrage.

## Icons

Icons installierter Programme liest das Programm vom PC. Die übrigen lädt es beim ersten Start von Google, DuckDuckGo, GitHub oder Microsoft und speichert sie unter `%LOCALAPPDATA%\Windows Utility Tools\Icons`. Im Repository liegen keine fremden Logos.

## Listen ergänzen

Die Listen liegen als JSON unter `daten/`. Ein Programm ist eine Zeile: `["WinGet-Kennung", "Name", "Beschreibung"]`. Dazu gehört ein Eintrag in `icons.json` mit der Website des Programms oder der Adresse eines Bildes. Die Reihenfolge ist egal, das Programm sortiert von A bis Z. Ein Registry-Eintrag bei Tweaks hat die Form `Pfad|Name|neuer Wert|Windows-Standard|Typ`. Ein leerer Standard heißt, dass es den Wert normalerweise nicht gibt, Typ `s` steht für Text.

## Bauen

Windows 11 bringt alles mit, es muss nichts installiert werden:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Version 1.0.0
powershell -ExecutionPolicy Bypass -File build.ps1 -Test; .\ausgabe\Tests.exe
```

Ein Tag wie `v1.0.0` baut die .exe auf GitHub und legt sie als Release ab.

## Rechte

Alle Rechte vorbehalten, siehe [LICENSE](LICENSE). Namen und Marken der aufgeführten Programme gehören ihren Herstellern.

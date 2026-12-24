# Erste Version von Windows Utility Tools

**Stand:** 25-12-2026 00:24:46

## Thema
Eigenes Windows-Programm mit ähnlichen Funktionen wie WinUtil, vollständig neu geschrieben, ohne übernommenen Code und ohne Fremdbibliotheken.

## Entscheidungen
- C# mit WPF auf .NET Framework 4.8, gebaut mit dem Compiler aus Windows
- Menü links, Standardstil „Dunkel und technisch“ mit Türkis, dazu „Windows 11“ und „Kompakt“; kein Orange
- Programme in sechs Kategorien: Browser, Kommunikation & Medien, Launcher, Werkzeuge, Entwicklung, Runtimes & Treiber
- Icons nur vom eigenen PC, sonst farbiger Buchstabe
- Sicherungen liegen unter HKLM, damit nur Administratoren sie ändern können

## Problem, Ursache, Lösung
- Der erste GitHub-Build schlug fehl. Ursache: Windows Server hat keine Systemwiederherstellung (rstrui.exe). Der Test überspringt diese Prüfung dort.
- NVIDIA App und AMD Software fehlen bei WinGet. Sie haben einen Knopf zur Herstellerseite.
- BatteryHub, Sidekick Monitor und TailRemote gibt es nur auf GitHub. Der Installer wird geladen, mit der Prüfsumme verglichen und geöffnet.

## Geänderte Dateien
Alles neu: src/, daten/, tests/, build.ps1, start.ps1, .github/workflows/build.yml, README.md, LICENSE, docs/mockup/

## Tests
- 503 Prüfungen lokal und auf GitHub bestanden, darunter Sichern und Rückgängig in einem eigenen Registry-Testbereich
- Oberfläche in allen drei Stilen gezeichnet, Bedienablauf automatisch durchgeklickt
- Nicht geprüft: Start mit Administratorrechten, echte Tweaks, Installationen, Werkzeuge und das Aufräumen, start.ps1

## Schritte für Nils
1. In einer VM testen: Tweaks anwenden und zurücknehmen, ein Programm installieren, aufräumen
2. Entscheiden, ob das Repository öffentlich wird. Erst dann funktionieren start.ps1 und der freie Download.

## Offen
Windows-ISO-Ersteller

## Commits
- 5a4ae82 Test: Systemwiederherstellung fehlt auf Windows Server
- 54ff828 Windows Utility Tools: erste Version

# Oberfläche moderner und runder (0.5.0)

**Stand:** 25-12-2026 17:09:30

## Thema
Nils wollte die Oberfläche moderner und nicht so kantig. Geändert ist nur die Optik. Aufbau, Texte, Bedienung und Funktionen sind gleich.

## Ursache
- `technik` hatte fast eckige Ecken (2 px) und ein hartes Raster aus Rahmen um jede Zeile, dazu eckige Schalter.
- Ecken, Hover und Fokus waren je Element einzeln gelöst und wirkten uneinheitlich.
- In der Übersicht war die Hardware-Karte höher als ihr Inhalt, darunter blieb ein leerer Bereich.

## Lösung
- **Ecken:** drei Stufen je Stil (`R1`, `R2`, `R3`), gesetzt in `Fenster.StilAnwenden()`. Alle Elemente benutzen nur diese.
- **technik:** Jede Gruppe ist eine ruhige, runde Fläche ohne Raster. Der aktive Menüpunkt ist eine runde, getönte Fläche.
- **win:** einzelne Karten mit feinem Rahmen, Akzentstrich am aktiven Menüpunkt.
- **kompakt:** flache Zeilen mit feiner Linie, Markierung mit runden Ecken.
- **Bedienelemente:** Schalter in Pillenform; Knöpfe, Felder, Haken, Bildlaufleiste, Fortschrittsbalken und Hinweistexte neu gestaltet. Maus, Druck, Tastaturfokus und „aus“ sind überall zu erkennen.
- **Schwebendes:** Popup, Versionsmenü, Dialoge und kurze Meldungen haben dieselbe runde Fläche mit weichem Schatten. Zeilen haben keinen Schatten, damit lange Listen schnell bleiben.
- **Bewegung:** kurzes Einblenden (120 ms). Sind Animationen in Windows ausgeschaltet, gibt es keine.
- **Übersicht:** Die Hardware-Karte ist nur so hoch wie ihr Inhalt.
- **Kontrast:** Bei `win` dunkel lagen Blau und Rot auf getönter Fläche unter 4,5:1. Tönung und Grau sind dort angepasst.
- **Webseite:** 0.4.1 ist in 0.5.0 aufgegangen. Bilder mit neutralen Probedaten neu erzeugt, wegen des Browser-Caches als `*-050.webp`. Die alten Bilder sind weg.

## Geänderte Dateien
src/Stil.xaml, src/Fenster.cs, src/Seiten.cs, src/Unten.cs, tests/Tests.cs, webseite/index.html, webseite/changelog.html, webseite/de/index.html, webseite/de/neuerungen.html, webseite/bilder/

## Tests
- `ausgabe/Tests.exe`: 8090 bestanden, 0 fehlgeschlagen. Neu sind Prüfungen für den Kontrast in allen Stilen und Akzentfarben und für die Bewegung. Keine Prüfung wurde gelockert.
- Bildläufe technik, win, kompakt und ablauf auf Englisch und Deutsch: je 0 fehlgeschlagen. Animationen sind darin aus, damit die Bilder immer gleich sind.
- Englisch jede Seite in jedem Stil angesehen, Deutsch in Stichproben, dazu das kleinste Fenster, Popup, Dialoge und alle Zustände der Bedienelemente.
- Tempo mit 173 Programmen, alt und neu (Median): Seite öffnen 98/98 ms (technik), 100/103 ms (win), 96/102 ms (kompakt). Ein Bild beim Rollen zeichnen 13,8/13,2, 13,2/13,5 und 12,5/13,2 ms.
- `sh pruefen.sh`: Version 0.5.0 steht überall gleich. Startseiten im internen Browser angesehen, Bilder laden breit und schmal.
- Nicht geprüft: Bedienung mit echter Maus und Tastatur, das Einblenden mit bloßem Auge, Windows-Skalierung über 100 %.

## Schritte für Nils
1. App einmal öffnen und in allen drei Stilen durchklicken.
2. Push und Release 0.5.0 freigeben.
3. Beim Release das Datum in `changelog.html` und `de/neuerungen.html` eintragen und die Webseite auf dem Server neu bauen.

## Commits
- 820657e Refresh the look: rounder surfaces and controls in all three styles, tidier overview
- 18ed838 Website: 0.5.0 changelog, download version, and new app pictures

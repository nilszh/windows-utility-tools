# Unten links: Version, Popup und Bestätigung

**Stand:** 25-12-2026 01:27:50

## Thema
Unten links stehen jetzt die Version mit Update-Menü, unten rechts schwebt ein Popup mit den vorgemerkten Änderungen. Die Leiste am unteren Rand ist weg. Vor dem Anwenden gibt es nur noch einen Dialog statt zwei.

## Lösung
- **Version:** „WUT x.y.z“ mit Stand (Aktuell, Update verfügbar, Wird gesucht …, Nicht geprüft). Das Menü bietet Update, Suche und „Ältere Version …“. Einstellungen und Übersicht benutzen dieselben Methoden.
- **Ältere Version:** GitHub-Releases ohne Entwürfe und Vorabversionen, nur mit passender .exe und Prüfsumme, mit Datum. Laden, Prüfen, Austausch und Rückfall laufen über denselben Weg wie das Selbst-Update.
- **Grenze 0.2.0:** v0.1.0 kennt `--nach-update` nicht. Es würde nach dem Wechsel nur „läuft schon“ melden und hätte kein Selbst-Update zurück. Deshalb wird es nicht angeboten (`Aktualisierung.Erste`).
- **Popup:** schwebt unten rechts über der Seite (zuerst saß es links in der Menüspalte, Nils wollte es rechts). Die Liste klappt nach oben auf. Solange es da ist, bekommt die Seite unten so viel Platz dazu, dass sich alles darunter hervorrollen lässt. Kurze Meldungen erscheinen daneben.
- **Bestätigung:** zeigt alles mit Werten und Risiken. Der Haken „Wiederherstellungspunkt erstellen“ ist bei jedem Öffnen gesetzt. Gilt auch für Werkzeuge und Rückgängig. Klappt der Punkt nicht, geht es wie bisher nur nach „Trotzdem fortfahren“ weiter.
- **Tastatur:** Der Fokus geht nach Menü und Dialog zurück. Esc schließt Menü, Dialog und Popup. Eine gehaltene Eingabetaste bestätigt den gerade geöffneten Dialog nicht.
- Projektname und Name der .exe stehen im Programmcode nur in `Aktualisierung.Id` (src/Wartung.cs).

## Geänderte Dateien
src/Unten.cs (neu), src/Fenster.cs, src/Seiten.cs, src/Stil.xaml, src/System.cs, src/Wartung.cs, tests/Tests.cs, README.md

## Tests
- 652 Prüfungen bestanden, dazu die Läufe technik, win und kompakt (hell und dunkel) ohne Fehler
- Releases und Wiederherstellungspunkte sind in den Tests erfunden. Bestätigt werden nur Probe-Posten.
- Nicht geprüft: ein echter Wechsel auf eine ältere Version, ein echter Wiederherstellungspunkt über den neuen Dialog, die Bedienung mit echter Tastatur und Maus

## Schritte für Nils
Push und Version gibst du selbst frei. Danach einmal „Ältere Version …“ und das Update zurück ausprobieren.

## Commits
- 78fed09 Unten links: Version mit Menü, Popup für den Auftrag und eine einzige Bestätigung
- 8beee67 Popup für den Auftrag schwebt jetzt unten rechts

# Skalierung und Barrierefreiheit

**Stand:** 26-12-2026 03:08:55

## Thema
WUT soll sich in der Größe einstellen lassen und ohne Maus, mit hohem Kontrast und mit einem Vorleseprogramm bedienbar sein. Teil von 0.7.0. Dazu ein wackeliger Test: Das Zahnrad mit der Leertaste schlug manchmal fehl.

## Lösung
### Größe
- **Stufen:** 80, 90, 100, 110, 125, 150, 175 und 200 %, Vorgabe 100 %. Sie kommen zur Skalierung von Windows dazu, gelten sofort und bleiben gespeichert, auch portabel.
- **Wege:** Einstellungen, Strg + Plus, Strg + Minus, Strg + 0 und Strg + Mausrad. Eine kurze Meldung nennt die Stufe und den Weg zurück. Strg + 0 geht auch, während eine Nachfrage offen ist.
- **Alles skaliert mit:** Menü, Seiten, Popup, Nachfragen, Kurzinfos und das Kontextmenü der Eingabefelder. Das Kontextmenü ist neu, das von Windows folgt weder Größe noch Farben.
- **Kleine Bildschirme:** Fenstergröße und Mindestgröße richten sich nach dem Bildschirm. Reicht der Platz nicht, rücken Knöpfe unter den Text, der Rest rollt.

### Barrierefreiheit (eigener Abschnitt in den Einstellungen)
- **Hoher Kontrast:** eigene Farben für alle Stile, hell und dunkel. Ist in Windows ein Kontrastdesign an, gelten dessen Farben, auch bei einem Wechsel im laufenden Betrieb.
- **Animationen:** wie Windows oder immer aus. **Fokusrahmen:** normal oder doppelt so dick in der Schriftfarbe.
- **Nie nur Farbe:** Im Menü steht bei Entfernungen ein Minus vor der Anzahl. Gewähltes ist zusätzlich fett oder hat einen Strich, Punkt oder Text.

### Tastatur und Vorleseprogramme
- Tab geht durch Menü, Seite und Auftrag, F6 springt zwischen diesen drei Bereichen. Nachfragen halten den Fokus, Escape bricht ab, danach ist er wieder auf demselben Knopf. Auch beim Neuzeichnen bleibt er dort.
- Alles Bedienbare hat Name, Rolle und Zustand. Überschriften, Bereiche und Nachfragen sind als solche erkennbar. Meldungen, Fortschritt, Ergebnisse und die Zahl der Treffer beim Suchen werden gemeldet.
- **Setup:** Fokus nach jedem Seitenwechsel, Namen, gemeldeter Fortschritt, Kontrastdesign von Windows, Höhe passt auf kleine Bildschirme.

### Zahnrad-Test
- **Ursache:** WPF fragt bei der Leertaste nach der echten Maus und nach Alt. Hält beim Testen gerade jemand eine Maustaste, bleibt der Klick zu Recht aus. Das ergibt sich aus dem Verhalten von WPF, nachgestellt wurde es nicht.
- **Lösung:** Nur ein Versuch ohne gedrückte Maustaste und ohne Alt zählt. Bleibt der Klick dann aus, ist das weiter ein Fehler. Neu geprüft wird auch, dass der Knopf gedrückt aussieht und genau einmal klickt.

### Test „wieder in der Liste“ im Lauf `ablauf`
- **Fehlerbild:** Einmal fehlgeschlagen, als mehrere Läufe gleichzeitig liefen.
- **Wahrscheinliche Ursache:** WUT wartet 5 Sekunden auf die Prüfung der Autostart-Einträge, danach gilt ein Eintrag als nicht prüfbar und nicht mehr als defekt. Mit einer künstlich langsamen Prüfung schlägt genau dieser Test ebenso fehl. Ob es beim ersten Mal dasselbe war, lässt sich nicht mehr belegen.
- **Lösung:** Der Ablauf-Test gibt der Prüfung 60 Sekunden und wartet bis zu 120 Sekunden auf den Zustand. Die Grenze selbst prüft weiter ein eigener Test, die App ist unverändert.

### Gemessener Kontrast
Kleinster Wert für Text je Stil, über alle Akzentfarben und Flächen:

| Stil | hell | dunkel |
|---|---|---|
| technik | – | 5,13 |
| win | 4,73 | 4,62 |
| kompakt | 4,78 | 5,88 |
| hoher Kontrast, alle Stile | 7,20 | 7,67 |

Buchstabensymbole ohne Icon sind etwas dunkler geworden, damit auch dort 4,5:1 gilt. Die Farben von `technik` sind unverändert.

### Eigene Entscheidungen
- `technik` bleibt auch mit hohem Kontrast dunkel.
- Beim Ändern der Größe wächst das Fenster nur, wenn es sonst kleiner als die neue Mindestgröße wäre.
- Gesperrtes ist von den Kontrastwerten ausgenommen, mit hohem Kontrast aber deutlich kräftiger als sonst.
- Kontrastdesigns von Windows bestimmen selbst, wie kräftig sie sind. Dort prüft der Test 4,5:1.
- Das Setup hat keine eigene Größe, es folgt der Skalierung von Windows.
- „Details“ bei Tweaks ist jetzt ein Knopf mit Zustand auf oder zu.

### Grenzen
- Zwischen den vollen Stufen (110 bis 175 %) beginnen Linien genau auf einem Pixel und laufen innen in höchstens einem Pixel aus. Unter 100 % sind sie einen Pixel breit und etwas schwächer.

## Geänderte Dateien
- **Neu:** src/Zugang.cs, tests/ZugangTests.cs
- **Geändert:** src/Fenster.cs, src/Seiten.cs, src/Unten.cs, src/Stil.xaml, setup/SetupFenster.cs, tests/Tests.cs, tests/SetupTests.cs, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- Alle Läufe nacheinander mit niedriger Priorität, weil vier gleichzeitige den PC ausgebremst haben.
- **Schnelle Tests:** 26678 bestanden, 0 fehlgeschlagen (vorher 20330).
- **Bildläufe:** alle 16 ohne Fehler: technik, win, kompakt, ablauf, setup, zugang-technik, zugang-win und zugang-kompakt, je auf Englisch und Deutsch.
- **Neu:** alle Stile bei 80, 100, 150 und 200 % in kleinster und normaler Fenstergröße, Tab-Weg vor und zurück, Namen und Rollen auf allen Seiten und in allen Nachfragen, Fokus, Kontrastwerte, scharfe Rahmen, Setup.
- **Normalbau** 0.7.0 ohne Fehler. `pruefen.sh` der Webseite: Version überall gleich, nur die bekannten Platzhalter offen.

## Nicht geprüft
- Echtes Vorleseprogramm. Geprüft ist der Baum, den Windows dafür bekommt.
- Echter Wechsel von Kontrastdesign, Skalierung oder Animationen in Windows. Das Design ist mit den Farben von Windows 11 nachgestellt, die Meldung ging nur an das Testfenster.
- Fertige .exe mit echter Maus und Tastatur, Wechsel zwischen Bildschirmen mit verschiedener Skalierung.
- Neuerungen-Seiten im Browser.

## Schritte für Nils
1. In der fertigen .exe einmal Strg + Plus, Strg + Mausrad und Strg + 0 ausprobieren.
2. Mit Tab und F6 durch das Fenster gehen, auf Wunsch mit dem Sprachausgabe-Programm von Windows (Strg + Windows + Eingabe).
3. Ein Kontrastdesign in Windows einschalten, während WUT offen ist.
4. Beim Release die App-Bilder der Webseite erneuern.

## Commits
- f11628c Add adjustable size, high contrast, and full keyboard and screen reader support
- b9b9379 Website: size and accessibility in the 0.7.0 changelog

Nur lokal auf `main`, nicht gepusht.

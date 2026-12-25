# Webseite: zwei Sprachen, Galerie, Neuerungen, Symbole

**Stand:** 25-12-2026 11:13:00

## Thema
Die Webseite gab es nur auf Deutsch und mit altem Stand des Programms. Jetzt ist Englisch Standard, Deutsch liegt unter `/de`.

## Lösung
- **Sprachen:** Alle Seiten doppelt, oben ein Knopf zur selben Seite in der anderen Sprache. Er ist ein normaler Link: ohne JavaScript, ohne Cookies, ohne automatische Umleitung.
- **Adressen:** `/changelog` und `/de/neuerungen`, `/legal-notice` und `/de/impressum`, `/privacy` und `/de/datenschutz`. `/impressum` und `/datenschutz` leiten auf die deutschen Seiten um. Die 404-Seite passt zur Sprache.
- **Galerie:** drei Stile nebeneinander, am Handy untereinander mit lesbarem Ausschnitt. Ein Klick vergrößert, Pfeiltasten blättern, Esc schließt. Am Handy und ohne JavaScript öffnet der Link das Bild.
- **Version:** Maßgeblich ist die oberste Version in `changelog.html`. `pruefen.sh` läuft bei jedem Bauen des Images und bricht ab, wenn Download-Knopf oder deutsche Seite etwas anderes nennen.
- **Symbole:** GitHub und Ko-Fi oben, dieselben Zeichen wie in `src/Unten.cs`, mit Namen für Vorleseprogramme.
- **Impressum und Datenschutz:** Platzhalter in beiden Sprachen. Die englische Fassung nennt die deutsche als maßgeblich. Neu ist ein Absatz zum Link auf Ko-Fi.

## Bilder erneuern
- In einer Kopie des Repos mit `build.ps1 -Version 0.4.0 -Test` gebaut, dadurch steht unten links die richtige Version.
- Nur in dieser Kopie geändert: alle Tweaks gelten als aus, alte Werte als nicht gesetzt, der Systemschutz als an. So zeigt kein Bild den Zustand dieses PCs. Für Ausschnitte wurde doppelt so groß gezeichnet.
- Gespeichert als WebP, die großen Bilder je rund 20 KB, der Dialog rund 50 KB.

## Geänderte Dateien
Alles unter `webseite/`. Neu: `de/`, `changelog.html`, `legal-notice.html`, `privacy.html`, `pruefen.sh`, `bilder/en/`, `bilder/de/`. Weg: `impressum.html`, `datenschutz.html`, die alten PNG-Bilder.

## Tests
- Container mit der echten Compose-Datei gestartet (ohne root, schreibgeschützt), nur an 127.0.0.1: 869 Prüfungen bestanden, 0 fehlgeschlagen. Darin: jede Adresse, Umleitungen, 404 je Sprache, Sicherheitsköpfe, CSP, `hreflang`, alle internen Links und Anker.
- `nginx -t` und Healthcheck in Ordnung, im Netz als `wut-web:8080` erreichbar. Mit absichtlich falscher Version bricht das Bauen ab.
- Im internen Browser bei 1280, 375 und 320 Pixeln: kein seitliches Scrollen, Tab-Reihenfolge mit sichtbarem Rahmen, Galerie mit Tastatur, keine Meldung in der Konsole. Ohne JavaScript sind alle Bilder da.
- Alle 14 Bilder angesehen.
- Nicht geprüft: der echte Server mit Domain und SSL, ein echtes Handy, ein echtes Vorleseprogramm, die Links zu GitHub (Repo-Name und 0.4.0 gibt es dort noch nicht). Das Kopieren wurde nur mit ersetzter Zwischenablage geprüft.

## Docker auf diesem PC
Aus der Claude-App heraus gestartet, brach Docker Desktop mit einem Fehler zu `docker-secrets-engine\engine.sock` ab. Über ein normales Terminal startete es ohne Änderung. „Reset to factory defaults“ im Fehlerfenster ist nicht nötig.

## Schritte für Nils
1. Platzhalter in Impressum und Datenschutz in beiden Sprachen ausfüllen und die Texte prüfen. Das Repository ist öffentlich.
2. Beim Release von 0.4.0 das Datum in `changelog.html` und `de/neuerungen.html` eintragen. Alle Schritte stehen in `webseite/README.md`.
3. Push freigeben, danach die Seite auf dem Server bauen.

## Commits
- 2bb6fbf Website: add English and German pages, style gallery, changelog, and icons

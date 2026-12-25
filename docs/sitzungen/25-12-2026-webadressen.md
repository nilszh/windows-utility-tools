# Webadressen ohne Dateinamen

**Stand:** 25-12-2026 01:12:20

- **Thema:** In den Adressen der Webseite standen Dateinamen wie `index.html` und `impressum.html`.
- **Ursache:** nginx lieferte nur die Dateien unter ihrem Namen aus, und die Links zeigten darauf. `/bilder/` antwortete mit 403 und verriet so, dass es den Ordner gibt.
- **Lösung:**
  - `/impressum` und `/datenschutz` liefern die Seiten. Die alten Adressen und die mit Schrägstrich am Ende leiten mit 301 dorthin, `/index.html` auf `/`. Ein Suchteil bleibt erhalten, die Umleitungen sind relativ.
  - Alle anderen HTML-Dateien ergeben 404, auch `/404.html` und `/50x.html` aus dem Basisimage. Ordner ergeben ebenfalls 404.
  - Neue Seiten brauchen einen eigenen Eintrag in `nginx.conf`, sonst sind sie nicht erreichbar.
- **Geänderte Dateien:** `webseite/nginx.conf`, Links in `index.html`, `impressum.html`, `datenschutz.html` und `404.html`. Die README stimmt weiterhin.
- **Tests:** In Docker mit den Einschränkungen aus der Compose-Datei: `nginx -t` und Healthcheck in Ordnung, 36 Adressen mit curl geprüft. Alle sechs Sicherheits-Header kommen auch bei 301 und 404, gzip, Caching und ETag gehen. Konfigurationsdateien ergeben 404. Im internen Browser führen die Links zu den kurzen Adressen, in der Konsole stand nur der absichtliche 404-Aufruf von `/bilder/`.
- **Nicht geprüft:** der echte Server mit Nginx Proxy Manager und https
- **Schritte für Nils:** Push freigeben. Läuft die Seite schon auf dem Server, dort nach `webseite/README.md` aktualisieren.
- **Commit:** bbd9519 Website: serve pages without file names in the URL

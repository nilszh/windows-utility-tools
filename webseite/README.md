# Webseite wut.nilszh.de

Statische Seite in einem nginx-Container ohne root. Sie veröffentlicht keine Ports, davor sitzt der vorhandene Nginx Proxy Manager (NPM).

## Seiten

| Englisch (Standard) | Deutsch | Dateien |
|---|---|---|
| `/` | `/de` | `index.html`, `de/index.html` |
| `/changelog` | `/de/neuerungen` | `changelog.html`, `de/neuerungen.html` |
| `/legal-notice` | `/de/impressum` | `legal-notice.html`, `de/impressum.html` |
| `/privacy` | `/de/datenschutz` | `privacy.html`, `de/datenschutz.html` |

- Jede Änderung in beiden Sprachen machen. Kopf und Fuß stehen in jeder Datei.
- Eine neue Seite braucht einen Eintrag in `nginx.conf`, sonst ergibt sie 404, dazu den Link zur anderen Sprache und die `hreflang`-Zeilen.
- Bilder liegen unter `bilder/en` und `bilder/de` und bleiben eine Woche im Browser. Ein geändertes Bild deshalb unter neuem Namen ablegen.

## Bei einem Release

Erst das Release auf GitHub veröffentlichen, dann die Webseite:

1. **Neuerungen:** in `changelog.html` und `de/neuerungen.html` oben den Abschnitt der neuen Version anlegen. Beim Datum den Platzhalter samt `<mark>` ersetzen, z. B. `<time datetime="2026-12-31">31-12-2026</time>`.
2. **Download-Knopf:** dieselbe Version in `index.html` und `de/index.html` bei `<span class="version">` eintragen.
3. **Bauen:** wie unter „Aktualisieren“. Maßgeblich ist die oberste Version in `changelog.html`. Steht irgendwo eine andere, bricht das Bauen mit einem Hinweis ab und die alte Seite läuft weiter. Nur prüfen geht mit `sh pruefen.sh`.

Der Download-Link zeigt immer auf das neueste Release, auch wenn die Nummer am Knopf noch alt ist. Offene Platzhalter nennt die Prüfung nur als Hinweis (sichtbar mit `docker compose build --progress=plain`).

## Vor der Veröffentlichung

In `legal-notice.html`, `privacy.html`, `de/impressum.html` und `de/datenschutz.html` alle `[PLATZHALTER: …]` und `[PLACEHOLDER: …]` ersetzen, den Text prüfen und den Hinweis „Entwurf“ bzw. „Draft“ entfernen. Das Repository ist öffentlich: Wer die Angaben nicht auf GitHub haben will, trägt sie nur auf dem Server ein und committet sie nicht.

## Einrichten

1. **DNS:** Für `wut.nilszh.de` einen A-Eintrag auf die IPv4-Adresse des Servers anlegen, bei IPv6 zusätzlich einen AAAA-Eintrag.
2. **Stack starten:** Das Netz `nginx-proxy-manager` muss schon existieren.

   ```sh
   git clone https://github.com/nilszh/win-utility-tools.git
   cd win-utility-tools/webseite
   docker compose up -d --build
   docker compose ps   # nach kurzer Zeit „healthy“
   ```

3. **Proxy Host in NPM anlegen:**
   - Domain Names: `wut.nilszh.de`
   - Scheme: `http`, Forward Hostname: `wut-web`, Forward Port: `8080`
   - SSL: neues Zertifikat über Let's Encrypt, dazu *Force SSL*, *HTTP/2* und *HSTS* einschalten

## Aktualisieren

```sh
cd win-utility-tools/webseite
git pull
docker compose up -d --build
```

Neue nginx-Version: das Tag in der ersten Zeile vom `Dockerfile` ändern, dann ebenso bauen.

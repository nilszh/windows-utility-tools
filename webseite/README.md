# Webseite wut.nilszh.de

Statische Seite in einem nginx-Container ohne root. Sie veröffentlicht keine Ports, davor sitzt der vorhandene Nginx Proxy Manager (NPM).

## Vor der Veröffentlichung

In `impressum.html` und `datenschutz.html` alle `[PLATZHALTER: …]` ersetzen, den Text prüfen und den Hinweis „Entwurf“ entfernen. Das Repository ist öffentlich: Wer die Angaben nicht auf GitHub haben will, trägt sie nur auf dem Server ein und committet sie nicht.

## Einrichten

1. **DNS:** Für `wut.nilszh.de` einen A-Eintrag auf die IPv4-Adresse des Servers anlegen, bei IPv6 zusätzlich einen AAAA-Eintrag.
2. **Stack starten:** Das Netz `nginx-proxy-manager` muss schon existieren.

   ```sh
   git clone https://github.com/nilszh/windows-utility-tools.git
   cd windows-utility-tools/webseite
   docker compose up -d --build
   docker compose ps   # nach kurzer Zeit „healthy“
   ```

3. **Proxy Host in NPM anlegen:**
   - Domain Names: `wut.nilszh.de`
   - Scheme: `http`, Forward Hostname: `wut-web`, Forward Port: `8080`
   - SSL: neues Zertifikat über Let's Encrypt, dazu *Force SSL*, *HTTP/2* und *HSTS* einschalten

## Aktualisieren

```sh
cd windows-utility-tools/webseite
git pull
docker compose up -d --build
```

Neue nginx-Version: das Tag in der ersten Zeile vom `Dockerfile` ändern, dann ebenso bauen.

# Direkte Installation statt Webseite (0.6.0)

**Stand:** 25-12-2026 23:03:14

## Thema
Fünf Programme verwiesen nur auf eine Webseite: TeamSpeak 6, mpv, NVIDIA App, AMD Software und Roblox. Sie lassen sich jetzt wie alle anderen vormerken und installieren. Die NVIDIA Systemsteuerung ist neu.

## Lösung
- **TeamSpeak 6:** Store-ID `XPDCJ80KGNRVSS`. WUT erkannte bisher nur Store-IDs mit 12 Zeichen, diese hat 14. Ohne die Korrektur in `Winget.Quelle` hätte WUT in der falschen Quelle gesucht.
- **mpv:** WinGet-Paket `shinchiro.mpv`, die Beschreibung nennt es inoffiziell.
- **NVIDIA Systemsteuerung:** Store-ID `9NF8H0H7WMLT`, Paket `NVIDIACorp.NVIDIAControlPanel`, Icon aus dem Store. In der Liste heißt sie in beiden Sprachen „NVIDIA Control Panel“, der deutsche Name steht in der Beschreibung.
- **NVIDIA App, AMD Software, Roblox:** neue Kennung `direkt:name`. Adresse, Version, Prüfsumme, erlaubte Server und Firma stehen in `daten/direkt.json`. Die Kennung bleibt bei neuen Versionen gleich, Exporte bleiben also gültig.
- **Prüfung vor dem Start:** nur https und nur die erlaubten Server, auch bei jeder Weiterleitung, bevor WUT sie aufruft. Dann die feste SHA256 (NVIDIA, AMD), die Signatur über WinVerifyTrust samt Sperrprüfung und der genaue Firmenname aus dem geprüften Zertifikat. Die Datei bleibt gesperrt, bis der Installer fertig ist. Stimmt etwas nicht, startet nichts und die Datei ist weg.
- **Start:** sichtbar und ohne Schalter, über denselben Code wie bei den GitHub-Programmen.
- **Rückfall:** klare Meldung mit Knopf „Offizielle Webseite“. Derselbe Knopf steht in den Details vor dem Anwenden.
- **„Installiert“:** Für TeamSpeak 3 und 6, NVIDIA App, AMD Software und Roblox zählt nur der Deinstallationseintrag (Name, Hersteller, bei TeamSpeak 6 auch die Version). WinGet ordnet TeamSpeak 6 je nach Quelle verschieden zu.
- **Alte Exporte:** Die früheren Webadressen werden den neuen Kennungen zugeordnet.

### Eigene Entscheidungen
- Bei AMD steht „spätere Updates gibt es im Programm“, nicht „aktualisiert sich selbst“. Laut AMD ist das automatische Aktualisieren eine Option.
- „noch Beta“ bei TeamSpeak 6 ist weg, der Store nennt Version 6.0.0.
- Bei installierten Programmen zeigt die Liste keine Version, weil auf dem PC eine andere sein kann.
- Die Codes 3010 und 1641 (Neustart nötig) gelten als Erfolg, auch bei den GitHub-Programmen.
- Ist die Sperrprüfung der Signatur nicht möglich, etwa durch eine Firewall, startet nichts.
- Der Code für reine Webseiten-Einträge ist entfernt, es gibt keine mehr.
- Die Datenschutzseite ist unverändert, sie behandelt nur die Webseite. Der Hinweis auf die Verbindungen zu NVIDIA, AMD und Roblox steht in den READMEs und auf der Startseite.

## Dateien
daten/direkt.json (neu), src/Direkt.cs (neu), daten/programme.json, daten/icons.json, src/System.cs, src/Seiten.cs, src/Fenster.cs, tests/Tests.cs, README.md, README.de.md, webseite/index.html, webseite/de/index.html, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- 9554 Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe ohne Fehler. Danach änderte sich nur eine Bildaufnahme im Lauf `ablauf`, der in beiden Sprachen noch einmal lief.
- Neu: falscher Server, Weiterleitung auf fremde Server, fehlende, beschädigte und fremde Signatur, falsche Prüfsumme, 403, 404, 410, 500, Hilfeseite statt Datei, Referer nur bei AMD, kein Netz, Erkennung, alte Exporte, Verlauf, Knopf zur Webseite. Alles mit Attrappen.
- Angepasst: Die Prüfung „Fokus bleibt“ nutzte den Website-Knopf der NVIDIA App. Den gibt es nicht mehr, jetzt nimmt sie „Exportieren“.
- Einmal echt geladen und geprüft, nicht gestartet, danach gelöscht: NVIDIA App (184787896 Bytes), AMD Software (48353808 Bytes), Roblox (13890000 Bytes). Ohne Referer leitet AMD um, und WUT lehnt ab.
- Bilder der Seite „Programme“ angesehen. Build mit 0.6.0 und `webseite/pruefen.sh` laufen durch.

## Nicht geprüft
- Kein Installer wurde gestartet. Offen ist deshalb, welchen Code die drei am Ende melden und ob sie sich beenden, bevor alles installiert ist. Dann stünde zu früh „erledigt“ da.
- WUT läuft mit Administratorrechten, der Roblox-Installer damit auch.
- Installation von TeamSpeak 6, mpv und NVIDIA Systemsteuerung aus WUT heraus.
- Der Deinstallationseintrag von Roblox. Angenommen ist „Roblox Player“ von Roblox Corporation. Die Namen von NVIDIA App, AMD Software und TeamSpeak 6 stimmen mit diesem PC überein.

## Schritte für Nils
1. Roblox, NVIDIA App und AMD Software je einmal auf einem Test-PC über WUT installieren und danach auf „Installiert“ achten.
2. Vor jedem Release die festen Versionen prüfen, siehe unten.

## Feste Versionen aktualisieren
Betrifft nur NVIDIA App und AMD Software. Roblox liefert immer die neueste Version.

1. Auf der offiziellen Webseite den Download starten und die Adresse der .exe kopieren. Der Server muss in `hosts` stehen (`us.download.nvidia.com`, `drivers.amd.com`).
2. Signatur und Prüfsumme der geladenen Datei ansehen. Der Status muss `Valid` sein und die Firma stimmen:
   ```powershell
   Get-AuthenticodeSignature .\datei.exe | Format-List Status, SignerCertificate
   (Get-FileHash .\datei.exe).Hash.ToLower()
   ```
3. In `daten/direkt.json` `version`, `url` und `sha256` zusammen ändern.
4. Die Tests nennen die Versionen auch: in `tests/Tests.cs` nach `11.0.9.603` und `26.12.1` suchen und ersetzen.
5. `build.ps1 -Test`, dann `ausgabe\Tests.exe`. Eine neue Version zählt als Mini-Änderung (dritte Stelle).

Bleibt eine alte Version eingetragen, lädt WUT sie weiter, solange der Hersteller sie anbietet. Danach erscheint die Meldung mit dem Knopf zur Webseite.

## Commits
- 1734447 Install every listed program directly: NVIDIA App, AMD Software, and Roblox from the manufacturer with signature checks, TeamSpeak 6 and mpv through WinGet, plus NVIDIA Control Panel
- b0b83da Website: direct installs in the 0.6.0 changelog and in the notes on network access

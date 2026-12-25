# Programmliste erweitert

**Stand:** 25-12-2026 01:03:11

- **Thema:** Neu sind Opera, Tor Browser und TeamSpeak 6. TeamSpeak 3 bleibt. Steam Achievement Manager und Display Driver Uninstaller (DDU) stehen jetzt unter „Werkzeuge“.
- **Kennungen:** Mit `winget show` bestätigt: `Opera.Opera` 142.0.6098.63, `TorProject.TorBrowser` 16.0.4. TeamSpeak 6 ist ein Website-Eintrag: `https://teamspeak.com/de/downloads/`
- **Icons:** opera.com, torproject.org, teamspeak.com über den Google-Icon-Dienst, alle geladen und angesehen. Opera ist ein volles rotes O, Opera GX nur ein Umriss. TeamSpeak 3 und 6 haben dasselbe Zeichen.
- **Problem:** TeamSpeak 6 gibt es bei WinGet (`TeamSpeakSystems.TeamSpeakClient.Beta.6`, 6.0.0-beta4.1). Die Download-Adresse im Paket antwortete aber zweimal mit 404 (nur Kopfabfrage). Danach sperrte der Server weitere Abfragen (429), eine Gegenprobe war nicht möglich. Die Website bietet schon beta5.3 an.
- **Lösung:** Website-Eintrag statt WinGet. WUT öffnet die offizielle Downloadseite.
- **Geänderte Dateien:** daten/programme.json, daten/icons.json
- **Tests:** JSON gültig, Build mit `-Test` in Ordnung, 516 Prüfungen bestanden (mit den noch nicht committeten Änderungen einer anderen Sitzung in `src/`)
- **Nicht geprüft:** Installation von Opera und Tor Browser, Anzeige und Website-Knopf im laufenden Programm
- **Schritte für Nils:** Freigabe zum Pushen
- **Commits (nicht gepusht):** 501513e Programs: add Opera, Tor Browser and TeamSpeak 6, move two entries to Tools; dd794b0 Programs: list TeamSpeak 6 as a website entry

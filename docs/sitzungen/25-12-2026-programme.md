# Programmliste erweitert

**Stand:** 25-12-2026 01:01:33

- **Thema:** Neu sind Opera, Tor Browser und TeamSpeak 6. TeamSpeak 3 bleibt. Steam Achievement Manager und Display Driver Uninstaller (DDU) stehen jetzt unter „Werkzeuge“.
- **Kennungen (mit `winget show` bestätigt):** `Opera.Opera` 142.0.6098.63, `TorProject.TorBrowser` 16.0.4, `TeamSpeakSystems.TeamSpeakClient.Beta.6` 6.0.0-beta4.1
- **Icons:** opera.com, torproject.org, teamspeak.com über den Google-Icon-Dienst, alle geladen und angesehen. Opera ist ein volles rotes O, Opera GX nur ein Umriss. TeamSpeak 3 und 6 haben dasselbe Zeichen.
- **Problem (offen):** Die Download-Adresse von TeamSpeak 6 im WinGet-Paket antwortete zweimal mit 404 (nur Kopfabfrage). Danach sperrte der Server weitere Abfragen (429), eine Gegenprobe war nicht möglich. Die Website bietet schon beta5.3 an. Die Installation über WinGet schlägt also vermutlich fehl.
- **Mögliche Lösung:** Als Kennung `https://teamspeak.com/de/downloads/` eintragen, in daten/programme.json und daten/icons.json. Dann öffnet WUT die Website.
- **Geänderte Dateien:** daten/programme.json, daten/icons.json
- **Tests:** Build mit `-Test` in Ordnung, 516 Prüfungen bestanden
- **Nicht geprüft:** Installation der drei Programme, Anzeige im laufenden Programm
- **Schritte für Nils:** Entscheiden, ob TeamSpeak 6 über WinGet oder als Website-Eintrag kommt. Danach Freigabe zum Pushen.
- **Commit:** bb71b87 Programme: Opera, Tor Browser und TeamSpeak 6, zwei Einträge bei Werkzeuge (nicht gepusht)

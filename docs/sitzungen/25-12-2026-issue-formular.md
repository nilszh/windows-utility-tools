# Issue-Formulare für Anfragen

**Stand:** 25-12-2026 21:44:28

## Thema
Auf GitHub soll man unter „Issues“ über ein Formular neue Programme und andere Funktionen anfragen können.

## Lösung
- **Program request:** Name, offizielle Webseite, Kategorie, Begründung und ein Häkchen gegen doppelte Anfragen sind Pflicht. WinGet-ID, Store-ID oder GitHub-Projekt ist freiwillig, mit Hinweis auf `winget search <name>`.
- **Feature request:** Art, Beschreibung und Nutzen sind Pflicht, Quelle oder Registry-Pfad ist freiwillig.
- Beide Formulare sind auf Englisch. Am Anfang steht, dass Anfragen auch auf Deutsch willkommen sind und keine privaten Daten hineingehören.
- Beide setzen nur das Label `enhancement`, das es im Repo schon gibt.
- Leere Issues bleiben erlaubt, damit man Fehler weiter frei melden kann.
- Die Kategorien stehen fest im Formular. Kommt in `daten/programme.json` eine dazu, muss sie dort nachgetragen werden.

## Geänderte Dateien
.github/ISSUE_TEMPLATE/program-request.yml, .github/ISSUE_TEMPLATE/feature-request.yml, .github/ISSUE_TEMPLATE/config.yml

## Prüfung
- YAML mit dem Parser von `docker compose config` eingelesen, alle drei Dateien gültig.
- Mit einem eigenen Skript (nicht im Repo) gegen die GitHub-Dokumentation geprüft: Pflichtangaben, Feldtypen, erlaubte Schlüssel, eindeutige `id`s und Beschriftungen, Auswahllisten.
- Gegenprobe: sechs absichtlich kaputte Formulare und ungültiges YAML wurden erkannt.
- Die Kategorien stimmen mit `daten/programme.json` und `daten/gruppen.json` überein.
- Nicht geprüft: die Anzeige auf GitHub. Sie ist erst nach dem Push zu sehen.

## Schritte für Nils
1. Nach dem Push auf GitHub „Issues“ und „New issue“ öffnen. Dort sollten beide Formulare und der Eintrag für ein leeres Issue stehen.
2. Beide Formulare einmal öffnen. Einen Fehler im Formular zeigt GitHub auch in der Dateiansicht unter `.github/ISSUE_TEMPLATE` an.

## Commits
- `f8ecaff` Add issue forms for program and feature requests

Noch nicht gepusht.

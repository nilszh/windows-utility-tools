# Programme: Installiertes am Ende

**Stand:** 25-12-2026 01:40:35

## Thema
Auf der Seite „Programme“ standen installierte Programme ausgegraut mitten zwischen den anderen. Nils möchte sie immer zum Schluss sehen.

## Ursache
Die Liste wurde nur von A bis Z sortiert, ohne den Installationsstand zu beachten.

## Lösung
- Je Kategorie zuerst nicht installierte von A bis Z, danach installierte von A bis Z. In „Launcher & Spiele“ gilt das getrennt über und unter dem Strich. Auch bei der Suche.
- Umsortiert wird erst, wenn WinGet-Liste und Windows-Apps geladen sind (oder das Laden gescheitert ist). Bis dahin gilt A bis Z.
- Programme mit Website-Knopf zählen als nicht installiert.
- Neu ist `Erneuere`: Nach dem Laden bleiben Fokus und Bildlaufposition erhalten. Das gilt für alle Seiten mit Suchfeld.
- Nur die Anzeige ist anders. Auftrag, Profile, Import, Export und TailRemote mit Tailscale sind unverändert.

## Geänderte Dateien
src/Seiten.cs, tests/Tests.cs

## Tests
- Kernlauf sowie technik, win und kompakt ohne Fehler
- Neu: Reihenfolge mit erfundenem Installationsstand (normal, „Launcher & Spiele“, Suche, vor und nach dem Laden), dazu Auswahl, Suchtext, Fokus, Bildlauf und eingeklappte Kategorien
- Nicht geprüft: die echte .exe und die Bedienung mit echter Maus und Tastatur

## Schritte für Nils
Push und Version gibst du selbst frei.

## Commits
- d12fcfd Programs: list installed programs last in each category

# Update von Opera GX schlug fehl

**Stand:** 26-12-2026 06:46:29

- **Problem:** Beim Test von 0.7.0 bot WUT ein Update für Opera GX an. Beim Anwenden kam „No installed package found matching input criteria. (Code 0x8A150014)“.
- **Ursache:** WinGet ordnet Opera GX nur über den Namen zu, in dem die Version steht. In der Liste steht es deshalb, unter der Paket-Kennung `Opera.OperaGX` findet WinGet es aber nicht wieder. Auf dem Test-PC war von allen angebotenen Updates nur Opera GX betroffen.
- **Lösung:** Meldet WinGet genau diesen Fehler, nimmt WUT den Uninstall-Eintrag des Programms. Bedingung: Der Eintrag ist eindeutig, und WinGet ordnet ihn demselben Paket zu. Sonst bleibt es beim Fehler.
- **Geänderte Dateien:** src/System.cs, src/Seiten.cs, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html
- **Tests:** 40405 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Bildläufe technik, technik-de, win-de und ablauf ohne Fehler. Mit dem echten WinGet nur gelesen: Über den Eintrag wird Opera GX samt neuer Version gefunden.
- **Nicht geprüft:** das echte Update von Opera GX
- **Schritte für Nils:** Update von Opera GX mit dem neuen Bau noch einmal anwenden.
- **Commit:** Program updates: find programs by their own entry when WinGet loses the package ID

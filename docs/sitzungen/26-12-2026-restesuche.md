# Restesuche nach dem Deinstallieren

**Stand:** 26-12-2026 22:46:39

- **Thema:** WUT hat Programme bisher nur deinstalliert. Was der Deinstallierer liegen ließ, blieb auf dem PC.
- **Anlass:** Geplant für 0.9.0. Noch nicht veröffentlicht, die Versionsnummer ist unverändert.
- **Lösung:** Im Dialog vor dem Deinstallieren steht jetzt der Haken „Danach nach Resten suchen“ (vorausgewählt, nicht bei Store-Apps).
  - **Merken:** Vor dem Deinstallieren merkt sich WUT Name, Hersteller, Ordner und Programmdateien aus dem Uninstall-Eintrag. Danach ist der Eintrag weg.
  - **Suchen:** erst, wenn der Eintrag wirklich weg ist und abgekoppelte Deinstallierer fertig sind. Gesucht wird in Programm- und Datenordnern, Startmenü, Desktop, Software-Schlüsseln, App Paths, Autostart, Diensten, geplanten Aufgaben und Firewall-Regeln. Die Suche liest nur, läuft im Hintergrund und lässt sich abbrechen.
  - **Auswählen:** Vorausgewählt ist nur, was sicher zum Programm gehört. Bei Ordnern mit Einstellungen oder Spielständen steht ein Hinweis dabei.
  - **Löschen:** nur mit einem frischen Wiederherstellungspunkt. Klappt der nicht, wird nichts gelöscht, ein „Trotzdem fortfahren“ gibt es nicht. Danach läuft die Suche noch einmal, und nur was sie wieder findet, wird gelöscht.
  - **Zurückholen:** Ordner und Verknüpfungen kommen in den Papierkorb, nie endgültig weg. Registry-Schlüssel, Dienste, Aufgaben und Firewall-Regeln werden vorher gesichert und lassen sich über den Verlauf zurückholen, Dienste und Regeln wirken nach einem Neustart. Was sich nicht sichern lässt, wird nur angezeigt.
  - **Abgebrochenes Löschen:** Bricht das Löschen eines Schlüssels mittendrin ab, schreibt WUT ihn sofort zurück. Die Sicherung verschwindet nur, wenn danach nachweislich alles wieder gleich ist. Sonst bleibt sie und steht im Verlauf. Das Zurückholen ergänzt dann nur, was fehlt, und überschreibt nichts.
  - **Sicherheit:** Eine Sperrliste schützt Windows, Microsoft und Sammelordner. Kurze oder allgemeine Namen (auch `D:\Tools` mit einer `tools.exe`), Ordner gemeinsamer Hersteller und alles, was ein noch installiertes Programm nutzt, gelten nie als sicher. Verknüpfte Ordner (Junctions) und verlinkte Schlüssel werden abgelehnt. Uninstall-Einträge, die nur der Benutzer schreiben kann, führen nie zu geschützten Orten.
- **Geänderte Dateien:** src/Reste.cs (neu), src/ResteSeite.cs (neu), src/Autostart.cs, src/Fenster.cs, src/Kern.cs, src/Seiten.cs, src/System.cs, tests/ResteTests.cs (neu), tests/Tests.cs, README.md, README.de.md
- **Tests:** Gebaut ohne Warnung. Voller Kerntest einmal mit dem endgültigen Code: 38442 bestanden, 0 fehlgeschlagen (142 Sekunden). Schneller Lauf: 8180 bestanden, 0 fehlgeschlagen.
  - Neu geprüft: Namen, Sperrliste, Treffer, Nachbarprogramme, Junctions, Sicherung und Rücklesen, Löschen und Zurückholen von Probe-Schlüsseln, mittendrin abgebrochenes Löschen mit und ohne geglücktes Zurückschreiben, Sammelordner mit allgemeinem Namen, Papierkorb mit eigenem Probe-Ordner, Aufgaben (nur Prüfung durch Windows, nichts angelegt), Auswahlfenster unsichtbar. Schneller Lauf dafür: `ausgabe\Tests.exe reste`.
  - Nur lesend an echten Orten: je Programm im Mittel 107 ms, höchstens 347 ms.
- **Nicht geprüft:**
  - Eine echte Deinstallation mit anschließender Suche und ein echter Wiederherstellungspunkt.
  - Der Lauf mit Adminrechten.
  - Echtes Löschen und Zurückholen von Diensten, Firewall-Regeln und Aufgaben, auch die Wirkung nach einem Neustart.
  - Ein ausgeschalteter oder voller Papierkorb, nur nachgestellt.
  - Aussehen, Tastatur und Skalierung des Fensters. Keine Bildtests, wie gewünscht.
- **Bekannte Grenzen:**
  - Nicht gesucht wird bei Store-Apps, in Ordnern anderer Programme (z. B. Spiele in Steam) und in anderen Windows-Konten.
  - Ordner und Schlüssel mit Namen von Microsoft oder Windows werden nie angeboten.
  - Ist noch ein Programm mit gleichem Namen installiert, entfällt die Suche.
  - Nur angezeigt werden Treiber, Dienste mit eigenem Konto und Aufgaben mit gespeicherter Anmeldung. In der portablen Fassung gilt das für alle Dienste, Regeln und Aufgaben.
  - Schlüssel über 2 MB werden nicht gelöscht.
- **Schritte für Nils (nur in der VM):**
  1. Ein Programm mit Resten deinstallieren, Haken gesetzt lassen, die Vorauswahl ansehen und löschen.
  2. Prüfen, ob der Wiederherstellungspunkt da ist, die Ordner im Papierkorb liegen und der Rest im Verlauf steht.
  3. Einen Dienst, eine Firewall-Regel und eine Aufgabe über den Verlauf zurückholen, neu starten und nachsehen.
  4. Computerschutz ausschalten und noch einmal versuchen. Es darf nichts gelöscht werden.
  5. Eine Suche abbrechen, das Fenster nur mit der Tastatur bedienen und bei 150 % Skalierung ansehen.
- **Commits:** (lokal, nicht gepusht)
  - Uninstall: look for leftovers afterwards and delete them safely
  - Session log: leftovers after uninstalling

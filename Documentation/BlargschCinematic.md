# Blargsch – Essenzraub

Stand: 03.12.2026, zweite Fassung. F0007 „Spade Novice Blargsch“ ist die P1-Startfigur der aktuellen SampleScene. Seine Fähigkeit ist `Assets/ScriptableObjects/Figure - SpecialMoves/SM0007.asset`.

## Choreografie

Die bestehende gold-/jadefarbene Essenzraub-Animation bleibt erhalten. Das gemeinsame Intro richtet Kamera und Licht auf die tatsächliche Miniatur. Ein kurzer bewegter Titel und ein offener Lichtbogen ersetzen das Porträt und den Banner. Danach wirft Blargsch Energiehaken aus, zieht die Essenz in drei rhythmischen Zügen ein, holt mit einer größeren Spirale aus und verdichtet den Kern zum Treffer. Zwei versetzte Druckwellen und auseinanderlaufende Funken begleiten die Rückkehr zur Ruhepose.

| Phase | Dauer | Ende ab Aktivierung |
|---|---:|---:|
| Gemeinsames Feld-Intro | 0,85 s | 0,85 s |
| Ausholen | 0,26 s | 1,11 s |
| Energiehaken | 0,28 s | 1,39 s |
| Drei Energiezüge | 1,20 s | 2,59 s |
| Spiralbewegung | 0,60 s | 3,19 s |
| Verdichten und vorschnellen | 0,18 s | 3,37 s |
| Lokaler Kontakthalt | 0,06 s | 3,43 s |
| Rückkehr, Druckwellen und Nachglühen | 1,10 s | 4,53 s |

Die Sollzeit bei normaler Abspielgeschwindigkeit beträgt **4,53 Sekunden inklusive Intro**. Framegrenzen können den tatsächlichen Abschluss leicht verschieben. Der Regelaufruf liegt beim Haupttreffer, nominal bei 3,37 Sekunden. Es gibt keinen Eingriff in die globale Spielzeit.

## Gemeinsames Intro

`FigureCinematicStage` besitzt für den gesamten Ablauf Kamera, temporäres lokales Licht, Intro-Sound und die Bildschirmatmosphäre. `FigureCinematicFrame` zeichnet eine auf die Figur ausgerichtete weiche Abdunklung, bewegte Farbverläufe am Rand und kurze Lichtimpulse. Keine Porträtgrafik, kein starrer Banner, kein neuer Raycaster und keine Änderung gemeinsam genutzter Postprocessing-Volumes.

Blargschs `EssenceHeistMotion` übernimmt dieselbe Instanz nach dem Intro und steuert Druck, Lichtimpulse und Ausblendung. Dadurch gibt es am Übergang keinen Kamerarücksprung oder neu gestarteten Overlay-Fade. Nach der letzten Nachwirkung wird direkt wiederhergestellt, ohne zusätzliche Outro-Wartezeit.

Für andere Figuren verwenden Custom- und Modular-Moves dieselbe Komponente. Einstellbar unter **Figure Intro**: Dauer, Start während/nach Intro, Kamerastärke, Randabdunklung, Randfarbe, lokales Licht, Titel, Ausblenddauer und Sound. **Skip When Linked**, **Reduced** und **Off** bleiben erhalten. Ohne reale Quellfigur entfällt das Feld-Intro; es wird kein Ersatzporträt gezeigt. Bestehende gespeicherte Intro-Dauern bleiben erhalten. Neue Einstellungen verwenden 0,85 Sekunden als Standard.

Die allgemeine Atmosphäre bleibt bis zum Ende der zum Move gehörenden Figuren-/Partikel-/modularen Präsentation aktiv. Ein kurzer Move mit **During Intro** kann seine Regeln früher ausführen; sein Intro wird trotzdem vollständig zu Ende geführt. Nur eine Stage besitzt gleichzeitig die Kamera.

## Individuelle Animation und Spielregeln

- `EssenceHeistProfile`: Phasen inklusive neuer `weave`-Phase, Figurenbewegung, Palette, Helligkeit, Effektgröße, Funkenzahl und Sounds.
- `EssenceHeistMotion`: tatsächlicher `MeshAnchor`, synchronisierte Schildteile, drei Zugimpulse, Ausholen, Treffer und Rückstellung. Ohne Stage bleibt die begrenzte Profilkamera als Rückfallpfad verfügbar.
- `EssenceHeistInk`: ein begrenztes prozedurales Canvas-Mesh mit gebogenen Filamenten, Kern, Spiralbögen, Funken und drei Druckfronten. Keine Texturen oder Partikelobjekte pro Frame.
- `SpecialMoveRunner`: bindet zuerst das gemeinsame Intro an, startet dann die individuelle Animation und führt die bestehenden Regeln am Haupttreffer aus.
- Die vorhandene Damage-Präsentationsschnittstelle übernimmt den abgestimmten Figurenrückstoß. Die neue interne `LoadToFigure`-Überladung unterdrückt ausschließlich beim Essenzraub die allgemeinen Mana-Partikel und deren Standardton. Zahlen, Manaänderung und Ereignisse bleiben identisch; der bisherige öffentliche Zweiparameter-Aufruf verhält sich unverändert.

Kosten bleiben **11 Figuren-Mana**. Die ursprüngliche Stats-Liste, Animationsreferenzen und Botbedingungen bleiben erhalten. **Bestehende Regelabweichung:** Heart verliert zweimal 10 Mana, Spade und Club einmal 10 Mana; alle drei Farben erhalten 5 Schaden über die bestehende Schadensberechnung. Trotz Beschreibung werden keine zwei Karten gezogen. Diese Abweichung wurde nicht geändert. Todessequenzen und Schadensregeln bleiben beim bestehenden System.

Kamera, Modellposition/-rotation/-skalierung und Schildteile werden bei Abschluss und Abbruch wiederhergestellt. Temporäre VFX, Licht und eigene Sounds werden entfernt. Der Figurenlock wird freigegeben; bereits bezahlte Kosten werden bei Abbruch nicht zurückerstattet.

## Bedienung, Sicherung und Vorschau

- **Profil:** `Tools → Oathwood → Blargsch → Select Cinematic Profile`.
- **Gameplay-Prüfung:** `Tools → Oathwood → Blargsch → Run Play Mode Checks`, außerhalb des Play Mode in der SampleScene. Das Werkzeug erstellt eine temporäre Testaufstellung, zeichnet sie auf und beendet Play Mode. Ergebnisse unter `Documentation/BlargschQA_v2`.
- **Alter Custom-Ablauf:** `Essence Heist` im SM0007-Asset leeren. Seine alten Animationsschritte bleiben gespeichert. Das gemeinsame Intro lässt sich separat deaktivieren.
- **Sicherung:** `Documentation/SM0007.before-cinematic.asset.txt` enthält das ursprüngliche Asset. `Documentation/BlargschV1Backup` enthält die vor dieser Erweiterung bestehenden bearbeiteten Dateien als `.txt`-Kopien außerhalb von Assets. Keine GUIDs duplizieren oder diese Sicherungen direkt als Unity-Assets importieren.

Die bisherige **Battlefield Preview** bleibt unverändert: sechs reine Darstellungsmodelle, Populate/Refresh/Clear, Undo/Redo, markerbegrenztes Entfernen, `EditorOnly`, `DontSaveInEditor`/`DontSaveInBuild` und automatisches Entfernen vor Play Mode/Reload. Keine Änderung oder Speicherung der produktiven Szene.

Der allgemeine Intro-Editor zeigt eine porträtfreie Annäherung mit Feldmodell und Lichtbogen. Die tatsächliche Laufzeitkamera und lokale Beleuchtung sind im Gameplay zu beurteilen. Die alten Custom-Schritte im Graph bleiben die Rückfallanimation; sie sind keine Vorschau der individuellen Essenzraub-Komponente.

## Verifikation und Grenzen

**Abschließend 117 Checks bestanden, keine erfassten Errors/Exceptions.** Die drei vollständigen Ausführungen dauerten 4,741 / 4,579 / 4,611 Sekunden. Der Prüfstand steht in `Documentation/BlargschQA_v2/results.txt`, die Aufzeichnung in `Blargsch-PlayMode.mp4`. Der Test umfasst zwei vollständige P1-Ausführungen, P2, Abbruch im Intro, Abbruch beim Energieentzug und das gemeinsame Intro auf F0008/F0009 mit temporären, wirkungslosen Test-Moves. Dafür werden ausschließlich Laufzeitkopien der Figure-/Move-Assets verwendet.

Geprüft werden Intro-Anbindung und Kamerawirkung, dieselbe Stage am Übergang, verzögerter Regelaufruf, Laufzeit, unveränderte Payload, einmalige Kosten, Modell-/Kamerarückstellung, Freigabe und Entfernen von Runner, Energie, Overlay und Licht. Die Aufnahmen werden im tatsächlichen Spiel bei 1920 × 1080 beurteilt. Die zwölf Battlefield-Preview-Prüfungen aus Fassung 1 gelten weiterhin für den unveränderten Vorschaucode; sie wurden in dieser Erweiterung nicht erneut ausgeführt.

Im ersten Durchlauf wurden eine mögliche zusätzliche Outro-Wartezeit und alte Mana-Partikel erkannt und korrigiert. Der Test für fremde Figuren wurde korrigiert, weil der öffentliche Cast-Pfad `FIGURE.SPECIAL_A` liest; eine Änderung nur an `Display_Figure.SPECIAL_A` testete versehentlich die originalen langen Fähigkeiten. Das erste Protokoll bleibt als `first-pass-results.txt` erhalten.

Kein Standalone-Build, keine GPU-Profilierung auf weiterer Hardware und keine umfassende Prüfung sämtlicher vorhandener Spezialfähigkeiten. Gleichzeitige Aktivierungen, alle Sonderfälle von Move-Ketten und Audioabmischung auf verschiedenen Lautsprechern bleiben gesonderte Abnahmefälle.

## Vorgeschalteter Character Cut-in — 03.12.2026

Blargschs Figure-Asset referenziert jetzt ein eigenes Cut-in-Profil. Das vorhandene SpecialMoveArtwork fliegt vor diesem Feld-Intro ein, zeigt seinen Taunt und verschwindet wieder. Die oben beschriebenen 4,53 Sekunden betreffen weiterhin nur die bestehende Choreografie; der neue Cut-in liegt davor. Seine Dauer, Normal/Shortened/Disabled, Skip und die Vorschau sind separat konfigurierbar. [Einrichtung und Prüfungen](CharacterCutIns.md).
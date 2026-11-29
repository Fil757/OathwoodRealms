# Oathwood Realms — Repository-Anweisungen

## Kontext zuerst

Unity 6000.2.8f1, C#, UGUI/TMP, URP und LeanTween. Frühe lokale Kartenspiel-Demo mit P1, P2-Bot und vorkonfigurierten Decks; kompetitives Online-PvP ist ein Ziel, keine implementierte Funktion.

1. [docs/PROJECT_CONTEXT.md](docs/PROJECT_CONTEXT.md): Stand, Projektgrenzen, Einstieg.
2. [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md): Soll-/Istregeln und exakter Ablauf.
3. [docs/CODEBASE_MAP.md](docs/CODEBASE_MAP.md): Zustandsbesitz, Aufrufketten, alle eigenen Skripte, Szenen/Prefabs.
4. [docs/CARD_CATALOG.md](docs/CARD_CATALOG.md): Werte, Effektketten, Bedingungen und Demodecks.
5. [docs/IMPLEMENTATION_STATUS.md](docs/IMPLEMENTATION_STATUS.md): priorisierte Befunde und Verifikationsgrenzen.
6. [docs/OPEN_QUESTIONS.md](docs/OPEN_QUESTIONS.md): ungeklärte Design-/Projektentscheidungen.

Der dokumentierte Auditstand ist `91c56beccff18df8577f20e7977a725a097f3168` vom 25.10.2026. Vor späteren Änderungen aktuelle Quellen und Assetreferenzen erneut prüfen; die Dokumentation ersetzt keine Prüfung eines neueren Stands.

## Repository- und Unity-Grenzen

- Das Git-Root liegt im Unity-Projektordner, zwei Ebenen über diesem Verzeichnis. Vor Änderungen Status, Branch und Unterschiede prüfen. Fetch/Pull nur im autorisierten Auftragsumfang; keine lokalen Änderungen verwerfen, kein `reset --hard`, Force-Push oder unangeforderter Commit.
- Szenen, Prefabs, ScriptableObjects, `Assets/Editor`, `Packages` und `ProjectSettings` gehören zum selben Repository. Änderungen daran beim Prüfen des Projektstands berücksichtigen.
- `.meta`-Dateien/GUIDs, serialisierte Feldnamen und UnityEvent-Methoden nicht unbeabsichtigt ändern. Szenennamen, Elternpfade und Figuren-ID-Namen dienen teils der Regel-/Besitzerauflösung.
- Keine generierten Caches oder `.csproj`-Dateien als maßgebliche Quellen bearbeiten. Unity-Import, Build und Materialkonvertierungswerkzeuge können außerhalb des Skriptrepos schreiben; Auswirkungen vor Ausführung prüfen.

## Architektur und Regelgrenzen

- Spieler-Mana, Figuren-Mana, Kartenspielkosten und Special-Kosten unterscheiden. `DeckCard.PlayerLoadCost` und `SpecialMove.SPECIALMOVE_LOAD_COST` sind operative Kostenquellen; Figure-Metadaten können davon abweichen.
- Fachliche Kategorien: Figur, Zauber, Artefakt, Falle. Technisch ist eine Falle eine FieldCard mit `used_as_trap`. SO-Payloads und konkretes Deck getrennt betrachten.
- Soll: maximal eine Heart-/Spade-/Club-Figur je Spieler; Ersatz gleicher Farbe. Bedingte Boni müssen bei Wegfall ihrer Quelle/Voraussetzung konsistent zurückgenommen werden. Die aktuellen Cleanup-Probleme sind dokumentierte Defekte/Risiken, keine zu konservierende Designregel.
- Zustand ist über `Display_Figure`, `TurnManager`, `PlayerDeck` und die beiden Feldcontroller verteilt. UI und Animationen sind regelrelevant. Änderungen entlang vollständiger Aufruf-, Event- und Assetketten prüfen.
- Bei Feldlogik beide Seiten berücksichtigen. Self/Opponent ist relativ zum ausführenden Kontext. Kosten-, Draw-, Trigger- und Cleanup-Asymmetrien im Statusbericht beachten.
- Keine Regeln aus Kartentext, Dateinamen oder Kommentaren ableiten, wenn ausführender Code/serialisierte Payload etwas anderes festlegt. Ungeklärte Absicht als offen kennzeichnen.

## Arbeitsweise und Verifikation

Für neue Karten im Deck eine funktionierende DeckCard-Instanz vollständig duplizieren. Im Duplikat nur das neue `DeckCard`-Asset im Feld `DeckCardDisplay.card` zuweisen und das GameObject nach der neuen Karte benennen.

Bei zukünftigen Artefakten den `RectTransform` des 3D-Modell-Kindobjekts wie bei `Briarwatch medallion` einstellen. Die Vorgabe ist `Pos X = -0.05`, `Pos Y = 0.75` (Anchored Position) und lokale `Rotation X = 90°`.

Sachlich, präzise und nachvollziehbar berichten. Fakten, Interpretation, Hypothese und gewünschte Regeln trennen. Fehlende Daten und Unsicherheit offen nennen; keine erfundenen Werte, Quellen oder Laufzeitergebnisse.

Nur den beauftragten Umfang implementieren. Entdeckte Probleme zunächst dokumentieren; keine stillen Balancingänderungen, neuen Karten, spekulativen Refactorings oder Löschungen scheinbar ungenutzter Systeme. Für ausdrücklich beauftragte Korrekturen die einschlägigen Wissensdokumente aktualisieren.

Statische Quelltextprüfung ist kein Play-Mode-Test. Tatsächlich ausgeführte Prüfungen und verbleibende Grenzen nennen. Eigene automatisierte Gameplaytests waren beim Audit nicht vorhanden. Für Regeländerungen passende reproduzierbare Grenzfälle aus dem Statusbericht auswählen, statt aus vorhandenen Methoden erfolgreiche Spielfunktion abzuleiten.

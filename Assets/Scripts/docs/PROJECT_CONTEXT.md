# Oathwood Realms — Projektkontext

Stand: 25.10.2026. Analysierter Skriptstand: `main`, `91c56beccff18df8577f20e7977a725a097f3168` (`Update BotRunner.cs`). Diese Wissensbasis beschreibt den Quellcode und die lokalen Unity-Assets; sie ist kein Laufzeit-Testbericht.

## Einstieg und Evidenz

- [GAME_DESIGN.md](GAME_DESIGN.md): Sollregeln, tatsächliche Regeln und Abläufe.
- [CODEBASE_MAP.md](CODEBASE_MAP.md): Zustandsbesitz, Controller, Aufrufketten, Szenen und Skriptinventar.
- [CARD_CATALOG.md](CARD_CATALOG.md): sämtliche gefundenen Kartendefinitionen, Werte, Bedingungen und Effektketten; außerdem die tatsächlich ausgewählten Demodecks.
- [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md): Funktionsstatus, priorisierte Probleme, Prüfgrenzen und PvP-Bewertung.
- [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md): offene Entscheidungen, die sich nicht aus dem Code beantworten lassen.

**Evidenzklassen:** „Soll“ bezeichnet den Onboarding-Auftrag; „Code/Asset“ eine statisch nachgewiesene Implementierung oder Konfiguration; „Risiko“ eine daraus abgeleitete, noch nicht im Spiel reproduzierte Folge. „Laufzeitgeprüft“ wird für diesen Audit nicht beansprucht. Kommentare, Assetnamen und Kartentexte gelten nicht als Beweis für das ausgeführte Verhalten.

Pfade mit `Assets/`, `Packages/` und `ProjectSettings/` beziehen sich auf den Unity-Projektordner. Kürzere Skriptpfade beziehen sich auf das Git-Repository `Assets/Scripts/`. Szenenwerte überschreiben C#-Initialwerte; Prefab-Instanzen besitzen zusätzliche Overrides.

## Spielidentität und Ziel

Oathwood Realms ist laut Auftrag eine frühe Steam-Demo eines rundenbasierten strategischen Kartenspiels. Langfristiges Ziel ist kompetitives PvP. Die drei Figurenfarben sind Heart (Heilung/Unterstützung), Spade (Schaden) und Club (Mana/Ressourcen). Diese Rollen sind thematische Tendenzen, keine vom Code erzwungenen Effektbeschränkungen.

Die beabsichtigten Prinzipien sind Entscheidungen statt Reaktionsgeschwindigkeit, begrenzte Ressourcen, über mehrere Züge relevante Konsequenzen, Zufall mit taktischen Einflussmöglichkeiten sowie wenige optionale Hinweise. Gegenwärtig belegt sind ein Titelmenü und ein lokal aufgebautes Demomatch mit P1-Bedienung, P2-Bot und vorkonfigurierten Decks. Steam-Veröffentlichung oder Plattformintegration sind durch den untersuchten Code nicht belegt.

## Repository und Synchronisierung beim Audit am 25.10.2026

Seit der Vorbereitung des PC-Transfers liegt das Git-Root im Unity-Projektordner. Den aktuellen Wiederherstellungsweg beschreibt die [README im Projektstamm](../../../README.md). Die folgende Tabelle und die zugehörigen Grenzen beschreiben den historischen Auditstand.

| Merkmal | Befund |
|---|---|
| Unity-Projekt | `C:\Users\costa\TCG-ProjectV0.1` |
| Tatsächliches Git-Repository | `C:\Users\costa\TCG-ProjectV0.1\Assets\Scripts` |
| Remote | `origin`: `https://github.com/Fil757/OathwoodRealms.git` |
| Branch / Upstream | `main` / `origin/main` |
| Ausgangsstand | `2a5a6b51c8cac54044e96cc13ec2d9a3dcb85b4e`; Arbeitsbaum sauber |
| Aktualisierung | Fetch; danach sicherer Fast-forward um zwei Commits über `git pull --ff-only` |
| Eingegangene Commits | `53cb99d` (PokerCard), `91c56be` (BotRunner) |
| Analysierter HEAD | `91c56beccff18df8577f20e7977a725a097f3168`, Commitdatum 18.08.2026 |
| Auditänderungen | Nur Markdown-Dokumentation; kein eigener Commit, kein Branchwechsel |

**Wesentliche Grenze:** Das Repository versioniert Skripte und zugehörige Metadaten, aber nicht das vollständige Unity-Projekt. Szenen, Prefabs, ScriptableObjects, Editor-Werkzeuge, `Packages/` und `ProjectSettings/` liegen außerhalb seiner Wurzel. Ein sauberer Skript-Arbeitsbaum belegt deshalb keinen sauberen Assetstand. Ein Clone dieses Remotes genügt nicht zur Rekonstruktion der analysierten Demo. Die dokumentierten Assetwerte gelten für die am Auditdatum vorhandenen lokalen Dateien und sind nicht durch den Skriptcommit fixiert.

## Technologie und Konfiguration

| Bereich | Lokaler Befund |
|---|---|
| Engine | Unity `6000.2.8f1`, Revision `c9992ac36c34` |
| Sprache / UI | C#, MonoBehaviours, ScriptableObjects, Unity UI/UGUI und TextMeshPro |
| Rendering | Universal Render Pipeline und Shader Graph `17.2.0`; Post Processing `3.5.1` |
| Animation / Audio | LeanTween im Assetbestand, Coroutine-/Callback-Steuerung, Unity AudioSources und eigene Audio-/SoundProfile-Controller |
| Weitere Pakete | Timeline `1.8.9`, AI Navigation `2.0.9`, Visual Scripting `1.9.8`, Recorder `5.1.4`, Test Framework `1.6.0` |
| Editorpakete | Collab Proxy `2.9.3`, Multiplayer Center `1.0.0`; letzteres belegt keine Netzwerksimulation |
| Produktkonfiguration | Oathwood Realms; Version `Gameplay Demo 1.0`; Company `DefaultCompany`; Standardauflösung 1600×900 |
| Eingabe | Legacy Input Manager (`activeInputHandler: 0`), UI-Ereignisse, Maus und Tastatur |
| Build-Szenen | Index 0 `Assets/Scenes/TitleScene.unity`; Index 1 `Assets/Scenes/SampleScene.unity` |

Quellen: `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`, `Packages/manifest.json` und Lockdatei. Weitere mitgelieferte Grafik-, Audio-, Modell- und Editorpakete sind im Architekturverzeichnis abgegrenzt.

## Architektur im Überblick

Es gibt keinen einzelnen, von Unity unabhängigen Matchzustand. `TurnManager` hält aktive Seite, Figurenauswahl und Zielobjekte. `Display_Figure` hält sowohl Figuren- als auch Basiswerte direkt an Szenenobjekten. `PlayerBaseController` liest und verändert Haupt-/Spiegelbasen. `PlayerDeck` hält Karten-Templates und erzeugt zwei Darstellungen pro Handkarte. Feldcontroller halten Artefakt-, Fallen- und Passivlisten samt Bedingungen.

`GameProcessController` startet die Präsentation und den Ressourcen-/Zugablauf. `DeckCardDisplay` verbindet Kartenklick, Kosten, Animation und Cast. `FigureCaster`, `SpellCaster`, `FieldCaster` und `TrapCardHandler` verteilen diese Aktionen auf die Systeme. `AttackController`, `TargetingSystem` und `SpecialMoveController` steuern Figurenaktionen. Specials, Zauber, Summon-Effekte und Feldreaktionen teilen `SpecialMoveRunner` als Schritt-Interpreter.

Änderungen lösen direkte Aufrufe beider Feldcontroller aus. Bedingungen lesen zwischengespeicherte Zustände und kurzlebige Triggerflags. Es gibt keine allgemeine Ereigniswarteschlange mit verbindlicher Auflösungsreihenfolge. UI-Hierarchien, Objektbezeichnungen, Singletons, Animationen und Regeln sind eng gekoppelt.

## Demo in Zahlen

| Größe | Tatsächlich konfiguriert / implementiert |
|---|---|
| Spielerbasis | Start 200 HP, 100 Mana; Manaobergrenze 100 |
| Anfangsfiguren | P1 F0010 Francolo; P2 F0001 Javik; volle Figuren-HP und 0 Figuren-Mana |
| Erster Spieler | P1; keine zufällige Wahl |
| Hand | Initial P1 bis 4; anschließend Zugbeginn bis 4; hartes Handlimit 4 |
| Startdeck | Je 52 Einträge in `BackDeck_1`; keine allgemeine Deckgrößenregel |
| Regulärer Zugbeginn | +50 Spieler-Mana, 7 Pokerkarten für Figuren-Mana, Handauffüllung |
| Figuren | Regulär eine pro Heart/Spade/Club; gleichfarbige Beschwörung ersetzt die alte Figur |
| Artefakte | Drei Slots pro Seite; fünf Lebenspunkte, durch Aktivierungen verbraucht |
| Fallen | Drei Lebenspunkte pro Kristall; Abzug am eigenen Zugbeginn; kein allgemeines Mengenlimit gefunden |
| Aktionslimit | `actions_perTurn = 5` existiert, wird aber nicht durchgesetzt |

Der erste P1-Zug erhält im Initialisierungspfad keine reguläre +50-/7-Pokerkarten-Phase. Die beiden Decks sind unterschiedlich zusammengesetzt. Zahlen stammen aus `SampleScene` und ihren referenzierten Assets, nicht nur aus Inspector-Defaults.

## Inhaltsumfang und Grenzen

Untersucht wurden 102 eigene C#-Skripte unter `Assets/Scripts` (23.076 Zeilen), fünf eigene Editor-Skripte, die Build-Szenen, relevante Prefabs, ScriptableObjects und Projektkonfiguration. Der Kartenbestand umfasst 59 DeckCard-, 29 Figure-, 15 FieldCard-, 70 SpecialMove-, 36 ConditionBlock- und 58 ConditionItem-Assets; zusätzlich 11 SoundProfile-Assets in den erfassten Datenordnern. Die 29 Figure-Assets umfassen 21 reguläre Figuren, sechs Dummies und zwei Spielerbasen. Nicht jedes Asset ist eine auswählbare Karte.

Von den 52 regulären DeckCard-Definitionen sind 21 Figuren, 23 Zauber, drei eigentliche Artefakte, vier Fallen und ein leerer Feldplatzhalter. Sieben weitere DeckCard-Assets sind Dummies unter `Resources/Stuff`. Alle regulären DeckCard-Definitionen sind über den Build-Referenzgraphen erreichbar; das schließt inaktive Bibliotheken ein und beweist keine Aufnahme ins aktuelle Deck.

Nicht fertiggestellt bzw. nicht gefunden: Deckbuilder, Sammlung, Fortschritt, Matchspeicherung, Netzwerkprotokoll, Matchmaking, Rangliste, Replay und deterministische Simulation. Der P2-Bot ist eine gewichtete Auswahl gültig erscheinender Aktionen, keine vorausschauende strategische Suche.

## Prioritäten für spätere Arbeit

1. Reproduzierbaren vollständigen Projektstand einschließlich Assets klären.
2. Effektbesitz, Seitenauflösung und Rücknahme passiver Modifikatoren verifizieren.
3. Ressourcen-/Kartenaktionen, Triggerzeitpunkte und Zugwechsel anhand der dokumentierten Grenzfälle testen.
4. Offene Spielregeln ausdrücklich entscheiden, bevor Abweichungen als gewünschte Balance übernommen werden.
5. Erst bei einem gesonderten Implementierungsauftrag PvP-Zustandsmodell, Aktionsvalidierung und verborgene Informationen planen.

Im Onboarding wurden keine dieser Implementierungsänderungen vorgenommen. Eine lokal installierte Unity-Version ist vorhanden; Editor, Play Mode und Build wurden nicht gestartet, um bei der Dokumentationsaufgabe keine Import-/Assetänderungen auszulösen. Der Audit enthält daher keine Aussage über aktuellen Compilererfolg, visuelle Fehlerfreiheit oder vollständige Spielbarkeit.

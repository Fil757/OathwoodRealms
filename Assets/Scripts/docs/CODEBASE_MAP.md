# Codebase Map — Oathwood Realms

Stand: 25.10.2026, `91c56beccff18df8577f20e7977a725a097f3168`. Statische Architekturaufnahme. Repository-Root ist `Assets/Scripts`; Pfade mit `Assets/`, `Packages/` oder `ProjectSettings/` sind Unity-projektrelativ.

## Ordner, Szenen und Konfiguration

| Ort | Bedeutung |
|---|---|
| `Assets/Scripts/` | 102 eigene C#-Dateien; zugleich Git-Root |
| `Assets/Scenes/TitleScene.unity` | Buildindex 0; Menü, Tutorial-Toggle, Szenenwechsel und Beenden |
| `Assets/Scenes/SampleScene.unity` | Buildindex 1; vollständige lokale Demo mit zwei Seiten, Bibliotheken, Controllern und Bot |
| `Assets/Scenes/Showcase.unity`, `VisualNovelTest.unity` | Zusätzliche Szenen, nicht im aktuellen Build; keine direkte eigene Gameplay-Skriptkomponente im untersuchten Szenentext gefunden |
| `Assets/Prefabs/DeckCard.prefab` | Kartenanzeige, Hover, Abwerfen, Rechtsklick; konkrete Daten in Szene durch Overrides |
| `Assets/Prefabs/Figure_Base_Assets.prefab` | Figurenkomponenten, Stats, Auswahl, Action-Lock, Buttons und Kontakt-Schatten; seit 22.11.2026 HP-Text unter `Health_Load/Healthbar_Figure/Green_Bar/Health_txt` als `aktuell / maximal` und Load-Text unter `Health_Load/Loadbar_Figure/Blue_Bar/Load_txt` als `aktuell / 100`. Alte Texte `Health-Text_v2` und `Load-Text_v2` deaktiviert (statischer Befund, nicht laufzeitgeprüft). |
| `Assets/Prefabs/Loadbar_Figure.prefab` | Load-Anzeige mit gefülltem `Blue_Bar`-Image und `Load_txt`; im `Figure_Base_Assets`-Prefab an `Display_Figure.LoadBar` und `loadText` gebunden. Seit 22.11.2026 Füllstand und Text laufend aus `FIGURE_LOAD`, Maximum 100; keine zusätzliche Farb- oder Blinklogik. Bei aktiviertem `showMaxLoadInText` bleibt der Text bei Load 0 vollständig leer und erscheint bei positiven Werten wieder als `aktuell / 100`. Platzhaltertext `100 / 100` entspricht dem vollen Vorschau-Balken. |
| `Assets/Prefabs/Figures - Game Ready Models/` | F0001–F0021-Modellprefabs und figurspezifische visuelle Referenzen |
| `Assets/Prefabs/Figure - Buttons/FigureButtons.prefab` | Vier Aktionsbuttons mit Kostenfarben und Targeting-/Actionrouting |
| `Assets/Prefabs/PokerCard.prefab` | Pokeranzeige, Grundlage der animierten Mana-Zuteilung |
| `Assets/Prefabs/FieldCardPlaceholder.prefab` | Artefaktslot mit DeckCardDisplay und fünf Lebenspunkten |
| `Assets/Prefabs/Trap_Damage.prefab` | Generischer Trap-Kristall, Lebenspunkte und Infobutton; Name bezeichnet nicht jede damit dargestellte Falle |
| `Assets/Prefabs/FigureInformationBoard.prefab`, `FieldSpellTrapInformationBoard.prefab` | Informationsfenster |
| `Assets/Prefabs/PseudoLoadingScreen.prefab` | Neustart-/Ladepräsentation |
| `Assets/ScriptableObjects/Figures/` | Reguläre Figurenwerte F0001–F0021 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/` | Zuordnung Figur → spielbare Karte und Spieler-Mana-Kosten |
| `Assets/ScriptableObjects/Figure - SpecialMoves/` | Figurenfähigkeiten, Summon- und gebundene Feldeffekte |
| `Assets/ScriptableObjects/ProtoSpells/` | Zauberkarte, Move, Bedingungen und Grafikreferenzen |
| `Assets/ScriptableObjects/ProtoFieldEffects/` | Artefaktkarte, FieldCard, Bedingungen, Stat/Reverse/Action und Kristallprefabs |
| `Assets/ScriptableObjects/Traps/` | Fallenkarte, FieldCard, Triggerblock, Effekt und Darstellung |
| `Assets/Resources/Stuff/` | Dummy-/Prototypdaten; nicht mit freigegebenem Kartenpool gleichsetzen |
| `Assets/Editor/` | Fünf eigene Editorwerkzeuge, außerhalb des Skript-Repositories |
| `ProjectSettings/ProjectVersion.txt` | Unity-Version |
| `ProjectSettings/EditorBuildSettings.asset` | Tatsächliche Build-Szenen und Reihenfolge |
| `ProjectSettings/ProjectSettings.asset`, `InputManager.asset`, `TagManager.asset` | Produkt, Legacy-Eingabe, Layer/Tags und weitere Unity-Konfiguration |
| `Packages/manifest.json`, `packages-lock.json` | Paketwünsche und aufgelöste Abhängigkeiten |

Weitere Assetbestände enthalten LeanTween, CustomInspector, Sortify, Arrow-/GIF-Werkzeuge, Mesh-Optimierung, TMP-Beispiele sowie Modelle, Materialien, Partikel und Audio. Abhängigkeiten und Referenzen wurden erfasst, Drittanbieter-Code und Demoassets nicht als eigene Gameplayimplementierung vollständig zeilenweise geprüft. `Library`, `Temp`, `Logs`, generierte `.csproj`-Dateien und Buildartefakte sind keine maßgeblichen Regelquellen.

## Szene als Konfiguration und Verbindungsschicht

Wichtige Namensverträge sind `Game-Canvas/P1_Figures`, `Game-Canvas/P2_Figures`, `GUI-Canvas-P1`, `GUI-Canvas-P2`, `P1-Hand`, `P2-Hand`, `P1-Base`, `P2-Base`, die Graveyards sowie `Figure-Library/<ID>`. Verschiedene Controller nutzen `GameObject.Find`, `Transform.Find` und Elternnamen. Umbenennen oder Reparenting kann deshalb Regeln und Besitzererkennung verändern, nicht nur das Layout.

In SampleScene wurden 190 direkt serialisierte eigene Skriptkomponenten gefunden; weitere kommen über Prefabs. In TitleScene sind es zwei. Ein transitiver GUID-Graph ab beiden Build-Szenen umfasst 1.137 aufgelöste Dateipfade einschließlich Skripten, Daten und Darstellung. Diese Reichweite schließt inaktive Objekte ein.

Wichtige serialisierte Einstellungen:

- `GameProcessController`: Handziel 4, Pokerzahl 7, Spieler-Mana +50, Intro aktiv, Camera-Intro 3 s, unbenutztes `actions_perTurn` 5.
- Beide `PlayerDeck`: `startupDeckSource = BackDeck_1`; jeweils 52 Einträge. Karten zählen nach Auflösung der **Prefab-Overrides**, nicht nur der gemeinsamen DeckCard-Prefabvorlage.
- Alle vier `Display_Figure`-Basisobjekte verwenden `Player1.asset` mit 200 HP/100 Mana. Die serialisierten Runtime-Nullwerte werden in Awake überschrieben.
- Beide Feldcontroller: Checkdelay 0,005 s statt C#-Default 0,1 s; Connectorintervall 0,1 s statt Default 0,25 s; Heartbeat 2 s, nur Log.
- `BotRunner`: Wartezeit 1–3 s; Gewichte Angriff 5, Special 4, Karte 3, Target 2, Defense 1; drei Versuche ohne Optionen mit 0,15 s Abstand; voller-Hand-Schwelle 4.
- P1-EndTurn-Button ruft serialisiert unter anderem `EndTurnFor_P1`, `ParticleCleaner.DestroyFinishedParticles`, `BotRunner.Trigger_StartBotTurn` und UI-Umschaltungen auf. Der Botstart erfolgt nicht allein durch die Methode `EndTurnFor_P1`.
- `TestButtons` und zusätzliche Draw/Mana-Buttons sind inaktiv. Komponenten-/UnityEvent-Vorkommen dieser Pfade sind kein Nachweis einer aktiven Spielerfunktion.

## Zustandsbesitz

| Zustand | Besitzer / Repräsentation | Leser und Mutatoren |
|---|---|---|
| Aktive Seite | `TurnManager.activePlayer` als String; zusätzlich `SpecialMoveController.activeSide` | GameProcess, Bot, UI, Runnererzeugung; nicht eine einzige automatisch konsistente Quelle |
| Auswahl / Zielrahmen | TurnManager aktuelle Figuren/Ziele und Arrays | ClickableFigure, FigureButtons, Targeting, Attack |
| HP/Mana/ATK/DEF/Kosten | `Display_Figure` an Figuren und Basen | Damage/Heal/Load/BaseStatChange, Controller, UI und Bot |
| Spielerhaupt-/Spiegelwerte | Mehrere Display_Figure-Objekte, `PlayerBaseController`-Caches | Kartenkosten und GameOver lesen die Caches; Controller verändert die Darstellungen |
| Deck | `PlayerDeck.deckCards` mit Template-GameObjects | GiveCard entfernt, RemoveCard gibt Template zurück, Bot liest Hand |
| Hand | Instanzen in Transform-Hierarchie und Layoutlisten | PlayerDeck, DeckCardDisplay, MirrorCardRelay, RemoveCard |
| Figurenfeld | Kinder der P1/P2-Figurenroots; SO-IDs/Typstrings | FigureCaster, TurnManager, ArrayRefresher, einzelne Controller mit eigenen Arrays |
| Defense/Angriff | Flags in Display_Figure und AttackController-Instanzzustand | Angriffs-/Defensepfad; GameObject-Lebensdauer |
| Ziel einer Figur | `Display_Figure.FIGURE_TARGET` als GameObject | Targeting/Effectrunner; kein persistenter Farbslot-Identifier |
| Artefakte | Arrays im seitenbezogenen FieldCardController plus Platzhalterlebenspunkte | FieldCaster und Final_Check |
| Fallen | `TrapPlacements` verknüpft die Einträge in `ActiveTrapCard` mit den jeweiligen Kristallen | TrapCardHandler, TriggerTrapsSimple, TrapCardDisplay, TurnManager |
| Passive / aktive Boni | `ActiveFigureFieldEffect`, parallele Flags, direkt veränderte Stats | Display_Figure.Awake registriert; Fieldcontroller aktiviert; Connector entfernt |
| Ereignisse/Bedingungen | Gecachte FigureData/PlayerData mit nächsten Frame gelöschten Triggerwerten | Damage/Heal/Load/Draw/Spellpfade → beide Feldcontroller |
| Matchende | Lokales Flag in GameOverController plus Deckprüfung im TurnManager | Keine umfassende gemeinsame Matchphase |
| Tutorialwunsch | Statisches `GameSessionSettings` | Menü → Intro/Hinweise; keine persistente Speicherung gefunden |

## Aufruf- und Ereignisfluss

```mermaid
flowchart TD
    Menu[TitleScene / SceneSwitcher] --> Init[GameProcessController]
    Init --> Turns[TurnManager]
    Init --> Deck[PlayerDeck]
    Init --> Poker[PokerCard_Animation]
    UI[Kartenklick / Bot] --> Card[DeckCardDisplay: Kosten und Flug]
    Card --> Cast[FigureCaster / SpellCaster / FieldCaster / TrapCardHandler]
    Cast --> State[Display_Figure und Feldlisten]
    Actions[Figurenbuttons / Bot] --> AT[AttackController / TargetingSystem]
    AT --> State
    Cast --> SM[SpecialMoveController]
    Actions --> SM
    SM --> Run[SpecialMoveRunner]
    Run --> State
    State --> Events[Explizite Triggeraufrufe]
    Events --> FC[FieldCardController P1 und P2]
    FC --> SM
    State --> End[GameOverController]
```

Dies ist ein Abhängigkeitsdiagramm, kein deterministischer Zeitplan. Nicht jede Statänderung emittiert ein Event. `ArrayRefresher` aktualisiert die duplizierten Figurenarrays von Turn-, Attack-, Special- und Pokersystem. Meldungen an P1/P2 verwenden jeweils eigene Self/Opponent-Perspektiven.

### A — Figur beschwören

Linksklick auf die Kartenfläche (`Button.onClick` am Wurzelobjekt der Kartenvorlage) → `PlaySelfFlightAndNotifyMirror` → `PlaySelfAndNotifyCoroutine` prüft gecachtes Spieler-Mana, bezahlt Haupt-/Spiegelbasis via `LoadPaySystem`, meldet `OnCardPlayedVisual` → `MirrorCardRelay` animiert den Zwilling → `FlyRoutine` → `CastNow` → `FigureCaster.Cast/DoCast`. Template aus Bibliothek oder Fallback; neues Display lädt SO, HP voll/Mana 0; Summontrigger an beide Feldcontroller; Arrays und Darstellung werden aktualisiert. Danach startet der Kartenpfad optional `SPECIAL_B`.

### B — Gleichfarbigen Slot ersetzen

`FigureCaster.DoCast` → `FindChildWithFigureType` → `DamageToFigure.KillFigure/KillSequence` mit Killtrigger → `SpawnAfterReplaceDelay` → erneuter Cast. `FigureFieldCardConnector.CheckConnections` bereinigt später fehlende Passivbindungen anhand von Figurennamen. Diese Entfernung hat keinen garantierten Reverse. Der Karten-Summon-Move kann schon vor dem Ersatzspawn laufen.

### C — Standardangriff

`FigureButtonTargeting` oder `BotRunner` → `AttackController.FigureAttack/AttackWithFigure` → Mana-/Gegner-/Zielprüfung → gegebenenfalls Pending-Eintrag → `StartAttackNow/PerformAttack` beendet Defense und meldet Angriff → `AttackAnimation_WithTilt` → Treffer-Callback → `DamageToFigure.ApplyDamage` bzw. Basisschaden und `LoadPay` → Kill/Trigger/Refresh → `EndAttackAndMaybeRunPending`. Angriffsevent und tatsächlicher Schaden sind zeitlich getrennt.

### D — Zufallsziel

`FigureButtonTargeting`/Bot → `TargetingSystem.RunAutoTargetingForCurrentP1/P2` oder generischer Pfad → Kosten → Zufallsfarbe → `TargetFigureChoiceFor` → `ConnectFigureWithTargetDelayed/CoConnectAfterDelay` → `ConnectFigureWithTarget` schreibt Figurenziel und aktualisiert TurnManager-Rahmen. `SegmentSequenceAnimator` stellt die Auswahl dar; es ist keine Regelinstanz.

### E — Special A

`FigureButtonTargeting`/Bot → `SpecialMoveController.Play_SpecialMove_currentFigure_A` oder `PlaySpecialMoveFromFigure` → Casterlock/Kosten aus Move → `SpawnAndRun` erzeugt Runner mit Seiten-/Figuren-/Basisreferenzen → `SpecialMoveRunner.Begin/PlaySpecialMoveCoroutine` → pro Schritt Zielauflösung, Draw, Stats, optionale Kartenzerstörung, Animation, Gap → `OnFinished` entsperrt Figur. Der Runner wird dynamisch erzeugt und braucht deshalb keinen serialisierten Szenenverweis.

### F — Zauberkarte

Gemeinsamer Kartenkosten-/Flugpfad → `SpellCaster.CanCast` und `Cast` → `SpecialMoveController.Play_SpellFromDeckCard` meldet Spelltrigger → gleicher Runner wie E, jedoch ohne zusätzliche Figurenkostenzahlung. Fehlende Ziele sind nicht generell vor dem Bezahlen ausgeschlossen. Deckdraw im Runner benutzt das globale `PlayerDeck.current`.

### G — Artefakt aktivieren/deaktivieren

`DeckCardDisplay.CastNow` erhält den vor dem Flug ermittelten Kartenbesitzer → `FieldCaster.ReplaceP1_FieldCard` bzw. P2-Pendant → erster freier Slot oder Slot 0 → `SetActiveFieldCard_AtIndex` nimmt alten aktiven Effekt gegebenenfalls zurück und setzt neuen → `RequestCheck/CheckAfterDelay` → `Final_Check` → `EvaluateConditionBlock`. Statpfad setzt einmal StatChange bei Eintritt, Reverse bei Austritt; Actionpfad feuert bei jedem passenden Check. Platzhalter verliert Lebenspunkt und fordert bei 0 verzögerten Slotabbau an. Seitenwahl über `DetermineFieldcardSideForMove` ist problematisch.

### H — Falle auslösen/verbrauchen

Seit 26.11.2026 registriert `AddNewTrapCard` jede ausgespielte Falle mit ihrem Kristall. `TriggerTrapsSimple` sammelt passende Platzierungen, verbraucht jede noch vorhandene einmal und startet ihre Action mit der Besitzerseite. Ablauf und Zerstörungs-Special greifen ebenfalls auf die konkrete Platzierung zu. Für Artefakte prüft `FieldDestructionTarget` den Slot und die Version der Platzierung. In der SampleScene zeigt `FieldTargetSelectionMenu` die Karten über `FieldTargetSelectionOption` an und bestätigt die Auswahl für den wartenden Runner.

### I — Spieler-HP auf null

Direkter Angriff, Spill oder Player-HP-Schritt → `PlayerBaseController.SpecialMove_PlayerStatChange` und Basisdisplays → gecachte Werte → `GameOverController.Update` prüft nach Startwartezeit → `TriggerGameOver` setzt einmaliges Flag → `GameOverSequence` und `ShowGameOverScreen`. Leeres Deck benutzt separat `TurnManager.SwitchPlayerToOne/Two` → `TriggerGameOver`. Laufende Aktionen haben keinen allgemein verbindlichen Endzustandscheck.

## Datenassets und Authoring

`DeckCard` referenziert exakt einen fachlichen Payload über den Kartentyp, enthält aber Felder für alle Payloadarten. `Figure` referenziert Special A/B und optional FieldCard. `FieldCard` referenziert ConditionBlock und Action/StatChange/Reverse. `ConditionBlock` referenziert ConditionItem-Assets. SpecialMove enthält eine geordnete `Stats`-Liste mit Integer-/Bool-/Stringänderungen, Draw, Animationen und Zeitabständen sowie Bot-MakeSense-Bedingungen. IDs und Farben sind teilweise Strings; mehrere Dummies teilen unspezifische IDs. GUID ist Assetidentität, nicht Matchinstanzidentität.

`Assets/Editor/SpecialMoveGraphWindow.cs` und `SpecialMoveGraphView.cs` bearbeiten die Schritte und deren Editorlayout; Undo, Dirty-Markierung und Asset-Speichern gehören zum Editorpfad. Es gibt keinen separaten Laufzeit-Graphinterpreter: ausgeführt wird die gespeicherte Schrittfolge. `ReplaceHdrpWithUrp.cs` ist ein Material-Konvertierungswerkzeug mit Schreibwirkung und wurde nicht ausgeführt. `ColorPalette.cs` und `StyleHierarchy.cs` unterstützen die Editor-Hierarchiedarstellung.

## Vollständiges eigenes Skriptinventar

Die folgende Tabelle erfasst alle 102 Dateien unter `Assets/Scripts`. Die Spalte „Referenz“ wird aus den Build-Szenen und deren transitiv referenzierten Prefabs abgeleitet: **S** = direkte Szenenkomponente; **P** = Prefabkomponente; **—** = keine solche Komponentenreferenz gefunden. „—“ bedeutet bei SOs, statischen Helfern und dynamischen Runnern ausdrücklich nicht „ungenutzt“. Ein S/P-Verweis beweist seinerseits keinen aktiven Nutzerpfad.

| Skript (repositoryrelativ) | Verantwortung / wichtige Schnittstelle | Referenz |
|---|---|---|
| `Animations_Effects/Breathing.cs` | Animiert eine Transform-Atembewegung; visuelle Figurendarstellung. | P |
| `Animations_Effects/Breathing_MultiComponent.cs` | Konfigurierbare Atembewegung mehrerer Transform-Komponenten; viele Figurenmodelle. | S/P |
| `Animations_Effects/CameraShake.cs` | Geteilte Kameraerschütterung für Treffer, Specials und Spielende. | S |
| `Animations_Effects/DynamicLayoutSpacing.cs` | Passt UI-Layoutabstand anhand aktiver Kinder an; zählt für das Layout höchstens drei. | S |
| `Animations_Effects/FadeTargetLine.cs` | Blink-/Fade-Coroutine für Zielverbindungs-Image; Start/Stop über Aktivierung. | S |
| `Animations_Effects/FloatAndRotate.cs` | Schweben und Rotieren visueller Objekte wie Kristalle und Ladeelemente. | S/P |
| `Animations_Effects/GIF_Play.cs` | Loop einer Spritefolge im UI-Image; kein Gameplayzustand. | S |
| `Animations_Effects/HoverFadeImages.cs` | Pointer-Enter/Exit blendet konfigurierte Images ein/aus; keine Build-Komponentenreferenz gefunden. | — |
| `Animations_Effects/ParticleController.cs` | Singleton-Registry und Spawn API für Partikeleffekte über numerische Indizes. | S |
| `Animations_Effects/PopUp.cs` | Temporäre Text-/Symbolrückmeldungen für HP, Mana und weitere Figurenaktionen. | S |
| `Animations_Effects/YourTurnTextAnimator.cs` | Animiert die Zugbeginn-Anzeige; Aufruf beim Wechsel zu P1. | S |
| `Audio/AudioManager.cs` | Persistenter Singleton für Musik, ID-basierte 2D-SFX und gepoolte 3D-Wiedergabe. | S |
| `Audio/SoundProfile.cs` | ScriptableObject mit zeitlich geschichteten Clips, Lautstärke, Pitch, Loop und Mixeroptionen. | — |
| `Audio/SoundProfileController.cs` | Startet SoundProfile-Wiedergaben; überlebt Szenenwechsel. | S |
| `Audio/SoundProfileRunner.cs` | Führt einzelne SoundProfile-Layer und deren Zeitplanung aus. | S |
| `Bot/BotRunner.cs` | BotTurnRoutine bildet gewichtete MoveOption-Liste; prüft Mana/Ziele/MakeSense, spielt Karten/Aktionen, wartet und beendet Zug. | S |
| `Damaging/AttackController.cs` | Standardangriff, Defense, Animations-Hit und Kosten; eigene Figurenarrays, per-Figur laufende/pending Angriffe. | S |
| `Damaging/DamageToFigure.cs` | ApplyDamage berechnet Defense/Spill und HP; KillFigure emittiert Tod, zerstört Objekt und aktualisiert Referenzen. | S |
| `DeckCardSystem/CardFlightConfig.cs` | Szenenweite Flug-, Timing- und Transformparameter für DeckCardDisplay. | S |
| `DeckCardSystem/CardHoverLift.cs` | Pointer-Hover hebt Karte und regelt ihre Darstellung/Sortierung. | P |
| `DeckCardSystem/CardPlayService.cs` | Statischer Helfer sucht eine konkrete DeckCard in einer Hand und startet deren UI-Spielpfad; ohne Animation Stub. | — |
| `DeckCardSystem/DeckCard.cs` | TCG-ScriptableObject: CardType, Payloadreferenzen, Grafik/Text, PlayerLoadCost und Bot-MakeSense-Block. | — |
| `DeckCardSystem/DeckCardDisplay.cs` | Kartenansicht und Regelgateway: SetCard, Klick, Kosten, FlyRoutine, CastNow, Mirror-Event und Graveyard. | S/P |
| `DeckCardSystem/FieldCaster.cs` | P1-Artefaktplätze/Kristalle; ReplaceP1_FieldCard, Controllerzuordnung und verzögerte Slotentfernung. | S |
| `DeckCardSystem/FieldCaster_P2.cs` | Separates P2-Pendant zum Artefaktcaster mit eigenen Slot-/Kristallarrays. | S |
| `DeckCardSystem/FigureCaster.cs` | CanCast/Cast/DoCast und CastFigureFromScratch; Templateauflösung, gleicher Farbslot, Ersatzdelay, Spawn/Refresh. | S |
| `DeckCardSystem/MirrorCardRelay.cs` | Reagiert auf DeckCardDisplay-Spielereignis und animiert die zugehörige Spiegelkarte. | S |
| `DeckCardSystem/PlayerDeck.cs` | Verwaltet Deckvorlagen, Hand mit Spiegelansicht und den Friedhof eines Spielers. Rückholungen beziehen sich auf ein einzelnes Kartenexemplar. | S |
| `DeckCardSystem/PlayerSideDeckHandling.cs` | MonoBehaviour-Hülle ohne implementierten Start-Inhalt. | S |
| `DeckCardSystem/RemoveCard.cs` | Abwerfen/Flug/Ablagebereinigung, Template-Rückgabe ins Deck und Spiegelentfernung. | P |
| `DeckCardSystem/SpellCaster.cs` | CanCast/Cast leitet SpecialMoveData der Zauberkarte in den gemeinsamen SpecialMoveController. | S |
| `DummyStuff/DisableMeshesOnStart.cs` | Debughelfer setzt konfigurierte MeshFilter-Meshes auf null; keine Build-Komponentenreferenz gefunden. | — |
| `DummyStuff/TestScript_PlayerStats.cs` | Manuell aufrufbare Tests/Manipulationen der Spielerwerte; kein automatisiertes Testframework. | S |
| `DummyStuff/TO_DO_List.cs` | Serialisierte TodoItem-Beschreibungen und Erledigt-Flags; keine ausführbare Featureimplementierung. | — |
| `FieldCardSystem/ConditionBlock.cs` | ScriptableObject mit Bedingungsgruppen, InGroup-/GroupConnectors und pure-stat-Merkmal. | — |
| `FieldCardSystem/ConditionItem.cs` | ScriptableObject und Enums für Objekt-, Stat-, Vergleichs- und Triggeroptionen; nicht alle Felder ausgewertet. | — |
| `FieldCardSystem/FieldCard.cs` | ScriptableObject für Artefakt/Falle/Passiv: ID/Bindung, ConditionBlock, Action/Stat/Reverse und Kristall. | — |
| `FieldCardSystem/FieldCardController.cs` | P1-Perspektive: Zustands-/Triggercaches, Condition-Evaluator, drei Feldslots, Trap-/Passivlisten und Final_Check. | S |
| `FieldCardSystem/FieldCardController_P2.cs` | P2-Perspektive mit weitgehend duplizierter Auswertungs-/Lifecyclelogik. | S |
| `FieldCardSystem/FieldCardPlaceHolder.cs` | Slotlebenspunkte (5 bei OnEnable), UI und robuste verzögerte Zerstörungsanforderung an FieldCaster. | P |
| `FieldCardSystem/FigureFieldCardConnector.cs` | CheckConnections und CleanupOrphanedEffects_P1/P2 entfernen Passivbindungen ohne vorhandene Figuren-ID. | S |
| `FieldCardSystem/TrapCardDisplay.cs` | Kristalllebenspunkte, Sortierung und Entfernung der gebundenen Fallenplatzierung. | P |
| `FieldCardSystem/TrapCardHandler.cs` | Erzeugt die sichtbaren Kristalle und vermittelt ihre Zuordnung zur Fallenplatzierung. | S |
| `Figure/ButtonCostColor.cs` | Färbt Aktionsbuttons nach Figuren-Mana vs. Normal-/Special-Anzeigekosten; keine verbindliche Validierung. | P |
| `Figure/ClickableFigure.cs` | P1-Auswahl/Buttons bei Linksklick, Informationen bei Rechtsklick, Hoverfeedback. | P |
| `Figure/Display_Figure.cs` | Kopiert Figure-SO in veränderliche Stats/Flags/Ziele; aktualisiert Anzeige, clampte Basisgrenzen, registriert Passiv. Seit 22.11.2026 optionale Texte `aktuell / maximal` für HP über `showMaxHealthInText` und Load über `showMaxLoadInText`, beide im `Figure_Base_Assets`-Prefab aktiviert; andere Anzeigen behalten standardmäßig nur den aktuellen Wert. `RefreshLoadUI` setzt Text und Füllstand (0–100) beim Initialisieren/Refresh und in jedem `Update`, auch nach Laden oder Bezahlen ohne separaten UI-Refresh. | S/P |
| `Figure/Figure.cs` | ScriptableObject für Figuren- und Basisdefinitionen, Kosten/Stats, Specials, Passiv und Darstellung. | — |
| `Figure/FigureActionLock.cs` | Zählerbasierter Lock je Figur während Aktionen/Specials, keine Zugzahl oder Cooldownregel. | P |
| `Figure/FigureActivationNotifier.cs` | Meldet OnEnable/Disable-Lifecycle an TurnManager und fordert verzögerten Arrayrefresh an. | P |
| `Figure/FigureButtonManager.cs` | Ein-/Ausblendhilfe für Figurenbuttons; kein gefundener Build-Komponentenverweis. | — |
| `Figure/FigureButtons.cs` | Erzeugt/positioniert animierte Aktionsauswahl an Figur; Spielerbesitz und Auswahl bestimmen Sichtbarkeit. | P |
| `Figure/FigureButtonTargeting.cs` | Routet die vier Buttons und T/A/D/S-Hotkeys an Target-, Attack-, Defense- und Specialcontroller. | P |
| `Figure/FigureStat.cs` | Referenzen eines separaten Figuren-Statpanels; optionaler FigureStatsController-Pfad. | — |
| `Figure/FigureStatsController.cs` | Verwaltet getrennte Haupt-/Spiegel-Statpanels, Spritecache und Synchronisierung; keine gefundene Build-Komponente. | — |
| `Figure/StatDisplayHandler.cs` | Aktive figurenlokale Stats-Darstellung, seiten-/namensabhängige Layoutanpassung. | P |
| `GameSystem/ArrayRefresher.cs` | Koordiniert Refresh der duplizierten Figurenarrays in Turn-, Attack-, Special- und Pokersystem. | S |
| `GameSystem/DestroyInfoBoardsOnLeftClick.cs` | Entfernt Informationsfenster bei Linksklick. | S |
| `GameSystem/GameOverController.cs` | Verzögerte HP-Überwachung, einmaliges TriggerGameOver, Zerstörungs-/Kamerasequenz und Ergebnisanzeige. | S |
| `GameSystem/GameProcessController.cs` | Matchintro, Startfiguren, P1-Anfangshand, EndTurnFor_P1/P2 und Ressourcen des nächsten Spielers. | S |
| `GameSystem/GameSessionSettings.cs` | Statische Sitzungseinstellung für optionale Tutorialanzeige, kein Savegame. | — |
| `GameSystem/InformationBoard.cs` | Daten-/UI-Referenzen der Informationsfenster; keine eigene Regelautorität. | P |
| `GameSystem/InformationBoardButton.cs` | Registriert Buttonlistener für Figure- oder NonFigure-Infoboard-Spawn. | P |
| `GameSystem/InformationBoardHandler.cs` | Spawnt und befüllt Infofenster aus Assets; versionsgesicherte verzögerte Datenübergabe. | S/P |
| `GameSystem/EffectFeedbackUI.cs` | Stand 24.11.2026: transparentes Log mit Kartenminiaturen und geordneter, skalierter Karteneinblendung unter GUI-Canvas-P1. Klick öffnet das vorhandene Information Board aus stabilen Kartenassets. Kein Gameplayzustand. | dynamisch |
| `GameSystem/EffectCardPreview.cs` | Ergänzung 23.11.2026: kopiert nur RectTransforms, Images und TMP-Texte der vorhandenen Kartengrafik; keine Karten-/Gameplaykomponenten. | statisch |
| `GameSystem/LoadPaySystem.cs` | PayLoad reduziert Display_Figure-Mana mit Nulluntergrenze; führt selbst keine vollständige Leistbarkeitsprüfung aus. | S |
| `GameSystem/Messagebox.cs` | Feedbackanzeige bei abgelehnten/zu teuren Aktionen. | S |
| `GameSystem/PhysicsRayCastDebugger.cs` | Protokolliert Physiktreffer beim Mausklick; keine Build-Komponentenreferenz gefunden. | — |
| `GameSystem/PlayerBaseController.cs` | Haupt-/Spiegelbasen und gecachte Spielerwerte; Damage/Healing/Loading plus Trigger und UI. | S |
| `GameSystem/StartNewGame.cs` | Reload der aktuellen Szene mit Overlay und pseudo-Ladeablauf; kein gespeicherter Matchrestore. | S |
| `GameSystem/TurnManager.cs` | Seite, Auswahl, Ziele, Frames, Figurenarrays, Actionsperre; Zugwechsel, Deckniederlage und Fallen-Tick. | S |
| `GameSystem/TutorialHintManager.cs` | Sechs kontextuelle, optionale Hinweise mit sitzungsbezogenen Einmalflags. | S |
| `Healing/HealthBarController.cs` | Setzt Healthbar-Füllstand und Statusfarbe. Seit 22.11.2026 pulsiert unter 35 % HP nur der Balken-Alpha zwischen 0,25 und 1 in einem Sekundenzyklus (`Time.unscaledTime`); `Display_Figure.LateUpdate` aktualisiert den Effekt pro Anzeige, `OnDisable` setzt Alpha zurück. Ab 35 % endet das Blinken. HP-Text und Load Bar bleiben unverändert. Statisch geprüft, nicht laufzeitgeprüft. | S |
| `Healing/HealToFigure.cs` | HealingToFigure erhöht HP bis Max-HP, aktualisiert Bars/Feedback und meldet Healingtrigger. | S |
| `Helper/ChildActivityManager.cs` | Schaltet Visuals je nach aktiven direkten Kindern konfigurierter Roots. | S |
| `Helper/ContactShadowAdjustment.cs` | Stellt Größe/Position des Kontaktschattens anhand Ancestor-Namen ein; Retry nach Spawn/Reparenting. | P |
| `Helper/DeactivateTrapP2Button.cs` | Deaktiviert P2-Trap-Informationsbutton anhand Elternkontext; visuelle Geheimhaltung. | P |
| `Helper/DestroyObject.cs` | UI-/Lifecycle-Helfer zum Entfernen eines Objekts, unter anderem Infofenster. | P |
| `Helper/FadeOutImage.cs` | Zeitgesteuertes Ausblenden eines UI-Images. | S |
| `Helper/ForceCanvasCamera.cs` | Weist Canvas-Kamera für korrekte Darstellung zu. | S |
| `Helper/GameSessionEnder.cs` | Quit, Editor-Play-Stop bzw. Rückkehr zur Menüszene; ResetRuntimeState ist Stub. | S |
| `Helper/LayoutRandomizer.cs` | Zufällige Positions-/Rotationsabweichung nach Layout; keine Build-Komponentenreferenz gefunden. | — |
| `Helper/ObjectShaker.cs` | Statischer LeanTween-/Unity-Random-Shake; benötigt keine Szenenkomponente. | — |
| `Helper/ParticleCleaner.cs` | Entfernt beendete Partikelsysteme; unter anderem am EndTurn-Button aufgerufen. | S |
| `Helper/RightClickHandler.cs` | Öffnet Information für Karten, Artefakte und Fallen; benutzt Daten-/Geschwisterzuordnung. | P |
| `Helper/SceneSwitcher.cs` | Lädt Szene per Index/Name nach Verzögerung; Index-Route übernimmt Tutorial-Toggle. | S |
| `Helper/ToggleOnPress.cs` | Konfigurierbare UI-/Aktivitätsumschaltungen bei Eingabe/Buttonpfaden. | S/P |
| `Loading/LoadBarController.cs` | Animiert Figuren-Mana-/Loadbar und Kostenfeedback. | S |
| `Loading/LoadSwap.cs` | Prototyp für Figuren-/Spieler-Manaübertragung samt Ballanimation; Basisbuchung auskommentiert. | S |
| `Loading/LoadToFigure.cs` | LoadingToFigure verändert Figuren-Mana mit 0–100-Grenze, Bar/Feedback und Triggeraufrufen. | S |
| `PokerCard/PokerCard.cs` | Serialisierbarer Datensatz mit ID, Farbe, Rangwert und Sprite. | — |
| `PokerCard/PokerCard_Animation.cs` | Erzeugt Pokerstapel/Flüge pro Seite und schreibt Rangmana nach Ankunft der passenden Figur gut. | S |
| `PokerCard/PokerCard_DB.cs` | Erzeugt statische nominelle 39er-Liste der drei Farben und Ränge 2–14 in Awake. | S |
| `PokerCard/PokerCard_Display.cs` | Wählt Index mit Random.Range(1,39), befüllt Kartenwerte und Grafik. | P |
| `SpecialMove/BaseStatChange.cs` | ChangeStatInteger für ATK/DEF/Aktionskosten; direktes Delta, UI und FX, kein Modifierregister. | S |
| `SpecialMove/SpecialButtonLauncher.cs` | Öffnet alte Special-Auswahl für aktuelle Figur; keine Build-Komponentenreferenz gefunden. | — |
| `SpecialMove/SpecialMove.cs` | ScriptableObject, Effekt-/Animationsdaten und Enums; Stats-Reihenfolge, Kosten und Botbedingungen. | — |
| `SpecialMove/SpecialMoveButton.cs` | Alte A/B-Auswahloberfläche; eigentlicher Ausführungsaufruf im Buttoncallback auskommentiert. | S |
| `SpecialMove/SpecialMoveController.cs` | Seitenkontext, Kosten-/Casterlockprüfung, Spelltrigger und SpawnAndRun mit dynamischen Runnern. | S |
| `SpecialMove/SpecialMoveIntroLauncher.cs` | Cinematische Kamerapositionierung/Rotation/Drift für Specials; keine eigene Regelquelle. | S |
| `SpecialMove/SpecialMoveOngoingRaycastBlocker.cs` | Pollt laufende Specialmarker, sperrt Raycasts und verzögert Freigabe; Präsentationsguard. | S |
| `SpecialMove/SpecialMoveRunner.cs` | Führt Statistik-, Zieh-, Ziel-, Zerstörungs-, Friedhofs- und Animationsschritte aus und wartet auf die jeweilige Auswahl. | — |
| `SpecialMove/GraveyardRecoveryTarget.cs` | Verbindet die Wahl eines Friedhofseintrags mit der Rückgabe an die Hand oder der Wiederbelebung durch den Figurencaster. | — |
| `Targeting/SegmentSequenceAnimator.cs` | Sequenzielles visuelles Hervorheben der Target-Auswahlsegmente. | S |
| `Targeting/TargetingSystem.cs` | Zufallsfarbe, Mana-Zahlung, gegnerische Farbfigur suchen, verzögerte Zielobjektverbindung und Linienanimation. | S |

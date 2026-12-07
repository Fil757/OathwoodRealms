# Implementierungsstatus und technische Befunde

Aktualisierung 05.12.2026: [Arcane Siege](ARCANE_SIEGE.md) ist der einzige Schadensweg gegen Spielerbasen. Direkte Figurenangriffe, Spell-Basisschaden und Spill-Schaden aus älteren Abschnitten entfallen. Einmal pro eigenem Zug; gesamtes Spieler-Mana wird bei Auslösung gebunden, Schaden erst beim Einschlag. Vorhandene Kartentexte mit Basisschaden sind historische Beschreibungen. Konfiguration, Zustände und reproduzierbare Prüfungen stehen im verlinkten Dokument.

## Blargsch-Pilot und Battlefield Preview — 03.12.2026

F0007 ist in der aktuellen SampleScene die P1-Startfigur. SM0007 nutzt in Fassung 2 das gemeinsame, porträtfreie Feld-Intro (0,85 s) und eine erweiterte Essenzraub-Choreografie (3,68 s), zusammen nominal 4,53 Sekunden. Die tatsächliche Figur ist der Fokus von Kamera, Licht und Bildschirmatmosphäre. Drei Energiezüge, Spiralbewegung, Haupttreffer und zwei nachfolgende Druckwellen behalten das ursprüngliche Konzept bei. Die Stats-Liste bleibt unverändert; Regeln lösen nominal bei 3,37 Sekunden aus. Die Abweichung zwischen Beschreibung und Payload (zweimal Heart-Manaentzug, kein Kartenziehen) bleibt erhalten.

In Unity 6000.2.8f1 bestanden abschließend 117 Play-Mode-Checks: zwei P1-Ausführungen, P2, Abbruch im Intro, Abbruch beim Energieentzug und das gemeinsame Intro auf F0008/F0009 mit wirkungslosen Laufzeitkopien der Moves. Gemessene volle Laufzeiten: 4,741 / 4,579 / 4,611 Sekunden. Intro-Anbindung, identische Stage am Übergang, verzögerte Regeln, Payload, Kosten, Lock, Modellpose, Kamera und Entfernen von Energie/Overlay/Licht/Runner bestanden; keine erfassten Errors/Exceptions. Prüfbilder bei 1920 × 1080 wurden visuell beurteilt. Allgemeine Mana-Partikel werden nur beim Essenzraub durch dessen eigene Präsentation ersetzt. Protokoll und Video: `Documentation/BlargschQA_v2`. Die 12 Battlefield-Preview-Checks aus Fassung 1 gelten für den unveränderten Vorschaucode; nicht erneut ausgeführt. Kein vollständiger Standalone-Build oder Hardware-Performancevergleich.

[Anleitung, Konzept, Wiederverwendung und Prüfartefakte](../../../Documentation/BlargschCinematic.md).

Stand: 25.10.2026. Codebasis `91c56beccff18df8577f20e7977a725a097f3168`; Szenen-/Assetstand lokal am Auditdatum. Kürzere Skriptpfade beginnen in `Assets/Scripts/`.

## Aussagegrenzen

„Implementiert“ bedeutet hier **im Quellcode nachgewiesen**, ergänzt um Szenen-/Prefab-Referenzen. Kein System wurde während dieses Onboardings im Play Mode getestet. Vermutete Laufzeitfolgen werden als Risiko bezeichnet. Weder eine vorhandene Datei noch eine Referenz allein beweist einen funktionsfähigen Nutzerpfad. „Nicht gefunden“ bezieht sich auf das untersuchte Projekt, nicht auf mögliche externe Arbeit.

## Feature-Audit

| System | Status | Evidenz / Grenze |
|---|---|---|
| Titelmenü → Demomatch, Quit | Implementiert, Laufzeit ungeprüft | `Helper/SceneSwitcher.cs`, `GameSessionEnder.cs`; UnityEvents in TitleScene; SampleScene Buildindex 1 |
| Intro, Kamera, Board und Anfangsfiguren | Implementiert, Laufzeit ungeprüft | `GameProcessController.RunIntroSequence`, Szene aktiviert Intro |
| Optionale Hinweise | Implementiert, Laufzeit ungeprüft | `TutorialHintManager`, `GameSessionSettings`, TitleScene-Toggle; sechs kontextuelle Hinweise, Sitzungsspeicher |
| Zwei Seiten / Zugwechsel | Implementiert, mit verteilten Guards | `GameProcessController.EndTurnFor_P1/P2`, `TurnManager.SwitchPlayerToOne/Two` |
| HP, Spieler-/Figuren-Mana | Implementiert, eng mit UI gekoppelt | `Display_Figure`, `PlayerBaseController`, `LoadToFigure`, `LoadPaySystem` |
| Vorkonfigurierte Decks, Ziehen, Handlimit | Implementiert, Laufzeit ungeprüft | `PlayerDeck`; zwei ausgewählte 52-Eintrag-Decks, Limit 4 |
| Deckauswahl-API | Teilweise | `SelectDeckSourceNow`; keine belegte vollständige Deckbuilder-Oberfläche oder Deckvalidierung |
| Beschwören / gleichfarbiger Ersatz | Implementiert, Timingrisiken | `FigureCaster.DoCast`, `SpawnAfterReplaceDelay`; keine atomare Slotreservierung |
| Angriff / direkt auf Basis | Implementiert, Validierung lückenhaft | `AttackController.ResolveDefender`, `PerformAttack`, Pending-Angriffe |
| Defense | Implementiert, inkonsistente Kostenrouten | Spielerpfad zahlt, direkte Botroute nicht |
| GuardTokens und direkte Angriffe (01.12.2026) | Beschwörung über den Token-Button kostet 20 Spieler-Mana, maximal zwei je eigenem Zug und sechs auf dem Feld. Spend gibt 10 Mana bzw. 15 HP. Defend blockiert einmal einen normalen Angriff auf eigene Feldfiguren bis zum nächsten eigenen Zug. Der Gegnerklick startet den Angriff direkt. | Im Unity-Play-Mode 22 Prüfungen über die Klickhandler und Angriffskette bestanden. Einschließlich Kosten, Beschwörungslimits, Feldlimit, beidseitigem Token-Block, Ablauf der Verteidigung, Angriff ohne Targeting und Basis-Klick. Bildschirm-Raycasts für die Gegnerwahl und das Menü zusätzlich geprüft. Der Angriffsbutton ist deaktiviert, Targeting bleibt über den bestehenden Button verfügbar und als Angriffsvoraussetzung abschaltbar. Physische Mausklicks sind durch diese Prüfungen nicht vollständig abgedeckt. |
| Dauerhafte Angriffsauswahl und Token-Mehrfachauswahl (01.12.2026) | Hauptfigur bleibt nach Angriffen ausgewählt, Aktionsmenü öffnet beim erneuten eigenen Figurenklick. Tokens werden per Klick zur Gruppe hinzugefügt oder entfernt. Mana, HP und Defend werden auf die Gruppe angewendet. | 24 Prüfungen im Unity-Play-Mode über Klickhandler bestanden. Einschließlich wiederholter Angriffe, Auswahl während Aktionssperren, blockierter Mehrfachangriffe während der Bewegung, Menüöffnung, An-/Abwahl, +30 Mana bzw. +45 HP aus drei Tokens, Defend, Abbruch, Auswahlbereinigung und Zugwechsel. Gruppenanzeige und Auswahlringe im gerenderten Spielbild geprüft. Physische Außenklicks und Tastaturbedienung sind offen. |
| Zufallsziel | Implementiert, P1/P2-Abweichung | `TargetingSystem.RunAutoTargetingForCurrentP1/P2` |
| Specials / Zauber | Gemeinsamer Interpreter implementiert | `SpecialMoveController`, `SpecialMoveRunner`; Draw-Seite und Zielvalidierung problematisch |
| Artefakte | Implementiert, mit Lifecycle-Risiken | `FieldCaster`/`_P2`, `FieldCardController`/`_P2`, `FieldCardPlaceHolder` |
| Figurenpassive | Teilweise korrekt abgesichert | Registrierung vorhanden; Entfernung und Rücknahme nicht konsistent |
| Fallen | Zuordnung zur konkreten Platzierung seit 26.11.2026 implementiert | `TriggerTrapsSimple`, `TrapCardHandler`, `TrapCardDisplay` |
| Friedhof und Rückholung (26.11.2026) | Pro Spieler implementiert und im SpecialMove-Inspector konfigurierbar | `PlayerDeck` verwaltet einzelne Exemplare. `GraveyardRecoveryTarget` prüft Handplatz oder Figurenfarbe bei Auswahl und bei Ausführung. Spieler- und Botpfade wurden mit C#-Testdoubles geprüft. Visuelle Darstellung und Ablauf im Play Mode sind offen. |
| Präsentation bei der Zauberauswahl (26.11.2026) | Gemeinsame schwebende Zaubervorschau, Auswahl-Sound und verknüpfte SpecialMoves beim Öffnen und nach Bestätigung | `SpellSelectionPreview`, `FieldTargetSelectionMenu` und `SpecialMoveRunner`. Skripte mit Editor- und Player-Definitionen kompiliert. Kartenflug, Menüwechsel, Botentscheidung, Layout und verschachtelte Auswahl mit Testdoubles geprüft. Bild und Ton im Spiel sind ungeprüft. |
| Zentrale Aura beim Ausspielen eines Zaubers | Für beide Spieler am Cast-Zeitpunkt des Kartenflugs eingebunden. Das Profil der Zauberkarte steuert Farbe, Größe, AudioClip und Lautstärke des Feldkarten-Effekts `BlueAuraField`. | Karten-, Partikel- und Audioreferenzen statisch geprüft. Darstellung und Klang im Match offen. |
| Special Move zur Kartenzerstörung (26.11.2026) | Im Inspector konfigurierbar und in der SampleScene verdrahtet | `SpecialMoveRunner`, `FieldDestructionTarget`, `FieldTargetSelectionMenu`. C#-Compilerlauf und Prüfung der Szenenreferenzen erfolgreich. 19 isolierte Prüfungen der Auswahl- und Platzierungslogik mit Testdoubles bestanden. Darstellung und Bedienung im Play Mode ungeprüft. |
| Bedingungssystem | Teilweise | Player/Figure unterstützt; Fieldcard/Spellcard und mehrere Trigger/Filter unvollständig |
| P2-Bot | Implementiert, Laufzeit ungeprüft | Gewichtete Zufallsauswahl, MakeSense-Blöcke, Warten/Abwerfen; keine Suchstrategie |
| Karten-/Figureninformation | Implementiert | `InformationBoardHandler`, `RightClickHandler`; überwiegend Asset-/Basiswerte statt aktueller Buffwerte |
| Effektaktivierung / Effekt-Log (23.11.2026) | Im Code ergänzt; Compilerprüfung erfolgreich, Laufzeit ungeprüft | `EffectFeedbackUI`, `EffectCardPreview`; beide Feldcontroller → vorhandener SpecialMove-Runner; Log öffnet vorhandenes Information Board aus SO-Daten. Details am Dokumentende. |
| Sieg/Niederlage/Neustart | Implementiert, Terminalzustand verteilt | `GameOverController`, `StartNewGame`; kein vollständiger Aktionsstopp-Vertrag |
| Audiowiedergabe / Effekte | Implementiert | `AudioManager`, `SoundProfileController/Runner`, Partikel und LeanTween |
| SpecialMove-Editor und modulare Präsentation (29.11.2026) | Edit-Mode-Vorschau, 15 Themen, zwölf Move-Presets, zwei wiederverwendbare Figurenanimationen und native MasterMagicFX-Prefabs mit fünf Soundprofilen | C# für Editor und Player sowie die Asset-Verweise wurden statisch geprüft. Visuelle und akustische Abnahme offen. [Anleitung und Prüfstand](MODULAR_SPECIAL_MOVES.md) |
| Custom-Move-Sequenzen | Geordnete SpecialMove-Referenzen pro Graph- oder Inspector-Element, verschachtelte Folgen und Prüfung zyklischer Verweise | Editor- und Player-Compile-Checks. Reihenfolge, Auswahl und Effekttiming im Match sind ungetestet. [Bedienung](MODULAR_SPECIAL_MOVES.md#ganze-moves-im-custom-graph-verketten) |
| Figuren-Intro bei Custom und Modular | Gemeinsame `FigureCinematicStage` fokussiert die reale Figur mit Kamera, Licht, Randfarbe, Vignette und optional bewegtem Titel. Kein Porträt/Banner. Individuelle Animation und Atmosphäre bleiben bis zum Abschluss verbunden; Startzeit und Skip When Linked bleiben konfigurierbar. | Gameplay geprüft für Blargsch und das gemeinsame Intro auf zwei weiteren Modellen. Nicht sämtliche Custom-/Modular-Sequenzen oder parallele Aktivierungen geprüft. [Bedienung](MODULAR_SPECIAL_MOVES.md#figuren-intro-und-startzeit) |
| Alte Special-Auswahl | Offenbar unvollständig / teilweise ungenutzt | `SpecialMoveButton` existiert in Szene, Aktionsaufruf im Callback auskommentiert; `SpecialButtonLauncher` ohne gefundene Build-Komponentenreferenz |
| Separates FigureStats-Panel-System | Offenbar ungenutzter/optionaler Pfad | Keine direkte Komponentenreferenz in Build-Referenzgraph gefunden; `FigureCaster` ruft nur bei vorhandener Instanz auf. Nicht mit aktivem `StatDisplayHandler` verwechseln. |
| Debug-/Testwerkzeuge | Vorhanden, nicht als Produktfunktion werten | `TestButtons` und zusätzliche Draw/Mana-Buttons in Szene inaktiv; `DummyStuff`, `PhysicsRayCastDebugger` |
| PlayerSideDeckHandling | Stub | `Start` leer |
| CardPlayService ohne Animation | Stub | Nichtanimierter Coroutine-Pfad ohne Cast; Erfolgsmeldung allein ist kein Spielvollzug |
| LoadSwap | Teilweise | Eine Seite der Spieler-/Figuren-Manaübertragung auskommentiert |
| Match-Reset | Teilweise | `GameSessionEnder.ResetRuntimeState` leer; Neustart lädt Szene neu |
| Sammlung, Progression, Deckbuilder | Nicht implementiert gefunden | Keine entsprechende Zustands-/Persistenzschicht oder fertiger Nutzerfluss |
| Netzspiel, Matchmaking, Ranking | Zukunftsziel / nicht implementiert gefunden | Kein RPC-/Transport-/Matchserverpfad; Multiplayer-Center-Paket ist kein Spielnetzcode |
| Speichern, Replay, deterministische Simulation | Nicht implementiert gefunden | Kein serialisierbarer Matchzustand, Seed-/Command-Log oder Replay-Runner |
| Steam-Schnittstelle / Release-Nachweis | Unbekannt bzw. nicht gefunden | Produktziel aus Auftrag; kein Beleg für ausgelieferte Steam-Demo |
| Automatisierte Gameplaytests | Nicht gefunden | Test-Framework-Paket vorhanden, aber keine eigenen NUnit/UnityTest-Suites in untersuchtem Projektcode |

## Priorisierte Befunde

Priorität ist eine technische Einschätzung für spätere Arbeit: **hoch** betrifft Reproduzierbarkeit oder regelrelevante Zustände; **mittel** betrifft eingeschränkte Pfade, Datenqualität und Wartbarkeit. Es handelt sich nicht um bereits im Spiel gemessene Fehlerhäufigkeiten.

### Hoch: Projektstand und Zustandskorrektheit

**H01 — Git deckt nur die Skripte ab.** Das Repository liegt in `Assets/Scripts`, nicht im Unity-Projektroot. Szenen, Karten, Prefabs, Pakete und Editor-Werkzeuge können unabhängig vom geprüften Commit abweichen. Folge: Balancing und Build sind aus dem Remote allein nicht reproduzierbar. Keine Repository-Umstrukturierung vorgenommen.

**H02 — Passivbereinigung ohne garantierte Rücknahme.** `FieldCardSystem/FigureFieldCardConnector.cs`, `CleanupOrphanedEffects_P1/P2`, entfernt fehlende Bindungen direkt aus `ActiveFigureFieldEffect`; es ruft weder den Reverse-Effekt noch eine positionsgleiche Entfernung der parallelen Aktiv-/LastCondition-Flags auf. `EnsureFigureFieldEffectListSize` kürzt nur am Ende. Risiko: ein Bonus bleibt nach dem Entfernen seiner Quelle bestehen oder Zustandsflags werden einer anderen passiven Karte zugeordnet. Das widerspricht der ausdrücklich verlangten rückstandsfreien bedingten Wirkung.

**H03 — Doppelte Seiteninterpretation bei Feld-/Figureneffekten.** `FieldCardController.DetermineFieldcardSideForMove` macht aus erstem Target `Opponent` bereits Runner-Seite P2; der Runner interpretiert `Opponent` danach erneut relativ zu P2. Die P2-Klasse macht das spiegelbildlich. Damit ist der Runnerkontext für solche Payloads vertauscht. Auch ein erster rein visueller Schritt beeinflusst die Wahl. Die SM0016/17/18-Feldeffekte besitzen einen solchen ersten Opponent-Schritt; nachfolgende Self-Schritte beziehen sich dann auf die andere Seite. Fallen umgehen diesen Helper und setzen den Besitzer explizit. Seit 26.11.2026 übergibt `PlayMove` die Statistikperspektive direkt an den Runner. Der neue Zerstörungsschritt verwendet den Kartenbesitzer.

**H04 — Effekt-Deckdraw hat keinen Besitzer.** `SpecialMoveRunner.SM_DrawDeckCards` ruft `PlayerDeck.current.GiveCard` auf. Beide Deckkomponenten schreiben dieselbe statische Referenz in `Awake`. Die zuletzt initialisierte Instanz entscheidet; `Self`/`Opponent` des Schritts ist irrelevant. Die Reihenfolge gleichartiger Awake-Aufrufe ist hier nicht als Spielregel festgelegt. Karten wie Life for Cards und figureneigene Draw-Ketten können dadurch die falsche Seite bedienen.

**H05 — Triggerlebensdauer und verzögerte Prüfung konkurrieren.** `TriggerFigure`/`TriggerPlayer` setzen Werte, fordern einen Check an und löschen Werte im nächsten Frame. `CheckAfterDelay` wartet eine Zeitspanne (Szene 0,005 s; C#-Default 0,1 s). Frame- und Coroutine-Reihenfolge können dazu führen, dass der Check die ursprünglichen Werte nicht mehr sieht. Mehrere Ereignisse werden in denselben Feldern überschrieben statt als einzelne Events gespeichert. Der Heartbeat protokolliert nur. **Laufzeitrisiko**, keine gemessene Ausfallquote. `BaseStatChange.ChangeStatInteger` fordert zudem selbst keinen Bedingungscheck an.

**H06 — Bezahlung und Ausführung sind getrennt.** `DeckCardDisplay.PlaySelfAndNotifyCoroutine` bezahlt vor späterer Payload-/Template-/Zielprüfung in `CastNow`; ein fehlgeschlagener Cast besitzt keinen allgemeinen Refundpfad. Einige Eigentümerentscheidungen verwenden die aktive Seite erst später. Risiko bei Zugwechsel während des Flugs: falscher Kontext oder verlorene Karte/Mana ohne Wirkung. Kein zentraler atomarer Aktionsvertrag.

**H07 — Angriffswiederholung ohne erneute vollständige Prüfung.** `AttackController.EndAttackAndMaybeRunPending` startet einen gespeicherten Folgeangriff; `StartAttackNow` wiederholt die ursprüngliche Mana-/Zielprüfung nicht vollständig. Die Zahlung des ersten Angriffs erfolgt erst beim Hit. Risiko: mehrfach zugesagte Aktionen für dasselbe Mana oder Treffer auf inzwischen ungültige Ziele. Ein gemeinsamer, verbindlicher Turn-/GameOver-Guard fehlt an mehreren öffentlichen Einstiegspunkten.

**H08 — Zuordnung von Fallenobjekt und Fallendaten (am 26.11.2026 im Code korrigiert).** Auslösen, Ablauf und gezielte Zerstörung verwenden die Platzierung des einzelnen Exemplars. Der Spielpfad entfernt den zugehörigen Kristall und den entsprechenden Eintrag in der Besitzerliste. Die Bedienung und Darstellung in der Szene wurden nicht im Play Mode geprüft.

### Mittel: Regeln, Daten und Nebenpfade

**M01 — Bot-Defense ist kostenlos.** `BotRunner.Figure_1_Defend` usw. rufen `AttackController.Activate_Defense` auf. Die Mana-Prüfung existiert, der Abzug liegt aber nur in `Activate_Defense_Current_Figure`. Keine dokumentierte Designentscheidung für diese Ungleichheit.

**M02 — P1/P2 behandeln ein nicht vorhandenes Zufallsziel verschieden.** P1 kehrt vor der Verbindung zurück und kann das alte Ziel behalten; P2/generischer Pfad verbindet null. `TargetingSystem` bezahlt zuvor, eine spätere Auswahländerung kann die Verbindung ebenfalls abbrechen. Ein persistentes Farbziel gemäß der konzeptionellen Beschreibung wird nicht gespeichert.

**M03 — Lebenspunkte beim Artefaktersatz.** `FieldCaster.ReplaceP1_FieldCard` und P2 aktivieren den Platzhalter mit `SetActive(true)`. Ist er bereits aktiv, läuft `FieldCardPlaceHolder.OnEnable` nicht erneut und setzt deshalb nicht auf fünf zurück. Der Ersatzpfad enthält keinen separaten Reset. Risiko: neue Artefakte übernehmen die restliche Lebensdauer eines alten Slots.

**M04 — Summon-Effekt vor Ersatzspawn.** `DeckCardDisplay.CastNow` startet `SPECIAL_B` unmittelbar nach `FigureCaster.Cast`. Bei belegtem Farbslot arbeitet der Caster aber über eine verzögerte Ersatzroutine. Der Effekt gehört deshalb zeitlich nicht zuverlässig zum tatsächlichen Erscheinen der neuen Figur. Mehrere gleichzeitige Casts sind nicht durch Slotreservierung koordiniert.

**M05 — Pokerverteilung und Szenenreset.** `PokerCard_Display.ShufflePokerCard` nutzt `Random.Range(1,39)`: Heart 2 (Index 0) wird nie gewählt. `PokerCard_DB.Awake` fügt der statischen Liste Einträge ohne Clear hinzu; bei wiederholter Szeneninitialisierung kann die Liste wachsen. Die Auswahl bleibt zugleich auf feste Indizes begrenzt. Kein Seed-/Replayvertrag.

**M06 — Abwerfen kann die falsche Spiegelkarte entfernen.** `DeckCardSystem/RemoveCard.cs` entfernt auf der Gegenseite das erste Kind. Anders als der Spielpfad verwendet dieser Pfad nicht durchgehend die konkrete Twin-Zuordnung. Rückgabe ins Deck sucht zudem über Objektnamen statt eindeutige Karteninstanz-IDs.

**M07 — Statänderungen und Rücknahme sind nicht algebraisch zuverlässig.** `Display_Figure.Update` erzwingt ursprüngliche ATK/DEF-Untergrenzen und Kostenobergrenzen. `BaseStatChange` arbeitet mit direkten Deltas und Nullclamps. Ein separater Reverse-Payload ist daher kein garantiertes Inverses bei mehreren Quellen, Clamps oder inzwischen ersetzten Zielen. Es gibt keine Modifier-ID mit Quelle, Dauer und gebundenem Ziel.

**M08 — Unvollständige Bedingungsoptionen.** `FieldCardController.EvaluateGroup` unterstützt nur Player/Figure. ByHolder-Filter werden ignoriert; `Player_Variant.Any` fällt praktisch auf Self zurück. `Figure_Trigger.Takes_Unloading` ist nicht ausgewertet. Bool-Figurentrigger lesen `Figure_Value_Bool`, nicht das separate Trigger-Boolfeld. `Player_GetsTurn` hat keine gefundenen Aufrufer im Projekt; für Makes_SpecialMove fehlt ein entsprechender öffentlicher Emittierungspfad. Zu kurze nichtleere GroupConnectors lassen zusätzliche Gruppen unberücksichtigt.

**M09 — Dateneffekte weichen von Beschreibung/Benennung ab.** Healing Heart C/D beschreiben +30/+40 HP, ihre verknüpften Moves enthalten jeweils +20; die Karten kosten dennoch 25/33 Spieler-Mana. F0021 Club Master Helios referenziert den Summon-/Passivkomplex von F0019, einschließlich Bindung an F0019 und Selbst-Kills für Heart/Club; ein Copy-Paste-Fehler ist eine plausible, nicht bestätigte Interpretation. SM0002 enthält einen Figuren-HP-Schritt ohne Farbe, der deshalb kein Figurenziel findet. Weitere Payloads haben von ihren Dateinamen abweichende Werte; der Katalog zeigt die serialisierten Anweisungen.

**M10 — Kostenwerte können auseinanderlaufen.** `FIGURE_COST_SPC` wird von UI/Bot verwendet; gezahlt wird `SPECIALMOVE_LOAD_COST`. `FIGURE_COST_CAST` ist nicht der vom Deckpfad abgebuchte Betrag. Die mehrfachen Werte sind keine automatisch synchronisierte Quelle.

**M11 — Spielende ist keine überall verbindliche Phase.** HP wird nach sechs Sekunden Startwartezeit über gecachte Basiswerte geprüft, P1 vor P2. Gleichzeitige Niederlage ergibt damit P1 als Verlierer. Deckniederlage wird im TurnManager entschieden, nachdem GameProcess bereits Ressourcen für den anderen Spieler gestartet hat. Das GameOver-Flag schützt die Präsentationssequenz, ist aber kein universeller Guard aller Aktionen/Coroutines. Die beabsichtigte Behandlung ausstehender Effekte bleibt unklar.

**M12 — Altpfade suggerieren Funktionen.** `actions_perTurn` unbenutzt; `PlayerSideDeckHandling.Start` leer; `SpecialMoveController.Play_FigureFromDeckCard` Stub; `CardPlayService`-Pfad ohne Animation ohne Wirkung; `SpecialMoveButton`-Aktionscallback auskommentiert; `GameSessionEnder.ResetRuntimeState` leer. `LoadSwap` bucht nur die Figurenseite und keinen korrespondierenden Basisbetrag. Nicht stillschweigend als fertige Features verwenden.

**M13 — Initialisierung und laufende Draws.** Deckvorlagen werden in Awake gecacht, das aktive Deck in Start gewählt. Der Direktstart wartet einen Frame, bevor er Startfiguren setzt und die P1-Hand aus dem gewählten Deck auffüllt. Abbruch wegen voller Hand kann die abschließende Draw-Trigger-Meldung überspringen. Ein schon gestarteter Pokerflug hält Zielreferenzen, die währenddessen ersetzt werden können.

**M14 — F0019-Passiv verwendet denselben Kill-Move in allen drei Reaktionsfeldern.** `FieldEffect - SM0019.asset` referenziert `SM0019 - FieldAction.asset` als Action, StatChange und ReverseStatChange. `Final_Check` behandelt bei Figurenpassiven beide vorhandenen Pfade: beim Eintritt können zwei Runner derselben Kill-Kette entstehen, beim Austritt ein weiterer als vermeintlicher Reverse. Die gemeinsamen Self-Heart-/Self-Club-Kills stellen keine Rücknahme einer Statänderung dar. Folgen überlappender Kill-Routinen sind zur Laufzeit zu prüfen; die Assetreferenzen sind nachgewiesen.

## Abweichung vom Auftrag als Regeldokument

Nicht jede Abweichung ist ein Fehler: Deckleere als Niederlage, Spill anhand Ziel-ATK, dauerhafte Defense, fünf Artefaktaktivierungen und dreizügige Fallenlebensdauer waren im Auftrag nicht abschließend spezifiziert. Sie sind nun als Istverhalten dokumentiert und benötigen eine Sollentscheidung. Die Zielrepräsentation als Objekt, verlorene Passivbereinigung und uneinheitliche Aktionskosten betreffen dagegen ausdrücklich beschriebene Erwartungen oder interne Konsistenz. Keine dieser Regeln wurde im Audit geändert.

## PvP-Bereitschaft

Die aktuelle Struktur trägt eine lokale Demo, aber noch keinen belegten autoritativen Online-Spielablauf. „Autoritativ“ würde hier eine Instanz bedeuten, die zulässige Aktionen und den verbindlichen Matchzustand festlegt.

| Voraussetzung | Aktueller Befund | Konsequenz für spätere Planung |
|---|---|---|
| Serialisierbarer Matchzustand | GameObjects, Componentwerte, Transform-Kinder und parallele Listen | Es fehlt ein vollständiger Zustand mit stabilen Spieler-/Karten-/Effektinstanz-IDs. |
| Reproduzierbare Übergänge | Coroutines, WaitForSeconds, Hit-/Tween-Callbacks, Update-Clamps | Gleiche Eingaben garantieren noch keinen unabhängig von Framerate/Präsentation identischen Ablauf. |
| Zufall | Globales `UnityEngine.Random` auch für FX/Layout | Seed allein reicht nicht, wenn visuelle Aufrufe dieselbe Sequenz verbrauchen. |
| Aktionsvalidierung | Über UI, Controller und Bot verteilt | Serverprüfung von Besitzer, Phase, Kosten, Ziel, Wiederholung und Spielende fehlt. |
| Verborgene Informationen | Vollständige Hand-/Trapdaten beider Seiten lokal | UI-Verdeckung ist kein Vertraulichkeitsmodell für einen gegnerischen Client. |
| Ereignisordnung | Frameflags, coalesced Checks, parallele Runner | Verbindliche Reihenfolge von Schaden, Tod, Summon, Trap und Reverse fehlt. |
| Regel-/UI-Trennung | Szenennamen und Animationsabschluss bestimmen Spielwirkung | Ein reiner Server-/Replaypfad kann die Regeln nicht einfach ohne Szene ausführen. |
| Transport / Synchronisierung | Kein implementierter Netzwerkpfad gefunden | Weder Remote Play noch eine Netzpaketinstallation beweist synchronisierte oder manipulationsgeschützte Matches. |
| Reconnect / Replay / Audit | Keine Matchsnapshots oder Command-/Eventhistorie | Wiederherstellung und Fehlerrekonstruktion sind nicht vorgesehen. |

Das sind dokumentierte Anforderungen und Grenzen, kein im Onboarding ausgeführter Architekturumbau. Vor einer Technologieentscheidung sollten Turn-/Effektsemantik, vollständige Versionierung und Zustandsverantwortung geklärt werden.

## Durchgeführte und ausstehende Verifikation

Durchgeführt: Git-/Remote-/Upstream-Inspektion und Fast-forward, Inventar und Quelltextanalyse aller eigenen Gameplaybereiche, Paket-/Buildkonfiguration, GUID-Auflösung lokaler Assets, direkte Szenenkomponenten und transitiver Prefab-/Assetgraph ab beiden Build-Szenen, Prüfung von DeckCard-Prefab-Overrides für die beiden Decklisten und Inventarisierung aller relevanten ScriptableObjects. Drittanbieter-Implementierungen, generierte Projekte und Caches wurden nicht zeilenweise auditiert.

Die Assetauswertung verwendet Unity-YAML-Felder und GUID-/fileID-Verweise; sie ist kein Unity-Importer und beweist nicht, dass jedes Objekt im Play Mode erreichbar ist. Inaktive Bibliotheken bleiben im Referenzgraphen sichtbar. Dynamisch erzeugte Runner und statische Services benötigen keine direkte Szenen-Komponentenreferenz.

Unity 6000.2.8f1 ist lokal installiert; es wurde kein Editorprozess gestartet. Kein Build, Compilerlauf oder Play-Mode-Test wurde ausgeführt. Eine installierte Test-Framework-Abhängigkeit ist kein Nachweis eigener Tests. Nicht-Dokumentationsdateien wurden nach dem Fast-forward per SHA-256-Baseline gegen spätere Auditänderungen geprüft; Details zum abschließenden Ergebnis stehen am Ende dieser Datei.

Für einen gesonderten Laufzeittestauftrag sind folgende Fälle besonders aussagekräftig:

1. Reiner Start von TitleScene, beide Anfangshände, erster P1-/P2-Ressourcenfluss und Neustart derselben Szene.
2. Derselbe Angriff mit/ohne Defense; Schaden ober-/unterhalb Ziel-ATK; Spell-Schaden und direkter Kill.
3. Zwei angeforderte Angriffe vor erstem Hit, Zielzerstörung während Flug sowie Zugende während Kartenspiel.
4. Beide Spieler ziehen über denselben SpecialMove; fehlende Zielfarbe; P1/P2-Neuzielwahl bei bereits vorhandenem Ziel.
5. Passive aktivieren, Quellfigur ersetzen/killen, mehrere Passivlisten-Einträge entfernen; Boni und Flags beobachten.
6. Feldkarte in belegtem Slot ersetzen; SM0016/17/18-Seiten prüfen; letzte Aktivierung und Reverse nach Ablauf prüfen.
7. Zwei unterschiedliche Fallen mit verschiedenen Restlebenspunkten; eine auslösen, danach andere ablaufen lassen; Daten-/Kristallidentität prüfen.
8. Gleichzeitiger tödlicher Schaden, letzte Deckkarte bei noch voller Hand, gestarteter Bot beim Spielende.

Diese Szenarien sind Prüfempfehlungen, keine behaupteten Testergebnisse.

### Abschlussprüfung dieses Onboardings

- `HEAD...origin/main`: 0 lokale und 0 entfernte Zusatzcommits nach Fetch/Fast-forward.
- Arbeitsbaumänderungen im Repository: ausschließlich das neue `AGENTS.md` und die sechs `docs/*.md`; alle uncommitted. Zusätzlich liegt ein Markdown-Einstieg im Unity-Projektroot außerhalb von Git.
- SHA-256-Abgleich der nach dem Pull erfassten 1.098 Dateien unter Scripts, Editor, ScriptableObjects, Scenes, Prefabs, ProjectSettings und Packages: keine geänderten oder fehlenden Dateien, keine neuen Nicht-Dokumentationsdateien in diesen Bereichen. `.git`, Dokumentation und AGENTS wurden vom Vergleich ausgenommen.
- Zusätzlicher Scan aller übrigen `.asset`-Dateien unter Assets: keine weiteren Assets mit eigenen Gameplay-Skripttypen außerhalb der katalogisierten Datenordner gefunden.
- Skriptinventar: alle 102 eigenen C#-Dateien enthalten; beide aufgelösten Decklisten summieren sich auf 52. Dokumentationspfade und lokale Markdownverweise geprüft. `git diff --check` ohne Befund; neue Dokumente zusätzlich auf Whitespace/Konfliktmarker geprüft.
- Kein Commit, kein Build und kein Laufzeittest. Die beiden durch den autorisierten Fast-forward eingegangenen Quellcodeänderungen gehören zur Remotehistorie, nicht zu eigenen Implementierungsänderungen dieses Audits.


## Effektfeedback im Code · Stand 24.11.2026

Die Feldcontroller melden gestartete Artefakt-, Figuren- und Falleneffekte für P1 und P2. Jeder zugehörige SpecialMove-Runner vergibt beim Start über seinen Callback genau eine Anzeige für einen Move mit Regelbefehlen. Das passiert nach der Prüfung auf eine leere Schrittliste und vor dem ersten Schritt. Dadurch erhält die Quelle ihre Nummer vor einem von ihr verursachten Folgeeffekt. Zwei getrennt gestartete Moves derselben Karte bleiben zwei Ereignisse. Bedingungsprüfungen, Platzieren einer Falle und Moves ohne Spielbefehl erzeugen keinen Eintrag.

Die gemeldete Aktivierung bedeutet, dass die Karte ihren Effekt gestartet hat. Die Kurzbeschreibung verwendet die Schritte des konfigurierten Moves und dessen Zielperspektive. Ob später ein bestimmtes Ziel noch existiert oder die HP-/Managrenze greift, entscheidet der vorhandene Runner. Beispielsweise kann eine ausgelöste und verbrauchte Falle einen Eintrag erhalten, auch wenn eine ihrer Zielfiguren fehlt. Beim nächsten UI-Update erscheinen die neuen Einträge oben. Die mittigen Vorschauen laufen unabhängig davon vom ältesten zum jüngsten Ereignis.

### Angriff als Auslöser

Alle vier Fallen im Kartenkatalog und die Passiven von Braccius, Thrakun und Rokkar verwenden einen gegnerischen Figurenangriff als Teil ihrer Bedingungen. Beide Feldcontroller behalten jede Angriffsmeldung bis zu einer eigenen Auswertung einschließlich Fallenauswahl. Danach löschen sie das Angriffssignal. Zwei aufeinanderfolgende Angriffe derselben Figur können dadurch jeweils eine Aktivierung auslösen. Läuft schon eine Fallensequenz, wartet das ausstehende Angriffssignal auf die nächste verfügbare Auswertung. Die übrigen Bedingungen (z. B. aktive Figurenfarben) werden wie bisher zum Prüfzeitpunkt ausgewertet. Die in H05 beschriebenen Zeitrisiken für andere kurzlebige Trigger sind davon getrennt.

Der Connector prüft registrierte Figurenpassive anhand der tatsächlichen Quellfigur. Das betrifft insbesondere Aureum und Helios, die denselben FieldCard-Payload verwenden. Beim Entfernen werden die Aktivmerker am passenden Listenindex entfernt. Die Frage der Rücknahme bereits gewährter Statboni aus H02 bleibt offen.

### Darstellung und Bedienung

- Das transparente Log ist am linken Rand von `GUI-Canvas-P1` verankert, oberhalb der P1-Basis. Es umfasst höchstens 280 × 470 Einheiten bei einer Referenzauflösung von 1600 × 900, maximal 18,5 % Breite und 54 % Höhe. Mit dem ersten Eintrag erscheint das Log aufgeklappt. Ein Klick auf die Überschrift „Effektlog“ klappt die Liste zu oder wieder auf. Zugeklappt empfängt nur die Überschrift Zeigereingaben. Neue Ereignisse werden weiter erfasst und behalten den gewählten Klappzustand bei.
- Jede Zeile zeigt eine gerahmte Kartenminiatur, eine Meldung wie „Feldeffekt aktiviert – Spade Club Bond“ und darunter den Besitzer und die Effektbeschreibung. Die Texthöhe richtet sich nach dem tatsächlichen Umbruch. Nach 80 Einträgen fällt die älteste Zeile heraus. Ein Klick öffnet die vorhandenen Board-Prefabs über die gespeicherten Kartenassets, auch nach dem Entfernen der Karte.
- In der `SampleScene` liegen die Vorschauparameter am Objekt `SpecialMoveController` unter **Karteneinblendung**. `Start Scale` und `End Scale` reichen von 0,05 bis 10. Der Wert 1 entspricht der Vorschaugröße von maximal 330 × 420, der Wert 10 dem Zehnfachen. Bei hohen Werten reicht die Karte über den Bildschirmrand hinaus. `Start Screen Position` gibt den Startpunkt relativ zum Bildschirm an. (0, 0) ist links unten, (1, 1) rechts oben. Der Standard (0,5 / 0,5) liegt in der Mitte. Während des Einblendens wandert die Karte zur Mitte.
- Die große Vorschau verwendet die Spriteform der Artwork-Maske als unsichtbare Schablone mit voller Deckkraft. Damit übernimmt die Maske beim Fade nur die Transparenz des Overlays. In `DeckCard.prefab` beträgt die eigene Deckkraft des Maskenbildes 1/255.
- Die Karte bewegt sich über die gesamte Anzeigedauer von `Start Scale` zu `End Scale`. Während der Haltezeit bleibt die Deckkraft konstant. Die Endgröße wird am Ende des Ausblendens erreicht. `Fade Out Rise Percent` legt die Aufwärtsbewegung beim Ausblenden als Anteil der Bildschirmhöhe fest. Die Vorgabe ist 2 %, bei 0 % bleibt die Karte während des Ausblendens vertikal an derselben Position.
- Bei wartenden Folgeeffekten läuft die aktuelle Animation ab ihrer erreichten Größe und Deckkraft beschleunigt zu Ende. Pro Karte sind dafür bis zu 0,12 Sekunden vorgesehen, bei größerem Rückstand entsprechend weniger. Pro Bildwechsel erscheint höchstens eine neue Karte. Die letzte Karte der Kette verwendet halbierte Zeiten mit Obergrenzen von 0,10 Sekunden zum Einblenden, 0,18 Sekunden zum Halten und 0,10 Sekunden zum Ausblenden. Alle Zeiten laufen unabhängig von der Zeitskalierung des Spiels.

### Dateien und Verifikation

`GameSystem/EffectFeedbackUI.cs` und `EffectCardPreview.cs` erzeugen Log, Miniaturen und Overlay. `SpecialMoveController.cs` und `SpecialMoveRunner.cs` übergeben den Start der Effektsequenz. Die beiden Feldcontroller, `FigureFieldCardConnector.cs` und `Display_Figure.cs` liefern die Quellidentität. `InformationBoardHandler.cs` zeigt die stabilen Karteninformationen an.

Statisch mit der lokalen SampleScene abgeglichen wurden alle drei Artefakte, vier Fallen und fünf Figuren mit Feldeffekt in der Kartenbibliothek. Ihre Artwork-Referenzen sind gesetzt und ihre zwölf unterschiedlichen Move-Assets enthalten Regelbefehle. Der C#-Compilerlauf verwendet die vorhandenen Unity-Assemblies. Für die SampleScene ist nach dem Skriptimport keine manuelle Verdrahtung erforderlich. Die Änderungen vom 24.11. wurden ohne Editorstart, Play Mode oder Laufzeittests geprüft. Darstellung, Klick, Scrollen und Kettenaktivierungen sind für diese Fassung noch nicht im laufenden Spiel bestätigt.

## Game Feel und visuelle Rückmeldung am 29.11.2026

Statische Bestandsaufnahme der aktuellen SampleScene, Kartenvorlage und Aktionspfade. Die Zeiten sind konfigurierte Animationszeiten. Frametakt, Coroutine-Wechsel und kartenabhängige Effekte beeinflussen die sichtbare Dauer.

| Bereich | Befund vor der Änderung | Umsetzung |
|---|---|---|
| Hand und Kartenflug | Die Handsortierung dauerte 500 ms und konnte nach dem Umhängen weiter auf die fliegende Karte schreiben. Original und Zwilling starteten beide Flugton und Weltpartikel. | 230 ms Handsortierung, die beim Verlassen der Hand beginnt. Der Kartenflug folgt einem Bogen mit leichter Neigung. Flugton und Landestaub starten einmal. Hinflug, Halt und Landung dauern zusammen 365 ms statt 540 ms. |
| Angriff und Treffer | 400 ms Ausholen standen 20 ms Vorstoß gegenüber. Schon beim Treffer begann der Rückweg. Der Standardshake dauerte 750 ms. | 180 ms Ausholen, 75 ms beschleunigter Vorstoß und 35 ms Halt der Angreiferpose. Schaden, vorhandener Trefferton und ein gerichteter 2D-Strich mit der vorhandenen Slash-Textur fallen auf den Kontakt. Der Rückweg überlappt das Ausschwingen. Der Standardimpuls hat Amplitude 9 statt 5 und klingt in 190 ms ab. |
| Beschwörung und Basis | Beim Figurenersatz konnte der Beschwörungston beim Ausspielen und erneut beim Erscheinen erklingen. Basis und Spiegel lösten dasselbe Welttrefferfeedback aus. | Der Beschwörungston folgt dem tatsächlichen Spawn. Das anschließende Familienritual ist unten beschrieben. Bei Basisschaden erhalten beide Ansichten ihr Wertefeedback und teilen sich einen Welteffekt. |
| Zugbeginn und Atmosphäre | Die Kamerafahrt dauerte 3 s. P1-Pokerkarten hielten nach dem Stapeln 850 ms. Schwebende Kristalle mit gleicher Geschwindigkeit bewegten sich synchron. | Kamerafahrt 1,35 s, Poker-Haltezeit 250 ms und schnellerer Einstieg des Zugbanners. Schwebende Objekte variieren Phase und Wellenform. Figuren-Mana wird weiterhin bei Ankunft der Pokerkarte gutgeschrieben, bei P1 entsprechend früher. |

**Handkarten.** Ein jadegrüner Rand zeigt eine spielbare Karte. Beim Drücken oder bei UI-Auswahl wechselt er zu Gold. Bei fehlendem Mana, gesperrter Hand, Botzug oder Spielende erlischt er. Die Anzeige verwendet die Spielerbasis und `PlayerLoadCost`, die vorhandenen Caster-Prüfungen und die UI-Sperren. Die Botbewertung der taktischen Zweckmäßigkeit spielt dabei keine Rolle. Der hohle Rand folgt dem sichtbaren Kartenrahmen und lässt Artwork, Text und Raycasts frei. Nur offene P1-Handkarten erhalten das zusätzliche Mesh. Farben, Pulsfrequenz und Flugkurve liegen in `CardFlightConfig`.

**Prüfung.** Der Assetabgleich erfasste die 56 Einträge des P1-Demodecks und die 52 des P2-Demodecks mit insgesamt 47 verschiedenen Kartenassets. Geprüft wurden Typdaten, Rahmen, Klickbindung, Handsperre sowie Kamera- und Texturreferenz. Unity-Roslyn übersetzte die Laufzeitskripte mit Editor- und Windows-Player-Defines sowie die Editor-Skripte. Beim Player-Check fehlte der im lokalen Cache verzeichnete generierte Visual-Scripting-AOT-Stub. Ein Player-Build, ein Play-Mode-Test und eine Framezeitmessung stehen aus.

**Für die Sichtprüfung in Unity.** Erst eine Karte exakt zum verfügbaren Mana spielen, dann den Rand der übrigen Handkarten beobachten. Botzug, Auswahlfenster und Rückkehr aus dem Friedhof einbeziehen. Für das Treffertiming einen verteidigten Figurentreffer, einen tödlichen Treffer und einen direkten Basistreffer vergleichen. Die Passung von Slash und 3D-Modell sowie die Stärke des Shakes bei rascher Trefferfolge sind visuell zu beurteilen.

**Weitere Optimierung.** Die Zielwahl koppelt ihre Auswahlgrafik und die spätere Zielverknüpfung an getrennte Timer. Vor einer Verkürzung beide Zeitpunkte gemeinsam messen. Für häufige Effektketten im Profiler zuerst Partikelinstanzen, ihre Lebensdauer und Canvas-Neuaufbauten messen. Die vorhandenen modularen Spezialsequenzen bieten bereits Ringe, Auren und Projektile für besondere Aktionen.

### Figurenbeschwörung in der SampleScene

Die bisherige Sternaura aus Partikelslot 9 begleitete ein sofort sichtbares Modell. Beide Klangakzente starteten im selben Frame. Jetzt zeichnet sich beim tatsächlichen Spawn ein Siegel auf dem Brett. Es richtet sich radial zur Brettmitte aus und klingt am Rand der Spielfläche ab. Aus dem Siegel steigen Lichtstreben auf. Eine marmorierte Leuchtkante legt das Figurenmodell von unten nach oben frei. Nach rund 0,50 s erscheint seine ursprüngliche Oberfläche. Gleichzeitig setzen Schlagklang, Kameraimpuls und die nach außen laufende Bodenwelle ein. Die Siegelchoreografie dauert in der Vorgabe 0,82 s und läuft parallel zur Spielaktion.

| Familie | Bodensiegel | Räumliche Form |
|---|---|---|
| Heart | Rosette mit sechs Blattfenstern in Karmin und Gold | Sechs gewölbte Lichtstreben |
| Spade | Drei Lanzenspitzen mit Mittelgrat in Violett und Silber | Drei nach oben zusammenlaufende Kanten |
| Club | Verflochtene Ranken mit Knospen in Grün und Bernstein | Drei um die Figur gedrehte Lichtfäden |
| Diamond | Überlagerte Vierecke mit Facettenschliff in Eisblau und Gold | Vierkantiger Kristallumriss |

Das Beschwörungsprofil steuert Motiv, Wappentextur, Farben, Intensität, Größe und Drehung je Familie sowie die Gesamtdauer. Neue Figuren derselben Familie verwenden das Profil über `FIGURE_TYPE`. Für Diamond gibt es unter den 22 regulären Figurenassets derzeit kein Modell dieser Familie. [Beschwörungsprofil](../../Materials/Summoning/Oathwood%20Summoning.asset) · [Separat gerenderte Siegelvorschau](../../../Documentation/FigureSummonSeals.png)

**OWR-003, 06.12.2026.** Der Materialisierungszeitpunkt bei 61 % der Siegeldauer bleibt der Bezugspunkt für Klang und visuelle Effekte. Der Shake nutzt den vorhandenen Canvas-Versatz und klingt standardmäßig über 0,65 s ab. Aktive Treffer- und Duellimpulse sowie Arcane Siege haben Vorrang. Bodenstaub entsteht in der Brett-Ebene um den Figurenfuß und verblasst am Brettrand. Eine kurze Lichtkante betont die vorhandene Bodenwelle. Die drei Ergänzungen lassen sich im Asset `Oathwood Summoning` einzeln abschalten und zeitlich einstellen. Das Siegelmesh enthält auch die Staubflächen. Dadurch benötigt der Staub weder ein Partikel-Prefab noch einen weiteren Renderaufruf. Beim Entfernen der Figur endet ihr laufender Shake zusammen mit dem Ritual.

Im Play Mode der SampleScene bestanden 23 Prüfungen ohne Laufzeitfehler. Geprüft wurden beide Feldseiten, Ersatzbeschwörung, vorzeitiger Abbruch, Schalter, Materialrückgabe, Shake-Priorität und Rückkehr zur Ausgangsposition. Standbilder aus dem Gameplay zeigten Lichtkante und Staub am Sockel. Ein separater Player-Build und ein Hörtest stehen aus.

`FigureCaster.DoCast` startet die Darstellung nach dem vorhandenen Layoutschritt. Das deckt Karten, Startfiguren, Ersatz und Wiederbelebung ab. Nur die Renderer der instanzierten Miniatur erhalten vorübergehend das Materialisierungsmaterial. Das Ritual gibt die belegten Materialplätze auch bei vorzeitigem Entfernen der Figur frei. Das prozedurale Siegelmesh wird zwischen Beschwörungen geteilt. Szenen ohne passendes Profil oder Brettmesh verwenden den bisherigen Partikelpfad.

**Prüfung.** Die Referenzkette von der SampleScene bis zu Brettmesh, Profil, beiden URP-Shadern und vier Symboltexturen sowie die Modellreferenzen der 22 Figurenassets wurden statisch abgeglichen. Beide Vertex- und beide Fragmentprogramme kompilierten für Direct3D 11. Ein separater Offscreen-Test zeichnete die vier Siegel in fünf Phasen und prüfte die fortschreitende Freilegung auf einer Testfläche. Der C#-Compilerlauf für Editor und Windows-Player war erfolgreich. Beim Player-Check war der im Cache verzeichnete generierte Visual-Scripting-AOT-Stub ausgenommen. Unity-Import, Play Mode, finaler Kamerawinkel und Klangmischung wurden hier nicht getestet.

Beim Sichttest sind die Lesbarkeit zwischen drei benachbarten Figuren, die Höhe der Lichtstreben an breiten und schlanken Modellen sowie der Übergang zum Originalmaterial besonders aussagekräftig. Für Timing und Abbruch bieten sich der gleichfarbige Ersatz und eine unmittelbar nach ihrer Beschwörung entfernte Figur an.

### Standardangriff zwischen zwei Figuren

Der frühere Vorstoß legte in der SampleScene in jeder Zielrichtung 400 Einheiten zurück. Im Figurenduell bestimmt die Ausdehnung beider Miniaturen die nahe Zielkante. Der Angreifer holt über die Schulter aus, hebt sich in einem Bogen und kippt beim Kontakt nach vorn. Die Anflugseite wechselt zwischen Duellen. Der Kontaktschatten folgt der Bewegung auf dem Brett. Stats und HP-/Mana-Anzeige folgen der räumlichen Verschiebung und behalten ihre Ausrichtung. Bei einem kurzen Vorstoß überbrückt die gemalte Schlagspur die Reststrecke zum Ziel.

| Kontakt | Sicht- und hörbare Reaktion |
|---|---|
| Treffer | Kupferfarbener Schnitt mit heller Schneide. Die getroffene Miniatur kippt in Schlagrichtung und federt zurück. |
| Vollständige Parade | Zwei stahlblaue Bögen fangen den Hieb ab. Ein eigener Blockklang setzt am Kontakt ein, der Angreifer federt seitlich zurück. |
| Treffer durch die Deckung | Eine Schnittspur durchbricht den Paradebogen. Der Rückstoß des Verteidigers fällt geringer aus als bei einem offenen Treffer. |
| Tödlicher Treffer | Der goldene Schnitt gabelt sich und klingt am Kontaktort aus, auch nach dem Entfernen der Figur. Die bestehende Todessequenz übernimmt Klangfundament und Kameraimpuls. |

Das Duell verwendet die Zeiten des AttackControllers. In der SampleScene liegt der Kontakt nach nominell 180 ms Ausholen und 75 ms Vorstoß. Nach 35 ms Kontakthalt laufen die Rückkehr an den Feldplatz (120 ms) und das Ausschwingen (180 ms) parallel. Beide Spielerseiten verwenden denselben Ablauf. Die Schadensroutine liefert Verteidigungszustand, wirksamen Schaden und verbleibende HP an die Präsentation. Basisangriffe laufen über die bisherige Angriffsanimation. Spezialschaden verwendet weiterhin das allgemeine Trefferfeedback.

**Einstellungen am AttackController, Stand 30.11.2026**

| Inspector-Feld | Wirkung im Figurenduell |
|---|---|
| Windup Distance P / Windup Up Lift P | Rückzug ab Ruheposition und Z-Versatz beim Ausholen. Die Szenenwerte sind 250 und −30 Bretteinheiten. Zuvor war der Rückzug auf 18 % des Zielabstands begrenzt. |
| Punch Distance P / Duel Stop At Target | Vorstoßweite ab Ruheposition. Standardmäßig stoppt die Miniatur spätestens an der Zielkante. Bei ausgeschaltetem Zielstopp nutzt sie überschüssige Reichweite nach dem Kontakt zum Durchziehen. Eine vollständige Parade lenkt sie an der Zielkante zurück. |
| Duel Arc Width | Seitlicher Versatz des Kurvenkontrollpunkts. 0 ergibt in der Brettansicht einen geraden Anflug. |
| Face Z Offset Deg / Tilt Forward X, Y, Z P / Tilt Near Zero X, Y, Z P | Ausrichtung zur Ziellinie, Neigung beim Ausholen und Neigung am Kontakt. |
| Overshoot Tilt / Wobble | Gegenneigung während der Rückkehr sowie Amplitude, Zyklen, Dämpfung und Dauer des anschließenden Ausschwingens. Das Ausschwingen kann die Rückkehr überdauern. |

Beim gemeinsamen Figuren-Prefab trägt `Model` den Kontaktschatten und die Gruppe `Health_Load`. `Stats` liegt neben `Model`. Der Duellpfad verschiebt `Model` parallel zum Brett und verwendet für beide Anzeigen die am `StatDisplayHandler` hinterlegten Gruppen. Eine separate Simulation des Bewegungsskripts mit nachgebildeter Transform-Hierarchie prüfte in 96 Kombinationen Ausholweite, Vorstoß, Winkel, Schattenprojektion, beide Anzeigen und die Rückstellung nach Abschluss und Abbruch. Die Darstellung im laufenden Spiel ist für diese Anpassung offen.

Der AttackController lädt für den Paradeklang das vorhandene Battle-Sample über das SoundProfile `Resources/FigureDuelGuard`. Clip, Tonhöhe und Lautstärke sind im Profil einstellbar. Am Controller lässt sich bei Bedarf ein anderes Profil zuweisen.

**Prüfung.** Unity-Roslyn übersetzte die Skripte mit Editor- und Windows-Player-Defines. Beim Player-Check war der im lokalen Cache fehlende generierte Visual-Scripting-AOT-Stub ausgenommen. Eine separate Zeitablaufsimulation prüfte die Phasenmethoden bei fünf Bildraten von 10 bis 144 FPS, drei Distanzen, beiden Anflugseiten und einem optional während des Anflugs entfernten Ziel. In 240 Fällen wurden Treffer und Abschluss je einmal ausgelöst und die Rückkehr erreichte die Ausgangsposition. Die vier Trefferbilder wurden aus der Mesh-Routine separat gerastert. Die Vorschau zeigt nur die Schlagspuren in halber Geschwindigkeit. [Animierte Schlagspuren](../../../Documentation/FigureDuelImpacts.gif)

Kameraperspektive, Modellüberdeckung, Klangmischung und das Zusammenspiel mit gleichzeitig ausgelösten Fallen sind im Play Mode offen. Für den Sichtvergleich eignen sich ein kurzer gerader Angriff, ein diagonaler Angriff aus einem Außenplatz und eine vollständige Parade derselben Figur.

### Intarsien des normalen Spielbretts

Unter `MainBoard → Brettdekor` liegen die sechs Untersetzer, beide Holzfelder, der Bronzerand und das Eichensiegel mit Mittellinie als eigene Szenenobjekte. Position, Drehung, Skalierung und Material lassen sich direkt im Edit Mode bearbeiten. Je drei Untersetzer teilen sich das gespeicherte Mesh ihrer Seite (`Figurensockel P1` bzw. `Figurensockel P2`). Die Meshes und Materialien liegen in `Assets/ArtWork/Brettdekor`.

Im normalen Spiel blendet `BoardInlay` die belegten Untersetzer ein und führt sie bei einem Wechsel der Aufstellung zum Fuß der jeweiligen Figur. Eine im Editor gesetzte Verschiebung bleibt dabei erhalten. [Spielansicht mit sechs Figuren](../../../Documentation/NormalBoard.png)

Im Unity-Editor ließen sich Position, Drehung und Skalierung eines Untersetzers speichern und nach erneutem Öffnen der Szenenkopie wieder auslesen. Im Play Mode bei 1920 × 1080 wurden die Ausrichtung bei einer, zwei und drei Figuren je Seite geprüft und alle sechs Figuren per Pointer-Raycasts getroffen.

### Prüfung des normalen Spielablaufs am 01.12.2026

Unity 6000.2.8f1 öffnete Titel- und Spielszene ohne fehlende Skriptkomponenten. Im Play Mode startete jede Seite mit einer Figur auf ihrem mittleren Untersetzer. Für einen regulären Angriff erhielt die P1-Figur im Test 12 Mana. Der Treffer senkte die Ziel-HP von 37 auf 5 und das Mana des Angreifers von 12 auf 3. Weitere Beschwörungen besetzten alle sechs Untersetzer. Anschließend wechselte der Zug regulär von P1 zu P2.

## Figuren-HP und Mana · OWR-004 · 06.12.2026

Die gemeinsame Figurenanzeige sitzt unter `Model/Health_Load`. Ein kamerabezogenes Panel nutzt denselben bewegten Anker für P1 und P2. Zwei kurze Balken mit Kupferkontur und Farbverlauf zeigen HP in Grün beziehungsweise bei kritischem Stand in Rot und Mana in Blau. Die Zahlen zeigen den aktuellen und maximalen Wert. Bei Schaden und Manaverbrauch leuchtet die Füllung kurz auf.

Im Figuren-Prefab steuert `FigureVitalsView` Ausrichtung, Position, Skalierung, Balkenbreite und -höhe, Abstand, Rundung, Deckkraft, Farben und Übergänge. Das Mesh verwendet das gemeinsame UGUI-Material und die Zahlen verwenden die bestehende TMP-Schrift. Die sichtbaren Füllstände lesen die Werte aus `Display_Figure`. Die vorhandenen Regel- und Effektaufrufe arbeiten weiter mit ihren bisherigen Referenzen.

In Unity 6000.2.8f1 bestanden in der SampleScene 27 Play-Mode-Prüfungen. Geprüft wurden sechs Figurenplätze, Null-, Teil- und Vollstände, Schadens-, Heilungs- und Ladeaufrufe, Kamera- und Ankerbewegung sowie der Zugriff auf die vorhandenen Referenzen. Standbilder bei 1920 × 1080 zeigen die Anzeige an beiden Figurenreihen. Entwicklerabnahme steht aus.

## Character Cut-ins — 03.12.2026

Vor dem bestehenden Figuren-Intro kann jetzt ein CharacterCutIn aus dem Figure-Asset abgespielt werden. CharacterCutInPlayer verwendet das vorhandene GUI-Canvas-P1/SpecialMoveArtwork für beide Seiten, globale ScriptableObject-Vorgaben und optionale Profil-Overrides. Blargsch ist eingerichtet; SM0007 und die Essenzraub-Choreografie bleiben erhalten. Skip gibt den Runner frei. Die isolierte Editor-Vorschau liegt unter Tools → Oathwood → Character Cut-in → Preview.

103 Play-Mode-Checks bestanden ohne im Lauf erfasste Errors/Exceptions; zusätzlich 11 gezielte Vorschau-/Materialchecks für vier Auflösungen. Keine Netzwerk- oder Standalone-Abnahme. Einrichtung, Dateiliste, genaue Prüfgrenzen und Mehrspielergrenze: [Character Cut-ins](../../../Documentation/CharacterCutIns.md).

## Figuren-Kampfwerte · OWR-005 · 06.12.2026

Die durchgehend sichtbare Leiste oberhalb der HP-Anzeige zeigt Zeichen, Angriff und Verteidigung. Werte und Basiswerte stammen aus `Display_Figure`. Abweichungen sind durch Farbe und Richtungspfeile erkennbar. Beim Hover erhellen sich der Rahmen der Leiste und das Bodenlicht. Die separate Zielanzeige folgt den vorhandenen Zielreferenzen.

`FigureCombatStatsView` im gemeinsamen Prefab steuert Symbole, Größe, Abstände, Farben und Rückmeldung. Für Kameraausrichtung, Projektion und Duellbewegung verwendet die Leiste den vorhandenen `Model/Health_Load`-Anker. Die Laufzeit begrenzt ATK und DEF weiterhin auf ihre Basiswerte. Der Abwärtspfeil erscheint, wenn das Gameplay einen tatsächlichen Wert unterhalb der Basis liefert.

In der SampleScene bestanden 53 Play-Mode-Prüfungen mit sechs verschiedenen Figurenmodellen. Geprüft wurden Werte, Zeichen, Maus-Raycasts auf beiden Seiten, Zielanzeige, Hover, Rücknahme eines Buffs, Bewegung von Kamera und Anker sowie Ersatz und Entfernen der Figur. Für den Debuff-Test lieferte die Testfigur gezielt Werte unter ihrem Basiswert. Standalone-Build und Entwicklerabnahme stehen aus.

Die Nacharbeit gibt dem größeren Figurenzeichen eine eigene Spalte und rückt Angriff nach rechts. Breite, Spaltengewichte, Offsets, Symbol- und Pfeilgrößen, Kontur und Rückmeldungen lassen sich über `FigureCombatStatsView` einstellen. In `ClickableFigure` steuert **Body Hover Amount** die Modellhelligkeit. Positive Werte hellen auf, negative dunkeln ab, null deaktiviert den Effekt. Farbe und Übergangsdauer des Modelllichts sowie Farbe, Radius, Deckkraft und Dauer des Bodenlichts sind dort einstellbar. Der Bodenshader wird vor der Statusanzeige gezeichnet. Modelllicht und Trefferfarbe verwenden gemeinsam die vorhandenen Materialeigenschaften.

Die Nacharbeit bestand 33 Play-Mode-Prüfungen in der SampleScene bei 1920 × 1080. Sie deckten sechs Plätze, beide Vorzeichen der Modellhelligkeit, die Wiederherstellung der Materialfarbe, das Zusammenspiel mit der Trefferfarbe sowie die Lesbarkeit bei gleichzeitigem Hover und Auswahlring ab. Beim Lauf protokollierte die Projektvorschau drei bereits zuvor aufgetretene Prefab-Referenzmeldungen.

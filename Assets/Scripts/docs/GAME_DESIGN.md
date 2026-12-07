# Oathwood Realms — Regeln und beobachtete Implementierung

Aktualisierung 05.12.2026: [Arcane Siege](ARCANE_SIEGE.md) ist der einzige Schadensweg gegen Spielerbasen. Direkte Figurenangriffe, Spell-Basisschaden und Spill-Schaden aus älteren Abschnitten entfallen. Einmal pro eigenem Zug; gesamtes Spieler-Mana wird bei Auslösung gebunden, Schaden erst beim Einschlag. Vorhandene Kartentexte mit Basisschaden sind historische Beschreibungen. Konfiguration, Zustände und reproduzierbare Prüfungen stehen im verlinkten Dokument.

Stand: 25.10.2026, Skriptcommit `91c56beccff18df8577f20e7977a725a097f3168`. Alle Istangaben sind statische Code-/Assetbefunde. Sie sind keine Zustimmung zur Regelgestaltung und keine Laufzeitbestätigung. Quellenpfade ohne `Assets/` beginnen in `Assets/Scripts/`.

## Soll und Datenmodell

Laut Auftrag treten zwei Spieler mit HP, Mana, Deck, Hand, Figuren, Artefakten und verdeckten Fallen gegeneinander an. Das grundlegende Niederlagenkriterium ist HP ≤ 0. Heart, Spade und Club stehen thematisch für Unterstützung, Schaden und Ressourcen. Normale Angriffe brauchen ein zufällig zugewiesenes Ziel; ohne gegnerische Figuren darf direkt die Basis angegriffen werden. Pro Farbe ist eine Figur vorgesehen. Eine neue Figur derselben Farbe ersetzt die bestehende. Bedingte Boni sollen bei Wegfall der Voraussetzung rückstandsfrei verschwinden. Kompetitives PvP ist ein Zukunftsziel.

Die vier fachlichen Kartengruppen werden technisch durch `TCG.DeckCard` mit `CardType` Figure/Spell/Field abgebildet. Eine Falle ist eine Field-Karte mit `FieldCard.used_as_trap`. Payloads sind separate ScriptableObjects: `Figure`, `SpecialMove` und `FieldCard`. Es existiert keine gemeinsame ausführbare Basisklasse für die vier Gruppen. Die Katalogtabellen enthalten die konkreten Definitionen und Abhängigkeiten.

## Ressourcen und Grenzen

| Regel | Istbefund und Quelle |
|---|---|
| Spieler-HP | 200 Start-/Max-HP aus `Assets/ScriptableObjects/Player1.asset`; alle vier Basisdarstellungen der Szene referenzieren dieses Asset. Das separate Player2-Asset ist dafür nicht maßgeblich. |
| Spieler-Mana | Start 100, Maximum 100; regulärer Zugbeginn +50. `PlayerBaseController` und `LoadToFigure` begrenzen die Werte. |
| Figuren-Mana | Separater Wert `Display_Figure.FIGURE_LOAD`; bei Beschwörung 0, Maximum 100. Pokerkarten und Effekte verändern ihn. |
| Beschwörung / Kartenspiel | `DeckCard.PlayerLoadCost` wird vom Spieler bezahlt. `Figure.FIGURE_COST_CAST` ist ein zusätzliches Metadatum, keine zweite Zahlung. |
| Angriff / Defense / Target | Normaler Figurenkostenwert `FIGURE_COST`; Angriff zahlt beim Treffer-Callback, Target vor der Auswahl, Defense über den Spieler-UI-Pfad vor Aktivierung. |
| Special A | Tatsächliche Kosten aus `SpecialMove.SPECIALMOVE_LOAD_COST`, bezahlt mit Figuren-Mana. `FIGURE_COST_SPC` wird für Anzeige/Botprüfung verwendet und kann davon abweichen. |
| Hand | Harte Obergrenze 4 in `PlayerDeck.GiveCardRoutine`; Zugbeginn füllt auf 4 auf, zieht nicht stets vier zusätzliche Karten. |
| Deck | In beiden aktuellen Demodecks 52 Templates. Der Code erzwingt keine allgemeine Deckgröße, Duplikat- oder Sammlungsvorschrift. |
| Aktionszahl | Keine feste Zahl pro Figur oder Zug durchgesetzt. Das Feld `actions_perTurn = 5` wird nicht als Budget benutzt. Wiederholungen sind durch Mana und vorübergehende Locks begrenzt. |

Heilung endet bei Max-HP, Schaden reduziert HP höchstens bis 0. ATK und DEF werden in `Display_Figure.Update` mindestens auf ihre ursprünglichen Werte begrenzt; normale und Special-Anzeigekosten werden auf 0 bis Ausgangswert begrenzt. Damit sind implementierte negative ATK-/DEF-Modifikatoren unter den Basiswert und Kostenerhöhungen nicht dauerhaft wirksam. Es gibt kein allgemeines zeitlich befristetes Modifikatorenregister.

Seit 01.12.2026 kostet die Beschwörung eines GuardTokens 20 Spieler-Mana. P1 kann höchstens zwei Tokens pro eigenem Zug beschwören und maximal sechs Tokens auf dem Feld halten. Der Token-Button und sein öffentlicher Beschwörungsaufruf prüfen diese Grenzen. Der Zähler wird erst beim tatsächlichen Wechsel zum nächsten eigenen Zug zurückgesetzt.

Das P1-GuardToken-Menü vergibt nach Auswahl einer lebenden eigenen Feldfigur mit „Spend Mana“ 20 Figuren-Mana bis maximal 100 bzw. mit „Spend Health“ 20 HP bis Max-HP. Die bestätigte Aktion opfert jeden ausgewählten GuardToken und gibt seinen Feldplatz sofort frei. Das gilt auch bei bereits vollen Figurenwerten. Abbrechen erhält die Tokens. Ziel und Spend-Art bleiben im TurnManager als letzte bestätigte Wahl verfügbar.

„Defend“ versetzt den Token in Verteidigungsstellung. Sie bleibt über Zugwechsel hinweg aktiv. Mit „Undefend“ kann der Spieler sie aufheben. Beim Treffer eines normalen gegnerischen Figurenangriffs wird zufällig ein aktiver verteidigender Token der angegriffenen Seite gewählt. Er verhindert den gesamten Schaden dieses Angriffs und wird zerstört. Der Angreifer zahlt seine normalen Figuren-Mana-Kosten. Spielerbasen und Schadenseffekte außerhalb der normalen Angriffskette nutzen diesen Block nicht.

Für P1 startet seit 01.12.2026 der Linksklick auf eine gegnerische Feldfigur den normalen Angriff der zuvor ausgewählten eigenen Figur. Der Angriffsbutton und die A-Taste im Figurenmenü sind deaktiviert. Bei leerem Gegnerfeld lässt sich die gegnerische Basis über ihr HUD anklicken. Die bestehende Targeting-Aktion, ihre Ziele und Effekte sind weiterhin vorhanden. Die frühere Angriffsvoraussetzung ist über `AttackController.requireAssignedAttackTarget` vorerst ausgeschaltet. Der manuelle Gegnerklick wird getrennt in `TurnManager.manual_attack_target_P1` gehalten. P2 kann bei ausgeschalteter Voraussetzung auch ohne zugewiesenes Ziel angreifen und wählt dann eine zufällige lebende Gegnerfigur.

Nach einem Angriff bleibt die eigene Hauptfigur ausgewählt. Weitere Gegnerklicks starten nach Abschluss des laufenden Angriffs und bei ausreichendem Figuren-Mana jeweils einen weiteren Angriff. Während eines laufenden Angriffs werden zusätzliche Klicks ignoriert. Das Aktionsmenü bleibt dabei verborgen, bis die eigene Figur erneut angeklickt wird. Ein Klick außerhalb, Escape, eine andere Auswahl oder der Zugwechsel beendet die Angriffsauswahl.

GuardTokens lassen sich per Einzelklick an- und abwählen. Ein Doppelklick ersetzt die Auswahl durch alle verfügbaren eigenen Tokens mit demselben Verteidigungsstatus wie der angeklickte Token. `TurnManager.current_tokens_P1` enthält die aktuelle Mehrfachauswahl. Ein Klick außerhalb oder Abbrechen leert die Auswahl. „Defend“ setzt die ganze Auswahl auf Verteidigen, wenn mindestens ein ausgewählter Token noch nicht verteidigt. Wenn alle ausgewählten Tokens verteidigen, hebt „Undefend“ die Stellung für die ganze Auswahl auf. Die Spend-Aktionen sind in beiden Stellungen verfügbar. Drei ausgewählte Tokens geben insgesamt bis zu 60 Mana oder 60 HP und werden gemeinsam geopfert. Auswahlringe und Menü zeigen die aktuelle Gruppe, Anzahl und Ressourcenbeträge.

## Match- und Zugablauf

1. `TitleScene` startet über `SceneSwitcher.SwitchToScene(int)` die Build-Szene 1. Der Tutorial-Schalter im Menü ist ausgeblendet und ausgeschaltet. In der Spielszene sind Tutorialfolien und kontextbezogene Hinweise deaktiviert.
2. Die Spielszene öffnet direkt in der Spielansicht. `PlayerDeck.Awake` übernimmt die Templates, `PlayerDeck.Start` wählt das konfigurierte Deck und `Display_Figure.Awake` lädt die Basiswerte. Der Direktstart wartet vor der Anfangsausteilung einen Frame, damit beide Decks initialisiert sind.
3. Startfiguren werden kostenlos über `FigureCaster.CastFigureFromScratch` gesetzt: P1 F0010, P2 F0001. Sie haben volle HP und 0 Figuren-Mana. Dieser Pfad löst kein `SPECIAL_B` über die Deckkartenroutine aus.
4. P1 erhält eine Hand bis vier Karten und beginnt. Es gibt keine Startspieler-Auslosung. P2 erhält seine erste Hand beim Übergang zu seinem ersten Zug. Der P1-Initialpfad ruft nicht die reguläre Mana-/Pokerkarten-Zugbeginnroutine auf.
5. Während des Zuges erfolgen Karten- und Figurenaktionen über UI, Controller und Animationen. Es gibt keinen zentralen Phasenautomaten, der jede Regelaktion abwickelt.
6. `EndTurnFor_P1` startet zuerst `ApplyBeginTurnEffectsFor(P2)`: +50 Spieler-Mana, sieben Pokerkarten, fehlende Handkarten bis vier. Dann wechseln UI und `TurnManager.SwitchPlayerToTwo`.
7. Der TurnManager prüft dabei zuerst das **Restdeck des abgebenden Spielers**. Bei null Einträgen verliert dieser; andernfalls werden aktive Seite und Hand-Raycast geändert und die Fallen des neuen Spielers um einen Lebenspunkt reduziert. Ein erneuter Switch zur bereits aktiven Seite wird ignoriert. Der GameProcess-Einstieg verhindert jedoch nicht vorab einen mehrfachen Ressourcenaufruf.
8. Der P1-EndTurn-Button startet anschließend den Bot über einen separaten serialisierten UnityEvent-Aufruf. `BotRunner` wählt Aktionen, wartet auf bestimmte Animationen/Specials, versucht bei fehlenden Optionen Wiederholungen und beendet schließlich seinen Zug. `EndTurnFor_P2` führt den entsprechenden P1-Ressourcenpfad aus.

Kartenziehen, Pokerflug und Effekte sind Coroutines; ihr Abschluss wird nicht als gemeinsame Zugbeginn-Transaktion abgewartet. „Ressourcenphase gestartet“ ist deshalb nicht identisch mit „alle Ressourcen sind angekommen“. Insbesondere kann die Niederlagenprüfung erst nach gestarteten Effekten für den anderen Spieler erfolgen.

In der Spielansicht steht die Basis von P1 links unten und die von P2 rechts oben. Herz, Kristall und Kartenstapel zeigen Basis-HP, Spieler-Mana und verbleibende Deckkarten. Der Zugknopf am rechten Rand wechselt während des Botzugs zur Anzeige „Enemy Turn“.

## Deck, Hand, Spiegel und Abwerfen

`PlayerDeck.deckCards` ist eine Liste von Karten-GameObject-Templates aus der Szenenbibliothek. Jede Ziehung wählt einen zufälligen Index, entfernt dessen Template aus der Liste und instanziiert die Karte sowie eine vollständige Spiegelkopie. Die gegnerische Darstellung wird durch Rückseite, Layer und Raycast-Einstellungen verdeckt; die Kartendaten sind lokal vorhanden. Der Draw-Pfad meldet Ereignisse an die Feldcontroller. Ein Abbruch wegen Handlimit kann die abschließende Draw-Ereignismeldung überspringen.

Jeder Spieler hat einen Friedhof für dieses Match. Ein ausgespielter Zauber gelangt nach Abschluss seines Moves hinein. Eine Figur gelangt bei Tod oder gleichfarbigem Ersatz hinein, ein Artefakt bei Entfernung oder Ersatz und eine Falle bei Auslösen, Ablauf oder Zerstörung. Der Friedhof speichert jedes Exemplar einzeln, auch bei identischer Kartenvorlage. Die Startfiguren zählen ebenfalls. Der Kartenflug und die Spiegelansicht erzeugen keine Einträge.

Die Abwurffunktion `RemoveCard.FlyAway` legt das anhand des Namens gesuchte Bibliotheks-Template ins Deck zurück. Der Bot nutzt bei voller Hand und ausbleibenden Optionen zufälliges Abwerfen von ein bis zwei Karten. Die Spiegelentfernung beim Abwerfen adressiert das erste Kind statt zwingend den zugehörigen Zwilling, siehe Statusbericht.

## Figuren, Beschwörung und Ersatz

`Figure` enthält ID, Namen, Typ/Farbe, Level, HP, Mana, ATK, DEF, Aktionskosten, Special-Anzeigekosten, Cast-Metadatum, Modell/Portrait, `SPECIAL_A`, optional `SPECIAL_B` und `Figure_FieldEffect`. `Display_Figure` kopiert diese Werte in veränderlichen Laufzeitzustand, ergänzt aktuelle Zielreferenz und Angriffs-/Defensezustand.

`DeckCardDisplay` prüft und bezahlt Spieler-Mana, startet den Flug und ruft dann `FigureCaster.Cast` auf. Der Caster bevorzugt das Template aus `Figure-Library/<FIGURE_ID>`, verwendet andernfalls das Kartenprefab und ordnet es dem Feld der aktiven Seite zu. Normalisierte Transformation, volle HP, 0 Mana, Array-Refresh und Summon-Ereignisse folgen. Die normale Obergrenze von drei entsteht durch die drei Farben und Ersatz gleicher `FIGURE_TYPE`-Strings; eine unabhängige harte Maximalprüfung gegen ungültige zusätzliche Typen fehlt.

Bei belegter Farbe wird die alte Figur über `DamageToFigure.KillFigure` entfernt, einschließlich Kill-Ereignis. Der Ersatz wird verzögert erzeugt. `SPECIAL_B` wird hingegen durch `DeckCardDisplay.CastNow` unmittelbar nach dem Cast-Aufruf gestartet und wartet bei diesem Ersatzpfad nicht auf den späteren tatsächlichen Spawn. Passivregistrierung geschieht in `Display_Figure.Awake`; der ähnlich benannte `AddNewFigureFieldCard`-Aufruf fügt derzeit nichts hinzu.

Kosten, erfolgreiche Ziel-/Templateprüfung und Spawn sind keine atomare Operation. Es gibt keinen generellen Refund bei einem später fehlgeschlagenen Cast. Mehrere überlappende Beschwörungen haben keine explizite Reservierung des Farbslots.

## Angriff und Schaden

`AttackController.FigureAttack` beziehungsweise `AttackWithFigure` prüft Figuren-Mana. Existieren lebende gegnerische Figuren, braucht der Angreifer eine Zielobjektreferenz. Ohne Gegnerfiguren wird die gegnerische Basis gewählt. Ein fehlendes zugewiesenes Ziel führt bei anderen vorhandenen Gegnern nicht automatisch zu einer Ersatzwahl. Die P1-Route besitzt zusätzlich einen Fallback auf das aktuelle TurnManager-Ziel.

Der Angriff beendet die eigene Defense, meldet `Figure_HasAttacked` bereits vor Trefferauflösung, animiert und wendet beim Hit den ATK-Wert an. Die Kosten werden beim Hit einmal bezahlt. Bereits vorhandene Zielreferenzen werden nicht umfassend auf Eigentümer und Lebenszustand validiert. Ein pro Angreifer gespeicherter Folgeangriff ersetzt den vorherigen Pending-Eintrag; beim späteren Start werden Kosten und Ziel nicht vollständig neu geprüft. Das ist keine allgemeine Aktionswarteschlange.

Für eingehenden Schaden D, Ziel-Defense DEF und Ziel-Angriff ATK gilt in `DamageToFigure.ApplyDamage`:

- Verteidigt das Ziel: Figuren-Schaden = `max(0, D − DEF)`; kein Spill auf die Basis.
- Verteidigt es nicht: Figuren-Schaden = D; zusätzlich Basis-Schaden = `max(0, D − ATK)` für normale Figuren.
- Spill hängt **nicht** von verbleibenden HP oder vom Tod der Figur ab. Er ist kein klassischer Überschussschaden nach HP-Verbrauch.
- Beispiel: D=40, Ziel-ATK=25, Ziel-DEF=12. Ohne Defense verliert die Figur 40 HP und ihre Basis 15 HP; mit Defense verliert sie 28 HP, die Basis 0.
- Dieser gemeinsame Schadenspfad wird auch von negativen Figuren-HP-Schritten der Specials/Zauber benutzt. Direkte `Gets_Killed`-Anweisungen umgehen Schadensberechnung und Defense.

`Figure_TakenDamage` wird vor dem tatsächlichen HP-Abzug mit dem eingehenden Betrag gemeldet. Bei 0 HP wird die Figur zerstört, Kill-Ereignisse werden gesendet und Referenzarrays anschließend erneuert. Ein zwischen Auswahl und Treffer verschwundenes Ziel wird nicht durch eine dokumentierte Regel automatisch ersetzt.

## Defense

Defense ist ein dauerhaftes boolesches Flag, kein nur einmaliger Block. Sie reduziert mit DEF und verhindert Spill bei beliebig vielen eingehenden Schadensaufrufen. Sie endet nicht automatisch am Zugende oder nach einem Treffer. Eigenangriff und explizites Deaktivieren beenden sie; Special-Aktivierung deaktiviert sie derzeit nicht, weil der entsprechende Aufruf auskommentiert ist.

Die reguläre UI-Defense bezahlt `FIGURE_COST`. Der Bot prüft zwar die Leistbarkeit, ruft dann aber `Activate_Defense(figure)` ohne Kostenabzug auf. Diese nachgewiesene Routenabweichung ist kein festgelegter Botbonus.

## Target

Ein Linksklick auf eine eigene Figur öffnet links das Aktionsfeld. Ein goldener Bodenring markiert die Auswahl. Das aktuelle Angriffsziel erhält einen roten Ring mit vier nach innen gerichteten Spitzen. Zielt mindestens eine lebende gegnerische Figur auf die Auswahl, erscheinen am Goldring zusätzliche rote Bögen. Das Aktionsfeld bleibt beim Zielwurf offen und aktualisiert sich, sobald die Zielverbindung feststeht. Ohne lebende gegnerische Figur zeigt es die gegnerische Basis als Angriffsziel an.

[Spielansicht mit beidseitiger Zielbindung](../../../Documentation/FigureActions.png)

`TargetingSystem` wählt gleichverteilt Heart, Spade oder Club über Unity-Random, unabhängig davon, welche Farben der Gegner kontrolliert. Jede normale Neuwahl kostet Figuren-Mana; es gibt kein zusätzliches Zuglimit. Die Verbindung erfolgt nach standardmäßig 2,59 Sekunden und kann entfallen, wenn die ausgewählte Figur inzwischen gewechselt hat; bezahlt wurde vorher.

Gespeichert wird das konkret gefundene GameObject, nicht ein dauerhaftes Farbziel. Wenn die gewählte Farbe fehlt, behält der P1-Autopfad wegen früher Rückkehr ein vorhandenes altes Ziel; P2/generischer Pfad kann null verbinden und das alte Ziel entfernen. Das Ziel überlebt einen Zugwechsel, aber nicht als automatisch neu aufgelöste Farbe die Zerstörung bzw. Ersetzung des Zielobjekts. Effektschritte können Ziele ebenfalls per Farbstring ändern. Die Behandlung fehlender Farben ist als gewünschte Regel noch offen.

## Specials und Zauber

Special A wird aus der Figur geladen und nach Kostenprüfung über `SpecialMoveController` gestartet. Ein Zähler in `FigureActionLock` schützt die Figur während der Runner-Ausführung. Es gibt keinen Cooldown oder ein Einmal-pro-Zug-Flag. Zauber bezahlen Spieler-Mana im Kartenpfad, melden `Player_PlaysDeckSpell` und verwenden denselben Runner. Summon-/Feldreaktionen verwenden die kostenfreie `PlaySpecialMove`-Route.

Jeder `SpecialMove.Stats`-Schritt löst seine Seite und Farbe neu gegen die vorhandenen Figuren auf. Der Runner startet Draw-Aufträge, wendet Stat-, Bool- und Zieländerungen an und führt anschließend die konfigurierten Zerstörungs- und Friedhofsaktionen in dieser Reihenfolge aus. Eine Spielerauswahl hält den Schritt bis zur Entscheidung an. Danach folgen die Animationen und gegebenenfalls die Wartezeit zum nächsten Schritt. Visuelle Unteranimationen können eigenständig weiterlaufen.

`None` als Figurenfarbe bedeutet nicht „alle“. Fehlende Figuren überspringen den betreffenden Statenschritt; Draw und weitere Schritte können trotzdem erfolgen. `useStats` wird nicht geprüft. `Gets_Killed` löst den Kill unabhängig vom zugehörigen Boolwert aus. Deckkarten-Draw nutzt `PlayerDeck.current` und ignoriert die Seitenangabe; Poker-Draw verwendet die aufgelöste Spielerbasis. Feldreaktionen besitzen zusätzlich die im Statusbericht erläuterte fehlerhafte Seitenableitung aus dem ersten Schritt.

### Ausliegende gegnerische Karten zerstören (26.11.2026)

Im Unity-Projekt unter **Create → Specialmove** ein Asset anlegen oder einen vorhandenen Move bearbeiten. In einem Eintrag unter **Stats** bestimmt **Destroy Enemy Cards**, ob ausliegende Artefakte, Fallen oder beide Kartentypen zur Auswahl stehen. **Destroy Count** gibt die Anzahl vor. Bei weniger verfügbaren Zielen gilt deren Anzahl. Ohne Ziel läuft der Move sofort zum nächsten Teil des Schritts weiter. Die Figurenfarbe und das Feld **Target Player** werden für diese Auswahl nicht benötigt.

Der Besitzer des auslösenden Moves entscheidet, auch bei einer Reaktion im gegnerischen Zug. P1 sieht die Vorderseiten der zulässigen Karten, wählt konkrete Exemplare und bestätigt mit **OK**. Zwischen mehreren Auswahlen wird der Feldzustand neu gelesen. Eine so zerstörte Falle verbraucht ihren Kristall, ohne ihre Fallenaktion zu starten. P2 wählt automatisch in Feldreihenfolge, bei gemischten Zielen zuerst Artefakte. Figurenpassive können den Move auslösen. Ziele sind die eigenständig ausgespielten Karten auf dem Feld.

### Karten aus dem Friedhof zurückholen (26.11.2026)

Im SpecialMove-Asset unter **Stats → Graveyard Action** gilt die Auswahl für ein Exemplar pro Schritt. **Graveyard Recipient → Self** begünstigt den Besitzer des auslösenden Effekts. **Opponent** gibt dem anderen Spieler die Wahl aus dessen eigenem Friedhof, auch bei einer Fallenreaktion im gegnerischen Zug.

| Graveyard Action | Wirkung |
|---|---|
| None | Überspringt die Friedhofsaktion. Dies ist die Voreinstellung für bestehende Moves. |
| Return To Hand | Nimmt eine Karte aus dem Friedhof auf die eigene Hand. Die Hand braucht einen freien Platz. Die Rückkehr verbraucht keine Karte vom Zugstapel und löst keinen Zieheffekt aus. |
| Revive Figure | Setzt eine Figur aus dem Friedhof auf den freien Platz ihrer Farbe, mit vollen HP und 0 Figuren-Mana. Ein laufender gleichfarbiger Ersatz reserviert diesen Platz. Die Figur löst die reguläre Beschwörungsmeldung aus. Die Wiederbelebung kostet kein zusätzliches Spieler-Mana und wiederholt den Ausspieleffekt `SPECIAL_B` nicht. |

P1 wählt ein Exemplar und bestätigt mit **OK** oder verzichtet mit **Skip**. P2 nimmt automatisch das erste geeignete Exemplar in Ablagereihenfolge. Fehlt ein gültiges Ziel, läuft der Move weiter. Ein weiterer Friedhofsschritt im selben Move ermöglicht eine weitere Rückholung.

### Zauberkarte und Effekte während der Auswahl

Ein ausgespielter Zauber mit Friedhofsauswahl oder Artefakt-/Fallenzerstörung startet seinen Move beim Aufprall am Ende der Landeanimation. In der SampleScene durchläuft die Karte vorher 0,17 Sekunden Hinflug, 0,065 Sekunden Haltezeit und 0,13 Sekunden Landeanimation. Der Aufpralleffekt startet vor dem Auswahlfenster. Sobald die Auswahl öffnet, schwebt die Vorderseite des ausgespielten Zaubers halbtransparent in der Tischmitte. Beide Seiten der lokalen Demo sehen dieselbe Karte. Das Auswahlfenster lässt die Mitte frei. Bei einer Botentscheidung zeigt das Spiel den Zauber für 0,9 Sekunden. Die verfügbaren Ziele des Bots bleiben dabei verborgen.

Im **SpecialMove → Stats**-Eintrag mit **Graveyard Action** oder **Destroy Enemy Cards** gibt es drei optionale Felder.

| Inspector-Feld | Zeitpunkt und Wirkung |
|---|---|
| **Selection Sound** | Startet beim Öffnen ein SoundProfile. Ein Layer mit **Loop** kann die ganze Auswahl begleiten. Beim Schließen enden auch laufende Loops und noch ausstehende Layer. |
| **On Selection Open** | Startet einmal beim Öffnen den verknüpften SpecialMove. Während sein Effekt läuft, kann P1 bereits wählen. |
| **After Selection OK** | Startet nach dem Schließen, wenn mindestens ein gewähltes Ziel erfolgreich zerstört oder zurückgeholt wurde. Eine erfolgreiche Botentscheidung zählt ebenfalls. Bei **Skip**, Abbruch oder fehlendem Ziel entfällt dieser Move. |

Die verknüpften Moves verwenden den Besitzer und die Perspektive des ursprünglichen Zaubers. Sie führen ihre regulären Schritte einschließlich möglicher Regelwirkungen aus. Für reine Präsentation reichen Animations- oder Partikelschritte. Der ursprüngliche Zauber wird einmal bezahlt und gelangt nach Abschluss der verknüpften Sequenzen in den Friedhof. Enthält derselbe Schritt beide Auswahlaktionen, gelten seine Einstellungen für jedes der beiden Fenster. Weitere Stats-Einträge können jeweils eigene Effekte erhalten.

## Pokerkarten und Figuren-Mana

`PokerCard_DB.Awake` erzeugt nominell 39 Einträge: Heart/Club/Spade jeweils Rang 2 bis 14. Die statische Liste wird dabei nicht geleert. `PokerCard_Display.ShufflePokerCard` wählt `Random.Range(1,39)` mit exklusiver Obergrenze: Der erste Eintrag (Heart 2) ist ausgeschlossen; tatsächlich werden 38 Indizes gewählt. Es handelt sich nicht um ein ohne Zurücklegen gezogenes 39-Karten-Deck.

Der Rangbetrag wird nach der Fluganimation der passenden eigenen Figur gutgeschrieben. Ohne Figur dieser Farbe läuft die Darstellung zu einem Dummy; es gibt keine gespeicherte Manareserve für spätere Beschwörungen. Zufall für Regeln und visuelle Effekte benutzt denselben globalen Unity-Zufallszustand.

## Artefakte und Figurenpassive

Pro Spieler gibt es drei Artefaktplätze. Automatische Platzwahl verwendet den ersten inaktiven Slot, bei voller Belegung Slot 0. `FieldCaster` ersetzt Payload und Kristall; der Controller versucht vorhandene aktive Statänderungen über `ReverseStatChange` zurückzunehmen.

Ein `ConditionBlock` enthält Gruppen von `ConditionItem`-Prädikaten mit AND/OR. Gruppen werden linksassoziativ verknüpft. Leere Blöcke sind false. Ohne Gruppenverbinder gilt AND; bei einer nichtleeren, zu kurzen Verbinderliste werden weitere Gruppen nicht ausgewertet. Der Evaluator implementiert Player/Figure-Prädikate; Fieldcard-/Spellcard-Objektarten und einige Triggeroptionen sind unvollständig. Zusätzliche ByHolder-Filter werden nicht geprüft.

Für Artefakte entscheidet `ConditionBlock.Is_pure_stat_validaton` über den Pfad:

- Reine Statbedingung: bei false→true einmal `StatChange`, Aktivflag setzen und einen Lebenspunkt verbrauchen; bei true→false `ReverseStatChange` und Flag löschen.
- Aktionsbedingung: bei jedem passenden Check `Action` und einen Lebenspunkt verbrauchen; keine allgemeine Flankensperre.
- Ein aktivierter Platzhalter startet mit fünf Lebenspunkten. Verbrauch ist pro Aktivierung, nicht pauschal pro Zug. Bei 0 folgt verzögertes Entfernen; die letzte Wirkung kann zuvor noch starten. Austausch eines bereits aktiven Slots löst nicht automatisch erneut `OnEnable` aus und kann Restlebenspunkte übernehmen.

Figurenpassive haben keine entsprechenden Slotlebenspunkte. Der Controller behandelt StatChange/Reverse-Paare und Action bei false→true. `FigureFieldCardConnector` entfernt Einträge, wenn die verbundene Figuren-ID im Feld nicht mehr gefunden wird. Dabei fehlen eine verbindliche Rücknahme bereits angewendeter Boni und die positionsgleiche Bereinigung der parallelen Statuslisten. Die Sollanforderung rückstandsfreier Passivbereinigung ist damit nicht gesichert.

Checks sind ereignisgesteuert und zeitlich zusammengefasst (Szene 0,005 s). Triggerwerte werden schon im nächsten Frame gelöscht. Der Heartbeat loggt lediglich und führt keinen fortlaufenden vollständigen Check aus. Welche kurzen Ereignisse im Spiel zuverlässig erfasst werden, erfordert Laufzeittests.

## Fallen

Fallen werden derselben FieldCard-Datenstruktur entnommen, in einer Besitzerliste registriert und als verdeckte Kristalle angezeigt. Der aktuelle generische Kristall startet mit drei Lebenspunkten. Bei Beginn jedes eigenen Zuges sinkt dieser Wert um eins; bei 0 wird entfernt. Ein explizites allgemeines Fallen-Mengenlimit wurde nicht gefunden.

Bei einem Check sammelt der Controller die aktuell passenden Fallen. Für jede noch vorhandene Platzierung entfernt er den zugehörigen Kristall und Listeneintrag und startet ihre Action. Zwischen den Starts liegen 0,05 Sekunden Echtzeit. Die Bedingung wird während der Schleife nicht erneut ausgewertet. Auslösen, Ablauf und gezielte Zerstörung verwenden seit dem 26.11.2026 dieselbe Platzierung, auch bei mehreren Exemplaren desselben Kartenassets.

Die Verdeckung ist lokal visuell. Beide Seiten und sämtliche Kartendaten sind im selben Prozess zugänglich; eine Vertraulichkeitsgrenze für Online-PvP existiert nicht.

## Spielende

`GameOverController.Update` beginnt nach einer Startverzögerung von sechs Sekunden mit der HP-Prüfung. P1 wird zuerst geprüft, danach P2. Sind beide Werte gleichzeitig ≤0, wird daher P1 als Verlierer behandelt; keine explizite Unentschiedenregel. Ein lokales Flag verhindert die wiederholte GameOver-Sequenz. Die Sequenz blendet/zerstört Spielfeldteile und zeigt Sieg-/Niederlagentexte.

Zusätzlich bewirkt ein leeres Restdeck beim Abgeben des Zuges eine Niederlage, auch wenn Handkarten oder Figuren vorhanden sind. Ein erfolgloser Draw allein ist nicht dieser Prüfpunkt. Beide Terminalregeln sind verteilt und nicht als zentraler Matchstatus in allen Aktionen abgesichert. Die Szene friert die Zeit beim Ende nicht ein. Die beabsichtigte Behandlung bereits laufender Aktionen ist offen.

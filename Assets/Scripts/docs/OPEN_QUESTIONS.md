# Offene Entscheidungen — Oathwood Realms

Stand: 25.10.2026; Codebasis `91c56beccff18df8577f20e7977a725a097f3168`. Nur Fragen, die der vorhandene Code nicht als beabsichtigte Regel oder Projektentscheidung beantwortet. Tatsächliche Werte und Abläufe sind bereits in [GAME_DESIGN.md](GAME_DESIGN.md) und im [Kartenkatalog](CARD_CATALOG.md) festgehalten.

## Vorrangig: Korrektheit und verbindlicher Projektstand

| Frage / Entscheidung | Was bereits feststeht | Warum offen / Auswirkung |
|---|---|---|
| Wo liegt der maßgebliche vollständige Unity-Projektstand, und sollen Assets/Packages/ProjectSettings künftig gemeinsam versioniert werden? | Aktuelles Git-Root ist nur `Assets/Scripts`. | Ohne Entscheidung sind Reproduktion, Balancinghistorie und Zusammenarbeit unvollständig. |
| Welche Quelle entscheidet bei Widersprüchen: Kartentext oder Effektasset? | Healing Heart C/D beschreiben +30/+40, führen +20 aus; weitere Namens-/Payloadabweichungen sind katalogisiert. | Code sagt, was passiert, nicht welche Zahl gewollt ist. |
| Wie soll ein Passivbonus beim Entfernen seiner Quelle oder Ersetzen des Ziels zurückgenommen werden? | Aktuelle Listenbereinigung garantiert keinen Reverse; direkte Deltas haben keine Quell-ID. | Festzulegen sind Zielbindung, Stacking und Rücknahme nur des tatsächlich gewährten Betrags. |
| Welche Reihenfolge gilt für gleichzeitige Trigger, Tod, Ersatz, Summon und weitere Effekte? | Checks sind zusammengefasst, Runner können parallel laufen; Fallen starten in Listenreihenfolge. | Benötigt wird eine verbindliche Regel, insbesondere für spätere PvP-Synchronisierung. |
| Darf eine begonnene Aktion bei Zugwechsel weiterlaufen, und wann werden Kosten/Handkarte endgültig gebunden? | Zahlung, Flug und Wirkung sind getrennt; kein allgemeiner Refund. | Transaktionsgrenze, Unterbrechung und ungültige Ziele sind nicht als Soll festgelegt. |
| Soll eine gespielte Karte ohne gültiges Ziel legal sein und trotzdem vollständig bezahlt werden? | Teilweise bezahlt der aktuelle Pfad und überspringt später fehlende Figuren. | Unterschied zwischen bewusster taktischer Leerausführung und fehlgeschlagener Aktion. |

## Spielregeln und Balance

| Frage / Entscheidung | Beobachtetes Verhalten |
|---|---|
| Ist Niederlage bei leerem Restdeck am eigenen Zugende gewollt, auch mit Handkarten und Figuren? | Genau dies prüft `TurnManager`; der Auftrag nannte zunächst HP als fundamentales Kriterium. |
| Soll simultanes tödliches Ergebnis ein Unentschieden, eine Reihenfolgenentscheidung oder etwas anderes sein? | P1 wird zuerst geprüft und verliert derzeit bei gleichzeitigem HP≤0. |
| Ist der Startvorteil/-nachteil beabsichtigt: P1 beginnt mit vier Handkarten, aber ohne erste sieben Pokerkarten? | P1-Initialpfad hat keine reguläre Ressourcenphase; Startfiguren beginnen mit 0 Mana. |
| Ist Spill `max(0, Schaden − Ziel-ATK)` auch bei Zaubern gewollt? | Gemeinsamer Damage-Pfad macht dies unabhängig von Ziel-HP; Defense verhindert Spill vollständig. |
| Soll Defense unbegrenzt über Züge und Treffer bestehen und bei Specials erhalten bleiben? | Gegenwärtiger Code tut dies; nur normale UI-Defense zahlt zuverlässig die normalen Kosten. |
| Sind Aktionen ausschließlich durch Mana begrenzt oder ist ein echtes Zug-/Figurenbudget vorgesehen? | `actions_perTurn = 5` ist unbenutzt; keine Cooldowns oder Einmal-pro-Zug-Grenze implementiert. |
| Soll TARGET eine Farbe dauerhaft speichern oder nur die jetzt vorhandene Figur? | Gespeichert wird ein GameObject; P1/P2 unterscheiden sich bei fehlender Farbe. |
| Was soll eine Auswahl einer unbesetzten Farbe bewirken: altes Ziel halten, Ziel löschen, neu würfeln oder Farbe für später merken? | Gleichverteiltes Würfeln aus allen drei Farben ist implementiert; fehlende Farbe ist nicht ausgeschlossen. |
| Soll eine Auswahländerung während der Target-Animation die bezahlte Aktion abbrechen? | Die verzögerte Verknüpfung kann dann ausbleiben, ohne Erstattung. |
| Soll Abwerfen die Karte ins Deck zurücklegen? | `RemoveCard` tut dies; gespielte Karten werden dagegen verbraucht. |
| Sind Artefaktlebenspunkte Aktivierungen, erfolgreiche Wirkungen oder Zugdauer? | Implementiert sind fünf Aktivierungen, nicht fünf Züge; Action-Pfad kann pro passendem Check verbrauchen. |
| Beginnt ein neu ersetztes Artefakt stets mit voller Lebensdauer? | Aktiver Platzhalter kann Restlebenspunkte übernehmen. |
| Sind Fallen nach drei eigenen Zugbeginnen abgelaufen, und wie viele dürfen gleichzeitig liegen? | Lebenspunkte 3, eigener Zugbeginn −1; kein allgemeines Mengenlimit gefunden. |
| Soll jeder bereits ausgewählte Fallentrigger trotz durch vorherige Fallen veränderter Lage noch auslösen? | Passende Fallen werden vorab gesammelt und die Bedingung später nicht neu entschieden. |
| Sind Debuffs unter Basis-ATK/DEF sowie Kostenerhöhungen zulässig? | Laufende Clamps verhindern sie; Reverse-Deltas können dadurch nicht exakt invertieren. |
| Welche Kostenquelle ist verbindlich? | Karten zahlen `PlayerLoadCost`, Specials `SPECIALMOVE_LOAD_COST`; Figure-Metadaten sind teilweise nur Anzeige/Botgrundlage. |
| Ist F0021 mit F0019-Summon und an F0019 gebundener Passivkarte beabsichtigt? | Referenzgleichheit ist vorhanden; Absicht ist aus dem Projekt nicht ableitbar. |
| Soll die Pokerverteilung alle 39 Einträge enthalten? | Aktueller Indexbereich schließt Heart 2 aus. |

## Produkt und Technik

- Welche Kriterien definieren die nächste Steam-Demo-Version und welche Plattformen/Buildprofile sind verbindlich? Lokale Produktbezeichnung und zwei Build-Szenen sind vorhanden; Releaseplan und Abnahmeprotokoll nicht.
- Soll der Bot dieselben Kosten-/Validierungsregeln wie P1 verwenden, und welches Spielstärkenziel gilt? Ein absichtlicher kostenloser Defensebonus ist nicht dokumentiert.
- Welche Karten gehören offiziell zum freigegebenen Pool? Der Katalog unterscheidet Assets, Dummies und konkrete Demodecks; Referenzierbarkeit allein ist keine Releasefreigabe.
- Welches PvP-Vertrauensmodell ist vorgesehen: autoritativer Server, Host oder ein anderes Modell? Der aktuelle Code entscheidet dies nicht.
- Welche Anforderungen gelten für Replay, Reconnect, Zuschauermodus und Matchpersistenz? Diese beeinflussen Zustand und Ereignisprotokoll, sind aber nicht spezifiziert.
- Sind `FigureStatsController`, alte Special-Auswahl und Debug-Transferpfade bewusst aufbewahrte Prototypen oder geplante Nutzerfunktionen? Fehlende Referenzen oder auskommentierte Aufrufe beweisen keine Produktabsicht.

## Nicht mehr offen

Die aktuellen Startwerte, Manaobergrenzen, HP-/Defenseberechnung, Handgröße, aktuelle Deckzusammensetzung, regulären Zugressourcen, Aktionskosten, vorhandenen Karteneffekte und technischen Turn-/GameOver-Prüfpunkte wurden aus Code und Assets ermittelt. Sie werden nicht erneut als fehlende Information an den Nutzer zurückgegeben. Ungeprüft bleibt ihre tatsächliche Ausführung im Play Mode; konkrete Verifikationsfälle stehen im Statusbericht.

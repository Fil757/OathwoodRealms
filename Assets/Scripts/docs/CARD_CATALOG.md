# Kartenkatalog — Oathwood Realms

Aktualisierung 05.12.2026: [Arcane Siege](ARCANE_SIEGE.md) ist der einzige Schadensweg gegen Spielerbasen. Direkte Figurenangriffe, Spell-Basisschaden und Spill-Schaden aus älteren Abschnitten entfallen. Einmal pro eigenem Zug; gesamtes Spieler-Mana wird bei Auslösung gebunden, Schaden erst beim Einschlag. Vorhandene Kartentexte mit Basisschaden sind historische Beschreibungen. Konfiguration, Zustände und reproduzierbare Prüfungen stehen im verlinkten Dokument.

Stand: 25.10.2026; Skriptcommit `91c56beccff18df8577f20e7977a725a097f3168`. Assetdaten stammen aus dem lokalen Unity-Projekt außerhalb des Git-Repositories. Alle Pfade hier sind Unity-projektrelativ. Statische Auswertung, kein Laufzeittest.

Erfasst: 59 DeckCard-Assets, 29 Figure-Assets, 15 FieldCard-Assets und 70 SpecialMoves. Der reguläre Kartenpool enthält 21 Figuren, 23 Zauber, drei Artefakte, vier Fallen und einen leeren Feldplatzhalter; sieben zusätzliche Deckkarten sind Dummies. Die 29 Figurenassets enthalten außerdem sechs Dummies und zwei Spielerbasen. Konkrete Startdecks stehen am Ende.

## Ergänzung zum Auditstand

**Briarwatch Reliquary** kostet 20 Spieler-Mana. Solange das Artefakt liegt und eine eigene Spade-Figur aktiv ist, löst jede gegnerische Figurenbeschwörung eine Heilung von 20 HP für diese Figur aus, bis zu ihren Max-HP. Jede Aktivierung verbraucht einen der fünf Artefakt-Lebenspunkte. Ein Exemplar liegt in P1s `BackDeck_2`. Modell, Kartenbild und Effektassets liegen unter `Assets/ScriptableObjects/ProtoFieldEffects/Briarwatch Reliquary/`.

Für das 3D-Modell `Briarwatch medallion` im Artefakt-Prefab sind im `RectTransform` des gleichnamigen Kindobjekts `Pos X = -0.05`, `Pos Y = 0.75` (Anchored Position) und `Rotation X = 90°` vorgegeben.

**F0022 · Spade Adept Vesper** steht einmal in P1s `BackDeck_2`. Die Figur kostet 30 Spieler-Mana und hat 96 HP, 38 ATK und 18 DEF. Der Standardangriff kostet 12 Figuren-Mana. **Binary Transit** kostet 24 Figuren-Mana, fügt der gegnerischen Basis 18 Schaden zu und lädt eine vorhandene eigene Heart-Figur um 12 Mana auf. Die drei Schritte liegen im SpecialMove-Asset `Assets/ScriptableObjects/Figure - SpecialMoves/SM0022 - Binary Transit.asset`.

## CODEX-Zauber

In der SampleScene enthält P1s `BackDeck_2` jede der folgenden Karten einmal. Zum Spielen vor dem Start bei **P1-Deck → Player Deck → Startup Deck Source** die Option **BackDeck_2** wählen. Für die farbgebundenen Effekte enthält dieses Testdeck zusätzlich die vorhandenen Figuren F0002 (Heart) und F0003 (Club).

Jede Karte liegt im eigenen nummerierten Ordner unter `Assets/ScriptableObjects/ProtoSpells/CODEX Spells/`. Für eigenes Artwork die jeweilige CODEX-PNG in Unity ersetzen und ihre `.meta` behalten oder im DeckCard-Asset **Artwork Sprite** zuweisen. Die Spieler-Manakosten sind Prototypwerte.

| CODEX | Karte | Spieler-Mana | Kartentext im Spiel |
|---|---|---:|---|
| 01 | Briar Parry | 20 | Your Heart gains 8 DEF and starts defending. Heal your base for 8 HP. |
| 02 | Glassknife Oath | 22 | Your Spade leaves defense, gains 12 ATK and takes 8 damage. |
| 03 | Hollowbell Feint | 16 | Your Club starts defending. The enemy Spade targets your Club. |
| 04 | Rimebreaker | 24 | Break the enemy Spade's defense, then deal 18 damage to it. |
| 05 | Forked Cinder | 24 | Deal 16 damage to the enemy Heart and Club. Your base takes 5 damage. |
| 06 | Lantern Tithe | 14 | Deal 18 damage to the enemy base. Your opponent draws 3 mana cards. |
| 07 | Ashfall Covenant | 32 | Deal 18 damage to every figure on both sides. |
| 08 | Mothstep | 18 | Your Heart gains 12 mana. Its attacks and defense activations cost 4 less mana. |
| 09 | Rootwire Relay | 20 | Your Club loses 12 mana. Your Heart and Spade each gain 15 mana. |
| 10 | Toll of Thorns | 6 | Your base takes 10 damage. Gain 30 player mana. |
| 11 | Split the Hour | 10 | Both players lose 16 player mana. Draw 4 mana cards. |
| 12 | Crown of Three | 28 | Your Heart gains 14 mana, your Spade gains 7 ATK and your Club starts defending. |
| 13 | Huntsman's Knot | 18 | Drain 18 mana from the enemy Club. Your Spade targets that Club and gains 6 mana. |
| 14 | Nullweaver Shears | 18 | Destroy an enemy trap. If you do, draw 3 mana cards. |
| 15 | Bellfounder Hammer | 32 | Destroy an enemy artifact. If you do, deal 12 damage to the enemy base. |
| 16 | Storm Levy | 42 | Your opponent gains 12 player mana. Destroy 2 enemy artifacts or traps, or 1 if only 1 is in play. |
| 17 | Borrowed Dawn | 36 | You may revive a figure from your graveyard in a free suit slot. If you do, your base takes 14 damage. |
| 18 | Wisp Archive | 19 | You may reclaim a graveyard card to your hand. If you do, your opponent may reclaim one of theirs. |
| 19 | Seed of Succession | 32 | Destroy your Club. You may revive a figure from your graveyard in a free suit slot. |
| 20 | Last Lantern | 17 | Heal your base for 32 HP. Your opponent may revive a figure from their graveyard in a free suit slot. |

## Leseschlüssel und gemeinsame Ausführung

`Self`/`Opponent` beziehen sich auf den Runner-Kontext. Feld-/Figureneffekte besitzen einen zusätzlichen Seitenfehler; siehe IMPLEMENTATION_STATUS. Deckkarten ziehen derzeit über den globalen `PlayerDeck.current`, unabhängig von Self/Opponent. Negative Figuren-HP-Schritte benutzen Defense und Spill-Schaden; Heilung ist auf Max-HP, Mana auf 0–100 begrenzt. Fehlende Figurenziele werden übersprungen, weitere Schritte laufen weiter. Kill wird am Frame-Ende gestartet; die Kette wartet nicht zwingend auf den Kill. `useStats` wird vom Runner nicht geprüft. Schritte führen Draw vor Statänderung vor Animation vor Gap aus. Ein Gap wird nur abgewartet, wenn die Stat-Zielauflösung erfolgreich war oder eine Animation ausgeführt wurde. Zieländerungsstrings unterstützen nur Heart, Spade und Club; Diamond und sonstige Werte bewirken keine Zieländerung. Keine Cooldowns; Special A zahlt `SPECIALMOVE_LOAD_COST` aus Figuren-Mana. Deckkarten zahlen nur `PlayerLoadCost`, nicht zusätzlich den SpecialMove-Kostenwert.

„Referenziert“ bedeutet transitiv aus einer Build-Szene über GUID erreichbar, einschließlich inaktiver Bibliotheken. Es beweist weder Deckaufnahme noch Funktionsfähigkeit. Nicht referenzierte Assets können per Resources oder späterer Konfiguration verwendet werden. Namen/Beschreibungen sind keine Verhaltensbeweise.

## Figurenwerte

| ID / Name | Typ / Stufe | HP | ATK | DEF | Mana im Asset | Aktion | SPC-Anzeige | Cast-Metadatum | Special A / B / Passiv | Asset |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|---|
| 0 / Dummy_Spade | Spade / D | 100 | 21 | 10 | 0 | 12 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure.asset` |
| Dummy_Heart / Dummy_Heart | Heart / D | 150 | 60 | 10 | 0 | 10 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | — / — / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure_2.asset` |
| 0 / Dummy_Club | Club / D | 110 | 10 | 10 | 0 | 16 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | — / — / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure_3.asset` |
| 0 / Dummy_Spade_2 | Spade / D | 110 | 10 | 10 | 0 | 16 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure_4.asset` |
| 0 / Dummy_Heart_2 | Heart / D | 110 | 10 | 10 | 0 | 16 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure_5.asset` |
| 0 / Dummy_Club_2 | Club / D | 110 | 10 | 10 | 0 | 16 | nicht serialisiert (C# 0) | nicht serialisiert (C# 0) | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` / — | `Assets/Resources/Stuff/DummyStuff/Dummy_Figure_6.asset` |
| F0001 / Spade Novice Javik | Spade / Novice | 37 | 34 | 11 | 0 | 12 | 18 | 27 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0001.asset` / — / — | `Assets/ScriptableObjects/Figures/F0001.asset` |
| F0002 / Heart Novice Fenlor | Heart / Novice | 60 | 18 | 4 | 0 | 12 | 17 | 25 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0002.asset` / — / — | `Assets/ScriptableObjects/Figures/F0002.asset` |
| F0003 / Club Novice Bromar | Club / Novice | 56 | 24 | 32 | 0 | 15 | 21 | 29 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0003.asset` / — / — | `Assets/ScriptableObjects/Figures/F0003.asset` |
| F0004 / Spade Novice Evelora | Spade / Novice | 66 | 30 | 16 | 0 | 10 | 11 | 27 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0004.asset` / — / — | `Assets/ScriptableObjects/Figures/F0004.asset` |
| F0005 / Heart Novice Aradia | Heart / Novice | 76 | 20 | 6 | 0 | 12 | 17 | 24 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0005.asset` / — / — | `Assets/ScriptableObjects/Figures/F0005.asset` |
| F0006 / Club Novice Liora | Club / Novice | 65 | 24 | 36 | 0 | 18 | 25 | 28 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0006.asset` / — / — | `Assets/ScriptableObjects/Figures/F0006.asset` |
| F0007 / Spade Novice Blargsch | Spade / Novice | 37 | 31 | 22 | 0 | 10 | 11 | 26 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0007.asset` / — / — | `Assets/ScriptableObjects/Figures/F0007.asset` |
| F0008 / Heart Novice Fizzrak | Heart / Novice | 64 | 18 | 23 | 0 | 16 | 20 | 25 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0008.asset` / — / — | `Assets/ScriptableObjects/Figures/F0008.asset` |
| F0009 / Club Novice Grolok | Club / Novice | 53 | 23 | 31 | 0 | 12 | 20 | 26 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0009.asset` / — / — | `Assets/ScriptableObjects/Figures/F0009.asset` |
| F0010 / Spade Novice Francolo | Spade / Novice | 39 | 32 | 18 | 0 | 9 | 20 | 27 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0010.asset` / — / — | `Assets/ScriptableObjects/Figures/F0010.asset` |
| F0011 / Heart Novice Venisto | Heart / Novice | 60 | 16 | 8 | 0 | 12 | 16 | 25 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0011.asset` / — / — | `Assets/ScriptableObjects/Figures/F0011.asset` |
| F0012 / Club Novice Gincalo | Club / Novice | 53 | 22 | 35 | 0 | 18 | 24 | 28 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0012.asset` / — / — | `Assets/ScriptableObjects/Figures/F0012.asset` |
| F0013 / Spade Adept Nifiltris | Spade / Adept | 88 | 49 | 20 | 0 | 11 | 18 | 28 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0013.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0013 - Spell.asset` / — | `Assets/ScriptableObjects/Figures/F0013.asset` |
| F0014 / Heart Adept Juvenitis | Heart / Adept | 114 | 31 | 12 | 0 | 12 | 23 | 28 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0014.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0014 - Spell.asset` / — | `Assets/ScriptableObjects/Figures/F0014.asset` |
| F0015 / Club Adept Orphnelis | Club / Adept | 102 | 37 | 43 | 0 | 18 | 30 | 28 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0015.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0015 - Spell.asset` / — | `Assets/ScriptableObjects/Figures/F0015.asset` |
| F0016 / Spade Adept Braccius | Spade / Adept | 107 | 46 | 21 | 0 | 11 | 18 | 31 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0016.asset` / — / `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0016.asset` | `Assets/ScriptableObjects/Figures/F0016.asset` |
| F0017 / Heart Adept Thrakun | Heart / Adept | 112 | 33 | 11 | 0 | 12 | 24 | 31 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0017.asset` / — / `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0017.asset` | `Assets/ScriptableObjects/Figures/F0017.asset` |
| F0018 / Club Adept Rokkar | Club / Adept | 105 | 36 | 40 | 0 | 18 | 32 | 31 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0018.asset` / — / `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0018.asset` | `Assets/ScriptableObjects/Figures/F0018.asset` |
| F0019 / Spade Master Aureum | Spade / Master | 175 | 50 | 50 | 0 | 35 | 34 | 75 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - Ability.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - Spell.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/FieldEffect - SM0019.asset` | `Assets/ScriptableObjects/Figures/F0019.asset` |
| F0020 / Heart Master Solar | Heart / Master | 175 | 50 | 50 | 0 | 35 | 34 | 75 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0020.asset` / — / — | `Assets/ScriptableObjects/Figures/F0020.asset` |
| F0021 / Club Master Helios | Club / Master | 175 | 50 | 50 | 0 | 35 | 32 | 75 | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0021.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - Spell.asset` / `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/FieldEffect - SM0019.asset` | `Assets/ScriptableObjects/Figures/F0021.asset` |
| Player-1 / gamertag_1 |  /  | 200 | 0 | 0 | 100 | 0 | 0 | nicht serialisiert (C# 0) | — / — / — | `Assets/ScriptableObjects/Player1.asset` |
| Player-2 / gamertag_2 |  /  | 200 | 0 | 0 | 100 | 0 | 0 | nicht serialisiert (C# 0) | — / — / — | `Assets/ScriptableObjects/Player2.asset` |

Beschworene Figuren werden von FigureCaster auf volle HP und 0 Mana gesetzt. Spielerbasen verwenden Figure-Assets, sind keine beschwörbaren Karten. F0001–F0021 sind die 21 regulären Figuren; die sechs Dummy-Figuren sind separat an ihren Resource-Pfaden erkennbar.

## Alle DeckCard-Assets

| Name / Variante | Kategorie | Spielkosten | Payload | Build-Referenz | Asset |
|---|---|---:|---|---|---|
| Card Name /  | Spell | 0 | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 2.asset` |
| Card Name /  | Spell | 1 | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 3.asset` |
| Card Name /  | Spell | 1 | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 4.asset` |
| Card Name /  | Spell | 1 | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 5.asset` |
| Card Name /  | Figure | 1 | — | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 6.asset` |
| Card Name /  | Figure | 1 | — | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard 7.asset` |
| Card Name /  | Spell | 0 | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` | nicht gefunden | `Assets/Resources/Stuff/DummyStuff/DeckCard.asset` |
| Javik / ♠ | Figure | 27 | `Assets/ScriptableObjects/Figures/F0001.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0001 - DC.asset` |
| Fenlor / ♥ | Figure | 25 | `Assets/ScriptableObjects/Figures/F0002.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0002 - DC.asset` |
| Bromar / ♣ | Figure | 29 | `Assets/ScriptableObjects/Figures/F0003.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0003 - DC.asset` |
| Evelora / ♠ | Figure | 27 | `Assets/ScriptableObjects/Figures/F0004.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0004 - DC.asset` |
| Aradia / ♥ | Figure | 24 | `Assets/ScriptableObjects/Figures/F0005.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0005 - DC.asset` |
| Liora / ♣ | Figure | 28 | `Assets/ScriptableObjects/Figures/F0006.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0006 - DC.asset` |
| Blargsch / ♠ | Figure | 26 | `Assets/ScriptableObjects/Figures/F0007.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0007 - DC.asset` |
| Fizzrak / ♥ | Figure | 25 | `Assets/ScriptableObjects/Figures/F0008.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0008 - DC.asset` |
| Grolok / ♣ | Figure | 26 | `Assets/ScriptableObjects/Figures/F0009.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0009 - DC.asset` |
| Francolo / ♠ | Figure | 27 | `Assets/ScriptableObjects/Figures/F0010.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0010 - DC.asset` |
| Venisto / ♥ | Figure | 25 | `Assets/ScriptableObjects/Figures/F0011.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0011 - DC.asset` |
| Gincalo / ♣ | Figure | 28 | `Assets/ScriptableObjects/Figures/F0012.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0012 - DC.asset` |
| Nifiltris / ♠ | Figure | 28 | `Assets/ScriptableObjects/Figures/F0013.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0013 - DC.asset` |
| Juvenitis / ♥ | Figure | 28 | `Assets/ScriptableObjects/Figures/F0014.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0014 - DC.asset` |
| Orphnelis / ♣ | Figure | 28 | `Assets/ScriptableObjects/Figures/F0015.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0015 - DC.asset` |
| Braccius / ♠ | Figure | 31 | `Assets/ScriptableObjects/Figures/F0016.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0016 - DC.asset` |
| Thrakun / ♥ | Figure | 31 | `Assets/ScriptableObjects/Figures/F0017.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0017 - DC.asset` |
| Rokkar / ♣ | Figure | 31 | `Assets/ScriptableObjects/Figures/F0018.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0018 - DC.asset` |
| Aureum / ♠ | Figure | 75 | `Assets/ScriptableObjects/Figures/F0019.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0019 - DC.asset` |
| Solar / ♥ | Figure | 75 | `Assets/ScriptableObjects/Figures/F0020.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0020 - DC.asset` |
| Helios / ♣ | Figure | 75 | `Assets/ScriptableObjects/Figures/F0021.asset` | referenziert | `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0021 - DC.asset` |
| Hearts Healing Advantage / A | Field | 20 | `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/FieldEffect - Hearts Healing Advantage.asset` | referenziert | `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/DeckCard - Hearts Healing Advantage.asset` |
| Players Kill Advantage / A | Field | 40 | `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/FieldEffect - Players Destruction Advantage.asset` | referenziert | `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/DeckCard - Players Destruction Advantage.asset` |
| Spade Club Bond / B | Field | 30 | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/FieldEffect - Spade Club Motivator.asset` | referenziert | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/DeckCard - Spade Club Motivator.asset` |
| Five Manacards / A | Spell | 15 | `Assets/ScriptableObjects/ProtoSpells/5x Pokercards/SpecialMove - Spell - 5x Pokercards.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/5x Pokercards/DeckCard - Spell - 5x Pokercards.asset` |
| Heart For Spade / A | Spell | 40 | `Assets/ScriptableObjects/ProtoSpells/A Heart for a Spade/SpecialMove - Spell - A Heart for a Spade.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/A Heart for a Spade/DeckCard - Spell - A Heart for a Spade.asset` |
| Full Club Hunt / A | Spell | 20 | `Assets/ScriptableObjects/ProtoSpells/All to Club/SpecialMove - DeckCard - All to Club.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/All to Club/Spell - DeckCard - All to Club.asset` |
| Damage Club / D | Spell | 30 | `Assets/ScriptableObjects/ProtoSpells/Damage Club/Spell - Specialmove - Damage Club D.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Damage Club/Spell - DeckCard - Damage Club D.asset` |
| Killing Spade / A | Spell | 40 | `Assets/ScriptableObjects/ProtoSpells/Destroy Opponents Spade/Spell - Specialmove - Destroy Opponents Spade.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Destroy Opponents Spade/Spell - DeckCard - Destroy Opponents Spade.asset` |
| Empty DeckCard - Do not delete! /  | Field | 0 | `Assets/ScriptableObjects/ProtoFieldEffects/Empty FieldEffect - Do not delete!/Empty FieldEffect.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Empty DeckCard - Do not delete!.asset` |
| Healing Club / A | Spell | 12 | `Assets/ScriptableObjects/ProtoSpells/Healing Club/Spell - Specialmove - Healing Club A.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Club/Spell - DeckCard - Healing Club A.asset` |
| Healing Heart / A | Spell | 12 | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart A.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart A.asset` |
| Healing Heart / B | Spell | 18 | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart B.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart B.asset` |
| Healing Heart / C | Spell | 25 | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart C.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart C.asset` |
| Healing Heart / D | Spell | 33 | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart D.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart D.asset` |
| Healing Spade Defense / A | Spell | 25 | `Assets/ScriptableObjects/ProtoSpells/Healing Spade + Defense/SpecialMove - DeckCard - Healing Spade defense.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Spade + Defense/Spell - DeckCard - Healing Spade defense.asset` |
| Healing Spade / A | Spell | 12 | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade A.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade A.asset` |
| Healing Spade / B | Spell | 18 | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade B.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade B.asset` |
| Healing Spade / C | Spell | 25 | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade D.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade C.asset` |
| Healing Spade / D | Spell | 33 | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade D.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade D.asset` |
| Heart Spade Exchange / B | Spell | 20 | `Assets/ScriptableObjects/ProtoSpells/Heart Spade Exchange/Spell - Specialmove - Heart Spade Exchange.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Heart Spade Exchange/Spell - DeckCard - Heart Spade Exchange.asset` |
| Spirits of Might / A | Spell | 30 | `Assets/ScriptableObjects/ProtoSpells/Increasing Stats for all/Specialmove - Spell - Increasing Stats for all.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Increasing Stats for all/DeckCard - Spell - Increasing Stats for all.asset` |
| Spade Offering / B | Spell | 25 | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/SpecialMove - DeckCard - Kill Spade for Life B.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/Spell - DeckCard - Kill Spade for Life B.asset` |
| Spade Offering / A | Spell | 15 | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/SpecialMove - DeckCard - Kill Spade for Life.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/Spell - DeckCard - Kill Spade for Life.asset` |
| Life for Cards /  | Spell | 14 | `Assets/ScriptableObjects/ProtoSpells/Life for Cards/SpecialMove - DeckCard - Life for Cards.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Life for Cards/Spell - DeckCard - Life for Cards.asset` |
| Essence Exchange / A | Spell | 65 | `Assets/ScriptableObjects/ProtoSpells/Load for All/SpecialMove - Spell - Load for All.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Load for All/DeckCard - Spell - Load for All.asset` |
| Solid Club / A | Spell | 25 | `Assets/ScriptableObjects/ProtoSpells/Solid Club/SpecialMove - DeckCard - Solid Club.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Solid Club/Spell - DeckCard - Solid Club.asset` |
| Spade Diamond Trade / A | Spell | 22 | `Assets/ScriptableObjects/ProtoSpells/Spade Opp Exchange/Spell - Specialmove - Spade Opp Exchange.asset` | referenziert | `Assets/ScriptableObjects/ProtoSpells/Spade Opp Exchange/Spell - DeckCard - Spade Opp Exchange.asset` |
| Club Attack Failure / A | Trap | 50 | `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/TrapEffect - Club Attack Failure.asset` | referenziert | `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/DeckCard - Club Attack Failure.asset` |
| Heart Club Disaster / A | Trap | 40 | `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/TrapEffect - Unwilling Heart Club Failure.asset` | referenziert | `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/DeckCard - Heart Club Disaster.asset` |
| Guilty Club Pleasure / A | Trap | 35 | `Assets/ScriptableObjects/Traps/Heart Drains for Club/FieldEffect - Heart Drains for Club.asset` | referenziert | `Assets/ScriptableObjects/Traps/Heart Drains for Club/DeckCard - Heart Drains for Club.asset` |
| Heart Energy Failure / A | Trap | 20 | `Assets/ScriptableObjects/Traps/Heart Energy Failure/TrapEffect - Heart Energy Failure.asset` | referenziert | `Assets/ScriptableObjects/Traps/Heart Energy Failure/DeckCard - Heart Energy Failure.asset` |

## Feldkarten, Fallen und Figurenpassive

In den Flagspalten bedeutet 0=false und 1=true; Response_Type 0=Action, 1=StatChange. FieldCard.Cost ist ein zusätzliches Metadatum; bezahlt wird der oben angegebene DeckCard.PlayerLoadCost. `Is_pure_stat_validaton` entscheidet bei Artefakten über StatChange/Reverse oder Action, nicht Response_Type. Figurenpassive führen vorhandene StatChange/Reverse-Paare sowie Action bei false→true aus; Fallen verwenden Action und werden danach entfernt. Artefakte haben fünf Aktivierungen pro OnEnable, Fallen-Kristalle drei Lebenspunkte und verlieren einen beim Beginn ihres Besitzerzuges.

| Name / ID / Bindung | Trap / Pure / Response_Type | Tatsächlich geprüfte Bedingung | Action | StatChange | Reverse | Asset |
|---|---|---|---|---|---|---|
| FieldCard /  /  | 0 / 1 / 0 | (Self.Spade.HP > 30 AND Self.Club.Is_Active == True AND Self.Spade.Is_Active == True) | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` | `Assets/Resources/Stuff/DummyStuff/Club+10ATK.asset` | `Assets/Resources/Stuff/DummyStuff/Club-10ATK.asset` | `Assets/Resources/Stuff/DummyStuff/FieldCard.asset` |
| FieldCard /  / F0002 | 0 / 0 / 0 | Kein Block → false | — | — | — | `Assets/ScriptableObjects/FieldCard.asset` |
| FieldEffect - SM0019 /  / F0019 | 0 / 1 / 1 | ((Self.Spade.Is_Active == True AND Self.Club.Is_Active == True) OR (Self.Spade.Is_Active == True AND Self.Heart.Is_Active == True)) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/SM0019 - FieldAction.asset` | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/SM0019 - FieldAction.asset` | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/SM0019 - FieldAction.asset` | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/FieldEffect - SM0019.asset` |
| FieldEffect - SM0016 /  / F0016 | 0 / 0 / 0 | (Self.Spade.Is_Active == True AND Opponent.Spade.Is_Active == True AND Opponent.Spade.Attacks == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0016 - FieldAction.asset` | — | — | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0016.asset` |
| FieldEffect - SM0017 /  / F0017 | 0 / 0 / 0 | (Self.Heart.Is_Active == True AND Opponent.Heart.Is_Active == True AND Opponent.Heart.Attacks == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0017 - FieldAction.asset` | — | — | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0017.asset` |
| FieldEffect - SM0018 /  / F0018 | 0 / 0 / 0 | (Self.Club.Is_Active == True AND Opponent.Club.Is_Active == True AND Opponent.Club.Attacks == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0018 - FieldAction.asset` | — | — | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/FieldEffect - SM0018.asset` |
| Empty FieldEffect /  /  | 0 / 0 / 0 | (Self.HP > 10000) | `Assets/ScriptableObjects/ProtoFieldEffects/Empty FieldEffect - Do not delete!/Empty SpecialMove.asset` | — | — | `Assets/ScriptableObjects/ProtoFieldEffects/Empty FieldEffect - Do not delete!/Empty FieldEffect.asset` |
| Hearts Healing Advantage / Field - 0003 /  | 0 / 0 / 0 | (Opponent.HP > 0 AND Opponent.Takes_Healing > 0 OR Self.HP > 0 AND Self.Takes_Healing > 0) | `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/Heart Self gets + 30 Mana and + 20 Healing.asset` | — | — | `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/FieldEffect - Hearts Healing Advantage.asset` |
| Players Destruction Advantage / Field - 0002 /  | 0 / 0 / 0 | (Opponent.Club.HP < 100000 AND Opponent.Club.Gets_Killed == True OR Self.Club.HP < 100000 AND Self.Club.Gets_Killed == True OR Opponent.Heart.HP < 100000 AND Opponent.Heart.Gets_Killed == True OR Self.Heart.HP < 100000 AND Self.Heart.Gets_Killed == True OR Opponent.Spade.HP < 100000 AND Opponent.Spade.Gets_Killed == True OR Self.Spade.HP < 100000 AND Self.Spade.Gets_Killed == True) | `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/SpecialMoves/SpecialMove - FieldEffect - Player_Self +20 Hp + 20% Load.asset` | — | — | `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/FieldEffect - Players Destruction Advantage.asset` |
| Spade Club Bond / Field - 0001 /  | 0 / 1 / 1 | (Self.Club.Is_Active == True AND Self.Spade.Is_Active == True AND Self.Spade.HP > 25) | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/SpecialMoves/SpecialMove - FieldEffect - Club_Self + 10 ATK.asset` | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/SpecialMoves/SpecialMove - FieldEffect - Club_Self + 10 ATK.asset` | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/SpecialMoves/SpecialMove - FieldEffect - Club_Self - 10 ATK.asset` | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/FieldEffect - Spade Club Motivator.asset` |
| Heart Failure for Club and Spade /  /  | 0 / 0 / 0 | Kein Block → false | — | — | — | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/TrapCardTest.asset` |
| Club Attack Failure /  /  | 1 / 0 / 0 | (Opponent.Club.Is_Active == True AND Opponent.Club.Attacks == True) | `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/Response - Opp loses 50 HP.asset` | — | — | `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/TrapEffect - Club Attack Failure.asset` |
| Heart Club Disaster /  /  | 1 / 0 / 0 | (Opponent.Club.Is_Active == True AND Opponent.Club.Attacks == True OR Opponent.Heart.Is_Active == True AND Opponent.Heart.Attacks == True OR Opponent.Spade.Is_Active == True AND Opponent.Spade.Attacks == True) | `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/Response - Opp Club and Heart Destroyed.asset` | — | — | `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/TrapEffect - Unwilling Heart Club Failure.asset` |
| Guilty Club Pleasure / Field - 0002 /  | 1 / 0 / 0 | (Opponent.Club.Is_Active == True AND Opponent.Heart.Is_Active == True AND Opponent.Heart.Attacks == True) | `Assets/ScriptableObjects/Traps/Heart Drains for Club/SpecialMoves/SpecialMove - FieldEffect - Player_Opp -10% Load.asset` | — | — | `Assets/ScriptableObjects/Traps/Heart Drains for Club/FieldEffect - Heart Drains for Club.asset` |
| Heart Energy Failure /  /  | 1 / 0 / 0 | (Opponent.Heart.Is_Active == True AND Opponent.Heart.Attacks == True AND Self.HP > 0) | `Assets/ScriptableObjects/Traps/Heart Energy Failure/Response - Opp loses 50 Mana.asset` | — | — | `Assets/ScriptableObjects/Traps/Heart Energy Failure/TrapEffect - Heart Energy Failure.asset` |

## Alle SpecialMove-Payloads

Die folgende Liste enthält jede gefundene SpecialMove-Definition einschließlich Summon-, Passiv-, Spell-, Reverse- und Dummy-Payloads. Reihenfolge und Gap stammen aus den Assets. Rein visuelle Schritte bleiben in der Schrittnummerierung berücksichtigt. Die Gesamtdauer kann daraus nicht abgeleitet werden, da Animationen und Coroutine-Callbacks hinzukommen.

| ID / Titel | Figuren-Kosten | Verhalten in Schrittreihenfolge | Bot-Bedingung | Asset |
|---|---:|---|---|---|
|  / Club+10ATK | 0 | Schritt 1: Self.Club: ATK +10; nach Animationen Gap 0 s | Kein Block → false | `Assets/Resources/Stuff/DummyStuff/Club+10ATK.asset` |
|  / Club-10ATK | 0 | Schritt 1: Opponent.Club: ATK -10; nach Animationen Gap 0 s | Kein Block → false | `Assets/Resources/Stuff/DummyStuff/Club-10ATK.asset` |
| adsfadf / adfadfasdf | 0 | Schritt 1: Self.Spade: Kill (EndOfFrame); nach Animationen Gap 0 s | Kein Block → false | `Assets/Resources/Stuff/DummyStuff/DummyMove_nix.asset` |
| SPECMOV_0 / DUMMY_SPECIALMOVE-A | 25 | Schritt 1: Self: Poker ziehen 3; nach Animationen Gap 1 s → Schritt 2: Self: Poker ziehen 3; Self.Heart: HP +30; Self.Heart: Ziel → Spade; Self.Heart: Defense=False; nach Animationen Gap 1 s → Schritt 3: Self: Poker ziehen 3; Self.Heart: HP +30; Self.Heart: nicht unterstützter Zielstring (wirkungslos); Self.Heart: Defense=False; nach Animationen Gap 1 s → Schritt 4: None.Heart: nicht unterstützter Zielstring (wirkungslos); nach Animationen Gap 0 s → Schritt 5: None.None: nicht unterstützter Zielstring (wirkungslos); nach Animationen Gap 0 s | Kein Block → false | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_A.asset` |
| SPECMOV_0 / DUMMY_SPECIALMOVE-B | 35 | Keine regelwirksame Stat-/Draw-Anweisung; ggf. Animation. | Kein Block → false | `Assets/Resources/Stuff/DummyStuff/Dummy_SPECIAL_B.asset` |
|  / Draw 2 Deckcards for 20Hp | 0 | Schritt 1: PlayerDeck.current: Deckkarten ziehen 2; Self: Spieler-HP -20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Draw 2 Deckcards for 20Hp.asset` |
|  / Draw 3 Manacards for 30Hp | 0 | Schritt 1: Self: Poker ziehen 3; Self: Spieler-HP -30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Draw 3 Manacards for 30Hp.asset` |
|  / Empty - SpecialMove | 0 | Keine regelwirksame Stat-/Draw-Anweisung; ggf. Animation. | Kein Block → false | `Assets/ScriptableObjects/Empty - SpecialMove.asset` |
| SM0001 / SM0001 | 18 | Schritt 2: Opponent.Heart: HP -25; nach Animationen Gap 0.2 s → Schritt 3: Opponent.Spade: HP -25; nach Animationen Gap 0.2 s → Schritt 4: Opponent.Club: HP -25; nach Animationen Gap 0.65 s → Schritt 5: Self: Poker ziehen 3; nach Animationen Gap 0 s | (Opponent.Club.Is_Active == True AND Opponent.Heart.Is_Active == True AND Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0001.asset` |
| SM0002 / SM0002 | 17 | Schritt 2: Opponent.Heart: HP -20; nach Animationen Gap 0.2 s → Schritt 3: Opponent.Spade: HP -20; nach Animationen Gap 0.2 s → Schritt 4: Opponent.Club: HP -18; nach Animationen Gap 0.65 s → Schritt 5: PlayerDeck.current: Deckkarten ziehen 1; Self.None: HP +20 (kein Figurenziel; wirkungslos); nach Animationen Gap 0 s → Schritt 6: Opponent: Poker ziehen 1; PlayerDeck.current: Deckkarten ziehen 2; nach Animationen Gap 0 s | (Opponent.Club.Is_Active == True AND Opponent.Heart.Is_Active == True AND Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0002.asset` |
| SM0003 / SM0003 | 21 | Schritt 1: Opponent: Spieler-Mana -15; nach Animationen Gap 0.1 s → Schritt 2: Opponent.Heart: HP -22; nach Animationen Gap 0.2 s → Schritt 3: Opponent.Spade: HP -22; nach Animationen Gap 0.2 s → Schritt 4: Opponent.Club: HP -22; nach Animationen Gap 0.65 s → Schritt 5: Self: Poker ziehen 1; nach Animationen Gap 0 s | (Opponent.Club.Is_Active == True AND Opponent.Heart.Is_Active == True AND Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0003.asset` |
| SM0004 / SM0004 | 11 | Schritt 4: Self.Heart: HP +15; nach Animationen Gap 0.1 s → Schritt 5: Self.Club: HP +15; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP +25; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Heart: HP +25; nach Animationen Gap 0.1 s → Schritt 8: Opponent.Spade: HP +15; nach Animationen Gap 0.1 s → Schritt 9: Opponent: Spieler-HP -20; nach Animationen Gap 0 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0004.asset` |
| SM0005 / SM0005 | 17 | Schritt 4: Self.Spade: HP +25; nach Animationen Gap 0.1 s → Schritt 5: Self.Club: HP +25; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP +25; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Heart: HP +25; nach Animationen Gap 0.1 s → Schritt 8: Opponent.Spade: HP +25; nach Animationen Gap 0.1 s → Schritt 9: Self: Poker ziehen 3; PlayerDeck.current: Deckkarten ziehen 2; nach Animationen Gap 0 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0005.asset` |
| SM0006 / SM0006 | 25 | Schritt 1: Self: Spieler-Mana +25; nach Animationen Gap 0 s → Schritt 4: Self.Spade: HP +20; nach Animationen Gap 0.1 s → Schritt 5: Self.Heart: HP +20; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP +20; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Heart: HP +25; nach Animationen Gap 0.1 s → Schritt 8: Opponent.Spade: HP +20; nach Animationen Gap 0 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0006.asset` |
| SM0007 / SM0007 | 11 | Schritt 4: Opponent.Heart: Mana -10; nach Animationen Gap 0.15 s → Schritt 5: Opponent.Spade: Mana -10; nach Animationen Gap 0.15 s → Schritt 6: Opponent.Club: Mana -10; nach Animationen Gap 0.15 s → Schritt 7: Opponent.Heart: Mana -10; nach Animationen Gap 0.15 s → Schritt 8: Opponent.Spade: HP -5; nach Animationen Gap 0.15 s → Schritt 9: Opponent.Club: HP -5; nach Animationen Gap 0.1 s → Schritt 10: Opponent.Heart: HP -5; nach Animationen Gap 0 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0007.asset` |
| SM0008 / SM0008 | 20 | Schritt 4: Opponent.Heart: Mana -15; nach Animationen Gap 0.15 s → Schritt 5: Opponent.Spade: Mana -15; nach Animationen Gap 0.15 s → Schritt 6: Opponent.Club: Mana -15; nach Animationen Gap 0.15 s → Schritt 7: Opponent.Heart: Mana -10; nach Animationen Gap 0.15 s → Schritt 9: Self: Spieler-HP +20; nach Animationen Gap 0.1 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0008.asset` |
| SM0009 / SM0009 | 20 | Schritt 4: Self.Heart: Mana +5; nach Animationen Gap 0.15 s → Schritt 5: Self.Spade: Mana +5; nach Animationen Gap 0.15 s → Schritt 6: Self.Club: Mana +5; nach Animationen Gap 0.15 s → Schritt 7: Opponent: Spieler-Mana -30; nach Animationen Gap 0.15 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0009.asset` |
| SM0010 / SM0010 | 20 | Schritt 3: Opponent: Spieler-HP -25; nach Animationen Gap 0.1 s → Schritt 4: Opponent: Poker ziehen 3; Opponent.Spade: HP -25; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Club: HP -25; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Heart: HP -25; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0010.asset` |
| SM0011 / SM0011 | 16 | Schritt 1: Self: Spieler-HP +20; nach Animationen Gap 0 s → Schritt 3: Opponent: Poker ziehen 3; Opponent: Spieler-HP -20; nach Animationen Gap 0.1 s → Schritt 4: Opponent: Poker ziehen 3; Opponent.Spade: HP -20; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Club: HP -20; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Heart: HP -20; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0011.asset` |
| SM0012 / SM0012 | 24 | Schritt 3: Opponent: Spieler-HP -15; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Spade: Mana -15; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Club: Mana -15; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Heart: Mana -15; nach Animationen Gap 0.1 s → Schritt 7: Self: Poker ziehen 2; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0012.asset` |
|  / SM0013 - Spell | 0 | Schritt 1: Opponent.Heart: HP -20; nach Animationen Gap 0.15 s → Schritt 2: Opponent.Spade: HP -20; nach Animationen Gap 0.15 s → Schritt 3: Opponent.Club: HP -20; nach Animationen Gap 0.15 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0013 - Spell.asset` |
| SM0013 / SM0013 | 18 | Schritt 2: Opponent.Spade: HP -15; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Club: HP -15; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: HP -15; nach Animationen Gap 0.5 s → Schritt 5: Opponent.Spade: HP -15; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -15; nach Animationen Gap 0 s → Schritt 7: Opponent.Heart: HP -15; nach Animationen Gap 0.1 s → Schritt 8: Self: Poker ziehen 2; Self: Spieler-HP +20; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0013.asset` |
|  / SM0014 - Spell | 0 | Schritt 1: Self.Spade: HP +20; nach Animationen Gap 0.15 s → Schritt 2: Self.Club: HP +20; nach Animationen Gap 0.15 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0014 - Spell.asset` |
| SM0014 / SM0014 | 23 | Schritt 2: Opponent.Spade: HP -10; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Club: HP -10; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: HP -10; nach Animationen Gap 0.5 s → Schritt 5: Opponent.Spade: HP -10; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -10; nach Animationen Gap 0 s → Schritt 7: Opponent.Heart: HP -10; nach Animationen Gap 0 s → Schritt 8: Self: Poker ziehen 2; Self: Spieler-HP +40; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0014.asset` |
|  / SM0015 - Spell | 0 | Schritt 1: Self.Spade: Mana +20; nach Animationen Gap 0.15 s → Schritt 2: Self.Heart: Mana +20; nach Animationen Gap 0.15 s → Schritt 3: Opponent.Heart: Mana -10; nach Animationen Gap 0.15 s → Schritt 4: Opponent.Spade: Mana -10; nach Animationen Gap 0.15 s → Schritt 5: Opponent.Club: Mana -10; nach Animationen Gap 0.15 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0015 - Spell.asset` |
| SM0015 / SM0015 | 30 | Schritt 2: Opponent.Spade: HP -10; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Club: HP -10; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: HP -10; nach Animationen Gap 0.5 s → Schritt 5: Opponent.Spade: HP -10; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -10; nach Animationen Gap 0 s → Schritt 7: Opponent.Heart: HP -10; nach Animationen Gap 0 s → Schritt 8: Self: Poker ziehen 3; Self: Spieler-Mana +50; nach Animationen Gap 0 s | (Opponent.Heart.Is_Active == True OR Opponent.Club.Is_Active == True OR Opponent.Spade.Is_Active == True) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0015.asset` |
| SM0016 / SM0016 | 18 | Schritt 2: Opponent.Heart: HP -35; nach Animationen Gap 0.15 s → Schritt 3: Opponent.Spade: HP -35; nach Animationen Gap 0.15 s → Schritt 4: Opponent.Club: HP -35; nach Animationen Gap 0.15 s → Schritt 5: Opponent: Spieler-HP -35; nach Animationen Gap 0.1 s → Schritt 6: Self: Spieler-Mana -35; nach Animationen Gap 0.15 s → Schritt 8: Self.Heart: Mana -35; nach Animationen Gap 0.15 s → Schritt 9: Self.Club: Mana -35; nach Animationen Gap 0.15 s | (Self.HP > 79) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0016.asset` |
| SM0017 / SM0017 | 24 | Schritt 2: Opponent.Heart: HP -20; nach Animationen Gap 0.15 s → Schritt 3: Opponent.Spade: HP -20; nach Animationen Gap 0.15 s → Schritt 4: Opponent.Club: HP -20; nach Animationen Gap 0.15 s → Schritt 5: Opponent: Spieler-HP -20; nach Animationen Gap 0.1 s → Schritt 6: Self: Spieler-HP +25; nach Animationen Gap 0.15 s | (Self.HP > 79) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0017.asset` |
| SM0018 / SM0018 | 32 | Schritt 2: Opponent.Heart: HP -20; nach Animationen Gap 0.15 s → Schritt 3: Opponent.Spade: HP -20; nach Animationen Gap 0.15 s → Schritt 4: Opponent.Club: HP -20; nach Animationen Gap 0.15 s → Schritt 5: Opponent: Spieler-HP -20; nach Animationen Gap 0.1 s → Schritt 6: Self: Poker ziehen 3; Self: Spieler-Mana +30; nach Animationen Gap 0.15 s | (Self.HP > 79) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0018.asset` |
| SM0019 / SM0019 | 34 | Schritt 2: Opponent.Spade: HP -30; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Spade: Mana -30; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: Mana -30; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Heart: HP -30; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -30; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Club: Mana -30; nach Animationen Gap 0.1 s → Schritt 8: Opponent: Spieler-HP -35; nach Animationen Gap 0.1 s → Schritt 9: Self: Poker ziehen 5; PlayerDeck.current: Deckkarten ziehen 1; nach Animationen Gap 0.1 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - Ability.asset` |
|  / SM0019 - FieldEffect | 0 | Keine regelwirksame Stat-/Draw-Anweisung; ggf. Animation. | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect.asset` |
|  / SM0019 - FieldAction | 0 | Schritt 2: Self.Heart: Kill (EndOfFrame); nach Animationen Gap 0.5 s → Schritt 3: Self.Club: Kill (EndOfFrame); nach Animationen Gap 0.5 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - FieldEffect/Conditioning/SM0019 - FieldAction.asset` |
|  / SM0019 - Spell | 0 | Schritt 1: Self.Heart: Kill (EndOfFrame); nach Animationen Gap 0.2 s → Schritt 2: Self.Club: Kill (EndOfFrame); nach Animationen Gap 0.2 s → Schritt 3: Opponent.Club: Kill (EndOfFrame); nach Animationen Gap 0.2 s → Schritt 4: Opponent.Spade: Kill (EndOfFrame); nach Animationen Gap 0.2 s → Schritt 5: Opponent.Heart: Kill (EndOfFrame); nach Animationen Gap 0.2 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0019 - Spell.asset` |
| SM0020 / SM0020 | 34 | Schritt 2: Opponent.Spade: HP -25; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Spade: Mana -20; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: Mana -25; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Heart: HP -20; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -20; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Club: Mana -25; nach Animationen Gap 0.1 s → Schritt 8: Self.Heart: HP +50; nach Animationen Gap 0.1 s → Schritt 9: Self: Poker ziehen 5; PlayerDeck.current: Deckkarten ziehen 1; nach Animationen Gap 0.1 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0020.asset` |
| SM0021 / SM0021 | 32 | Schritt 2: Opponent.Spade: HP -25; nach Animationen Gap 0.1 s → Schritt 3: Opponent.Spade: Mana -40; nach Animationen Gap 0.1 s → Schritt 4: Opponent.Heart: Mana -40; nach Animationen Gap 0.1 s → Schritt 5: Opponent.Heart: HP -20; nach Animationen Gap 0.1 s → Schritt 6: Opponent.Club: HP -20; nach Animationen Gap 0.1 s → Schritt 7: Opponent.Club: Mana -40; nach Animationen Gap 0.1 s → Schritt 8: Self: Spieler-Mana +75; nach Animationen Gap 0.1 s | (Self.HP > 0) | `Assets/ScriptableObjects/Figure - SpecialMoves/SM0021.asset` |
|  / SM0016 - FieldAction | 0 | Schritt 2: Self.Spade: HP -30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0016 - FieldAction.asset` |
|  / SM0017 - FieldAction | 0 | Schritt 2: Self.Heart: HP -30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0017 - FieldAction.asset` |
|  / SM0018 - FieldAction | 0 | Schritt 2: Self.Club: HP -30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Figure - SpecialMoves/SM_16_17_18 - FieldEffect/SM0018 - FieldAction.asset` |
|  / Empty SpecialMove | 0 | Keine regelwirksame Stat-/Draw-Anweisung; ggf. Animation. | Kein Block → false | `Assets/ScriptableObjects/ProtoFieldEffects/Empty FieldEffect - Do not delete!/Empty SpecialMove.asset` |
|  / Heart Self gets + 30 Mana and + 20 Healing | 0 | Schritt 1: Self.Heart: Mana +30; nach Animationen Gap 0.1 s → Schritt 2: Self.Heart: HP +30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/Heart Self gets + 30 Mana and + 20 Healing.asset` |
|  / SpecialMove - FieldEffect - Player_Self +20 Hp + 20% Load | 0 | Schritt 1: Self: Spieler-Mana +30; nach Animationen Gap 0.1 s → Schritt 2: Self: Spieler-HP +50; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/SpecialMoves/SpecialMove - FieldEffect - Player_Self +20 Hp + 20% Load.asset` |
|  / SpecialMove - FieldEffect - Club_Self + 10 ATK | 0 | Schritt 1: Self.Club: ATK +10; nach Animationen Gap 0.1 s → Schritt 2: Self.Club: DEF +5; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/SpecialMoves/SpecialMove - FieldEffect - Club_Self + 10 ATK.asset` |
|  / SpecialMove - FieldEffect - Club_Self - 10 ATK | 0 | Schritt 1: Self.Club: ATK -10; nach Animationen Gap 0.1 s → Schritt 2: Self.Club: DEF -5; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/SpecialMoves/SpecialMove - FieldEffect - Club_Self - 10 ATK.asset` |
| DeckCard - 0008 - Prototype / 5x Pokercards | 10 | Schritt 1: Self: Poker ziehen 5; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/5x Pokercards/SpecialMove - Spell - 5x Pokercards.asset` |
| DeckCard - 0009 - Prototype / A Heart for a Spade | 40 | Schritt 1: Self.Heart: Kill (EndOfFrame); nach Animationen Gap 0.75 s → Schritt 2: Opponent.Spade: Kill (EndOfFrame); nach Animationen Gap 0.3 s → Schritt 3: Self: Poker ziehen 3; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/A Heart for a Spade/SpecialMove - Spell - A Heart for a Spade.asset` |
| DeckCard - 0005 - Prototype / All to Club | 20 | Schritt 1: Self.Heart: Ziel → Club; nach Animationen Gap 0.1 s → Schritt 2: Self.Spade: Ziel → Club; nach Animationen Gap 0.1 s → Schritt 3: Self.Club: Ziel → Club; nach Animationen Gap 0.1 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/All to Club/SpecialMove - DeckCard - All to Club.asset` |
|  / Spell - Specialmove - Damage Club D | 30 | Schritt 1: Opponent.Club: HP -40; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Damage Club/Spell - Specialmove - Damage Club D.asset` |
|  / Spell - Specialmove - Destroy Opponents Spade | 40 | Schritt 1: Opponent.Spade: Kill (EndOfFrame); nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Destroy Opponents Spade/Spell - Specialmove - Destroy Opponents Spade.asset` |
|  / Spell - Specialmove - Healing Club A | 12 | Schritt 1: Self.Club: HP +10; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Club/Spell - Specialmove - Healing Club A.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 12 | Schritt 1: Self.Heart: HP +10; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart A.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 18 | Schritt 1: Self.Heart: HP +20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart B.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 25 | Schritt 1: Self.Heart: HP +20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart C.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 33 | Schritt 1: Self.Heart: HP +20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - Specialmove - Healing Heart D.asset` |
| DeckCard - 0006 - Prototype / Healing Spade defense | 20 | Schritt 1: Self.Spade: HP +30; Self.Spade: Defense=True; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Spade + Defense/SpecialMove - DeckCard - Healing Spade defense.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 12 | Schritt 1: Self.Spade: HP +10; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade A.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 18 | Schritt 1: Self.Spade: HP +20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade B.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 25 | Schritt 1: Self.Spade: HP +30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade C.asset` |
| DeckCard - 0001 - Prototype / Healing Heart | 33 | Schritt 1: Self.Spade: HP +40; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - Specialmove - Healing Spade D.asset` |
|  / Spell - Specialmove - Heart Spade Exchange | 20 | Schritt 1: Self.Heart: Mana +30; nach Animationen Gap 0.1 s → Schritt 2: Opponent.Spade: HP +30; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Heart Spade Exchange/Spell - Specialmove - Heart Spade Exchange.asset` |
| DeckCard - 0007 - Prototype / Increasing Stats for all | 30 | Schritt 1: Self.Heart: ATK +7; nach Animationen Gap 0.1 s → Schritt 2: Self.Heart: DEF +7; nach Animationen Gap 0.3 s → Schritt 3: Self.Spade: ATK +7; nach Animationen Gap 0.1 s → Schritt 4: Self.Spade: DEF +7; nach Animationen Gap 0.3 s → Schritt 5: Self.Club: ATK +7; nach Animationen Gap 0.1 s → Schritt 6: Self.Club: DEF +7; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Increasing Stats for all/Specialmove - Spell - Increasing Stats for all.asset` |
| DeckCard - 0004 - Prototype / Kill Spade for Life | 25 | Schritt 1: Self.Spade: Kill (EndOfFrame); nach Animationen Gap 0.1 s → Schritt 2: Self: Spieler-HP +55; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/SpecialMove - DeckCard - Kill Spade for Life B.asset` |
| DeckCard - 0004 - Prototype / Kill Spade for Life | 45 | Schritt 1: Self.Spade: Kill (EndOfFrame); nach Animationen Gap 0.1 s → Schritt 2: Self: Spieler-HP +40; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/SpecialMove - DeckCard - Kill Spade for Life.asset` |
| DeckCard - 0003 - Prototype / Life for Cards | 14 | Schritt 1: Self: Poker ziehen 4; Self: Spieler-HP -20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Life for Cards/SpecialMove - DeckCard - Life for Cards.asset` |
| DeckCard - 0010 - Prototype / Load for All | 5 | Schritt 1: Self: Spieler-HP -50; nach Animationen Gap 0.3 s → Schritt 2: Self.Heart: Mana +50; nach Animationen Gap 0.3 s → Schritt 3: Self.Spade: Mana +50; nach Animationen Gap 0.3 s → Schritt 4: Self.Club: Mana +50; nach Animationen Gap 0.3 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Load for All/SpecialMove - Spell - Load for All.asset` |
| DeckCard - 0002 - Prototype / Solid Club | 25 | Schritt 1: PlayerDeck.current: Deckkarten ziehen 2; Self.Club: DEF +10; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Solid Club/SpecialMove - DeckCard - Solid Club.asset` |
|  / Spell - Specialmove - Spade Opp Exchange | 22 | Schritt 1: Self.Spade: HP +20; nach Animationen Gap 0.1 s → Schritt 2: Opponent: Spieler-HP -20; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/ProtoSpells/Spade Opp Exchange/Spell - Specialmove - Spade Opp Exchange.asset` |
|  / Response - Opp loses 50 HP | 0 | Schritt 1: Opponent: Spieler-HP -50; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/Response - Opp loses 50 HP.asset` |
|  / Response - Opp Club and Heart Destroyed | 0 | Schritt 1: Opponent.Heart: Kill (EndOfFrame); nach Animationen Gap 0.25 s → Schritt 2: Opponent.Club: Kill (EndOfFrame); nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/Response - Opp Club and Heart Destroyed.asset` |
|  / SpecialMove - FieldEffect - Player_Opp -10% Load | 0 | Schritt 1: Opponent: Spieler-Mana -35; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Traps/Heart Drains for Club/SpecialMoves/SpecialMove - FieldEffect - Player_Opp -10% Load.asset` |
|  / Response - Opp loses 50 Mana | 0 | Schritt 1: Opponent: Spieler-Mana -50; nach Animationen Gap 0 s | Kein Block → false | `Assets/ScriptableObjects/Traps/Heart Energy Failure/Response - Opp loses 50 Mana.asset` |

## Bot-Voraussetzungen je Karte

Fehlt der Block, lehnt BotRunner die Karte ab. Die folgenden Prädikate sind Entscheidungshilfen des Bots, keine zentralen Spielregeln. Zusätzliche ByHolder-Filter der Assets werden vom Evaluator nicht ausgewertet.

| DeckCard | Bot-Prädikat |
|---|---|
| `Assets/Resources/Stuff/DummyStuff/DeckCard 2.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard 3.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard 4.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard 5.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard 6.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard 7.asset` | Kein Block → false |
| `Assets/Resources/Stuff/DummyStuff/DeckCard.asset` | Kein Block → false |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0001 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0002 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0003 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0004 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0005 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0006 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0007 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0008 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0009 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0010 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0011 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0012 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0013 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0014 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0015 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0016 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0017 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0018 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0019 - DC.asset` | ((Self.Spade.Is_Active == True AND Self.Spade.HP < 21) OR (Self.Spade.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0020 - DC.asset` | ((Self.Heart.Is_Active == True AND Self.Heart.HP < 21) OR (Self.Heart.HP == 0)) |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0021 - DC.asset` | ((Self.Club.Is_Active == True AND Self.Club.HP < 21) OR (Self.Club.HP == 0)) |
| `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/DeckCard - Hearts Healing Advantage.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/DeckCard - Players Destruction Advantage.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/DeckCard - Spade Club Motivator.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/ProtoSpells/5x Pokercards/DeckCard - Spell - 5x Pokercards.asset` | (Self.Club.Is_Active == True OR Self.Heart.Is_Active == True OR Self.Spade.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/A Heart for a Spade/DeckCard - Spell - A Heart for a Spade.asset` | (Opponent.Spade.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/All to Club/Spell - DeckCard - All to Club.asset` | (((Opponent.Club.Is_Active == True AND Self.Club.Is_Active == True) OR (Opponent.Club.Is_Active == True AND Self.Heart.Is_Active == True)) OR (Opponent.Club.Is_Active == True AND Self.Spade.Is_Active == True)) |
| `Assets/ScriptableObjects/ProtoSpells/Damage Club/Spell - DeckCard - Damage Club D.asset` | (Opponent.Club.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/Destroy Opponents Spade/Spell - DeckCard - Destroy Opponents Spade.asset` | (Opponent.Spade.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/Empty DeckCard - Do not delete!.asset` | Kein Block → false |
| `Assets/ScriptableObjects/ProtoSpells/Healing Club/Spell - DeckCard - Healing Club A.asset` | (Self.Club.Is_Active == True AND Self.Club.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart A.asset` | (Self.Heart.Is_Active == True AND Self.Heart.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart B.asset` | (Self.Heart.Is_Active == True AND Self.Heart.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart C.asset` | (Self.Heart.Is_Active == True AND Self.Heart.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart D.asset` | (Self.Heart.Is_Active == True AND Self.Heart.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade + Defense/Spell - DeckCard - Healing Spade defense.asset` | (Self.Spade.Is_Active == True AND Self.Spade.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade A.asset` | (Self.Spade.Is_Active == True AND Self.Spade.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade B.asset` | (Self.Spade.Is_Active == True AND Self.Spade.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade C.asset` | (Self.Spade.Is_Active == True AND Self.Spade.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade D.asset` | (Self.Spade.Is_Active == True AND Self.Spade.HP < 21) |
| `Assets/ScriptableObjects/ProtoSpells/Heart Spade Exchange/Spell - DeckCard - Heart Spade Exchange.asset` | (Self.Heart.Is_Active == True AND Self.Heart.Mana < 41) |
| `Assets/ScriptableObjects/ProtoSpells/Increasing Stats for all/DeckCard - Spell - Increasing Stats for all.asset` | (Self.Heart.Is_Active == True OR Self.Club.Is_Active == True OR Self.Spade.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/Spell - DeckCard - Kill Spade for Life B.asset` | (Self.HP < 81) |
| `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/Spell - DeckCard - Kill Spade for Life.asset` | (Self.HP < 81) |
| `Assets/ScriptableObjects/ProtoSpells/Life for Cards/Spell - DeckCard - Life for Cards.asset` | (Self.HP > 79) |
| `Assets/ScriptableObjects/ProtoSpells/Load for All/DeckCard - Spell - Load for All.asset` | (((Self.HP > 139 AND Self.Heart.Is_Active == True) OR (Self.HP > 139 AND Self.Club.Is_Active == True)) OR (Self.HP > 139 AND Self.Spade.Is_Active == True)) |
| `Assets/ScriptableObjects/ProtoSpells/Solid Club/Spell - DeckCard - Solid Club.asset` | (Self.Club.Is_Active == True) |
| `Assets/ScriptableObjects/ProtoSpells/Spade Opp Exchange/Spell - DeckCard - Spade Opp Exchange.asset` | Kein Block → false |
| `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/DeckCard - Club Attack Failure.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/DeckCard - Heart Club Disaster.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/Traps/Heart Drains for Club/DeckCard - Heart Drains for Club.asset` | (Self.HP > 0) |
| `Assets/ScriptableObjects/Traps/Heart Energy Failure/DeckCard - Heart Energy Failure.asset` | (Self.HP > 0) |

## Tatsächlich ausgewählte Demodecks

Quelle: `Assets/Scenes/SampleScene.unity`, beide `PlayerDeck.startupDeckSource = BackDeck_1`. Die Liste löst die Deck-GameObjects und deren `DeckCardDisplay.card`-Overrides auf. Zahlen sind Kopien im Startdeck vor Ziehungen; kostenlos gesetzte Anfangsfiguren sind davon getrennt. 0 bedeutet hier nicht enthalten, nicht unimplementiert.

| Karte / Asset | Kategorie | P1 | P2 |
|---|---|---:|---:|
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0001 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0002 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0003 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0004 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0005 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0006 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0007 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0008 - DC.asset` | Figur | 0 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0009 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0010 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0011 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0012 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0013 - DC.asset` | Figur | 0 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0014 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0015 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0016 - DC.asset` | Figur | 2 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0017 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0018 - DC.asset` | Figur | 1 | 1 |
| `Assets/ScriptableObjects/DeckCards/Figure-DeckCards/F0019 - DC.asset` | Figur | 2 | 1 |
| `Assets/ScriptableObjects/ProtoFieldEffects/Hearts Healing Advantage/DeckCard - Hearts Healing Advantage.asset` | Artefakt/Platzhalter | 2 | 1 |
| `Assets/ScriptableObjects/ProtoFieldEffects/Players Destruction Advantage/DeckCard - Players Destruction Advantage.asset` | Artefakt/Platzhalter | 2 | 2 |
| `Assets/ScriptableObjects/ProtoFieldEffects/Spade Club Motivator/DeckCard - Spade Club Motivator.asset` | Artefakt/Platzhalter | 2 | 2 |
| `Assets/ScriptableObjects/ProtoSpells/5x Pokercards/DeckCard - Spell - 5x Pokercards.asset` | Zauber | 2 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/A Heart for a Spade/DeckCard - Spell - A Heart for a Spade.asset` | Zauber | 1 | 3 |
| `Assets/ScriptableObjects/ProtoSpells/All to Club/Spell - DeckCard - All to Club.asset` | Zauber | 2 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Damage Club/Spell - DeckCard - Damage Club D.asset` | Zauber | 2 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Destroy Opponents Spade/Spell - DeckCard - Destroy Opponents Spade.asset` | Zauber | 1 | 2 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Club/Spell - DeckCard - Healing Club A.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart A.asset` | Zauber | 0 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart C.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Heart/Spell - DeckCard - Healing Heart D.asset` | Zauber | 0 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade + Defense/Spell - DeckCard - Healing Spade defense.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade A.asset` | Zauber | 0 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade C.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Healing Spade/Spell - DeckCard - Healing Spade D.asset` | Zauber | 0 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Heart Spade Exchange/Spell - DeckCard - Heart Spade Exchange.asset` | Zauber | 2 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Increasing Stats for all/DeckCard - Spell - Increasing Stats for all.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Kill Spade for Life/Spell - DeckCard - Kill Spade for Life B.asset` | Zauber | 2 | 2 |
| `Assets/ScriptableObjects/ProtoSpells/Life for Cards/Spell - DeckCard - Life for Cards.asset` | Zauber | 1 | 0 |
| `Assets/ScriptableObjects/ProtoSpells/Load for All/DeckCard - Spell - Load for All.asset` | Zauber | 2 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Solid Club/Spell - DeckCard - Solid Club.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/ProtoSpells/Spade Opp Exchange/Spell - DeckCard - Spade Opp Exchange.asset` | Zauber | 1 | 1 |
| `Assets/ScriptableObjects/Traps/Club Attacks Opponent gets damaged/DeckCard - Club Attack Failure.asset` | Falle | 1 | 2 |
| `Assets/ScriptableObjects/Traps/FatalClubHeartFailure/DeckCard - Heart Club Disaster.asset` | Falle | 2 | 1 |
| `Assets/ScriptableObjects/Traps/Heart Drains for Club/DeckCard - Heart Drains for Club.asset` | Falle | 0 | 1 |
| `Assets/ScriptableObjects/Traps/Heart Energy Failure/DeckCard - Heart Energy Failure.asset` | Falle | 2 | 1 |
| **Summe** | | **52** | **52** |

Kategorieverteilung der ausgewählten Decks:
- P1: 19 Figur, 22 Zauber, 6 Artefakt/Platzhalter, 5 Falle.
- P2: 23 Zauber, 19 Figur, 5 Artefakt/Platzhalter, 5 Falle.

Die Szene enthält zusätzlich MainDeck/BackDeck_2/BackDeck_3-Konfigurationen; sie sind nicht die ausgewählte Demoquelle. F0020/F0021 sind im Daten-/Bibliotheksbestand vorhanden, aber in keinem dieser beiden ausgewählten 52er-Decks. P1 enthält F0008 und F0013 nicht, dafür F0016/F0019 doppelt; P2 enthält F0001–F0019 jeweils einmal.

## Konkrete Datenabweichungen

- Healing Heart C/D: Beschreibungen +30/+40 HP, serialisierte Moves jeweils +20 HP bei Spielkosten 25/33. Die Beschreibung ist daher kein verlässlicher Effektbeleg.
- F0021 Club Master Helios: Summon-/Passivreferenzen des F0019-Komplexes; gebundene Passiv-ID F0019. Beabsichtigte Zuordnung offen.
- SM0002: Figuren-HP-Schritt mit Farbe None findet keine Figur; Deckdraw verwendet wie alle Runner-Deckdraws die globale PlayerDeck-Instanz.
- Feld-/Passiv-Moves: Self/Opponent oben beschreibt den Runner. Beginnt der Move mit Opponent, kehrt der Feldcontroller den Kontext vorher um; auch rein visuelle erste Schritte können dies verursachen.
- Assets mit Namen wie 20HP oder 20Load sind nicht automatisch auf diese Zahlen festgelegt. Die Tabellen geben tatsächliche Integer-Deltas wieder.

- F0019-Passiv: Action, StatChange und ReverseStatChange referenzieren denselben Kill-Move. Der Figurenpassivpfad kann ihn beim Eintritt sowohl als Stat als auch als Action starten und beim Bedingungsaustritt nochmals als Reverse. Die Payload ist kein inverser Statbonus.

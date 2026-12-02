# Modulare Special Moves

## Figuren-Intro und Startzeit

Bei einem Custom-Move im **SpecialMove Graph** auf **Figure Intro** klicken oder im Asset-Inspector **Figure Intro** aufklappen. **Cinematic Introduction** aktiviert das Porträt der ausführenden Figur mit dem Namen des Moves. **Preview Figure** wählt das Artwork für **Play Preview** im Editor. Modulare Moves haben dieselben Zeitregler in ihrer Präsentationsansicht.

- Beim Einfliegen des Porträts startet einmal das Profil **Special Move Intro Whoosh**. Für einen eigenen Einflug-Sound unter **Fly-in sound** ein Soundprofil zuweisen. Ein leeres Feld verwendet den Standardklang.
- **Move start → After Intro** ist die Voreinstellung. Der Move startet nach der **Intro Duration** und der optionalen **Delay after intro (s)**. Bei einfacher Abspielgeschwindigkeit ergeben 0,8 Sekunden Intro und 0,2 Sekunden Pause einen Start nach einer Sekunde.
- Mit **Move start → During Intro** legt **Start at (%)** den Zeitpunkt innerhalb des Intros fest. Bei 0 % startet der Move zusammen mit dem Einflug, bei 50 % eines 0,8-Sekunden-Intros nach 0,4 Sekunden. Das Porträt blendet in beiden Fällen bis zum Ende aus.
- Der gewählte Zeitpunkt gilt für den Aktivierungssound, die Effektsequenz und den ersten Regelschritt, auch bei einer Move-Kette. Die Figurenkosten werden bei der Aktivierung bezahlt. Ein übersprungenes Intro verursacht weder Einflug-Sound noch Wartezeit, etwa bei **Reduced** oder **Off**.
- Für Custom-Figurenfähigkeiten beträgt die Voreinstellung 0,65 Sekunden Intro und 0 Sekunden Pause. **Skip When Linked** ist bei Custom-Moves voreingestellt, damit eine Kette einmal das Intro des Haupt-Moves zeigt. Für ein eigenes Intro eines Teil-Moves diese Option an dessen Asset ausschalten. **Show Without Figure** erlaubt das Intro auch bei Aufrufen ohne Quellfigur, mit verfügbarem Zauber-Artwork oder Move-Titel.

## Ganze Moves im Custom-Graph verketten

1. Im Projektfenster **Create → TCG → Custom Move Sequence** wählen. Das neue Custom-Asset enthält einen Sequenzschritt mit einem freien Platz. In einem vorhandenen Move unter **Window → TCG → SpecialMove Graph** mit **+ Move Sequence** einen solchen Schritt ergänzen. Im Inspector lässt sich bei einem vorhandenen Element auch **Step Type → Move Sequence** wählen.
2. Unter **Moves** die gewünschten SpecialMove-Assets aus dem Projekt zuweisen. Die Liste läuft von oben nach unten. Für eine Folge A, B, A darf dasselbe Asset zweimal in der Liste stehen. **Next Gap (s)** bestimmt die Pause zwischen dem Ende der Liste und dem nächsten Graph-Schritt.
3. Die Fähigkeit wie jeden anderen Custom-Move zuweisen. Beim Aktivieren einer Figurenfähigkeit werden die Kosten des Haupt-Moves einmal bezahlt. Jeder verknüpfte Move führt seine eigenen Regel- und Animationsschritte mit dem Besitzer und der Spielerperspektive des Haupt-Moves aus. Bei Zaubern bleibt die Quellkarte für Auswahlmenüs verfügbar.

Der nächste Listeneintrag wartet auf die Auflösung des vorherigen Moves einschließlich Kartenauswahl, Figurenbewegung und konfigurierter Zeitabstände. Endliche Partikeleffekte dürfen auslaufen. Bei geloopten Emittern endet die Emission am Move-Ende. Soundprofile können über diese Grenze hinweg ausklingen. Für einen verknüpften modularen Move wartet die Liste auch auf dessen sichtbare Präsentation. Ein leerer Eintrag wird übersprungen. Verweist ein Move direkt oder über weitere Moves auf einen gerade laufenden Vorfahren, überspringt der Runner diesen Verweis und meldet ihn in der Unity-Konsole.

## Einen Move für eine Figur erstellen

1. **Window → TCG → SpecialMove Graph** öffnen. **New from Preset…** zeigt die Vorlagen aus `Assets/ScriptableObjects/Modular Special Moves/Presets` und erstellt eine eigenständige Kopie der Auswahl. **Copy selected move** übernimmt das aktuell im Fenster geladene Asset. **New Modular…** beginnt mit einem einzelnen Impact-Schritt.
2. Namen, Kosten, Beschreibung und gegebenenfalls die Bot-Bedingung eintragen. Unter **Effect sequence** mit **+** einen Schritt ergänzen und unter **Kind** den Typ wählen. Den Schritt am Griff an die gewünschte Position ziehen. **Delay** ist die Pause nach seinem Vorgänger. **Cue Sound** startet ein Soundprofil mit dem Schritt.
3. Unter **Preview figure** eine Figur wählen und **Play Preview** drücken. Die Edit-Mode-Vorschau spielt den Einflug-Sound und zeigt das Porträt über den modularen Effekten. Das Modellspielfeld hat zwei Basen und sechs Figurenpositionen. Es verwendet das Modell der gewählten Figur und Platzhalter für die anderen Figuren.
4. Unter **Gameplay / Custom Steps** Regelbefehle oder direkt am Move gespeicherte Animationen bearbeiten. Ein Feuerball gegen die gegnerische Basis braucht etwa Zielspieler **Opponent**, Integer-Stat **Player Health** und ein negatives Delta. Das Projektil und seine Explosion können denselben Regelbefehl verwenden.
5. **Save Move** im modularen Bereich speichert das Asset. Für eine regulär aktivierbare Figurenfähigkeit die Kopie im `Figure`-Asset unter `SPECIAL_A` zuweisen. `SPECIAL_B` wird beim regulären Ausspielen der Figur auch als Beschwörungseffekt verwendet. Die tatsächlichen Special-Kosten stehen in `SPECIALMOVE_LOAD_COST`. Die vorhandene Figurenanzeige und Teile des Bots lesen zusätzlich `FIGURE_COST_SPC`. Für eine neue Fähigkeit beide Angaben abstimmen. Der Bot benötigt außerdem einen passenden `MakeSenseEvaluation_Block`.

**Save as Preset…** speichert eine vollständige Kopie einschließlich Regeln, Kosten, Bedingung und visueller Sequenz. Theme-, Sprite- und Audioreferenzen werden gemeinsam genutzt. Eine Änderung am Theme-Asset betrifft dessen Nutzer. Für eine individuelle Farbgebung genügt **Override Colors** am Schritt.

## Figurenbewegungen und MasterMagicFX

- **Custom Animation** spielt die `SpecialAnimations` eines verknüpften Custom-Moves ab. Über **Choose animation preset…** stehen **Astral Hover** (Schweben mit violetter Aura) und **Vault** (Sprung mit Landung) zur Auswahl. Mit **Create animation preset…** einen eigenen Baustein anlegen und mit **Inspect animation preset** bearbeiten. Im Standardordner `Animations` gespeicherte Bausteine erscheinen in der Auswahl. Das Objektfeld akzeptiert auch vorhandene Custom-Moves aus anderen Ordnern. Änderungen am Baustein gelten für alle Moves, die ihn verwenden.
- **Figur und Aura gleichzeitig** in derselben `Special Animations`-Zeile konfigurieren. **Use Figure → Self**, **Target Sign → None** bindet die ausführende Figur. **Figure Anim → Hover** bzw. **Stomp** wählt die Bewegung. Für eine Aura zusätzlich **Use Particle** aktivieren, ein ParticleSystem zuweisen, **Target-Pos-Root → Figure** und **Particle Move Mode → Snap** setzen. Der Effekt folgt dem bewegten Modell. Mehrere Zeilen können über **Step Gap** zeitlich versetzt starten. Ein positiver Wert hält den zugehörigen Partikeleffekt für diese Dauer, mindestens bis zum Ende seiner Partikelbewegung.
- **Animation direkt an Soul Drain anhängen** über **Gameplay / Custom Steps → + Add Step**. Für einen reinen Animationsschritt **Use Stats** abwählen, die Liste **Special Animations** erweitern und etwa einen Hover eintragen. Im Modular-Modus laufen diese direkt gespeicherten Animationen nach dem letzten Schritt der **Effect sequence**. Soll das Schweben vor dem Absaugen oder zwischen zwei Effekten liegen, das Animationspreset als **Custom Animation** an die gewünschte Stelle ziehen.
- **Particle Prefab** instanziert das vollständige Unity-Prefab samt untergeordneten Emittern und Materialien. Über **Choose MasterMagicFX effect…** einen Effekt aus dem Paket auswählen oder ein eigenes Effekt-Prefab aus dem Projekt ins Objektfeld ziehen. **Particle Path** hält es am Ziel, bewegt es vom Auslöser zum Ziel oder in Gegenrichtung. **Duration**, **Prefab Scale**, **Prefab Euler** und **Prefab Offset** bestimmen Abspieldauer, Größe, Drehung und Weltversatz. Bei geloopten Partikeln begrenzt die Dauer die Wiedergabe.
- **Overlay** verwendet das 2D-Muster und das Theme des Moves. Farbe, Deckkraft, Größe, Intensität, Textur und Partikeldichte gehören zu diesem Schritttyp.

Einen selbst gebauten Graph-Schritt per Rechtsklick auf den Knoten und **Save animations as preset…** sichern. Die Kopie enthält die Animationszeilen samt Audio, Partikeln und Zeitabständen. Sie steht anschließend unter **Choose animation preset…** zur Verfügung. Bei fliegenden Prefabs richtet **Face Travel** die Vorwärtsachse am Flugweg aus.

## Bibliothek und Beispiele

Die 15 Theme-Assets kombinieren eine Palette, ein Kartensymbol, eine vorhandene Partikeltextur aus MasterMagicFX und eine Partikelbewegung. Weitere Themen lassen sich über **Create → TCG → Modular Move Theme** anlegen. Alle 14 Muster akzeptieren dieselben Themen. Für **Own Figures** und **Enemy Figures** begrenzt der optionale Sign-Filter die sichtbaren Ziele. **Current Target** liest das beim Start verbundene Figurenziel. Eine leere Zielmenge lässt den betreffenden visuellen Schritt stumm verstreichen.

| Beispiel | Inszenierung | Regelbefehle im Beispiel |
|---|---|---|
| Fireball | Feuerprojektil mit Explosion am Trefferpunkt | 18 Schaden an der gegnerischen Basis |
| Soul Drain 3D | Astral Hover mit Aura, Absorb-Prefab von der gegnerischen Basis zur Figur, Heilung an der eigenen Basis | 12 Basisschaden, 8 Basisheilung |
| Fireball 3D | Vault, Feuerprojektil zur gegnerischen Basis, Feuerexplosion am Ziel | 18 Schaden an der gegnerischen Basis |
| Eternal Winter | Frostwelle über das Feld, danach Frostzeichen an den gegnerischen Figuren | Je 7 Mana von gegnerischem Heart, Spade und Club abziehen, sofern vorhanden |
| Blood Frenzy | Blutaura, Schattenprojektil, Einschlag und Puls | 5 eigene Basis-HP einsetzen, 20 gegnerische Basis-HP abziehen |

Im Ordner `Presets` liegen zwölf vollständige Moves. Die beiden 3D-Varianten übernehmen Regelbefehle und Kosten ihrer Ausgangsvorlagen. Die fünf Soundprofile in `Sounds` verwenden vorhandene Projektclips für Schweben, Absaugen, Heilung, Absprung und Explosion. Profile lassen sich pro Baustein oder Sequenzschritt austauschen.

## Architektur und Betriebsgrenzen

- `SpecialMove.mode` unterscheidet Custom (0) und Modular (1). Bestehende Assets ohne dieses Feld fallen auf Custom. Der vorhandene Graph bleibt für individuelle Animationen und für die Regelbearbeitung verfügbar.
- `SpecialMoveController` bezahlt Figurenkosten und startet den `SpecialMoveRunner`. Beim Öffnen spielt die Intro-Ansicht den Einflug-Sound. Erreicht ihre Uhr den eingestellten Move-Start, beginnt der Runner mit Aktivierungssound, Effektsequenz und Regeln. Ein früh gestarteter Move kann seine Regeln noch während des Porträts ausführen. Eine Kette wartet vor dem nächsten Eintrag auch auf das Ende des zugehörigen Intros. Gleichzeitig angeforderte Intros laufen nacheinander. `ModularWorldSequence` plant die Animationen. `ModularWorldPlayback` bewegt die Figurenmodelle und simuliert die Partikel in Vorschau und Match. Der Regeltreffer kann vor dem sichtbaren Einschlag wirksam sein.
- `ModularMoveBoard` erfasst Figuren-, Basis- und Effektpositionen vor der ersten Regeländerung. So kann ein Treffer am ursprünglichen Ort einer inzwischen entfernten Figur erscheinen. Visuelle Ziele folgen derselben Self/Opponent-Perspektive wie die Regelschritte. Die Autoren legen visuelle Ziele und Regelziele separat fest.
- `ModularMovePlayer` und `ModularMoveView` zeichnen ein eingabedurchlässiges UI-Toolkit-Overlay. Die Einführung verwendet die Projektschrift Grenze Gotisch, Figurenporträt, bewegte Schrift, Lichtakzente und optional eine animierte Kinoblende. Screen Shake nutzt die vorhandenen Canvas-Ziele von `CameraShake`. Sound läuft über `SoundProfileController`. **Summon** und **Transformation** materialisieren ein Sprite. Eine regelwirksame Beschwörung oder Zustandsänderung braucht den entsprechenden Gameplay-Pfad.
- Am Szenenobjekt `SpecialMoveController` stehen **Modular Playback** und **Modular Playback Speed** (0,25–4) zur Verfügung. **Full** zeigt Figuren-Intros und die vollständige modulare Effektsequenz. **Reduced** überspringt Intros und vereinfacht modulare Effekte. **Off** überspringt Intros und modulare Präsentationen. Beim Move-Start kann eine neue modulare Effektsequenz die laufende ersetzen und deren Modellpose zurücksetzen.
- Für Stapelerstellung kann ein Werkzeug ein Preset als Unity-Textasset kopieren, ihm eine neue Asset-GUID und Move-ID geben und `presentation.sequence` sowie `Stats` bearbeiten. Die Enumwerte stehen in `ModularMoveTheme.cs` und `SpecialMove.cs`. Vorhandene Themes und Sounds werden über ihre Asset-GUID referenziert. Eine Kopie erhält ihre Figurenbindung erst durch die Referenz am gewünschten `Figure`-Asset.

Für bestehende Szenen ist keine manuelle Panel- oder Prefab-Verknüpfung vorgesehen. Die Edit-Mode-Vorschau verwendet Beispielpositionen. Die Abnahme von Lesbarkeit, Trefferposition, Shake, Lautstärke und Verhalten bei mehreren Aktivierungen auf dem tatsächlichen Spielfeld erfordert einen gesonderten Unity-Test. Eine Multiplayer-Simulation ist im Projekt weiterhin offen.

## Statischer Prüfstand am 29.11.2026

Der C#-Compiler aus Unity 6000.2.8f1 hat die Laufzeitskripte mit Editor- und Windows-Player-Defines sowie die Editor-Erweiterung erfolgreich übersetzt. Grundlage waren die lokalen Bee-Compilerargumente mit den neuen Quelldateien. Der Player-Check ließ einen im Cache aufgeführten, lokal fehlenden generierten Visual-Scripting-AOT-Stub aus. Es wurde kein Player gebaut und kein Spiel gestartet.

Die Prüfung der 92 vorhandenen SpecialMove-Assets ergab, dass alle den Standard **After Intro** verwenden. Beim neuen Einflugprofil wurden der Verweis auf die WAV-Datei, der sofortige Start und die einmalige Wiedergabe geprüft. Der tatsächliche Höreindruck und das Zusammenspiel mit einem vorgezogenen Move-Start sind offen.

Die YAML-Prüfung erfasste 15 Themen, zwölf Move-Presets mit 27 Sequenzschritten und 19 Regeleinträgen sowie zwei Custom-Animationspresets. Beide 3D-Varianten haben dieselben Regeleinträge, Kosten und Bot-Bedingungen wie ihre jeweilige Ausgangsvorlage. Die fünf MasterMagicFX-Referenzen zeigen auf die vorgesehenen Prefab-Wurzeln bzw. das Wurzel-ParticleSystem der Aura. Zusammen enthalten sie 47 ParticleSystems. Alle fünf neuen Soundprofile verweisen auf lesbare WAV-Dateien.

Die Materialprüfung fand im gekauften Paket drei lokal fehlende Textur-GUIDs. Zwei stehen auf dem alten Feld `_Main`, das der zugewiesene Shadergraph nicht verwendet. Die dritte steht auf zwei transparent konfigurierten `NullParticle`-Materialien. Die visuelle und akustische Abnahme in Unity steht aus.

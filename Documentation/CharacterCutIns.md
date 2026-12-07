# Special-Move-Character-Cut-ins

Stand: 03.12.2026. Die Figurenillustration erscheint vor dem bestehenden Figuren-Intro. Danach läuft die vorhandene Special-Move-Pipeline weiter, einschließlich Blargschs Essenzraub, Zielauflösung, Kosten, Schaden, Manaänderungen und VFX.

## Einrichtung und weitere Figuren

Blargsch (`F0007`) referenziert `Assets/ScriptableObjects/Figures/BlargschCutIn.asset`. Das Profil enthält das vorhandene transparente Goblin-Sprite und den Taunt „So much mana, so little talent. I'll put it to better use.“ Eine Sprachaufnahme wurde nicht mitgeliefert; das Voice-Feld bleibt leer.

1. Im Projektfenster **Create → TCG → Character Cut-in → Character** wählen.
2. Illustration, Anzeigenamen und Taunts eintragen; optional pro Taunt einen AudioClip zuweisen.
3. Das Profil im vorhandenen `Figure`-Asset unter **Character Cut In** zuweisen.
4. Nur für abweichende Gruppen **Override Timing / Motion / Text / Effects / Audio** einschalten. Unmarkierte Gruppen lesen die globalen Einstellungen direkt. Ein zusätzliches Skript oder ein Animator pro Figur ist nicht nötig.

Globale Vorgaben: `Assets/Resources/CharacterCutInDefaults.asset`. Der `CharacterCutInPlayer` sitzt am bestehenden `SpecialMoveController` und referenziert ausdrücklich `GUI-Canvas-P1/SpecialMoveArtwork`. Dieses Image wird für beide Spieler verwendet. Das Setup-Menü **Tools → Oathwood → Character Cut-in → Set up Blargsch in current scene** verbindet diese Objekte idempotent. Es erzeugt kein Ersatz-Artwork, wenn das vorbereitete Image fehlt.

Das Image bleibt außerhalb einer Präsentation deaktiviert. Sein gespeicherter RectTransform wurde beibehalten: Anchors/Pivot `(0.5, 0.5)`, Anchored Position `(352.97, -189.85)`, Size Delta `(112.1, 142.36)`, lokale Skalierung `(3.4, 3.4, 3.4)`. Die Präsentation projiziert diese Vorlage vom ursprünglichen Canvas auf die Bildschirmfläche, erhält das Sprite-Seitenverhältnis und nutzt konfigurierbare relative Offsets. Der ursprünglich deaktivierte Preserve-Aspect-Schalter wird nur während des Cut-ins aktiviert und anschließend zurückgesetzt.

## Inspector-Optionen

| Gruppe | Einstellungen |
|---|---|
| Figur | Aktivierung, Hauptsprite/Varianten, Anzeigename, zufällige oder sequenzielle Taunts, AudioClip pro Taunt, zwei Akzentfarben, Skalierung, Offset, Spiegelung, Anchor-/Pivot-/Größen-Overrides |
| Timing | Anfangspause, Eintritt, Präsentation, Austritt, Pause vor Move, optionaler Austrittsüberlapp, Sprachlängenanpassung, Min/Max, Geschwindigkeit, verkürzte Haltezeit |
| Bewegung | Ein-/Austrittsrichtung oder explizite Positionsoffsets, AnimationCurves, Overshoot, drei Deckkraft-/Skalierungswerte, Idle-Amplitude/Frequenz, Atmung, Schweben, Mausparallaxe, kurzer Impuls |
| Text | TMP-Font, Schriftgrößen, Farbe, Outline, Schatten, Ausrichtung, Anchor/Offset/Größe, Name, Container-Sprite/Farbe/Deckkraft, Typewriter/Tempo, Ein-/Austrittsversatz und Fade |
| Effekte | Dimming/Farbe/Fades, optionaler Hintergrund-Blur, Vignette, Randlicht, Bewegungsspuren, Funken, Lichtstreifen, Hintergrundakzente, Flash, gemeinsame und phasenspezifische ParticleSystem-Prefabs |
| Audio | Eintritt/Austritt, getrennte Lautstärken, Pitchvariation für SFX, Musikabsenkung und Rückkehrdauer |

**Normal / Shortened / Disabled** werden global konfiguriert; der Szenencontroller kann den Modus lokal überschreiben. Shortened begrenzt die Haltezeit und blendet eine noch laufende Stimme beim Austritt aus. Die normale Sprachlängenanpassung berücksichtigt die Animationsgeschwindigkeit, ohne die Stimme zu beschleunigen. Die konfigurierte Maximaldauer bleibt eine harte Grenze.

**Escape**, **Leertaste** oder `CharacterCutInPlayer.Skip()` überspringen ausschließlich die Präsentation. Der bereits gestartete Runner setzt seinen Move fort. `Cancel(ticket)` erlaubt einem Runner nur den Abbruch seiner eigenen Präsentation. Standardmäßig gibt es keinen Überlapp; ein positiver `Exit Overlap` kann den vorhandenen Move bereits während des Austritts beginnen lassen.

Die Effektstärken lassen sich einzeln auf null setzen. Die Partikel-Prefabs sind optionale Welt-Partikeleffekte vor der aktiven Kamera; die leichten Standardfunken werden dagegen im UI-Mesh gezeichnet. Der optionale Blur verwendet einen einmal aufgenommenen, wiederverwendbaren Bildschirm-RenderTexture und neun Shader-Samples. Er zeigt während des Cut-ins ein eingefrorenes Spielfeld, keinen kontinuierlichen Postprocessing-Blur. Er ist standardmäßig ausgeschaltet und blendet während des Austritts aus.

## Vorschau und Prüfstand

**Tools → Oathwood → Character Cut-in → Preview** öffnet eine isolierte Editor-Vorschau ohne Kampf oder Spielregelaufruf. Auch die Inspectors von Profil und Player bieten einen Vorschauknopf.

- **Gesamt**, **Eintritt**, **Taunt**, **Austritt** und **Stopp**.
- Freier Taunt-Index; `−1` verwendet die Auswahlregel.
- 1920 × 1080, 1366 × 768, 2560 × 1080 und 1080 × 1920.
- Einstellungen im Profil verändern und erneut starten. **Overrides auf globale Vorgaben zurücksetzen** stellt die Vererbung wieder her und unterstützt Undo.
- Weltpartikel und den Screenshot-Blur im Game View prüfen. Die Editor-Vorschau nutzt eine neutrale Hintergrundfläche.

**Run Play Mode Checks** erstellt eine vorübergehende Testaufstellung und verlässt anschließend den Play Mode. Die Szene und Figurenassets werden nicht mit den Testwerten gespeichert. **Check Preview Resolutions** exportiert die vier Vorschauformate. Ergebnisse, Bilder und Video liegen unter `Documentation/CharacterCutInQA`.

## Integration, Zustandsbesitz und Grenzen

- `Figure.characterCutIn` hält die figurspezifische Referenz. `CutInDefaults` enthält die globalen Gruppen; `CharacterCutIn` schaltet deren Overrides ein.
- `SpecialMoveController.StartCharacterCutIn` berücksichtigt reale Caster beider Seiten. Verknüpfte Teil-Moves, Zauber und Feldreaktionen ohne Caster erhalten keinen zusätzlichen Figuren-Cut-in.
- `SpecialMoveRunner` wartet vor seinem bestehenden Intro auf ein Präsentationsticket. Fehler, Skip und deaktivierter Presenter geben dieses Ticket frei. Bei Zerstörung des Runners werden Präsentation und vorhandener Figurenlock bereinigt; ein abgebrochener Runner löst keinen nachträglichen Angriff aus.
- `CharacterCutInPlayer` besitzt ausschließlich UI, eigene Audioquellen, temporäre Musiklautstärke und UI-Navigation. Das bestehende Artwork wird vorübergehend in den gemeinsamen Overlay-Canvas eingeordnet. Parent, Sibling, Anchors, Pivot, Größe, Position, Skalierung, Rotation, Sprites, Image-Typ, Farbe, Maskierung, Raycast und Preserve Aspect werden zurückgestellt; im Ruhezustand bleibt das Image unsichtbar.
- Der Overlay-Canvas blockiert Pointer-Eingaben. Die vorhandenen Figuren-/Token-Aktionspanels beachten die Cut-in-Eingabesperre auch für Tastaturkürzel. UI-Navigation wird für die Präsentation ausgesetzt und anschließend wiederhergestellt. Es wird kein `Time.timeScale` verändert.
- Gleichzeitig wird höchstens ein Cut-in angezeigt. Ein weiterer unabhängig gestarteter Move erhält dann keine zweite Präsentation und setzt seine bestehende Ausführung fort. Der vorhandene Figurenlock verhindert doppelte Aktivierung derselben Figur.
- Taunts, Spritevarianten und Sound-Pitch verwenden einen eigenen `System.Random`; der Gameplay-Zufallszustand wird nicht verändert. Sequenzielle Taunt-Indizes liegen beim Player, nicht im geteilten Asset.
- UI-Objekte, Textmaterialien und konfigurierte Partikelinstanzen werden wiederverwendet. Das Atmosphärenmesh ist begrenzt und erzeugt keine Partikel-GameObjects pro Frame.

**Multiplayer-Grenze:** Das Projekt besitzt noch keine deterministische Netzwerksimulation oder autoritative Ereigniswarteschlange. Der Cut-in verändert keine Regelpayloads und benötigt keine synchronisierten kosmetischen Zufallswerte. Eine echte Online-Integration muss Präsentationsdauer/Skip von der autoritativen Regelreihenfolge entkoppeln; die vorhandene lokale Coroutine-Pipeline allein garantiert diese Reihenfolge nicht.

## Geänderte Dateien

- Neu: `Assets/Scripts/SpecialMove/CutIn/{CharacterCutIn,CutInDefaults,CharacterCutInPlayer,CutInAtmosphere}.cs` und `Assets/Resources/CharacterCutInBlur.shader`.
- Neu: `Assets/Editor/CharacterCutInEditor.cs`, `CharacterCutInQA.cs` sowie globale Vorgaben und Blargschs Profilasset.
- Ergänzt: `Figure.cs`, `SpecialMoveController.cs`, `SpecialMoveRunner.cs`, `FigureActionPanel.cs`, `GuardTokenActionPanel.cs`.
- Verdrahtet: `SampleScene.unity` und `F0007.asset`. Die SM0007-Regeln und die vorhandene Essenzraub-Choreografie wurden nicht geändert.
- Originalfassungen der betroffenen vorhandenen Skripte und der Szene: `Documentation/CharacterCutInBackup`, als `.txt` außerhalb von Assets. Kein Commit erstellt.

## Verifikation

**103 Play-Mode-Prüfungen bestanden, keine während dieses Laufs erfassten Errors/Exceptions.** Geprüft wurden vollständige P1-/P2-Ausführungen, Normal/Shortened/Disabled, Skip, Runner-Abbruch, fehlendes Artwork und fehlende Taunts, doppelte Aktivierung, unveränderter Gameplay-Zufall, exakte RectTransform-Rückstellung, Navigation und echte Pointer-Raycasts, Musikabsenkung/Rückstellung, sequenzielle Taunts, Sprachdauer bei beschleunigter Animation, wiederverwendete Partikel mit geänderter Intensität sowie der optionale Blur.

Danach wurde die Schriftmaterialverwaltung gezielt geprüft: **11 Vorschauprüfungen bestanden**, einschließlich vier Auflösungen mit Atmosphärenmesh, Fontwechsel mit korrektem Atlas, Materialwiederverwendung und unverändertem Szenen-Artwork. Die abschließende Schriftmaterial- und Komponenten-Cleanup-Bereinigung wurde kompiliert; der gesamte Gameplaylauf wurde dafür nicht erneut ausgeführt.

Der erste Sichttest deckte einen fehlenden CanvasRenderer am prozeduralen Graphic auf. Der Blur benötigte unter Direct3D eine vertikale UV-Korrektur. Der Pointer-Test wurde nach dem tatsächlichen ersten Render statt vor dessen Depth-Zuordnung ausgeführt; danach trifft jeweils die Atmosphärenfläche zuerst. Vorherige Protokolle bleiben zur Nachvollziehbarkeit erhalten. Ein Dateisperrenrennen beim automatisierten Editor-Request wurde durch Wiederholung im nächsten Editorframe behoben.

[Gameplay-Protokoll](CharacterCutInQA/results.txt) · [Vorschauprüfungen](CharacterCutInQA/preview-results.txt) · [Video](CharacterCutInQA/Blargsch-CutIn.mp4).

Kein Standalone-Build, kein Onlinematch und keine Hardware-Performance-Abnahme. Die Voice-Dauer wurde mit einem synthetischen Testclip geprüft; eine echte Blargsch-Sprachaufnahme fehlt. Die vier Seitenverhältnisse wurden in der isolierten Vorschau geprüft, die Gameplay-Aufnahmen bei 1920 × 1080.

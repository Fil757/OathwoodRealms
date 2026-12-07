# Arcane Siege

Implementierung vom 05.12.2026. Diese Regeln ersetzen die älteren Beschreibungen von direkten Figuren-Basistreffern und Spill-Schaden.

## Bedienung und Regeln

Eine lebende gegnerische Feldfigur verhindert Arcane Siege. Sobald die eigene Seite am Zug ist, mindestens ein Spieler-Mana vorhanden ist und keine blockierende Aktion läuft, leuchtet das eigene Basismedaillon. Ein Linksklick auf dieses Medaillon startet den Angriff. P2 benutzt dieselbe Validierung und denselben Ausführungspfad; der Bot versucht den Angriff vor seiner nächsten regulären Aktion.

Standard: ein Angriff pro eigenem Zug; sämtliches aktuelles Spieler-Mana wird sofort verbraucht. Der Schaden entspricht diesem beim Start gespeicherten Mana. Die Anwendung erfolgt einmalig am Einschlag, standardmäßig nach 2,3 Sekunden. Beide Basisansichten erhalten identische Werte. Verteidigung reduziert diesen Schaden nicht. Neue Mana-Zuflüsse ändern weder den gespeicherten Schaden noch die verbrauchte Zugfreigabe. Erst der nächste eigene Zug setzt den spielerspezifischen Zähler zurück.

Kreaturen können weiterhin Kreaturen angreifen. Die alten öffentlichen Basisschadensmethoden bleiben für bestehende UnityEvent-Bindungen vorhanden, bewirken aber keinen Schaden. Auch Spell-, Spezial-, Artefakt- und Spill-Pfade dürfen keine Spieler-HP reduzieren; ein Kill-Aufruf darf eine Basis nicht zerstören. Bestehende Kartentexte mit Basisschaden beschreiben damit ältere Regeln und wurden nicht umbalanciert oder durch neue Effekte ersetzt. Heilung und Spieler-Mana bleiben verfügbar.

## Konfiguration

`Assets/Resources/ArcaneSiegeConfig.asset` ist das zentrale ScriptableObject. Auswahl über **Oathwood → Arcane Siege → Select configuration**. Alternativ kann am `PlayerBaseController` ein anderes Profil in **Arcane Siege Config** zugewiesen werden. Ein leeres Feld lädt das Standardprofil aus Resources. Der Controller und die wiederverwendbare Darstellung werden beim Szenenstart automatisch verbunden; keine manuelle Verkabelung nötig.

Das Profil trennt Regeln von Darstellung. Die audiovisuelle Überarbeitung verändert weder Mana-Verbrauch noch Schadensberechnung, Zuglimit oder Freigabebedingungen. Der vorhandene Controller verwendet weiterhin die konfigurierten Phasen; der neue Treffermoment beträgt 2,3 s. Dauerstrahl und Schlussdetonation lösen keinen weiteren Schaden aus.

Standardchoreografie: **0–1,8 s Konvergenz**, **1,8–2,1 s Verdichtung**, **2,1–2,3 s Abschuss**, **2,3–3,5 s Dauerstrahl/Impact**, **3,5–4,0 s Schlussdetonation**, **4,0–5,0 s Nachklang**. `Impact` umfasst Dauerimpact plus Schlussdetonation; `Final Explosion Duration` bestimmt den letzten Anteil davon. `Beam Arrival` (0,085 s) steuert ausschließlich die visuelle Strahlankunft, nicht den einmaligen HP-Abzug.

Die Ready-Einblendung klont das echte TMP-Objekt der vorhandenen `YourTurnTextAnimator`-Instanz: Schrift, Material, Schriftgröße, Goldton und Skalierung. Die Bildschirmposition wird aus dem sichtbaren Textzentrum der Vorlage projiziert. Pop-In, Hold, Dip und Fly übernehmen deren echte Einstellungen; zusätzliche Lichtimpulse, elektrische Verwerfungen, Runen und leichte Rotation verstärken den Auftritt. Bei zu schmalem Bildschirm wird vor READY umgebrochen, ohne die Schrift zu verkleinern. `Template Size Multiplier`, `Template Position Offset`, `Template Timing Multiplier` und `Template Extra Hold` erlauben Anpassungen. Ohne Vorlage gelten die separaten Banner-Fallbackwerte. Die Einblendung wartet weiterhin auf das Ende von YOUR TURN; der kleine Basishalo zeigt nur die anhaltende Bereitschaft.

Die Aufladung bündelt lange, gekrümmte Energieströme aus 850 Referenzpixeln Entfernung in einer instabilen Plasma-Kugel vor der Basis. Vier gegenläufige Runenkreise, elektrische Äste, pulsierende Wellen und leichte Verdunklung begleiten die Verdichtung. Der kontinuierliche Strahl besitzt einen hellen Kern, eine turbulente Hülle und spiralförmige Filamente. `Beam Width` ist die halbe Hüllenbreite; Standard 170 statt bisher 34 (Faktor 5). Die neue Materialreferenz `ArcaneSiegePlasma` verwendet den prozeduralen Shader `Oathwood/Arcane Siege Plasma`.

Inspector-Gruppen steuern Palette, Mana-Intensität, Geometrie, Ströme, Runen, Plasma-Emission, Turbulenz, Verdichtung, Blitze, Druckwellen, Splitter, Bildschirmränder, Lichtblitze, Basis-Rückstoß, Zielerschütterung, Kameraimpulse und Schadensanzeige. Die finale Explosion besitzt eigene Schockwellen, glühende Splitter und einen ausklingenden Feuerball. Größen sind Referenzpixel bei 1920 × 1080; die Projektion folgt der aktiven Perspektive.

Sechs wiederverwendete AudioSources erlauben getrennte Ready-, Lade-, Abschuss-, Strahl-, Einschlag- und Finale-Spuren mit Inspector-Clips, Pegeln und Pitch. Die Ready-Spur verwendet standardmäßig den Originalton von YOUR TURN. Fünf bereits vorhandene Projektclips sind im Standardprofil zugewiesen. Ein leeres Clip-Feld deaktiviert die jeweilige Spur. Die Ladehöhe steigt bis zur Verdichtung; Dauerstrahl und Nachklang blenden aus.

Die Darstellung verwendet einen wiederverwendeten UGUI-Mesh statt laufend erzeugter Partikelsysteme oder Materialien. Mengen sind begrenzt. Basisbewegungen werden an beiden Ansichten ausgeführt und nach Ende/Abbruch auf ihre gesicherten Ausgangstransformen zurückgesetzt. `ArcaneSiegeScreenShake` bewegt die tatsächlichen Spielkameras und die Inhalte aller Bildschirm-Canvases. World-Space-Inhalte werden durch die Kamera erschüttert; Screen-Space-HUDs benötigen zusätzlich eigene Pixel-Offsets. Die Canvas-Wurzeln bleiben unangetastet, da Unity deren Position steuert. Der Effekt entfernt seine eigenen Offsets vor dem nächsten Frame sowie bei Ende/Abbruch; fremde Transform-Änderungen werden nicht überschrieben. Das globale CameraShake-System bleibt unverändert.

## Zustandsbesitz und Integration

- `ArcaneSiegeRules`: Unity-unabhängige Freigabe und Zugzähler, unveränderlicher Command-Snapshot mit Sequenz/Zug/Spieler/Mana/Schaden, einmalige Impact-Freigabe. Vorbereitung für spätere Synchronisierung; kein Netzwerkprotokoll.
- `ArcaneSiegeController`: gemeinsame P1/P2-Zustände `Unavailable`, `SiegeReady`, `Charging`, `Firing`, `Impact`, `Exhausted`; unmittelbare Neuvalidierung beim Klick und laufende Prüfung lebender Feldobjekte, Mana und Sperren. Kein Vertrauen in verzögert aktualisierte Figurenarrays oder Mana-Caches.
- `PlayerBaseController`: atomarer Mana-Verbrauch und synchroner HP-Abzug an Haupt-/Spiegelbasis. Nur der Siege-Impact benutzt den neuen Schadenseinstieg.
- `TurnManager`, `GameProcessController`, Karten-/Figuren-Einstiege und Bot respektieren die Siege-Sperre. Bereits laufende Angriffe, Specials, Kartenflüge, verzögerte Ersatzbeschwörungen, Todes- und Zielwahlsequenzen verhindern den Start.
- `ArcaneSiegePresentation`, `ArcaneSiegeGraphic`, `ArcaneSiegeInput`: wiederverwendete Grafik, TMP-Anzeige und Eingabe auf den vier Porträtansichten. Die Sequenz blockiert UI-Raycasts, ohne bestehende Canvas-Zustände zu überschreiben.

Ein Abbruch oder Deaktivieren entfernt die eigene Darstellung und Sperre. Bezahltes Mana und Zugverbrauch bleiben gebunden; ein noch nicht angewendeter Treffer wird verworfen. Ein tödlicher Einschlag setzt HP sofort auf null und startet die vorhandene Game-Over-Präsentation nach dem Nachklang. Bei einem extern ausgelösten Game Over wird die laufende Sequenz abgebrochen.

## Reproduzierbare Prüfung

**Oathwood → Arcane Siege → Run gameplay verification** führt Regeltests und anschließend Tests in der echten SampleScene aus. Nur außerhalb von Play Mode ausführen. Die Szenenänderungen der Tests sind ausschließlich Laufzeitzustand und werden nicht gespeichert. Ergebnisse und Aufnahmen liegen unter `Logs/ArcaneSiegeQA`.

Die Prüfung umfasst Gegnerfeld, Mana, fremden Zug, Aktionssperre, Mehrfachklick, UI-Raycasts, beide Basisansichten, den genauen Treffermoment, Mana-Nachladen, unabhängige P2-Freigabe, echten Zugwechsel, Abbruch, alte Schadenswege, tödlichen Treffer und Begrenzung der visuellen Intensität. `rules.txt`, `playmode.txt` und `errors.txt` unterscheiden erfolgreiche Assertions und Laufzeitfehler. Ein Compilerlauf ersetzt diese Play-Mode-Prüfungen nicht.

Die aktualisierte Prüfung kontrolliert zusätzlich die echte YOUR-TURN-Typografie, zugewiesene Audiolayer, Shader-Unterstützung/-Fehler, mindestens vierfache Strahlbreite, Rückstoß und Wiederherstellung sowie das Ausbleiben zusätzlichen Schadens durch Dauerimpact/Schlussdetonation. Aufnahmen: Ready, Ladung, Verdichtung, Abschuss, Impact, Dauerstrahl, Finale und Nachglühen. Die aktuellen Ergebnisse stehen in `rules.txt`, `playmode.txt` und `errors.txt`. Kein eigenständiger Player-Build oder Multiplayer-Test.

Prüfstand der audiovisuellen Überarbeitung (05.12.2026, Unity 6000.2.8f1): 16 Regelprüfungen und 38 Play-Mode-Assertions erfolgreich, keine erfassten Errors/Exceptions. Aufnahmen bei 1920 × 1080 visuell geprüft, einschließlich P1/P2-Angriff und Nachklang. Hashvergleich: alle 149 übrigen Laufzeitskripte einschließlich Rules/Controller unverändert. Kein Standalone-Build oder Hardware-Performancevergleich.

Shake-/Rückstoßkorrektur: Der alte Szenen-Shake war nur an Game-Canvas gebunden und erreichte weder die Kameras noch das übrige HUD. Jetzt bleibt die Erschütterung während der gesamten Impact-Phase aktiv und klingt erst im Nachklang aus. Standard: Sustained Camera Shake 24 Referenzpixel, Impact 36, Finale 44; Shake Frequency 22 Hz. Camera Shake Rotation/Roll, UI Shake Multiplier, Shake Axes, Shake Pulse Frequency und Aftershock Intensity sind getrennt konfigurierbar. Der Basis-Rückstoß erreicht seine volle Distanz von 100 Referenzpixeln nach 0,045 s und federt innerhalb von 0,65 s zurück; Recoil Oscillations steuert das Nachschwingen. Die Gameplay-Regeln und Zeitmarken bleiben unverändert.

Verifikation der Shake-/Rückstoßkorrektur: 16 Regeltests und 43 Play-Mode-Assertions erfolgreich, errors.txt leer. 17 Frames des Dauerimpacts über 0,71 s gemessen: bis zu 51,48 Pixel Verschiebung der tatsächlichen Kameraprojektion und 22,53 Pixel HUD-Verschiebung bei 1920 × 1080. Rückstoß über 45 Referenzpixel sowie Kamera-/HUD-/Basis-Wiederherstellung nach Ende und Abbruch während des Abschusses geprüft. Messreihe: Logs/ArcaneSiegeQA/screen-shake.csv. Alle 150 übrigen bestehenden Laufzeitskripte per Hash unverändert.

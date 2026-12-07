# Figuren-Artworks · OWR-008 · 06.12.2026

Die regulären Figuren F0001 bis F0022 nutzen in Porträt, Deckcard und Special-Cut-in jeweils dasselbe Sprite. 21 Motive wurden aus den vorhandenen Unity-Modellen mit ihren Originalmaterialien neu gerendert. Das freigegebene 3D-Rendering von Blargsch (F0007) bleibt Referenz und Teil der Serie. Spielerbasen und technische Dummies gehören zu eigenen Assetgruppen.

## Rendering und Integration

- 2048 × 3072 Pixel, RGBA. Orthografische Kamera, transparente Fläche und das Zwei-Licht-Setup von Blargsch.
- 165° Ansicht für die meisten Modelle. F0019–F0021 stehen bei 110°, damit Kopf und Flügelzeichnung lesbar bleiben. Der Renderer blendet den separaten Sockelrenderer aus. Bei kombinierten Meshes bleibt die Geometrie vollständig erhalten.
- 21 neue PNGs, 21 neue Cut-in-Profile und 21 geänderte Deckcard-Assets. Zusammen mit Blargsch umfasst die Serie 22 geprüfte Deckcards und 22 Cut-ins. Die neuen Profile erben die Bewegung und Effekte. Höhere Motive erhalten einen vertikalen Profilversatz für den Bildrand.
- 39 Sprite-Verweise in SampleScene, DeckCard und PictureFrameInfoBoard wurden ebenfalls aktualisiert. Die bisherigen Texturen, Modelle und Metadaten bleiben für Rückverfolgung und Wiederherstellung erhalten.

## Prüfungen

- Für alle 22 PNGs wurden Größe, transparente Außenkanten und sichtbare Motivfläche geprüft. Die Übersicht enthält jedes Motiv.
- In Unity wurden für jede Figur das zugewiesene Porträt, die Bildwahl im DeckCard-Prefab, der tatsächliche Cut-in-Player, die sichtbaren Motivgrenzen im 16:9-Bild und der UI-Zustand nach dem Überspringen geprüft.
- Im Play Mode haben Blargsch auf P1 und Javik auf P2 über Special A jeweils das richtige Porträt geladen, die vorgesehenen Kosten bezahlt und den Ablauf mit bereinigter UI beendet.
- Der Vergleich mit den gesicherten Originalständen hat für Figuren, Deckcards, Szene und betroffene UI-Prefabs nur Änderungen an Bildreferenzen und die Zuweisung der neuen Cut-in-Profile ergeben.

## Erneutes Rendern

`Assets/Editor/FigureArtworkBatch.cs` bietet die Editor-Einstiege `RenderProofs`, `RenderApproved`, `ApplyApproved` und `Validate`. Den Ausgabeordner mit `-owrArtworkDirectory` setzen. `Views.tsv` enthält Figur-ID und Blickwinkel je Motiv. Renderdateien und Prüfprotokolle liegen im Produktionsordner unter `artwork-owr008`. In `Originals` liegen die vor der Umstellung gesicherten Assetdateien. `Opaque-Bounds.tsv` liefert die gemessenen Motivgrenzen für die Prüfung in Unity.


## Farbkorrektur nach Sichtprüfung · 06.12.2026

Alle 22 Produktions-PNGs wurden anhand des Vesper-Vergleichs aufgehellt. Die Tonwertkurve hebt vor allem Tiefen und untere Mitteltöne an. Sie flacht zu den Lichtern ab, damit Augenreflexe und Leuchteffekte ihre Zeichnung behalten. Vespers dunkelblaues Gewand erhielt eine etwas stärkere Korrektur.

Der Vergleich jedes PNGs mit seiner Vorfassung bestätigte 2048 × 3072 Pixel und einen pixelidentischen Alphakanal. Die Importdateien mit den Unity-GUIDs wurden bytegenau verglichen. Nach dem Reimport wurden 22 Deckcards und 22 Cut-ins einschließlich Bildwahl, Motivgrenzen und Rückstellung erneut geprüft. Vorfassungen, Farbkorrektur und Prüfprotokolle liegen unter `artwork-owr008/brightness` im Produktionsordner.

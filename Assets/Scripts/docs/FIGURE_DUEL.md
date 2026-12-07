# Standardangriffe der Figuren

OWR-001 überarbeitet die Duelle in `SampleScene`. Das Standardprofil liegt am Szenenobjekt **AttackController** im Abschnitt **Standard Attack – Figure Duel**. Änderungen am Inspector gelten für alle Figuren mit Miniatur. Die Szene speichern, um das Tuning zu übernehmen.

| Inspector-Gruppe | Wirkung |
| --- | --- |
| Movement | **Duration Multiplier**, Ausholdauer und -distanz, Reichweite, Bogenhöhe, Seitenschwung, Neigung, Angriffskurve, Rückprall und Rückkehrkurve. **Swing** kann abwechselnd, links, rechts, gerade oder gewichtet zufällig wählen. **Swing Weights** stehen für links, rechts und gerade. |
| Camera Shake | Schalter, Intensität in Referenzpixeln, Dauer, Frequenz, Richtungsanteil, Rollwinkel und Abklingkurve. Eine laufende prioritäre Kameraerschütterung hat Vorrang. |
| Hit Reaction | Lokale Trefferpause, Zielshake, Rückstoß und Rückkehr sowie Farbblitz auf unterstützten Figurenmaterialien. Distanz oder Intensität 0 deaktiviert die jeweilige Bewegung. |
| Visual Effects | Kupferfarbene Schlagspur, Trefferfunken, optionale Druckwelle und ein zuschaltbares ParticleSystem-Prefab. Partikelzahl, Größe, Lebensdauer, Farbe, Wellenradius und Wellenstärke lassen sich abstimmen. Der Schalter steuert die Treffereffekte. Die Schlagspur lässt sich über **Slash Size** deaktivieren. |
| Audio | Attack/Impact-Clip, Lautstärke, Tonhöhe, zufällige Pitch-Variation und Verzögerung. Ohne Clip-Zuordnung bleiben die vorhandenen Windup-, Damage- und Guard-Sounds die Grundlage. |
| Timing | **Impact Timing** legt den Treffpunkt als Anteil der Angriffsdauer fest. Schadensanzeige, VFX und Kamera lassen sich ab diesem Takt einzeln verzögern. **Recovery Delay** verlängert den visuellen Halt. **Impact Multiplier** skaliert das Feedback. |

Der alte `SampleScene`-Pfad hatte 180 ms Ausholen, 75 ms Anflug, 35 ms Kontakthalt und bis zu 180 ms Rückkehr und Nachwippen. Das Standardprofil nutzt 95 ms Ausholen, 160 ms geschwungenen Vorstoß, 35 ms lokale Trefferpause, 45 ms Rückprall und 105 ms Rückkehr. Das ergibt nominal 440 ms. In beiden Einstellungen liegt der reguläre Kontakt bei 255 ms. Die tatsächliche Dauer ist frameabhängig. Camera Shake, Partikel, Zielreaktion und Popups laufen eigenständig aus.

Der einzige Kontakt-Callback liefert das bereits berechnete Ergebnis an die Darstellung. Schaden, Verteidigung, Angriffskosten und Guard-Token-Verbrauch bleiben im bestehenden Regelpfad. Die Trefferpause wirkt auf die Pose des Angreifers. Bei einer Guard-Token-Abwehr erscheint ein Parierimpuls, während die geschützte Figur ihren Platz hält. Tödliche Treffer verwenden die Kontaktkamera und die bestehende Todessequenz. Die Schadensanzeige bleibt an der gespeicherten Trefferposition lesbar, wenn die Figur entfernt wird.

Beide Seiten teilen die Silhouettenmessung und die Posenrücksetzung. Die bestehende LeanTween-Animation bleibt der Ersatzpfad für Figuren ohne Miniatur. Sie hat ihre bisherigen Inspector-Werte.


## Verifikation in Unity 6000.2.8f1

In einer getrennten Kopie der SampleScene bestanden 21 Play-Mode-Prüfungen. Geprüft wurden der bestehende Angriffseinstieg, spiegelnde Links-/Rechtsvarianten für P1 und P2, der Treffer mit einmaligem Schaden und Manaabzug, die Abwehr durch den P1-Guard-Token, zwei aufeinanderfolgende Angriffe, Abbruch, ein verschwindendes und ein getötetes Ziel. Beide verzögerten Schadenszahlen blieben nach Entfernen des Ziels sichtbar. Figuren und Kamera kehrten zur Ausgangspose zurück. Der Spielfeld-Slot und der globale Zeitfaktor blieben während der Trefferreaktion unverändert.

Der gemessene P1-Treffer lag bei 260 ms, die Freigabe bei 447 ms. Im Testfenster verschoben sich die Kameraprojektion um bis zu 8,45 Pixel und die getroffene Miniatur durch die Zielreaktion um bis zu 28,66 Pixel. Die visuelle und akustische Abnahme im interaktiven Spiel steht aus. Dazu gehören die Wirkung der Kurven bei weiteren Figurenbreiten, das Feintuning der Impulsstärke und die Mischung der Treffercues.


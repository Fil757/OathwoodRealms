# Oathwood Realms — Workspace-Einstieg

Dieses Verzeichnis ist der Unity-Projektordner (Unity 6000.2.8f1) und das Git-Root.

Vor Projektarbeit [Assets/Scripts/AGENTS.md](Assets/Scripts/AGENTS.md) und [PROJECT_CONTEXT.md](Assets/Scripts/docs/PROJECT_CONTEXT.md) lesen. Die sechs dort verlinkten Dokumente enthalten Regeln, Architektur, Karteninventar, bekannte Probleme und offene Entscheidungen.

Den Git-Status im Projektstamm prüfen. Das Repository umfasst auch Szenen, Prefabs, Kartendaten, Packages und ProjectSettings. Große Mediendateien werden über Git LFS übertragen.

Fakten, Designabsicht, statische Codebefunde und Laufzeittests ausdrücklich unterscheiden. Unsicherheiten benennen; keine Spielregeln oder erfolgreichen Tests erfinden. Keine unangeforderten Balancingänderungen, Refactorings, Löschungen, Commits oder destruktiven Git-Operationen. Lokale Änderungen und Unity-GUIDs erhalten.

Die Einrichtung auf einem neuen PC ist in [README.md](README.md) beschrieben.

## Verbindlicher Produktionsworkflow

Die gemeinsame [Produktionsmappe](C:/Users/costa/OneDrive/Dokumente/ChatGPT/OathwoodRealms/Oathwood_Realms_Production_Management.xlsx) und die [ProductionTools-Anleitung](C:/Users/costa/OneDrive/Dokumente/ChatGPT/OathwoodRealms/ProductionTools/README.md) gelten für alle produktionsrelevanten Aufgaben.

- Mit `Aufgaben-ID: OWR-…` starten. Fehlende Aufgaben über `create` mit einer freien ID ergänzen. `inspect` liefert Planwerte, Qualitätsziel, Abhängigkeiten, Priorität und Budgetwarnungen. Bei ausstehender Hook-Freigabe `start` ausführen.
- Vorhandene Scripts, Prefabs, Profile und Ausführungspfade prüfen und wiederverwenden. Einmalige Integration und Aufwand je Figur, Karte oder Effekt getrennt schätzen. Manuell für Inspector und Art, Luna für Routine, Terra für Standardimplementierung, Sol für anspruchsvolle Animation und Architektur, Astra für hochwertige Einzelinszenierung oder besonders schwierige Aufgaben. Bei erwartetem deutlichem Budgetüberzug vor weiteren kostspieligen Iterationen informieren.
- Zur Definition of Done gehören Umsetzung, technische Prüfung, Ist-Daten, Soll-Ist-Vergleich, Restprognose und Status. `finish` mit Ergebnis, ausgeführten Prüfungen und Restprognose vor der Abschlussmeldung ausführen. Bis zur Entwicklerfreigabe gilt **Review**. `finish --approve` erfasst die ausdrückliche Freigabe und das Abschlussdatum.
- Hooks bewerten lokale Tokenmessungen bis zum letzten Turn-Eintrag. Bestätigten Kontoabzug gesondert kennzeichnen. `report` zeigt die Zuordnung, `sync` wiederholt ausstehende Buchungen. Bei Dateisperre die ausstehenden Änderungen melden. Planwerte, historische Kurse, Entwicklerbewertungen und frühere Journalstände schützen. Creditkäufe separat buchen und relevante Meilensteine datiert im Projektverlauf erfassen.

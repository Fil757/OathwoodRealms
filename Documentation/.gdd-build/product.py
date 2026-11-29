from concept import *
ph=['Core und Regeln','Content-Werkzeuge','Content-Produktion','Kampagne','Sammlung und Ökonomie','Online-Multiplayer','Bedienung und Präsentation','Alpha und Technik','Beta und Balance','Veröffentlichung','Nach Veröffentlichung']
gaps=[];tasks=[];gates=[];net=[]
deps={1:'Projekt-Snapshot',2:'Regelvertrag',3:'Validierte Produktionsvorlagen',4:'Stabiles Match und Gegnerprofil',5:'Stabile Content-IDs',6:'Regelvertrag, Karten-IDs und Tests',7:'Freigegebener Match- und Kampagnenablauf',8:'Spielbarer Offline-Schnitt',9:'Alpha ohne Blocker',10:'Freigegebener Kandidat',11:'Veröffentlichte Version'}
for i,l in enumerate(lines('features.txt'),1):
 p,scope,name,actual,work,accept,h,player=l.split('|');p=int(p);h=int(h);fid=planid('FT',i);tid=planid('DEV',i);priority='P0' if scope=='EA' else 'P1' if scope=='Voll' else 'P3'
 gaps.append([fid,name,actual,work,scope,priority,'Hoch' if h>=64 else 'Mittel' if h>=32 else 'Niedrig',h,deps[p],player,'Pflicht für Offline-EA' if scope=='EA' else 'Pflicht für geplanten Vollumfang' if scope=='Voll' else 'Option nach Release',accept,tid])
 tasks.append([tid,fid,p,scope,name,work,accept,deps[p],priority,'Offen',h])
 gates.append([planid('QA',i),fid,scope,name,accept,'Abnahmeprotokoll mit Build-ID, Datenstand und Ergebnis',priority,'Offen'])
 if p==6:net.append([fid,name,actual,work,accept,'Server besitzt Regeln und verdeckte Informationen. Client sendet Absicht, erhält zulässige Projektion.',deps[p],priority])
sheet('Feature Gap Analysis','Statische Befunde und geschätzte Systemarbeit in Stunden. Die Stunden schließen die Produktion einzelner Karten aus.','Feature-ID|Feature|Ist-Befund|Erforderliche Arbeit|Lieferumfang|Priorität|Komplexität|Realistisch h|Abhängigkeit|Spielerrelevanz|Release-Relevanz|Abnahmekriterium|Backlog-ID',gaps)
sheet('Development Backlog','Systemarbeit je Feature. Individuelle Kartenaufgaben werden separat in Content Production bewertet. Phasennummern entsprechen der Roadmap.','Aufgabe|Feature-ID|Phase|Umfang|Arbeitspaket|Liefergegenstand|Definition of Done|Abhängigkeit|Priorität|Status|Planstunden',tasks)
sheet('Release Checklist','Jede Abnahme benötigt einen verlinkten Nachweis im Arbeitsfeld. Bestehende Assets allein schließen kein Gate.','Gate-ID|Feature-ID|Umfang|Prüfgebiet|Bestanden wenn|Benötigter Nachweis|Priorität|Status',gates)
sheet('Multiplayer Requirements','Zielarchitektur für den vollständigen Release. Offline-Early-Access benötigt keinen Netzwerkdienst.','Feature-ID|Dienst|Ist|Soll|Abnahme|Vertrauensgrenze|Voraussetzung|Priorität',net)
campaign=[
('Prämisse','Die Brücke von Oathwood trägt drei Siegel. Nach dem Hochwasser passen die Einträge im Fährbuch nicht zu den geprägten Marken. Als neuer Hüter prüfst du die Ansprüche der drei Gilden im Kartenduell.','Ein Kartenbild als Siegel, zwei Portraits, drei Zeilen Text vor und nach einer Begegnung.'),
('Dramaturgie','Jede Gilde hat einen nachvollziehbaren Anspruch: Vorräte, Schutz oder freie Passage. Das angeblich gestohlene Siegel liegt als Pfand beim Brückenmeister. Am Ende beglaubigen alle drei Gilden dasselbe Fährbuch.','Vier Kapitel mit je einem Lehrkampf und einem Boss. Keine freie Welt und keine Questdatenbank erforderlich.'),
('Loop','Dialog → Gegnerdeck und Lehrziel ansehen → Deck ausrüsten → Match → Ergebnis mit Grund → Erstgewinn oder Wiederholungsprämie → gezielt craften → nächster Knoten.','Ein Gegnerprofil lädt bekannte Karten-IDs in PlayerDeck. Ergebnis über eindeutige Encounter- und Match-ID verbuchen.'),
('Niederlage','Vor dem Retry die letzte Schlüsselszene erklären. Deckwechsel oder freie Wiederholung. Keine Eintrittskosten und kein Verlust von Karten.','Ergebnisfenster mit einer kontextbezogenen Regelhilfe.'),
('Schwierigkeit','Story zeigt Deckthema und einen Zielhinweis. Standard zeigt das Deckthema. Meister tauscht vier definierte Karten pro Gegnerdeck und aktiviert gezieltere Bot-Gewichte. Ressourcenregeln sind identisch.','Ein Profil mit Ersatzliste und Bot-Gewichten. Meister nach erstem Kapitelsieg freigeben.'),
('Freie Revanche','Nach Kapitel 4 jeden Gegner und jede Schwierigkeit direkt wählen. Eine Medaille pro Begegnung für einen Sieg mit jedem der drei Lehrdecks.','12 optionale Kapitelmedaillen, rein kosmetisch. Keine tägliche Pflicht.'),
('Brücke zu PvP','Lehrdecks üben Zielwahl, Defense, Ressourcen und Timing nach denselben Regeln wie das geplante freie PvP. Im gewerteten Format erhält jeder Zugriff auf den zugelassenen Kartenpool.','Offlinemarken und Kampagnenschwierigkeit haben keinen Einfluss auf Online-Stats oder Startressourcen.'),
('Speichergrenze','Speichern nach Deckbearbeitung, Craft und Matchabrechnung. Bei Abbruch vor Abschluss wird die Begegnung neu begonnen.','Profilversion, Deck-IDs, Besitz, Marks, besiegte Gegner, Medaillen und bereits verarbeitete Match-IDs. Zwei rotierende Speicherstände.'),
('Inszenierung','Pro Kapitel eine getönte Ansicht desselben Spieltisches, zwei Portraitausschnitte, eine Umgebungs-Tonschleife. Dialog überspringbar, letzter Absatz im Journal.','Bestehende Figurenporträts zuerst nutzen. Untertitel und Textgeschwindigkeit in derselben Ansicht.')]
sheet('Campaign Design','Produktvorschlag für einen ressourcenschonenden Visual-Novel-Modus. Alle Encounter und Auszahlungen sind Entwürfe.','Baustein|Spielerablauf und Regel|Produktionsentscheidung',campaign)
enc=[
('I · The Ferry Ledger','Fenlor','Ruhiger Fährarzt','Heart','Erklärt Defense und Heilung.','“A wound tells you where the last blow landed. A stance tells you where the next one will go.”','Healing Heart','Fenlor'),
('I · The Ferry Ledger','Francolo','Stolzer Brückenduellant','Spade','Boss. Nutzt ein festes Spade-Ziel, Lücke durch Defense abfangen.','“The river took the gate. It did not take my post.”','Spade Offering','Francolo'),
('II · The Measure House','Bromar','Pedantischer Eichmeister','Club','Trennt Spieler- und Figuren-Mana.','“That coin buys a place at the table. It will not lift your hammer.”','Solid Club','Bromar'),
('II · The Measure House','Vesper','Geduldige Sternmesserin','Spade','Boss. Binary Transit belohnt eine lebende eigene Heart.','“Follow the star back. That is where the extra charge goes.”','Briarwatch Reliquary','Vesper'),
('III · The Silent Orchard','Aradia','Zurückhaltende Gärtnerin','Heart','Zwingt zur Wahl zwischen Heilung und Artefaktentfernung.','“Pull up the marker and the trees still remember their keeper.”','Briarwatch Reliquary','Aradia'),
('III · The Silent Orchard','Rokkar','Unnachgiebiger Verwalter','Club','Boss. Fallen auslaufen lassen oder vor dem Angriff entfernen.','“You can cross the orchard quickly. You cannot cross it twice unseen.”','Heart Energy Failure','Rokkar'),
('IV · The Third Seal','Braccius','Misstrauischer Brückenwächter','Spade','Schützt die Spade-Figur und fordert die Passiv-Rücknahme heraus.','“Three seals, three witnesses. Show me the one that survives a change of hands.”','Spirits of Might','Braccius'),
('IV · The Third Seal','Helios','Pragmatischer Archivar','Club','Boss. Drei Farben mit begrenzter Hand, Ersatz und Feldantwort kombinieren.','“Keep the seals. One honest ledger is worth more than three locked gates.”','Life for Cards','Helios')]
def choose(name,typ=None):
 rr=[r for r in pool if r[1].lower()==name.lower() and (not typ or r[2]==typ)]
 return rr[0] if rr else None
regular=defaultdict(list)
for r in pool:regular[r[2]].append(r)
prog=[];decks=[]
for i,(chapter,opp,person,cl,tactic,dialog,focus,unl) in enumerate(enc,1):
 eid=planid('ENC',i);boss=i%2==0;key=choose(focus);u=choose(unl,'Figure');assert key and u,(focus,unl)
 pick=[]
 for typ,ct in [('Figure',5),('Spell',5),('Artifact',1),('Trap',1)]:
  source=regular[typ];seed=[u] if typ=='Figure' else [];seed+=([key] if key[2]==typ and key not in seed else [])
  ordered=source[i%len(source):]+source[:i%len(source)]
  if typ=='Figure':ordered.sort(key=lambda x:x[3]!=cl)
  for r in ordered:
   if r not in seed:seed.append(r)
   if len(seed)>=ct:break
  pick.extend(seed[:ct])
 assert len(pick)==12
 for p in pick:decks.append([eid,opp,p[0],p[1],p[2],2,cl])
 prog.append([eid,chapter,'Boss' if boss else 'Lehrkampf',opp,person,cl,tactic,dialog,['“I will wait for the blow before I spend the charge.”','“Then let us write down who passed.”','“Two purses. I was counting only one.”','“The return path matters as much as the strike.”','“I will watch the roots as well as the fruit.”','“This time I will let the crystal go dark.”','“The oath follows its bearer.”','“Leave a blank line for the next keeper.”'][i-1],key[0],f'{eid} · 24 Karten',60 if boss else 40,u[0]+' ×1; über Kopienlimit: 20 Marks', 'Freie Revanche: 12 Marks','Start' if i==1 else planid('ENC',i-1)+' gewonnen'])
sheet('Campaign Progression','Vier Kapitel, acht Begegnungen. Zahlen und Gegnerdecks gelten für Standard. Jede Freischaltung verweist auf eine reale DeckCard.','Begegnung|Kapitel|Rang|Gegner|Persönlichkeit|Leitklasse|Deckstrategie und Lernziel|Dialog vor Kampf|Antwort nach Sieg|Signaturkarte|Deckliste|Marks Erstsieg|Kartenbelohnung|Wiederholung|Freigabe',prog)
sheet('Encounter Decks','Vorgeschlagene Standard-Decks für die Kampagne. Jede Liste umfasst zwölf verschiedene Bestandskarten zu je zwei Kopien.','Begegnung|Gegner|Karten-ID|Karte|Typ|Kopien|Deckthema',decks)
econ=[
('Startpaket','72 Kartenplätze in drei Leihdecks à 24. Leihdecks bleiben immer spielbar. Erste eigene Liste als Kopie eines Leihdecks anlegen.','Leihkarten sind in diesen drei Listen nutzbar. Eigener Deckbau akzeptiert Leih-Kernkarten plus Besitz.','Kein Erstkauf und kein Farmen vor Kampf 1.'),
('Deckregel','Vorschlag: 24 Karten, höchstens zwei Kopien je Karten-ID. Affinität ist ein Filter, jede Farbe frei kombinierbar.','Startdecks der Szene bleiben separate Testlisten. Kopienlimit auch bei Sortieren und Import prüfen.','Kurze Partien gegen Deckende testen, besonders bei normalem Vierer-Refill.'),
('Marks','Einzige Währung. Neuer Erstsieg gibt 40 Marks, Boss 60. Revanche pro Sieg 12, Niederlage 0.','Vier Lehrkämpfe × 40 + vier Bosse × 60 = 400 Marks beim ersten Durchlauf.','Keine Eintrittspreise, Zeitgatter oder Zufallspakete.'),
('Rezepte','Spell/Trap 40, Artefakt 60, Figur 80 Marks pro garantierter Kopie. Jede Standardkarte direkt anwählbar.','400 Marks kaufen beispielsweise 2 Figuren, 2 Artefakte und 3 Spells. Kosten 160 + 120 + 120 = 400.','Kein Seltenheitsaufschlag auf spielstarke Karten.'),
('Duplikate','Ab zwei besessenen Kopien Craft gesperrt. Überzählige feste Belohnung wird durch 20 Marks ersetzt.','Ergebnis enthält Karte oder Ersatz. Match-ID schützt Auszahlungen.','Kein Verkaufskreislauf, keine Premiumwährung.'),
('Wiederholung','Zielkarte für 40 Marks über vier Revanches à 12 erreichbar, Rest 8. Erstgewinne verkürzen den Weg.','Nach zwei Pflichtsiegen bereits 100 Marks und zwei feste Karten.','Freie Gegnerwahl zum Üben. Kein Pflichtgrind im Storypfad.'),
('Online-Parität','Rangmodus leiht allen Spielern alle zugelassenen Karten. Freie Privatmatches können ein vereinbartes Sammlungsformat nutzen.','Server prüft Format und Deckliste. Offline-Spielstand ist keine Autorität für Rangmatches.','Spielstärke nicht an Offline-Vermögen koppeln.'),
('Abbruch und Migration','Craft nur nach Bestätigung buchen. Gespeicherte Besitz- und Währungsänderungen bilden eine Transaktion.','Migrationsprobe von Profil v1, defekte Primärdatei und wiederholtes Matchresultat.','Kein negativer Kontostand oder zusätzlicher Erstgewinn.')]
sheet('Economy & Crafting','Vorläufige Ökonomie · Jedes Rezept liefert eine fest gewählte Karte. Zahlen vor Release gegen reale Sitzungsdauer testen.','System|Regel|Rechenbeispiel oder Umsetzung|Fairness und Abnahme',econ)


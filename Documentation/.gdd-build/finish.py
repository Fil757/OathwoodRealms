from plan import *
# Link the pool index to each authoritative input row.
tables={'Content Production':'Production','Development Backlog':'Tasks','Pool Index':'Pool','Existing Characters':'FigIst','New Characters':'FigPlan','Class Balancing':'Balance','Effort Estimation':'Effort','Production Recipes':'Recipes','Development Roadmap':'Roadmap','Feature Gap Analysis':'Features'}
def addr(n,c,i):return "'"+n.replace("'","''")+"'!"+c+str(i)
for lr in ledger:
 id=lr[0];n='Existing Cards' if lr[2]=='Ist' else {'Figure':'New Characters','Spell':'New Spells','Trap':'New Traps','Artifact':'New Artifacts'}[lr[3]];i=next(i for i,r in enumerate(S[n]['r'],5) if r[0]==id);cs={'Existing Cards':('B','E','G'),'New Characters':('B','D','L')}.get(n,('B','C','E'))
 for a,c in zip([1,4,5],cs):lr[a]=F(addr(n,c,i),lr[a])
 if lr[2]=='Entwurf' and lr[3]!='Figure':lr[6]=F(addr(n,'D',i),lr[6])
def V(v):return v['v'] if isinstance(v,dict) else v
sheet('Pool Index','Ein Datensatz je regulärer DeckCard oder neuem Konzept. Bei neuen Designs die entsprechende Zeile hier registrieren. Name, Affinität und Preis folgen den Quelldaten.','Inhalt-ID|Name|Stand|Typ|Klasse|Kosten|Effektkategorie',ledger)
br=[]
def counts(group,metric,crit,fn,comment):
 out=[]
 for s in ['Ist','Entwurf']:
  paths=','.join(f'Pool[{k}],"{v}"' for k,v in [('Stand',s)]+crit)
  out.append(F('COUNTIFS('+paths+')',sum(r[2]==s and fn([V(v) for v in r]) for r in ledger)))
 row=len(br)+5;br.append([group,metric,*out,F(f'C{row}+D{row}',sum(x['v'] for x in out)),'Karten',comment])
for t in ['Figure','Artifact','Spell','Trap']:counts('Kartentyp',t,[('Typ',t)],lambda r:r[3]==t,'Reguläre Definitionen ohne Dummy, Basis und Platzhalter.')
for c in [*classes,'Ungebunden']:counts('Klasse',c,[('Klasse',c)],lambda r:r[4]==c,'Entwurfsaffinität steuert Deckbau-Empfehlung. Bestehende Nichtfiguren haben keine Klassenrestriktion.')
for t in ['Figure','Artifact','Spell','Trap']:
 for c in [*classes,'Ungebunden']:counts('Typ × Klasse',t+' / '+c,[('Typ',t),('Klasse',c)],lambda r:r[3]==t and r[4]==c,'Exklusive Zählung pro Definition.')
for c in sorted({V(r[6]) for r in ledger}):counts('Primäre Effektkategorie',c,[('Effektkategorie',c)],lambda r:r[6]==c,'Ein Leitmerkmal je Karte. Figuren im Ist als Beschwörung, im Entwurf nach Kernfähigkeit aufgeschlüsselt.')
for lo,hi in [(0,14),(15,24),(25,34),(35,49),(50,74),(75,100)]:counts('Kostenband',f'{lo}–{hi}',[('Kosten','>='+str(lo)),('Kosten','<='+str(hi))],lambda r:lo<=r[5]<=hi,'Spieler-Mana für das Ausspielen.')
for c in classes:
 for j,(label,src1,src2,col) in enumerate([('HP','HP','HP',6),('ATK','ATK','ATK',7),('DEF','DEF','DEF',8),('Aktionskosten','Aktion','Aktionskosten',9),('Special-Mana','Special effektiv','Special-Mana',13)]):
  now=[r[col] for r in chars if r[4]==c];ncol=12 if j==4 else col;future=[r[ncol] for r in new if r[3]==c]
  f1=f'AVERAGEIFS(FigIst[{src1}],FigIst[Bestand],"Regulär",FigIst[Klasse],"{c}")';f2=f'AVERAGEIF(FigPlan[Klasse],"{c}",FigPlan[{src2}])'
  allf=f'(SUMIFS(FigIst[{src1}],FigIst[Bestand],"Regulär",FigIst[Klasse],"{c}")+SUMIF(FigPlan[Klasse],"{c}",FigPlan[{src2}]))/(COUNTIFS(FigIst[Bestand],"Regulär",FigIst[Klasse],"{c}")+COUNTIF(FigPlan[Klasse],"{c}"))'
  br.append(['Figurenmittel',c+' / '+label,F(f1,statistics.mean(now)),F(f2,statistics.mean(future)),F(allf,statistics.mean(now+future)),label,'Gewichtetes Gesamtmittel aller regulären Figuren.'])
sheet('Class Balancing','Gezählt werden Definitionen, keine Deckkopien. „Gesamt“ enthält Ist und Entwurf. Auf spielpraktische Risiken geht Balance Review ein.','Auswertung|Gruppe|Ist|Entwurf|Gesamt|Einheit|Interpretation',br)
reviews=[
('Spill und Volleys','Spade / Schaden','Split the Grain trifft zwei Figuren. Bei unverteidigten schwachen Zielen kann jeder Treffer die Basis belasten.','Gegentest: beide Ziele verteidigen, ein Ziel fehlt, beide am ATK-Schwellenwert.','Medianen Basisverlust je 25 Spieler-Mana mit Blunted Spear vergleichen.'),
('Zielkontrolle gegen Zufall','Spade / Angriff','Notched Aim und feste Zielspells sparen Neuwürfe und verteuern indirekt den zufälligen Target-Befehl.','Defense, Austausch und teuer bezahlte freie Zielwahl gegeneinander testen.','Zielwahl nicht automatisch mit einem freien Angriff koppeln.'),
('Heilungsdichte','Heart / Defense','Briarwatch Reliquary, Fold the Mantle und Triage Bell können bei wiederholtem Beschwören Spiele extrem verlängern.','Vergleich mit Feldentfernung Under the Pedestal. Direkter Basisschaden ist ein unabhängiger Gegenpfad.','Partiedauer und verschwendete Heilung je Runde erfassen.'),
('Feldaktivierungen','Club / Skalierung','Moss at the Hinge und Sap Varnish verlängern fünf Aktivierungen. Wiederholte Reparatur kann die vorgesehene Lebensgrenze entwerten.','Ketten im selben Event nur einmal je Instanz prüfen. Slottausch auf fünf zurücksetzen.','Zusatzaktivierungen über vier Züge zählen; Lebensobergrenze und Fenster begrenzen.'),
('Rückholung','Alle / Kartenfluss','Thorn in the Binding plus weitere Rückholer können sich gegenseitig finanzieren. Rückkehr auf volle Hand und Kopienidentität sind kritisch.','Selbst-Rückholung sperren, effektiven Mehrpreis und Handlimit prüfen.','Netto-Karten, Spieler-Mana und Deckende über fünf Züge protokollieren.'),
('Kopien und Redundanz','Heart / Heilung','Healing Heart C und D versprechen verschiedene Heilmengen, aktuelle Payloads mit tatsächlichem Delta vergleichen. Mehrere Basisspells erfüllen dieselbe Rolle.','Gleiche Ziel- und Ausgangs-HP bei allen Varianten; Bruttowert und Nettowert messen.','Vor Variantenproduktion jedes Text-Payload-Paar freigeben.'),
('Verdeckte Gegenwehr','Trap / Information','Ohne Sichtprüfung kann gezielte Zerstörung einzelner Fallen die verborgene Identität verraten.','Blind per Platzierung wählen. Candle Test als gezielte Informationsausgabe testen.','Ereignisprotokoll gegnerseitig auf private Bezeichner prüfen.'),
('Fehlende Antwort auf Specials','Club / Zeitfenster','Normaler Defense-Schritt schützt nicht gegen alle direkten Kill-Payloads. Ein harter Special-Lock kann wiederum den Gegner ausschließen.','Faint Reprieve, Muffle the Bell und ein Deck ohne Antwort gegeneinander testen.','Dauer maximal ein Gegnerzug; keine dauerhafte Verkettung vor Freigabe.'),
('Kostenschleife','Club / Finanzierung','Kostenrabatt, Poker-Mana und ein günstiger Special können zusätzliche Aktionen selbst finanzieren.','Günstigster Special plus Green Fuse. Je Zug einen globalen Ereigniszähler mitführen.','Nettomana ≥ 0 bei beliebig wiederholbarer Aktion als Release-Blocker behandeln.'),
('Spieleröffnung','Beide Seiten','Fester erster Spieler, 14 gegen zehn Startdeckkarten und ungleicher erster Pokerzug verzerren Ergebnisse aus der Szene.','Je Matchup identische Listen, Startspielerwechsel und gleichen Seed verwenden.','Demoergebnis von Deckbalance trennen; keine Winrate ohne Stichprobengröße publizieren.')]
sheet('Balance Review','Hypothesen für Playtests. Zahlen in Entwürfen sind vorläufig. Keine simulierten Winrates oder Freigaben.','Prüffall|Rolle oder Paarung|Risiko / Interaktion|Konter und Gegenprobe|Messgröße oder Empfehlung',reviews)
def psum(scope,col):return sum(p[col]['v'] for p in prod if p[4]==scope)
eff=[];road=[];phase_tot={}
for i,phase in enumerate(ph,1):
 for scope in ['EA','Voll','Später']:
  hoursys=sum(t[10] for t in tasks if t[2:4]==[i,scope]);content=psum(scope,27) if i==3 else 0
  if not(hoursys or content):continue
  row=len(eff)+5;h=hoursys+content;lo=round(.75*h,1);hi=round(1.6*h,1)
  sf=f'SUMIFS(Tasks[Planstunden],Tasks[Phase],A{row},Tasks[Umfang],C{row})';cf=f'SUMIF(Production[Umfang],C{row},Production[Rest h])' if i==3 else '0'
  eff.append([i,phase,scope,F(sf,hoursys),F(cf,content),F(f'ROUND((D{row}+E{row})*0.75,1)',lo),F(f'D{row}+E{row}',h),F(f'ROUND((D{row}+E{row})*1.6,1)',hi),F(f'F{row}/8',lo/8),F(f'G{row}/8',h/8),F(f'H{row}/8',hi/8)])
 phase_tot[i]=[sum(r[j]['v'] for r in eff if r[0]==i) for j in [5,6,7]]
 rr=i+4;nums=[F(f'SUMIF(Effort[Phase],A{rr},Effort[{cl}])',v) for cl,v in zip(['Optimistisch h','Realistisch h','Pessimistisch h'],phase_tot[i])]
 road.append([i,phase,phasework[i-1],deps[i],['Pfadstart','Blockiert Serie','Längster Serienblock','Nach stabiler lokaler Partie','Parallel vorbereitbar ab IDs','Längster Systemblock bei Vollrelease','Parallel zu kleinen Content-Wellen','Blockiert Beta','Blockiert Freigabe','EA vor Online, Vollrelease nach Online-Beta','Nach Freigabe'][i-1],['Regelbeispiele während Asset-Sicherung','Art-Briefs während Validatorbau','Texte mit Testläufen bündeln','Dialoge während Assetproduktion','Profiltests ohne fertige UI','Transport erst gegen Headless-Regeln','Batchprüfung von Textlängen','Automatisierte Seed-Tests nachts','A/B-Seeds unbeaufsichtigt','Store-Motive vor Kandidatenfreeze','Triage bündeln'][i-1],*nums,F(f'H{rr}/8',phase_tot[i][1]/8),'Solo · 8 h je Personentag. Kalenderzeit hängt von verfügbarer Wochenkapazität ab.'])
sheet('Effort Estimation','Restbudget für Karten plus System-Planbudget. Fälle: 75 %, 100 %, 160 %. Ein Personentag = 8 Arbeitsstunden. Voll ist der Zusatz zum EA.','Phase|Bezeichnung|Umfang|System h|Content Rest h|Optimistisch h|Realistisch h|Pessimistisch h|Optimistisch PT|Realistisch PT|Pessimistisch PT',eff)
sheet('Development Roadmap','Solo-Plan in Arbeitsstunden, ohne feste Termine. EA umfasst nur Offline-Pflichtpakete. Phasen 6 und Online-Beta werden für den ersten öffentlichen Offline-Build übersprungen.','Phase|Meilenstein|Liefergegenstand|Abhängigkeit|Kritischer Pfad|Nebenläufigkeit oder Batch|Optimistisch h|Realistisch h|Pessimistisch h|Realistisch PT|Kapazität',road)
sheet('Release Scope','Umfangsentscheidung als Vorschlag. Stunden der Etappen addieren sich. Releasebudgets schließen optionale Wartungsarbeit aus.','Etappe|Inhalt|Modi und Systeme|Freigabeschwelle|Bewusste Grenze',[
 ['Interner MVP','12 Typen pro Deckliste, 24 Karten je Deck. Zwei kuratierte Lehrdecks, ein Gegner und eine Belohnung.','Lokales Duell, ein VN-Dialog, Save/Load, ein Rezept.','Ein neuer Spielstand kann ohne Editorhilfe Kampf → Kauf → Deckänderung → Revanche durchlaufen.','Interner Slice innerhalb EA-Budget. Keine separate doppelte Stundenbuchung.'],
 ['Offline Early Access','56 reguläre Ist-Definitionen auf Freigabe prüfen; 18 Pilotkonzepte (6 Figuren, 6 Spells, 3 Artefakte, 3 Fallen).','Zwei Kapitel mit vier Begegnungen, drei Leihdecks, Builder, Sammlung, Crafting und Optionen.','EA-Gates abgenommen, Blocker geschlossen, zentrale Besitz- und Ersatztests auf P1 und P2 bestanden.','Nur bestandene Karten in öffentlichen Build aufnehmen.'],
 ['Vollrelease','341 neue Konzepte plus freigegebener Bestand; vollständiger Zielpool 397 Definitionen.','Vier Kapitel mit acht Begegnungen, Revanche, private Lobby, freie Queue, Reconnect, Onlinebetrieb.','Alle EA- und Voll-Gates erfüllt. Rechte, Kostenbudget und Serverbetrieb dokumentiert.','Rangliste und Saisons als spätere Erweiterung budgetiert.'],
 ['Post-Release','Erste Wartungsrunde und priorisierte Erweiterungen.','Statistiken, Achievements und Rangliste nach Nachfrage und stabiler Population.','Eigene Freigabe je Patch, messbare Rückmeldungen und Regressionen bewertet.','Kein unbegrenztes Live-Service-Budget in der Vollrelease-Schätzung.']])
# Workspace notes and facts
sheet('Guide','Arbeitsstand 28. November 2026 · Lokaler Unity-Arbeitsbaum, ausschließlich statisch gelesen.','Thema|Arbeitsweise und Gültigkeitsgrenze',[
 ['Bedienung','Dashboard öffnen. Im Katalog nach ID, Familie, Typ oder Klasse filtern. Namen können im Bestand doppelt vorkommen; die GUID-basierten Schlüssel sind eindeutig.'],
 ['Pflege','Status und Priorität in Content Production oder Backlog ändern. Statusstufen gelten je Arbeitsschritt. Produktionsprofile liefern Schrittstunden; Entfällt schließt bewusst erlassene Arbeit. Profiländerungen betreffen alle zugehörigen Inhalte.'],
 ['Erweiterung','Neue Karte in ihrer formatierten Entwurfstabelle anlegen, neue eindeutige Konzept-ID vergeben. Passende Zeile in Pool Index und Content Production samt Profilformeln kopieren, Quellzeile und Aufwand verknüpfen. Danach Asset Requirements und QA ergänzen.'],
 ['Verweise','Ist-Schlüssel aus Typ und ersten zehn GUID-Zeichen. Original-Spiel-ID separat. NC/NA/NS/NT stehen für neue Figuren, Artefakte, Spells und Fallen. NM sind neue Figuren-Specials. Assets mit — besitzen keine belegte Zuweisung im geprüften Feld.'],
 ['Planungsbasis','Je Figur ein bezahlter Special A. Kein zusätzliches Summon B oder Passiv im Grundbudget. Neue Nichtfiguren erhalten thematische Affinität ohne Cast-Sperre. Klassenrollen sind Tendenzen.'],
 ['Projektstand','Unity '+rd('ProjectSettings/ProjectVersion.txt').splitlines()[0].split(': ')[-1]+'. Git main / 91c56be; lokale geänderte und unversionierte Skripte sowie Unity-Assets sind einbezogen. Der Commit allein reproduziert die Analyse nicht.'],
 ['Erfassung','Alle lokalen .asset-Dateien unter Assets auf Skripttyp geprüft. Scene-Decklisten über Instanzen und Prefab-Overrides aufgelöst. SampleScene und TitleScene sind die Build-Szenen. Paket-/Drittinhalte nach Ordner und Dateityp, direkte Datenreferenzen pro Payload.'],
 ['Technik','UGUI/TMP, C#, URP und LeanTween. Paketliste aus Packages/manifest.json. Nicht erreichte Laufzeitpfade und dynamische Resources-Ladung können zusätzliche Bezüge herstellen.'],
 ['Evidenz','Ist = serialisierte Daten oder statischer Code. Belegt bedeutet nachgewiesene Teilzuweisung. Entwurf, Schätzwerte und Release-Ziele sind Vorschläge. Spiel, Build, Play Mode und externe Tests waren nicht Teil der Prüfung.'],
 ['Status älterer Dokumentation','Aktuelle Szene verwendet BackDeck_2. Die älteren 52er-Listen existieren als BackDeck_1. Die aktuelle Rücknahme führt über RemoveFigureFieldEffectAt. Veraltete Defektbeschreibungen sind deshalb keine neuen Laufzeitnachweise.'],
 ['Kapazität','Roadmap enthält Systembudget und Karten-Restaufwand genau einmal. Unbezahlte Wartezeit, externe Musiklizenzen, Servergebühren und dauerhafter Betrieb sind keine Entwicklungsstunden. 25 produktive Stunden/Woche dienen allein als Umrechnungsbeispiel.'],
 ['Kennzahlen','Fortschritt misst erledigte Produktionsarbeit, gewichtet nach Profilstunden. Er ist weder QA-Quote noch Fertigstellungsgrad des gesamten Spiels. Bereits freigegebene Systemaufgaben bleiben Planstunden im Gesamtbudget.']])
sheet('Packages','Direkte Abhängigkeiten aus dem lokalen Unity-Manifest. Paketversion und Einsatz im fertigen Build sind getrennte Fragen.','Paket|Manifestwert',list(json.loads(rd('Packages/manifest.json'))['dependencies'].items()))
# Dashboard as custom layout; origin A1, chart datasets at A16:C20 and E16:F20
scope_sums={scope:sum(r[6]['v'] for r in eff if r[2]==scope) for scope in ['EA','Voll','Später']}
overall=sum(p[24]['v'] for p in prod if p[4]!='Archiv');completed=sum(p[25]['v'] for p in prod if p[4]!='Archiv')
dash=[
 ['OATHWOOD REALMS'],['Game Design Document und Entwicklungsplan · Stand 28. November 2026'],
 ['Kennzahl','Wert','Einordnung'],
 ['Bestehender Pool',F('COUNTIF(Pool[Stand],"Ist")',len(pool)),'Reguläre Definitionen; technische Hilfsobjekte separat.'],
 ['Neue Konzepte',F('COUNTIF(Pool[Stand],"Entwurf")',len(item_info)),'80 Figuren, 36 Artefakte, 200 Spells und 25 Fallen im Erstentwurf.'],
 ['Vollständiger Zielpool',F('COUNTA(Pool[Inhalt-ID])',len(ledger)),'Definitionen einschließlich aller Entwürfe.'],
 ['Content-Fortschritt',F('SUMIF(Production[Umfang],"<>Archiv",Production[Erfüllt h])/SUMIF(Production[Umfang],"<>Archiv",Production[Plan h])',completed/overall),'Stundengewichtete Bearbeitung freigaberelevanter Inhalte.'],
 ['Offline-EA · Stunden',F('SUMIF(Effort[Umfang],"EA",Effort[Realistisch h])',scope_sums['EA']),'Bestandsprüfung, Pilotwelle, 2 Kapitel und vier Begegnungen.'],
 ['Vollrelease kumuliert · h',F('SUMIF(Effort[Umfang],"Voll",Effort[Realistisch h])+B8',scope_sums['EA']+scope_sums['Voll']),'EA plus weitere Karten, vier Kapitel und freie Online-Partien.'],
 ['Personentage bis Vollrelease',F('B9/8',(scope_sums['EA']+scope_sums['Voll'])/8),'Rechenannahme: 8 Arbeitsstunden pro Personentag.'],
 ['Produktive Wochen bei 25 h',F('B9/25',(scope_sums['EA']+scope_sums['Voll'])/25),'Szenario ohne Urlaub und Unterbrechungen; keine Terminzusage.'],
 ['Nächste Freigabe','Core-Stabilität','Besitzergebundenen Draw, Kartenersatz und Zugwechsel auf beiden Seiten abnehmen.'],
 ['Freigabepfad','MVP → Offline-EA → Vollrelease','Mit der Pilotwelle Produktionszeiten messen und das Restbudget danach neu kalibrieren.'],
 [],[],['Kartentyp','Ist','Entwurf',None,'Klasse','Gesamt']]
for i,r in enumerate(br[:4]):dash.append([r[1],F(addr('Class Balancing','C',i+5),r[2]['v']),F(addr('Class Balancing','D',i+5),r[3]['v']),None,br[i+4][1],F(addr('Class Balancing','E',i+9),br[i+4][4]['v'])])
# strengthen cross-references in workbook (name to a playable concept, where unambiguous).
namemap={r[1]:r[0] for r in pool};namemap.update({v[0]:k for k,v in item_info.items()});namemap.update({r[2]:r[1] for r in chars});namemap.update({r[2]:r[0] for r in spec})
for n,col in [('New Spells',14),('New Characters',25),('New Artifacts',13),('New Traps',13)]:
 for r in S[n]['r']:
  nm=r[col]
  if nm in namemap:r[col]=nm+' · '+namemap[nm]
order=['Dashboard','Development Roadmap','Effort Estimation','Release Scope','Existing Characters','Existing Cards','New Characters','Character Variants','New Artifacts','New Spells','New Traps','Special Moves','Class Balancing','Balance Review','Content Production','Production Recipes','Workflow','Asset Requirements','Campaign Design','Campaign Progression','Encounter Decks','Economy & Crafting','Feature Gap Analysis','Multiplayer Requirements','Development Backlog','Release Checklist','Rules and Systems','Demo Decks','Field Effects','Move Steps','Conditions','Pool Index','Asset Links','Script Inventory','Asset Footprint','Packages','Guide']
for n,t in S.items():
 assert len(t['r']) and all(len(r)==len(t['h']) for r in t['r']),(n,len(t['h']))
assert len(set(x['id'] for x in objs.values()))==len(objs) and not any(d[3]=='Referenz offen' for d in deck)
assert [len(pool),len(ledger),len(pilot)]==[56,397,18],(len(pool),len(ledger),len(pilot))
for r in prod:
 for j in (24,25,26,27):assert 0<=r[j]['v']
dump('model.json',dict(sheets=S,order=order,tables=tables,dash=dash));print('Sheets',len(order),'Production',len(prod),'figs',idx,'hours',scope_sums,'rows',sum(len(t['r']) for t in S.values()))


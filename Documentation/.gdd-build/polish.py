from finish import *
from audit import fid
# Complement existing source rows with actual scene starter references and names.
S['Rules and Systems']['r']=[list(r) for r in S['Rules and Systems']['r']]
initial=[]
for side in ['P1','P2']:
 go=fid(scene,'Initial_'+side+'_Figure');o=objs.get(scene_card(go),{});initial.append(f'{side}: '+val(o,'DisplayNameOverride')+' ('+val(o,'Figure_ID')+')')
S['Rules and Systems']['r'][1][1]+=' Kostenlos gesetzte Startfiguren: '+', '.join(initial)+'.'
for d in S['Demo Decks']['r']:
 c=next((r for r in cards if r[0]==d[3]),None);d.extend([c[1] if c else 'Unaufgelöst',c[5] if c else '—',c[2] if c else '—'])
S['Demo Decks']['h']+=['Kartenname','Variante','Typ']
for r in cards:
 if r[1]=='Vesper':r[-1]='Binary Transit: Originaltext nennt 18 Basisschaden, Schritt 2 ist Player_HP −1. Heart-Mana +12. Vor Freigabe Sollwert entscheiden.'
 if r[1]=='Healing Heart' and r[5] in ['C','D']:r[-1]='Text nennt '+('30' if r[5]=='C' else '40')+' HP Heilung. Effekt-Payload setzt Figure_HP +20.'
for r in fig:
 if r[1]=='F0022':r[-1]='Binary Transit: 18 Basisschaden im Text, −1 Player_HP in Schritt 2. Gewünschten Wert entscheiden.'
notes={r[0]:r[-1] for r in cards}
for r in prod:
 if r[0] in notes:r[-1]=notes[r[0]]
for r in S['Feature Gap Analysis']['r']:
 r[2]=r[2].replace('342er Größenordnung','341 neue Konzepte')
# Uniform numeric aggregation over mixed source types; preserve the source string for absent Specials.
for r in br:
 if r[0]=='Figurenmittel':
  c,label=r[1].split(' / ');old={'HP':'HP','ATK':'ATK','DEF':'DEF','Aktionskosten':'Aktion','Special-Mana':'Special effektiv'}[label]
  r[2]['f']=f'SUMIFS(FigIst[{old}],FigIst[Bestand],"Regulär",FigIst[Klasse],"{c}")/COUNTIFS(FigIst[Bestand],"Regulär",FigIst[Klasse],"{c}")'
# Tactical-role counts are overlapping. Unknown is retained where only presentation steps exist.
def roleflags(tx,typ,isold):
 q=tx.lower()
 if isold:
  return bool(re.search(r'(?:figure|player)_hp -[1-9]|kill (?:1|true)|opponent\.\w+ figure_mana -',q)),bool(re.search(r'(?:figure|player)_hp [1-9]|self\.\w+ defending (?:1|true)|self\.\w+ def [1-9]',q))
 return bool(re.search(r'deal(?:s)? \d+|damage to (?:an?|the|each)|destroy (?:an?|one) (?:enemy|opposing)|enemy leaves defense|clear the target of one opposing|enemy figure loses',q)),bool(re.search(r'heal|prevent|put .* in defense|enters defense|ignore the (?:next|first)|would be .*destroyed|reduce the incoming',q))
S['Pool Index']['h']+=['Offensiv','Defensiv']
for lr in ledger:
 if lr[2]=='Ist':
  cr=next(r for r in cards if r[0]==lr[0]);ob=sourceobjs.get(cr[8],{});ids=[cr[8],*[link(ob,k) for k in ['SPECIAL_A','SPECIAL_B','Action','StatChange']]];tx=' '.join(moves[k][0] for k in ids if k in moves);a,b=roleflags(tx,cr[2],True)
 else:a,b=roleflags(item_info[lr[0]][5],lr[3],False)
 lr.extend([int(a),int(b)])
for j,flag in enumerate(['Offensiv','Defensiv'],7):
 counts('Explizite Wirkung',flag,[(flag,'1')],lambda r,j=j:r[j]==1,'Überlappende Markierung direkter Angriffs-, Heil- oder Schutzwirkung in Text bzw. Move-Schritten. Indirekte Auswirkungen sind nicht mitgezählt.')
for i,row in enumerate(tasks,5):
 state=row[9];h=row[10];row.extend([F(f'IF(J{i}="Fertig",1,IF(J{i}="In Arbeit",0.5,0))',0),F(f'K{i}*(1-L{i})',h)])
S['Development Backlog']['h']+=['Fortschritt','Rest h']
for r in eff:r[3]['f']=r[3]['f'].replace('Tasks[Planstunden]','Tasks[Rest h]')
S['Effort Estimation']['sub']='Restbudget aus Systemaufgaben und Produktion. Optimistisch 75 %, realistisch 100 %, pessimistisch 160 %. 8 h je Personentag. Voll ist der Zusatz zum EA.'
S['Guide']['r'][-1][1]='Produktionsfortschritt ist nach Profilstunden gewichtet. Im Backlog reduzieren Fertig und In Arbeit das System-Restbudget um 100 % bzw. 50 %. Offene Prüfungen sind keine Releasefreigabe.'
# Author distinct art motifs. Use a local mechanical pairing rather than class alone when possible.
props=[p.strip() for line in lines('motifs.txt') for p in line.split(';')];assert len(props)==200
pairs={'Targeting':'Hunter’s Measure','Defense':'Quarry Lens','Recovery':'Cairn of Names','Poker':'Pip Abacus','Handcraft':"Tiller's Fork",'Wear':'Counterweight Stone','Trapsight':'Wax Impression','Strike':'Hollow Shelter','Mending':'Hearth Gauze','Reserves':'Pip Abacus','Watch':'Watch the Gate','Oath':'Low Water Mark','Weaving':'Laced Standard','Succession':'Bell of Soft Landings','Silence':'Clear Water','Pursuit':'Carved Arrow Rest','Offerings':'Rose and Flint','Threshold':'Measured Distance','Fieldwork':'Moss at the Hinge','Memory':'Resin Memory'}
newnames={r[1]:r[0] for r in spells+art+traps};newnames.update({r[2]:r[0] for r in spec})
for i,r in enumerate(spells):
 r[11]=props[i].capitalize()+'. '+{'Heart':'Use a rosewood border and round cuts.','Club':'Use a willow braid and three green pips.','Spade':'Use a split-iron border and a pointed cut.'}[r[2]]
 r[12]=r[12].split(';')[0]+'. Start on '+props[i]+', then track the declared target.'
 theme=spell_data[i][0].split('|')[0];partner=pairs.get(theme,'Pip Abacus').replace('’',"'")
 if partner==r[1]:partner='Watch the Gate' if r[1]!='Watch the Gate' else 'Closed Ward'
 if partner in newnames:r[14]=partner+' · '+newnames[partner]
 for ar in req:
  if ar[0]==r[0]:ar[4:6]=[r[11],r[12]];break
# Preserve link between each planned card and its source records even after sorting.
ident={'Existing Cards':('CardCatalog','Schlüssel'),'New Characters':('FigPlan','ID'),'New Spells':('SpellPlan','ID'),'New Traps':('TrapPlan','ID'),'New Artifacts':('ArtifactPlan','ID')}
for n,(tab,key) in ident.items():tables[n]=tab
for ix,lr in enumerate(ledger,5):
 n='Existing Cards' if lr[2]=='Ist' else {'Figure':'New Characters','Artifact':'New Artifacts','Spell':'New Spells','Trap':'New Traps'}[lr[3]];tab,key=ident[n];hs=S[n]['h']
 for j in [1,4,5,6]:
  if isinstance(lr[j],dict):
   field=hs[ord(re.search(r'!([A-Z])',lr[j]['f'])[1])-65];lr[j]['f']=f'INDEX({tab}[{field}],MATCH(A{ix},{tab}[{key}],0))'
for n in list(ident)[1:]:
 for i,r in enumerate(S[n]['r'],5):
  r[-2]['f']=f'INDEX(Production[Plan h],MATCH(A{i},Production[Inhalt-ID],0))'
# Keep each formula attached to the selected recipe; sorting a profile or changing the input keeps hours aligned.
for i,r in enumerate(prod,5):
 k=list(hours).index(r[3])+5;old=f"'Production Recipes'!$B\${k}:$S\${k}".replace('\\','');rng=f'INDEX(Recipes[Konzept],MATCH(D{i},Recipes[Profil],0)):INDEX(Recipes[Qualitätskontrolle],MATCH(D{i},Recipes[Profil],0))'
 for j in [24,25]:r[j]['f']=r[j]['f'].replace(old,rng)
# Release checklist includes a writable evidence field and a distinct actual result.
for r in gates:r.extend(['Ausstehend','Noch kein Abnahmeprotokoll hinterlegt.'])
S['Release Checklist']['h']+=['Prüfergebnis','Fundstelle oder Protokoll']
# Explicit schedule dependency / bottleneck statements for a single developer.
S['Guide']['r'].append(['Kritischer Pfad','Offline: reproduzierbarer Stand → Regelkorrektheit → Datenvorlagen → Pilotkarten → Kampagne/Save → QA → EA. Vollrelease: Zeitfenster und Content-Wellen sowie autoritativer Kern → Online-Beta → Freigabe. Solo konkurrieren beide Stränge um dieselben Stunden. Automatisierte Tests können während Art-Arbeit laufen.'])
S['Guide']['r'].append(['Budgetentscheidung','Vor der Serie je eine Figur, einen Spell, eine Falle und ein Artefakt bis QA bringen und Ist-Stunden gegen Production Recipes messen. Bei Überschreitung der vorgesehenen Wochenkapazität die nächste Content-Welle verschieben oder reduzieren.'])
# Complete the first three loan decks; define exact master-mode substitutions per encounter.
loan=[]
for j,c in enumerate(classes):
 picks=encounter=[r for r in decks if r[0]==prog[[0,1,2][j]][0]]
 for row in picks:loan.append([c+' Loan',row[2],row[3],row[4],row[5],'Leihkern; dieselbe Karte bleibt über mehrere Leihlisten gemeinsam nutzbar.'])
S['Guide']['r'].append(['Spielbare Pilotdecks','Starter Loans enthält die drei vorgeschlagenen Leihlisten. Encounter Decks enthält die acht Gegnerlisten für Standard; die Meister-Tauschpakete sind in Master Deck Swaps festgelegt.'])
sheet('Starter Loans','Drei feste 24er-Leihdecks für den Einstieg. Besitzrechte und Dublettenregel in Economy & Crafting.','Leihdeck|Karten-ID|Karte|Typ|Kopien|Zugang',loan)
swaps=[]
for i,encrow in enumerate(prog):
 origdeck=[r for r in decks if r[0]==encrow[0]];used={r[2] for r in origdeck}
 for k,typ in enumerate(['Figure','Spell']):
  outgoing=next(r for r in origdeck if r[4]==typ and r[2]!=encrow[9]);options=[r for r in pool if r[2]==typ and r[0] not in used];options.sort(key=lambda r:(typ=='Figure' and r[3]!=encrow[5],abs(r[4]-30),r[0]));incoming=options[i%min(3,len(options))]
  swaps.append([encrow[0],encrow[3],outgoing[2],outgoing[3],incoming[0],incoming[1],2,'Priorität auf Signaturkarte, sofern legal und sinnvoll; andernfalls reguläre Botbewertung.'])
sheet('Master Deck Swaps','Meister ersetzt pro Gegner zwei komplette Kartenpaare. Größe und Kopienlimit bleiben gleich; Startressourcen entsprechen Standard.','Encounter-ID|Gegner|Heraus-ID|Heraus|Hinein-ID|Hinein|Kopien|KI-Profil',swaps)
order[order.index('Economy & Crafting'):order.index('Economy & Crafting')]=['Master Deck Swaps','Starter Loans']
S['Guide']['r'].append(['Sonderfall Bestand','Vesper/F0022 heißt im lokalen Projekt Vesper. Binary Transit nennt im Text 18 Basisschaden; der lokale Wert des zweiten Schritts ist −1. Für die Statistik ist die serialisierte Ausführung maßgeblich.'])
dump('model.json',dict(sheets=S,order=order,tables=tables,dash=dash));print('updated',len(order),'starter',initial)


from audit import *
# Leere Labor-DeckCard ist durch ihren Assetnamen explizit markiert.
empty={r[0] for r in cards if 'Empty DeckCard' in r[-1]}
for r in cards:
 if r[0] in empty:r[3]='Platzhalter'
pool[:]=[p for p in pool if p[0] not in empty]
classes=['Heart','Spade','Club']
def lines(f):return rd(tmp/f).splitlines()
def groups(f):
 g={};key=''
 for l in lines(f):
  if l.startswith('# '):key=l[2:];g[key]=[]
  elif l:g[key].append(l.split('|'))
 return g
def match(s,words):return sum(s.lower().count(w) for w in words.split('|'))
def classify(text):
 q=text.lower()
 scores=[match(q,'heal|defense|prevent|survive|full hp|defending ally|return a figure|heart'),match(q,'deal |damage to|attack|opposing base|retarget|enemy figure|spade|destroy'),match(q,'draw|mana|poker|life from|artifact|hand|deck|club')]
 return scores
def affinities(items,limits):
 left=dict(zip(classes,limits));result={}
 rows=[]
 for i,s in enumerate(items):
  v=classify(s);z=sorted(v);rows.append((z[-1]-z[-2],i,v))
 for _,i,v in sorted(rows,reverse=True):
  c=max((c for c in classes if left[c]),key=lambda c:(v[classes.index(c)],left[c]));result[i]=c;left[c]-=1
 return result
def mechanics(t):
 q=t.lower()
 if 'poker' in q and any(x in q for x in ['rank','ace','suit','redirect','reveal','payout','drawn','second card']):return 'Poker-Auswahl','Ränge 2–14 und volle Mana-Leiste prüfen.','Pokerauflösung als einzelne Ereignisse mit Rang und Farbe.'
 if any(x in q for x in ['next ','until ','at end','at the start','at the end','for the rest','cannot','would ','this turn','before your next turn']):return 'Zugfenster','Doppelte Auslösung oder falsches Ablaufende.','Marker mit Besitzer, Zielinstanz, Verbrauch und Ablaufzeit.'
 if any(x in q for x in ['graveyard','revive']):return 'Friedhof','Rückholschleife und Kartenverlust bei voller Hand.','Friedhofsauswahl mit Instanz-ID, Typfilter und Kapazitätsprüfung.'
 if any(x in q for x in ['reveal','random trap']):return 'Information','Auswahl oder Spiegelansicht verrät verborgene Daten.','Privates Auswahlfenster und explizite Sichtbarkeitsmaske.'
 if any(x in q for x in ['artifact','trap',' life']):return 'Feldkontrolle','Kostenlose Ladung kann mehrere Aktivierungen finanzieren.','Feldzielauswahl, Lebensgrenzen und instanzgenaue Entfernung.'
 if 'target' in q:return 'Zielwahl','Gezielte Wahl umgeht das übliche Farbwürfeln.','Zieländerung an lebende Instanz binden und nach Ersatz löschen.'
 if 'defens' in q:return 'Verteidigung','Defense kann Spill vollständig verhindern.','Defend-Flag beider Seiten mit Kosten- und Zeitprüfung.'
 if any(x in q for x in ['draw','hand','deck','discard']):return 'Kartenfluss','Viererhand begrenzt Wert. Ketten dürfen den falschen Stapel nicht ziehen.','Besitzergebunden ziehen, Handkapazität vor jeder Karte prüfen.'
 if any(x in q for x in ['heal',' hp']):return 'HP und Heilung','Heilobergrenze oder Selbstkosten verändern den Nettowert.','Ziel auflösen und HP vor bzw. nach Clamp protokollieren.'
 if 'damage' in q:return 'Schaden','Zusätzlicher Basisschaden durch Spill möglich.','Gemeinsamen Schadenspfad für Ziel und Basis prüfen.'
 return 'Ressource','Mehrfachausführung kann Aktionskosten refinanzieren.','Spieler- und Figuren-Mana getrennt buchen, bei 100 begrenzen.'
def brief(t):
 q=t.lower()
 if 'graveyard' in q:return 'Friedhof und Empfänger anhand der gewählten Instanz auflösen.'
 if 'artifact' in q:return 'Artefaktplatz und Besitzer vor Auflösung erneut prüfen.'
 if 'trap' in q:return 'Verdeckten Kristall anhand seiner Platzierung adressieren.'
 if 'poker' in q:return 'Pokerkarten einzeln auflösen. Ränge und Farben für die Bedingung speichern.'
 if any(x in q for x in ['target','attack']):return 'Zielinstanz vor und nach dem Treffer prüfen. Besitzerwechsel ausschließen.'
 if 'hand' in q or 'draw' in q:return 'Reihenfolge einhalten. Freie Plätze nach jeder Handänderung neu bestimmen.'
 if 'defen' in q:return 'Defense am betroffenen Figurenobjekt setzen und im Schadenspfad berücksichtigen.'
 return 'Bezugsgröße vor dem ersten Delta erfassen. Nur tatsächliche Wertänderungen melden.'
def timing(t):
 q=t.lower()
 if "owner's next turn" in q:return 'Bis zum im Text genannten Ereignis im nächsten Besitzerzug.'
 if 'before your next turn' in q or 'until your next turn' in q:return 'Bis zum Beginn des nächsten eigenen Zuges oder vorzeitigem Verbrauch.'
 if 'start of your next turn' in q:return 'Verzögert am nächsten eigenen Zugbeginn, Reihenfolge laut Text.'
 if 'this turn' in q:return 'Laufender Zug. Einmalmarker nach Verbrauch oder am Zugende entfernen.'
 if 'until played' in q or 'next time you play that copy' in q:return 'An dieser Karteninstanz bis zum nächsten Ausspielen.'
 return 'Sofort. Veränderte Werte, Kartenorte, Ziele und Defense bleiben bis zur nächsten Änderung.'
def targeting(t):
 z=[]
 for keys,lab in [('opposing base|opponent’s base|opponent\'s base','gegnerische Basis'),('your base|base hp','eigene Basis'),('enemy|opposing figure|opponent','Gegenseite'),('allied|ally|your heart|your club|your spade|your figure','eigene Figur(en)'),('artifact','Artefaktplatz'),('trap','Fallenkristall'),('graveyard','Friedhof des bezeichneten Besitzers'),('hand|deck|draw','Hand / Ziehstapel'),('poker','Pokerverteilung')]:
  if match(t,keys):z.append(lab)
 return ', '.join(z) or 'Spieler bzw. Figur gemäß Kartentext'
def activation(t):
 if t.startswith('If '):return t.split(',')[0]+'.'
 if t.startswith('Choose '):return t.split('.')[0]+'.'
 if t.startswith(('Return ','Spend ','Discard ','Lose ','Destroy an allied','Pay ','Move ','Transfer ')):return 'Ersten Auswahl- oder Zahlungsschritt vollständig erfüllen.'
 return 'Eigener Aktionszug. Gewählte Pflichtziele müssen beim Ausspielen gültig sein.'
def planid(prefix,i):return f'{prefix}-{i:03d}'
new=[];spec=[];variants=[];art=[];traps=[];spells=[];item_info={};assets=[];recipe={}
sg=groups('spells.txt');fgrp=groups('fields.txt');fam=lines('families.txt');ab=groups('abilities.txt');idx=Counter()
existing={r[2].split()[-1]:r for r in chars}
for f,line in enumerate(fam):
 family,body,gear,mark=line.split('|');orig=existing.get(family);mapping={}
 for ci,c in enumerate(classes):
  if orig and orig[4]==c:mapping[c]=orig[1];continue
  j=idx[c];idx[c]+=1;mv,txt=ab[c][j];i=len(new)+1;id=planid('NC',i);mid=planid('NM',i);mapping[c]=id
  level=orig[5] if orig else ('Novice' if f%3==0 else 'Adept')
  anchor=[r for r in chars if r[4]==c and r[5]==level];a=anchor[(f+ci)%len(anchor)]
  hp=max(35,a[6]+[-4,2,5,0][(f+ci)%4]);atk=max(12,a[7]+[-2,0,2][f%3]);df=max(4,a[8]+[1,-2,0][(f+ci)%3]);action=a[9];price=int(a[14]) if str(a[14]).isdigit() else 30;cost=max(12,a[13]+[-2,0,2][f%3]);mx=mechanics(txt);name=f'{c} {level} {family}'
  accessory=['a rose-linen field wrap','a red sight vane','a green brass counter'][ci];colour=['warm rose','smoke red','reed green'][ci];gesture=['unwinds the wrap across the chosen slot','holds a sightline, then snaps the wrist','turns the counter and releases its last bead'][ci];sfx=['two muted cloth strokes and a low bell','a dry bow snap followed by a slate tick','a ratchet click and a hollow wooden knock'][ci]
  anim=f'The bearer raises {gear}, then {gesture}. A {colour} ring contracts on resolution.';syn=['Briarwatch Reliquary','Spade Adept Vesper','Life for Cards'][ci]
  role={'Heart':'Schutz und Erholung','Spade':'Angriff und Zielkontrolle','Club':'Ressourcen und Kartenfluss'}[c]+' · '+mx[0]
  weakness=['Benötigt Zeit zwischen Einstellen und Auszahlen der Schutzwirkung.','Kann bei ungültigem Ziel einen Zug an Wirkung verlieren.','Investiert Figuren-Mana vor dem nächsten wertvollen Folgeschritt.'][ci]
  counter=['Direkten Basisschaden einsetzen oder Schutzfigur zuerst entfernen.','Ziel ersetzen oder vor dem Treffer in Defense gehen.','Club vor dem Folgezug entfernen und Handplätze unter Druck setzen.'][ci]
  new.append([id,name,family,c,level,role,hp,atk,df,action,0,price,cost,mid,mv,txt,activation(txt),'Einmal je Besitzerzug. '+timing(txt),'Gewinnt Tempo durch '+mx[0]+'.',weakness,body,gear+' / '+accessory,mark,anim,colour+' motes / '+sfx,syn,counter,mx[1],mx[2], 'Bestandsanker '+a[1]])
  spec.append([mid,'Entwurf',mv,id,cost,txt,brief(txt),anim,sfx,'Einmal je eigenem Zug; '+activation(txt),id]);item_info[id]=(name,'Figure',c,price,mx[0],txt,gear,anim,counter); 
 variants.append([family,mapping['Heart'],mapping['Spade'],mapping['Club'],orig[1] if orig else 'Neue Familie',body+' / '+gear+' / '+mark,'Varianten behalten Silhouette und Hauptrequisite. Farbkennung, Handpose und Gürtelaufsatz wechseln.'])
sheet('New Characters','80 Entwürfe · Werte vorläufig. Pro Special maximal eine Aktivierung je Besitzerzug als neue Regel. Null Startmana, Maximum 100.','ID|Figur|Familie|Klasse|Stufe|Rolle|HP|ATK|DEF|Aktionskosten|Startmana|Spieler-Mana|Special-Mana|Move-ID|Special Move|Englischer Regeltext|Aktivierung|Dauer und Limit|Stärke|Schwäche|Körperbau und Kleidung|Ausrüstung|Erkennungsmerkmal|Animation|VFX und SFX|Synergiepartner|Konter|Balancing-Risiko|Implementierung|Werteanker',new)
sheet('Character Variants','34 Familien · Bestehende Spiel-IDs und neue Konzept-IDs. Vesper ist die Schreibweise des F0022-Assets. Gemeinsame Gestaltung ist ein Art-Direction-Vorschlag.','Familie|Heart|Spade|Club|Ausgangsfigur|Gemeinsames Motiv|Produktionsvorgabe',variants)
sheet('Special Moves','77 lokale Payloads plus die Specials der 80 geplanten Figuren. Spiel-ID kann im Quellasset fehlen oder mehrfach vorkommen.','Schlüssel|Stand|Name|Spiel-ID oder Figur|Figuren-Mana|Text|Effektkette|Animation|Audio|Bot-Kriterium oder Aktivierung|Quelle oder Konzept-ID',sm+spec)
spell_data=[(key,*row) for key,ls in sg.items() for row in ls];aff=affinities([x[2] for x in spell_data],[67,66,67])
for ix,(key,name,txt) in enumerate(spell_data):
 theme,category,prop,anime,use,counter=key.split('|');id=planid('NS',ix+1);c=aff[ix];mx=mechanics(txt);q=txt.lower()
 price=([18,20,22,25][ix%4] if not any(w in q for w in ['each ','all ','destroy','revive','draw two cards','prevent','cannot','recover','return one figure','return a spell']) else [25,30,33,40][ix%4])
 if name in ['Second Purse','Stake the Lantern','Frugal Cut','Spent Clover']:price=12
 motive=f'{name} — {prop.lower()}, framed in a '+{'Heart':'rosewood arch','Spade':'split flint arch','Club':'braided willow arch'}[c]+'.'
 synergy={'Heart':'Briarwatch Reliquary','Club':"Pip Abacus",'Spade':'Notched Aim'}[c]
 if category in ['Fallenspiel','Feldkontrolle']:synergy="Trapwright's Receipt"
 if category=='Friedhof':synergy='Cairn of Names'
 if category=='Artefaktzustand':synergy='Carved Arrow Rest'
 spells.append([id,name,c,category,price,txt,brief(txt),activation(txt),targeting(txt),timing(txt),'Hand 4, Mana 100. Kosten vor Effekt. Keine kostenlose Kopie derselben Karte.',motive,anime+'; resolve only after the choice is confirmed.',use,synergy,counter,mx[1],mx[2]])
 item_info[id]=(name,'Spell',c,price,category,txt,motive,anime,counter)
headers='ID|Name|Affinität|Kategorie|Spieler-Mana|Englischer Kartentext|Auflösung|Aktivierung|Zielgruppe|Wirkungsdauer|Grenzen|Kartenmotiv|Animation|Taktischer Nutzen|Synergiepartner|Gegenmaßnahme|Balancing-Risiko|Technische Umsetzung'
sheet('New Spells','200 eigenständige Entwürfe · Affinität ist ein Deckbau-Tag. Keine harte Cast-Sperre geplant. Text präzisiert Wahl, Mengen und Timing. Sämtliche Kosten sind Testwerte.',headers,spells)
for typ,ls in fgrp.items():
 aff=affinities([' '.join(r[2:]) for r in ls],[12,12,12] if typ=='Artifact' else [8,9,8])
 for ix,(name,prop,trig,op) in enumerate(ls):
  id=planid('NA' if typ=='Artifact' else 'NT',ix+1);c=aff[ix];artif=typ=='Artifact';txt=(f'Once per turn, when {trig}, {op}. Spend 1 life.' if artif else f'When {trig}, {op}. Then remove this trap.');mx=mechanics(op);price=([20,30,40][ix%3] if artif else [20,35,40,50][ix%4]);a=f'Zoom on {prop}. '+('One of five notches fades after the response.' if artif else 'Turn the crystal face up, flash its suit, then dissolve it.')
  sy={'Heart':'Briarwatch Reliquary','Spade':'Spade Adept Vesper','Club':'Spent Clover'}[c]
  counter=('Vor dem genannten Ereignis mit Under the Pedestal entfernen.' if artif else 'Mit Candle Test aufdecken, mit Glass Sweep entfernen oder das konkrete Ereignis bis zum Ablauf meiden.')
  use='Beim Ereignis „'+trig+'“ den Ertrag „'+op+'“ vorbereiten.'
  row=[id,name,c,mx[0],price,txt,trig,op,'Bis zur Entfernung oder fünften Aktivierung.' if artif else 'Einmalig; Ablauf nach drei eigenen Zugbeginnen.', 'Maximal einmal pro Spielerzug und Exemplar. Drei Artefaktplätze.' if artif else 'Eine Reaktion pro Exemplar. Vor der Reaktion als verbraucht markieren.',prop,a,use,sy,counter,mx[1],mx[2]]
  (art if artif else traps).append(row);item_info[id]=(name,typ,c,price,mx[0],txt,prop,a,counter)
for n,rs in [('New Artifacts',art),('New Traps',traps)]:sheet(n,'Entwurf · Alle Kosten sind vorläufig. Trigger und Antwort sind getrennte Arbeitsfelder für das Authoring.','ID|Name|Affinität|Kategorie|Spieler-Mana|Englischer Kartentext|Trigger|Effekt|Dauer|Einschränkungen|Kartenmotiv|Animation und VFX|Taktischer Nutzen|Synergiepartner|Gegenmaßnahme|Balancing-Risiko|Implementierung',rs)
assert len(new)==80 and len(art)==36 and len(traps)==25 and len(spells)==200
assert len(set(x[0] for x in new+art+traps+spells))==341 and len(set(x[1] for x in new+art+traps+spells))==341


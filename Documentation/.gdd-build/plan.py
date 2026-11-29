from product import *
from textwrap import shorten
def F(expr,v):return {'f':expr,'v':v}
def L(n):
 out=''
 while n:n,a=divmod(n-1,26);out=chr(65+a)+out
 return out
phasework=['Snapshot sichern, dann Besitz, Trigger und Aktionszahlung reparieren.','Vier Vorlagentypen und Schema-Validator auf einer Pilotkarte je Typ abnehmen.','EA-Pilot zuerst. Übrige Karten in Wellen von 12–18 nach Mechanik und Modellfamilie.','Zwei Kapitel für EA, vier für Vollrelease. Gegnerlisten stehen in Encounter Decks.','Sammlung, Deckprüfung und atomare Auszahlung integrieren.','Private Räume vor öffentlicher Queue, Reconnect und Online-Beta.','UI mit realen langen Texten testen; Animationen auf gemeinsamem Timing aufbauen.','Regelsuite, Performance-Baseline und frische Installation auf Zielhardware.','Matchpaarungen spiegeln, Ausreißer ändern und identische Seeds erneut spielen.','EA und Vollrelease erhalten getrennte Kandidaten und Abnahmelisten.','Erste Wartungsrunde. Weiterer Betrieb separat nach tatsächlichem Aufwand budgetieren.']
recipes=[
 ('Konzept','Thema, Rolle und Gegenentscheidung freigeben.','Vorfeld','Bestehenden Familienbrief übernehmen.'),
 ('Stats und Text','Text und drei Zahlen gegen Referenzkarte lesen; Kostenquelle prüfen.','Konzept','Kartentext aus Datenparametern prüfen.'),
 ('Charakterdesign','Turnaround, Silhouette und Klassenakzent zeichnen.','Konzept','Ein Familienblatt und drei austauschbare Akzente.'),
 ('Kartenmotiv','Motiv auf Kartenformat ausarbeiten und kleine Ansicht prüfen.','Konzept','Einheitliches Framing, Atlas und Zuschnitt.'),
 ('Modell','Modell oder Artefaktaufsatz erstellen, Maßstab und Pivot prüfen.','Charakterdesign / Kartenmotiv','Familienmesh bzw. Sockel mit Materialvarianten.'),
 ('Standardanimation','Idle, Treffer, Angriff und Rückkehr am Modell prüfen.','Modell','Gemeinsame Pose und Transformkurven.'),
 ('Special-Animation','Special-Keypose, Zielanker und Rückkehr erstellen.','Modell / Stats und Text','Attack, Hover, Stomp und Tween-Profile.'),
 ('Kartenanimation','Flug, Landung oder Kristallöffnung anbinden.','Kartenmotiv','DeckCardDisplay-Flug mit konfigurierbarem Auftreffpunkt.'),
 ('VFX','Effektfarbe, Partikel und Zielanker in beiden Perspektiven prüfen.','Kartenanimation','Geteilte Partikel mit Farb- und Größenparametern.'),
 ('SFX','Mischung, Pegel, Loop-Ende und Auswahlton abnehmen.','Animation','SoundProfile aus kurzem Impact und optionalem Loop.'),
 ('Fähigkeit','Special und Ziel-/Besitzerauflösung als Schritte umsetzen.','Stats und Text','Wiederverwendbare SpecialMove-Bausteine.'),
 ('Karteneffekt','Trigger, Kosten, Auswahl, Ablauf und Rücknahme verdrahten.','Stats und Text','Feld- und Move-Rezepte mit stabiler Instanz-ID.'),
 ('Unity','DeckCard-Instanz duplizieren, card zuweisen, GameObject umbenennen.','Daten und Medien','Referenzvalidator, keine GUID-Neuvergabe bestehender Assets.'),
 ('UI','Vorderseite, Langtext, Spiegel und Auswahlbild prüfen.','Unity','Textlayout mit drei repräsentativen Längen.'),
 ('Funktionstest','P1 und P2, ungültiges Ziel, volle Hand, Ersatz und Zugwechsel prüfen.','Unity / UI','Ein Seed- und Zieltest je Rezept plus Sonderfälle.'),
 ('Balancing','Zwei Decks spiegeln, Kartenwert protokollieren und Entscheidung festhalten.','Funktionstest','Gleiche Seeds für A/B-Vergleich verwenden.'),
 ('Bugfixing','Reproduzierten Fehler korrigieren oder Prüfbericht ohne Befund freigeben.','Funktionstest','Fehlerklasse im Rezept beheben und alle Nutzer erneut prüfen.'),
 ('Qualitätskontrolle','Text, Bild, Effekt, Audio und Testnachweis gemeinsam freigeben.','Balancing / Bugfixing','Review nach Familie und Triggerform bündeln.')]
stages=[r[0] for r in recipes]
hours={'Figur Variante':[1,1,3,3,6,2,3,1,2,1,3,1,2,1,3,2,2,1],'Figur neu':[2,2,5,4,14,4,4,1,3,1,4,1,2,2,3,3,3,2],'Spell':[.5,1,0,3,0,0,0,.5,1,.5,0,2,1,.5,1.5,1,1,.5],'Artifact':[1,1,0,3,3,0,0,.5,1,.5,0,3,1,.5,2,1,1,.5],'Trap':[1,1,0,3,0,0,0,1,1,.5,0,3,1,.5,2,1,1,.5],'Bestandsfigur':[.5,1,1,1,2,1,1.5,.5,1,.5,1,1,1,.5,2,2,1,.5],'Bestandskarte':[.5,.5,0,1,0,0,0,.5,.5,.5,0,1,.5,.5,1.5,1,.5,.5],'Technikprüfung':[0,.25,0,0,0,0,0,0,0,0,0,.25,.25,0,.5,0,.25,.25]}
sheet('Production Recipes','Schätzung in Stunden je Objekt und Arbeitsschritt. Stunden sind editierbar und speisen den Tracker. 0 = Schritt entfällt.','Profil|'+'|'.join(stages),[[k,*v] for k,v in hours.items()])
sheet('Workflow','Schrittdefinitionen für alle Karten. Status je Inhalt in Content Production; Stunden und Abhängigkeiten hier über Profil und Schritt ermitteln.','Schritt|Offener Arbeitsschritt und Abnahme|Voraussetzung|Wiederverwendung',recipes)
pilot=set()
for c in classes:pilot.update(x[0] for x in [r for r in new if r[3]==c][:2])
for arr,num_ in [(art,1),(traps,1),(spells,2)]:
 for c in classes:pilot.update(r[0] for r in [x for x in arr if x[2]==c][:num_])
prod=[];req=[];ledger=[];sourceobjs={o['id']:o for o in objs.values()}
def track(id,name,typ,profile,scope,origin,notes,statuses=None):
 w=hours[profile];statuses=statuses or ['Fertig' if j in (0,1) and w[j] else 'Offen' if w[j] else 'Entfällt' for j in range(18)]
 q=len(prod)+5;k=list(hours).index(profile)+5;wr=f"'Production Recipes'!$B\${k}:$S\${k}".replace('\\','');sr=f'G{q}:X{q}';total=sum(w);done=sum(v*({'Fertig':1,'Belegt':1,'In Arbeit':.5,'Entfällt':1}.get(s,0)) for v,s in zip(w,statuses));rem=total-done
 prod.append([id,name,typ,profile,scope,'P0' if scope=='EA' else 'P1' if scope=='Voll' else 'P3',*statuses,F(f'SUM({wr})',total),F(f'SUMIF({sr},"Fertig",{wr})+SUMIF({sr},"Belegt",{wr})+0.5*SUMIF({sr},"In Arbeit",{wr})+SUMIF({sr},"Entfällt",{wr})',done),F(f'IF(Y{q}=0,0,Z{q}/Y{q})',done/total if total else 0),F(f'Y{q}-Z{q}',rem),origin,notes])
 return total
for id,(name,typ,c,price,cat,txt,prop,anim,ctr) in item_info.items():
 profile=('Figur Variante' if next(x for x in new if x[0]==id)[2] in existing else 'Figur neu') if typ=='Figure' else typ
 scope='EA' if id in pilot else 'Voll';total=track(id,name,typ,profile,scope,'Vorschlag','Konzept und Statentwurf liegen vor. Übrige Schritte nach Workflow ausführen.')
 req.append([id,name,typ,'Geplant',prop,anim,'Familienrig und Porträtzuschnitt' if typ=='Figure' else 'Kartenrahmen, Flugkurve und Zielring','SoundProfile mit kurzem Impact; Loop nur bei Auswahl.','Vollständiges Medienpaket produzieren; auf beiden Seiten im Kartenformat prüfen.'])
 ledger.append([id,name,'Entwurf',typ,c,price,cat])
for n in ['New Characters','New Artifacts','New Spells','New Traps']:
 t=S[n];t['h']+=['Produktion h','Davon Fähigkeit und Karteneffekt h']
 for r in t['r']:
  p=next(p for p in prod if p[0]==r[0]);row=prod.index(p)+5;k=list(hours).index(p[3])+5
  r.extend([F(f"'Content Production'!Y{row}",p[24]['v']),F(f"SUM('Production Recipes'!L{k}:M{k})",sum(hours[p[3]][10:12]))])
def cat_actual(r):
 if r[2]=='Figure':return 'Beschwörung'
 obj=sourceobjs[r[8]] if r[8] in sourceobjs else {};e=r[9]
 if r[2] in ['Trap','Artifact']:
  eff=[link(obj,k) for k in ['Action','StatChange']];e+=' '+' '.join(moves[x][0] for x in eff if x in moves)
 if 'ReviveFigure' in e or 'ReturnToHand' in e:return 'Friedhof'
 if 'Destroy ' in e:return 'Feldkontrolle'
 if 'Kill ' in e:return 'Direktschaden'
 if re.search(r'(?:Player|Figure)_HP -',e):return 'Direktschaden'
 if re.search(r'(?:Player|Figure)_HP [1-9]',e):return 'Heilung'
 if 'DECKCARDS_DRAWING' in e:return 'Hand und Deck'
 if 'POKERCARDS_DRAWING' in e:return 'Pokerlenkung'
 if 'ATK ' in e or 'DEF ' in e or 'ActionCost ' in e:return 'Statmodifikation'
 if '_Mana ' in e:return 'Ressourcen'
 return 'Feldbedingung' if r[2]!='Spell' else 'Zielwahl'
for r in cards:
 id,name,typ,qual,c,_,price,txt,pid,eff,*_=r;reg=qual=='Regulär';profile='Bestandsfigur' if reg and typ=='Figure' else 'Bestandskarte' if reg else 'Technikprüfung'
 w=hours[profile];haveart=r[12]!='—';ob=sourceobjs.get(pid,{});model=link(ob,'FIGURE_PREFAB') if typ=='Figure' else '—';sts=['Entfällt' if not v else 'Belegt' if (reg and (j in [0,1,11] or (j==3 and haveart) or (j==4 and model!='—') or (j==10 and ref(ob,'SPECIAL_A')) or (j==12 and r[14]>0))) else 'Offen' for j,v in enumerate(w)]
 risk=('Text-/Payloadabweichung bei C/D prüfen: tatsächlichen Heal-Wert vergleichen.' if name=='Healing Heart' and r[5] in ['C','D'] else 'Globaler Effekt-Draw kann falsches Deck bedienen.' if 'DECKCARDS_DRAWING' in eff else 'Feldbesitz, Verfallszeit und Verbrauch beim Ersetzen prüfen.' if typ in ['Artifact','Trap'] else 'Zielverlust, Kosten und Nullziel während der Auflösung prüfen.')
 if name=='Helios':risk='F0021 nutzt Referenzen der F0019-Familie. Passivbindung und Rücknahme prüfen.'
 if not reg:risk='Technisches Hilfsasset. Vor Aufnahme in ein Deck fachlich prüfen.'
 r.extend(['Asset und Payload statisch erfasst' if reg else qual,risk])
 scope='EA' if reg else 'Archiv';track(id,name,typ,profile,scope,'Ist',risk,sts)
 req.append([id,name,typ,'Ist',r[12],model,'Move-/Feldreferenz '+pid,'Siehe Special Moves und Medienreferenzen der Payload.','Artwork '+('zugewiesen' if haveart else 'nicht zugewiesen')+'. Animation, Rechte und Darstellung manuell abnehmen.'])
 if reg:ledger.append([id,name,'Ist',typ,c,price,cat_actual(r)])
S['Existing Cards']['h']+=['Implementierungsstatus','Prüfpunkt oder Risiko']
# Payloads technisch prüfen; ein vorhandener Figure-DeckCard-Satz wird nur einmal als Produktionsobjekt gezählt.
for o in objs.values():
 if o['t']=='DeckCard':continue
 if o['t']=='Figure' and any(r[8]==o['id'] for r in cards):continue
 id=o['id'];parent=[r[0] for r in cards if r[8]==id] or [x['id'] for x in objs.values() if o is not x and pg[o['p']] in x['s']]
 arc='/Dummy' in o['p'] or not parent
 track(id,val(o,'m_Name'),o['t'],'Technikprüfung','Archiv' if arc else 'EA','Ist · Hilfsasset','Referenzen und Grenzfall prüfen: '+(', '.join(parent[:4]) if parent else 'keine direkte SO-Referenz ermittelt'),['Entfällt' if not v else 'Belegt' if j in [1,11,12] else 'Offen' for j,v in enumerate(hours['Technikprüfung'])])
for r in fig:
 r.extend(['Figure-SO statisch belegt',('F0019-Komplex: Kill-Move als Reverse bzw. geteilte Passivbindung prüfen.' if r[1] in ['F0019','F0021'] else 'SM0002: ungefiltertes Figurenziel und globalen Draw prüfen.' if r[1]=='F0002' else 'Mana, Max-HP und Besitzer beim gleichfarbigen Ersatz prüfen.')])
S['Existing Characters']['h']+=['Implementierungsstatus','Prüfpunkt oder Risiko']
sheet('Content Production','Je Inhalt und Schritt editierbarer Status. Belegt = Assetnachweis für diesen Schritt. In Arbeit = pauschal 50 %. Entfällt zählt als abgeschlossen. Archiv ist aus Releasebudgets ausgeschlossen.','Inhalt-ID|Name|Typ|Profil|Umfang|Priorität|'+'|'.join(stages)+'|Plan h|Erfüllt h|Fortschritt|Rest h|Stand|Offene Arbeit',prod)
sheet('Asset Requirements','Ist-Referenzen und geplante Medien pro Karte. Verknüpfte Spezialeffekte zusätzlich in Move Steps und Asset Links.','Inhalt-ID|Name|Typ|Stand|Artwork oder Motiv|Modell oder Bewegung|Wiederverwendung|Audio|Produktionsbedarf',req)
# Add script inventory and asset evidence.
descr={}
for l in rd('Assets/Scripts/docs/CODEBASE_MAP.md').splitlines():
 m=re.match(r'\| ' + chr(96)+r'([^|]+\.cs)'+chr(96)+r' \| ([^|]+)',l)
 if m:descr[m[1]]=m[2].strip()
sc=[]
for p in sorted(pg):
 if not p.endswith('.cs') or not p.startswith(('Assets/Scripts/','Assets/Editor/')):continue
 ss=rd(p);sc.append([pg[p][:12],Path(p).stem,p.split('/')[2],descr.get(p.removeprefix('Assets/Scripts/'),'Deklarationen und Einstiegspunkte siehe rechts.'),', '.join(dict.fromkeys(re.findall(r'\b(?:class|enum|struct)\s+(\w+)',ss)))[:780],', '.join(dict.fromkeys(re.findall(r'\bpublic\s+(?:static\s+)?(?:void|bool|int|IEnumerator)\s+(\w+)\s*\(',ss)))[:1100] or 'Keine passenden öffentlichen Methoden',len(ss.splitlines()),p])
sheet('Script Inventory','Eigene Gameplay- und Editor-C#-Dateien im lokalen Arbeitsbaum. Zuständigkeitsbeschreibung aus Projektkarte; Deklarationen und Pfade aktuell gelesen.','Schlüssel|Datei|Modul|Verantwortung|Typen|Öffentliche Einstiegspunkte (Auswahl)|Zeilen|Pfad',sc)
aidx=defaultdict(Counter)
for p in pg:
 path=Path(p)
 if path.suffix and path.is_file():aidx[p.split('/')[1] if p.count('/')>1 else '(Assets root)'][path.suffix.lower()]+=1
sheet('Asset Footprint','Lokale Assets mit Unity-Metadatei nach Ordner und Dateityp. Zählung umfasst mitgelieferte Pakete, Demos und Recovery. Verwendung im Release offen.','Ordner unter Assets|Dateityp|Dateien',[[a,k,v] for a,d in sorted(aidx.items()) for k,v in sorted(d.items())])
refs=[]
for o in objs.values():
 for k,g in sorted(set(re.findall(r'([\w]+): \{fileID: -?\d+, guid: ([a-z0-9]+)',o['s']))):
  if k.startswith('m_'):continue
  refs.append([o['id'],val(o,'m_Name'),k,objs.get(g,{}).get('id','Medienasset'),meta.get(g,'GUID nicht aufgelöst'),g])
sheet('Asset Links','Direkte GUID-Referenzen benannter serialisierter Felder. Gruppen-Items separat in Conditions; identische Verweise pro Feld dedupliziert.','Quelle-ID|Quelldatei|Datenfeld|Ziel-ID oder Art|Zielpfad|GUID',refs)
rule=[
('Basen und Mana','200 Basis-HP, Startmana 100, Cap 100. Regulärer Zug +50 Spieler-Mana. Figuren erhalten separates Mana bis 100.','Player1.asset; LoadToFigure; GameProcessController','Cast und Special getrennt bezahlen.'),
('Start und Deck','P1 beginnt; Starterfiguren aus Initial-Cast. Beide Decks wählen lokal BackDeck_2. Vier Handplätze, Nachziehen füllt bis vier.','SampleScene; PlayerDeck; GameProcessController','Deckgröße ist eine Szenenkonfiguration.'),
('Normalangriff','Lebende gegnerische Figuren erfordern ein Zielobjekt. Bei leerem gegnerischem Feld Basis angreifen. Angriff beendet eigene Defense.','AttackController; DamageToFigure','Zielverlust und wartenden Folgeangriff prüfen.'),
('Defense und Spill','Ohne Defense: Figur verliert D, Basis zusätzlich max(0,D−Ziel-ATK). In Defense: Figur verliert max(0,D−DEF), Basis erhält keinen Spill.','DamageToFigure.ApplyDamage','40 gegen ATK 25/DEF 12: ohne Defense 40 + 15, mit Defense 28 + 0.'),
('Target','Zufall aus drei Farben, nicht nur belegten Slots. Target kostet Figuren-Mana. Ziel ist eine Objektinstanz.','TargetingSystem; TurnManager','P1/P2 bei leerem gewürfeltem Slot vergleichen.'),
('Poker','Regulär sieben Karten. Rang 2–14 füllt Mana einer anwesenden eigenen Figur passender Farbe.','PokerCard_DB; PokerCard_Display; PokerCard_Animation','Random.Range(1,39) schließt Index 0 aus; Reload der statischen Liste prüfen.'),
('Figuren und Klassen','Ein Slot je Heart, Spade, Club; Ersatz gleicher Farbe. Heart unterstützt, Spade übt Druck aus, Club versorgt. Effekte sind frei kombinierbar.','Figure; FigureCaster; Figure-SOs','Spezial B beim Summon, Feldpassive solange gebunden.'),
('Aktionsgrenzen','Normale Aktionen durch Mana und Locks begrenzt. Fünf Aktionen im Feld actions_perTurn sind kein durchgesetztes Zugbudget.','TurnManager; AttackController','Einmal-Limits der neuen Entwürfe erfordern neue Marker.'),
('Artefakte','Drei Plätze, regulär fünf Aktivierungen. ConditionBlock prüft Zustand oder Ereignis, Action bzw. StatChange/Reverse reagiert.','FieldCaster; FieldCardController; FieldCardPlaceHolder','Beim Ersetzen Lebensreset und Rücknahme einzeln prüfen.'),
('Fallen','FieldCard mit used_as_trap; Kristall mit drei Leben. Eigenzugbeginn verbraucht ein Leben, Auslösung verbraucht das Exemplar.','TrapCardHandler; TrapCardDisplay','Zerstörung und Ablauf auf exakte Platzierung prüfen.'),
('Friedhof','Separate Liste pro Seite. Zauber nach Auflösung, Figuren bei Tod/Ersatz, Feldkarten bei Entfernung. Wiederbelebung erfordert freien Farbslot.','PlayerDeck; GraveyardRecoveryTarget; FigureCaster','Volle Hand, leere Liste, zwei identische Exemplare prüfen.'),
('Verdeckte Auswahl','Gegnerische Feldkarten zerstören und Friedhof wählen über Auswahlfenster. Spiegelansicht und Botvorschau sind lokale Darstellung.','FieldDestructionTarget; FieldTargetSelectionMenu; SpellSelectionPreview','Online private Auswahlen auf Serverseite filtern.'),
('Spielende','Basis-HP ≤0 oder Restdeckprüfung beim Übergabepfad. Abgebende Seite kann bei leerem Deck verlieren.','TurnManager; GameProcessController','Doppelk.o., leerer Draw und laufende Effekte als Regelentscheidung abnehmen.'),
('Datenmodell','DeckCard → Figure, SpecialMove oder FieldCard. Field → Block → Gruppen/Items; Action und Reverse → Move → Stats/Animation/Sound.','DeckCard.cs; FieldCard.cs; SpecialMove.cs; ConditionBlock.cs','GUID ist stabiler als frei gewählte bzw. leere Spiel-ID.'),
('Besitz und Timing','Display_Figure, PlayerDeck, beide Feldcontroller und TurnManager halten Zustand. Animation und Coroutines lösen Buchungen aus.','Assets/Scripts; SampleScene','Autoritativen Zustand vor Onlinebetrieb aus der Präsentation lösen.')]
sheet('Rules and Systems','Statische Befunde. Designabsicht und noch erforderliche Laufzeitproben stehen beim jeweiligen System.','System|Belegter Ablauf|Quelle im Projekt|Prüfung oder Folge',rule)


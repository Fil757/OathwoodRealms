import os,re,json,subprocess,collections,statistics,math
from pathlib import Path
from collections import Counter,defaultdict
tmp=Path(__file__).parent
def rd(p):return Path(p).read_text(encoding='utf-8-sig',errors='replace')
def rg(*args):return subprocess.check_output(['rg',*args],encoding='utf-8',errors='replace').splitlines()
def dump(n,obj):(tmp/n).write_text(json.dumps(obj,ensure_ascii=False,default=str),encoding='utf-8')
def atom(s,k,d=''):
 m=re.search(r'^[ \t]*'+re.escape(k)+r':[ \t]*(.*)$',s,re.M)
 return m[1].strip() if m else d
def guid(v):
 m=re.search(r'guid: ([a-f0-9]{32})',v);return m[1] if m else ''
meta={}
for l in rg('--no-heading','--no-line-number','-g','*.meta','^guid: [a-f0-9]{32}','Assets'):
 p,g=l.rsplit(':guid: ',1);meta[g]=p.replace('\\','/')[:-5]
pg={p:g for g,p in meta.items()}
types='Figure DeckCard SpecialMove FieldCard ConditionBlock ConditionItem SoundProfile'.split()
scripts={g:Path(p).stem for g,p in meta.items() if p.startswith('Assets/Scripts/') and p.endswith('.cs') and Path(p).stem in types}
objs={}
for p in sorted(pg):
 if not p.endswith('.asset'):continue
 with open(p,'rb') as f:m=re.search(rb'm_Script: \{fileID: \d+, guid: (\w+)',f.read(2500))
 if not m or m[1].decode() not in scripts:continue
 t=scripts[m[1].decode()];s=rd(p);d={}
 for a in re.finditer(r'^  (\w+):[ \t]*([^\n]*)((?:\n    (?![-\s])[^:\n]+(?=\n|$))*)',s,re.M):
  v=' '.join((a[2]+a[3]).split())
  if v.startswith('"') and v.endswith('"'):
   try:v=json.loads(v)
   except:pass
  d[a[1]]=v
 g=pg[p];objs[g]={'t':t,'s':s,'p':p,'d':d,'id':{'Figure':'FIG','DeckCard':'DC','SpecialMove':'MOV','FieldCard':'FLD','ConditionBlock':'CB','ConditionItem':'CI','SoundProfile':'SFX'}[t]+'-'+g[:10]}
def by(t):return [o for o in objs.values() if o['t']==t]
def val(o,k,d='—'):return o.get('d',{}).get(k) or d
def num(o,k):return int(val(o,k,'0'))
def ref(o,k):return objs.get(guid(val(o,k)),{})
def resolve(v):
 g=guid(v);return objs[g]['id'] if g in objs else meta.get(g,'FEHLENDE GUID '+g if g else '—')
def link(o,k):return resolve(val(o,k))
def en(s,k,opts):
 try:return opts.split()[int(atom(s,k,'0'))]
 except:return atom(s,k) or '—'
def expr(o):
 s=o['s'];m=en(s,'Main_Object','Player Figure Field Spell')
 if m not in ['Player','Figure']:return m+' · Controller-Unterstützung prüfen'
 w=en(s,m+'_Variant','Self Opponent Any' if m=='Player' else 'Heart_Self Spade_Self Club_Self Heart_Opp Spade_Opp Club_Opp');tr=atom(s,m+'_Is_Trigger_Condition')=='1';k=m+('_Trigger' if tr else '_Stat')
 labels=({'Figure':'Takes_Damage Takes_Healing Takes_Loading Takes_Unloading Gets_Killed Being_Summoned Attacks Defends Makes_SpecialMove','Player':'Takes_Damage Takes_Healing Takes_Loading Takes_Unloading GetsN_Cards GetsPokercard Plays_DeckSpell'} if tr else {'Figure':'HP Load ATK DEF Target Cost Level Is_Defending Is_Active','Player':'HP Load nFigures_Active nCards_In_Hand has_Active_Fieldcard gets_Turn'})[m]
 label=en(s,k,labels);prefix=m+('_Trigger' if tr else '');cmp=en(s,prefix+('_Condition_Int' if m=='Figure' else '_Condition'),'> = <')
 v=atom(s,prefix+('_Value_Int' if m=='Figure' else '_Integer_Value'),'0')
 if label in 'Is_Defending Is_Active Gets_Killed Being_Summoned Attacks Defends Makes_SpecialMove has_Active_Fieldcard gets_Turn'.split():cmp='=';v=atom(s,'Figure_Value_Bool' if m=='Figure' else 'Player_Bool_Value')
 if label in ['Level','Target']:cmp='=';v=atom(s,'Figure_Value_String')
 return f'{w}.{label} {cmp} {v}'
def block(o):
 if not o:return 'Kein Block zugewiesen'
 parts=re.split(r'^  - InGroupOperator: ',o['s'],flags=re.M)[1:];r=[]
 for p in parts:r.append('('+(' AND ' if p[0]=='0' else ' OR ').join(expr(objs[g]) for g in re.findall(r'guid: (\w+)',p) if g in objs and objs[g]['t']=='ConditionItem')+')')
 codes=atom(o['s'],'GroupConnectors');return ''.join(((' OR ' if codes[(i-1)*8:(i-1)*8+2]=='01' else ' AND ') if i else '')+x for i,x in enumerate(r)) or 'Keine Gruppe'
def steps(o):
 E=[];A=[];R=[]
 for i,s in enumerate(re.split(r'^  - ',o['s'].split('\n  Stats:',1)[-1],flags=re.M)[1:],1):
  ops=[];side=en(s,'SPECIALMOVE_TARGET_PLAYER','None Self Opponent');sign=en(s,'SPECIALMOVE_TARGET_SIGN','None Heart Spade Club Diamond')
  for k in ['POKERCARDS_DRAWING','DECKCARDS_DRAWING']:
   if atom(s,'SPECIALMOVE_'+k,'0')!='0':ops.append(k+' '+atom(s,'SPECIALMOVE_'+k))
  for k,opts in [('INTEGER','None Figure_HP Player_HP Figure_Mana Player_Mana ATK DEF ActionCost'),('BOOL','None Defending Kill'),('STRING','None Target_Sign')]:
   a=en(s,'SPECIALMOVE_CHANGE_STATS_'+k,opts)
   if a!='None':ops.append(a+' '+atom(s,'SPECIALMOVE_CHANGE_STATS_'+k+'_CHANGE'))
  a=en(s,'destroyEnemyCards','None Artifacts Traps ArtifactsAndTraps')
  if a!='None':ops.append('Destroy '+a+' ×'+atom(s,'destroyCount','1'))
  a=en(s,'graveyardAction','None ReturnToHand ReviveFigure')
  if a!='None':ops.append(a+' '+en(s,'graveyardRecipient','Self Opponent'))
  E.append(f'{i}. '+(side+'.'+sign+' '+', '.join(ops) if ops else 'Präsentation')+' · '+atom(s,'TIME_GAP_TO_NEXT','0')+' s');al=[]
  for a in re.split(r'^    - ',s.split('    SpecialAnimations:',1)[-1],flags=re.M)[1:]:
   al.append(en(a,'SPECIALMOVE_ANIMATION_FIGURE_ANIMATION','None CustomTransform BackToDefault Attack Hover Stomp Shake')+' · FX '+resolve(atom(a,'SPECIALMOVE_ANIMATION'))+' · Ton '+resolve(atom(a,'SPECIALMOVE_SOUNDPROFILE')))
  if al:A.append(str(i)+'. '+' / '.join(al))
  R.append([o['id'],i,atom(s,'description') or '—',E[-1],'\n'.join(al) or 'Keine Schrittanimation',*[resolve(atom(s,k)) for k in ['selectionSound','onSelectionOpen','afterSelectionOK']]])
 return '\n'.join(E) or 'Keine Schritte','\n'.join(A) or 'Keine Schrittanimation',R
S={}
def sheet(n,sub,h,r):
 r=list(r);h=h.split('|') if isinstance(h,str) else h
 assert all(len(a)==len(h) for a in r),(n,len(h),[(len(a),a[:2]) for a in r if len(a)!=len(h)][:4])
 S[n]={'sub':sub,'h':h,'r':r}
scene=rd('Assets/Scenes/SampleScene.unity')
docs={m[1]:m[2] for m in re.finditer(r'^--- !u!\d+ &(-?\d+)([^\n]*\n[\s\S]*?)(?=^--- !u!|\Z)',scene,re.M)}
def fid(s,k):return (re.search(k+r': \{fileID: (-?\d+)',s) or [None,'0'])[1]
def scene_card(go):
 s=docs.get(go,'');ins=docs.get(fid(s,'m_PrefabInstance'),'')
 m=re.search(r'propertyPath: card\s*\n\s*value:.*\n\s*objectReference: \{fileID: \d+, guid: (\w+)',ins)
 if m:return m[1]
 for c in re.findall(r'component: \{fileID: (\d+)',s):
  g=guid(atom(docs.get(c,''),'card'))
  if g:return g
 p=meta.get(guid(atom(ins,'m_SourcePrefab')),'')
 return guid(atom(rd(p),'card')) if p and Path(p).is_file() else ''
deck=[]
for s in docs.values():
 if '  startupDeckSource:' not in s:continue
 own=atom(docs[fid(s,'m_GameObject')],'m_Name')
 for j,k in enumerate(['deckCards','backDeck_1','backDeck_2','backDeck_3']):
  m=re.search(r'^  '+k+r':.*\n((?:  - \{fileID: \d+\}\n)*)',s,re.M)
  for g,c in Counter(scene_card(x) for x in re.findall(r'fileID: (\d+)',m[1] if m else '')).items():deck.append([own,k,'Ja' if int(atom(s,'startupDeckSource'))==j else 'Nein',objs.get(g,{}).get('id','Referenz offen'),c])
moves={o['id']:steps(o) for o in by('SpecialMove')}
fig=[];cards=[];sm=[];fields=[];pool=[];chars=[]
for o in by('Figure'):
 aa=ref(o,'SPECIAL_A');reg=bool(re.fullmatch(r'F\d{4}',val(o,'FIGURE_ID')))
 row=[o['id'],val(o,'FIGURE_ID'),val(o,'FIGURE_NAME'),'Regulär' if reg else 'Basis' if 'Player' in o['p'] else 'Dummy',val(o,'FIGURE_TYPE'),val(o,'FIGURE_LEVEL'),*[num(o,'FIGURE_'+x) for x in ['HEALTH','ATK','DEF','COST','LOAD','COST_SPC','COST_CAST']],num(aa,'SPECIALMOVE_LOAD_COST') if aa else '—',', '.join(str(num(c,'PlayerLoadCost')) for c in by('DeckCard') if link(c,'Figure_SO_Data')==o['id']) or '—',*[link(o,k) for k in ['SPECIAL_A','SPECIAL_B','Figure_FieldEffect','FIGURE_PREFAB','FigurePortraitSprite']],o['p']]
 fig.append(row)
 if reg:chars.append(row)
for o in by('FieldCard'):
 fields.append([o['id'],val(o,'Name',val(o,'m_Name')),val(o,'ID'),num(o,'used_as_trap'),val(o,'connection_to_figure_ID'),num(o,'Cost'),val(o,'Description'),block(ref(o,'ConditionBlock')),link(o,'ConditionBlock'),num(o,'Response_Type'),*[link(o,k) for k in ['Action','StatChange','ReverseStatChange','artwork','cristal_prefab']],num(o,'cristals_load_particle_index'),num(o,'cristals_circle_particle_index'),o['p']])
for o in by('DeckCard'):
 n=num(o,'CardType');p=ref(o,['Figure_SO_Data','SpecialMoveData','FieldCardData'][n]);pid=p.get('id','—');typ=['Figure','Spell','Trap' if num(p,'used_as_trap') else 'Artifact'][n];group='Testkarte' if '/DummyStuff/' in o['p'] else ('Platzhalter' if n==2 and not any(ref(p,k) for k in ['Action','StatChange','ConditionBlock']) else 'Regulär');cl=val(p,'FIGURE_TYPE','Ungebunden') if n==0 else 'Ungebunden';name=val(o,'DisplayNameOverride',val(p,'FIGURE_NAME',val(o,'m_Name')))
 eff=moves.get(pid,('—',))[0] if n==1 else (block(ref(p,'ConditionBlock'))+' → '+', '.join(link(p,k) for k in ['Action','StatChange','ReverseStatChange']) if n==2 else 'Special A '+link(p,'SPECIAL_A')+' / Summon B '+link(p,'SPECIAL_B')+' / Passiv '+link(p,'Figure_FieldEffect'))
 cc=num(o,'PlayerLoadCost');cards.append([o['id'],name,typ,group,cl,val(o,'CardVariant'),cc,val(o,'Description'),pid,eff,link(o,'MakeSenseEvaluation_Block_Card'),block(ref(o,'MakeSenseEvaluation_Block_Card')),link(o,'ArtworkSprite'),link(o,'FigurePrefab'),sum(d[4] for d in deck if d[2]=='Ja' and d[3]==o['id']),o['p']])
 if group=='Regulär':pool.append([o['id'],name,typ,cl,cc])
for o in by('SpecialMove'):
 e,a,_=moves[o['id']];sm.append([o['id'],'Ist',val(o,'SPECIALMOVE_TITLE',val(o,'m_Name')),val(o,'SPECIALMOVE_ID'),num(o,'SPECIALMOVE_LOAD_COST'),val(o,'SPECIALMOVE_DESCRIPTION'),e,a,link(o,'SPECIALMOVE_SOUND'),block(ref(o,'MakeSenseEvaluation_Block')),o['p']])
sheet('Existing Characters','Ist · Kosten in Figuren-Mana, Cast in Spieler-Mana. Basis und Dummies zählen getrennt.','Schlüssel|Spiel-ID|Figur|Bestand|Klasse|Stufe|HP|ATK|DEF|Aktion|Startmana Asset|Special Anzeige|Cast Metadatum|Special effektiv|DeckCard Preis(e)|Special A|Summon B|Passiv|Modellreferenz|Porträt|Assetpfad',fig)
sheet('Existing Cards','Ist · Bot-Kriterien bewerten Spielzüge. Effekt und Originaltext stehen zum direkten Vergleich nebeneinander.','Schlüssel|Karte|Typ|Bestand|Klasse|Variante|Spieler-Mana|Originaltext|Payload|Effekt oder Verweis|Bot-Block|Bot-Kriterium|Artwork|Prefab-Fallback|Startdeck-Kopien gesamt|Assetpfad',cards)
sheet('Field Effects','Ist · Action, StatChange und Reverse verweisen auf Special Moves.','Schlüssel|Name|Spiel-ID|Falle|Figurenbindung|Kostenmetadatum|Originaltext|Bedingung|Block|Response-Typ|Action|StatChange|Reverse|Artwork|Kristall|Lade-FX Index|Ring-FX Index|Assetpfad',fields)
sheet('Move Steps','Ist · Reihenfolge gemäß serialisiertem Array. Detailwerte und Transformparameter stehen im Quellasset.','Move-ID|Schritt|Originalbeschreibung|Ziel und Operation|Animation und Medien|Selection Audio|On Open|After OK',[r for m in moves.values() for r in m[2]])
sheet('Conditions','Ist · Konfigurierte Kriterien. Unvollständig unterstützte Trigger benötigen einen Laufzeittest.','Schlüssel|Typ|Name|Ausdruck|Pure Stat|Item-IDs|Pfad',[[o['id'],o['t'],val(o,'m_Name'),block(o) if o['t']=='ConditionBlock' else expr(o),val(o,'Is_pure_stat_validaton'),', '.join(objs[g]['id'] for g in re.findall(r'guid: (\w+)',o['s']) if g in objs and objs[g]['t']=='ConditionItem') or '—',o['p']] for t in ['ConditionBlock','ConditionItem'] for o in by(t)])
sheet('Demo Decks','Ist · SampleScene → Deckliste → GameObject → DeckCardDisplay.card. Aktiv gemäß startupDeckSource.','Deckobjekt|Liste|Beim Start aktiv|Karten-ID|Kopien',deck)
if __name__=='__main__':print(Counter(o['t'] for o in objs.values()),Counter(x[2] for x in pool),[(k,sum(d[4] for d in deck if (d[0],d[1])==k)) for k in sorted(set((d[0],d[1]) for d in deck))],[x for x in deck if x[3]=='Referenz offen'],[(k,sorted(set(x[4] for x in pool if x[2]==k))) for k in ['Figure','Spell','Artifact','Trap']])


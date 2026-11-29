from polish import *
# Exact serialized fields remain inspectable even when an old Unity asset still carries retired field names.
def scalarfields(o):
 return '\n'.join(f'{k} = {v}' for k,v in o['d'].items() if k not in ('m_Name','m_EditorClassIdentifier','m_ObjectHideFlags','m_CorrespondingSourceObject','m_PrefabInstance','m_PrefabAsset','m_GameObject','m_Enabled','m_EditorHideFlags','m_Script') and v and not v.startswith('{') and not k.startswith('m_'))
for r in S['Conditions']['r']:
 o=sourceobjs[r[0]]
 if o['t']=='ConditionItem' and atom(o['s'],'Main_Object')=='0' and atom(o['s'],'Player_Is_Trigger_Condition')=='1' and atom(o['s'],'Player_Trigger') in ['5','6']:
  old=r[3];r[3]=old.split(' ')[0]+' = '+atom(o['s'],'Player_Bool_Value')
  for sn,cols in [('Conditions',[3]),('Field Effects',[7]),('Existing Cards',[9,11]),('Special Moves',[9])]:
   for rr in S[sn]['r']:
    for col in cols:
     if isinstance(rr[col],str):rr[col]=rr[col].replace(old,r[3])
for r in req:
 if r[3]=='Ist' and r[2] in ['Artifact','Trap']:
  owner=sourceobjs[r[0]];fo=ref(owner,'FieldCardData')
  r[5]=link(fo,'cristal_prefab');r[6]='Kristall-Partikelindizes '+str(num(fo,'cristals_load_particle_index'))+' / '+str(num(fo,'cristals_circle_particle_index'))+'. '+('Briarwatch: Modellkind Pos X −0,05, Pos Y 0,75, Rotation X 90°.' if r[1]=='Briarwatch Reliquary' else 'Platzierung und Spiegel am Feldslot prüfen.')
  r[8]+=' '+('Individueller Kristall nicht zugewiesen; Fallback in Szene prüfen.' if r[5]=='—' else 'Explizites Kristall-Prefab verknüpft.')
# Non-generic estimated costs use stable IDs to resolve the current production profile and its hourly drivers.
for n in list(ident)[1:]:
 for row,r in enumerate(S[n]['r'],5):
  pr=f'INDEX(Production[Profil],MATCH(A{row},Production[Inhalt-ID],0))';r[-1]['f']=f'SUMIF(Recipes[Profil],{pr},Recipes[Fähigkeit])+SUMIF(Recipes[Profil],{pr},Recipes[Karteneffekt])'
for i in range(4):
 dr=dash[16+i];er=17+i
 dr[1]['f']=f'SUMIFS(Balance[Ist],Balance[Auswertung],"Kartentyp",Balance[Gruppe],A{er})'
 dr[2]['f']=f'SUMIFS(Balance[Entwurf],Balance[Auswertung],"Kartentyp",Balance[Gruppe],A{er})'
 dr[5]['f']=f'SUMIFS(Balance[Gesamt],Balance[Auswertung],"Klasse",Balance[Gruppe],E{er})'
S['Rules and Systems']['r'].append(['Medien und Referenzen','Asset Links enthält Medien- und Datenverweise. Ein zugewiesener Effekt kann im einzelnen Animationsschritt deaktiviert sein. Raw Asset Fields enthält die serialisierten Einstellungen einschließlich useParticle, useSound und der Transformwerte.','Unity .asset und .meta; SpecialMoveStats; SpecialMoveAnimations','Dateipfad und belegte Zuordnung sind kein optischer Qualitätsnachweis.'])
raw=[]
for o in sorted(objs.values(),key=lambda o:(o['t'],o['p'])):
 s=o['s'].split('  m_EditorClassIdentifier:',1)[-1].split('\n',1)[-1] if '  m_EditorClassIdentifier:' in o['s'] else o['s']
 # Lossless field lines in small groups that stay readable in Excel.
 ls=s.splitlines();chunks=[ls[i:i+20] for i in range(0,len(ls),20)]
 for j,chunk in enumerate(chunks,1):raw.append([o['id'],o['t'],val(o,'m_Name'),j,'\n'.join(chunk),o['p']])
sheet('Raw Asset Fields','Serialisierte Nutzfelder aller sieben Gameplay-SO-Typen. Fortsetzung nach Teilnummer. Enthält auch alte Feldnamen, nicht zugewiesene Slots, Animationstiming, Quellen-GUIDs und Sound-Layer.','Schlüssel|Typ|Assetname|Teil|Unity-Felder im Original|Assetpfad',raw)
order.insert(-1,'Raw Asset Fields')
S['Guide']['r'].append(['Detailprüfung','Raw Asset Fields bewahrt die serialisierten Felder der 297 Gameplay-Datenassets (Anzahl siehe Assettypen) einschließlich unzugewiesener Felder. Bei Abweichungen zwischen Kurztext und Daten ist der konkrete Runner-Pfad zu prüfen.'.replace('297 Gameplay-Datenassets',str(len(objs))+' Gameplay-Datenassets')])
S['Guide']['r'].append(['Referenzen','Wenn eine Klasse oder Medienreferenz in älteren Dummy-Daten fehlt, bleiben Originalwerte und alte Feldnamen in Raw Asset Fields sichtbar. Nullreferenz, nicht im Projekt aufgelöste GUID und verfügbare Datei sind getrennte Befunde.'])
S['Guide']['r'].append(['Aktualisierung','Neu erfasste Definitionen in Pool Index registrieren; dessen Kategorie und offensive/defensive Markierungen redaktionell prüfen. Die Ist-Erfassung ist ein datierter Snapshot, keine Live-Verbindung zum Unity-Editor.'])
dump('model.json',dict(sheets=S,order=order,tables=tables,dash=dash));print(len(raw),'raw data rows;',len(order),'sheets')


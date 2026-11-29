import json
from pathlib import Path
from collections import Counter
m=json.loads((Path(__file__).parent/'model.json').read_text('utf8'));s={k:v['r'] for k,v in m['sheets'].items()}
chars={r[1] for r in s['Existing Characters'] if r[3]=='Regulär'}|{r[0] for r in s['New Characters']};variants=[id for r in s['Character Variants'] for id in r[1:4]]
assert len(chars)==102 and len(variants)==102 and set(variants)==chars
moves={r[0] for r in s['Special Moves']};assert all(r[13] in moves for r in s['New Characters'])
decks=s['Encounter Decks'];swaps=s['Master Deck Swaps']
for enc in s['Campaign Progression']:
 d={r[2]:r[5] for r in decks if r[0]==enc[0]};assert sum(d.values())==24 and max(d.values())<=2
 for r in swaps:
  if r[0]==enc[0]:d[r[2]]-=r[6];d[r[4]]=d.get(r[4],0)+r[6]
 assert sum(d.values())==24 and min(d.values())>=0 and max(d.values())<=2
ids={r[0] for r in s['Existing Cards']};assert all(r[3] in ids for r in s['Demo Decks']);assert all(r[2] in ids for r in decks)
ft={r[0] for r in s['Feature Gap Analysis']};assert ft=={r[1] for r in s['Release Checklist']}=={r[1] for r in s['Development Backlog']}
prod={r[0] for r in s['Content Production']};assert all(r[0] in prod for r in s['Asset Requirements'])
assert len(set((r[0],r[3]) for r in s['Raw Asset Fields']))==len(s['Raw Asset Fields']);assert len(set(r[0] for r in s['Raw Asset Fields']))==297
print('102 distinct family slots; 8 legal Standard and Master decks; 297 distinct raw assets;',len(ft),'linked feature, backlog, acceptance records; valid pool, tracker and asset references')


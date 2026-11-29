import json,math,sys,zipfile
from pathlib import Path
from openpyxl import load_workbook
from collections import Counter
from PIL import Image,ImageDraw
D=Path(__file__).parent
m=json.loads((D/'model.json').read_text('utf8'));f=Path(sys.argv[1]) if len(sys.argv)>1 else D/'draft.xlsx'
with zipfile.ZipFile(f) as z:assert z.testzip() is None
w=load_workbook(f,data_only=True);fw=load_workbook(f,data_only=False)
assert w.sheetnames==m['order']
errors=[];n=0
for s in w:
 if s.title=='Dashboard':origin=1;rows=m['dash']; assert len(s._charts)==2
 else:
  spec=m['sheets'][s.title];origin=5;rows=spec['r'];assert len(s.tables)==1 and s.freeze_panes=='A5',s.title
  assert [s.cell(4,j).value for j in range(1,len(spec['h'])+1)]==spec['h'],s.title
 for i,row in enumerate(rows,origin):
  for j,x in enumerate(row,1):
   if not isinstance(x,dict) or 'f' not in x:continue
   a=s.cell(i,j);b=fw[s.title].cell(i,j);expected=x['v'];v=a.value;n+=1
   if b.data_type!='f' or b.value!='='+x['f'] or not ((isinstance(v,(float,int)) and isinstance(expected,(float,int)) and math.isclose(v,expected,abs_tol=1e-6)) or v==expected):errors.append((s.title,a.coordinate,str(v)[:50],str(expected)[:50],b.value==('='+x['f'])))
 for a in s._cells.values():
  if a.data_type=='e':errors.append((s.title,a.coordinate,'error',a.value,False))
for name,amt in [('New Characters',80),('New Traps',25),('New Artifacts',36),('New Spells',200)]:
 assert len(m['sheets'][name]['r'])==amt
reg=m['sheets']['Pool Index']['r'];assert len(reg)==397 and len({r[0] for r in reg})==397
prod=m['sheets']['Content Production']['r'];assert len({r[0] for r in prod})==len(prod) and {r[0] for r in reg}.issubset({r[0] for r in prod})
for name in ['Development Backlog','Content Production','Feature Gap Analysis','Release Checklist']:
 assert len(w[name].data_validations.dataValidation)>0,name
 assert len(w[name].conditional_formatting)>0,name
root=D/'preview';imgs=[]
for name in m['order']:
 p=root/(''.join(c for c in name if c.isascii() and c.isalpha())+'.png')
 if not p.exists():continue
 im=Image.open(p).convert('RGB');im.thumbnail((290,100));imgs.append((name,im))
canvas=Image.new('RGB',(4*310,math.ceil(len(imgs)/4)*122),'#e2eae6');draw=ImageDraw.Draw(canvas)
for i,(name,im) in enumerate(imgs):x=i%4*310;y=i//4*122;draw.text((x+2,y+1),name,fill='black');canvas.paste(im,(x,y+17))
canvas.save(D/'contact.jpg')
print('Sheets',len(w.sheetnames),'checked formulas',n,'mismatches',len(errors),'examples',repr(errors[:12]),'size',f.stat().st_size,'charts',len(w['Dashboard']._charts),'production coverage',len(prod))
assert not errors


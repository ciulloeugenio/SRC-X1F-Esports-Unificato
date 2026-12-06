import pathlib,json,sys,hashlib,math
ROOT=pathlib.Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'SRC-X1F_Unificato/artifacts/render-tools'))
from shapely.geometry import Point,LineString,Polygon,box
from shapely import affinity
SOURCE=ROOT/'SRC-X1F_Unificato/hardware/PCB_scheda_grigia.json';OUT=SOURCE.parent/'audit_pcb_grigia';OUT.mkdir(exist_ok=True)
def parse():
 doc=json.loads(SOURCE.read_text(encoding='utf-8-sig'));pads=[];tracks=[];vias=[]
 def shape(s,ref=''):
  v=s.split('~')
  if v[0]=='LIB':
   parts=s.split('#@$');t=[x.split('~') for x in parts if x.startswith('TEXT~')];r=next((x[10] for x in t if x[1]=='P'),v[6]);
   for p in parts[1:]:shape(p,r)
  elif v[0]=='PAD':pads.append(dict(ref=ref,number=v[8],net=v[7],x=float(v[2]),y=float(v[3]),w=float(v[4]),h=float(v[5]),layer=v[6],kind=v[1],points=v[10],angle=float(v[11] or 0),id=v[12]))
  elif v[0]=='TRACK' and v[2] in ['1','2']:
   z=list(map(float,v[4].split()));tracks.append(dict(net=v[3],layer=v[2],width=float(v[1]),points=list(zip(z[::2],z[1::2])),id=v[5]))
  elif v[0]=='VIA':vias.append(dict(net=v[4],x=float(v[1]),y=float(v[2]),diameter=float(v[3]),id=v[6]))
 for s in doc['shape']:shape(s)
 return doc,pads,tracks,vias

def run():
 doc,pads,tracks,vias=parse();nodes=[]
 for p in pads:
  x,y,w,h=p['x'],p['y'],p['w'],p['h']
  if p['kind'] in ['RECT','POLYGON'] and p['points']:
   z=list(map(float,p['points'].split()));g=Polygon(list(zip(z[::2],z[1::2])))
  elif p['kind']=='ELLIPSE':g=affinity.scale(Point(x,y).buffer(1,quad_segs=24),w/2,h/2,origin=(x,y))
  elif p['kind']=='OVAL':
   if h>=w:g=LineString([(x,y-(h-w)/2),(x,y+(h-w)/2)]).buffer(w/2,quad_segs=24)
   else:g=LineString([(x-(w-h)/2,y),(x+(w-h)/2,y)]).buffer(h/2,quad_segs=24)
   g=affinity.rotate(g,p['angle'],origin=(x,y))
  else:g=box(x-w/2,y-h/2,x+w/2,y+h/2);g=affinity.rotate(g,p['angle'],origin=(x,y))
  nodes.append(dict(tag=f"{p['ref']}.{p['number']}",net=p['net'],layers={'1','2'} if p['layer']=='11' else {p['layer']},geom=g,kind='pad'))
 for t in tracks:nodes.append(dict(tag=t['id'],net=t['net'],layers={t['layer']},geom=LineString(t['points']).buffer(t['width']/2),kind='track'))
 for v in vias:nodes.append(dict(tag=v['id'],net=v['net'],layers={'1','2'},geom=Point(v['x'],v['y']).buffer(v['diameter']/2),kind='via'))
 parent=list(range(len(nodes)));adj=[[] for _ in nodes]
 def find(i):
  while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
  return i
 for i,a in enumerate(nodes):
  for j,b in enumerate(nodes[:i]):
   if a['layers']&b['layers'] and a['geom'].distance(b['geom'])<=0.001:
    parent[find(i)]=find(j);adj[i].append(j);adj[j].append(i)
 index={n['tag']:i for i,n in enumerate(nodes) if n['kind']=='pad'}
 checks=[('gas','GAS.2','CPU.20'),('frizione','CLUTCH.2','CPU.19'),('HX711 DT','LOADCELL_AMPLIFIER.9','CPU.8'),('HX711 SCK','LOADCELL_AMPLIFIER.8','CPU.7'),('gate Q1 D10','Q1.1','CPU.24'),('gate Q2 D10','Q2.1','CPU.24'),('cella E+','BRAKE.2','LOADCELL_AMPLIFIER.6'),('cella E-','BRAKE.3','LOADCELL_AMPLIFIER.5'),('cella A+','BRAKE.5','LOADCELL_AMPLIFIER.3'),('cella A-','BRAKE.4','LOADCELL_AMPLIFIER.4'),('motore ritorno','BRAKE.8','Q1.2'),('positivo motore','BRAKE.7','DC_12V.2'),('VCC sensore gas','GAS.3','CPU.16'),('VCC sensore frizione','CLUTCH.3','CPU.16'),('VCC modulo HX','LOADCELL_AMPLIFIER.7','CPU.16')]
 result=[]
 for label,a,b in checks:
  ia,ib=index[a],index[b];ok=find(ia)==find(ib);witness=[]
  if ok:
   from collections import deque
   q=deque([ia]);seen={ia:None}
   while q and ib not in seen:
    u=q.popleft()
    for v in adj[u]:
     if v not in seen:seen[v]=u;q.append(v)
   u=ib
   while u is not None:witness.append(nodes[u]['tag']);u=seen[u]
   witness.reverse()
  result.append(dict(function=label,start=a,end=b,continuousCopper=ok,path=witness));print(label,a,'->',b,'CONTINUITY',ok)
 conflicts=[];groups={}
 for i,n in enumerate(nodes):
  if n['net']:groups.setdefault(find(i),set()).add(n['net'].casefold())
 for k,names in groups.items():
  if len(names)>1:conflicts.append(sorted(names))
 data={'source':str(SOURCE),'sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'padCount':len(pads),'trackCount':len(tracks),'viaCount':len(vias),'pads':pads,'checks':result,'netNameConflictsInTraces':conflicts,'limits':'Copper continuity from tracks/pads/via; copper pours and clearances/DRC not checked. Geometry tolerance 0.001 EasyEDA units.'}
 (OUT/'continuity.json').write_text(json.dumps(data,indent=2),encoding='utf-8');print('CONFLICTS',conflicts)
 if not all(x['continuousCopper'] for x in result):raise SystemExit('One or more expected copper paths are missing')
 return data
if __name__=='__main__':run()

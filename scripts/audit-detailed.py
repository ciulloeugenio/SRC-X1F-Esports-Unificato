from __future__ import annotations
import json, pathlib, collections, hashlib, re
ROOT=pathlib.Path(__file__).resolve().parents[2]
OUT=ROOT/'SRC-X1F_Unificato'/'hardware'/'audit_dettagliato'
FILES=[('grigia','SCH_Pedaliera_SchedaGrigia2026-10-26.json'),('nano_leonardo','SCH_SRC_Pedaliera_con_Software_Nano+Leonardo_2026-10-26.json'),('dual_leonardo','SCH_SRC_Pedaliera_con_Software_Dual_Leonardo_2026-10-26.json')]
def coord(s): return tuple(round(float(v),5) for v in s.split('~')[:2])
def on_segment(p,a,b):
 return min(a[0],b[0])-1e-5<=p[0]<=max(a[0],b[0])+1e-5 and min(a[1],b[1])-1e-5<=p[1]<=max(a[1],b[1])+1e-5 and abs((b[0]-a[0])*(p[1]-a[1])-(b[1]-a[1])*(p[0]-a[0]))<1e-5
class Circuit:
 def __init__(self,shapes):
  self.pins=[];self.labels=[];self.wires=[];self.junctions=[];self.components=[];self.no_connect=[]
  for shape in shapes:
   v=shape.split('~');kind=v[0]
   if kind=='W':
    z=list(map(float,v[1].split()));pts=list(zip(z[::2],z[1::2]));self.wires.extend(zip(pts,pts[1:]))
   elif kind=='J':self.junctions.append((float(v[1]),float(v[2])))
   elif kind=='O':self.no_connect.append((float(v[1]),float(v[2])))
   elif kind=='N':self.labels.append({'xy':(float(v[1]),float(v[2])),'name':v[5]})
   elif kind=='F':
    g=shape.split('^^');self.labels.append({'xy':coord(g[1]),'name':g[2].split('~')[0]})
   elif kind=='LIB':
    parts=shape.split('#@$');texts=[p.split('~') for p in parts[1:] if p.startswith('T~')]
    ref=next((t[12] for t in texts if t[1]=='P'),'');value=next((t[12] for t in texts if t[1]=='N'),'')
    if not ref or ref=='A':continue
    comp={'ref':ref,'value':value,'id':v[6],'xy':(float(v[1]),float(v[2]))};self.components.append(comp)
    for p in parts[1:]:
     if not p.startswith('P~'):continue
     g=p.split('^^');conf=g[0].split('~');self.pins.append({'ref':ref,'value':value,'number':g[4].split('~')[4],'name':g[3].split('~')[4],'xy':coord(g[1]),'id':conf[7]})
  pts=set([p for w in self.wires for p in w]+self.junctions+[p['xy'] for p in self.pins+self.labels]);self.parent={p:p for p in pts}
  for a,b in self.wires:
   for p in pts:
    if on_segment(p,a,b):self.union(a,p)
  # EasyEDA net names are case insensitive. Spaces and punctuation are retained.
  named={}
  for label in self.labels:
   key=label['name'].casefold()
   if key in named:self.union(label['xy'],named[key])
   else:named[key]=label['xy']
  grouped=collections.defaultdict(lambda:{'labels':set(),'pins':[],'points':[]})
  for p in pts:grouped[self.find(p)]['points'].append(p)
  for l in self.labels:grouped[self.find(l['xy'])]['labels'].add(l['name'])
  for p in self.pins:grouped[self.find(p['xy'])]['pins'].append(p)
  self.nets=[]
  for i,(key,n) in enumerate(sorted(grouped.items())):
   n['id']=i;n['labels']=sorted(n['labels']);n['points']=sorted(n['points']);self.nets.append(n)
   for p in n['pins']:p['net']=i
 def find(self,p):
  while self.parent[p]!=p:self.parent[p]=self.parent[self.parent[p]];p=self.parent[p]
  return p
 def union(self,a,b):self.parent[self.find(a)]=self.find(b)
 def net(self,ref,number):
  p=next(p for p in self.pins if p['ref']==ref and p['number']==str(number));return self.nets[p['net']]
 def text(self,ref,number):
  n=self.net(ref,number);return ','.join(n['labels']) or ' / '.join(f"{p['ref']}.{p['number']}({p['name']})" for p in n['pins'] if p['ref']!=ref)
def run():
 OUT.mkdir(parents=True,exist_ok=True);result={}
 for slug,name in FILES:
  p=ROOT/name;raw=p.read_bytes();d=json.loads(raw.decode('utf-8-sig'));c=Circuit(d['schematics'][0]['dataStr']['shape']);result[slug]=c
  data={'source':name,'sha256':hashlib.sha256(raw).hexdigest(),'junctions':len(c.junctions),'components':c.components,'pins':c.pins,'nets':c.nets}
  (OUT/(slug+'.json')).write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf-8')
  lines=[f'# {name}','',f'SHA256: {data["sha256"]}', '', '| Componente | Numero fisico | Nome nel simbolo | Reti | Altri pin sulla stessa rete |','|---|---|---|---|---|']
  for pin in c.pins:
   n=c.nets[pin['net']];others=[f"{x['ref']}.{x['number']} ({x['name']})" for x in n['pins'] if x['id']!=pin['id']]
   lines.append(f"| {pin['ref']} ({pin['value']}) | {pin['number']} | {pin['name']} | {', '.join(n['labels'])} | {'; '.join(others)} |")
  (OUT/(slug+'.md')).write_text('\n'.join(lines),encoding='utf-8')
  print('\nPCB',slug,len(c.components),'components',len(c.pins),'pins',len(c.junctions),'junctions')
  for ref in ['BRAKE1','GAS1','CLUTCH1','JP1','JP4','J1I','J2H','J1SA','USB_32U4','USB_328P','USB_HID','USB_MOTOR']:
   for pin in c.pins:
    if pin['ref']==ref:
     n=c.nets[pin['net']];print(ref,pin['number'],repr(pin['name']),'->',','.join(n['labels']) or c.text(ref,pin['number']))
 return result
if __name__=='__main__':run()

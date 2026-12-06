import pathlib,json,re,collections
root=pathlib.Path('.').resolve(); out=[]
for p in [root/n for n in ('SCH_Pedaliera_SchedaGrigia2026-10-26.json','SCH_SRC_Pedaliera_con_Software_Nano+Leonardo_2026-10-26.json','SCH_SRC_Pedaliera_con_Software_Dual_Leonardo_2026-10-26.json')]:
 d=json.loads(p.read_text(encoding='utf-8-sig'));out.append('\n'+p.name)
 for sheet in d['schematics']:
  shapes=sheet['dataStr']['shape']; wires=[];labels=[];pins=[];junctions=[]
  for sh in shapes:
   a=sh.split('~')
   if a[0]=='J':junctions.append((float(a[1]),float(a[2])))
   if a[0]=='W':
    coords=list(map(float,a[1].split()));wires += list(zip(list(zip(coords[::2],coords[1::2])),list(zip(coords[2::2],coords[3::2]))))
   if a[0]=='N': labels.append(((float(a[1]),float(a[2])),a[5]))
   if a[0]=='F':
    b=sh.split('^^');c=b[1].split('~');labels.append(((float(c[0]),float(c[1])),b[2].split('~')[0]))
   if a[0]=='LIB':
    parts=sh.split('#@$');texts=[v.split('~')[12] for v in parts[1:] if v.startswith('T~') and len(v.split('~'))>12]; name=' / '.join(texts[:2])
    for part in parts[1:]:
     if part.startswith('P~'):
      b=part.split('^^');c=b[0].split('~');pins.append(((float(c[4]),float(c[5])),name,b[3].split('~')[4]))
  points=set([p for w in wires for p in w]+[x[0] for x in pins+labels]+junctions); parent={p:p for p in points}
  def find(p):
   while parent[p]!=p:parent[p]=parent[parent[p]];p=parent[p]
   return p
  def union(a,b):parent[find(a)]=find(b)
  for a,b in wires:
   for pnt in points:
    if min(a[0],b[0])<=pnt[0]<=max(a[0],b[0]) and min(a[1],b[1])<=pnt[1]<=max(a[1],b[1]) and abs((b[0]-a[0])*(pnt[1]-a[1])-(b[1]-a[1])*(pnt[0]-a[0]))<.01:union(a,pnt)
  byname={}
  for pt,name in labels:
   if name.casefold() in byname:union(pt,byname[name.casefold()])
   byname[name.casefold()]=pt
  for pt,comp,pin in pins:
   if True:
    nets=sorted(set(n for pp,n in labels if find(pp)==find(pt)))
    others=[f'{c}:{pn}' for pp,c,pn in pins if (c,pn)!=(comp,pin) and find(pp)==find(pt)]
    out.append(f'{comp} [{pin}] => {", ".join(nets)} | {"; ".join(others)}')
(root/'SRC-X1F_Unificato/hardware/net-audit-complete.txt').write_text('\n'.join(out),encoding='utf-8');print('Schematic connectivity report written.')

import pathlib,json,sys,math,re,hashlib,collections
ROOT=pathlib.Path(__file__).resolve().parents[2];R=ROOT/'SRC-X1F_Unificato';sys.path.insert(0,str(R/'artifacts/render-tools'))
from shapely.geometry import Point,LineString,Polygon,box
from shapely import affinity,make_valid,STRtree,union_all
OUT=R/'hardware/revisione_3_pcb'
FILES=[('grigia','PCB_scheda_grigia.json'),('nano','PCB_Nano+Leonardo.json'),('dual','PCB_Leonardo+Leonardo.json')]
def pad_geom(p):
 x,y,w,h=p['x'],p['y'],p['w'],p['h']
 if p['kind'] in ['RECT','POLYGON'] and p['points']:
  z=list(map(float,p['points'].split()));return make_valid(Polygon(list(zip(z[::2],z[1::2]))))
 if p['kind']=='ELLIPSE':return affinity.rotate(affinity.scale(Point(x,y).buffer(1,quad_segs=32),w/2,h/2,origin=(x,y)),p['angle'],origin=(x,y))
 if p['kind']=='OVAL':
  g=LineString([(x,y-(h-w)/2),(x,y+(h-w)/2)]).buffer(w/2,quad_segs=32) if h>=w else LineString([(x-(w-h)/2,y),(x+(w-h)/2,y)]).buffer(h/2,quad_segs=32)
  return affinity.rotate(g,p['angle'],origin=(x,y))
 return affinity.rotate(box(x-w/2,y-h/2,x+w/2,y+h/2),p['angle'],origin=(x,y))
def rings_geom(s):
 result=None
 for z in re.findall(r'M(.*?)Z',s,re.I|re.S):
  nums=[float(v) for v in re.findall(r'[-+]?(?:\d*\.\d+|\d+)(?:[eE][-+]?\d+)?',z)]
  if len(nums)<6:continue
  g=make_valid(Polygon(list(zip(nums[::2],nums[1::2]))))
  result=g if result is None else result.symmetric_difference(g)
 return result

def analyze(slug,name):
 data=json.loads((OUT/(slug+'-inventory.json')).read_text(encoding='utf-8'));doc=json.loads((pathlib.Path('C:/Users/ciull/Downloads')/name).read_text(encoding='utf-8-sig'));nodes=[]
 for i,p in enumerate(data['pads']):nodes.append({'tag':p['ref']+'.'+p['number'],'net':p['net'],'kind':'pad','layers':{'1','2'} if p['layer']=='11' else {p['layer']},'geom':pad_geom(p),'id':p['id']})
 for t in data['tracks']:nodes.append({'tag':t['id'],'net':t['net'],'kind':'track','layers':{t['layer']},'geom':LineString(t['points']).buffer(t['width']/2,quad_segs=32),'id':t['id']})
 for v in data['vias']:nodes.append({'tag':v['id'],'net':v['net'],'kind':'via','layers':{'1','2'},'geom':Point(v['x'],v['y']).buffer(v['diameter']/2,quad_segs=32),'id':v['id']})
 for s in doc['shape']:
  if not s.startswith('COPPERAREA~'):continue
  a=s.split('~');cache=json.loads(a[10]);polys=[]
  for group in cache:
   for path in group:
    g=rings_geom(path)
    if g is not None and not g.is_empty:polys.append(g)
  if polys:nodes.append({'tag':'POUR-'+a[2]+'-'+a[7],'net':a[3],'kind':'pour','layers':{a[2]},'geom':union_all(polys),'id':a[7]})
 rules=doc.get('DRCRULE',{});clearance_by_net={}
 for rule in rules.values():
  if isinstance(rule,dict):
   for net in rule.get('nets',[]):clearance_by_net[net.casefold()]=float(rule.get('clearance',.5984))
 default_clearance=float(rules.get('Default',{}).get('clearance',.5984));max_clearance=max([default_clearance]+list(clearance_by_net.values()))
 geoms=[n['geom'] for n in nodes];tree=STRtree(geoms);parent=list(range(len(nodes)));adj=[[] for _ in nodes];close=[];short_contacts=[]
 def find(i):
  while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
  return i
 for i,a in enumerate(nodes):
  for j0 in tree.query(a['geom'].buffer(max_clearance)):
   j=int(j0)
   if j>=i:continue
   b=nodes[j]
   if not a['layers']&b['layers']:continue
   distance=a['geom'].distance(b['geom'])
   if distance<=.001:
    parent[find(i)]=find(j);adj[i].append(j);adj[j].append(i)
    if a['net'] and b['net'] and a['net'].casefold()!=b['net'].casefold():short_contacts.append({'a':a['tag'],'netA':a['net'],'b':b['tag'],'netB':b['net'],'distanceUnits':distance,'types':[a['kind'],b['kind']]})
   if a['net'] and b['net'] and a['net'].casefold()!=b['net'].casefold() and distance<max(clearance_by_net.get(a['net'].casefold(),default_clearance),clearance_by_net.get(b['net'].casefold(),default_clearance))-.02:
    close.append({'a':a['tag'],'netA':a['net'],'b':b['tag'],'netB':b['net'],'gapMM':round(distance*.254,5),'types':[a['kind'],b['kind']]})
 components=collections.defaultdict(lambda:{'nets':set(),'tags':[],'pads':[]})
 for i,n in enumerate(nodes):
  g=components[find(i)];g['nets'].add(n['net']) if n['net'] else None;g['tags'].append(n['tag']);g['pads'].append(n['tag']) if n['kind']=='pad' else None
 physical=[]
 for g in components.values():g['nets']=sorted(g['nets']);physical.append(g)
 conflicts=[g for g in physical if len({n.casefold() for n in g['nets']})>1]
 split=[]
 bynet=collections.defaultdict(list)
 for p in physical:
  for n in p['nets']:bynet[n.casefold()].append(p)
 for net,parts in bynet.items():
  padparts=[p for p in parts if any(q['net'].casefold()==net and q['kind']=='pad' and q['tag'] in p['tags'] for q in nodes)]
  if len(padparts)>1:split.append({'net':net,'groups': [{'pads':p['pads'],'nets':p['nets']} for p in padparts]})
 # Save actual route witnesses for critical connections without assuming same net means connected.
 lookup=collections.defaultdict(list)
 for i,n in enumerate(nodes):
  if n['kind']=='pad':lookup[n['tag']].append(i)
 checks=[]
 def check(label,a,b,expected=True):
  if a not in lookup or b not in lookup:return
  ia,ib=lookup[a][0],lookup[b][0];connected=find(ia)==find(ib);checks.append({'function':label,'a':a,'b':b,'connected':connected,'expected':expected,'passes':connected==expected})
 if slug=='grigia':
  for label,a,b in [('Gas','GAS.2','CPU.20'),('Clutch','CLUTCH.2','CPU.19'),('HX DT','LOADCELL_AMPLIFIER.9','CPU.8'),('HX SCK','LOADCELL_AMPLIFIER.8','CPU.7'),('Motor Q1 D10','Q1.1','CPU.24'),('Motor Q2 D10','Q2.1','CPU.24'),('GND gas','GAS.1','CPU.9'),('GND HX','LOADCELL_AMPLIFIER.10','CPU.9')]:check(label,a,b)
  check('D9 separate from gate','CPU.1','Q1.1',False)
 else:
  adc='U6' if slug=='nano' else 'U5'
  for label,a,b in [('Gas connector resistor','GAS1.3','R20.1'),('Gas ADC','R20.2',adc+'.4'),('Clutch connector resistor','CLUTCH1.3','R19.1'),('Clutch ADC','R19.2',adc+'.5'),('INA ADC','U7.6',adc+'.6'),('ADS SDA','U4.19',adc+'.9'),('ADS SCL','U4.18',adc+'.10'),('HX DT','U4.25','U10.12'),('HX SCK','U4.31','U10.11'),('Motor GND','Q3.3','U1.4'),('Motor gates','U1.6','Q3.1'),('Motor gates2','U1.7','Q5.1'),('HX RATE 80','U10.15','U10.16')]:check(label,a,b)
  if slug=='nano':
   check('Nano D9 to driver','U3.13','U1.2');check('USB VBUS separate','USB_32U4.2','USB_328P.2',False);check('3V3 outputs separate','U2.2','U5.17',False)
   check('INA jumper input path open','J1I.1','U7.2',False);check('HX jumper input path open','J2H.2','R3.1',False)
  else:
   check('Leonardo D9 to R22','U3.29','R22.1');check('R22 to driver','R22.2','U1.2');check('USB VBUS separate','USB_HID.2','USB_MOTOR.2',False);check('Q4 E/C separate','Q4.2','Q4.3',False);check('flyback anode','D3.1','Q3.4');check('flyback cathode','D3.2','DC1.1')
 result={'source':data['source'],'sha256':data['sha256'],'nodeCount':len(nodes),'counts':{'pads':len(data['pads']),'tracks':len(data['tracks']),'vias':len(data['vias']),'pours':sum(n['kind']=='pour' for n in nodes)},'checks':checks,'shortContacts':short_contacts,'conflictingConnectedComponents':conflicts,'splitNamedNets':split,'clearanceCandidates':sorted(close,key=lambda x:x['gapMM']),'physicalComponents':physical,'limitations':['Uses saved copper pour cache, not a repour in native editor.','Pads treated as copper silhouettes for connectivity.','No mechanical, USB impedance, thermal or component-stuffing verification.','Clearance scan is a geometric screening, not native DRC.']}
 (OUT/(slug+'-copper.json')).write_text(json.dumps(result,indent=2),encoding='utf-8')
 print(slug,'nodes',len(nodes),'SHORT CONTACTS',len(short_contacts),'CONFLICT GROUPS',len(conflicts),'SPLIT PAD NETS',len(split),'CLEARANCE candidates',len(close))
 for c in checks:print(c['function'],c['connected'],'expected',c['expected'])
 print('SPLIT',split[:12]);print('CONTACTS',short_contacts[:12]);print('CLOSE',sorted(close,key=lambda x:x['gapMM'])[:8])
if __name__=='__main__':
 for slug,name in FILES:analyze(slug,name)

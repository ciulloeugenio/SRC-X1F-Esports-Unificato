import pathlib,json,sys,html,importlib.util
ROOT=pathlib.Path(__file__).resolve().parents[2];R=ROOT/'SRC-X1F_Unificato';OUT=R/'hardware/revisione_3_pcb';sys.path.insert(0,str(R/'artifacts/render-tools'));import resvg_py
sp=importlib.util.spec_from_file_location('audit',R/'scripts/audit-three-pcb.py');m=importlib.util.module_from_spec(sp);sp.loader.exec_module(m)
for slug,name in m.FILES:
 d=json.loads((OUT/(slug+'-inventory.json')).read_text(encoding='utf-8'));raw=json.loads((pathlib.Path('C:/Users/ciull/Downloads')/name).read_text(encoding='utf-8-sig'));bbox=raw['BBox'];colors={'V3.3':'#b000c8','MOTORE':'#e26e00','MOTORTOTC':'#e26e00','D10':'#e26e00','DC12V':'#dc0000','MOTOR12VCC':'#dc0000','MOTORGND':'#904c00','GAS':'#008f39','A0':'#008f39','CLK':'#075bcb','A1':'#075bcb','VCC5V':'#c68c98','VCC5V_2':'#56a99c'};body=[]
 for t in d['tracks']:body.append(f'<polyline points="{" ".join(str(a)+","+str(b) for a,b in t["points"])}" fill="none" stroke="{colors.get(t["net"],"#cfcfcf")}" stroke-width="{t["width"]}"/>')
 for p in d['pads']:
  g=m.pad_geom(p);color=colors.get(p['net'],'#c5c5c5');body.append(g.svg(fill_color=color,opacity=1));body.append(f'<circle cx="{p["x"]}" cy="{p["y"]}" r="{float(next((s.split("~")[9] for lib in raw["shape"] if lib.startswith("LIB~") for s in lib.split("#@$") if s.startswith("PAD~") and s.split("~")[12]==p["id"]),"0"))}" fill="white"/>')
 for c in d['components']:
  ps=[p for p in d['pads'] if p['ref']==c['ref']]
  if ps:
   x=sum(p['x'] for p in ps)/len(ps);y=min(p['y'] for p in ps)-2
   body.append(f'<text x="{x}" y="{y}" font-family="Arial" font-size="3.5" text-anchor="middle" fill="#111">{html.escape(c["ref"])}</text>')
 views={'full':(bbox['x']-7,bbox['y']-7,bbox['width']+14,bbox['height']+14)}
 if slug=='nano':refs=['U2','U5'];ps=[p for p in d['pads'] if p['ref'] in refs];views['3v3']=(min(p['x'] for p in ps)-12,min(p['y'] for p in ps)-12,max(p['x'] for p in ps)-min(p['x'] for p in ps)+24,max(p['y'] for p in ps)-min(p['y'] for p in ps)+24)
 if slug=='dual':refs=['Q4','U10','R31','R32'];ps=[p for p in d['pads'] if p['ref'] in refs];views['hx711']=(min(p['x'] for p in ps)-15,min(p['y'] for p in ps)-15,max(p['x'] for p in ps)-min(p['x'] for p in ps)+30,max(p['y'] for p in ps)-min(p['y'] for p in ps)+30)
 for view,b in views.items():
  width=2000;height=int(width*b[3]/b[2]);svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="{" ".join(map(str,b))}"><rect x="{b[0]}" y="{b[1]}" width="{b[2]}" height="{b[3]}" fill="white"/>'+''.join(body)+'</svg>';p=OUT/(slug+'-'+view+'.svg');p.write_text(svg,encoding='utf-8');p.with_suffix('.png').write_bytes(resvg_py.svg_to_bytes(svg_string=svg))
print('Viste PCB salvate.')

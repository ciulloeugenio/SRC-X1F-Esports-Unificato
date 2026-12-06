import pathlib,json,html,sys
ROOT=pathlib.Path(__file__).resolve().parents[2];OUT=ROOT/'SRC-X1F_Unificato/hardware/audit_dettagliato';sys.path.insert(0,str(ROOT/'SRC-X1F_Unificato/artifacts/render-tools'));import resvg_py
E=lambda x:html.escape(str(x),quote=True)
def tx(x,y,t,size=7,color='#172a5e',rot='0',anchor='start'):
 return f'<text x="{x}" y="{y}" font-family="Arial" font-size="{size}" fill="{color}" text-anchor="{anchor}" transform="rotate({rot} {x} {y})">{E(t)}</text>'
def draw(s):
 v=s.split('~');k=v[0]
 try:
  if k=='LIB':return ''.join(draw(p) for p in s.split('#@$')[1:])
  if k in ['W','PL','PG']:return f'<polyline points="{v[1]}" stroke="{v[2]}" stroke-width="{v[3] or 1}" fill="none"/>'
  if k in ['PT','A']:return f'<path d="{E(v[1])}" stroke="{v[2]}" stroke-width="{v[3] or 1}" fill="none"/>'
  if k=='R':return f'<rect x="{v[1]}" y="{v[2]}" width="{v[5]}" height="{v[6]}" stroke="{v[7]}" fill="none"/>'
  if k=='E':return f'<ellipse cx="{v[1]}" cy="{v[2]}" rx="{v[3]}" ry="{v[4]}" stroke="{v[5]}" fill="none"/>'
  if k=='J':return f'<circle cx="{v[1]}" cy="{v[2]}" r="{v[3]}" fill="{v[4]}"/>'
  if k=='T' and v[13]=='1':return tx(v[2],v[3],v[12],v[7].replace('pt','') or 8,v[5],v[4] or '0',v[14] if v[14] in ['start','middle','end'] else 'start')
  if k=='N':return tx(v[1],v[2],v[5],7,v[4])
  if k=='P':
   g=s.split('^^');p=g[2].split('~');res=f'<path d="{E(p[0])}" stroke="{p[1]}" fill="none"/>'
   for z in g[3:5]:
    a=z.split('~')
    if a[0]=='1':res+=tx(a[1],a[2],a[4],6,a[-1] or '#172a5e',a[3],a[5])
   return res
  if k=='F':
   g=s.split('^^');a=g[2].split('~');return tx(a[2],a[3],a[0],7,a[1],a[4],a[5] if a[5] in ['start','middle','end'] else 'start')+''.join(draw(x) for x in g[3:])
  if k=='O':return f'<path d="{E(v[4])}" stroke="red" fill="none"/>'
 except (IndexError,ValueError):return ''
 return ''
for slug,name in [('grigia','SCH_Pedaliera_SchedaGrigia2026-10-26.json'),('nano_leonardo','SCH_SRC_Pedaliera_con_Software_Nano+Leonardo_2026-10-26.json'),('dual_leonardo','SCH_SRC_Pedaliera_con_Software_Dual_Leonardo_2026-10-26.json')]:
 d=json.loads((ROOT/name).read_text(encoding='utf-8-sig'))['schematics'][0]['dataStr'];b=d['BBox'];body=''.join(draw(s) for s in d['shape']);views={'full':(b['x']-10,b['y']-10,b['width']+20,b['height']+20)}
 if slug=='grigia':views['controller']=(70,-1120,600,600);views['hx711']=(150,-460,750,400)
 else:views['cella']=(1750,-1850,1000,720);views['motore']=(1200,-1400,1000,550)
 for view,box in views.items():
  width=2000;height=int(width*box[3]/box[2]);svg=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{" ".join(map(str,box))}" width="{width}" height="{height}"><rect x="{box[0]}" y="{box[1]}" width="{box[2]}" height="{box[3]}" fill="white"/>{body}</svg>'
  (OUT/f'{slug}-{view}.svg').write_text(svg,encoding='utf-8');(OUT/f'{slug}-{view}.png').write_bytes(resvg_py.svg_to_bytes(svg_string=svg))
print('Viste schematiche ricostruite salvate.')

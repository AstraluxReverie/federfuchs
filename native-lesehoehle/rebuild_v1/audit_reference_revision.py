"""Exact world-space geometry audit for the assembled reference revision."""
import bpy,json,math
from mathutils import Vector
from pathlib import Path
out=Path(__file__).parent/'output'
parts={
 'Bench':('Fensterbank_',), 'Chair':('Lesesessel',),
 'Reader table':('Runder Lesetisch','Buch auf Lesetisch'),
 'Reading lamp':('FF_ReaderLamp','Unterer Fuß der Kamin-Leselampe','Gebogener Hals'),
 'Breast':('Eckkamin · durchgehender',), 'Window':('Rundfenster',),
 'Taper':('FF Kaminkern · Verjüngung',), 'Sofa profile':('Sofa · zurückspringender','Sofa · weicher Rollkeder'),
}
data={}
for label,prefixes in parts.items():
 seen=[o for o in bpy.context.scene.objects if o.type in ('MESH','CURVE') and o.name.startswith(prefixes)]
 if not seen:continue
 pts=[o.matrix_world@Vector(v) for o in seen for v in o.bound_box]
 data[label]={'objects':len(seen),'min':[min(v[i] for v in pts) for i in range(3)],'max':[max(v[i] for v in pts) for i in range(3)]}
assert data['Bench']['min'][0]<-1.97 and data['Bench']['max'][0]>1.17
assert data['Bench']['max'][2]>.69
assert abs((data['Window']['min'][0]+data['Window']['max'][0])*.5+.39)<.02
assert data['Reading lamp']['min'][1]>data['Reader table']['min'][1]
assert data['Breast']['max'][2]>=3.649
assert data['Chair']['min'][1]<4.26
a=bpy.data.objects['FF_FIRE'].location
data['FF_FIRE']=list(a)
(out/'furniture-revision-audit.json').write_text(json.dumps(data,indent=2))
print('Furniture revision audit:',json.dumps(data))

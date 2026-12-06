"""Audit exact offline GLB objects; do not infer a runtime test or visual match."""
import bpy,sys,json,struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
D=Path(__file__).parent
args=sys.argv[sys.argv.index('--')+1:]
for f in args:
 p=Path(f);b=p.read_bytes()
 assert struct.unpack_from('<4sII',b)==(b'glTF',2,len(b))
 size=struct.unpack_from('<I',b,12)[0]
 g=json.loads(b[20:20+size])
 assert all('uri' not in x for x in g['images']+g['buffers'])
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.gltf(filepath=str(p));bpy.context.view_layer.update()
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 if 'desk' in p.stem:
  assert any('drawer' in o.name.casefold() or 'schublade' in o.name.casefold() for o in meshes)
  assert not any(o.name.startswith(('Sofa','Runder Lesetisch')) for o in meshes)
  print('Desk: exported in its own file; drawers identified',len(meshes))
  continue
 def parts(prefix):return [o for o in meshes if o.name.startswith(prefix)]
 def bounds(objects):
  vs=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
  return [min(v[i] for v in vs) for i in range(3)],[max(v[i] for v in vs) for i in range(3)]
 def bvh(objects):
  verts=[];polys=[]
  for o in objects:
   i=len(verts); verts.extend(o.matrix_world@v.co for v in o.data.vertices)
   polys.extend(tuple(i+j for j in p.vertices) for p in o.data.polygons)
  return BVHTree.FromPolygons(verts,polys,epsilon=.0003)
 chair=parts(('Lesesessel','FF_Chair'))
 sofa=parts(('Sofa ·','Arm ·','Burgunderwolldecke'))
 hearth=parts(('Eckkamin ·','FF Bruchstein','FF Feuerbank','FF Eichensims','FF massiver','FF höheres','FF gebogene','FF weiterer','FF gerundete'))
 for label,objects in [('chair',chair),('sofa',sofa),('hearth',hearth)]:
  assert objects,label
  lo,hi=bounds(objects)
  assert lo[0]>=-3.36 and hi[0]<=3.36 and lo[1]>=-.01 and hi[1]<=6.52,(label,lo,hi)
  assert lo[2]>=-.018 and hi[2]<=3.67,(label,lo,hi)
  print(label,len(objects),lo,hi)
 assert not any('Schreibtisch' in o.name or 'Writing desk' in o.name for o in meshes)
 fire=bpy.data.objects['FF_FIRE'];assert fire.type=='EMPTY' and abs(fire.matrix_world.translation.z-.66)<.02
 expected=json.loads((D/'output'/'corner-fit.json').read_text())['fire_position']
 assert (fire.matrix_world.translation-Vector(expected)).length<.004
 assert not bvh(chair).overlap(bvh(hearth)),'chair physically intersects hearth'
 assert all(bpy.data.objects.get(n) for n in ('RecordToneArmPivot','RecordPlatterPivot','RecordCabinetDoor_L','FF_SPACE_ORIGIN'))
 shelf=parts(('Bookshelf ·',))
 s0,_=bounds(sofa)
 sv=[o.matrix_world@v.co for o in shelf for v in o.data.vertices]
 s1=[max(v[i] for v in sv if .025<v.z<1.65) for i in range(3)]
 print('Gap shelf to sofa envelope (not PhysX):',s0[0]-s1[0])
 assert s0[0]-s1[0]>=.69
 print('Room art import, four protected pivot names, and narrow clearance verified.')

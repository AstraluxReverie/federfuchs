import bpy,json
from mathutils.bvhtree import BVHTree
def zone(prefix):
 verts=[];polys=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH' or not o.name.startswith(prefix): continue
  ev=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=ev.to_mesh();i=len(verts)
  verts.extend(ev.matrix_world @ v.co for v in m.vertices)
  polys.extend(tuple(i+j for j in p.vertices) for p in m.polygons);ev.to_mesh_clear()
 assert polys,prefix
 return BVHTree.FromPolygons(verts,polys,epsilon=.0003)
a=zone(('Lesesessel',)); b=zone(('FF Bruchstein','FF Feuerbank','FF höheres','FF massiver','Eckkamin · durchgehender'))
assert not a.overlap(b),'Chair intersects the fireplace'
print('Chair and shifted fireplace have no surface overlap in the actual mesh.')

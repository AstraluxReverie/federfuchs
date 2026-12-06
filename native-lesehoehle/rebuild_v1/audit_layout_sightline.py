"""Exact Blender geometry and perspective acceptance for the off-center window."""
import bpy, json, math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from bpy_extras.object_utils import world_to_camera_view
sc=bpy.context.scene
dg=bpy.context.evaluated_depsgraph_get()
def objects(*prefix): return [o for o in sc.objects if o.type=='MESH' and o.name.startswith(prefix)]
def bounds(oo):
    p=[o.matrix_world@Vector(v) for o in oo for v in o.bound_box]
    return [[min(v[i] for v in p) for i in range(3)],[max(v[i] for v in p) for i in range(3)]]
def rect(oo):
    p=[world_to_camera_view(sc,sc.camera,o.matrix_world@Vector(v)) for o in oo for v in o.bound_box]
    return [(min(v[i] for v in p),max(v[i] for v in p)) for i in (0,1)]
def bvh(oo):
    v,p=[],[]
    for ob in oo:
        o=ob.evaluated_get(dg);m=o.to_mesh();i=len(v)
        v.extend(o.matrix_world@q.co for q in m.vertices)
        p.extend(tuple(i+j for j in q.vertices) for q in m.polygons);o.to_mesh_clear()
    return BVHTree.FromPolygons(v,p,epsilon=.0003)
win,=objects('Rundfenster_Eichenlaibung')
chair=objects('Lesesessel')
glass,=objects('FF gewölbte, rauchgetönte Kaminglasscheibe')
fire=objects('FF Bruchstein','FF Feuerbank','FF höheres','FF massiver','Eckkamin · durchgehender')
bench=objects('Fensterbank_Korpus')
table=objects('Runder Lesetisch')
back,=objects('Rear slate masonry')
a,b=bounds([win]); wc=Vector([(u+v)*.5 for u,v in zip(a,b)])
uv=world_to_camera_view(sc,sc.camera,wc)
cp,gp=rect(chair),rect([glass]);gap=gp[0][0]-cp[0][1]
assert abs(wc.x+.93)<.03 and .34<=uv.x<=.44,(wc,uv)
assert not bvh(chair).overlap(bvh(fire))
assert gap>=.014,(cp,gp,gap)
# Actual aperture alignment and a point which would have remained open in the old cutout.
for x,hit in [(wc.x-1.40,False),(wc.x+1.80,True)]:
 origin=back.matrix_world.inverted() @ Vector((x,6.20,2.01))
 assert back.ray_cast(origin,Vector((0,1,0)),distance=.60)[0] is hit,(x,hit)
g=glass.evaluated_get(dg);m=g.to_mesh();tips=[g.matrix_world@m.polygons[k].center for k in range(3,len(m.polygons)-3,4)];g.to_mesh_clear()
ray_hits=0
for eye in (Vector((-.36,.38,1.55)),sc.camera.matrix_world.translation):
    for pt in tips:
        delta=pt-eye; r=sc.ray_cast(dg,eye,delta.normalized(),distance=delta.length+.025)
        assert r[0] and r[4]==glass,(eye[:],r[4].name if r[0] else None)
        ray_hits+=1
out={'window_x':wc.x,'window_screen_fraction':uv.x,'chair_glass_screen_gap':gap,'rays_first_hit_glass':ray_hits,'bench_aabb':bounds(bench),'chair_aabb':bounds(chair),'table_aabb':bounds(table)}
(Path(__file__).parent/'output'/'layout-correction-audit.json').write_text(json.dumps(out,indent=2))
print('LAYOUT VERIFIED',out)

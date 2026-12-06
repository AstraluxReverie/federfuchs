"""Diagonal face and solid corner returns fitted to the actual right/rear walls."""
import bpy, math, json
from mathutils import Vector, Matrix
from room_helpers import material,cube,rod,sphere
from pathlib import Path

def fit(objects):
    src=Vector((2.57,6.08,0))
    rot=Matrix.Rotation(math.radians(-31),4,'Z')
    frame=[o for o in objects if o.type=='MESH' and not any(k in o.name.lower() for k in ('korb','weiden','vorrat','scheite im'))]
    basket=[o for o in objects if o not in frame and o.type!='EMPTY']
    for o in tuple(frame):
        if any('korb' in k.name.lower() for k in o.data.materials if k):
            frame.remove(o);basket.append(o)
    bpy.context.view_layer.update()
    pts=[rot @ (o.matrix_world @ Vector(v)-src) for o in frame for v in o.bound_box]
    dest=Vector((3.325-max(p.x for p in pts),6.415-max(p.y for p in pts),0))
    mov=Matrix.Translation(dest)@rot@Matrix.Translation(-src)
    for o in frame:o.matrix_world=mov@o.matrix_world
    for o in basket:o.location+=Vector((.21,-.37,0))
    fire=bpy.data.objects['FF_FIRE']
    fire.matrix_world=mov@fire.matrix_world
    fire['role']='corner opening, 31 degree angle toward centre of room'
    p=lambda x,y,z:dest+rot @ Vector((x,y,z))
    # A polygonal stone return bridges the rotated assembly to BOTH walls.
    a,b=p(-.559,.03,0),p(.551,.03,0)
    poly=[(a.x,a.y),(b.x,b.y),(3.344,min(b.y+.26,6.396)),(3.344,6.441),(max(a.x-.06,1.71),6.441)]
    mortar=material('Eckkamin · warmgrauer Rücksprung','685447',.94)
    stone=[material(f'Eckkamin · handgesetzter Rücksprung {i}',c,.89) for i,c in enumerate(['564236','755e4c','6f594b','746356'])]
    # polygon is fully behind the fire opening and fills the corner flue.
    bottom,top=1.682,3.650
    v=[(x,y,z) for z in [bottom,top] for x,y in poly];n=len(poly)
    f=[tuple(range(n-1,-1,-1)),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new('Corner flue return');mesh.from_pydata(v,[],f);mesh.materials.append(mortar)
    o=bpy.data.objects.new('Eckkamin · durchgehender gemauerter Eckzug',mesh);bpy.context.collection.objects.link(o)
    for ai,bi in [(1,2),(4,0)]:
        u,v=Vector((*poly[ai],0)),Vector((*poly[bi],0));axis=v-u
        if axis.length<.05:continue
        angle=math.atan2(axis.y,axis.x)
        for k in range(8):
            t=.27 if k%2 else .75
            for i,factor in enumerate([t*.53,t+(1-t)*.48]):
                centre=u.lerp(v,factor)
                cube('Eckkamin · versetzte sichtbare Rücksprungsteine',(centre.x,centre.y,1.80+k*.237),
                     (axis.length*(t if i==0 else 1-t)-.009,.070,.218),stone[(i+k)%len(stone)],.019,angle)
    # The patterned reference silhouette: tapered bone candles and red branches.
    brass=material('Eckkamin · Patinamessing','98713b',.36,.71)
    wax=material('Kamin · Bienenwachs','d9b479',.78)
    black=material('Kamin · dunkle Keramik','282220',.46)
    berries=material('Kamin · rote Beeren','7b2728',.59)
    for u,h in [(.37,.32),(.50,.40)]:
        base=p(u,-.277,1.685)
        rod('Kamin Kerzenständer',base,base+Vector((0,0,.117)),.020,brass)
        rod('Kamin Wachskerze',base+Vector((0,0,.106)),base+Vector((0,0,h)),.014,wax)
        sphere('Kamin Kerzenlicht',base+Vector((0,0,h+.026)),(.012,.012,.029),wax)
    vase=p(-.47,-.265,1.685)
    rod('Kaminvase',vase,vase+Vector((0,0,.245)),.071,black)
    for i in range(10):
        w=.11+i*.014;d=math.tau*i/10
        end=vase+Vector((math.cos(d)*w,math.sin(d)*w,.35+(i%5)*.064))
        rod('Winterzweig auf dem Sims',vase+Vector((0,0,.20)),end,.0032,black)
        for j in range(3):
            off=Vector((math.cos(d+j)*.035,math.sin(d+j)*.035,-j*.034))
            sphere('Rotbeere auf dem Sims',end+off,(.010,.010,.011),berries)
    bpy.context.view_layer.update()
    fmin=[min((mov@(src+rot.inverted()@v))[i] for v in pts) for i in range(3)]
    fmax=[max((mov@(src+rot.inverted()@v))[i] for v in pts) for i in range(3)]
    assert fmin[0]>1.29 and fmax[0]<3.35 and fmax[1]<6.44
    assert max(x for x,y in poly)>=3.34 and max(y for x,y in poly)>6.42
    proof={'front_angle_degrees':-31,'fitted_chimney_height':3.65,'hearth_aabb_low':fmin,'hearth_aabb_high':fmax,'fire_position':list(fire.location),'corner_contacts':[3.344,6.441]}
    (Path(__file__).parent/'output'/'corner-fit.json').write_text(json.dumps(proof,indent=2))
    print('CORNER FIT',proof,flush=True)

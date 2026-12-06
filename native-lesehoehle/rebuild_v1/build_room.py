"""Clean scene rebuilt against the supplied reference, not the previous GLB."""
from pathlib import Path
import sys,math,random,importlib,os
import bpy
from mathutils import Vector, Matrix
D=Path(__file__).resolve().parent
OUT=D/'output'
OUT.mkdir(exist_ok=True)
sys.path.insert(0,str(D))
BANK=D.parents[1]/'federfuchs-rebuild/visual-nook/material-bank'
WINDOW=BANK.parent/'reference-v2/window-view-assets/neurathen-forest-dusk-window.webp'
random.seed(799)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
def rgba(hex):
 s=[int(hex[i:i+2],16)/255 for i in (0,2,4)]
 return tuple(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in s)+(1,)
def material(name,color,rough=.63,metal=0,image=None):
 m=bpy.data.materials.new(name);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=rgba(color);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 if image:
  t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(str(image),check_existing=True)
  m.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
 return m
def cube(n,p,d,m,b=.012,rot=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=d
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.z=rot;o.data.materials.append(m)
 if b:
  be=o.modifiers.new('Faded edges','BEVEL');be.width=b;be.segments=2
  o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
 return o
def sphere(n,pos,s,m):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,location=pos);o=bpy.context.object;o.name=n;o.scale=s;o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=True
 return o
def rod(n,a,b,r,m):
 delta=Vector(b)-Vector(a);pt=(Vector(a)+Vector(b))*.5
 bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=delta.length,location=pt)
 o=bpy.context.object;o.name=n;o.rotation_euler=delta.to_track_quat('Z','Y').to_euler();o.data.materials.append(m);return o
def plane(n,x0,x1,y0,y1,z,m):
 verts=[(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)]
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(verts,[],[(0,1,2,3)])
 uv=mesh.uv_layers.new()
 for a,v in zip(uv.data,[(0,0),(1,0),(1,1),(0,1)]):a.uv=v
 o=bpy.data.objects.new(n,mesh);bpy.context.scene.collection.objects.link(o);o.data.materials.append(m);return o
wood=[material(f'Oak plank {i}',c,.52,image=BANK/'wood_floor_worn-albedo.jpg') for i,c in enumerate(['4e2c1e','5c3523','563521','492a1c'])]
beam=material('Aged oak beams','4b2b1d',.70,image=BANK/'dark_wood-albedo.jpg')
ceilwood=[material(f'Ceiling matte oak {i}','523624',.79,image=BANK/'wood_floor_worn-albedo.jpg') for i in range(4)]
wall=material('Midnight slate plaster','272e32',.88)
brass=material('Tarnished brass','8e6328',.29,.85)
dark=material('Aged brass shade exterior','5c410e',.38,.83)
cream=material('Warm shade lining','edd6a0',.38)
green=[material('Ivy '+str(i),c,.7) for i,c in enumerate(['405126','45632d','576830','2f4b24','646a2b'])]
black=material('Lamp fittings','271d15',.51,.5)
bulb=material('Warm glass','ffdf9a',.26)
pr=bulb.node_tree.nodes.get('Principled BSDF');pr.inputs['Emission Color'].default_value=rgba('ffd090');pr.inputs['Emission Strength'].default_value=4.0
rug=material('New wool Persian style','793340',.96,image=OUT/'rug.png')
for ix in range(32):
 x=-3.35+(ix+.5)*6.70/32
 start=-(ix%3)*.65
 while start<6.5:
  stop=start+random.uniform(1.34,2.18);lo=max(0,start);hi=min(6.5,stop)
  if hi-lo>.04:cube('Quarter-sawn floor board',(x,(lo+hi)/2,-.032),(6.70/32-.003,hi-lo-.003,.062),random.choice(wood),.002)
  start=stop
cube('Left wall',(-3.43,3.25,1.825),(.16,6.52,3.66),wall)
cube('Right wall',(3.43,3.25,1.825),(.16,6.52,3.66),wall)
back=cube('Rear slate masonry',(0,6.52,1.825),(6.70,.20,3.65),wall,0)
bpy.ops.mesh.primitive_cylinder_add(vertices=100,radius=1.644,depth=.61,location=(-.93,6.50,2.01),rotation=(math.pi/2,0,0)); cutter=bpy.context.object
m=back.modifiers.new('Real circular window opening','BOOLEAN');m.operation='DIFFERENCE';m.object=cutter
bpy.context.view_layer.objects.active=back;bpy.ops.object.modifier_apply(modifier=m.name);bpy.data.objects.remove(cutter,do_unlink=True)
for ix in range(31):
 x=-3.35+(ix+.5)*6.70/31
 cube('Wood ceiling plank',(x,3.25,3.68),(6.70/31-.004,6.50,.075),ceilwood[ix%4],.002)
for y in [1.32,3.06,5.08,6.35]:
 cube('Heavy reclaimed ceiling joist',(0,y,3.52),(6.7,.21,.23),beam,.031)
plane('New woven carpet',-1.6,2.60,.12,4.76,.013,rug)
# Separate backdrop behind the real circular opening. No source-reference photo used.
if (OUT/'window.png').exists():
 outside=material('Actual local forest panorama','c2b49d',.85,image=OUT/'window.png')
 p=outside.node_tree.nodes.get('Principled BSDF');im=next(x for x in outside.node_tree.nodes if x.type=='TEX_IMAGE')
 outside.node_tree.links.new(im.outputs['Color'],p.inputs['Emission Color']);p.inputs['Emission Strength'].default_value=.9
 o=plane('Forest from the window',-3.1,2.95,-.10,4.12,0,outside)
 o.rotation_euler.x=math.pi/2;o.location.y=7.20
# Shell fixtures, all new geometry.
def shade(n,x,y,z,r):
 N=40; profile=[(r,0),(r*.99,.044),(r*.88,r*.34),(r*.62,r*.60),(r*.26,r*.70),(r*.11,r*.70)]
 coords=[(x+rr*math.cos(i*math.tau/N),y+rr*math.sin(i*math.tau/N),z+hh) for rr,hh in profile for i in range(N)]
 faces=[(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i) for j in range(len(profile)-1) for i in range(N)]
 mesh=bpy.data.meshes.new(n+' bell shade');mesh.from_pydata(coords,[],faces);mesh.materials.append(dark);mesh.materials.append(cream)
 cap=bpy.data.objects.new(n+' metal',mesh);bpy.context.collection.objects.link(cap)
 for f in mesh.polygons:f.use_smooth=True
 thickness=cap.modifiers.new('Brass finish both sides','SOLIDIFY');thickness.thickness=.0038;thickness.material_offset=1
 bpy.ops.mesh.primitive_torus_add(major_segments=40,minor_segments=8,location=(x,y,z),major_radius=r,minor_radius=.007)
 bpy.context.object.name=n+' rim';bpy.context.object.data.materials.append(brass)
 sphere(n+' visible bulb',(x,y,z+.016),(r*.21,r*.21,r*.17),bulb)
 return cap
def lamps():
 from ceiling_wall_lamps_v2 import pendant,sconce
 from reader_lamp_v2 import build as reader
 pendant('FF_Pendant',(-.28,3.75,2.97))
 for y in [1.05,3.54,5.17]:sconce('FF_ShelfLamp',y)
 floor=reader('FF_SofaLamp',(-2.58,1.02,0),1.0,0.0)
 reader_l=reader('FF_ReaderLamp',(.45,5.21,.67),.29,math.pi)
 shade('FF_ConsoleLamp',2.97,1.91,1.152,.118)
 return floor,reader_l
# Trailing leaf shapes, imperfect natural edges with repeated instances.
for seedx,seedy,seedz,length in [(-2.37,6.29,3.39,2.12),(.89,6.31,3.07,.82),(-2.91,.73,3.4,1.76),(3.24,2.1,2.64,.95)]:
 for trail in range(5):
  for i in range(12):
   t=i/11
   x=seedx+.15*trail+.13*math.sin(t*7+trail)
   z=seedz-t*length*random.uniform(.91,1.03)
   o=sphere('Ivy leaf',(x,seedy+random.uniform(-.075,.075),z),(.07,.020,.11),random.choice(green))
   o.rotation_euler.y=random.uniform(-.9,.9)
# Referenced small art frames: actual plaques for eventual illustration replacement.
for z,w,h in [(2.63,.43,.54),(1.98,.52,.33)]:
 cube('Framed study',(1.65,6.375,z),(w,.066,h),beam,.016)
 cube('Framed study mount',(1.65,6.336,z),(w-.073,.014,h-.073),cream,.002)
for y,z,w,h in [(3.49,2.44,.55,.72),(4.23,1.83,.48,.41)]:
 cube('Right wall carved frame',(3.321,y,z),(.066,w,h),beam,.016)
 cube('Right wall aged art paper',(3.281,y,z),(.014,w-.082,h-.078),cream,.002)
 # Dark silhouetted vintage landscape reliefs rather than a blank wall.
 for i in range(6):
  o=cube('Sepia landscape detail',(3.270,y+(.30*w)*(i/5-.48),z-h*.16+.016*math.sin(i)),(.005,w*.09,h*(.12+.05*(i%3))),beam,.001)
  o.rotation_euler.x=.12*math.sin(i)
# Fur-look separately handled by the window-seat artist.
import types
h=types.ModuleType('room_helpers')
for fn in [rgba,material,cube,sphere,rod,plane]:
 setattr(h,fn.__name__,fn)
sys.modules['room_helpers']=h
from pouf_v2 import build as pouf_build
pouf_build()
floor_art,reader_art=lamps()
modules=('sofa','bookwall','hearth','console','table','windowseat')
missing=[]
for name in modules:
 try:
  module=importlib.import_module(name)
 except ModuleNotFoundError as e:
  if e.name!=name:raise
  missing.append(name);continue
 print('BUILD ASSET',name,flush=True)
 before=set(bpy.data.objects)
 module.build()
 # Space to pass behind the sofa and between the sofa and coffee table.
 # Move only the independent root transforms, never each child twice.
 created=set(bpy.data.objects)-before
 if name=='hearth':
  from corner_hearth import fit
  fit(created)
 if name=='sofa':
  for o in created:
   if o.parent not in created:o.location.x+=.43
 if name=='windowseat':
  bpy.context.view_layer.update()
  delta=Matrix.Translation(Vector((-.81,0,0)))
  chair=Matrix.Translation(Vector((.65,4.55,0))) @ Matrix.Rotation(math.radians(-65),4,'Z') @ Matrix.Translation(Vector((-1.30,-4.80,0)))
  table_move=Matrix.Translation(Vector((-.94,-.49,0)))
  for o in created:
   if o.parent in created: continue
   n=o.name
   if n.startswith(('Rundfenster','Fensterbank')):o.matrix_world=delta@o.matrix_world
   elif n.startswith('Lesesessel'):o.matrix_world=chair@o.matrix_world
   elif n.startswith(('Runder Lesetisch','Buch auf Lesetisch')):o.matrix_world=table_move@o.matrix_world
 if name=='table':
  for o in created:
   if o.parent not in created and o.name=='Coffee table root':o.location.x+=.22
   elif o.parent not in created and o.type!='LIGHT' and o.location.x>-.6:o.location.x+=.22
for name,pos in {'FF_SPACE_ORIGIN':(0,0,0),'FF_SPACE_RIGHT':(1,0,0),'FF_SPACE_DEPTH':(0,1,0)}.items():
 o=bpy.data.objects.new(name,None);o.location=pos;bpy.context.scene.collection.objects.link(o)
if missing and '--shell-only' not in sys.argv:raise RuntimeError('Missing independent modules: '+', '.join(missing))
scene=bpy.context.scene
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,p,target,power,size,color):
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=color
 o=bpy.data.objects.new(name,data);scene.collection.objects.link(o);o.location=p;aim(o,target)
lamp('Window dusk fill',(-.94,6.67,2.83),(-.25,1.1,.55),217,2.65,(.68,.74,.92))
lamp('Last low warm reflection off the window',(-.12,6.43,1.92),(-1.6,.68,.78),38,1.09,(1,.63,.36))
lamp('Amber pendant',(-.28,3.75,2.71),(.02,2.6,.18),128,.52,(1,.72,.47))
lamp('Soft camera-side bounce',(0,.32,2.5),(-1.65,3,.7),86,2.45,(1,.73,.47))
lamp('Sofa reading lamp',floor_art['bulb_xyz'],floor_art['aim_xyz'],42,.28,(1,.68,.37))
lamp('Kamin-Leselampe',reader_art['bulb_xyz'],reader_art['aim_xyz'],24,.15,(1,.72,.36))
lamp('Konsolenlampe',(2.97,1.91,1.14),(2.83,1.75,.85),14,.12,(1,.68,.38))
fire=bpy.data.objects.get('FF_FIRE')
if fire:lamp('Fire bounce',fire.location+Vector((-.20,-.26,.03)),(1.42,3.72,.35),86,.35,(1,.39,.14))
for y in [1.05,3.54,5.17]:lamp('Shelving lamp',(-2.64,y,2.73),(-3.18,y-.18,1.22),29,.26,(1,.72,.40))
lamp('Warm stone texture bounce',(2.54,4.80,1.82),(2.18,5.85,1.93),31,.53,(1,.59,.30))
cam=bpy.data.cameras.new('Reference camera');cam.lens=21.7
co=bpy.data.objects.new('Reference camera',cam);scene.collection.objects.link(co);co.location=(.18,-1.15,1.43);aim(co,(.36,5.35,1.18));scene.camera=co
scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.14
scene.render.engine='CYCLES';scene.cycles.samples=30 if '--quick' in sys.argv else 44
scene.cycles.use_denoising=False
scene.render.resolution_x=1152;scene.render.resolution_y=865;scene.render.resolution_percentage=72 if '--quick' in sys.argv else 100
scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=93
scene.view_settings.view_transform='AgX';scene.view_settings.exposure=.12
scene.view_settings.look='AgX - Medium High Contrast'
out=OUT/('shell.jpg' if missing else 'reference-layout-correction.jpg');scene.render.filepath=str(out)
if not missing and '--export' in sys.argv:
 bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'reference-layout-correction.blend'))
 bpy.ops.export_scene.gltf(filepath=str(OUT/'reference-layout-correction.glb'),export_format='GLB',export_cameras=False,export_lights=False)
bpy.ops.render.render(write_still=True)
print('REFERENCE_RENDER_OK',out.name,'modules', len(modules)-len(missing),flush=True)

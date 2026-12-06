"""Save a newly made desk separately until the user picks a room placement."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
D=Path(__file__).resolve().parent
sys.path.insert(0,str(D))
# Pure helpers from the room build, without its scene/pipeline entry point.
src=(D/'build_room.py').read_text()
s=src[:src.index("wood=[")]
env={"__file__":str(D/'build_room.py')}
exec(compile(s,'build_room_helpers','exec'),env)
import types
h=types.ModuleType('room_helpers')
for n in ('rgba','material','cube','sphere','rod','plane'):setattr(h,n,env[n])
sys.modules['room_helpers']=h
from writing_desk_ref import build
build()
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert len(objects)>12,'desk detail incomplete'
bpy.context.view_layer.update()
corners=[o.matrix_world@Vector(v) for o in objects for v in o.bound_box]
lo=[min(p[i] for p in corners) for i in range(3)];hi=[max(p[i] for p in corners) for i in range(3)]
assert .55<max(hi[0]-lo[0],hi[1]-lo[1])<2.1 and .57<hi[2]<.98,(lo,hi)
bpy.ops.export_scene.gltf(filepath=str(D/'output'/'writing-desk-study.glb'),export_format='GLB',export_cameras=False,export_lights=False)
print('DESK_MODEL_VERIFY',len(objects),lo,hi)
scene=bpy.context.scene
def aim(o,t):o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,xyz,target,power,size):
 d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=size
 o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);o.location=xyz;aim(o,target)
lamp('Softbox warm key',(-1.6,-2.8,3), (0,0,.4),180,2)
lamp('Softbox side fill',(2.4,.7,2.2), (0,0,.4),125,1.9)
env['plane']('Neutral studio surface',-6,6,-6,6,-.005,env['material']('Neutral studio gray','a8a39c',.85))
cam=bpy.data.cameras.new('Desk geometry check');cam.lens=57
o=bpy.data.objects.new('Desk geometry check',cam);o.location=(1.87,-2.58,1.46);aim(o,(0,0,.41));scene.collection.objects.link(o);scene.camera=o
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=False
scene.render.resolution_x=900;scene.render.resolution_y=635;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='JPEG'
scene.render.filepath=str(D/'output'/'writing-desk-study.jpg')
bpy.ops.render.render(write_still=True)

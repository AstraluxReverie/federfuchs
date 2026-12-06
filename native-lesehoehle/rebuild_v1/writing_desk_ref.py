"""A separate writing desk based on the provided iron-edged oak reference."""
import math,bpy
from pathlib import Path
from mathutils import Vector
from room_helpers import material,cube,rod,sphere
def build():
 bank=Path(__file__).resolve().parents[2]/'federfuchs-rebuild'/'visual-nook'/'material-bank'
 oak=material('Writing desk · rubbed antique oak','754728',.68,image=bank/'dark_wood-albedo.jpg')
 frame=material('Writing desk · sturdy smoked oak frame','60371f',.78,image=bank/'dark_wood-albedo.jpg')
 brass=material('Writing desk · aged brass','9b763d',.51,.71)
 black=material('Writing desk · forged iron','3c3128',.63,.66)
 joint=material('Writing desk · dark join shadow','221913',.88)
 root=bpy.data.objects.new('Reference writing desk',None);bpy.context.scene.collection.objects.link(root)
 root['asset_role']='standalone_reference_writing_desk'
 def rect(label,pos,dim,m,b=.007):
  o=cube('Schreibtisch '+label,pos,dim,m,b);o.parent=root;return o
 def beam(label,a,b,side,m):
  a,b=Vector(a),Vector(b);d=b-a
  o=rect(label,(a+b)*.5,(side,side,d.length),m,.006)
  o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
 for i in range(6):
  rect('geschliffene massive Eichenbohle '+str(i),(0,(i-2.5)*.12,.728),(1.55,.118,.064),oak,.006)
 rect('rückwärtige Zarge',(0,.248,.646),(1.31,.062,.105),frame)
 rect('dunkle Frontfuge',(0,-.268,.639),(1.31,.029,.120),joint)
 rect('Frontmittelstück',(0,-.294,.640),(.345,.043,.115),oak)
 for sx in [-1,1]:
  rect('tiefe Seitenzarge',(sx*.633,0,.643),(.056,.548,.109),frame)
  x=sx*.391;y=-.323;z=.643
  rect('versenkte Schublade',(x,-.179,.639),(.423,.218,.088),frame)
  rect('Schubladenfront',(x,-.303,.640),(.431,.032,.105),oak)
  N=20;R=7;m=bpy.data.meshes.new('Dished drawer handle arch')
  v=[(x+math.cos(math.pi*i/N)*.045*j/R,y-.023*math.sqrt(max(0,1-(j/R)**2)),z+math.sin(math.pi*i/N)*.029*j/R) for j in range(R+1) for i in range(N+1)]
  f=[(j*(N+1)+i,j*(N+1)+i+1,(j+1)*(N+1)+i+1,(j+1)*(N+1)+i) for j in range(R) for i in range(N)]
  m.from_pydata(v,[],f);m.materials.append(brass)
  o=bpy.data.objects.new('Schreibtisch Muschelgriff',m);bpy.context.collection.objects.link(o);o.parent=root
  mod=o.modifiers.new('Thin cast return','SOLIDIFY');mod.thickness=.0016
  for sy in [-1,1]:
   a=(sx*.714,sy*.296,.01);b=(sx*.631,sy*.253,.698)
   beam('angeschrägtes massives Bein',a,b,.09,oak)
   for zz in [.174,.627]:
    q=Vector(a).lerp(Vector(b),(zz-a[2])/(b[2]-a[2]))
    rect('geschmiedeter Winkel vorn',(q.x,q.y+sy*.044,zz),(.096,.008,.047),black)
    rect('geschmiedeter Winkel außen',(q.x+sx*.045,q.y,zz),(.009,.089,.047),black)
    for dx in [-.025,.025]:
     o=sphere('Schreibtisch Eisenbeschlag Niete',(q.x+dx,q.y+sy*.051,zz),(.008,.003,.008),brass);o.parent=root
   rect('metallumfasste Eichenkante',(sx*.729,sy*.361,.729),(.094,.007,.062),black)
   rect('seitliches Eckband',(sx*.777,sy*.324,.729),(.007,.072,.062),black)
   for dx in [-.025,.025]:
    o=sphere('Schreibtisch Kanten-Niete',(sx*.729+dx,sy*.367,.73),(.007,.002,.007),brass);o.parent=root
  beam('untere seitliche Längsstrebe',(sx*.687,-.279,.207),(sx*.687,.279,.207),.07,frame)
  beam('Diagonale Seitenverstrebung',(sx*.674,-.271,.594),(sx*.687,.216,.239),.058,frame)
  beam('Diagonale Rückverstrebung',(sx*.660,.272,.225),(sx*.310,.253,.590),.062,frame)
 rect('durchgehender Rückholm',(0,.268,.206),(1.369,.063,.072),frame)
 return root

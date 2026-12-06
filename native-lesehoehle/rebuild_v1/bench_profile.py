"""A continuous curved bench with raised outer bolsters and portable textile UVs."""
import math,bpy
from pathlib import Path
from room_helpers import cube,material
def build_bench(oak,edging,shade,linen,wine):
 bank=Path(__file__).resolve().parents[2]/'federfuchs-rebuild'/'visual-nook'/'material-bank'
 def texture(mat):
  n=mat.node_tree.nodes;l=mat.node_tree.links;p=n.get('Principled BSDF')
  for f,k in [('rough_linen-normal.png','Normal'),('rough_linen-roughness.jpg','Roughness')]:
   t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(bank/f),check_existing=True);t.image.colorspace_settings.name='Non-Color'
   if k=='Normal':
    m=n.new('ShaderNodeNormalMap');m.inputs['Strength'].default_value=.31
    l.new(t.outputs['Color'],m.inputs['Color']);l.new(m.outputs['Normal'],p.inputs['Normal'])
   else:l.new(t.outputs['Color'],p.inputs[k])
 def volume(label,profiles,mat,lift,caps=True):
  N=96;v=[]
  def sp(x,p=.32):return math.copysign(abs(x)**p,x)
  for rx,ry,cz in profiles:
   for i in range(N):
    th=math.tau*i/N;dx=sp(math.cos(th));dy=sp(math.sin(th));end=abs(dx)**5
    v.append((-.15+rx*dx,5.965+ry*dy+(.075*end if dy<0 else 0),cz+lift*end))
  f=[(r*N+i,r*N+(i+1)%N,(r+1)*N+(i+1)%N,(r+1)*N+i) for r in range(len(profiles)-1) for i in range(N)]
  if caps:f.extend([tuple(reversed(range(N))),tuple((len(profiles)-1)*N+i for i in range(N))])
  g=bpy.data.meshes.new(label);g.from_pydata(v,[],f);g.update()
  uv=g.uv_layers.new(name='Cloth_metre_UV')
  for p in g.polygons:
   p.use_smooth=p.index<(len(profiles)-1)*N
   for j in p.loop_indices:
    x,y,z=g.vertices[g.loops[j].vertex_index].co
    uv.data[j].uv=((x+.15)/.48,(y-5.965+(z-.45)*.42)/.48)
  o=bpy.data.objects.new(label,g);bpy.context.collection.objects.link(o);g.materials.append(mat)
 for m in [linen,wine]:texture(m)
 volume('Fensterbank_Sockel',((1.55,.326,.025),(1.60,.339,.069),(1.59,.334,.14)),shade,.012)
 volume('Fensterbank_Korpus',((1.58,.33,.13),(1.605,.35,.17),(1.605,.35,.365),(1.58,.34,.401)),oak,.045)
 volume('Fensterbank_Sims',((1.605,.346,.387),(1.63,.357,.407),(1.615,.352,.435)),edging,.054)
 volume('Fensterbank_Sitzauflage',((1.57,.314,.423),(1.613,.333,.442),(1.625,.344,.480),(1.598,.326,.535),(1.54,.285,.552)),wine,.075)
 volume('Fensterbank_Saumnaht',((1.608,.330,.473),(1.625,.344,.483),(1.618,.339,.491)),wine,.075,False)
 basin=material('Fensterbank Petrolfüllung','212f33',.91)
 for x in [-1.145,-.150,.845]:
  front=5.61+.075*(abs(x+.15)/1.605)**5
  cube('Fensterbank_Kassette',(x,front,.257),(.92,.029,.232),edging,.012)
  cube('Fensterbank_Eingelassenes Petrolfeld',(x,front-.017,.249),(.792,.008,.158),basin,.007)
 for side in [-1,1]:
  xs=-.15+side*1.558
  yz=[(5.60,.064),(6.303,.064),(6.303,1.37),(6.281,1.26),(6.254,1.10),(6.206,.937),(6.129,.806),(6.015,.704),(5.886,.651),(5.732,.626),(5.618,.624)]
  n=len(yz);v=[(x,y,z) for x in [xs-.052,xs+.052] for y,z in yz]
  f=[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
  g=bpy.data.meshes.new('Rising walnut cheek');g.from_pydata(v,[],f);g.update();g.materials.append(oak)
  o=bpy.data.objects.new('Fensterbank_Geschwungene Holzwange',g);bpy.context.collection.objects.link(o)
  bevel=o.modifiers.new('Rundung der Eichenkante','BEVEL');bevel.width=.013;bevel.segments=3
 paper=material('Fensterbank vergilbte Buchseiten','af9872',.88)
 for i,(w,d,h) in enumerate([(.32,.22,.042),(.30,.21,.038),(.26,.205,.033)]):
  z=.557+sum([.042,.038,.033][:i])
  for a,g,r,m in [(0,.006,0,shade),(.007,h-.014,.015,paper),(h-.006,.006,0,oak)]:
   cube('Fensterbank_Buch '+str(i),(.8+i*.014,6.10,z+a+g/2),(w-r,d-r,g),m,.002,.07*(-1)**i)
 # Small folded cloth over the front edge, limited to bench footprint.
 throw=linen.copy();throw.name='Fensterbank · warm worn wool throw'
 p=throw.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.42,.321,.233,1);p.inputs['Sheen Weight'].default_value=.21
 v=[];uv=[]
 for j in range(21):
  t=j/20
  for i in range(17):
   u=i/16; drop=max(0,(t-.64)/.36)
   x=-.86+1.23*u+.027*math.sin(9*t+5*u); y=6.06-.442*min(1,t/.64)-.016*drop
   z=.586+.012*math.sin(9*u+3*t)+.010*(1-u)-(.20+.187*math.sin(math.pi*u)**1.35)*drop**1.25
   v.append((x,y,z));uv.append((u*1.48,t*1.24))
 f=[(j*17+i,(j+1)*17+i,(j+1)*17+i+1,j*17+i+1) for j in range(20) for i in range(16)]
 g=bpy.data.meshes.new('Wool fold loft');g.from_pydata(v,[],f);g.materials.append(throw)
 layer=g.uv_layers.new(name='Wool throw UV')
 for face in g.polygons:
  face.use_smooth=True
  for j in face.loop_indices:layer.data[j].uv=uv[g.loops[j].vertex_index]
 o=bpy.data.objects.new('Fensterbank_Wollüberwurf',g);bpy.context.collection.objects.link(o)
 mod=o.modifiers.new('Actual fabric thickness','SOLIDIFY');mod.thickness=.006

 import random
 rng=random.Random(582)
 hair=material('Fensterbank heller naturbelassener Lammflor','c3a484',.97)
 hv=[];hf=[]
 for j in range(320):
  face=rng.choice(f);a,b,c=[v[x] for x in face[:3]]
  A=rng.random();B=rng.random()*(1-A);C=1-A-B
  px,py,pz=[A*a[i]+B*b[i]+C*c[i] for i in range(3)]
  l=rng.uniform(.012,.026);r=rng.uniform(.0017,.0037);k=len(hv)
  hv.extend([(px-r,py,pz),(px+r,py,pz),(px+rng.uniform(-.009,.012),max(5.59,py+rng.uniform(-.014,.009)),pz+l)])
  hf.append((k,k+1,k+2))
 m=bpy.data.meshes.new('Packed wool geometry');m.from_pydata(hv,[],hf);m.materials.append(hair)
 ob=bpy.data.objects.new('Fensterbank_Wollhaar transportables Mesh',m);bpy.context.collection.objects.link(ob)

"""A continuous curved slipper-chair silhouette from the provided chair reference."""
import math,bpy,bmesh
from pathlib import Path
from mathutils import Vector
from room_helpers import material,cube
def build():
 cx,cy=1.30,4.80
 bank=Path(__file__).resolve().parents[2]/'federfuchs-rebuild'/'visual-nook'/'material-bank'
 leather=material('Sessel | patiniertes Kastanienleder','874d32',.71); pipe=material('Sessel | dunkler Lederkeder','56301e',.70)
 thread=material('Sessel | gealterter Sattlerfaden','ad7452',.84); brass=material('Sessel | alte Messingnägel','a77534',.53,.67)
 feet=material('Sessel | gebräunte Eichenbeine','54301d',.56)
 n=leather.node_tree.nodes;l=leather.node_tree.links;p=n.get('Principled BSDF')
 for file,k in [('brown_leather-normal.png','Normal'),('brown_leather-roughness.jpg','Roughness')]:
  t=n.new('ShaderNodeTexImage');t.image=bpy.data.images.load(str(bank/file),check_existing=True);t.image.colorspace_settings.name='Non-Color'
  if k=='Normal':
   m=n.new('ShaderNodeNormalMap');m.inputs['Strength'].default_value=.40;l.new(t.outputs['Color'],m.inputs['Color']);l.new(m.outputs['Normal'],p.inputs[k])
  else:l.new(t.outputs['Color'],p.inputs[k])
 def mesh(label,verts,faces,mat,uv=None):
  name='Lesesessel '+label;g=bpy.data.meshes.new(name);g.from_pydata(verts,[],faces);g.update()
  if uv:
   layer=g.uv_layers.new(name='Sattler UV')
   for loop in g.loops:layer.data[loop.index].uv=uv[loop.vertex_index]
  bm=bmesh.new();bm.from_mesh(g);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(g);bm.free()
  for p in g.polygons:p.use_smooth=True
  o=bpy.data.objects.new(name,g);bpy.context.collection.objects.link(o);o.location=(cx,cy,0);g.materials.append(mat);return o
 def shell(u,t,outer=False):
  w=abs(u)**5; width=(.276+.008*math.sin(math.pi*t)-.010*t**4)
  y=-.157-.105*t+.365*w*(1-t)**2.4+.018*math.sin(math.pi*t)
  z=.375+(.653-.041*abs(u)**6)*t+.041*w*(1-t)**2
  if outer:y-=.038+.009*math.sin(math.pi*t)
  else:y-=.0028*sum(math.exp(-((u-a)/.021)**2) for a in [-.47,0,.47])*math.sin(math.pi*t)**.34
  return (u*width,y,z)
 U,V=40,28; stride=U+1;layer=stride*(V+1)
 a=[shell(2*i/U-1,j/V,o) for o in [False,True] for j in range(V+1) for i in range(U+1)]
 uv=[(i/U*1.72+(1.8 if o else 0),j/V*1.86) for o in [False,True] for j in range(V+1) for i in range(U+1)]
 f=[]
 for off in [0,layer]:
  for j in range(V):
   for i in range(U):
    z=off+j*stride+i;face=(z,z+1,z+stride+1,z+stride);f.append(face if off==0 else face[::-1])
 peri=list(range(U+1))+[j*stride+U for j in range(1,V+1)]+[V*stride+i for i in range(U-1,-1,-1)]+[j*stride for j in range(V-1,0,-1)]
 for p,q in zip(peri,peri[1:]+peri[:1]):f.append((p,q,q+layer,p+layer))
 mesh('gewölbte zusammenhängende Lederschale',a,f,leather,uv)
 def sp(v):return math.copysign(abs(v)**.34,v)
 def seat(i,n,rx,ry,z):
  t=math.tau*i/n;return(rx*sp(math.cos(t)),.032+ry*sp(math.sin(t)),z)
 N=64;pro=[(.248,.229,.374),(.273,.254,.390),(.280,.257,.445),(.273,.251,.482),(.247,.226,.510),(.153,.145,.529)]
 vs=[seat(i,N,*p) for p in pro for i in range(N)]
 fs=[(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i) for j in range(len(pro)-1) for i in range(N)]
 fs.extend([tuple(reversed(range(N))),tuple((len(pro)-1)*N+i for i in range(N))]);mesh('dicker gewölbter Leder-Sitz',vs,fs,leather,[(x/.36,(y+z*.55)/.36) for x,y,z in vs])
 def tube(arr,idx,path,r,closed=False):
  start=len(arr);k=8;n=len(path)
  for i,q in enumerate(path):
   a,b=Vector(path[(i-1)%n if closed else max(0,i-1)]),Vector(path[(i+1)%n if closed else min(n-1,i+1)])
   t=(b-a).normalized(); ref=Vector((0,0,1) if abs(t.z)<.88 else (0,1,0));u=t.cross(ref).normalized();v=t.cross(u)
   arr.extend(tuple(Vector(q)+r*(math.cos(s*math.tau/k)*u+math.sin(s*math.tau/k)*v)) for s in range(k))
  for i in range(n if closed else n-1):
   for j in range(k):idx.append((start+i*k+j,start+i*k+(j+1)%k,start+((i+1)%n)*k+(j+1)%k,start+((i+1)%n)*k+j))
 arr=[];ix=[]
 for side in [-1,1]:tube(arr,ix,[shell(side,i/36) for i in range(37)],.0036)
 tube(arr,ix,[shell(2*i/48-1,1) for i in range(49)],.0036)
 tube(arr,ix,[seat(i,N,.273,.251,.485) for i in range(N)],.0024,True)
 mesh('ruhiger dunkler Keder',arr,ix,pipe)
 arr=[];ix=[]
 for u in [-.47,0,.47]:
  for j in range(23):
   t=.22+j*.032;a=shell(u,t);b=shell(u,t+.017)
   tube(arr,ix,[(a[0],a[1]+.0014,a[2]),(b[0],b[1]+.0014,b[2])],.0009)
 mesh('drei senkrechte Sattlernahtspuren',arr,ix,thread)
 arr=[];ix=[]
 def tack(x,y,z,r=.0053):
  k=len(arr);arr.extend([(x+r*math.cos(i*math.tau/8),y+r*math.sin(i*math.tau/8),z) for i in range(8)]);arr.extend([(x,y,z-r*.76),(x,y,z+r*.76)])
  for i in range(8):ix.extend([(k+i,k+(i+1)%8,k+9),(k+(i+1)%8,k+i,k+8)])
 for side in [-1,1]:
  for j in range(32):
   x,y,z=shell(side,.038+j*.029);tack(x+side*.0025,y-.029,z)
 for i in range(40):
  x,y,z=seat(i,40,.274,.255,.391)
  if y>-.12:tack(x,y,z)
 mesh('umlaufende kleine Messingnägel',arr,ix,brass)
 arr=[];ix=[]
 for sx in [-1,1]:
  for sy in [-1,1]:
   rows=[(0,.014),(.045,.015),(.052,.017),(.066,.017),(.094,.018),(.274,.027),(.285,.034),(.296,.034),(.310,.028),(.326,.031),(.336,.035),(.351,.030),(.383,.031)] if sy>0 else [(0,.014),(.064,.015),(.20,.022),(.31,.027),(.384,.028)]
   off=len(arr);N=16
   for z,r in rows:
    q=1-z/.385;x=sx*(.217+.036*q);y=sy*(.179+.068*q)
    arr.extend((x+r*math.cos(j*math.tau/N),y+r*math.sin(j*math.tau/N),z) for j in range(N))
   for i in range(len(rows)-1):
    for j in range(N):ix.append((off+i*N+j,off+i*N+(j+1)%N,off+(i+1)*N+(j+1)%N,off+(i+1)*N+j))
   ix.extend([tuple(off+j for j in range(N-1,-1,-1)),tuple(off+(len(rows)-1)*N+j for j in range(N))])
 mesh('vier gebeizte Beine mit Drechselringen',arr,ix,feet)

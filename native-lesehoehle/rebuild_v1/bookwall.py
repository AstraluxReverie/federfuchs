"""Batched new walnut bookwall with dense deterministic physical book models."""
import bpy,math,random
from room_helpers import material,cube,rod
def grain(mesh,mat,key):
 uv=mesh.uv_layers.new(name='WoodgrainUV')
 for f in mesh.polygons:
  bi=(f.vertices[0]//8)*8;vs=[mesh.vertices[i].co for i in range(bi,bi+8)]
  dims=[max(v[a] for v in vs)-min(v[a] for v in vs) for a in range(3)]
  ax=max(range(3),key=lambda a:abs(f.normal[a]))
  a,b=((1,2),(0,2),(0,1))[ax]
  if dims[a]>dims[b]:a,b=b,a
  for i in f.loop_indices:
   p=mesh.vertices[mesh.loops[i].vertex_index].co;phase=(bi//8)*.173618
   uv.data[i].uv=(p[a]*1.86+phase,p[b]*.54+phase*.21)
 w,h=128,256
 im=bpy.data.images.new('Warm waxed walnut '+key,w,h,alpha=False)
 col=(.298,.160,.084) if key=='walnut' else (.374,.210,.107)
 val=[]
 for j in range(h):
  y=j/h*math.tau
  for i in range(w):
   x=i/w*math.tau;q=x+.032*math.sin(2*y+.5*math.sin(x))+.017*math.sin(5*y+3*x)
   k=.92+.094*math.sin(27*q+.8*math.sin(4*x))+.047*math.sin(61*q+1.6*math.cos(3*x))+.08*math.sin(4*x)-.091*max(0,math.cos(19*q))**21
   patch=max(0.,math.cos(3*x+math.sin(2*y)))**7
   k=max(.61,min(1.11,k*(.973+.055*math.sin(3*x+2*y))+.036*math.sin(7*x+2*y)+.027*math.cos(17*x-5*y)+.045*patch))
   val.extend((col[0]*k,col[1]*k,col[2]*k,1.))
 im.pixels.foreach_set(val);im.update();im.pack()
 nodes=mat.node_tree.nodes;t=nodes.new('ShaderNodeTexImage');t.image=im
 mat.node_tree.links.new(t.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
def build():
 rng=random.Random(4373)
 mats={n:material('Bookwall '+n,c,.63,.63 if n=='brass' else 0) for n,c in {
 'walnut':'4f2c1a','edge':'694128','dark':'2d1d15','paper':'a38b67','brass':'a97d42',
 'red':'733b30','oxide':'89461e','olive':'5c5b33','blue':'3b4a49','caramel':'80563d','brown':'53392b','ink':'334333','wine':'66383c'
 }.items()}
 groups={}
 def batch(n,x,y,z,dx,dy,dz,lean=0):
  v,f=groups.setdefault(n,([],[]));k=len(v);c,s=math.cos(lean),math.sin(lean)
  a,b,d=dx/2,dy/2,dz/2
  v.extend((x+xx,y+yy*c-zz*s,z+yy*s+zz*c) for xx,yy,zz in [(-a,-b,-d),(a,-b,-d),(a,b,-d),(-a,b,-d),(-a,-b,d),(a,-b,d),(a,b,d),(-a,b,d)])
  f.extend(tuple(k+j for j in i) for i in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)])
 span=6.06;start=.13;w=span/4
 for z,h in [(0.088,.16),(.575,.055),(3.48,.082),(3.55,.064),(3.604,.035)]:
  batch('edge',-3.157,3.16,z,.315,span,h)
 for z,dx,dz in [(3.443,.350,.033),(3.498,.391,.046),(3.556,.350,.033),(3.610,.386,.033)]:
  batch('edge',-3.126,3.16,z,dx,span,dz)
 for i in range(5):
  y=min(6.158,max(.172,start+i*w));batch('walnut',-3.165,y,1.79,.31,.06,3.40)
  batch('edge',-3.008,y,1.844,.025,.081,3.49)
  for side in (-1,1):batch('dark',-2.992,y+side*.025,1.945,.005,.009,2.77)
  cy=min(6.139,max(.189,y))
  for z in [.616,3.319,3.408]:batch('edge',-2.985,cy,z,.041,.117,.052)
 for bay in range(4):
  y=start+(bay+.5)*w; width=w-.075
  batch('dark',-3.319,y,1.81,.024,width,3.44)
  for side in (-1,1):
   q=y+side*width*.248
   batch('walnut',-3.01,q,.325,.061,width*.48,.402)
   batch('edge',-2.973,q,.325,.014,width*.405,.331)
   panel=width*.405
   batch('dark',-2.964,q,.328,.004,panel-.045,.272)
   batch('walnut',-2.959,q,.328,.009,panel-.072,.242)
   for a in (-1,1):
    batch('edge',-2.955,q+a*(panel*.50-.012),.328,.009,.017,.302)
    batch('edge',-2.955,q,.328+a*.141,.009,panel-.033,.019)
   batch('brass',-2.952,y+.052*side,.35,.026,.025,.024)
  for row,z in enumerate([.622,1.08,1.54,2.,2.46,2.92,3.22]):
   batch('walnut',-3.168,y,z-.024,.315,width,.048)
   batch('edge',-3.005,y,z-.019,.023,width,.035)
   cur,end=y-width/2+.011,y+width/2-.012
   if bay==0 and row==2:cur+=.24
   if (bay+2*row)%6==3:cur+=.10;end-=.07
   if (bay*3+row)%7==1:
    for i,k in enumerate(['caramel','wine','ink']):
     batch(k,-3.169,cur+.08,z+.018+i*.029,.169,.153,.025)
     batch('paper',-3.081,cur+.08,z+.018+i*.029,.005,.14,.012)
    cur+=.19
   if (bay,row)==(3,2):
    ycard=cur+.098
    batch('dark',-3.094,ycard,z+.115,.037,.174,.218)
    batch('paper',-3.072,ycard,z+.115,.007,.123,.155)
    batch('ink',-3.066,ycard+.017,z+.105,.006,.054,.069,-.12)
    for side in (-1,1):
     batch('edge',-3.060,ycard+side*.082,z+.115,.015,.013,.222)
     batch('edge',-3.060,ycard,z+.115+side*.104,.015,.171,.014)
    cur+=.205
   while cur<end-.036:
    u=min(end-cur,rng.uniform(.028,.073)); h=min(3.43-z,rng.uniform(.13,.36)); dep=rng.uniform(.115,.19)
    px=max(-3.125,-3.092-.041*rng.random()); py=cur+u/2; tilt=rng.choice([0,0,0,-.055,.046]);k=rng.choice(['red','oxide','olive','blue','caramel','brown','ink','wine'])
    batch('paper',px-dep/2,py,z+h*.50,dep-.021,u*.76,h*.91,tilt)
    batch(k,px-.007,py,z+h*.50,.030,u*.94,h,tilt)
    for side in (-1,1):batch(k,px-dep*.49,py+side*u*.43,z+h*.50,dep,.006,h,tilt)
    for band in [.19,.76]:
     if u>.035:batch('brass',px+.01,py,z+h*band,.004,u*.65,.005,tilt)
    cur+=u+rng.uniform(.004,.012)
 for n,(v,f) in groups.items():
  g=bpy.data.meshes.new(n);g.from_pydata(v,[],f);g.update();g.materials.append(mats[n])
  if n in ('walnut','edge'):grain(g,mats[n],n)
  o=bpy.data.objects.new('Bookshelf · '+n,g);bpy.context.collection.objects.link(o)
 for y in [.29,1.29,2.52,3.79,4.52,5.51,6.03]:
  cube('Reclaimed brass saddle',(-2.992,y,2.861),(.055,.058,.044),mats['brass'],.004)
  cube('Darkened brass screws',(-2.961,y,2.861),(.011,.013,.014),mats['dark'],.002)
 rod('Brass ladder rail',(-2.975,.23,2.861),(-2.975,6.105,2.861),.012,mats['brass'])
 for y in [5.2325,5.6325]:
  cube('Aged ladder shoe',(-2.928,y,.085),(.040,.068,.036),mats['dark'],.002)
  rod('Walnut ladder stile',(-2.925,y,.098),(-2.962,y,2.987),.023,mats['edge'])
 for i in range(10):
  z=.30+i*.26;cube('Walnut ladder rung',(-2.925-.037*(z-.10)/2.89,5.4325,z),(.047,.435,.047),mats['walnut'],.006)
 for i in range(3):
  bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=6,location=(-3.10,.32,1.704),major_radius=.118,minor_radius=.005,rotation=(i*.84,i*.79,0))
  bpy.context.object.name='Brass armillary sphere';bpy.context.object.data.materials.append(mats['brass'])

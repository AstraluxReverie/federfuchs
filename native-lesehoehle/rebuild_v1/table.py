"""New iron-edged oak table and a fine brass side table for the reference arrangement."""
import bpy,math,random
from array import array
from room_helpers import material,cube,sphere,rod
def portable_top_finish(mat,ordinal):
 mat=mat.copy(); mat.name+=' · worn grain'
 p=mat.node_tree.nodes.get('Principled BSDF');base=tuple(p.inputs['Base Color'].default_value[:3]);side=96
 im=bpy.data.images.new('FFF_TableOak_Derived_%d'%ordinal,width=side,height=side,alpha=False)
 im.colorspace_settings.name='Linear Rec.709'; data=array('f')
 for y in range(side):
  v=y/(side-1)
  for x in range(side):
   u=x/(side-1);flow=u+.025*math.sin(v*11+ordinal)+.012*math.sin(v*29+ordinal)
   k=1+.13*math.sin(163*flow+ordinal)+.07*math.sin(487*flow+.4*v)+.06*math.sin(757*flow+1.9*v)
   k+=.19*max(0,1-min(u,1-u)*19)**2
   data.extend((min(1,base[0]*k),min(1,base[1]*k),min(1,base[2]*k),1.))
 im.pixels.foreach_set(data);im.update();im.pack()
 t=mat.node_tree.nodes.new('ShaderNodeTexImage');t.image=im
 mat.node_tree.links.new(t.outputs['Color'],p.inputs['Base Color'])
 return mat
def align(o):
 uv=o.data.uv_layers.active
 if uv is None: return
 for p in o.data.polygons:
  if abs(p.normal.z)<.90:continue
  for i in p.loop_indices:
   x,y,_=o.data.vertices[o.data.loops[i].vertex_index].co
   uv.data[i].uv=(.5+x/.204,.5+y/1.60)
def build():
 rng=random.Random(2113)
 oak=[material('Reclaimed table oak '+str(i),c,.64) for i,c in enumerate(['4d2b19','653d23','72492c','714625','583218'])]
 iron=material('Black handmade iron','332c27',.55,.73)
 brass=material('Worn brass tray','9d7230',.41,.7)
 page=material('Yellowed paper','a8916f',.92)
 leather=[material('Tanned book '+str(i),c,.74) for i,c in enumerate(['592622','634d32','324238','804426'])]
 china=material('Dark glazed coffee cup','261918',.35)
 wine=material('Winter berries','a6292d',.55)
 moss=material('Side table ivy','44592b',.77)
 def cyl(n,p,r,d,m):
  return rod(n,(p[0],p[1],p[2]-d/2),(p[0],p[1],p[2]+d/2),r,m)
 def book(x,y,z,w,l,m,angle):
  for dz,h,a in [(0,.008,m),(.018,.031,page),(.034,.009,m)]:
   cube('Bound book',(x,y,z+dz),(w-(.018 if a==page else 0),l,h),a,.002,angle)
 for i,m in enumerate(oak):
  align(cube('Oak tabletop board',(.05+(i-2)*.209,2.55,.455),(.204,1.58+rng.uniform(-.012,.01),.050),portable_top_finish(m,i),.008))
  cube('Oak lower shelf',(.05+(i-2)*.183,2.55,.107),(.179,1.33,.038),m,.003)
 for x in [-.40,.50]:
  for y in [1.86,3.24]:
   cube('Old table leg',(x,y,.227),(.103,.10,.45),oak[0],.014)
   cube('Iron corner shoes',(x,y,.44),(.147,.149,.106),iron,.009)
   for xx in [-.045,.045]:cyl('Forged rivet',(x+xx,y,.496),.012,.008,brass)
   sx=-1 if x<0 else 1;sy=-1 if y<2.55 else 1
   cube('Dark lower forged leg strap',(x,y,.113),(.116,.113,.055),iron,.003)
   cube('Thin forged foot cuff',(x,y,.020),(.111,.108,.031),iron,.003)
   for zz,off in ((.443,.064),(.113,.052)):
    sphere('Brass stud on front strap',(x,y+sy*off,zz),(.009,.005,.009),brass)
    sphere('Brass stud on outside leg strap',(x+sx*off,y,zz),(.005,.009,.009),brass)
  cube('Oak long table brace',(x,2.55,.367),(.064,1.39,.09),oak[0],.006)
 for y in [1.86,3.24]:cube('Oak short table brace',(.05,y,.369),(.865,.065,.09),oak[0],.006)
 for i,m in enumerate(leather[:3]):book(-.16,2.30,.135+i*.042,.32-i*.026,.26,m,.16-i*.072)
 chest=material('Worn brown leather travel chest','662d18',.63)
 cube('Lower shelf leather chest',(.294,2.45,.199),(.350,.340,.130),chest,.012)
 cube('Separate rounded chest lid',(.294,2.45,.288),(.354,.344,.046),chest,.010)
 cube('Small brass box closure',(.294,2.277,.237),(.038,.013,.047),brass,.004)
 book(-.17,2.325,.485,.32,.24,leather[2],.14);book(-.16,2.326,.531,.27,.20,leather[0],-.08)
 def lathe(n,x,y,profile,mat,segments=32):
  vs=[(x+r*math.cos(i*math.tau/segments),y+r*math.sin(i*math.tau/segments),z) for r,z in profile for i in range(segments)]
  fs=[(j*segments+i,j*segments+(i+1)%segments,(j+1)*segments+(i+1)%segments,(j+1)*segments+i) for j in range(len(profile)-1) for i in range(segments)]
  fs+=[tuple(range(segments-1,-1,-1)),tuple((len(profile)-1)*segments+i for i in range(segments))]
  me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update()
  ob=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(ob);ob.data.materials.append(mat)
  for face in me.polygons:face.use_smooth=len(face.vertices)==4
 def grip(n,points,mat):
  cr=bpy.data.curves.new(n,'CURVE');cr.dimensions='3D';cr.resolution_u=12;cr.bevel_depth=.0065;cr.bevel_resolution=3;cr.use_fill_caps=True
  sp=cr.splines.new('BEZIER');sp.bezier_points.add(len(points)-1)
  for q,v in zip(sp.bezier_points,points):q.co=v;q.handle_left_type='AUTO';q.handle_right_type='AUTO'
  o=bpy.data.objects.new(n,cr);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
  bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH')
 cup_profile=[(.043,.570),(.049,.575),(.052,.600),(.055,.638),(.056,.667),(.055,.673),(.051,.674),(.049,.671),(.049,.662),(.048,.631),(.044,.593),(.037,.583),(.008,.580)]
 lathe('Hollow hand-glazed ceramic mug',-.17,2.32,cup_profile,china)
 grip('Attached ceramic mug handle',[(-.218,2.32,.651),(-.249,2.32,.649),(-.271,2.32,.627),(-.262,2.32,.600),(-.221,2.32,.595)],china)
 coffee=material('Coffee sitting below the glazed rim','31211a',.31)
 cyl('Visible coffee surface below real lip',(-.17,2.32,.650),.048,.002,coffee)
 rust=material('Fox mark · burnt orange glaze','c0642c',.48)
 cream=material('Fox mark · cream glaze','d9c6a9',.48)
 def mark(n,points,m,offset):
  coords=[(-.17+x,2.32-math.sqrt(max(0,.054**2-x*x))-offset,.619+z) for x,z in points]
  me=bpy.data.meshes.new(n);me.from_pydata(coords,[],[tuple(range(len(coords)))]);me.update()
  o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);o.data.materials.append(m)
 mark('Orange fox ears',[(-.022,.021),(-.012,.013),(.012,.013),(.022,.021),(.020,.006),(.014,-.003),(0,-.013),(-.014,-.003),(-.020,.006)],rust,.0016)
 mark('Cream fox cheeks',[(-.016,.002),(-.007,-.001),(0,-.007),(.007,-.001),(.016,.002),(.012,-.007),(0,-.016),(-.012,-.007)],cream,.0020)
 for x,z in [(-.007,.003),(.007,.003),(0,-.008)]:
  sphere('Fine dark fox face mark',(-.17+x,2.32-math.sqrt(.054**2-x*x)-.0024,.619+z),(.0017,.0008,.0014),china)
 def rim(n,center,r,wire,m):
  bpy.ops.mesh.primitive_torus_add(major_segments=28,minor_segments=6,location=center,major_radius=r,minor_radius=wire)
  o=bpy.context.object;o.name=n;o.data.materials.append(m)
 lathe('High-sided round solid brass tray',.24,2.82,[(.001,.484),(.179,.484),(.195,.491),(.196,.526),(.193,.540),(.188,.540),(.185,.530),(.185,.505),(.174,.500),(.001,.500)],brass,48)
 rim('Small rolled edge of high brass tray',(.24,2.82,.540),.191,.0035,brass)
 candle=material('Warm beeswax','c6a575',.82)
 amber=material('Amber glass shoulder bottle','8a4621',.23,.08)
 amber.node_tree.nodes.get('Principled BSDF').inputs['Transmission Weight'].default_value=.23
 votive=material('Clear glass votive wall','ded6be',.25,.04)
 votive.node_tree.nodes.get('Principled BSDF').inputs['Transmission Weight'].default_value=.54
 flame=material('Very small warm candle flame','e6a650',.44)
 p_flame=flame.node_tree.nodes.get('Principled BSDF');p_flame.inputs['Emission Color'].default_value=(1.,.32,.068,1.);p_flame.inputs['Emission Strength'].default_value=1.35
 for x,y,r,h,wall in [(.331,2.834,.038,.075,votive),(.275,2.709,.035,.046,amber)]:
  z=.501+h
  lathe('Hollow individual votive glass',x,y,[(.010,.501),(r-.004,.501),(r,.506),(r,z),(r-.003,z),(r-.004,.508),(.010,.508)],wall,32)
  cyl('Beeswax isolated within glass',(x,y,.506+h*.35),r-.005,h*.70,candle)
  k=.506+h*.70
  cyl('Votive wick',(x,y,k+.003),.0014,.006,iron)
  lathe('Tiny visible votive flame',x,y,[(.0006,k+.005),(.0023,k+.010),(.0027,k+.015),(.0015,k+.020),(.0002,k+.025)],flame,12)
 lathe('Amber shoulder bottle and open glass lip',.205,2.858,[(.014,.502),(.052,.502),(.061,.509),(.062,.570),(.060,.609),(.050,.632),(.034,.642),(.030,.656),(.034,.663),(.034,.668),(.027,.669),(.026,.658),(.026,.638),(.010,.625)],amber,36)
 # Deliberately model only ten thick core branches, merge the small berry surfaces to one object.
 from mathutils import Vector
 pts=[]
 for i in range(10):
  a=i*2.39996;spread=.084+.049*(i%4)/3
  start=Vector((.205,2.858,.642));end=start+Vector((math.cos(a)*spread,math.sin(a)*spread,.195+rng.uniform(-.015,.085)))
  rod('Rooted bouquet branch',start,end,.0022,oak[0]);pts.append((end,.007))
  for j in range(7):
   t=.34+j*.09;v=start.lerp(end,t);q=a+(1 if j%2 else -1)*1.3
   tip=v+Vector((math.cos(q)*.017,math.sin(q)*.017,.014))
   if j%2==0:rod('Attached fine berry stem',v,tip,.0008,oak[0])
   pts.append((tip,.0055+rng.random()*.002))
 vs=[];fs=[]
 for p,r in pts:
  u=len(vs); vs.extend(tuple(p+Vector(d)*r) for d in [(1,0,0),(0,1,0),(-1,0,0),(0,-1,0),(0,0,1),(0,0,-1)])
  fs.extend((u+i,u+(i+1)%4,u+4) for i in range(4));fs.extend((u+(i+1)%4,u+i,u+5) for i in range(4))
 berry=material('Deep crimson polished winter berries','a01d22',.31)
 me=bpy.data.meshes.new('Eighty attached winter berries');me.from_pydata(vs,[],fs);me.update()
 o=bpy.data.objects.new('Dense bouquet of red berries',me);bpy.context.collection.objects.link(o);o.data.materials.append(berry)
 for q in me.polygons:q.use_smooth=True
 cyl('Brass side table',(-2.05,.70,.505),.225,.027,brass)
 rim('Fine raised brass lip',(-2.05,.70,.521),.219,.004,brass)
 rim('Ring between thin side table legs',(-2.05,.70,.042),.190,.004,brass)
 for i in range(3):
  a=i*math.tau/3
  x,y=-2.05+.19*math.cos(a),.70+.19*math.sin(a)
  rod('Fine side table leg',(x,y,.012),(x,y,.49),.008,brass)
 cyl('Ivy pot',(-2.12,.73,.573),.08,.109,leather[1])
 for i in range(23):
  a=i*2.4;r=.035+(i%7)*.021
  sphere('Side ivy leaf',(-2.12+math.cos(a)*r,.73+math.sin(a)*r,.635+.023*(i%4)),(.035,.025,.014),moss)
 for i in range(12):
  sphere('Trailing ivy',(-2.22,.58+.03*math.sin(i*.68),.618-i*.035),(.028,.024,.016),moss)
 book(-1.984,.64,.522,.11,.13,leather[0],.19)
 amber=material('Honey amber candle sleeve','b47a3e',.31,.04)
 cyl('Amber candle glass',(-1.98,.65,.59),.028,.065,amber)
 cyl('Visible honey wax inside glass',(-1.98,.65,.623),.023,.004,candle)
 rim('Amber sleeve rolled lip',(-1.98,.65,.626),.025,.003,amber)
 cyl('Dark wick in side table candle',(-1.98,.65,.629),.0017,.008,iron)

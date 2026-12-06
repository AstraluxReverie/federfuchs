"""New circular window millwork, padded bench and reading furniture."""
import bpy,math
from room_helpers import material,cube,sphere,rod
def build():
 oak=material('Window waxed aged oak','694121',.54)
 edging=material('Window rounded edge','935c34',.60)
 shade=material('Window dark wooden join','3c2618',.74)
 linen=material('Bench warm linen','9a8067',.93)
 wine=material('Bench dark merlot cushion','603140',.9)
 moss=material('Bench olive cushion','676445',.92)
 leather=material('Reading chair rich leather','77452d',.58)
 brass=material('Reading table old brass','916535',.55,.70)
 def ring(name,profile,m):
  n=96;v=[(-.12+r*math.cos(i*math.tau/n),y,2.01+r*math.sin(i*math.tau/n)) for r,y in profile for i in range(n)]
  f=[(j*n+i,j*n+(i+1)%n,((j+1)%len(profile))*n+(i+1)%n,((j+1)%len(profile))*n+i) for j in range(len(profile)) for i in range(n)]
  g=bpy.data.meshes.new(name);g.from_pydata(v,[],f);g.materials.append(m)
  o=bpy.data.objects.new(name,g);bpy.context.collection.objects.link(o)
 ring('Rundfenster_Eichenlaibung',[(1.64,6.42),(1.64,6.22),(1.72,6.22),(1.80,6.27),(1.86,6.35),(1.86,6.43)],oak)
 ring('Rundfenster_dunkle_Innenlaibung',[(1.638,6.395),(1.638,6.638),(1.654,6.638),(1.654,6.395)],shade)
 ring('Rundfenster_äußerer_Wulst',[(1.76,6.30),(1.775,6.25),(1.815,6.245),(1.85,6.269),(1.858,6.34),(1.825,6.35)],edging)
 cube('Rundfenster_Kreuz horizontal',(-.12,6.29,2.01),(3.28,.116,.093),oak,.014)
 for i,z in enumerate([1.170,2.850]):
  cube('Rundfenster_Kreuz senkrecht '+str(i),(-.12,6.293,z),(.091,.118,1.596),oak,.014)
 from bench_profile import build_bench
 build_bench(oak,edging,shade,linen,wine)
 for n,x,z,m in [('Bordeaux',-.94,.682,wine),('Moos',-.65,.65,moss),('Leinen',-.34,.649,linen)]:
  o=cube('Fensterbank_Kissen '+n,(x,6.10,z),(.46,.19,.39),m,.077);o.rotation_euler.x=.20;o.rotation_euler.y=.15*x
 from reader_chair_v2 import build as build_reader_chair
 build_reader_chair()
 for i in range(3):
  a=i*math.tau/3+.22
  rod('Runder Lesetisch Bein',(1.31+.207*math.cos(a),5.61+.207*math.sin(a),.019),(1.31+.143*math.cos(a),5.61+.143*math.sin(a),.61),.023,oak)
 rod('Runder Lesetisch',(1.31,5.61,.62),(1.31,5.61,.664),.244,brass)
 for i,m in enumerate([shade,wine,oak]):cube('Buch auf Lesetisch',(1.34,5.60,.682+i*.025),(.23-i*.02,.16,.025),m,.003,.12*i)

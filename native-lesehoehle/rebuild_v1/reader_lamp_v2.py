"""Brass floor and table lights modeled with open shaded metal shells."""
import math,bpy
from mathutils import Vector
from room_helpers import material,rod,sphere
def build(prefix,centre,scale=1.0,facing=0.0):
 c=Vector(centre);D=Vector((math.cos(facing),math.sin(facing),0));Z=Vector((0,0,1));Q=Z.cross(D)
 def wp(x,z,l=0): return c+x*D+z*Z+l*Q
 brass=material(prefix+' poliertes gealtertes Messing','98703d',.32,.82)
 bron=material(prefix+' dunkel polierte Bronze','70502e',.38,.84)
 gold=material(prefix+' warmes Lining','dbad5e',.49,.33)
 emit=material(prefix+' warmes Glas','ffdd98',.33)
 p=emit.node_tree.nodes.get('Principled BSDF');p.inputs['Emission Color'].default_value=(1,.66,.30,1);p.inputs['Emission Strength'].default_value=1.9
 def lathe(name,ctr,axis,pr,mats,inner_start=None,n=40):
  U=Q;V=axis.cross(Q).normalized();verts=[tuple(ctr+axis*h+r*(U*math.cos(j*math.tau/n)+V*math.sin(j*math.tau/n))) for r,h in pr for j in range(n)]
  faces=[(i*n+j,i*n+(j+1)%n,((i+1)%len(pr))*n+(j+1)%n,((i+1)%len(pr))*n+j) for i in range(len(pr)) for j in range(n)]
  g=bpy.data.meshes.new(prefix+name);g.from_pydata(verts,[],faces);g.update()
  o=bpy.data.objects.new(prefix+name,g);bpy.context.collection.objects.link(o)
  for m in mats:g.materials.append(m)
  for p in g.polygons:
   p.use_smooth=True
   if inner_start is not None and p.index//n>=inner_start:p.material_index=1
 s=float(scale);mini=s<.50
 base_r=.173*s if not mini else .081*s/.28
 base_h=.069*s if not mini else .032*s/.28
 stem_r=.0092*s if not mini else .0061*s/.28
 shade_r=.171*s if not mini else .095*s/.28
 shade_h=(.154*s if not mini else .083*s/.28)
 z0=(1.424*s if not mini else .342*s/.28);rise=(.283*s if not mini else .139*s/.28)
 reach=(.291*s if not mini else .143*s/.28)
 lathe(' gedrehter Standfuß',c,Z,[(base_r*.87,.001),(base_r*.97,.001),(base_r,base_h*.19),(base_r,base_h*.37),(.98*base_r,base_h*.44),(.87*base_r,base_h*.51),(.77*base_r,base_h*.66),(.40*base_r,base_h*.80),(.25*base_r,base_h*.91),(.11*base_r,base_h),(.025*base_r,base_h)], [brass])
 path=[wp(0,base_h*.83),wp(0,z0)]+[wp(reach*(1-math.cos(a)),z0+rise*math.sin(a)) for a in [math.pi*i/64 for i in range(1,33)]]
 n=12;verts=[]
 for i,q in enumerate(path):
  d=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized();v=d.cross(Q)
  verts += [tuple(q+stem_r*(Q*math.cos(j*math.tau/n)+v*math.sin(j*math.tau/n))) for j in range(n)]
 fs=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(path)-1) for j in range(n)]
 g=bpy.data.meshes.new(prefix+' Schwanenhals');g.from_pydata(verts,[],fs);g.update();o=bpy.data.objects.new(prefix+' gegossener Schwanenhals',g);bpy.context.collection.objects.link(o);g.materials.append(brass)
 for p in g.polygons:p.use_smooth=True
 collar=[(.90*stem_r,0),(1.54*stem_r,0),(1.88*stem_r,stem_r*.35),(1.70*stem_r,stem_r*1.14),(1.12*stem_r,stem_r*1.43)]
 for u in ([base_h*.97,.96*s,.98*s] if not mini else [base_h*.91]):lathe(' gezogene Manschette',wp(0,u),Z,collar,[brass],n=24)
 joint=path[-1];axis=(-D*.205+Z).normalized();rim=joint-axis*(shade_h+stem_r*3.1)
 profile=[(shade_r*math.cos(a),shade_h*math.sin(a)) for a in [math.pi*i/44 for i in range(21)]]
 rmin=shade_r*.12;profile += [(rmin,shade_h*.989)]
 inner=[(max(rmin*.96,r-stem_r*.42),max(.002*s,h-stem_r*.40)) for r,h in reversed(profile)]
 lathe(' offener Bronzekuppelschirm',rim,axis,profile+inner,[bron,gold],inner_start=len(profile),n=48)
 lathe(' fein gerollter Schirmrand',rim,axis,[(shade_r-stem_r*.43,0),(shade_r+.0012*s,-.0012*s),(shade_r+stem_r*.26,.0020*s),(shade_r-stem_r*.27,.0040*s)],[brass],n=48)
 lathe(' gewindeter Gelenkkragen',rim+axis*(shade_h*.94),axis,[(stem_r,.0),(stem_r*2.35,.0),(stem_r*2.40,stem_r*.64),(stem_r*1.98,stem_r*.84),(stem_r*1.97,stem_r*2.43),(stem_r*1.47,stem_r*3.55),(stem_r*.81,stem_r*3.55)],[brass],n=24)
 bulb=rim+axis*(shade_h*.35);sphere(prefix+' sichtbare Birne',bulb,(shade_r*.20,shade_r*.20,shade_r*.19),emit)
 return dict(bulb_xyz=tuple(bulb),aim_xyz=tuple(bulb-axis*(.9 if not mini else .40)),base_radius=base_r)

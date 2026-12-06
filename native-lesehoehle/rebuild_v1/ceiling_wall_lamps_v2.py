"""Rebuilt reference pendant and brass wall sconces, metres in Blender Z-up.

Both builders return a named rim Empty. All fitted parts are children; the
renderer retains authority over illumination. No Blender Light is created.
"""
import math
import bpy
from mathutils import Vector

TAU=math.tau


def metal(name,color,roughness,metallic=.86):
    m=bpy.data.materials.get(name)
    if m is not None:return m
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    nt=m.node_tree; p=nt.nodes.get('Principled BSDF')
    p.inputs['Roughness'].default_value=roughness;p.inputs['Metallic'].default_value=metallic
    if 'Anisotropic IOR Level' in p.inputs:p.inputs['Anisotropic IOR Level'].default_value=.48
    source=nt.nodes.new('ShaderNodeTexCoord')
    stretch=nt.nodes.new('ShaderNodeVectorMath');stretch.operation='MULTIPLY';stretch.inputs[1].default_value=(2,2,24)
    nt.links.new(source.outputs['Object'],stretch.inputs[0])
    noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=44;noise.inputs['Detail'].default_value=2
    nt.links.new(stretch.outputs['Vector'],noise.inputs['Vector'])
    r=nt.nodes.new('ShaderNodeValToRGB')
    r.color_ramp.elements[0].position=.16;r.color_ramp.elements[0].color=(*(c*.59 for c in color),1)
    r.color_ramp.elements[1].position=.78;r.color_ramp.elements[1].color=(*(min(1,c*1.25) for c in color),1)
    nt.links.new(noise.outputs['Fac'],r.inputs['Fac']);nt.links.new(r.outputs['Color'],p.inputs['Base Color'])
    bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.0015;bump.inputs['Strength'].default_value=.24
    nt.links.new(noise.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs['Normal'],p.inputs['Normal'])
    return m


def plain(name, color, glow=0):
    m=bpy.data.materials.get(name)
    if m is not None:return m
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=.43
    if glow:
        p.inputs['Emission Color'].default_value=(*color,1)
        p.inputs['Emission Strength'].default_value=glow
    return m


def glass():
    name='Lampen V2 · klares bernsteinfarbenes Kolbenglas'
    m=bpy.data.materials.get(name)
    if m is not None:return m
    m=bpy.data.materials.new(name);m.diffuse_color=(.92,.76,.53,.15);m.use_nodes=True
    nt=m.node_tree;nt.nodes.clear()
    clear=nt.nodes.new('ShaderNodeBsdfTransparent')
    clear.inputs[0].default_value=(1,.974,.885,1)
    reflection=nt.nodes.new('ShaderNodeBsdfGlossy')
    reflection.inputs['Color'].default_value=(.94,.76,.50,1);reflection.inputs['Roughness'].default_value=.12
    fresnel=nt.nodes.new('ShaderNodeFresnel');fresnel.inputs[0].default_value=1.38
    blend=nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(fresnel.outputs[0],blend.inputs[0]);nt.links.new(clear.outputs[0],blend.inputs[1]);nt.links.new(reflection.outputs[0],blend.inputs[2])
    out=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(blend.outputs[0],out.inputs[0])
    if hasattr(m,'surface_render_method'):m.surface_render_method='DITHERED'
    return m


def obj(name,parent,mesh):
    o=bpy.data.objects.new(parent.name+' · '+name,mesh);bpy.context.collection.objects.link(o);o.parent=parent
    return o


def lathe(parent,name,profile,materials,*,centre=(0,0,0),sides=48,axis='z',oval=1):
    """profile (radius,height,material of following strip), closed if repeated."""
    verts=[];faces=[];slots=[]
    x,y,z=centre
    for radius,h,_ in profile:
        for i in range(sides):
            theta=TAU*i/sides
            u,v=radius*math.cos(theta),radius*math.sin(theta)
            verts.append((x+u,y+v,z+h) if axis=='z' else (x+h,y+u,z+v*oval))
    for j in range(len(profile)-1):
        for i in range(sides):
            k=(i+1)%sides
            faces.append((j*sides+i,j*sides+k,(j+1)*sides+k,(j+1)*sides+i))
            slots.append(profile[j][2])
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    o=obj(name,parent,mesh)
    for m in materials:mesh.materials.append(m)
    for p,m in zip(mesh.polygons,slots):
        p.material_index=m;p.use_smooth=True
    return o


def tube(parent,name,points,material,radius,*,closed=False,segments=3):
    curve=bpy.data.curves.new(name,'CURVE')
    curve.dimensions='3D';curve.bevel_depth=radius;curve.bevel_resolution=segments
    spline=curve.splines.new('POLY');spline.points.add(len(points)-1)
    for point,p in zip(spline.points,points):point.co=(*p,1)
    spline.use_cyclic_u=closed
    o=obj(name,parent,curve);curve.materials.append(material)
    return o


def ring(parent,name,r,z,material,radius=.006):
    return tube(parent,name,[(r*math.cos(i*TAU/64),r*math.sin(i*TAU/64),z) for i in range(64)],material,radius,closed=True)


def base(prefix,origin):
    v=tuple(float(s) for s in origin)
    if len(v)!=3 or not all(math.isfinite(s) for s in v):raise ValueError('Lamp needs a finite XYZ rim origin.')
    parent=bpy.data.objects.new(prefix,None);bpy.context.collection.objects.link(parent);parent.location=v
    parent.empty_display_size=.042
    parent['role']='Lamp shade rim; local +Z up. Renderer supplies actual light.'
    return parent


def shade(parent,r,h,outer,liner,rim):
    # Outer brass dome/back to front: dome swells near the lip rather than
    # a cone or single sheet. A continuous second surface forms the real lining.
    points=[]
    for i in range(19):
        t=i/18
        theta=.22+(math.pi/2-.22)*t
        points.append((r*math.sin(theta),h*math.cos(theta)**1.17,0))
    points[-1]=(r,0,2)
    points.append((r-.007,-.001,1))
    for i in range(18,-1,-1):
        if i==18:continue
        theta=.22+(math.pi/2-.22)*(i/18)
        points.append((r*math.sin(theta)-.006,max(0,h*math.cos(theta)**1.17-.006),1))
    points.append(points[0])
    # Exterior vertices wind inward when starting at the dome top; reverse
    # the complete profile so observed top faces point out.
    points=list(reversed(points))
    s=lathe(parent,'Bronzekuppel mit echter goldener Innenschale',points,(outer,liner,rim),sides=64)
    ring(parent,'Gerollter Messingrand',r-.001,.0,rim,.006 if r>.3 else .0045)
    return s


def bulb(parent,scale,z):
    g=glass()
    warm=plain('Lampen V2 · Glühfaden altgold',(1,.64,.22),4.4)
    warm_side=plain('Lampen V2 · zweiter warmer Glühfaden',(1,.46,.12),3.1)
    mount=plain('Lampen V2 · dunkler Sockel',(.092,.066,.048))
    center=(0,0,z)
    profile=[(.001,-.078,0),(.021,-.074,0),(.038,-.061,0),(.051,-.041,0),(.053,-.017,0),
             (.047,.010,0),(.034,.033,0),(.022,.050,0),(.020,.070,0)]
    lathe(parent,'Klarer Edison-Kolben',[(r*scale,p*scale,m) for r,p,m in profile],(g,),centre=center,sides=48)
    lathe(parent,'Keramik-Fassung',[(r*scale,p*scale,0) for r,p in
          [(.018,.056),(.024,.068),(.024,.086),(.019,.094),(.001,.094)]],(mount,),centre=center)
    for j in range(4):
        t=j*TAU/4
        c,s=math.cos(t),math.sin(t)
        path=[]
        for i in range(24):
            q=i/23
            rho=(.011+.008*math.sin(math.pi*q))*scale
            nick=(.0018*math.sin(q*math.pi*19))*scale
            path.append((c*rho-s*nick,s*rho+c*nick,z+(-.042+.084*q)*scale))
        tube(parent,'Sichtbarer geschwungener Glühfaden '+str(j+1),path,warm if not j%2 else warm_side,.0018*scale,segments=2)
    tube(parent,'Zentraler Glasträger',[(0,0,z-.064*scale),(0,0,z+.059*scale)],g,.0022*scale,segments=2)


def pendant(prefix,origin=(-.28,3.75,2.97)):
    root=base(prefix,origin)
    dark=metal('Lampen V2 · gealterte dunkle Bronze',(.148,.098,.064),.36)
    gold=metal('Lampen V2 · warme goldene Innenschale',(.63,.334,.114),.31,.72)
    edge=metal('Lampen V2 · polierter gealterter Messingrand',(.328,.176,.065),.30)
    chain=metal('Lampen V2 · geschwärzte Kette',(.082,.051,.035),.44)
    radius=.399
    shade(root,radius,.278,dark,gold,edge)
    lathe(root,'Gestufter Haubenhals',[(.085,.266,0),(.114,.273,1),(.114,.286,0),(.102,.294,0),
           (.102,.345,1),(.111,.355,1),(.097,.365,0),(.056,.374,0),(.042,.384,1),(.042,.403,0),
           (.030,.414,0),(.030,.427,0),(.012,.430,0)],(dark,edge))
    for z,r in [(.280,.108),(.352,.105),(.392,.041)]:ring(root,'Feiner Zierbandring',r,z,edge,.003)
    # Adjacent oblong links intersect each other through alternate planes;
    # depth span .066 and vertical pitch .039 prevent floating links.
    for i in range(6):
        cz=.429+i*.0375
        a=(i%2)*math.pi/2+.11
        pts=[]
        for j in range(36):
            t=TAU*j/36
            u=.014*math.cos(t)
            v=.024*math.sin(t)+.008*math.copysign(abs(math.sin(t))**.35,math.sin(t))
            pts.append((u*math.cos(a),u*math.sin(a),cz+v))
        tube(root,'Tragende Kette · Glied '+str(i+1),pts,chain,.0042,closed=True)
    # Rim 2.97 + .683 = 3.653m, contacts the specified ceiling.
    lathe(root,'Deckenrosette mit Abschlussbändern',[(.001,.603,0),(.018,.604,0),(.025,.622,0),
           (.044,.631,0),(.106,.632,1),(.118,.641,0),(.119,.668,1),
           (.114,.676,0),(.111,.683,0),(.001,.683,0)],(dark,edge))
    for z in (.642,.672):ring(root,'Messingband an Deckenrosette',.116,z,edge,.0027)
    for x in (-.071,.071):
        lathe(root,'Deckenschraubenkopf',[(.001,-.003,0),(.008,-.003,0),(.010,.001,0),(.010,.005,0),(.001,.007,0)],
              (edge,),centre=(x,0,.630),sides=18)
    bulb(root,1.30,.058)
    return root


def sconce(prefix,y):
    # The dome is at x=-2.67,z=2.78; wall plate remains x=-2.94.
    root=base(prefix,(-2.67,float(y),2.78))
    brass=metal('Lampen V2 · Wandarm in Patinamessing',(.386,.211,.075),.32)
    gold=metal('Lampen V2 · warme goldene Innenschale',(.63,.334,.114),.31,.72)
    rim=metal('Lampen V2 · Wandarm Goldabrieb',(.56,.323,.119),.30)
    dark=metal('Lampen V2 · dunkle Patina in Kehlen',(.165,.084,.040),.43)
    shade(root,.145,.115,brass,gold,rim)
    lathe(root,'Gerändelter Sockel mit Bund',[(.066,.104,0),(.061,.115,1),(.054,.128,0),(.046,.133,0),
          (.046,.187,1),(.052,.191,1),(.047,.200,0),(.033,.204,0),(.027,.217,1),
          (.027,.226,0),(.014,.230,0)],(brass,rim),sides=48)
    for z in (.123,.190,.220):ring(root,'Abgesetzter Messingbund',.052 if z<.21 else .027,z,rim,.0025)
    for i in range(32):
        t=i*TAU/32;cx=.049*math.cos(t);cy=.049*math.sin(t)
        tube(root,'Feine Rändelung',[(cx,cy,.189),(cx*1.026,cy*1.026,.196)],dark,.0012,segments=1)
    lathe(root,'Ovale verschraubte Wandplatte',[(.001,-.008,0),(.085,-.008,0),(.091,-.003,1),(.091,.009,0),
          (.087,.014,1),(.079,.022,0),(.001,.022,0)],(brass,rim),centre=(-.270,0,.068),axis='x',oval=1.25)
    for zz in (-.018,.152):
        lathe(root,'Versenkte Schlitzschraube',[(.001,-.003,0),(.009,-.002,0),(.012,.001,1),(.010,.008,0),(.001,.009,0)],
              (dark,rim),centre=(-.245,0,zz),axis='x',sides=24)
        tube(root,'Eingeschnittener dunkler Schraubenschlitz',[(-.235,-.007,zz-.002),(-.235,.007,zz+.002)],dark,.0016,segments=1)
    lathe(root,'Profilierter Armansatz',[(.001,0,0),(.023,0,1),(.027,.008,1),(.024,.014,0),
          (.013,.019,0),(.013,.062,0),(.019,.071,0),(.001,.071,0)],(brass,rim),centre=(-.247,0,.068),axis='x')
    # Continuous high gooseneck; controls make a real smooth C-curve, not
    # interpolated separate rods. The outlet is vertical above the collar.
    def bezier(a,b,c,d):
        A,B,C,D=map(Vector,(a,b,c,d))
        return [tuple((1-t)**3*A+3*(1-t)**2*t*B+3*(1-t)*t*t*C+t**3*D) for t in (j/18 for j in range(19))]
    path=bezier((-.177,0,.074),(-.177,0,.191),(-.146,0,.321),(-.057,0,.327))
    path+=bezier((-.057,0,.327),(.015,0,.325),(.017,0,.257),(0,0,.224))[1:]
    tube(root,'Durchgehender gebogener Messingarm',path,brass,.012,segments=4)
    bulb(root,.72,.027)
    return root

"""New reference-first reading sofa. Local metres, camera-facing near arm."""
import math
import bpy
from mathutils import Vector

C=(-2.05,2.55,0.)
def build():
    grp=bpy.data.collections.new('Lesezimmer · Tiefes Leinensofa');bpy.context.scene.collection.children.link(grp)
    def in_group(o):
        for c in list(o.users_collection):c.objects.unlink(o)
        grp.objects.link(o);return o
    def at(x,y,z):return (C[0]+x,C[1]+y,C[2]+z)
    def textile(name,col,rough=.91,scale=132.,grain=.15,sheen=.16):
        m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*col,1)
        n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
        p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough;p.inputs['Sheen Weight'].default_value=sheen
        p.inputs['Sheen Roughness'].default_value=.88;p.inputs['Specular IOR Level'].default_value=.24
        coords=n.new('ShaderNodeTexCoord');noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=scale
        noise.inputs['Detail'].default_value=2.;noise.inputs['Roughness'].default_value=.69
        l.new(coords.outputs['Object'],noise.inputs['Vector'])
        color=n.new('ShaderNodeValToRGB')
        color.color_ramp.elements[0].position=.16;color.color_ramp.elements[0].color=(*[x*.79 for x in col],1)
        color.color_ramp.elements[1].position=.84;color.color_ramp.elements[1].color=(*[x*1.12 for x in col],1)
        l.new(noise.outputs['Fac'],color.inputs[0]);l.new(color.outputs[0],p.inputs['Base Color'])
        bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=grain;bump.inputs['Distance'].default_value=.004
        l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
        return m
    linen=textile('Leinen · dunkles olivgraues Taupe',(.101,.091,.073),.94,185,.18,.11)
    padded=textile('Polster · matte warme Leinenbindung',(.115,.101,.084),.95,185,.19,.12)
    binding=textile('Versenkte Leinennaht',(.076,.070,.056),.97,214,.11,.08)
    olive=textile('Kissen · gedämpftes Oliv',(.078,.091,.033),.96,155,.16,.18)
    merlot=textile('Kissen · altes Bordeaux',(.096,.018,.028),.95,125,.16,.17)
    cream=textile('Kissen · ungebleichtes Leinen',(.252,.198,.145),.96,185,.16,.13)
    wool=textile('Strickplaid · tiefes burgunderrot',(.104,.012,.021),.95,132,.21,.15)
    wood=textile('Sofafüße · dunkles Eichenholz',(.063,.030,.014),.79,24,.13,.0)
    # Portable base-color pixels, wired straight into Principled rather than
    # a Blender-only noise/color-ramp tree. The fibers are subtle dyed linen,
    # not a displaced texture or new bumps on the measured contact shape.
    def weave_portable(m,base):
        N=128; pixels=[]
        for i in range(N*N):
            iy,ix=divmod(i,N);x=ix/N;y=iy/N
            dx=.32*math.sin(math.tau*(y*2+x))+.19*math.cos(math.tau*y*5)
            dy=.23*math.sin(math.tau*(x*3+y))+.13*math.cos(math.tau*x*5)
            uu=x*24+dx;vv=y*28+dy
            a=(.5+.5*math.cos(math.tau*uu))**1.45;b=(.5+.5*math.cos(math.tau*vv))**1.45
            over=(int(uu)%2+int(vv)%2)%2
            blend=.72*a+.28*b if over else .28*a+.72*b
            slub=.60*math.sin(math.tau*(x*9+y*2))+.4*math.cos(math.tau*(x*4-y*11))
            value=.84+.27*blend+.046*slub
            tone=.018*(a-b)
            pixels.extend((base[0]*value*(1+tone),base[1]*value,base[2]*value*(1-tone),1.))
        img=bpy.data.images.new('Eingebettet · echtes Fadenbild '+m.name,width=N,height=N,alpha=False,float_buffer=True)
        img.pixels.foreach_set(pixels);img.pack()
        n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
        nTex=n.new('ShaderNodeTexImage');nTex.image=img
        l.new(nTex.outputs['Color'],p.inputs['Base Color'])
    for material,color in [(linen,(.101,.091,.073)),(padded,(.115,.101,.084)),(binding,(.081,.074,.060)),
      (olive,(.078,.091,.033)),(merlot,(.096,.018,.028)),(cream,(.252,.198,.145))]:
        weave_portable(material,color)
    # Lay actual interlaced threads into small periodic UV tiles. In each
    # crossover the back strand travels below the front; differently sized
    # loop heads and dark stitches replace the visible ruler-like waves.
    n=wool.node_tree.nodes;l=wool.node_tree.links;p=n.get('Principled BSDF')
    T=128;ply=[0.]*(T*T)
    def yarn(cx,cy,r,e):
        for yy in range(math.floor(cy-r),math.ceil(cy+r)):
            for xx in range(math.floor(cx-r),math.ceil(cx+r)):
                d=math.hypot(xx-cx,yy-cy)/r
                if d>=1:continue
                k=(yy%T)*T+xx%T
                ply[k]=max(ply[k],.64*math.sqrt(1-d*d)+e)
    for lane in range(6):
        X=(lane+.5)*T/6
        for row in range(9):
            Y=row*T/9
            theta=(lane%2)*.24+(row%2)*.31
            for sign in (-1,1):
                for i in range(61):
                    u=i/60.
                    yarn(X+sign*(3.25*math.cos(math.pi*u)+.56*math.sin(math.tau*u+theta)),
                         Y+u*T/9+.51*math.sin(math.tau*u+theta),2.02+.25*math.sin(math.tau*u+sign),.14+sign*.09*math.sin(math.tau*u+theta))
    rgb=[];depth=[]
    for i,q in enumerate(ply):
        row,col=divmod(i,T)
        wear=.018*math.sin(col*.34+row*.63)+.010*math.cos(row*1.41-col*.7)
        rgb.extend((max(0.,.052+.126*q+wear),max(.002,.003+.018*q+wear*.18),max(.003,.007+.029*q+wear*.27),1))
        depth.extend((q,q,q,1))
    diffuse=bpy.data.images.new('Eingebettet · versetzte Wollmaschen',width=T,height=T,alpha=False,float_buffer=True)
    diffuse.pixels.foreach_set(rgb);diffuse.pack()
    height=bpy.data.images.new('Eingebettet · Wollloft, nur Bump',width=T,height=T,alpha=False,float_buffer=True,is_data=True)
    height.pixels.foreach_set(depth);height.pack()
    uv=n.new('ShaderNodeTexCoord')
    color=n.new('ShaderNodeTexImage');color.image=diffuse;l.new(uv.outputs['UV'],color.inputs['Vector']);l.new(color.outputs['Color'],p.inputs['Base Color'])
    tx=n.new('ShaderNodeTexImage');tx.image=height;l.new(uv.outputs['UV'],tx.inputs['Vector'])
    bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.21;bump.inputs['Distance'].default_value=.006
    l.new(tx.outputs['Color'],bump.inputs['Height']);l.new(bump.outputs['Normal'],p.inputs['Normal'])
    def cube(name,p,dims,r,mat,rot=(0,0,0)):
        bpy.ops.mesh.primitive_cube_add(size=1,location=at(*p));o=in_group(bpy.context.object);o.name=name;o.dimensions=dims
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        b=o.modifiers.new('Weich gepolsterte Kante','BEVEL');b.width=r;b.segments=7
        b.affect='EDGES';b.harden_normals=True
        o.modifiers.new('Flächig und weich','WEIGHTED_NORMAL')
        for f in o.data.polygons:f.use_smooth=True
        o.rotation_euler=rot;o.data.materials.append(mat);return o
    def cord(name,points,r,mat,cyclic=False):
        c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=9;c.bevel_depth=r;c.bevel_resolution=3
        s=c.splines.new('POLY');s.points.add(len(points)-1)
        for q,p in zip(s.points,points):q.co=(*at(*p),1)
        s.use_cyclic_u=cyclic;o=bpy.data.objects.new(name,c);grp.objects.link(o);c.materials.append(mat);return o
    def profileMesh(name,rows,mat,reverse=False):
        steps=len(rows[0]);points=[at(*p) for row in rows for p in row]
        f=[(j*steps+i,j*steps+(i+1)%steps,(j+1)*steps+(i+1)%steps,(j+1)*steps+i)
           for j in range(len(rows)-1) for i in range(steps)]
        f.extend([tuple(reversed(range(steps))),tuple(range((len(rows)-1)*steps,len(rows)*steps))])
        if reverse:f=[tuple(reversed(face)) for face in f]
        m=bpy.data.meshes.new(name);m.from_pydata(points,[],f);m.update()
        o=bpy.data.objects.new(name,m);grp.objects.link(o);m.materials.append(mat)
        chart=m.uv_layers.new(name='Leinenfäden')
        # Preserve consistent UV wrap across the closed lateral seam.
        for face in m.polygons:
            face.use_smooth=True
            seam=len(face.vertices)==4 and any(v%steps==steps-1 for v in face.vertices) and any(v%steps==0 for v in face.vertices)
            for loop in face.loop_indices:
                idx=m.loops[loop].vertex_index;j,i=divmod(idx,steps)
                chart.data[loop].uv=(j/(len(rows)-1),(steps if seam and i==0 else i)/steps)
        return o
    base=cube('Sofa · tiefer stoffbezogener Sockel',(-.021,0,.273),(.947,2.438,.294),.069,linen)
    # Shadow undercut behind the toe, dark pieces sit well inside old bounds.
    cube('Sofa · zurückspringender unterer Rahmen',(-.020,0,.141),(.783,2.212,.076),.025,binding)
    for x in [-.35,.35]:
        for y in [-1.03,1.03]:
            cube('Sofa · kurzer dunkler Holzfuß',(x,y,.073),(.101,.12,.143),.023,wood)
    cube('Sofa · schräg gepolsterte Rückwand',(-.402,0,.630),(.203,2.225,.670),.095,linen,(0,-.12,0))
    def arm_ring(x,c,r,profile,dy,steps=48):
        points=[]
        center=.467+profile*.016
        for j in range(steps):
            t=j*math.tau/steps
            a=math.cos(t);b=math.sin(t)
            shoulder=(b+1)*.5
            width=.83+.17*math.sin(math.pi*shoulder*.65)
            y=c+dy*shoulder+r*width*math.copysign(abs(a)**.72,a)
            # One closed cross-section from the padded heel to the plump arm
            # top, with a tucked fabric shoulder rather than a dark horizontal
            # split between independently modelled top and bottom pieces.
            dz=(.306 if b<0 else .312)*math.copysign(abs(b)**.73,b)
            points.append((x,y,center+profile*dz))
        return points
    for s in (-1,1):
        cy=s*1.082
        stations=[(-.495,.052,.74),(-.473,.091,.88),(-.42,.124,.97),(-.27,.135,1),(.04,.137,1),
                  (.25,.138,1),(.38,.132,.985),(.452,.127,.967),(.487,.120,.943),(.510,.107,.913),(.523,.092,.879)]
        rows=[arm_ring(x,cy,r,profile,-s*.005) for x,r,profile in stations]
        profileMesh('Arm · durchgehend gerundete Polsterung',rows,linen)
        cord('Sofa · feiner versenkter Rollkeder',arm_ring(.452,cy,.127,.966,-s*.005),.0028,binding,True)
        # Hand-turned cloth face: the stitched curl and radial gathers are
        # on the shaped cap, within the arm envelope, not separate hardware.
        spool=[]
        for i in range(77):
            u=i/76; theta=(-1.36+1.66*math.tau*u)*s
            r=.102*(1-u)**.59+.006
            spool.append((.5240,cy+s*.002+r*math.cos(theta)*.78,.650+r*math.sin(theta)))
        cord('Sofa · eingezogene kreisförmige Polsterrolle',spool,.0029,binding)
        for k in range(7):
            theta=s*(.25+k*.455)
            a=(.5230,cy+.080*math.cos(theta),.661+.105*math.sin(theta))
            b=(.5202,cy+.085*math.cos(theta+.024),.662+.123*math.sin(theta+.015))
            cord('Sofa · kleine Fältchen an gerollter Stirn',(a,b),.0014,binding)
    for k,Y in enumerate((-.649,0,.649)):
        seat=cube('Sofa · separates tiefes Sitzkissen',(.023,Y,.455),(.839,.634,.181),.076,padded)
        back=cube('Sofa · volles lose eingelegtes Rückenkissen',(-.354,Y,.762),(.242,.628,.463),.111,padded,(0,-.18,.014*(-1)**k))
        # Fine box piping, both edges follow the three seam-separated pads.
        cord('Sofa · obere geschlossene Sitzvordernaht',[(.443,Y+x,.499+.004*math.cos(x*13)) for x in [.306*(j/24*2-1) for j in range(25)]],.0032,binding)
        cord('Sofa · untere geschlossene Sitzvordernaht',[(.443,Y+x,.405+.003*math.cos(x*13)) for x in [.304*(j/24*2-1) for j in range(25)]],.0027,binding)
    def loose_pillow(name,p,d,mat,rot,k):
        from mathutils import Euler
        A=Euler(rot,'XYZ').to_matrix();center=Vector(p)
        rows=[]
        for j in range(23):
            angle=math.pi*(j+.008)/(22.016)
            span=math.sin(angle)**.71
            row=[]
            for i in range(48):
                q=i*math.tau/48
                warp=.95+.047*math.sin(q*2+k)+.02*math.cos(q*4-k*2)
                dy=math.copysign(abs(math.cos(q))**.61,math.cos(q))*d[1]/2*span*warp
                dz=math.copysign(abs(math.sin(q))**.63,math.sin(q))*d[2]/2*span*warp
                dx=math.cos(angle)*d[0]/2+math.sin(q*3+k)*.009*span
                row.append(center+A@Vector((dx,dy,dz)))
            rows.append(row)
        profileMesh(name,rows,mat,True)
        cord('Kissen · eingearbeitete Feinnaht',rows[len(rows)//2],.0026,mat,True)
    for k,(name,pos,d,mat,rot) in enumerate([
        ('Kissen · warmes Beige',(-.168,-.475,.714),(.204,.451,.432),cream,(-.23,-.27,.09)),
        ('Kissen · moosiges Oliv',(-.096,-.045,.713),(.187,.487,.426),olive,(.25,-.29,-.13)),
        ('Kissen · dunkles Bordeaux',(-.129,.54,.734),(.188,.517,.480),merlot,(-.28,-.35,.12)),
    ]):loose_pillow(name,pos,d,mat,rot,k)
    # Cloth crest sits over the camera-near arm. Its rounded turn is beyond
    # the sofa's front x face before it descends; don't bury cloth in cushions.
    path=[(-.390,-1.035,.822),(-.246,-1.039,.838),(-.038,-1.052,.851),(.201,-1.053,.844),(.420,-1.054,.830),
          (.531,-1.055,.801),(.586,-1.034,.714),(.616,-1.009,.489),(.650,-.970,.265),(.680,-.928,.110),
          (.705,-.922,.054),(.733,-.917,.040),(.775,-.914,.033),(.823,-.915,.031)]
    def sample(t):
        t=t*(len(path)-1);i=min(len(path)-2,int(t));u=t-i
        a,b,c,d=[Vector(path[max(0,min(len(path)-1,i+v))]) for v in [-1,0,1,2]]
        return .5*(2*b+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u)
    def drape(u,v):
        q=sample(v);front=max(0,min(1,(v-.33)/.31))
        pooling=max(0,min(1,(v-.71)/.29))
        track=u+.071*math.sin(v*8.2+u*5)+.013*math.sin(v*22+u*15)
        rib=(.020*math.cos(10.3*math.pi*track+.68*math.sin(v*11))+.0081*math.sin(5.1*math.pi*u+v*15))*(.49+.51*front)
        edge=.020*math.sin(v*17+u*5)*(abs(u)*2)**1.4
        width=.474+.028*math.sin(v*7)+.043*front+.084*pooling
        x=q.x+front*(rib+.022*math.sin(u*math.pi)*math.sin(v*12))
        # Fold the broad end onto the floor rather than continuing a taut
        # vertical drop. Underlying floor/seat coordinates are unchanged.
        y=max(-1.302,q.y+width*u+edge+.053*pooling*math.cos(11*u+v*15))
        Z=max(.023,q.z+(1-front)*rib+.008*math.sin(u*12+v*9)
              +pooling*(.017*math.sin(7*math.pi*u+v*26)**2+.010*math.sin(u*21+v*22)))
        if Z<.80:x=max(x,.545)
        return at(min(.8361,x),y,Z)
    Nu,Nv=39,66
    points=[drape(i/(Nu-1)-.5,j/(Nv-1)) for j in range(Nv) for i in range(Nu)]
    faces=[(j*Nu+i,j*Nu+i+1,(j+1)*Nu+i+1,(j+1)*Nu+i) for j in range(Nv-1) for i in range(Nu-1)]
    me=bpy.data.meshes.new('Burgunderwolldecke · gefaltete Fläche');me.from_pydata(points,[],faces);me.update()
    tex=me.uv_layers.new(name='Wolle · Fadenlauf')
    for loop in me.loops:
        j,i=divmod(loop.vertex_index,Nu);tex.data[loop.index].uv=(i/(Nu-1)*1.48+.034*math.sin(j/(Nv-1)*8+i*.063),j/(Nv-1)*3.35+.017*math.cos(i*.15+j*.085))
    cloth=bpy.data.objects.new('Burgunderwolldecke über naher Armlehne',me);grp.objects.link(cloth);me.materials.append(wool)
    for p in me.polygons:p.use_smooth=True
    v=cloth.modifiers.new('Gefütterter Wollsaum','SOLIDIFY');v.thickness=.012;v.offset=0
    for side in (-.5,.5):
        points=[drape(side,j/(Nv-1)) for j in range(Nv)]
        cord('Wolldecke · gefasster seitlicher Strickrand',[(x-C[0],y-C[1],z) for x,y,z in points],.0063,wool)
    return grp

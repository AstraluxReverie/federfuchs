"""Original left-facing fireplace assets for the offline Blender room.

Coordinates: metres, Blender Z up; "front" is negative Y.  No lights or
renderer configuration are changed here; use the FF_FIRE locator.
"""
import math
import random
import bpy
from mathutils import Vector

X, Y = 2.57, 6.08


def mat(name, rgb, rough=.78, metallic=0, emission=0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (*rgb, 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metallic
    if emission:
        p.inputs['Emission Color'].default_value = (*rgb, 1)
        p.inputs['Emission Strength'].default_value = emission
    return m


def noise_surface(material, dark, light, scale, bump=.065, stone=True):
    nt = material.node_tree
    p = nt.nodes.get('Principled BSDF')
    p.location.x = 530
    source = nt.nodes.new('ShaderNodeTexCoord')
    source.location.x = -700
    noise = nt.nodes.new('ShaderNodeTexNoise')
    noise.location.x = -330
    noise.inputs['Scale'].default_value = scale
    noise.inputs['Detail'].default_value = 4
    noise.inputs['Roughness'].default_value = .73
    if stone:
        nt.links.new(source.outputs['Object'], noise.inputs['Vector'])
    else:
        stretch = nt.nodes.new('ShaderNodeVectorMath')
        stretch.operation = 'MULTIPLY'
        stretch.inputs[1].default_value = (.31, 16, 8)
        nt.links.new(source.outputs['Object'], stretch.inputs[0])
        nt.links.new(stretch.outputs['Vector'], noise.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.location.x = -65
    ramp.color_ramp.elements[0].position = .26
    ramp.color_ramp.elements[0].color = (*dark, 1)
    ramp.color_ramp.elements[1].position = .77
    ramp.color_ramp.elements[1].color = (*light, 1)
    nt.links.new(noise.outputs['Fac'], ramp.inputs['Fac'])
    nt.links.new(ramp.outputs['Color'], p.inputs['Base Color'])
    fine = nt.nodes.new('ShaderNodeTexNoise')
    fine.inputs['Scale'].default_value = scale * 4.0
    fine.inputs['Detail'].default_value = 3
    nt.links.new(source.outputs['Object'], fine.inputs['Vector'])
    relief = nt.nodes.new('ShaderNodeBump')
    relief.inputs['Strength'].default_value = .43
    relief.inputs['Distance'].default_value = bump
    nt.links.new(fine.outputs['Fac'], relief.inputs['Height'])
    nt.links.new(relief.outputs['Normal'], p.inputs['Normal'])


def box(name, pos, size, material, bevel=.01):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = bpy.context.object
    o.name = name
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material)
    if bevel:
        b = o.modifiers.new('Gebrauchte Kanten', 'BEVEL')
        b.width = bevel
        b.segments = 2
        o.modifiers.new('Flächengewichtete Normalen', 'WEIGHTED_NORMAL')
    return o


def mesh_obj(name, vertices, faces, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(material)
    return o


def pipe_segments(name, segments, material, radius):
    c = bpy.data.curves.new(name, 'CURVE')
    c.dimensions = '3D'
    c.bevel_depth = radius
    c.bevel_resolution = 0
    for points in segments:
        spline = c.splines.new('POLY')
        spline.points.add(len(points)-1)
        for point, xyz in zip(spline.points, points):
            point.co = (*xyz, 1)
    o = bpy.data.objects.new(name, c)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(material)
    return o


def build():
    if bpy.data.objects.get('FF_FIRE'):
        return bpy.data.objects['FF_FIRE']
    rng = random.Random(11682)
    stones = []
    for i, t in enumerate((.74, .82, .90, .95, 1.01, 1.08)):
        s = mat('FF Stein · warme Asche %s' % (i+1), (.23*t,.18*t,.14*t))
        noise_surface(s, (.109*t,.083*t,.062*t), (.288*t,.239*t,.194*t), 17, .044)
        stones.append(s)
    mortar = mat('FF zurückliegender Kalkmörtel', (.085,.071,.058), .96)
    soot = mat('FF geschwärzte Schamotte', (.057,.031,.019), .97)
    iron = mat('FF dunkler Guss', (.045,.034,.027), .45, .55)
    wood = mat('FF Simsbalken · alte Eiche', (.23,.103,.057))
    noise_surface(wood, (.098,.036,.014), (.281,.137,.062), 5, .033, stone=False)
    bark = mat('FF rissige Scheitrinde', (.10,.051,.030), .98)
    split = mat('FF trockene Holzschnittflächen', (.40,.235,.121), .9)
    wicker = mat('FF dunkles Weidengeflecht', (.24,.111,.048))
    wicker_b = mat('FF alte einzelne Weidenruten', (.36,.182,.083))
    ember = mat('FF glimmende Kohle', (.54,.081,.013), .64, emission=1.3)

    x, y = X, Y
    # Plan curvature is geometric: the middle projects into the room while
    # stone cheeks and mantel roll back toward the wall at their ends.
    def face_y(dx, half, centre, bow):
        return y + centre + bow * (abs(dx)/half)**2

    def bowed_solid(name, half, centre, bow, zlow, zhigh, material, *, depth=None, back=None, segments=32, bevel=.009):
        ring=[]
        for i in range(segments+1):
            u=-half+2*half*i/segments
            ring.append((x+u,face_y(u,half,centre,bow)))
        for i in range(segments,-1,-1):
            u=-half+2*half*i/segments
            rear=y+back if back is not None else face_y(u,half,centre,bow)+depth
            ring.append((x+u,rear))
        n=len(ring)
        v=[(u,v,z) for z in (zlow,zhigh) for u,v in ring]
        f=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
        f += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        o=mesh_obj(name,v,f,material)
        if bevel:
            b=o.modifiers.new('Gerundete abgelaufene Kanten','BEVEL');b.width=bevel;b.segments=2
            o.modifiers.new('Flächengewichtete Normalen','WEIGHTED_NORMAL')
        return o

    bowed_solid('FF Feuerbank · runder zweistufiger Unterbau',.811,-.703,.245,0,.219,mortar,back=.327)
    bowed_solid('FF Feuerbank · breiter gerundeter oberer Tritt',.846,-.747,.265,.217,.351,mortar,back=.321)
    hollow=.835
    box('FF geschwärzte Rückwand', (x,y+.22,.78), (hollow,.11,.88), soot, .015)
    bowed_solid('FF gerundeter Feuerboden',.418,-.469,.095,.345,.373,soot,back=.235,bevel=.004)
    for sign in (-1,1):
        box('FF hinteres seitliches Steinmauerwerk', (x+sign*.588,y+.021,.765), (.368,.638,.94), mortar, .013)
        u=sign*.411
        strip=box('FF schmaler Gussrahmen am Bogen', (x+u,face_y(u,.429,-.517,.109)+.015,.767),
                  (.034,.052,.843), iron, .008)
        strip.rotation_euler.z=math.atan(2*.109*u/(.429**2))
    bowed_solid('FF Gussrahmen · gebogener oberer Zug',.426,-.523,.115,1.121,1.198,iron,depth=.055,bevel=.006)
    bowed_solid('FF Gussrahmen · gebogene untere Leiste',.423,-.518,.117,.434,.467,iron,depth=.035,bevel=.005)
    bowed_solid('FF Gussrahmen · tiefe gerundete Lüftung',.426,-.528,.116,.349,.440,iron,depth=.073,bevel=.006)
    for i in range(5):
        bowed_solid('FF gebogene Lüftungskerbe',.363,-.531,.116*(.363/.426)**2,.365+i*.012,.370+i*.012,
                    soot,depth=.003,segments=22,bevel=0)
    # Reflection on the glass is deliberately faint; the ember/fire layers
    # remain visible through it instead of hiding behind an opaque dark plate.
    glass=mat('FF leicht warmes gewölbtes Kaminglas',(.24,.17,.10),.28)
    nt=glass.node_tree; nt.nodes.clear()
    out=nt.nodes.new('ShaderNodeOutputMaterial')
    mix=nt.nodes.new('ShaderNodeMixShader')
    clear=nt.nodes.new('ShaderNodeBsdfTransparent')
    light=nt.nodes.new('ShaderNodeBsdfGlossy')
    light.inputs['Color'].default_value=(.51,.390,.270,1)
    light.inputs['Roughness'].default_value=.21
    mix.inputs[0].default_value=.085
    nt.links.new(clear.outputs[0],mix.inputs[1]);nt.links.new(light.outputs[0],mix.inputs[2])
    nt.links.new(mix.outputs[0],out.inputs[0])
    if hasattr(glass,'surface_render_method'): glass.surface_render_method='DITHERED'
    v=[]
    for z in (.464,1.126):
        for i in range(33):
            u=-.405+.810*i/32
            v.append((x+u,face_y(u,.429,-.504,.111),z))
    pane=mesh_obj('FF gewölbte, rauchgetönte Kaminglasscheibe',v,
                  [(i,i+1,i+34,i+33) for i in range(32)],glass)
    for polygon in pane.data.polygons: polygon.use_smooth=True
    # Taper the masonry core itself; a square box behind stepped courses
    # would show through their joints and leave a straight silhouette.
    tiers=((1.666,.759,-.289,.328),(1.920,.718,-.273,.323),
           (2.177,.664,-.236,.311),(2.435,.608,-.200,.295),
           (2.694,.558,-.164,.284),(2.971,.525,-.142,.272),
           (3.230,.500,-.132,.265),(3.449,.486,-.122,.259),(3.650,.472,-.114,.254))
    core=[]
    for z, half, front, back in tiers:
        core += [(x-half+.025,y+front+.055,z),(x+half-.025,y+front+.055,z),
                 (x+half-.025,y+back,z),(x-half+.025,y+back,z)]
    faces=[(3,2,1,0),tuple(range(len(core)-4,len(core)))]
    for level in range(len(tiers)-1):
        for i in range(4):
            j=(i+1)%4; b=4*level
            faces.append((b+i,b+j,b+j+4,b+i+4))
    mesh_obj('FF konischer tragender Eckzug bis zur Decke',core,faces,mortar)

    # Fitted blocks custom-meshed as two offset bevel rings plus a bowed face.
    # Dark joints are open to visible backing and not painted grid lines.
    def stone(cx, cy, cz, w, depth, h, angle=0):
        points = [(-.30,-.50),(.33,-.50),(.49,-.31),(.49,.30),(.29,.50),(-.32,.50),(-.5,.29),(-.49,-.32)]
        verts = []
        c,s = math.cos(angle),math.sin(angle)
        for heightscale, thickness in [(.99,.48),(1.,-.14),(.87,-.47)]:
            for u, v in points:
                a = w * (u*heightscale+rng.uniform(-.041,.041))
                b = depth * (thickness+rng.uniform(-.07,.07))
                z = h * (v*heightscale+rng.uniform(-.036,.036))
                verts.append((cx+c*a-s*b, cy+s*a+c*b, cz+z))
        verts.append((cx-rng.uniform(-.03,.03),cy-depth*.57,cz+rng.uniform(-.03,.03)))
        faces = [(7,6,5,4,3,2,1,0)]
        for band in range(2):
            for i in range(8):
                j=(i+1)%8
                faces.append((band*8+i, band*8+j, (band+1)*8+j, (band+1)*8+i))
        for i in range(8):faces.append((16+i,16+(i+1)%8,24))
        return mesh_obj('FF Bruchstein · einzeln gefügt', verts, faces, rng.choice(stones))

    def row(y0, a, b, z, h, n, depth=.15):
        edge=a
        for i in range(n):
            end=b if i==n-1 else a+(b-a)*(i+1+rng.uniform(-.23,.23))/n
            stone((edge+end)/2,y0+rng.uniform(-.014,.014),z+rng.uniform(-.012,.012),
                  end-edge-.016,depth,h*rng.uniform(.91,1.03))
            edge=end

    def curved_row(a,b,z,h,n,centre,bow,depth):
        edge=a
        half=max(abs(a),abs(b))
        for i in range(n):
            end=b if i==n-1 else a+(b-a)*(i+1+rng.uniform(-.27,.27))/n
            u=(edge+end)*.5
            slope=2*bow*u/(half**2)
            stone(x+u,face_y(u,half,centre,bow),z+rng.uniform(-.009,.009),
                  (end-edge)*math.hypot(1,slope)-.015,depth,h*rng.uniform(.94,1.025),math.atan(slope))
            edge=end

    # Distinct lower rise and broader worn upper lip, assembled from unequal
    # individual fitted stones whose faces follow the barrel curve.
    curved_row(-.770,.770,.072,.135,7,-.673,.237,.105)
    curved_row(-.777,.777,.175,.094,6,-.681,.243,.105)
    curved_row(-.808,.808,.274,.141,7,-.727,.249,.125)
    for i in range(7):
        u=-.69+i*.23
        stone(x+u,face_y(u,.846,-.635,.234),.329,.220,.224,.049,math.atan(2*.234*u/(.846**2)))
    for sign in (-1,1):
        for z,h in ((.071,.128),(.225,.135)):
            stone(x+sign*.779,y-.185,z,.382,.078,h,sign*math.pi/2)
            stone(x+sign*.788,y+.118,z,.217,.076,h*.97,sign*math.pi/2)
        edge=.398
        courses=(.134,.222,.153,.177,.145) if sign<0 else (.196,.128,.204,.149,.154)
        for k,h in enumerate(courses):
            face=y-.335+.011*(k%2)
            stone(x+sign*(.557+.014*(k%2)),face,edge+h/2,.302,.232,h-.009)
            stone(x+sign*.735,y-.185,edge+h/2,.297,.132,h-.011,sign*math.pi/2)
            stone(x+sign*.720,y+.136,edge+h/2,.337,.147,h-.011,sign*math.pi/2)
            edge+=h
    curved_row(-.757,.757,1.251,.211,5,-.439,.145,.191)
    curved_row(-.754,.754,1.431,.152,4,-.448,.153,.187)
    # Maintain z=1.682 candle contact; a single reclaimed bent oak beam
    # wraps continuously across the front rather than a slab with side blocks.
    bowed_solid('FF massiver gealterter Eichenbalken · rund',.844,-.575,.176,1.424,1.682,
                wood,back=.186,bevel=.018)
    bowed_solid('FF Eiche · dunkle Unterkante · rund',.818,-.563,.175,1.419,1.447,
                wood,depth=.352,bevel=.008)
    for sign in (-1,1):
        for z in (1.486,1.607):
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.012,
                location=(x+sign*.788,face_y(sign*.788,.844,-.575,.176)-.005,z))
            pin=bpy.context.object;pin.name='FF alte Eisennägel im Simsbalken';pin.scale=(1,.55,1)
            pin.data.materials.append(iron)
    for i,((lo,loWidth,loFront,loBack),(hi,hiWidth,hiFront,hiBack)) in enumerate(zip(tiers,tiers[1:])):
        height=hi-lo
        width=(loWidth+hiWidth)*.50
        front=(loFront+hiFront)*.50
        back=(loBack+hiBack)*.50
        z=(lo+hi)*.50
        curved_row(-width,width,z,height-.009,(4,3,5,4,3,4,3,4)[i],front-.026,.055,.177-.004*i)
        for sign in (-1,1):
            # Two staggered quoin blocks across the depth spatially return
            # around the edge instead of aligning in a single front decal.
            for j,(f,t) in enumerate(((front+.018,(front+back)*.5),((front+back)*.5,back-.006))):
                offset=(j-.5)*.021*(-1 if i%2 else 1)
                stone(x+sign*(width-.021+offset),y+(f+t)*.5,z+offset*.22,
                      t-f-.010,.139-.004*i,height-.011,sign*math.pi/2)

    def log(name, pos, size, angle):
        l = box(name,pos,size,bark,min(size[:2])*.19)
        l.rotation_euler = (angle*.41,angle*.39,angle)
        l.data.materials.append(split)
        for face in l.data.polygons:
            if abs(face.normal.x)>.95:face.material_index=1
        return l

    for i,(dx,dy,z,turn) in enumerate(((-.16,-.14,.42,-.22),(.16,-.06,.43,.27),(-.043,-.092,.49,.5),(.068,-.011,.54,-.48))):
        log('FF gespaltenes Holz im Einsatz',(x+dx,y+dy,z),(.39,.115,.098),turn)
    # Jagged coals alternate cooler carbon with small warm glowing faces.
    coal_materials = (
        mat('FF Kohle · verkohlte Kruste', (.102,.037,.021), .92, emission=.09),
        ember,
        mat('FF Kohle · Aufglimmen', (.74,.141,.018), .84, emission=2.1),
    )
    for i in range(12):
        xx=x+rng.uniform(-.31,.31)
        yy=y+rng.uniform(-.23,.1)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=rng.uniform(.014,.030), location=(xx,yy,.386+rng.random()*.025))
        chip=bpy.context.object
        chip.name='FF glühende Kohlestückchen'
        chip.scale=(1.03+.25*math.sin(i*2.7),.67+.26*math.cos(i*1.6),.61+.28*math.sin(i*2.14))
        for m in coal_materials:
            chip.data.materials.append(m)
        for k,f in enumerate(chip.data.polygons):
            f.material_index = 0 if f.normal.z<.05 else (2 if (i*7+k*13)%11 in (2,7) else 1)

    # Offset elliptical ribbons sweep upward on curved, slightly twisted
    # centre lines. All vertices are LOCAL to each wood/flame base, so future
    # animation can breathe in Z without moving embers off the burning logs.
    palette=(
        mat('FF Flamme · rote Glutzonen', (.82,.048,.008), .75, emission=.90),
        mat('FF Flamme · bernsteinfarbene Schleier', (1,.172,.013), .66, emission=2.65),
        mat('FF Flamme · gelbe Innenzungen', (1,.414,.055), .61, emission=4.03),
        mat('FF Flamme · heller Kern', (1,.684,.220), .56, emission=4.85),
    )
    samples=(0,.08,.19,.30,.42,.55,.67,.78,.88,.95,1)
    profile=(.48,.78,.98,1.,.92,.76,.55,.37,.22,.102,.018)
    bevel=8
    tongues=(
        (-.236,-.118,.456,.225,.045,-.045,.019,.27),
        (-.164,-.074,.480,.366,.054,.084,-.019,1.43),
        (-.091,-.150,.471,.417,.049,-.078,.016,2.52),
        (-.015,-.085,.481,.471,.065,.114,.028,3.83),
        (.065,-.145,.468,.312,.046,.071,-.042,5.17),
        (.126,-.063,.493,.390,.051,-.089,.024,6.42),
        (.210,-.109,.452,.276,.055,.060,.019,7.77),
        (.265,-.015,.455,.198,.039,-.062,-.017,8.64),
    )
    def tongue_mesh(base,h,w,lean,bend,phase,layer):
        # Warm skirt, amber mantle and slender incandescent core. Forward
        # offsets are less than three centimetres and avoid coincident faces.
        radii=(1,.66,.29)
        tops=(1,.75,.41)
        lean_multipliers=(1,.84,.54)
        dy=(0,-.013,-.024)[layer]
        wh=w*radii[layer]
        hh=h*tops[layer]
        vtx=[]
        faces=[]
        for t, envelope in zip(samples,profile):
            aim=lean*lean_multipliers[layer]*(t*t)
            wobble=math.sin(t*5.2+phase)*t*.021+math.sin(t*9.1+phase*.6)*.006*t
            cx=aim+wobble
            cy=dy+bend*math.sin(t*math.pi*.88)*t
            radius=wh*envelope
            for j in range(bevel):
                theta=math.tau*j/bevel
                across=math.cos(theta)*radius*(.93+.09*math.sin(theta*3+t*4+phase))
                depth=math.sin(theta)*radius*(.20+.095*math.sin(t*3+phase))
                twist=t*.50*math.sin(phase)
                vtx.append((cx+across*math.cos(twist)-depth*math.sin(twist),
                            cy+across*math.sin(twist)+depth*math.cos(twist), t*hh))
        for i in range(len(samples)-1):
            for j in range(bevel):
                u=i*bevel+j
                v=i*bevel+(j+1)%bevel
                faces.append((u,v,v+bevel,u+bevel))
        o=mesh_obj('FF ruhiges Kaminfeuer · geschwungene Zunge',vtx,faces,
                   palette[(1,2,3)[layer]])
        if layer==0:
            o.data.materials.append(palette[0])
            for polygon in list(o.data.polygons)[:bevel*2]:
                polygon.material_index=1
        for polygon in o.data.polygons:
            polygon.use_smooth=True
        o.location=base
        o['flicker_phase']=phase+layer*.13
        o['flicker_scale_z_range']=[.87+layer*.024,1.11-layer*.021]
        return o

    for dx,dy,z,h,w,lean,bend,phase in tongues:
        for layer in (0,1,2) if h>.35 else (0,1):
            tongue_mesh((x+dx,y+dy,z),h,w,lean,bend,phase,layer)
    anchor=bpy.data.objects.new('FF_FIRE',None)
    bpy.context.collection.objects.link(anchor)
    anchor.location=(x,y-.27,.66)
    anchor.empty_display_type='SPHERE'
    anchor.empty_display_size=.090
    anchor['role']='recessed hearth glow and flame locator; face toward negative Y'

    # A squat weave and lumpy logs at the inner side of the hearth, as pictured.
    bx,by=2.25,5.27
    segs_a=[];segs_b=[]
    n=36
    def point(theta,k,twist=0):
        s=.83+k*.060
        return (bx+.285*s*math.copysign(abs(math.cos(theta))**.61,math.cos(theta)),
                by+.196*s*math.copysign(abs(math.sin(theta))**.66,math.sin(theta)),.021+k*.019+twist)
    for j in range(11):
        pts=[point(i*math.tau/n,j,.003*math.sin(i*math.pi*.99+j)) for i in range(n+1)]
        (segs_a if j%3 else segs_b).append(pts)
    for i in range(0,n,2):
        segs_a.append([point(i*math.tau/n,j,.002*math.cos(j*2.7)) for j in range(11)])
    for sign in (-1,1):
        segs_b.append([(bx+sign*.235,by-.081+j*.0162,.210+.063*math.sin(math.pi*j/10)) for j in range(11)])
    pipe_segments('FF Holzkorb · Geflecht',segs_a,wicker,.006)
    pipe_segments('FF Holzkorb · Geflecht und Griffe',segs_b,wicker_b,.008)
    box('FF Boden des Korbes',(bx,by,.018),(.42,.27,.030),wicker,.008)
    for i in range(7):
        log('FF Scheite im Korb',(bx+rng.uniform(-.127,.126),by+rng.uniform(-.085,.087),.147+(i%3)*.037),
            (rng.uniform(.155,.245),.072,.068),rng.uniform(-1.3,1.3))
    return anchor

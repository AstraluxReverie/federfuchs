"""Lesehöhle reference console. Coordinates are Blender metres, Z up.

All four useful moving parts are real separate transform pivots. This module
creates only set geometry and does not implement record selection or playback.
"""
import math
from array import array
from pathlib import Path
import bpy
from mathutils import Vector

def build():
    def material(name, color, roughness=.70, metallic=0.0):
        m=bpy.data.materials.new(name)
        m.diffuse_color=(*color,1)
        m.use_nodes=True
        p=m.node_tree.nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value=(*color,1)
        p.inputs['Roughness'].default_value=roughness
        p.inputs['Metallic'].default_value=metallic
        return m
    bank=Path(__file__).resolve().parents[2]/'federfuchs-rebuild'/'visual-nook'/'material-bank'
    names=('dark_wood-albedo.jpg','dark_wood-normal.png','dark_wood-roughness.jpg')
    def photo_maps():
        if not all((bank/name).is_file() for name in names):
            return None
        albedo,normal,raw=(bpy.data.images.load(str(bank/name),check_existing=True) for name in names)
        albedo.colorspace_settings.name='sRGB'
        normal.colorspace_settings.name='Non-Color'
        raw.colorspace_settings.name='Non-Color'
        for im in (albedo,normal):
            if not im.packed_file:im.pack()
        # Real local roughness spans approximately .58-.67; direct photo
        # wood would be noticeably glossy. Fit waxed walnut to .73-.80,
        # retaining subtle grain's roughness contrast, as one packed image.
        id='Console Walnut · real satin roughness'
        rough=bpy.data.images.get(id)
        if not rough:
            w,h=raw.size
            data=array('f',[0.0])*(w*h*4);raw.pixels.foreach_get(data)
            for i in range(0,len(data),4):
                surface=min(.94,max(.63,.31+.73*data[i+1]))
                data[i]=data[i+1]=data[i+2]=surface
                data[i+3]=1.
            rough=bpy.data.images.new(id,width=w,height=h,alpha=False)
            rough.colorspace_settings.name='Non-Color'
            rough.pixels.foreach_set(data);rough.update();rough.pack()
        return albedo,normal,rough
    photos=photo_maps()
    def wood(name, light, dark, vertical=False):
        m=material(name,light,.68)
        n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
        if photos:
            tex=n.new('ShaderNodeUVMap')
            # Keep the links exporter-friendly: pure UV, image → surface, and
            # standard Normal Map node. Geometry carries metre-based UVs.
            a,b,c=(n.new('ShaderNodeTexImage') for _ in range(3))
            for node,im in zip((a,b,c),photos):
                node.image=im
                node.extension='REPEAT'
                l.new(tex.outputs['UV'],node.inputs['Vector'])
            l.new(a.outputs['Color'],p.inputs['Base Color'])
            sep=n.new('ShaderNodeSeparateColor')
            l.new(c.outputs['Color'],sep.inputs['Color'])
            l.new(sep.outputs['Green'],p.inputs['Roughness'])
            normal=n.new('ShaderNodeNormalMap')
            normal.inputs['Strength'].default_value=.28 if not vertical else .23
            l.new(b.outputs['Color'],normal.inputs['Color'])
            l.new(normal.outputs['Normal'],p.inputs['Normal'])
            m['console_photo_direction']='vertical' if vertical else 'along'
            m['texture_credit']='Poly Haven / dark_wood (CC0), supplied local bank'
            return m
        tex=n.new('ShaderNodeTexCoord'); scale=n.new('ShaderNodeVectorMath');scale.operation='MULTIPLY' 
        scale.inputs[1].default_value=(30.,35.,2.8) if vertical else (3.,28.,43.)
        l.new(tex.outputs['Generated'],scale.inputs[0])
        noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=3.1
        noise.inputs['Detail'].default_value=2.1
        l.new(scale.outputs[0],noise.inputs['Vector'])
        ramp=n.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].position=.22;ramp.color_ramp.elements[0].color=(*dark,1)
        ramp.color_ramp.elements[1].position=.79;ramp.color_ramp.elements[1].color=(*light,1)
        l.new(noise.outputs['Fac'],ramp.inputs[0]);l.new(ramp.outputs[0],p.inputs['Base Color'])
        bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.21;bump.inputs['Distance'].default_value=.012
        l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs[0],p.inputs['Normal'])
        return m
    walnut=wood('Schallplattenschrank · dunkler geölter Nussbaum',(.136,.071,.033),(.038,.014,.006))
    warm=wood('Schallplattenschrank · gerundete Nussbaumkante',(.184,.088,.032),(.059,.021,.008))
    pane=wood('Schallplattenschrank · stehendes Nussbaumfurnier',(.113,.053,.021),(.032,.012,.005),True)
    inner=material('Schattiges Holz im offenen Plattenfach',(.033,.016,.009),.87)
    matte=material('Mattschwarze Spielerplatte',(.012,.012,.012),.50)
    rubber=material('Offenschwarzer Filz',(.008,.009,.009),.90)
    vinyl=material('Tiefschwarzer Vinylkörper',(.013,.012,.013),.34)
    groove=material('Feine Vinylrillen',(.030,.027,.026),.27)
    brass=material('Gedämpftes altes Messing',(.43,.248,.096),.42,.78)
    label=material('Gedämpftes Goldetikett aus Papier',(.52,.347,.127),.81)
    steel=material('Gedunkeltes Tonarmmetall',(.29,.252,.203),.33,.79)
    # Slight ashen oxidation sits in the roughness, not a bright metallic tint.
    sp=steel.node_tree.nodes.get('Principled BSDF')
    sn=steel.node_tree.nodes.new('ShaderNodeTexNoise')
    sn.inputs['Scale'].default_value=38.;sn.inputs['Detail'].default_value=2.
    sr=steel.node_tree.nodes.new('ShaderNodeMapRange')
    sr.inputs['To Min'].default_value=.31;sr.inputs['To Max'].default_value=.47
    steel.node_tree.links.new(sn.outputs['Fac'],sr.inputs['Value'])
    steel.node_tree.links.new(sr.outputs['Result'],sp.inputs['Roughness'])
    charcoal=material('Tonarm · seidenmattes Anthrazit',(.040,.034,.028),.34,.68)
    cartridge=material('Nadelträger · warmrotes Bakelit',(.226,.024,.016),.48,.06)
    warm_nickel=material('Gedrehter Plattentellerrand · warmes Nickel',(.45,.363,.265),.31,.84)
    wax_foot=material('Dunkle Gummifüße des Plattenspielers',(.010,.009,.008),.86)
    acrylic=material('Klare leicht getönte Staubhaube',(.36,.43,.45),.18)
    bs=acrylic.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Alpha'].default_value=.13
    acrylic.diffuse_color=(.36,.43,.45,.13)
    # Dithered transparency exports an alpha material and avoids glossy solid glass.
    acrylic.surface_render_method='DITHERED'
    rim=material('Schmale polierte Acrylkanten',(.27,.34,.35),.28)
    rp=rim.node_tree.nodes.get('Principled BSDF');rp.inputs['Alpha'].default_value=.34
    rim.diffuse_color=(.27,.34,.35,.34)
    rim.surface_render_method='DITHERED'

    def empty(name, loc, parent=None):
        a=bpy.data.objects.new(name,None)
        bpy.context.collection.objects.link(a)
        a.parent=parent;a.location=loc
        return a
    def put(o,name,loc,m,p):
        o.name=name;o.parent=p;o.location=loc
        o.data.materials.append(m)
        return o
    def cube(name,loc,dimensions,m,p,bev=0,rot=0):
        bpy.ops.mesh.primitive_cube_add(size=1)
        o=bpy.context.object
        # Apply dimensions to vertices before parenting; bevel width in metres.
        for v in o.data.vertices:
            v.co.x*=dimensions[0];v.co.y*=dimensions[1];v.co.z*=dimensions[2]
        o.data.update()
        if m.get('console_photo_direction'):
            uv=o.data.uv_layers.active.data
            grain='z' if m['console_photo_direction']=='vertical' else ('y' if dimensions[1]>dimensions[0] else 'x')
            salt=loc[0]*.91+loc[1]*.83+loc[2]*1.17
            for face in o.data.polygons:
                a=max(range(3),key=lambda j:abs(face.normal[j]))
                plane=[j for j in range(3) if j!=a]
                direction=('xyz'.index(grain) if 'xyz'.index(grain) in plane
                           else max(plane,key=lambda j:dimensions[j]))
                cross=plane[1] if direction==plane[0] else plane[0]
                for li in face.loop_indices:
                    c=o.data.vertices[o.data.loops[li].vertex_index].co
                    uv[li].uv=(c[direction]/.90+salt,c[cross]/.73+salt*.51+(a==2)*.07)
        put(o,name,loc,m,p);o.rotation_euler.z=rot
        if bev:
            b=o.modifiers.new('Weich geölte Holzkante','BEVEL');b.width=bev;b.segments=2
            n=o.modifiers.new('Planflächen mit gewichteten Normalen','WEIGHTED_NORMAL');n.keep_sharp=True
        return o
    def cyl(name,loc,r,h,m,p,verts=40):
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=h)
        o=put(bpy.context.object,name,loc,m,p)
        for f in o.data.polygons:f.use_smooth=len(f.vertices)==4
        return o
    def rod(name,start,end,r,m,p):
        a,b=Vector(start),Vector(end);dv=b-a
        o=cyl(name,(a+b)*.5,r,dv.length,m,p,12)
        o.rotation_mode='QUATERNION'
        o.rotation_quaternion=Vector((0,0,1)).rotation_difference(dv.normalized())
        return o
    def arm_tube(name,points,r,p,m,r_end=None):
        # Catmull-Rom interpolation; a single continuous nickel tube, no
        # floating seams or elbows between individually posed rods.
        control=[Vector(x) for x in points];n=len(control);seconds=6
        path=[]
        for i in range(n-1):
            p0,p1,p2,p3=control[max(0,i-1)],control[i],control[i+1],control[min(n-1,i+2)]
            for j in range(seconds):
                t=j/seconds;t2=t*t;t3=t2*t
                path.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t2+(-p0+3*p1-3*p2+p3)*t3))
        path.append(control[-1]);v=[];faces=[];sides=10
        for i,q in enumerate(path):
            tangent=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
            a=tangent.cross(Vector((0,0,1))).normalized()
            b=tangent.cross(a).normalized()
            for j in range(sides):
                t=math.tau*j/sides
                radius=r if r_end is None else r+(r_end-r)*i/(len(path)-1)
                v.append(q+radius*(math.cos(t)*a+math.sin(t)*b))
        for i in range(len(path)-1):
            for j in range(sides):
                a=i*sides+j;b=i*sides+(j+1)%sides
                faces.append((a,b,b+sides,a+sides))
        faces.append(tuple(reversed(range(sides))))
        faces.append(tuple(range(len(v)-sides,len(v))))
        g=bpy.data.meshes.new(name);g.from_pydata(v,[],faces);g.update()
        for f in g.polygons:f.use_smooth=len(f.vertices)==4
        o=bpy.data.objects.new(name,g);bpy.context.collection.objects.link(o);o.parent=p
        o.data.materials.append(m)
        return o

    def turned_edge(name,profile,m,p):
        n=76
        vv=[(r*math.cos(math.tau*j/n),r*math.sin(math.tau*j/n),h) for r,h in profile for j in range(n)]
        faces=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)
               for i in range(len(profile)-1) for j in range(n)]
        g=bpy.data.meshes.new(name);g.from_pydata(vv,[],faces);g.update()
        for f in g.polygons:f.use_smooth=True
        o=bpy.data.objects.new(name,g);bpy.context.collection.objects.link(o);o.parent=p
        o.data.materials.append(m)
        return o

    def ring_mesh(name, radii, w, p, m, z=.0062):
        v=[];faces=[]
        for r in radii:
            start=len(v)
            for i in range(72):
                a=i*math.tau/72;s,c=math.sin(a),math.cos(a)
                v.extend(((c*(r-w/2),s*(r-w/2),z),(c*(r+w/2),s*(r+w/2),z)))
            for i in range(72):
                a=start+2*i;b=start+2*((i+1)%72)
                faces.append((a,a+1,b+1,b))
        g=bpy.data.meshes.new(name);g.from_pydata(v,[],faces);g.update()
        o=bpy.data.objects.new(name,g);bpy.context.collection.objects.link(o);o.parent=p
        o.data.materials.append(m)
        return o

    root=empty('RecordConsole', (2.90,1.30,0))
    root.rotation_euler.z=math.pi/2
    root['axis_description']='Local positive Y is the console front and points toward world negative X.'
    for u in (-.99,.99):
        cube('Massive Nussbaumwange',(u,0,.382),(.060,.55,.687),pane,root,.009)
        for f in (-.213,.213):
            cube('Kurze massive Konsole auf Füßen',(u*.94,f,.050),(.079,.075,.100),walnut,root,.008)
    cube('Nussbaumfront · durchgehende Platte',(0,0,.751),(2.09,.591,.059),warm,root,.012)
    cube('Unteres Holzsockelbrett',(0,0,.115),(2.06,.542,.060),walnut,root,.010)
    cube('Offenes Fach · Rückwand',(0,-.253,.402),(1.975,.022,.576),inner,root,.003)
    cube('Offenes Fach · alter Boden',(0,0,.186),(1.973,.518,.033),walnut,root,.005)
    # Slim raised lip with a real underside shadow and a narrow dark reveal.
    cube('Schmaler dunkler Schattenfalz',(0,.274,.698),(1.991,.007,.006),inner,root,.001)
    cube('Vorderer Nussbaum-Falz, bündig eingelassen',(0,.280,.717),(2.035,.010,.025),walnut,root,.003)
    cube('Unterer Nussbaum-Falz, bündig eingelassen',(0,.279,.139),(2.007,.010,.020),warm,root,.003)
    cube('Abgesetzte obere Frontkante',(0,.248,.663),(2.0,.049,.075),pane,root,.007)
    for u in (-.438,.392):
        cube('Senkrechte Fachtrennung',(u,-.007,.414),(.033,.488,.468),pane,root,.004)
    # Two real leaves on different hinges; leave them wide open for the
    # reference's visibly occupied archive shelf, and preserve the original pivots.
    dl=empty('RecordCabinetDoor_L',(-.958,.254,.388),root)
    dr=empty('RecordCabinetDoor_R',(.958,.254,.388),root)
    dl.rotation_euler.z=math.radians(86)
    dr.rotation_euler.z=math.radians(-86)
    for door,side in ((dl,1),(dr,-1)):
        cube('Türrahmen aus geöltem Nussbaum',(side*.248,0,0),(.496,.034,.399),warm,door,.006)
        cube('Rückgesetztes stehendes Türfüllholz',(side*.248,.014,0),(.430,.025,.326),pane,door,.005)
        cyl('Kleiner alter Messinggriff',(side*.426,.032,.006),.013,.018,brass,door,16).rotation_euler.x=math.pi/2
    cloth_colors=[(.126,.072,.041),(.099,.084,.056),(.081,.036,.027),(.156,.121,.081),(.047,.063,.064),
                  (.118,.092,.057),(.063,.039,.037),(.102,.054,.044),(.184,.131,.071),(.062,.075,.051)]
    covers=[material('Mattes, abgegriffenes Cover %02d'%i,c,.83) for i,c in enumerate(cloth_colors)]
    paper=material('Vergilbte schmale Etiketten am Rücken',(.47,.371,.244),.91)
    for i in range(34):
        lane=i//12;ix=i%12
        u=-.892+ix*.036+lane*.59
        h=.304+(.008*(i%4))
        o=cube('Plattenhülle · aufrecht %02d'%(i+1),(u,.110+(i%3)*.008,.204+h/2),(.021+(i%4)*.001,.246,h),
               covers[(i*7+i//4)%len(covers)],root,.002)
        o.rotation_euler.y=math.radians((-5 if i%7==6 else (2 if i%6==4 else 0)))
        if i%3!=1:
            cube('Schmaler beschriftbarer Rückenstreifen',(0,.124,h*.18),(.008,.002,.083),paper,o,.0005)
    # Real unbranded warm walnut deck, slightly inset from the edge of the
    # apron. The slab and feet remain inside the same .550 x .378 silhouette.
    deckX=.250
    cube('Plinth · niedrige unbeschriftete Nussbaumzarge',(deckX,-.018,.835),(.550,.378,.072),walnut,root,.0075)
    cube('Schallplattenspieler · bündig eingelassenes Nussbaumdeck',(deckX,-.018,.871),(.534,.362,.008),warm,root,.0025)
    for u in (-.218,.218):
        for v in (-.140,.140):
            cyl('Dunkler Gummifuß',(deckX+u,-.018+v,.7895),.024,.022,wax_foot,root,24)
    px,pz=deckX-.087,.911
    platter=empty('RecordPlatterPivot',(px,-.014,pz),root)
    platter['axis_description']='Local Z turns the platter and its record.'
    cyl('Dunkler Unterteller',(0,0,-.026),.151,.013,matte,platter,72)
    turned_edge('Gestufte umlaufende Kante aus warmem Nickel',
      [(.148,-.026),(.1534,-.024),(.154,-.0205),(.154,-.0079),(.1537,-.006),(.1515,-.0046),(.150,-.0039)],
      warm_nickel,platter)
    cyl('Feine dunkle Trennfuge am Tellerrand',(0,0,-.0052),.1534,.0032,rubber,platter,76)
    cyl('Rutschfeste Filzmatte',(0,0,-.004),.150,.005,rubber,platter,72)
    cyl('Schallplatte · tiefschwarzes Vinyl',(0,0,.001),.151,.006,vinyl,platter,80)
    ring_mesh('Hauchdünne Zierrillen im Vinyl', [.047+j*.0035 for j in range(29)],.00052,platter,groove,.00412)
    cyl('Unbeschrifteter gold-beiger Papierkreis',(0,0,.00445),.039,.00095,label,platter,40)
    cyl('Warme gebürstete Zentrierachse',(0,0,.0112),.0029,.016,warm_nickel,platter,20)
    qx=deckX+.147
    cyl('Runder dunkler Tonarmfuß',(qx,-.138,.890),.037,.018,charcoal,root,36)
    cyl('Versenktes Tonarmlager',(qx,-.138,.902),.024,.025,matte,root,32)
    cyl('Gedunkelter schmaler Lagerring',(qx,-.138,.913),.019,.005,charcoal,root,26)
    arm=empty('RecordToneArmPivot',(qx,-.138,.923),root)
    arm.rotation_euler.z=math.radians(33)
    cube('Kleines dunkles Tonarm-Gelenkgehäuse',(0,-.009,.004),(.033,.035,.034),charcoal,arm,.0032)
    rod('Gedämpftes rundes Gegengewicht',(0,-.045,.007),(0,-.025,.007),.0125,charcoal,arm)
    points=[(0,.006,.003),(0,.078,.002),(.001,.143,.001),(-.001,.187,0),(-.004,.225,-.0015)]
    arm_tube('Fast gerader, konisch zulaufender Tonarm',points,.0040,arm,charcoal,.0026)
    cube('Schmaler dunkler Headshell-Deckel',(-.005,.234,-.001),(.020,.028,.0046),charcoal,arm,.0017)
    cube('Warmroter Tonabnehmer unter dem Headshell',(-.006,.239,-.0035),(.014,.017,.0054),cartridge,arm,.0011)
    rod('Feiner dunkler Nadelträger',(-.007,.242,-.0055),(-.008,.245,-.007),.00082,charcoal,arm)
    rod('Matt gefasste Nadelspitze',(-.008,.245,-.007),(-.008,.245,-.008),.00036,warm_nickel,arm)
    cyl('Tonarmablage rechts',(qx+.017,.067,.899),.008,.042,matte,root,14)
    for u,v,r,h in ((.215,.125,.015,.020),(.220,.064,.010,.023)):
        cyl('Dunkler kleiner Knopf-Sockel',(deckX+u,v,.877),r*1.35,.005,matte,root,26)
        cyl('Gedunkelter unbeschrifteter Drehknopf',(deckX+u,v,.878+h/2),r,h,charcoal,root,30)
    # The acrylic box is genuinely hinged at its rear edge. Local +Y spans
    # forward in the closed pose (zero angle); 105° is the open display pose.
    lid=empty('RecordDustCoverHinge',(deckX,-.207,.887),root)
    lid.rotation_euler.x=math.radians(105)
    lid['closed_angle_degrees']=0.;lid['open_angle_degrees']=105.
    cube('Offene klare Staubhaube · breite Scheibe',(0,.181,.001),(.558,.363,.0042),acrylic,lid,.0008)
    for u in (-.277,.277):
        cube('Schmale seitliche Acrylwand',(u,.181,-.014),(.0038,.363,.029),acrylic,lid,.001)
        cube('Lichtkante seitlich',(u,.181,.003),(.0023,.363,.0024),rim,lid)
    cube('Schmale vordere Acrylkante',(0,.361,-.011),(.555,.0036,.024),rim,lid,.0008)
    for u in (-.179,.179):
        box=cube('Echtes Gehäuse der hinteren Klappachse',(deckX+u,-.205,.881),(.055,.027,.021),charcoal,root,.003)
        rod('Runde dunkle Scharnierwelle',(deckX+u-.026,-.207,.889),(deckX+u+.026,-.207,.889),.0042,charcoal,root)
        for k in (-.015,.015):
            cyl('Bündige dunkle Scharnierschraube',(deckX+u+k,-.198,.892),.0019,.0019,steel,root,12)
    # Two flat sleeves to the side of the player are part of the display,
    # not clutter or new actors. They stay entirely inside the walnut top.
    side=empty('RecordSleevesDisplay',(.746,.034,.7815),root)
    base=cube('Zwei flach abgelegte, abgegriffene Plattenhüllen',(0,0,.005),(.284,.265,.010),
              covers[1],side,.002,math.radians(-5))
    cube('Oberste Hülle in dunklem, stumpfem Ocker',(0,.004,.014),(.271,.252,.007),
         covers[8],side,.002,math.radians(4))
    cube('Schmales ausgeblichenes Papierschild',(.053,.081,.0176),(.094,.021,.0008),paper,side,.0003,math.radians(4))
    return root

"""Reference pouf, standalone native Blender metres (+Z up), no imported art."""
import math
import bpy

X,Y=1.37,.94
A,B=.494,.469
PIPING_Z=.418

def build():
    grp=bpy.data.collections.new('Lesezimmer · niedriger olivgrüner Samtpouf')
    bpy.context.scene.collection.children.link(grp)
    def noise(x,y):
        return ((x*1597334677 ^ y*3812015801 ^ 0x78F4AAB)*1274126177 & 65535)/65535-.5
    def image(name,p,N,data=False):
        a=bpy.data.images.new(name,width=N,height=N,alpha=False,float_buffer=True,is_data=data)
        a.pixels.foreach_set(p)
        if data:a.colorspace_settings.name='Non-Color'
        a.pack()
        return a
    N=128
    alb=[]; rough=[];normal=[]; cordalb=[]
    def fibers(x,y):
        v=x/N;w=y/N
        weave=math.sin(math.tau*(v*20+w*1.1+.19*math.sin(math.tau*w)))*math.cos(math.tau*(w*14+.06*math.sin(math.tau*v)))
        strands=.68*math.sin(math.tau*(v*36+.22*math.sin(w*math.tau*2)))+.32*math.cos(math.tau*(v*44+w))
        return .25*weave+.18*strands+.07*noise(x%N,y%N)
    for i in range(N*N):
        y,x=divmod(i,N);u=x/N;v=y/N
        broad=.45*math.cos(math.tau*(u*2-v))+.25*math.sin(math.tau*(v*3+u))+.18*math.sin(math.tau*(u+v*5))
        v0=fibers(x,y)
        rgb=(.146,.117,.052)
        tint=1+.205*broad+.20*v0
        alb.extend(tuple(c*tint for c in rgb)+(1,))
        cordalb.extend(tuple(c*(tint*1.13) for c in rgb)+(1,))
        r=.89+.041*broad-.018*v0
        rough.extend((r,r,r,1))
        nx=(fibers(x-1,y)-fibers(x+1,y))*.41;ny=(fibers(x,y-1)-fibers(x,y+1))*.41
        m=math.sqrt(nx*nx+ny*ny+1)
        normal.extend((.5+.5*nx/m,.5+.5*ny/m,.5+.5/m,1))
    fabric_map=image('Samt · olivbraune Florfärbung',alb,N)
    trim_map=image('Samt · fein abgesetzter Keder',cordalb,N)
    rough_map=image('Samt · gerichtete Mattheit',rough,N,True)
    normal_map=image('Samt · kleinteiliger Flor',normal,N,True)
    def surface(name,c):
        m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(.146,.117,.052,1)
        n=m.node_tree.nodes;l=m.node_tree.links;p=n.get('Principled BSDF')
        p.inputs['Roughness'].default_value=.92
        p.inputs['Specular IOR Level'].default_value=.24
        p.inputs['Sheen Weight'].default_value=.34
        p.inputs['Sheen Roughness'].default_value=.80
        p.inputs['Sheen Tint'].default_value=(.24,.185,.092,1)
        def tex(img):
            t=n.new('ShaderNodeTexImage');t.image=img;t.interpolation='Linear';return t
        l.new(tex(c).outputs['Color'],p.inputs['Base Color'])
        l.new(tex(rough_map).outputs['Color'],p.inputs['Roughness'])
        shade=n.new('ShaderNodeNormalMap');shade.inputs['Strength'].default_value=.31
        l.new(tex(normal_map).outputs['Color'],shade.inputs['Color'])
        l.new(shade.outputs['Normal'],p.inputs['Normal'])
        return m
    m=surface('Samtpouf · erdiges Tee-Oliv',fabric_map)
    trim=surface('Samtpouf · genähte Keder und Knopf',trim_map)
    circle=112
    # Short rounded heel, then a substantial upright stuffed wall, followed
    # by a distinctly rounded crown and central tucked button well.
    profile=[
        (0.001,0),(.68,0),(.812,.010),(.896,.026),(.948,.055),
        (.975,.095),(.984,.145),(.988,.208),(.984,.270),(.975,.327),
        (.960,.372),(.944,.398),(.925,.418),
        (.903,.441),(.869,.467),(.825,.492),(.771,.513),(.704,.528),(.621,.540),
        (.550,.546),(.468,.548),(.395,.545),(.327,.538),(.258,.524),(.191,.509),
        (.133,.492),(.094,.483),(.063,.478),(.032,.477),(.001,.476),
    ]
    def profile_point(rad,h,t):
        phase=t*17+math.sin(t*5+.42)*.55+.18*math.sin(t*9)
        fine=t*35+.45*math.sin(t*8)
        wave=(.5+.5*math.cos(phase))**3
        fine_wave=(.5+.5*math.sin(fine))**4
        if h<=PIPING_Z:
            near=max(0.,min(1.,(h-.19)/.206))
            rad-=near*(.014*wave+.0041*fine_wave)
            z=h+near*.0019*math.sin(t*13+.4)
        else:
            flutter=math.sin(math.pi*max(0.,min(1.,(rad-.04)/.91)))**.68
            z=h-flutter*(.0102*wave+.0036*fine_wave)+.0013*math.sin(t*7+.35)*flutter
            rad-=flutter*.005*wave
        return (X+A*rad*math.cos(t),Y+B*rad*math.sin(t),z)
    points=[profile_point(r,z,i*math.tau/circle) for r,z in profile for i in range(circle)]
    faces=[]
    for j in range(len(profile)-1):
        for i in range(circle):
            q=(i+1)%circle
            faces.append((j*circle+i,j*circle+q,(j+1)*circle+q,(j+1)*circle+i))
    faces.append(tuple(reversed(range(circle))))
    faces.append(tuple(range((len(profile)-1)*circle,len(profile)*circle)))
    mesh=bpy.data.meshes.new('Dichter Samt · gerader zylindrischer Körper und eingezogene Krone')
    mesh.from_pydata(points,[],faces);mesh.update()
    chart=mesh.uv_layers.new(name='Samtflor: zylindrischer Körper und planare Krone')
    for f in mesh.polygons:
        f.use_smooth=True
        cap=len(f.vertices)>4 or min(f.vertices)//circle>=12
        seam=any(i%circle==0 for i in f.vertices) and any(i%circle==circle-1 for i in f.vertices)
        for l in f.loop_indices:
            idx=mesh.loops[l].vertex_index;j,i=divmod(idx,circle)
            if cap:
                x,y,z=points[idx];chart.data[l].uv=(.5+(x-X)/A,.5+(y-Y)/B)
            else:
                u=(circle if seam and i==0 else i)/circle
                chart.data[l].uv=(u*3.0,profile[j][1]/PIPING_Z*.95)
    pouf=bpy.data.objects.new('Olivsamt · runder Pouf mit radialen Kräuseln',mesh)
    grp.objects.link(pouf);mesh.materials.append(m)

    # Piping follows the slightly imperfect upholstered wall.
    def piping():
        q=10;diam=.0051;verts=[]
        for i in range(circle):
            t=i*math.tau/circle;x,y,z=profile_point(.932,PIPING_Z,t)
            for k in range(q):
                v=k*math.tau/q;dr=diam*math.cos(v)
                verts.append((x+dr*math.cos(t),y+dr*math.sin(t),z+diam*math.sin(v)))
        quads=[(i*q+k,((i+1)%circle)*q+k,((i+1)%circle)*q+(k+1)%q,i*q+(k+1)%q)
          for i in range(circle) for k in range(q)]
        data=bpy.data.meshes.new('Paspel · 75 % Höhe');data.from_pydata(verts,[],quads);data.update()
        uv=data.uv_layers.new(name='Samtfaden um den Saum')
        for f in data.polygons:
            f.use_smooth=True
            io=[x//q for x in f.vertices];ko=[x%q for x in f.vertices]
            for l in f.loop_indices:
                a,k=divmod(data.loops[l].vertex_index,q)
                u=circle if a==0 and circle-1 in io else a
                v=q if k==0 and q-1 in ko else k
                uv.data[l].uv=(u/circle*5.,v/q)
        o=bpy.data.objects.new('Paspel · geschlossene Naht am oberen Rand',data)
        grp.objects.link(o);data.materials.append(trim)
    piping()
    bpy.ops.mesh.primitive_uv_sphere_add(segments=28,ring_count=14,radius=1,location=(X,Y,.4835))
    b=bpy.context.object;b.name='Samtknopf · tief in der eingezogenen Krone';b.dimensions=(.051,.045,.017)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for col in list(b.users_collection):col.objects.unlink(b)
    grp.objects.link(b);b.data.materials.append(trim)
    for f in b.data.polygons:f.use_smooth=True
    return grp

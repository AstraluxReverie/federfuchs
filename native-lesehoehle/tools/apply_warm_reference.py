"""Private Unity art pass: change window mullions, select finishes and the sofa lamp."""
import json, math, struct, sys
from pathlib import Path

def read(path):
    data=Path(path).read_bytes()
    magic, version, length=struct.unpack_from('<4sII',data)
    assert (magic,version,length)==(b'glTF',2,len(data))
    n,k=struct.unpack_from('<I4s',data,12)
    assert k==b'JSON'
    b,k=struct.unpack_from('<I4s',data,20+n)
    assert k==b'BIN\0' and 28+n+b==len(data)
    return json.loads(data[20:20+n]), data[28+n:]

def write(path,d,buf):
    j=json.dumps(d,ensure_ascii=False,separators=(',',':')).encode()
    j+=b' '*(-len(j)%4)
    buf+=b'\0'*(-len(buf)%4)
    Path(path).write_bytes(struct.pack('<4sII',b'glTF',2,28+len(j)+len(buf))+
        struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(buf),b'BIN\0')+buf)

def meshdata(paths):
    pos=[]; norm=[]; uv=[]; idx=[]
    sides=10; steps=32
    for cp,thin,thick in paths:
        base=len(pos)
        for i in range(steps+1):
            t=i/steps; s=1-t
            x,y=[s**3*a+3*s*s*t*b+3*s*t*t*c+t**3*d for a,b,c,d in zip(*cp)]
            dx,dy=[3*s*s*(b-a)+6*s*t*(c-b)+3*t*t*(d-c) for a,b,c,d in zip(*cp)]
            mag=math.hypot(dx,dy); nx,ny=-dy/mag,dx/mag
            radius=thin+(thick-thin)*math.sin(t*math.pi*.88)
            assert math.hypot(x,y)+radius<1.713
            for j in range(sides+1):
                q=2*math.pi*j/sides; h,v=math.cos(q),math.sin(q)
                pos.append((-.93+x+radius*h*nx,2.01+y+radius*h*ny,-6.291+radius*v*.84))
                nz=v/.84; nm=math.hypot(h,nz)
                norm.append((h*nx/nm,h*ny/nm,nz/nm))
                uv.append((j/sides,t*2.7))
                if i<steps and j<sides:
                    a=base+i*(sides+1)+j; b=a+sides+1
                    idx.extend([a,a+1,b,b,a+1,b+1])
    return pos,norm,uv,idx

def apply(src,dest):
    old,bin0=read(src)
    d=json.loads(json.dumps(old)); buf=bytearray(bin0)
    sc=d['scenes'][d.get('scene',0)]['nodes']
    removed=[i for i,n in enumerate(d['nodes']) if n.get('name','').startswith('Rundfenster_Kreuz ')]
    assert len(removed)==3 and all(i in sc for i in removed)
    mat=d['meshes'][d['nodes'][removed[0]]['mesh']]['primitives'][0]['material']
    for i in removed: sc.remove(i); d['nodes'][i].pop('mesh')
    def acc(values,code,components,target,bounds=False):
        buf.extend(b'\0'*(-len(buf)%4))
        start=len(buf)
        fmt='<'+code*components
        for row in values: buf.extend(struct.pack(fmt,*row))
        view=len(d['bufferViews'])
        d['bufferViews'].append(dict(buffer=0,byteOffset=start,byteLength=len(buf)-start,target=target))
        a=dict(bufferView=view,componentType={'f':5126,'H':5123}[code],
               count=len(values),type={1:'SCALAR',2:'VEC2',3:'VEC3'}[components])
        if bounds:
            a['min']=[min(c) for c in zip(*values)]; a['max']=[max(c) for c in zip(*values)]
        d['accessors'].append(a)
        return len(d['accessors'])-1
    # Lower trunk fork and two side-to-crown ogees, inside the original oak ring.
    trunk=((0,-1.647),(-.38,-.55),(.39,.61),(0,1.647))
    left=((-1.621,-.30),(-.96,-.41),(-.74,.94),(-1.020,1.29))
    right=((1.617,-.32),(.89,-.40),(.64,.94),(1.044,1.27))
    def point(cp,t):
        s=1-t
        return tuple(s**3*a+3*s*s*t*b+3*s*t*t*c+t**3*d for a,b,c,d in zip(*cp))
    paths=[
        (trunk,.036,.051),(left,.028,.041),(right,.028,.041),
        ((point(left,.61),(-.65,.53),(-.29,.83),point(trunk,.79)),.021,.030),
        ((point(right,.54),(.67,.54),(.31,.73),point(trunk,.73)),.021,.030),
    ]
    p,n,uv,ix=meshdata(paths)
    attrib=dict(POSITION=acc(p,'f',3,34962,True),NORMAL=acc(n,'f',3,34962),TEXCOORD_0=acc(uv,'f',2,34962))
    d['meshes'].append(dict(name='Rundfenster · geschwungene Eichenstreben',
        primitives=[dict(attributes=attrib,indices=acc([(i,) for i in ix],'H',1,34963,True),material=mat)]))
    sc.append(len(d['nodes']))
    d['nodes'].append(dict(mesh=len(d['meshes'])-1,name='Rundfenster · geschwungene Eichenstreben'))
    for m in d['materials']:
        name=m.get('name',''); pbr=m.get('pbrMetallicRoughness',{})
        if name.startswith(('Oak plank','Ceiling matte oak','Aged oak beams','Window waxed aged oak')):
            if 'baseColorTexture' in pbr:
                pbr['baseColorFactor']=[.97,.83,.68,1]
            else:
                r,g,b,a=pbr['baseColorFactor']
                pbr['baseColorFactor']=[r*1.04,g*.94,b*.79,a]
            pbr['roughnessFactor']=max(.65,pbr.get('roughnessFactor',1))
        if name.startswith('Ivy ') and 'baseColorFactor' in pbr:
            r,g,b,a=pbr['baseColorFactor']
            pbr['baseColorFactor']=[r*.86,g*.92,b*.84,a]
            pbr['roughnessFactor']=.76
    # Put the lamp in front of the sofa rather than across the route along the shelves.
    # All parts are scene roots. Keep the bulb, shade and stand in registration.
    lamp=[i for i,n in enumerate(old['nodes']) if n.get('name','').startswith('FF_SofaLamp')]
    assert len(lamp)==9 and all(i in sc for i in lamp)
    for i in lamp:
        x,y,z=d['nodes'][i].get('translation',[0,0,0])
        d['nodes'][i]['translation']=[x+.98,y,z]
    assert all(o==n for i,(o,n) in enumerate(zip(old['nodes'],d['nodes'])) if i not in removed+lamp)
    assert d['meshes'][:-1]==old['meshes'] and d['images']==old['images'] and bytes(buf).startswith(bin0)
    d['buffers'][0]['byteLength']=len(buf)
    write(dest,d,buf)
    rd, rb=read(dest)
    assert rd==d and rb[:len(bin0)]==bin0
    print(f'{len(removed)} straight bars replaced; {len(paths)} curved members, {len(ix)//3} triangles; existing textures unchanged; all nine lamp parts moved together.')

if __name__=='__main__':
    apply(*sys.argv[1:])

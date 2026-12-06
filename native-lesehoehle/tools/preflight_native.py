"""Read-only native Unity source gate. Passing is not a Unity or iPhone run."""
import argparse, collections, hashlib, json, re, sys, struct
from pathlib import Path
from apply_warm_reference import read

def need(ok,message):
    if not ok:
        raise ValueError(message)
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--release',action='store_true',help='Also require real Unity captures and both integration bindings.')
    parser.add_argument('--run',type=Path,help='Exact directory returned by this candidate’s Unity runner.')
    args=parser.parse_args()
    base=Path(__file__).resolve().parents[1]
    project=base/'Unity'
    f=project/'Assets/Federfuchs'
    glb=f/'Art/reference-interactive-room.glb'
    d,bin0=read(glb)
    names=collections.Counter(o.get('name') for o in d['nodes'])
    gen=(f/'Editor/MakeReferenceRoom.cs').read_text()
    tags=set(re.findall(r'(?<!\.)\bFind\("([^"]+)"',gen))
    for tag in tags: need(names[tag]==1,f'Expected one native marker: {tag}')
    need(not {'KHR_draco_mesh_compression','EXT_meshopt_compression'} & set(d.get('extensionsRequired',[])),
         'Room needs an external mesh decoder.')
    mesh_list=d['meshes']; accessors=d['accessors']; views=d['bufferViews']
    rich=0
    for o in d['nodes']:
        if not o.get('name','').startswith(('Sofa ·','Burgunderwolldecke')) or 'mesh' not in o: continue
        for primitive in mesh_list[o['mesh']]['primitives']:
            m=d['materials'][primitive['material']]['pbrMetallicRoughness']
            if 'baseColorTexture' not in m: continue
            need('TEXCOORD_0' in primitive['attributes'], f"Missing cloth UVs: {o['name']}")
            tex=d['textures'][m['baseColorTexture']['index']]
            img=d['images'][tex['source']]
            bv=views[img['bufferView']]; src=bv.get('byteOffset',0)
            need(src+bv['byteLength']<=len(bin0),'Missing embedded cloth texture bytes')
            sig=bin0[src:src+8]
            need(sig.startswith((b'\x89PNG\r\n\x1a\n',b'\xff\xd8\xff')),'Unsupported cloth texture header')
            rich+=1
    need(rich>6,'Expected textured sofa and blanket surfaces')
    need(names['Rundfenster · geschwungene Eichenstreben']==1,'Curved window bars missing')
    markers=('FF_SofaLamp gedrehter Standfuß','FF_SofaLamp sichtbare Birne')
    for key in markers: need(names[key]==1,f'Lamp marker: {key}')
    foot=next(o for o in d['nodes'] if o.get('name')==markers[0]); footmesh=mesh_list[foot['mesh']]
    bounds=[accessors[p['attributes']['POSITION']]['min'][0] for p in footmesh['primitives']]
    need(min(bounds)+foot['translation'][0]>-1.82,'Lamp projects into side table buffer.')
    clipnames=re.search(r'controls.Tracks=new\[\]\{([^}]+)\}',gen)
    need(clipnames is not None,'No local soundtrack wired')
    audio=re.findall(r'"([^"]+)"',clipnames.group(1))
    for a in audio:
        p=f/'Reference'/f'{a}.mp3'
        need(p.is_file() and p.stat().st_size>10000,f'Missing track bytes: {a}')
    print(f'Unity source preflight OK: {len(tags)} unique anchors, {rich} textured sofa/decke surfaces, {len(audio)} packaged tracks.')
    print('GLB SHA-256:',hashlib.sha256(glb.read_bytes()).hexdigest())
    if not args.release: return 0
    issues=[]
    if not args.run: issues.append('Missing authentic Editor run')
    else:
        files={'Federfuchs-Unity-URP.png':(1440,900),'Federfuchs-Unity-Hochformat.png':(900,1440),
               'Federfuchs-Unity-Rueckblick.png':(1440,900)}
        for name,expected in files.items():
            p=args.run/name
            if (not p.is_file() or p.stat().st_size<10240 or
                not p.read_bytes().startswith(b'\x89PNG\r\n\x1a\n') or
                struct.unpack('>II',p.read_bytes()[16:24])!=expected): issues.append('Invalid/missing '+name)
        p=args.run/'Unity-render.txt'
        if not p.is_file() or 'graphics=Null' in p.read_text() or 'scene=Assets/Federfuchs/ReferenceFirst.unity' not in p.read_text():
            issues.append('Missing authentic non-null URP metadata')
        p=args.run/'editor.log'
        if not p.is_file() or 'FEDERFUCHS_UNITY_CAPTURE_OK' not in p.read_text(errors='replace'):
            issues.append('Missing successful editor log marker')
    if 'FF_CanonicalSecretDoorHinge' not in names:
        issues.append('Canonical secret door + adjoining writing room not integrated')
    if not any((f/'Art').glob('Veronimus-*.glb')):
        issues.append('No staged Vero avatar asset')
    issues.append('Physical iPhone/play-mode acceptance is a separate manual release condition')
    for issue in issues: print('NOT RELEASED:',issue,file=sys.stderr)
    return 3

if __name__=='__main__':
    try: sys.exit(main())
    except (ValueError, KeyError) as e:
        print('PREFLIGHT ERROR:',e,file=sys.stderr)
        sys.exit(1)

"""Local-only acceptance checks for a user-supplied private integration ZIP.
No uploads, no extraction of untrusted archive paths, no Unity claims."""
import argparse, hashlib, json, pathlib, re, struct, zipfile

def glb(data):
    if len(data)<20 or struct.unpack_from('<4sII',data)!=(b'glTF',2,len(data)):
        raise ValueError('invalid GLB header')
    pos=12; chunks=[]
    while pos<len(data):
        if pos+8>len(data): raise ValueError('truncated chunk')
        size,kind=struct.unpack_from('<I4s',data,pos);pos+=8
        if size%4 or pos+size>len(data): raise ValueError('invalid chunk length')
        chunks.append((kind,data[pos:pos+size]));pos+=size
    if not chunks or chunks[0][0]!=b'JSON': raise ValueError('missing GLB JSON')
    j=json.loads(chunks[0][1]);nodes=j.get('nodes',[])
    for skin in j.get('skins',[]):
        if not skin.get('joints') or any(type(i)!=int or i<0 or i>=len(nodes) for i in skin['joints']):
            raise ValueError('invalid skin joints')
    return {'meshes':len(j.get('meshes',[])),'skins':len(j.get('skins',[])),
            'joints':sum(len(s['joints']) for s in j.get('skins',[])),
            'animations':len(j.get('animations',[])),'materials':len(j.get('materials',[]))}

def verify(path):
    with zipfile.ZipFile(path) as z:
        names=z.namelist()
        if len(set(names))!=len(names): raise ValueError('duplicate archive entries')
        for n in names:
            if '\\' in n or pathlib.PurePosixPath(n).is_absolute() or '..' in pathlib.PurePosixPath(n).parts: raise ValueError('unsafe archive path')
        if sum(i.file_size for i in z.infolist())>1024**3: raise ValueError('archive exceeds local limit')
        entries={}
        for line in z.read('SHA256SUMS.txt').decode().splitlines():
            if not line.strip(): continue
            h,n=line.split('  ',1)
            if not re.fullmatch('[a-fA-F0-9]{64}',h) or n in entries: raise ValueError('invalid manifest')
            entries[n]=h.lower()
        actual={n for n in names if not n.endswith('/') and n!='SHA256SUMS.txt'}
        if set(entries)!=actual: raise ValueError('manifest coverage mismatch')
        for n,h in entries.items():
            if hashlib.sha256(z.read(n)).hexdigest()!=h: raise ValueError('hash mismatch: '+n)
        assets={n:glb(z.read(n)) for n in sorted(actual) if n.endswith('.glb')}
        if not assets: raise ValueError('no GLB assets')
        return {'hashes_verified':len(entries),'assets':assets,'unity_executed':False,
                'animation_playback_verified':False,'live_model_transport_verified':False}

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('archive');args=p.parse_args()
    print(json.dumps(verify(args.archive),indent=2))

"""Map the complex Blender glass to a portable glTF alpha-blended material."""
import json,struct,hashlib,sys
from pathlib import Path
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).parent/'output'/'reference-individual-models.glb'
data=src.read_bytes()
assert struct.unpack_from('<4sII',data)==(b'glTF',2,len(data))
n,t=struct.unpack_from('<I4s',data,12);assert t==b'JSON'
d=json.loads(data[20:20+n])
glass=[m for m in d['materials'] if 'gewölbtes Kaminglas' in m.get('name','')]
assert len(glass)==1
mat=glass[0]
mat['alphaMode']='BLEND'
mat['doubleSided']=True
mat.pop('extensions',None)
mat['pbrMetallicRoughness']={'baseColorFactor':[.37,.25,.16,.09],'metallicFactor':0,'roughnessFactor':.24}
doc=json.dumps(d,separators=(',',':'),ensure_ascii=False).encode()
doc+=b' '*(-len(doc)%4)
tail=data[20+n:]
out=struct.pack('<4sIII4s',b'glTF',2,20+len(doc)+len(tail),len(doc),b'JSON')+doc+tail
dst=src.with_name(src.stem+'-portable.glb')
dst.write_bytes(out)
print('Portable alpha blend mapped only for curved firebox glass.',len(out),hashlib.sha256(out).hexdigest())

import hashlib, json, struct, tempfile, unittest, zipfile
from pathlib import Path
from verify import verify, glb
def fixture():
    raw=json.dumps({'asset':{'version':'2.0'},'nodes':[{}],'skins':[{'joints':[0]}]}).encode()
    raw+=b' '*((-len(raw))%4)
    return struct.pack('<4sII',b'glTF',2,20+len(raw))+struct.pack('<I4s',len(raw),b'JSON')+raw
class Acceptance(unittest.TestCase):
    def test_asset(self):
        self.assertEqual(glb(fixture())['joints'],1)
        self.assertEqual(glb(fixture())['animations'],0)
        with self.assertRaises(ValueError): glb(fixture()[:-1])
    def test_archive(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'fixture.zip';b=fixture()
            with zipfile.ZipFile(p,'w') as z:
                z.writestr('model.glb',b);z.writestr('SHA256SUMS.txt',hashlib.sha256(b).hexdigest()+'  model.glb\n')
            self.assertEqual(verify(p)['hashes_verified'],1)
            with zipfile.ZipFile(p,'a') as z:z.writestr('unexpected.txt','not in manifest')
            with self.assertRaises(ValueError): verify(p)
if __name__=='__main__':unittest.main()

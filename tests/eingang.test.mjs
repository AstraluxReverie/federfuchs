import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
const read = file => readFileSync(new URL('../' + file, import.meta.url), 'utf8');
test('Eingangsseiten sind identisch und funktionieren ohne JavaScript über einen echten Link', () => {
  const page = read('index.html');
  assert.equal(page, read('entrance.html'));
  assert.match(page, /<a [^>]+href="interior\.html\?v=062&amp;entry=door"/);
  assert.match(page, /assets\/buchhaim-strasse\.webp\?v=040/);
  assert.doesNotMatch(page, /type="file"/);
});
test('Motive, freigestellte Bedienelemente und Türflügel liegen im Release', () => {
  for(const name of ['buchhaim-strasse','tuerfluegel','blick-links','blick-rechts','blick-oben','blick-unten','buchmenue','tuerblick-hd']){
    const b=readFileSync(new URL('../assets/'+name+'.webp',import.meta.url));
    assert.equal(b.toString('ascii',0,4),'RIFF', name);
    assert.equal(b.toString('ascii',8,12),'WEBP', name);
  }
});
test('Bewegungsgrenzen halten das Bild bei jedem Blick vollständig in der Bühne',async()=>{
  const {sceneLayout,nudgeLook}=await import('../entrance-geometry.mjs');
  for(const [w,h] of [[1440,810],[390,340],[320,340],[844,390]]){
    const base=sceneLayout(w,h,{x:0,y:0,zoom:1});
    for(const [dx,dy] of [[-1,-1],[1,1],[1,-1],[-1,1]]){
      const look=nudgeLook(base.look,dx*5,dy*5);
      const q=sceneLayout(w,h,look);
      assert(q.width*q.look.zoom/2-Math.abs(q.x)>=w/2-.001);
      assert(q.height*q.look.zoom/2-Math.abs(q.y)>=h/2-.001);
      assert(Math.abs(look.x)<=1&&Math.abs(look.y)<=1);
    }
    assert(sceneLayout(w,h,{x:1,y:0,zoom:1}).x <= sceneLayout(w,h,{x:-1,y:0,zoom:1}).x);
  }
});
test('Aktuelle Version und 3D-Türeinstieg bleiben gekoppelt',()=>{
  const inside=read('interior.html');
  assert.match(inside,/const initialArea=entryArea\(location.search\)/);
  assert.match(inside,/setWalkMode\(true\);applyHouseView\(true\)/);
  assert.match(inside,/sw\.js\?v=062/);
  assert.match(read('sw.js'),/federfuchs-assets-v062/);
});
test('Originalregal steht im Manifest und ist ein vollständiges GLB v2',()=>{
  const manifest=JSON.parse(read('assets/manifest.json'));
  const shelf=manifest.models.find(m=>m.slot==='ff_shelf_original');
  assert.equal(shelf?.approved,true);
  const bytes=readFileSync(new URL('../assets/'+shelf.file,import.meta.url));
  assert.equal(bytes.toString('ascii',0,4),'glTF');
  assert.equal(bytes.readUInt32LE(4),2);
  assert.equal(bytes.readUInt32LE(8),bytes.length);
});

import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const path=p=>new URL('../'+p,import.meta.url);
test('Lio begrüßt im Laden, liest danach und schläft nachts im oberen Lesezimmer',async()=>{
 const {planLio}=await import('../lio-behavior.mjs');
 assert.deepEqual(planLio({mood:'evening',area:'shop',near:true,greeted:false}),{place:'counter',action:'Wave'});
 assert.deepEqual(planLio({mood:'evening',area:'shop',near:true,greeted:true}),{place:'counter',action:'Read'});
 assert.deepEqual(planLio({mood:'night',area:'nook',greeted:true}),{place:'fire',action:'Sleep'});
 assert.deepEqual(planLio({mood:'day',area:'nook',greeted:true}),{place:'counter',action:'Read'});
});
test('GLB enthält Texturen, Poseknoten und alle abspielbaren Animationen',()=>{
 const b=readFileSync(path('assets/lio-federfuchs.glb'));
 assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);
 assert.equal(b.readUInt32LE(8),b.length);
 const g=JSON.parse(b.toString('utf8',20,20+b.readUInt32LE(12)));
 assert(g.textures?.length>=2);
 for(const name of ['BodyPose','FaceAim','HeadTilt','Paw_L','TailPivot','PagePivot'])assert(g.nodes.some(n=>n.name===name),name);
 for(const name of ['Idle','Wave','Read','Sleep'])assert(g.animations.some(n=>n.name===name && n.channels.length>=3),name);
 assert(b.length<2_000_000);
});
test('Innenwelt lädt Lio als Modell am Tresen; kein Sprite oder Arbeitsstatus',()=>{
 const html=readFileSync(path('interior.html'),'utf8');
 assert.match(html,/createLioResident\(THREE,\{[^}]*counter[^}]*stove[^}]*louie/s);
 assert.match(html,/lio\.update\(dt,/);
 const code=readFileSync(path('lio-resident.js'),'utf8');
 assert.match(code,/assets\/lio-federfuchs\.glb/);
 assert.doesNotMatch(code,/SpriteMaterial|fetch\(/);
});
test('Der eingebundene Three.js-Loader spielt Winken, Umblättern und Einrollen ab',async()=>{
 const {register}=await import('node:module');register('./lio-loader-hook.mjs',import.meta.url);
 globalThis.self=globalThis;
 // Node provides no browser bitmap type. Parse the embedded texture header;
 // Three.js still loads the real GLB, complete materials, nodes and tracks.
 globalThis.createImageBitmap=async blob=>{
  const a=new DataView(await blob.arrayBuffer());
  const png=a.byteLength>24&&a.getUint32(0)===0x89504e47;
  return {width:png?a.getUint32(16):256,height:png?a.getUint32(20):256,close(){}};
 };
 const THREE=await import('../vendor/three.module.min.js');
 const {GLTFLoader}=await import('../vendor/loaders/GLTFLoader.js');
 const b=readFileSync(path('assets/lio-federfuchs.glb'));
 const model=await new GLTFLoader().parseAsync(Uint8Array.from(b).buffer,'');
 assert(model.scene.getObjectByName('FaceAim'));
 const check=(clipName,nodeName)=>{
  const clip=model.animations.find(c=>c.name===clipName),object=model.scene.getObjectByName(nodeName);
  assert(clip?.duration>0&&object);
  const mix=new THREE.AnimationMixer(model.scene),action=mix.clipAction(clip);
  const sample=()=>[...object.position.toArray(),...object.quaternion.toArray(),...object.scale.toArray()];
  const poses=[];
  action.setLoop(THREE.LoopOnce,1).play();action.clampWhenFinished=true;
  for(let n=0;n<12;n++){mix.setTime(clip.duration*n/12);poses.push(sample());}
  assert(new Set(poses.map(p=>p.map(x=>Math.round(x*1000)).join(','))).size>=3,clipName);
  mix.stopAllAction();
 };
 check('Wave','Paw_L');check('Read','PagePivot');check('Sleep','BodyPose');
});

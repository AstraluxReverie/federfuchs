import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const path=p=>new URL('../'+p,import.meta.url);
test('Der Freigang von der Tür zur Theke bleibt frei und der neue Sofaplatz kollidiert',async()=>{
 const {shopFinishObstacles,reachesShopFixture}=await import('../shop-finish.mjs');
 assert.equal(shopFinishObstacles.length,2);
 for(const [x,z] of [[0,3.95],[-2.63,3.95],[-3.72,3.95],[-4.43,3.44]])assert(!reachesShopFixture(x,z,.19));
 assert(reachesShopFixture(4,4.6,.19));
 assert(reachesShopFixture(-7.93,2.2,.19));
});
test('GLB enthält alle beobachteten Raumteile und bleibt im mobilen Assetbudget',async()=>{
 const b=readFileSync(path('assets/federfuchs-shop-slice.glb'));
 assert.equal(b.toString('ascii',0,4),'glTF');assert.equal(b.readUInt32LE(4),2);
 assert.equal(b.readUInt32LE(8),b.length);
 assert(b.length<=2_500_000);
 const g=JSON.parse(b.toString('utf8',20,20+b.readUInt32LE(12)));
 const {shopFinishChunks}=await import('../shop-finish.mjs');
 for(const n of shopFinishChunks)assert(g.nodes.some(x=>x.name===n),n);
 assert.equal(g.animations?.length??0,0);
 assert(g.textures?.length>=4);
});
test('Sichtpaket lässt separate Originalregale und Kollision bestehen',()=>{
 const html=readFileSync(path('interior.html'),'utf8');
 assert.match(html,/installShopFinish\(\)/);
 assert.match(html,/shopFinishCollides/);
 assert.match(html,/ShopShelfWestRear[^\n]*visible=false/);
 assert.match(html,/ff_shelf_original/);
 assert.match(html,/hiddenPickMaterial/);
});
test('Three.js lädt die Raumteile an den gemessenen Stellen',async()=>{
 const {register}=await import('node:module');register('./lio-loader-hook.mjs',import.meta.url);
 globalThis.self=globalThis;
 globalThis.createImageBitmap=async blob=>{await blob.arrayBuffer();return {width:512,height:512,close(){}};};
 const THREE=await import('../vendor/three.module.min.js');
 const {GLTFLoader}=await import('../vendor/loaders/GLTFLoader.js');
 const b=readFileSync(path('assets/federfuchs-shop-slice.glb'));
 const {scene}=await new GLTFLoader().parseAsync(Uint8Array.from(b).buffer,'');
 scene.updateMatrixWorld(true);
 const sofa=new THREE.Box3().setFromObject(scene.getObjectByName('ShopWindowSofa'));
 assert(sofa.min.x>=2.71&&sofa.max.x<=5.28&&sofa.max.y>1.6&&sofa.max.z<5.10);
 const floor=new THREE.Box3().setFromObject(scene.getObjectByName('ShopFloorboards'));
 assert(floor.min.y>.175&&floor.min.y<.182&&floor.max.y<.183);
});

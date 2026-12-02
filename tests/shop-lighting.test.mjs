import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {bakeShopFloor,installShopFloorFinish,shopFloorFinishAt,shopFloorUV,shopLightCue} from '../shop-lighting.mjs';

test('baked texture grounds the static sofa and edges without ghost shading for editable furniture',()=>{
  const edge=shopFloorFinishAt(8.7,0), open=shopFloorFinishAt(7.7,0), sofa=shopFloorFinishAt(4.0,4.35), aisle=shopFloorFinishAt(-1.5,3.98);
  assert(edge.ao<open.ao-.18);
  assert(sofa.ao<shopFloorFinishAt(4,3.45).ao-.23);
  assert(shopFloorFinishAt(-4.5,2.65).ao>.95); // no baked shadow for editable counter
  assert(aisle.roughness<open.roughness-.11);
  assert(shopFloorFinishAt(0,4.98).ao>.96); // entrance has no continuous skirting
});
test('bake UV aligns a single small packed texture from the walkable threshold to the front wall',()=>{
  const {pixels,width,height}=bakeShopFloor();
  assert.equal(pixels.length,width*height*4);
  assert(pixels.byteLength<=131072);
  const x=4,z=4.35,[u,v]=shopFloorUV(x,z), i=(Math.round(v*(height-1))*width+Math.round(u*(width-1)))*4;
  const {ao,roughness}=shopFloorFinishAt(x,z);
  assert(Math.abs(pixels[i]/255-ao)<.05);
  assert(Math.abs(pixels[i+1]/255-roughness)<.05);
  assert.equal(pixels[i+3],255);
});
test('local window bounce falls off at night and never lights other floors as a permanent global fill',()=>{
  assert.equal(shopLightCue('day',false).windowBounce,0);
  assert(shopLightCue('day',true).windowBounce>shopLightCue('evening',true).windowBounce);
  assert(shopLightCue('evening',true).windowBounce>shopLightCue('night',true).windowBounce);
  assert(shopLightCue('night',true).pendantRange<9);
  assert(shopLightCue('night',true).pendantScale>shopLightCue('day',true).pendantScale);
  assert.equal(shopLightCue('broken',true),shopLightCue('evening',true));
});
test('the door-entry document installs the local finish on the GLB and uses the existing lighting budget',()=>{
  const html=readFileSync(new URL('../interior.html',import.meta.url),'utf8');
  assert.match(html,/import[^\n]*installShopFloorFinish[^\n]*shop-lighting/);
  assert.match(html,/installShopFloorFinish\(THREE,parts\.ShopFloorboards\)/);
  assert.match(html,/shopWindowLight\.intensity\+=/);
  assert.match(html,/if\(p\.shopFinish\)/);
  assert.match(html,/const initialArea=entryArea\(location.search\)/);
  assert.equal((html.match(/new THREE\.SpotLight/g)||[]).length,1);
});
test('the actual GLB keeps its positions, index, grain and normal map after applying the packed finish',async()=>{
  const {register}=await import('node:module');register('./lio-loader-hook.mjs',import.meta.url);
  globalThis.self=globalThis;
  globalThis.createImageBitmap=async blob=>{await blob.arrayBuffer();return {width:512,height:512,close(){}};};
  const THREE=await import('../vendor/three.module.min.js');
  const {GLTFLoader}=await import('../vendor/loaders/GLTFLoader.js');
  const raw=readFileSync(new URL('../assets/federfuchs-shop-slice.glb',import.meta.url));
  const {scene}=await new GLTFLoader().parseAsync(Uint8Array.from(raw).buffer,'');
  const floor=scene.getObjectByName('ShopFloorboards');
  const before=[];floor.traverse(o=>{if(o.isMesh)before.push({o,material:o.material,pos:o.geometry.attributes.position,index:o.geometry.index});});
  const texture=installShopFloorFinish(THREE,floor);
  assert.equal(texture.channel,1);
  assert.equal(texture.colorSpace,THREE.NoColorSpace);
  assert(texture.generateMipmaps);
  let numPolished=0;
  for(const {o,material,pos,index} of before){
    assert.equal(o.geometry.attributes.position,pos);
    assert.equal(o.geometry.index,index);
    assert.equal(o.geometry.attributes.uv1.count,pos.count);
    assert.equal(o.material.map,material.map);
    assert.equal(o.material.normalMap,material.normalMap);
    assert.equal(o.material.aoMap,texture);
    if(o.material.roughnessMap===texture)numPolished++;
  }
  assert.equal(numPolished,1);
  assert.equal(scene.getObjectByName('ShopWindowSofa').children[0].material.aoMap,null);
});

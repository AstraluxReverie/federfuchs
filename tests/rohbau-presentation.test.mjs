import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import * as T from '../vendor/three.module.min.js';
const get=name=>readFileSync(new URL('../'+name,import.meta.url),'utf8');

test('placeholder marker uses existing footprints, lies on floor, and cannot be ray-picked',async()=>{
  const {createPlanFootprints}=await import('../rohbau-presentation.mjs');
  const group=createPlanFootprints(T,[
    {floor:1,x0:1,x1:3,z0:-1,z1:1},
    {floor:1,x0:1,x1:3,z0:-1,z1:1},
    {floor:2,x0:0,x1:1,z0:0,z1:1},{floor:2,x0:9,x1:9,z0:2,z1:3}
  ],[-4,.175,5.275]);
  assert.equal(group.length,2);
  assert.deepEqual(group.map(r=>r.floor),[1,2]);
  assert.equal(group[0].mesh.geometry.attributes.position.count,16);
  assert.ok(group[0].mesh.position.y>.175&&group[0].mesh.position.y<.195);
  const hits=[];
  group[0].mesh.raycast(new T.Raycaster(),hits);
  assert.deepEqual(hits,[]);
});

test('shell retains windows and doors but does not restore furnishings through collision rebuild or loaders',()=>{
  const page=get('interior.html');
  assert.match(page,/const ROHBAU=true/);
  assert.match(page,/house\.children\.filter\(o=>!shellObjects\.has\(o\)\)/);
  assert.match(page,/furniture\.length=0;if\(ROHBAU\)return/);
  assert.match(page,/hvStatus\.textContent=ROHBAU/); // status helper must prefer the shell note
  assert.match(page,/if\(ROHBAU\)\{loadDetails\(\);return;/);
  assert.match(page,/isShellPickable/);
  assert.match(page,/id="floorRail"/);
});

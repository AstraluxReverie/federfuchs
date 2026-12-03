import test from 'node:test';
import assert from 'node:assert/strict';
import {SHELLS,UPPER_SHELL,CELLAR_CHAMFER,floorArea,floorContains,profiledRuns,exposedShopPatches} from '../shell-plan.mjs';
import {outerRuns,PLAN_WINDOWS,NOOK_ROUND} from '../plan-windows.mjs';
import {PLAN_STAIRS} from '../plan-stairs.mjs';
test('larger OG is visibly actually walkable new space, not a rescaled shared stair',()=>{
 assert.ok(floorArea(SHELLS[2])>floorArea(SHELLS[1])*1.25);
 assert.equal(UPPER_SHELL.front,6.30);assert.equal(UPPER_SHELL.right,12.10);
 for(const p of [[11.7,2.4],[-8.9,5.75],[.40,5.75]])assert.ok(floorContains(2,...p,.2));
 assert.ok(!floorContains(2,11.5,-1.2,.2));
 assert.ok(!floorContains(2,-8,-2,.2));
 const c=PLAN_STAIRS.slabCutout;
 for(const f of [0,1,2])for(const x of [c.minX,c.maxX])for(const z of [c.minZ,c.maxZ])assert.ok(floorContains(f,x,z,.1));
});
test('basement chamfer changes actual occupied ground and enforces diagonal clearance',()=>{
 assert.deepEqual(CELLAR_CHAMFER,{a:[6.35,5.25],b:[9,4.15]});
 assert.ok(floorContains(0,7.6,4.25,.25));
 assert.ok(!floorContains(0,8.75,4.95,.19));
 assert.ok(!floorContains(0,8.85,4.19,.25));
});
test('canonical windows remain in real slabs and roof transitions only cover exposed EG',()=>{
 for(const w of PLAN_WINDOWS){
  const rr=profiledRuns(w.floor,outerRuns(w.floor)).find(r=>r.name===w.side);
  assert.ok(w.center-w.w/2>rr.lo&&w.center+w.w/2<rr.hi,`${w.floor}${w.side}${w.center}`);
 }
 const round=profiledRuns(2,outerRuns(2)).find(r=>r.name==='right');
 assert.equal(round.at,12.10);
 assert.ok(round.lo<NOOK_ROUND.center-NOOK_ROUND.radius&&round.hi>NOOK_ROUND.center+NOOK_ROUND.radius);
 const ex=exposedShopPatches();assert.ok(ex.length>0);
 for(const p of ex){const c=[(p.x0+p.x1)/2,(p.z0+p.z1)/2];assert.ok(floorContains(1,...c));assert.ok(!floorContains(2,...c));}
});

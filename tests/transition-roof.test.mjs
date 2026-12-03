import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {outerRuns,inRecess,PLAN_WINDOWS,NOOK_ROUND} from '../plan-windows.mjs';
import {PLAN_STAIRS} from '../plan-stairs.mjs';
const html=readFileSync(new URL('../interior.html',import.meta.url),'utf8');

test('only the two upper façades have an east step; the stair and cellar stay in place',()=>{
 for(const level of [1,2]){
  const runs=outerRuns(level);
  assert.ok(runs.some(r=>r.name==='back-right'&&r.at<9));
  assert.ok(runs.some(r=>r.name==='east-shoulder'));
  assert.ok(inRecess(level,8.94,-4));
  assert.ok(!inRecess(level,8.90,1));
  assert.ok(!inRecess(level,(PLAN_STAIRS.minX+PLAN_STAIRS.maxX)/2,-3));
 }
 assert.equal(outerRuns(0).length,6);
 assert.ok(!inRecess(0,8.94,-4));
});

test('openings keep their wall and do not intersect the new façade corners',()=>{
 for(const v of PLAN_WINDOWS){
  const run=outerRuns(v.floor).find(r=>r.name===v.side);
  assert.ok(run,v.side);
  assert.ok(v.center-v.w/2>=run.lo&&v.center+v.w/2<=run.hi,JSON.stringify(v));
 }
 const roundWall=outerRuns(2).find(r=>r.name===NOOK_ROUND.side);
 assert.equal(roundWall.at,9);
 assert.ok(NOOkFits(roundWall));
 function NOOkFits(r){return NOOK_ROUND.center-NOOK_ROUND.radius>=r.lo&&NOOK_ROUND.center+NOOK_ROUND.radius<=r.hi;}
});

test('lean-tos cover the ground-floor low wings, never the second storey',async()=>{
 const {transitionRoofPatches,roofHeight}=await import('../plan-transition-roof.mjs');
 const rs=transitionRoofPatches();
 assert.deepEqual(new Set(rs.map(r=>r.axis)),new Set(['x','z']));
 for(let x=-8.94;x<8.98;x+=.083) for(let z=-5.19;z<5.22;z+=.079){
  const expected=!inRecess(1,x,z)&&inRecess(2,x,z);
  const hits=rs.filter(r=>x>r.x0&&x<r.x1&&z>r.z0&&z<r.z1);
  assert.equal(hits.length,Number(expected),[x,z]);
 }
 for(const r of rs){
  const a=roofHeight(r,r.x0,r.z1),b=roofHeight(r,r.x1,r.z0);
  assert.ok(a>b&&b>4.925&&a<5.40);
 }
 assert.match(html,/transitionRoof\.visible=walkMode\|\|\(allowed\(1\)/);
});

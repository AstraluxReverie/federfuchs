import {test} from 'node:test';
import assert from 'node:assert/strict';
import {
 doorFit,openingFit,leafBlocksPoint,doorFrameBlocksPoint,
 sweepAllowsDoor,barrierFromRun,windowBlocksPoint,perforatedRects
} from '../aperture-fit.mjs';
import {PLAN_WINDOWS,NOOK_ROUND,outerRuns} from '../plan-windows.mjs';
const eps=1e-8;
const near=(x,y)=>assert.ok(Math.abs(x-y)<eps,`${x} ≠ ${y}`);
test('every traced facade sash has a real opening and safe working clearances',()=>{
 for(const win of PLAN_WINDOWS){
  const run=outerRuns(win.floor).find(r=>r.name===win.side);
  assert.ok(run);
  const a=openingFit(win.w,win.h);
  assert.ok(a.hingeX+a.leafDepth/2*Math.sin(.85)<a.clearW/2);
  assert.ok(a.leafH<a.clearH);
  assert.ok(win.center-a.roughW/2>=run.lo&&win.center+a.roughW/2<=run.hi);
  const o={center:win.center,y:win.y,w:a.roughW,h:a.roughH};
  const bits=perforatedRects(run.lo,run.hi,0,4.5,[o]);
  assert.ok(!bits.some(r=>o.center>r.a&&o.center<r.b&&o.y>r.bottom&&o.y<r.top));
  const solid=bits.reduce((sum,r)=>sum+(r.b-r.a)*(r.top-r.bottom),0);
  near(solid,(run.hi-run.lo)*4.5-o.w*o.h);
 }
});
test('stacked disjoint apertures preserve the header between them',()=>{
 const cuts=[{center:2,y:1,w:1,h:1},{center:2,y:3,w:1,h:1}];
 const b=perforatedRects(0,4,0,4,cuts);
 assert.ok(b.some(r=>r.a===1.5&&r.b===2.5&&r.bottom===1.5&&r.top===2.5));
 assert.throws(()=>perforatedRects(0,4,0,4,[cuts[0],{center:2,y:1.2,w:1,h:.7}]),/overlap/);
});
test('glass or a swung casement remains non-traversable on its own level; apertures are axis-aware',()=>{
 const a=barrierFromRun({axis:'x',at:12.10},2,2.2,6.8,1.88,1.88);
 assert.equal(windowBlocksPoint(a,12.05,2.2,2,5.4,7.01,.19),true);
 assert.equal(windowBlocksPoint(a,12.05,2.2,1,5.4,7.01,.19),false);
 assert.equal(windowBlocksPoint(a,12.05,4,2,5.4,7.01,.19),false);
 assert.equal(windowBlocksPoint(a,12.05,2.2,2,4.0,5.5,.19),false);
});
test('closed, ajar and fully open leaves collide with the visible leaf, not a stale closed rectangle',()=>{
 const a=doorFit({axis:'z',width:1.32,height:2.35,wallDepth:.22,swing:1});
 assert.ok(.175+a.leafHeight+a.bottomGap<a.height-a.head);
 const g={position:{x:-a.hingeU,z:a.hingeV},rotation:{y:0}};
 // Build the hinge directly from the measured aperture centre.
 g.position.x=a.hingeU;
 const leaf={g,axis:'z',span:a.leafSpan,depth:a.leafDepth,sign:1};
 assert.ok(leafBlocksPoint(leaf,0,g.position.z,.19));
 assert.ok(!doorFrameBlocksPoint({x:0,z:0,axis:'z',fit:a},0,0,.19));
 assert.ok(doorFrameBlocksPoint({x:0,z:0,axis:'z',fit:a},.55,0,.19));
 g.rotation.y=Math.PI/2;
 assert.ok(!leafBlocksPoint(leaf,0,0,.19));
 assert.ok(leafBlocksPoint(leaf,g.position.x,g.position.z-.65,.19));
});
test('an occupied hinge sweep stops rather than clipping through a walker',()=>{
 const leaf={g:{position:{x:0,z:0},rotation:{y:0}},axis:'z',span:1.2,depth:.076,sign:1};
 assert.ok(!sweepAllowsDoor(leaf,.7,-.7,0,Math.PI/2,.19));
 assert.ok(sweepAllowsDoor(leaf,2,2,0,Math.PI/2,.19));
});

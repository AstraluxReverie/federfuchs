import test from 'node:test';
import assert from 'node:assert/strict';
import {PLAN_STAIRS,planStairMeshes,stepPlanStairs} from '../plan-stairs.mjs';
const floors=[-4.625,.175,5.275];
const near=(a,b,t=1e-8)=>assert.ok(Math.abs(a-b)<t,`${a} vs ${b}`);
const {left,right,landingSouthZ,minZ,maxZ}=PLAN_STAIRS;
const leftX=(left.minX+left.maxX)*.5,rightX=(right.minX+right.maxX)*.5;
const startZ=.51,landingZ=landingSouthZ-.42;
function walker(floor=1,x=leftX,z=startZ){
 const nav={floor,flight:null};
 let now={x,z,height:floors[floor]},seen=[now];
 return {nav,get now(){return now;},seen,go(x,z,collision){now=stepPlanStairs(nav,now.x,now.z,x-now.x,z-now.z,floors,collision);seen.push(now);return now;}};
}
function pair(low){
 const up=walker(low,leftX);
 up.go(leftX,landingZ);
 assert.equal(up.nav.floor,low);
 assert.equal(up.nav.flight.lower,low);
 near(up.now.height,(floors[low]+floors[low+1])/2);
 up.go(rightX,landingZ);near(up.now.x,rightX);
 up.go(rightX,startZ);
 assert.equal(up.nav.floor,low+1);assert.equal(up.nav.flight,null);near(up.now.height,floors[low+1]);
 const down=walker(low+1,rightX);
 down.go(rightX,landingZ);assert.equal(down.nav.floor,low+1);
 near(down.now.height,(floors[low]+floors[low+1])/2);
 down.go(leftX,landingZ);down.go(leftX,startZ);
 assert.equal(down.nav.floor,low);assert.equal(down.nav.flight,null);
 near(down.now.height,floors[low]);
}
test('Both switchback pairs are reversible and exit on their exact floor',()=>{pair(0);pair(1);});
test('Ground floor south access selects different levels; the landing is shared within each pair only',()=>{
 const up=walker(1,leftX),down=walker(1,rightX);
 up.go(leftX,landingZ);down.go(rightX,landingZ);
 assert.equal(up.nav.flight.lower,1);assert.equal(down.nav.flight.lower,0);
 near(up.now.height,2.725);near(down.now.height,-2.225);
});
test('A wrong south approach, sudden diagonal, side and north guards cannot drop the walker onto a slab',()=>{
 const f=walker(2,leftX);f.go(leftX,-2);assert.equal(f.nav.flight,null);assert.ok(f.now.z>=maxZ);near(f.now.height,floors[2]);
 const side=walker(1,left.minX-.31,-2);side.go(leftX,-2);
 assert.equal(side.nav.flight,null);assert.ok(side.now.x<=left.minX-PLAN_STAIRS.footRadius+.003);
 const u=walker(1,leftX);u.go(leftX,-2);const h=u.now.height;
 u.go(rightX,-2);assert.ok(u.now.x<PLAN_STAIRS.dividerX);near(u.now.height,h);
 u.go(leftX,minZ-.45);assert.ok(u.now.z>=minZ+PLAN_STAIRS.footRadius-.00001);
 u.go(rightX,landingZ);u.go(PLAN_STAIRS.dividerX,landingZ);
 u.go(PLAN_STAIRS.dividerX,-2);
 assert.ok(u.now.z<=landingSouthZ-PLAN_STAIRS.footRadius+.00001);
 const north=walker(0,leftX,minZ-.48);north.go(leftX,landingZ);assert.equal(north.nav.flight,null);assert.ok(north.now.z<=minZ-PLAN_STAIRS.footRadius+.003);
});
test('blocked exit keeps the correct flight until accepted; partial and invalid motion are safe',()=>{
 const u=walker(1,leftX);u.go(leftX,landingZ);u.go(rightX,landingZ);
 const allow=()=>false;
 u.go(rightX,startZ,(_x,_z,f)=>f===2);
 assert.ok(u.nav.flight);assert.equal(u.nav.floor,1);assert.ok(u.now.z<maxZ);
 const snap=stepPlanStairs(u.nav,u.now.x,u.now.z,NaN,0,floors,allow);
 assert.deepEqual(snap,u.now);
 u.go(rightX,startZ,allow);assert.equal(u.nav.floor,2);
 const back=walker(1,rightX);back.go(rightX,-1.7);back.go(rightX,startZ);
 near(back.now.height,.175);assert.equal(back.nav.flight,null);
});
test('Built geometry has 14 treads per run, measured elevations, sloped handrails and headroom',()=>{
 const g=planStairMeshes(floors);
 assert.deepEqual(PLAN_STAIRS.slabCutout,{minX:-2.25,maxX:1.05,minZ:-5.075,maxZ:.20});
 assert.equal(g.treads.length,56);assert.equal(g.landings.length,2);
 assert.ok(g.design.going>=.26&&g.design.going<=.30);
 assert.ok(g.design.headroom>=2.1);
 for(let i=0;i<2;i++){
  const steps=g.treads.filter(d=>d.pair===i);
  assert.equal(steps.length,28);near(steps[27].top,floors[i+1]);
  near(g.landings[i].top,(floors[i]+floors[i+1])/2);
  assert.ok(steps.every(t=>t.size[0]-2*PLAN_STAIRS.footRadius>=.95));
 }
 assert.ok(g.rails.some(r=>r.a[1]!==r.b[1]));
 assert.ok(g.guards.every(r=>r.a&&r.b));
});

test('Navigation stands on every modeled tread and reserves 19 cm plus the physical rail inset',()=>{
 const geom=planStairMeshes(floors);
 assert.ok(PLAN_STAIRS.guardClearance>=PLAN_STAIRS.footRadius+.057);
 for(let pair=0;pair<2;pair++){
  const w=walker(pair,leftX);
  const ts=geom.treads.filter(d=>d.pair===pair);
  for(const t of ts.filter(d=>d.lane==='left')){
   w.go(leftX,t.center[2]);near(w.now.height,t.top);
  }
  w.go(leftX,landingZ);w.go(rightX,landingZ);
  for(const t of ts.filter(d=>d.lane==='right')){
   w.go(rightX,t.center[2]);near(w.now.height,t.top);
  }
  w.go(rightX,startZ);assert.equal(w.nav.floor,pair+1);
 }
});

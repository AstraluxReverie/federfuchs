import test from 'node:test';
import assert from 'node:assert/strict';
import {PLAN_CONTENTS as items} from '../plan-contents.mjs';
import {DOOR_WIDTH,PARTITIONS,ROOM_ZONES} from '../building-plan.mjs';

const hits=(a,b)=>a[0]<b[1]&&a[1]>b[0]&&a[2]<b[3]&&a[3]>b[2];
const box=(i,local=i.block||[i.w,i.d])=>{
  const c=Math.abs(Math.cos(i.yaw)), s=Math.abs(Math.sin(i.yaw));
  const x=(c*local[0]+s*local[1])/2,z=(s*local[0]+c*local[1])/2;
  return [i.x-x,i.x+x,i.z-z,i.z+z];
};
test('each furniture object has a unique ID and a finite metric footprint inside shell',()=>{
  assert.equal(new Set(items.map(i=>i.id)).size,items.length);
  for(const i of items){
    assert.ok(['EG','UG'].includes(i.floor));
    assert.ok([i.x,i.z,i.y,i.w,i.d,i.h,i.yaw].every(Number.isFinite));
    const [x0,x1,z0,z1]=box(i);
    assert.ok(x0>=-8.825&&x1<=8.825&&z0>=-5.075&&z1<=5.075,i.id);
  }
});
test('circulation protects both stair footprints, central approach, and salon door landing',()=>{
  const free=[[-2.25,1.05,-5.075,.20],[-2.25,1.05,.2,.9],[-.65,.65,.9,2.65]];
  for(const i of items.filter(i=>i.block)){
    assert.ok(free.every(r=>!hits(box(i),r)),i.id);
    if(i.floor==='EG') assert.ok(!hits(box(i),[3.74,5.25,1.31,2.40]),i.id);
  }
});
test('physical furniture does not overlap another obstacle on the same floor',()=>{
  const physical=items.filter(i=>i.block);
  for(let n=0;n<physical.length;n++) for(const b of physical.slice(n+1)){
    const a=physical[n];
    if(a.floor===b.floor) assert.ok(!hits(box(a),box(b)),a.id+' / '+b.id);
  }
});
test('stage and seating are separate, and the named utility fixtures stay assigned',()=>{
  for(const [kind,floor,room] of [
    ['stage','EG','salon'],['counter','EG','shop'],['toilet','EG','staff-wc'],
    ['press','UG','press'],['safe','UG','vault'],['workbench','UG','workshop'],
    ['shelf','UG','archive'],['shelf','UG','storage'],
  ]) assert.ok(items.some(i=>i.kind===kind&&i.floor===floor&&i.room===room),kind);
  const stage=items.find(i=>i.kind==='stage');
  assert.ok(items.filter(i=>i.kind==='chair').every(i=>i.z>stage.z));
});
test('furniture fits its actual canonical room and keeps clear of all plan door landings',()=>{
  const floor={UG:0,EG:1};
  for(const i of items){
    const room=ROOM_ZONES.find(room=>room.id===i.room&&room.floor===floor[i.floor]);
    assert.ok(room,i.id);
    const [x0,x1,z0,z1]=box(i);
    const [u0,u1,v0,v1]=room.bounds;
    assert.ok(x0>=u0&&x1<=u1&&z0>=v0&&z1<=v1,i.id);
    if(!i.block) continue;
    for(const wall of PARTITIONS.filter(wall=>wall.floor===floor[i.floor])){
      for(const {at,id} of wall.doors){
        const span=DOOR_WIDTH/2;
        const landing=wall.axis==='x'
          ?[wall.at-.55,wall.at+.55,at-span,at+span]
          :[at-span,at+span,wall.at-.55,wall.at+.55];
        assert.ok(!hits(box(i),landing),i.id+' / '+id);
      }
    }
  }
});

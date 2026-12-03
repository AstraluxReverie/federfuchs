import test from 'node:test';
import assert from 'node:assert/strict';
import {PARTITIONS,ROOM_ZONES,DOOR_WIDTH,STAIR_CORE,ACCESS_ANCHORS,ENVELOPE,partitionSegments,planRoomAt} from '../building-plan.mjs';
test('every intended opening is unique, 1.32m wide and between actual wall segments',()=>{
 const ids=new Set();
 for(const wall of PARTITIONS){
  assert.ok(wall.lo<wall.hi);
  const segments=partitionSegments(wall);
  assert.ok(Math.abs(segments.reduce((n,[a,b])=>n+b-a,0)+DOOR_WIDTH*wall.doors.length-(wall.hi-wall.lo))<1e-8);
  for(const [i,d] of wall.doors.entries()){
   assert.ok(!ids.has(d.id)); ids.add(d.id);
   assert.ok(d.at-DOOR_WIDTH/2>wall.lo&&d.at+DOOR_WIDTH/2<wall.hi);
   if(i)assert.ok(d.at-wall.doors[i-1].at>DOOR_WIDTH);
  }
 }
 assert.deepEqual([...ids].sort(),['archive','backroom','bath','bedroom','catacomb','kitchen','living','nook','salon','staff-wc','storage','vault','workshop','writing']);
});
test('partition walls never slice across the stair core or cover front approach',()=>{
 for(const wall of PARTITIONS){
  if(wall.axis==='x')assert.ok(!(wall.at>STAIR_CORE.x0&&wall.at<STAIR_CORE.x1&&wall.lo<STAIR_CORE.z1&&wall.hi>STAIR_CORE.z0));
  else assert.ok(!(wall.at>STAIR_CORE.z0&&wall.at<STAIR_CORE.z1&&wall.lo<STAIR_CORE.x1&&wall.hi>STAIR_CORE.x0));
 }
 assert.deepEqual(ACCESS_ANCHORS.stairFront,[-.60,.20]);
});
test('room lookup matches partitions and the kinked nook plan',()=>{
 const centers={archive:[0,-5,-3],workshop:[0,-5,2],vault:[0,4,.9],salon:[1,6,2],'staff-wc':[1,8,-4],bedroom:[2,-5,-2],living:[2,-6,2],kitchen:[2,-2,2],bath:[2,2,-2],writing:[2,6,-2],nook:[2,...ACCESS_ANCHORS.nookSpawn],landing:[2,4.3,.52]};
 for(const [id,p] of Object.entries(centers))assert.equal(planRoomAt(...p)?.id,id);
 assert.equal(ROOM_ZONES.filter(z=>z.id==='nook').length,2);
});
function flood(floor,start,{close=[]}={}){
 const q=.10, pad=.23;
 const {x0,x1,z0,z1}=ENVELOPE;
 const walls=PARTITIONS.filter(w=>w.floor===floor).flatMap(w=>{
  const blocks=[...partitionSegments(w),...w.doors.filter(d=>d.locked||close.includes(d.id)).map(d=>[d.at-DOOR_WIDTH/2,d.at+DOOR_WIDTH/2])];
  return blocks.map(([lo,hi])=>[w.axis,w.at,lo,hi]);
 });
 const allowed=(x,z)=>x>x0+pad&&x<x1-pad&&z>z0+pad&&z<z1-pad&&
  !(x>STAIR_CORE.x0+.10&&x<STAIR_CORE.x1-.10&&z<STAIR_CORE.z1)&&
  !walls.some(([axis,c,lo,hi])=>{const [across,along]=axis==='x'?[x,z]:[z,x];return Math.abs(across-c)<=pad&&along>=lo-pad&&along<=hi+pad});
 const i=x=>Math.round(x/q);
 const keys=[[i(start[0]),i(start[1])]], visited=new Set(keys.map(k=>k.join()));
 assert.ok(allowed(start[0],start[1]));
 while(keys.length){
  const [x,z]=keys.pop();
  for(const [a,b] of [[x+1,z],[x-1,z],[x,z+1],[x,z-1]]){
   const key=a+','+b;
   if(!visited.has(key)&&allowed(q*a,q*b)){visited.add(key);keys.push([a,b]);}
  }
 }
 return (x,z)=>visited.has([i(x),i(z)].join());
}
test('walkable plans: actual openings serve all intended rooms from stair approach',()=>{
 const basement=flood(0,[-.6,.47]);
 for(const [x,z] of [[-5,-3],[-5,2],[4,-3],[4,1],[-1,3]])assert.ok(basement(x,z),`UG ${x},${z}`);
 assert.ok(!basement(7.5,2));
 const shop=flood(1,[0,4.5]);
 for(const [x,z] of [[-5,-3],[6,2],[4,-3.9],[8,-4],[-.6,.45]])assert.ok(shop(x,z),`EG ${x},${z}`);
 const upper=flood(2,[-.6,.27],{close:['bath']});
 for(const [x,z] of [[-5,-3],[-6,2],[-2,2],[5,-2],ACCESS_ANCHORS.nookSpawn])assert.ok(upper(x,z),`OG ${x},${z}`);
 assert.ok(!upper(2,-3));
});
test('nook has no bypass around its shut bookshelf, even with writing room open',()=>{
 const upper=flood(2,[-.6,.27],{close:['nook']});
 assert.ok(upper(5,-2));
 assert.ok(!upper(...ACCESS_ANCHORS.nookSpawn));
 assert.ok(!upper(3,3));
});

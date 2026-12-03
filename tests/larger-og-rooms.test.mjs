import test from 'node:test';
import assert from 'node:assert/strict';
import {PARTITIONS,ROOM_ZONES,DOOR_WIDTH,ACCESS_ANCHORS,partitionSegments,planRoomAt} from '../building-plan.mjs';
const bounds=id=>ROOM_ZONES.find(z=>z.floor===2&&z.id===id).bounds;
const area=([x0,x1,z0,z1])=>(x1-x0)*(z1-z0);
test('bath and kitchen acquire continuous usable model width',()=>{
 const bath=bounds('bath'), kitchen=bounds('kitchen');
 assert.deepEqual(bath,[1.05,4.38,-5.075,-1.27]);
 assert.deepEqual(kitchen,[-4.25,1.65,.88,6.125]);
 assert.ok(area(bath)>9.5125*1.30);
 assert.ok(area(kitchen)>26.225*1.17);
 assert.equal(planRoomAt(2,4.05,-2.5).id,'bath');
 assert.equal(planRoomAt(2,-3.90,3).id,'kitchen');
 assert.equal(planRoomAt(2,-4.65,3).id,'living');
});
test('writing entrance alcove and the secret shelf are unchanged and separated from bathroom',()=>{
 assert.equal(planRoomAt(2,4.10,-.80).id,'writing');
 assert.equal(planRoomAt(2,4.10,.35).id,'landing');
 assert.equal(planRoomAt(2,7,.35).id,'nook');
 const door=PARTITIONS.find(w=>w.doors.some(d=>d.id==='writing'));
 assert.deepEqual([door.axis,door.at],['z',-.30]);assert.equal(door.doors[0].at,4.26);
 assert.deepEqual(ACCESS_ANCHORS.nook,[6.92,-.30]);assert.deepEqual(ACCESS_ANCHORS.stairFront,[-.60,.20]);
 const bath=PARTITIONS.find(w=>w.doors.some(d=>d.id==='bath'));
 const openings=partitionSegments(bath);
 assert.ok(openings.some(([lo,hi])=>lo>2.27&&hi===4.38));
 assert.ok(Math.abs((openings[1][0]-openings[0][1])-DOOR_WIDTH)<1e-8);
});

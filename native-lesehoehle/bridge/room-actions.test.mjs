import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {createPrivateRoomActions,ROOM_ACTION_IDS,PRIVATE_ROOM_ACTION_IDS,fromExistingLesehoehleAction} from './room-actions.mjs';
const src=readFileSync(new URL('../Unity/Assets/Federfuchs/Runtime/RoomActionRouter.cs',import.meta.url),'utf8');
test('Matches exact router IDs',()=>assert.deepEqual([...ROOM_ACTION_IDS].sort(),[...src.matchAll(/case "([^"]+)"/g)].map(m=>m[1]).sort()));
const valid={requestId:'4ac287a1519ac77f514f18',action:'hearth.wood',issuedAt:1000,expiresAt:2000};
function fixture(extra={}){const used=new Set, privateTransport={};let runs=0;const api=createPrivateRoomActions({now:()=>1400,authenticate:async t=>t===privateTransport?{actor:'vero'}:null,authorize:async({identity})=>identity.actor==='vero'?{roomId:'private',sessionId:'owner-session'}:false,claim:async({binding})=>{if(used.has(binding.requestId))return false;used.add(binding.requestId);return true;},invoke:async({binding})=>{runs++;return {...binding,status:'applied',completedAt:1400}},verifyReceipt:async()=>true,...extra});return {api,privateTransport,runs:()=>runs};}
test('Only privately authenticated, allowed, unexpired actions',async()=>{const {api,privateTransport,runs}=fixture();assert.equal((await api(valid,{actor:'vero',verified:true})).code,'unauthorized');assert.equal((await api({...valid,actor:'vero'},privateTransport)).code,'bad_request');assert.equal((await api({...valid,action:'other'},privateTransport)).code,'bad_request');assert.equal((await api({...valid,expiresAt:1400},privateTransport)).code,'bad_request');assert.equal(runs(),0);});
test('One acknowledged execution under concurrent duplicate',async()=>{const {api,privateTransport,runs}=fixture();const x=await Promise.all([api(valid,privateTransport),api(valid,privateTransport)]);assert.deepEqual(x.map(x=>x.status).sort(),['performed','rejected']);assert.equal(runs(),1);});
test('ACK and mismatched or untrusted receipt do not report performed',async()=>{for(const opts of [{invoke:async()=>({status:'queued'})},{invoke:async({binding})=>({...binding,status:'applied',roomId:'wrong',completedAt:1400})},{verifyReceipt:async()=>false}]){const {api,privateTransport}=fixture(opts);assert.equal((await api(valid,privateTransport)).status,'unconfirmed');}});

test('Private requests cannot take over the local camera; legacy light commands never toggle',async()=>{
 const {api,privateTransport,runs}=fixture();
 assert.equal((await api({...valid,action:'seat.sofa'},privateTransport)).code,'bad_request');
 assert.equal((await api({...valid,action:'prop.mug'},privateTransport)).code,'bad_request');
 assert.equal(runs(),0);assert.equal(PRIVATE_ROOM_ACTION_IDS.length,17);
 assert.equal(fromExistingLesehoehleAction('LICHTAN'),'lights.reader.on');
 assert.equal(fromExistingLesehoehleAction('LICHTAUS'),'lights.reader.off');
 assert.equal(fromExistingLesehoehleAction('SOFA'),null);
});

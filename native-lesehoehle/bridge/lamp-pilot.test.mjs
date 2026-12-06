import {test} from 'node:test';
import assert from 'node:assert/strict';
import {createHmac} from 'node:crypto';
import {createLampPilot} from './lamp-pilot.mjs';
function setup() {
 let t=4000,grant=true;
 const room='room_abcdefghijklmnop',session='session_abcdefghijkl',rid='request_abcdefghijkl',key=Buffer.alloc(32,7),chat={},device={},ids=new Set;
 const p=createLampPilot({room,session,key,now:()=>t,verifiedVero:async x=>x===chat,verifiedDevice:async x=>x===device,grantActive:async()=>grant,atomicClaim:async q=>!ids.has(q.requestId)&&!!ids.add(q.requestId)});
 const receipt=(observed='on')=>{const r={room,session,requestId:rid,observed,completedAt:t};return {...r,mac:createHmac('sha256',key).update(['ff-lamp-v1','state',room,session,rid,observed,t].join('|')).digest('hex')}};
 return {p,rid,chat,device,receipt,expire:()=>t+=16_000,revoke:()=>grant=false};
}
test('A queue ACK is not execution; only signed observed lamp state completes',async()=>{
 const {p,rid,chat,device,receipt}=setup();
 assert.equal((await p.submit({requestId:rid,desired:'on'},chat)).status,'queued');
 assert.equal((await p.status(rid,chat)).status,'unconfirmed');
 const {packet}=await p.poll(device);assert.equal(packet.desired,'on');assert.equal(packet.mac.length,64);
 assert.equal((await p.confirm(receipt('off'),device)).status,'unconfirmed');
 assert.equal((await p.confirm(receipt(),{})).status,'unconfirmed');
 assert.equal((await p.confirm({...receipt(),mac:'0'.repeat(64)},device)).status,'unconfirmed');
 assert.equal((await p.confirm(receipt(),device)).status,'performed');
 assert.equal((await p.status(rid,chat)).observed,'on');
 assert.equal((await p.submit({requestId:rid,desired:'on'},chat)).status,'rejected');
});
test('Reject caller-declared identity, expiry and revoked authority',async()=>{
 const f=setup();const {p,rid,chat,device,receipt}=f;
 assert.equal((await p.submit({requestId:rid,desired:'on'},{verified:true})).status,'rejected');
 assert.equal((await p.submit({requestId:rid,desired:'on',actor:'Vero'},chat)).status,'rejected');
 await p.submit({requestId:rid,desired:'on'},chat);f.revoke();
 assert.equal((await p.poll(device)).status,'rejected');assert.equal((await p.confirm(receipt(),device)).status,'unconfirmed');
 const g=setup();await g.p.submit({requestId:g.rid,desired:'on'},g.chat);g.expire();
 assert.equal((await g.p.poll(g.device)).status,'idle');assert.equal((await g.p.confirm(g.receipt(),g.device)).status,'unconfirmed');
 g.p.close();assert.equal((await g.p.submit({requestId:g.rid,desired:'on'},g.chat)).status,'rejected');
});

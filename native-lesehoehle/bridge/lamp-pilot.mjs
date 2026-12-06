import {createHmac,timingSafeEqual} from 'node:crypto';

// Transport-neutral pilot. Inject independently verified session gateways.
// Never publish these methods as raw unauthenticated HTTP routes.
const id=x=>typeof x==='string'&&/^[A-Za-z0-9_-]{20,72}$/.test(x);
const valid=(value)=>value==='on'||value==='off';
const functions=['verifiedVero','verifiedDevice','grantActive','atomicClaim'];
const sign=(key,kind,fields)=>createHmac('sha256',key).update(['ff-lamp-v1',kind,...fields].join('|')).digest('hex');
const eq=(a,b)=>typeof a==='string'&&typeof b==='string'&&/^[a-f0-9]{64}$/.test(a)&&/^[a-f0-9]{64}$/.test(b)&&timingSafeEqual(Buffer.from(a,'hex'),Buffer.from(b,'hex'));
const packetFields=p=>[p.room,p.session,p.requestId,p.desired,p.issuedAt,p.expiresAt];
const receiptFields=r=>[r.room,r.session,r.requestId,r.observed,r.completedAt];

export function createLampPilot(options){
 if(!options||functions.some(k=>typeof options[k]!=='function')||!id(options.room)||!id(options.session)||!(options.key instanceof Uint8Array)||options.key.length!==32)
  throw new TypeError('Private pilot requires verified gateways and a fresh 256-bit pairing key');
 const key=Buffer.from(options.key), {room,session}=options, now=options.now??Date.now;
 let pending=null, settled=null, closed=false, epoch=0;
 const reply=(status,reason)=>Object.freeze({status,reason});
 const fresh=p=>p&&p.issuedAt<=now()&&p.expiresAt>now();
 const capable=async verb=>!closed&&(await options.grantActive({room,session,verb}))===true&&!closed;
 async function attempt(f){try{return await f()}catch{return reply('unconfirmed','private_transport_unavailable')}}
 return Object.freeze({
  submit(command,trustedCall){return attempt(async()=>{
   if(!command||Object.keys(command).sort().join(',')!=='desired,requestId'||!id(command.requestId)||!valid(command.desired))return reply('rejected','lamp_command_only');
   const start=epoch;
   if(closed||(await options.verifiedVero(trustedCall))!==true||!await capable('send')||start!==epoch)return reply('rejected','not_verified');
   if(fresh(pending))return reply('unconfirmed','already_pending');
   const issuedAt=now(), expiresAt=issuedAt+15_000;
   const packet={room,session,requestId:command.requestId,desired:command.desired,issuedAt,expiresAt};
   if((await options.atomicClaim(packet))!==true||closed||start!==epoch)return reply('rejected','duplicate_or_inactive');
   if(!await capable('send')||now()>=expiresAt||start!==epoch||fresh(pending))return reply('unconfirmed','invalidated_before_queue');
   pending=Object.freeze({...packet,mac:sign(key,'command',packetFields(packet))});settled=null;
   return reply('queued','no_renderer_receipt');
  });},
  poll(trustedDevice){return attempt(async()=>{
   if(closed||(await options.verifiedDevice(trustedDevice))!==true||!await capable('deliver'))return reply('rejected','not_verified');
   return fresh(pending)?Object.freeze({status:'command',packet:pending}):reply('idle','no_fresh_command');
  });},
  confirm(receipt,trustedDevice){return attempt(async()=>{
   if(closed||(await options.verifiedDevice(trustedDevice))!==true||!await capable('confirm')||!fresh(pending))return reply('unconfirmed','inactive_session');
   if(!receipt||receipt.room!==room||receipt.session!==session||receipt.requestId!==pending.requestId||receipt.observed!==pending.desired||
      !Number.isSafeInteger(receipt.completedAt)||receipt.completedAt<pending.issuedAt||receipt.completedAt>=pending.expiresAt||receipt.completedAt>now()||
      !eq(receipt.mac,sign(key,'state',receiptFields(receipt))))return reply('unconfirmed','no_authenticated_lamp_state');
   settled=Object.freeze({status:'performed',observed:receipt.observed,requestId:receipt.requestId});pending=null;return settled;
  });},
  status(requestId,trustedCall){return attempt(async()=>{
   if(closed||(await options.verifiedVero(trustedCall))!==true||!await capable('status'))return reply('rejected','not_verified');
   return settled?.requestId===requestId?settled:reply('unconfirmed','no_renderer_receipt');
  });},
  close(){closed=true;epoch++;pending=null;settled=null;key.fill(0);}
 });
}

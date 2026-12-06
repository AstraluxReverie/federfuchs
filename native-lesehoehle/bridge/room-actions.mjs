/** Private staging adapter. It cannot authenticate a ChatGPT conversation by itself. */
export const ROOM_ACTION_IDS=Object.freeze(('seat.sofa seat.window seat.chair seat.pouf seat.stand reading.shelf reading.table reading.window reading.next reading.previous reading.close hearth.toggle hearth.embers hearth.wood lights.pendant lights.sofa lights.reader lights.reader.on lights.reader.off lights.console lights.shelves record.play record.next record.cabinet record.cover window.view prop.mug prop.throw prop.candle').split(' '));
const shared = x => /^(hearth|lights|record)\./.test(x)||['window.view','prop.candle','prop.throw'].includes(x);
export const PRIVATE_ROOM_ACTION_IDS=Object.freeze(ROOM_ACTION_IDS.filter(shared));
const allowed=new Set(PRIVATE_ROOM_ACTION_IDS), keys=['action','expiresAt','issuedAt','requestId'];
const safeId=s=>typeof s==='string'&&/^[A-Za-z0-9_-]{20,72}$/.test(s);
const legacy=Object.freeze({LICHTAN:'lights.reader.on',LICHTAUS:'lights.reader.off',FEUER:'hearth.wood',GLUT:'hearth.embers'});
export function fromExistingLesehoehleAction(code){
 return typeof code==='string'&&Object.hasOwn(legacy,code)?legacy[code]:null;
}
export function createPrivateRoomActions({authenticate,authorize,claim,invoke,verifyReceipt,now=Date.now,maxTtl=30_000}={}){
 if([authenticate,authorize,claim,invoke,verifyReceipt,now].some(x=>typeof x!=='function')||!Number.isSafeInteger(maxTtl)||maxTtl<1||maxTtl>60_000)throw TypeError('Private capabilities required');
 const say=(status,code)=>Object.freeze({status,code});
 return async function submit(raw,transport){
  if(!raw||typeof raw!=='object'||Array.isArray(raw)||Object.keys(raw).sort().join(',')!==keys.join(','))return say('rejected','bad_request');
  const {requestId,action,issuedAt,expiresAt}=raw, req=Object.freeze({requestId,action,issuedAt,expiresAt});
  const fresh=(t)=>Number.isSafeInteger(t)&&Number.isSafeInteger(issuedAt)&&Number.isSafeInteger(expiresAt)&&issuedAt<=t&&t<expiresAt&&expiresAt-issuedAt<=maxTtl;
  if(!allowed.has(action)||!safeId(requestId)||!fresh(now()))return say('rejected','bad_request');
  try{
   const identity=await authenticate(transport);
   if(!identity)return say('rejected','unauthorized');
   const grant=await authorize({identity,request:req});
   if(!grant||typeof grant.roomId!=='string'||!grant.roomId||typeof grant.sessionId!=='string'||!grant.sessionId||!fresh(now()))return say('rejected','unavailable');
   const binding=Object.freeze({...req,roomId:grant.roomId,sessionId:grant.sessionId});
   if((await claim({binding,grant}))!==true)return say('rejected','duplicate_or_unavailable');
   if(!fresh(now()))return say('unconfirmed','expired_before_execute');
   // Host must recheck the grant and expiry atomically at the renderer, then sign the final outcome.
   const receipt=await invoke({binding,grant});
   if(!receipt||receipt.status!=='applied'||receipt.requestId!==requestId||receipt.action!==action||receipt.roomId!==binding.roomId||receipt.sessionId!==binding.sessionId||!Number.isSafeInteger(receipt.completedAt)||receipt.completedAt<issuedAt||receipt.completedAt>=expiresAt||receipt.completedAt>now())return say('unconfirmed','no_renderer_receipt');
   if((await verifyReceipt({binding,grant,receipt}))!==true)return say('unconfirmed','no_renderer_receipt');
   return say('performed','renderer_confirmed');
  }catch{return say('unconfirmed','bridge_unavailable');}
 };
}

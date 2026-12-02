// Public, deterministic resident choreography. It is not the Vero chat or its private scene.
export const PUBLIC_VERO=Object.freeze({
  window:Object.freeze([8.02,2.23]),corner:Object.freeze([7.10,2.23]),reader:Object.freeze([7.12,1.25]),
  windowTime:3.1,travelTime:3.0,readTime:7.6,returnTime:3.0
});
const clamp=x=>Math.min(1,Math.max(0,x));
const ease=t=>t*t*(3-2*t);
function mix(a,b,u){return a+(b-a)*u;}
function angle(a,b,u){return a+Math.atan2(Math.sin(b-a),Math.cos(b-a))*u;}
function walking(t,from,to,reverse=false){
  const u=clamp(t/PUBLIC_VERO.travelTime),a=PUBLIC_VERO.corner;
  const la=Math.hypot(a[0]-from[0],a[1]-from[1]),lb=Math.hypot(to[0]-a[0],to[1]-a[1]);
  const c=la/(la+lb),p=u<c?from:a,q=u<c?a:to,v=clamp(u<c?u/c:(u-c)/(1-c));
  const firstYaw=Math.atan2(from[0]-a[0],from[1]-a[1]);
  const lastYaw=Math.atan2(a[0]-to[0],a[1]-to[1]);
  const startYaw=reverse?-1.67:-1.24,endYaw=reverse?-1.24:-.02;
  let yaw=angle(firstYaw,lastYaw,ease(clamp((u-c+.085)/.17)));
  yaw=angle(startYaw,yaw,ease(clamp(u/.13)));
  yaw=angle(yaw,endYaw,ease(clamp((u-.86)/.14)));
  return {x:mix(p[0],q[0],v),z:mix(p[1],q[1],v),yaw,walk:Math.sin(u*Math.PI)**.35,reading:0,open:0,phase:reverse?'zurück':'geht'};
}
export function samplePublicVero(t,{still=false}={}){
  const a=PUBLIC_VERO,{windowTime:w,travelTime:m,readTime:r,returnTime:h}=a;
  const now=Number.isFinite(t)?Math.max(0,t):0,cycle=(w+m+r+h+1.4);
  const x=now%cycle;
  if(still)return {x:a.reader[0],z:a.reader[1],yaw:-1.67,walk:0,reading:1,open:1,phase:'liest'};
  if(x<w)return {x:a.window[0],z:a.window[1],yaw:-1.24,walk:0,reading:0,open:0,phase:'Fenster'};
  if(x<w+m)return walking(x-w,a.window,a.reader);
  if(x<w+m+r){
    const t=x-w-m;
    return {x:a.reader[0],z:a.reader[1],yaw:mix(-.02,-1.67,ease(clamp(t/.70))),walk:0,reading:ease(clamp(t/1.1))*ease(clamp((r-t)/.8)),open:ease(clamp((t-.35)/.8))*ease(clamp((r-t-.12)/.65)),phase:'liest'};
  }
  if(x<w+m+r+h)return walking(x-w-m-r,a.reader,a.window,true);
  return {x:a.window[0],z:a.window[1],yaw:-1.24,walk:0,reading:0,open:0,phase:'Fenster'};
}

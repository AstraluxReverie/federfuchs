/** Shared metre geometry for real openings, moving leaves and walking clearance. */
const epsilon=1e-8;
const clamp=(v,a,b)=>Math.max(a,Math.min(v,b));
function circleRect(x,z,a,b,c,d,r){
 return Math.hypot(x-clamp(x,a,b),z-clamp(z,c,d))<=r+epsilon;
}
export function openingFit(w,h,wallDepth=.35){
 if(![w,h,wallDepth].every(Number.isFinite)||w<.50||h<.55||wallDepth<=0)throw new TypeError('Invalid window size');
 // Nominal visible casing size includes the matching rough masonry reveal.
 const roughW=w-.07,roughH=h-.07,stock=.051,leafDepth=.052,clearW=roughW-2*stock,clearH=roughH-2*stock;
 const hingeX=clearW/2-.029,leafW=hingeX-.009,leafH=clearH-.027;
 return {w,h,roughW,roughH,wallDepth,stock,clearW,clearH,hingeX,hingeDepth:Math.min(.085,wallDepth*.25),leafW,leafH,leafDepth,maxAngle:.85};
}
export function doorFit({axis='x',width=1.32,height=2.35,wallDepth=.22,swing=-1,secret=false,paired=false}={}){
 if(!['x','z'].includes(axis)||!Number.isFinite(width)||width<.8||!Number.isFinite(height)||height<1.9||!Number.isFinite(wallDepth)||wallDepth<=0)throw new TypeError('Invalid door opening');
 const jamb=.045,head=.061,bottomGap=.014,topGap=.010,leafDepth=secret?.24:.076;
 const clearWidth=width-2*jamb,hingeInset=.015,hingeU=-(clearWidth/2-hingeInset);
 const hingeV=(axis==='z'?-Math.sign(swing):Math.sign(swing))*(wallDepth/2+leafDepth/2+.011);
 const leafSpan=paired?-hingeU-.007:-2*hingeU;
 return {axis,width,height,wallDepth,swing,secret,paired,jamb,head,bottomGap,topGap,
  clearWidth,leafDepth,leafHeight:height-.175-head-bottomGap-topGap,hingeU,hingeV,leafSpan};
}
export function leafBlocksPoint(leaf,x,z,r=.19,angle=leaf.g.rotation.y){
 const dx=x-leaf.g.position.x,dz=z-leaf.g.position.z,c=Math.cos(angle),s=Math.sin(angle);
 const xx=c*dx-s*dz,zz=s*dx+c*dz;
 const along=(leaf.axis==='z'?xx:zz)*(leaf.sign??1),across=leaf.axis==='z'?zz:xx;
 return circleRect(along,across,0,leaf.span,-leaf.depth/2,leaf.depth/2,r);
}
export function doorFrameBlocksPoint(door,x,z,r=.19){
 const dx=x-door.x,dz=z-door.z,fit=door.fit;
 const u=door.axis==='z'?dx:dz,v=door.axis==='z'?dz:dx;
 const t=(fit.wallDepth+.016)/2,w=fit.width/2;
 return circleRect(u,v,-w,-w+fit.jamb,-t,t,r)||circleRect(u,v,w-fit.jamb,w,-t,t,r);
}
export function sweepAllowsDoor(leaf,x,z,from,to,r=.19){
 const n=Math.max(1,Math.ceil(Math.abs(to-from)/.065));
 for(let k=1;k<=n;k++)if(leafBlocksPoint(leaf,x,z,r,from+(to-from)*k/n))return false;
 return true;
}
export function barrierFromRun(run,floor,center,y,w,h,depth=.35){
 if(!['x','z'].includes(run.axis))throw new TypeError('Invalid facade axis');
 return {floor,axis:run.axis,plane:run.at,center,w,h,y,depth};
}
export function windowBlocksPoint(a,x,z,floor,foot,head,r=.19){
 if(floor!==a.floor||head<=a.y-a.h/2+epsilon||foot>=a.y+a.h/2-epsilon)return false;
 const u=(a.axis==='z'?x:z)-a.center,v=(a.axis==='z'?z:x)-a.plane;
 // A facade window remains non-traversable while open. Its visible sash
 // is a separate moving obstacle where it projects into the room.
 return circleRect(u,v,-a.w/2,a.w/2,-a.depth/2,a.depth/2,r);
}
export function perforatedRects(lo,hi,base,top,holes){
 if(![lo,hi,base,top].every(Number.isFinite)||hi<=lo||top<=base)throw new TypeError('Invalid wall dimensions');
 const cuts=holes.map(o=>{
  if(![o.center,o.y,o.w,o.h].every(Number.isFinite)||o.w<=0||o.h<=0)throw new TypeError('Invalid wall aperture');
  const a=o.center-o.w/2,b=o.center+o.w/2,bottom=o.y-o.h/2,head=o.y+o.h/2;
  if(a<lo-epsilon||b>hi+epsilon||bottom<base-epsilon||head>top+epsilon)throw new RangeError('aperture outside wall');
  return {a:clamp(a,lo,hi),b:clamp(b,lo,hi),bottom:clamp(bottom,base,top),top:clamp(head,base,top)};
 });
 const widths=[...new Set([lo,hi,...cuts.flatMap(o=>[o.a,o.b])])].sort((a,b)=>a-b);
 const result=[];
 for(let i=1;i<widths.length;i++){
  const a=widths[i-1],b=widths[i];if(b-a<=epsilon)continue;
  const u=(a+b)/2,band=cuts.filter(o=>o.a<u&&o.b>u).sort((a,b)=>a.bottom-b.bottom);
  let y=base;
  for(const o of band){
   if(o.bottom<y-epsilon)throw new RangeError('aperture overlap');
   if(o.bottom>y+epsilon)result.push({a,b,bottom:y,top:o.bottom});
   y=Math.max(y,o.top);
  }
  if(y<top-epsilon)result.push({a,b,bottom:y,top});
 }
 return result;
}

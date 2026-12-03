/** Measured three-floor switchback core. Metres; positive z is toward the street. */
const minX=-2.25,maxX=1.05,minZ=-5.075,maxZ=.20;
const dividerX=-.60,dividerHalf=.070,footRadius=.19,landingSouthZ=-3.80;
const n=14,run=maxZ-landingSouthZ,going=run/n;
// An inside handrail can occupy .026m of offset plus half its .063m width.
const guardClearance=footRadius+.058;
const left=Object.freeze({minX,maxX:dividerX-dividerHalf,ascends:'north'});
const right=Object.freeze({minX:dividerX+dividerHalf,maxX,ascends:'south'});
const slabCutout=Object.freeze({minX,maxX,minZ,maxZ});
const elevationsDefault=Object.freeze([-4.625,.175,5.275]);
export const PLAN_STAIRS=Object.freeze({
 minX,maxX,minZ,maxZ,runNorthZ:landingSouthZ,landingSouthZ,dividerX,dividerHalf,
 left,right,footRadius,guardClearance,slabCutout,stepsPerRun:n,going,elevations:elevationsDefault
});
const EPS=1e-8;
const between=(v,a,b)=>v>=a-EPS&&v<=b+EPS;
const clamp=(v,a,b)=>Math.max(a,Math.min(v,b));
const validElevations=levels=>Array.isArray(levels)&&levels.length===3&&
 levels.every((v,i)=>Number.isFinite(v)&&(i===0||v>levels[i-1]));
function laneAt(x){
 if(between(x,left.minX+guardClearance,left.maxX-guardClearance))return 'left';
 if(between(x,right.minX+guardClearance,right.maxX-guardClearance))return 'right';
 return null;
}
function isFlight(f){
 return f?.kind==='plan-stairs'&&Number.isInteger(f.lower)&&f.lower>=0&&f.lower<2&&
  f.upper===f.lower+1&&(f.entryFloor===f.lower||f.entryFloor===f.upper);
}
function stairHeight(f,x,z,levels){
 const low=levels[f.lower],high=levels[f.upper],mid=(low+high)*.5;
 if(z<=landingSouthZ)return mid;
 // Indexed stepping surfaces, rather than a ramp that would bury feet
 // at the front of a riser. Top/bottom finishes are exact room datum.
 const q=clamp((maxZ-z)/going,0,n);
 if(x<=dividerX)return low+(mid-low)*Math.min(n,Math.floor(q+EPS)+1)/n;
 return mid+(high-mid)*clamp(Math.ceil(n-q-EPS),1,n)/n;
}
function roomReserve(x,z){
 return z<maxZ&&z>minZ-footRadius-.032-EPS&&x>minX-footRadius-.032-EPS&&x<maxX+footRadius+.032+EPS;
}
function withinFlight(x,z){
 if(!between(x,minX+guardClearance,maxX-guardClearance)||z<minZ+guardClearance-EPS)return false;
 return z<=landingSouthZ-guardClearance+EPS||Boolean(laneAt(x));
}
/**
 * Advance a walker without forcing a floor switch midway.
 * nav.floor is the LAST room datum reached (0=UG, 1=EG, 2=OG).
 * nav.flight is null in a room; while on stairs it keeps the adjacent pair.
 * collision(x,z,floor,height) tests the normal room only, INCLUDING the exit
 * cell before changing floor, and returns true for a blocked point.
 * Coordinates are swept in short intervals, so long/diagonal inputs cannot
 * tunnel through the stair guard or enter a void from the side or north.
 */
export function stepPlanStairs(nav,x,z,dx,dz,elevations=elevationsDefault,collision){
 if(!nav||!validElevations(elevations)||!Number.isInteger(nav.floor)||nav.floor<0||nav.floor>=elevations.length){
  throw new TypeError('Expected stair navigation with floor index and three ascending elevations.');
 }
 let f=isFlight(nav.flight)&&nav.flight.entryFloor===nav.floor?nav.flight:null;
 const roomHeight=()=>elevations[nav.floor];
 const result=()=>({x,z,height:f?stairHeight(f,x,z,elevations):roomHeight()});
 if(![x,z,dx,dz].every(Number.isFinite)||(nav.flight!=null&&!f))return result();
 if(f&&(z>=maxZ||!withinFlight(x,z)))return result();
 const count=Math.ceil(Math.hypot(dx,dz)/.0375);
 if(count<1||count>512)return result();
 const blocked=(xx,zz,k)=>typeof collision==='function'&&Boolean(collision(xx,zz,k,elevations[k]));
 const sx=dx/count,sz=dz/count;
 for(let i=0;i<count;i++){
  const xx=x+sx,zz=z+sz;
  if(f){
   if(zz>=maxZ){
    // Solve the actual crossing rather than using the final x beyond the
    // opening. Last short flight interval must also clear the correct lane.
    const edgeX=sz>0?x+(xx-x)*(maxZ-z)/sz:xx;
    const lane=laneAt(edgeX);
    if(!lane)break;
    const next=lane==='left'?f.lower:f.upper;
    if(blocked(xx,zz,next))break;
    nav.floor=next;nav.flight=null;f=null;
   }else if(!withinFlight(xx,zz))break;
  }else if(z>=maxZ&&zz<maxZ&&roomReserve(xx,zz)){
   const edgeX=sz<0?x+(xx-x)*(maxZ-z)/sz:xx;
   const lane=laneAt(edgeX),floor=nav.floor;
   const lo=lane==='left'&&floor<elevations.length-1?floor:
    lane==='right'&&floor>0?floor-1:null;
   if(lo===null||!withinFlight(xx,zz))break;
   f={kind:'plan-stairs',lower:lo,upper:lo+1,entryFloor:floor};
   nav.flight=f;
  }else if(roomReserve(xx,zz)||blocked(xx,zz,nav.floor))break;
  x=xx;z=zz;
 }
 return result();
}
const box=(kind,x,y,z,w,h,d,details={})=>({kind,center:[x,y,z],size:[w,h,d],...details});
const axisSegment=(kind,a,b,width,details={})=>{
 const d=[b[0]-a[0],b[1]-a[1],b[2]-a[2]];
 return {kind,a,b,center:a.map((v,i)=>(v+b[i])/2),size:[width,width,Math.hypot(...d)],...details};
};
/**
 * Renderer-neutral solids. Box size follows x/y/z. Rail/guard pieces
 * include their endpoints; orient their local z axis from a to b.
 * Runners are optional thin finishes; they are not supporting geometry.
 */
export function planStairMeshes(elevations=elevationsDefault){
 if(!validElevations(elevations))throw new TypeError('Expected the three floor elevations.');
 const treads=[],landings=[],risers=[],runners=[],rails=[],posts=[],guards=[];
 const treadDepth=.082,landingThick=.165,railHeight=.96;
 const ypost=(x,z,at,which)=>posts.push(box('stair-post',x,at+railHeight*.48,z,.051,railHeight*.96,.051,which));
 const addHorizontalGuard=(a,b,y,details)=>{
  guards.push(axisSegment('stair-guard',[a[0],y+railHeight,a[1]],[b[0],y+railHeight,b[1]],.061,details));
  ypost(...a,y,details);ypost(...b,y,details);
 };
 for(let i=0;i<elevations.length-1;i++){
  const low=elevations[i],high=elevations[i+1],mid=(low+high)/2,pair={pair:i,low:i,high:i+1};
  const rise=(mid-low)/n;
  for(const [lane,bounds,base,direction] of [['left',left,low,-1],['right',right,mid,1]]){
   const x=(bounds.minX+bounds.maxX)/2,w=bounds.maxX-bounds.minX,d={...pair,lane};
   const origin=direction<0?maxZ:landingSouthZ;
   for(let j=0;j<n;j++){
    const step=j+1,top=base+rise*step,z=origin+direction*(j+.5)*going;
    treads.push(box('stair-tread',x,top-treadDepth/2,z,w,treadDepth,going+.011,{...d,step,top}));
    risers.push(box('stair-riser',x,top-rise/2,origin+direction*j*going,w,rise,.038,{...d,step,top}));
    runners.push(box('stair-runner',x,top+.006,z,Math.min(1.02,w-.32),.012,going-.016,{...d,step,top:top+.012}));
   }
   for(const rx of [bounds.minX+.026,bounds.maxX-.026]){
    const a=[rx,base+railHeight,origin],b=[rx,base+rise*n+railHeight,origin+direction*run];
    rails.push(axisSegment('stair-handrail',a,b,.063,d));
    for(let j=0;j<=n;j+=2)ypost(rx,origin+direction*j*going,base+rise*j,d);
   }
  }
  landings.push(box('stair-landing',(minX+maxX)/2,mid-landingThick/2,(minZ+landingSouthZ)/2,
   maxX-minX,landingThick,landingSouthZ-minZ,{...pair,top:mid}));
  addHorizontalGuard([minX+.026,minZ+.026],[maxX-.026,minZ+.026],mid,pair);
  for(const x of [minX+.026,maxX-.026]) addHorizontalGuard([x,minZ+.026],[x,landingSouthZ],mid,pair);
 }
 // Room-facing edges of the cutout. The middle level exposes both south
 // accesses; the lowest/highest need a guard across their unused lane.
 for(let i=0;i<elevations.length;i++){
  const y=elevations[i],d={floor:i,cutout:true};
  addHorizontalGuard([minX,minZ],[maxX,minZ],y,d);
  for(const x of [minX,maxX])addHorizontalGuard([x,minZ],[x,maxZ],y,d);
  if(i===0)addHorizontalGuard([right.minX,maxZ],[right.maxX,maxZ],y,d);
  if(i===elevations.length-1)addHorizontalGuard([left.minX,maxZ],[left.maxX,maxZ],y,d);
 }
 return {treads,landings,risers,runners,rails,posts,guards,slabCutout,
  design:{going,rises:elevations.slice(1).map((v,i)=>(v-elevations[i])/(2*n)),
   headroom:Math.min(...elevations.slice(1).map((v,i)=>v-elevations[i]))-landingThick,
   landingDepth:landingSouthZ-minZ,treadsPerRun:n}};
}

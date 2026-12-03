// Live room names/lookup share the same boundaries as doors and partitions.
import {ROOM_ZONES,planRoomAt} from './building-plan.mjs';
import {WEST_RECESSES} from './plan-windows.mjs';
const fav={shop:[-3.25,.92],salon:[6.5,1.38],backroom:[4.20,-3.75],'staff-wc':[7.9,-3.92],
 archive:[-4.1,-2.64],workshop:[-6.18,2.75],storage:[3.8,-3.12],vault:[4.18,1.29],
 catacomb:[7.12,2.86],press:[-.44,3.55],cellarhall:[-.58,.65],landing:[-.64,.55],
 bedroom:[-4.42,-3.11],living:[-6.42,3.02],kitchen:[-.86,2.91],bath:[2.22,-3.14],
 writing:[5.88,-2.58],nook:[6.92,2.49]};
const privateLarge=new Set(['landing','cellarhall']), compact=new Set(['staff-wc','vault','bath']);
const simple=[];
for(const q of ROOM_ZONES){
 if(simple.some(r=>r.id===q.id))continue;
 const entries=ROOM_ZONES.filter(r=>r.id===q.id),ranges=entries.map(r=>r.bounds),[x,z]=fav[q.id];
 const union=[Math.min(...ranges.map(a=>a[0])),Math.max(...ranges.map(a=>a[1])),Math.min(...ranges.map(a=>a[2])),Math.max(...ranges.map(a=>a[3]))];
 if (['bedroom','archive'].includes(q.id))union[0]=WEST_RECESSES[q.floor].x+.18;
 const y=[-2.6,2.18,7.24][q.floor],roomScale=q.id==='shop'?9.0:privateLarge.has(q.id)?4.9:compact.has(q.id)?2.7:Math.max(3.2,Math.min(5.4,(union[1]-union[0])*.65));
 simple.push(Object.freeze({id:q.id,name:q.name,floor:q.floor,bounds:union,focus:[x,y,z],camera:[x+(x>0?5.8:4.7),y+4.0,z+7.7],radius:roomScale,
  light:q.floor===0?.89:q.id==='nook'?1.0:1.04,rain:q.id==='nook'?1:q.floor===0?.15:.64,fire:q.id==='nook'?1:q.id==='living'?.4:.10}));
}
export const ROOMS=Object.freeze(simple);
export const TOUR=Object.freeze(['shop','salon','archive','workshop','bedroom','living','writing','nook']);
export function roomAt(floor,x,z){return ROOMS.find(r=>r.id===planRoomAt(floor,x,z)?.id)??null;}
export function naturalMood(hour){return hour>=7&&hour<17?'day':hour>=17&&hour<22?'evening':'night';}
export function validateVisit(v){
 if(!v||v.version!==1||![-1,0,1,2].includes(v.floor)||!['single','stack'].includes(v.scope))return null;
 const vec=x=>Array.isArray(x)&&x.length===3&&x.every(n=>Number.isFinite(n)&&Math.abs(n)<=150);
 if(!vec(v.camera)||!vec(v.target)||Math.hypot(...v.camera.map((n,i)=>n-v.target[i]))<.5)return null;
 const {mode:legacyWallMode,...visit}=v; // v1 bookmarks may still contain this removed preference.
 return {...visit,roof:!!v.roof,mood:['day','evening','night'].includes(v.mood)?v.mood:'evening'};
}

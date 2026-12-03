import {WEST_RECESSES,EAST_RECESSES,inRecess} from './plan-windows.mjs';

// The stair origin is common. These roofs cover only the lower floor's exposed plan.
export function transitionRoofPatches(width=18,depth=10.5){
 const x=width/2,z=depth/2,w1=WEST_RECESSES[1],w2=WEST_RECESSES[2],e1=EAST_RECESSES[1],e2=EAST_RECESSES[2];
 const xs=[-x,w2.x,w1.x,e2.x,e1.x,x].sort((a,b)=>a-b);
 const zs=[-z,w1.z,w2.z,e1.z,e2.z,z].sort((a,b)=>a-b);
 const unique=a=>[...new Set(a)];
 const cols=unique(xs),rows=unique(zs),out=[];
 for(let i=1;i<cols.length;i++)for(let j=1;j<rows.length;j++){
  const [x0,x1,z0,z1]=[cols[i-1],cols[i],rows[j-1],rows[j]];
  const cx=(x0+x1)/2,cz=(z0+z1)/2;
  if(inRecess(1,cx,cz)||!inRecess(2,cx,cz))continue;
  const axis=cx<0?'z':'x';
  out.push({x0,x1,z0,z1,axis,anchor:axis==='z'?w2.z:e2.x});
 }
 return out;
}
export function roofHeight(p,x,z,datum=5.1){
 return datum+.20-.20*(p.axis==='z'?p.anchor-z:x-p.anchor);
}
export function openRoofEdge(part,edge,all){
 const x=(part.x0+part.x1)/2,z=(part.z0+part.z1)/2,e=.001;
 const offsets=[[part.x0-e,z],[x,part.z1+e],[part.x1+e,z],[x,part.z0-e]];
 const [a,b]=offsets[edge];
 return !all.some(q=>a>q.x0&&a<q.x1&&b>q.z0&&b<q.z1);
}

// Floor outlines traced in relative proportion from the owner's floor plan.
// Physical simulation uses the same outline as the floor mesh.
export const UPPER_SHELL=Object.freeze({left:-9.45,right:12.10,front:6.30,back:-5.25,westRear:-6.73,westAt:-1.0,eastRear:10.95,eastAt:-.30});
export const CELLAR_CHAMFER=Object.freeze({a:[6.35,5.25],b:[9,4.15]});
const freeze=p=>Object.freeze(p.map(Object.freeze));
export const SHELLS=Object.freeze([
 freeze([[-9,5.25],CELLAR_CHAMFER.a,CELLAR_CHAMFER.b,[9,-5.25],[-6.65,-5.25],[-6.65,-.55],[-9,-.55]]),
 freeze([[-9,5.25],[9,5.25],[9,-2.65],[8.66,-2.65],[8.66,-5.25],[-6.35,-5.25],[-6.35,-2.42],[-9,-2.42]]),
 freeze([[UPPER_SHELL.left,UPPER_SHELL.front],[UPPER_SHELL.right,UPPER_SHELL.front],[UPPER_SHELL.right,UPPER_SHELL.eastAt],
  [UPPER_SHELL.eastRear,UPPER_SHELL.eastAt],[UPPER_SHELL.eastRear,UPPER_SHELL.back],[UPPER_SHELL.westRear,UPPER_SHELL.back],
  [UPPER_SHELL.westRear,UPPER_SHELL.westAt],[UPPER_SHELL.left,UPPER_SHELL.westAt]])
]);
export function floorArea(poly){
 return Math.abs(poly.reduce((s,[x,z],i)=>{const [a,b]=poly[(i+1)%poly.length];return s+x*b-z*a;},0))/2;
}
export function floorContains(floor,x,z,pad=0){
 const poly=SHELLS[floor];if(!poly)return false;
 let inside=false;
 for(let i=0;i<poly.length;i++){
  const [a,b]=poly[i],[c,d]=poly[(i+1)%poly.length];
  if((b>z)!==(d>z)&&x<(c-a)*(z-b)/(d-b)+a)inside=!inside;
  if(pad>0){
   const dx=c-a,dz=d-b,t=Math.max(0,Math.min(1,((x-a)*dx+(z-b)*dz)/(dx*dx+dz*dz)));
   if((x-a-t*dx)**2+(z-b-t*dz)**2<pad*pad)return false;
  }
 }
 return inside;
}
export function profiledRuns(floor,standard){
 if(floor===0)return standard.map(run=>run.name==='front'?{...run,hi:CELLAR_CHAMFER.a[0]}:
  run.name==='right'?{...run,hi:CELLAR_CHAMFER.b[1]}:run);
 if(floor!==2)return standard;
 const u=UPPER_SHELL;
 const profile={
  front:[u.front,u.left,u.right],right:[u.right,u.eastAt,u.front],
  'back-right':[u.eastRear,u.back,u.eastAt],'east-shoulder':[u.eastAt,u.eastRear,u.right],
  back:[u.back,u.westRear,u.eastRear],'back-left':[u.westRear,u.back,u.westAt],
  shoulder:[u.westAt,u.left,u.westRear],left:[u.left,u.westAt,u.front],
 };
 return standard.map(run=>{const [at,lo,hi]=profile[run.name];return {...run,at,lo,hi};});
}
// Common segmented underside/roof transition: EG occupancy minus upper occupancy.
export function exposedShopPatches(){
 const xx=[...new Set(SHELLS.slice(1).flat().map(([x])=>x))].sort((a,b)=>a-b);
 const zz=[...new Set(SHELLS.slice(1).flat().map(([,z])=>z))].sort((a,b)=>a-b);
 const result=[];
 for(let i=1;i<xx.length;i++)for(let j=1;j<zz.length;j++){
  const [x0,x1,z0,z1]=[xx[i-1],xx[i],zz[j-1],zz[j]];
  const x=(x0+x1)/2,z=(z0+z1)/2;
  if(floorContains(1,x,z)&&!floorContains(2,x,z))result.push({x0,x1,z0,z1,axis:'z',anchor:UPPER_SHELL.westAt});
 }
 return result;
}

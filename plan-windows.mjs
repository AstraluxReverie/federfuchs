// Window rhythm traced from the owner's floor plan (metres are a model fit).
// The courtyard exit is retained west of the new stair core.
export const WEST_RECESSES=Object.freeze([{x:-6.65,z:-.55},{x:-6.35,z:-2.42},{x:-6.73,z:-1.00}]);
export const EAST_RECESSES=Object.freeze([null,Object.freeze({x:8.66,z:-2.65}),Object.freeze({x:7.98,z:-.30})]);
export const COURTYARD_DOOR_X=-4.66;
const w=(floor,side,center,width,height=1.48,y=2.32)=>({floor,side,center,w:width,h:height,y});
export const PLAN_WINDOWS=Object.freeze([
 w(1,'front',-7.12,1.33),w(1,'front',-3.85,1.33),w(1,'front',2.30,1.12),w(1,'front',4.98,1.34),w(1,'front',7.54,1.33),
 w(1,'back',-3.27,1.25),w(1,'back',3.24,1.05),w(1,'back',5.15,1.02),w(1,'back',7.99,.70,1.05,2.52),
 w(1,'left',-.63,.92),w(1,'left',2.16,.94),w(1,'right',-.80,.97),w(1,'right',2.92,1.05),w(1,'shoulder',-7.78,1.08),
 w(2,'front',-7.11,1.21),w(2,'front',-4.55,1.20),w(2,'front',-1.88,1.16),w(2,'front',.27,1.10),w(2,'front',1.96,.79),w(2,'front',4.46,1.15),w(2,'front',7.45,1.15),
 w(2,'back',-5.31,1.07),w(2,'back',-2.95,.94),w(2,'back',2.31,.84,1.12,2.52),w(2,'back',4.93,1.13),w(2,'back',7.16,1.12),
 w(2,'left',.57,1.04),w(2,'left',2.78,1.12)
]);
export const NOOK_ROUND=Object.freeze({floor:2,side:'right',center:2.28,radius:.94,y:2.10});
export function outerRuns(floor,width=18,depth=10.5){
 const x=width/2,z=depth/2,n=WEST_RECESSES[floor],e=EAST_RECESSES[floor];
 return [
  {name:'front',side:'front',axis:'z',at:z,lo:-x,hi:x},
  {name:'right',side:'right',axis:'x',at:x,lo:e?.z??-z,hi:z},
  ...(e?[{name:'back-right',side:'right',axis:'x',at:e.x,lo:-z,hi:e.z},
   {name:'east-shoulder',side:'back',axis:'z',at:e.z,lo:e.x,hi:x}]:[]),
  {name:'back',side:'back',axis:'z',at:-z,lo:n.x,hi:e?.x??x},
  {name:'back-left',side:'left',axis:'x',at:n.x,lo:-z,hi:n.z},
  {name:'shoulder',side:'back',axis:'z',at:n.z,lo:-x,hi:n.x},
  {name:'left',side:'left',axis:'x',at:-x,lo:n.z,hi:z}
 ];
}
export function inRecess(floor,x,z,pad=0){
 const west=WEST_RECESSES[floor],east=EAST_RECESSES[floor];
 return (x<west.x+pad&&z<west.z+pad)||!!(east&&x>east.x-pad&&z<east.z+pad);
}

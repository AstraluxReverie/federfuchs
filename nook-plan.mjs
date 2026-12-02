// Canonical floor-plan coordinates for the public 3D Lesehöhle. No live/private data.
export const NOOK=Object.freeze({
  door:[7.04,-1.50],
  spawn:[7.03,-.57],
  spawnYaw:3.34,
  sofa:[6.10,2.77],
  hearth:[7.85,3.65],
  table:[7.91,.54],
  library:[7.60,4.78],
  clock:[6.05,4.58],
  bounds:[5.45,8.80,-1.50,5.05]
});
export const NOOK_OBSTACLES=Object.freeze([
  [...NOOK.sofa,1.21,2.73],
  [...NOOK.hearth,1.12,1.56],
  [...NOOK.table,.76,.55],
  [...NOOK.library,1.96,.43],
  [...NOOK.clock,.46,.46],
]);
export function entryArea(search){
  const q=new URLSearchParams(search);
  return q.get('raum')==='lesehoehle'?'nook':q.get('entry')==='door'?'shop':null;
}
export function isInNook(x,z){
  const [x0,x1,z0,z1]=NOOK.bounds;
  return x>x0&&x<x1&&z>z0&&z<z1;
}

// Canonical floor-plan coordinates for the public 3D Lesehöhle. No live/private data.
import {ACCESS_ANCHORS,planRoomAt} from './building-plan.mjs';
export const NOOK=Object.freeze({
  door:ACCESS_ANCHORS.nook,
  spawn:ACCESS_ANCHORS.nookSpawn,
  spawnYaw:3.56,
  sofa:[6.10,2.77],
  hearth:[7.85,3.65],
  table:[7.91,.54],
  library:[7.60,4.78],
  clock:[6.05,4.58],
  bounds:[3.04,11.925,-.30,6.125]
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
  return planRoomAt(2,x,z)?.id==='nook';
}

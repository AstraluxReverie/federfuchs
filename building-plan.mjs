// Canonical in-scene plan. x→east, z→south (street). Floor numbers: UG, EG, OG.
export const ENVELOPE=Object.freeze({x0:-8.825,x1:8.825,z0:-5.075,z1:5.075});
export const STAIR_CORE=Object.freeze({x0:-2.25,x1:1.05,z0:-5.075,z1:.20});
export const DOOR_WIDTH=1.32;
const {x0:W,x1:E,z0:N,z1:S}=ENVELOPE;
const UW=-9.275,UE=11.925,UF=6.125,RE=10.775;
const KITCHEN_WEST=-4.25,BATH_EAST=4.38;
const d=(at,id,extra={})=>Object.freeze({at,id,...extra});
const p=(floor,axis,at,lo,hi,...doors)=>Object.freeze({floor,axis,at,lo,hi,doors:Object.freeze(doors)});
export const PARTITIONS=Object.freeze([
  // Underground. Left archive/store are enclosed; staircase and press share the working hall.
  p(0,'x',-2.25,N,-.55),
  p(0,'z',-.55,W,-2.25,d(-4.22,'archive',{swing:1})),
  // The workshop entrance is on a recessed east return, distinct from the archive entrance.
  p(0,'x',-4.05,-.55,.18),
  p(0,'z',.18,-4.05,-2.60),
  p(0,'x',-2.60,.18,S,d(1.55,'workshop')),
  p(0,'x',1.05,N,-.55),
  p(0,'z',-.55,1.05,5.75,d(2.12,'storage',{swing:1})),
  p(0,'x',5.75,N,S,d(3.72,'catacomb',{locked:true})),
  p(0,'x',2.95,.00,2.55,d(1.25,'vault')),
  p(0,'z',.00,2.95,5.75),
  p(0,'z',2.55,2.95,5.75),
  // Shop. No partitions inside the staircase's two runs.
  p(1,'x',1.05,N,-2.65),
  p(1,'z',-2.65,1.05,E,d(2.60,'backroom')),
  p(1,'x',7.15,N,-2.65,d(-3.85,'staff-wc')),
  p(1,'x',4.45,-2.65,S,d(1.85,'salon')),
  // Upstairs. Quiet hall and separate entrance pocket recessed into nook.
  p(2,'x',-2.25,N,-1.0),
  p(2,'z',-1.0,-6.73,-2.25,d(-4.90,'bedroom')),
  p(2,'z',.88,UW,1.65,d(-5.60,'living'),d(-1.05,'kitchen')),
  p(2,'x',KITCHEN_WEST,.88,UF),
  p(2,'x',1.65,.88,UF),
  p(2,'x',1.05,N,-1.27),
  p(2,'z',-1.27,1.05,BATH_EAST,d(2.27,'bath')),
  // Step the partition back south of the bathroom so the writing-studio door
  // still opens from its own alcove, not through the bathroom.
  p(2,'x',BATH_EAST,N,-1.27),
  p(2,'x',3.55,-1.27,-.30),
  p(2,'z',-.30,3.55,RE,d(4.26,'writing',{swing:1}),d(6.92,'nook',{secret:true})),
  p(2,'x',4.98,-.30,1.20),
  p(2,'z',1.20,3.04,4.98),
  p(2,'x',3.04,1.20,UF),
]);
const z=(id,name,floor,x0,x1,z0,z1)=>Object.freeze({id,name,floor,bounds:Object.freeze([x0,x1,z0,z1])});
export const ROOM_ZONES=Object.freeze([
  z('archive','Historisches Archiv',0,W,-2.25,N,-.55),
  z('workshop','Buchbinderei',0,W,-2.60,.18,S),
  z('workshop','Buchbinderei',0,W,-4.05,-.55,.18),
  z('storage','Lager',0,1.05,5.75,N,-.55),
  z('vault','Tresor',0,2.95,5.75,.00,2.55),
  z('catacomb','Versiegelte Katakomben',0,5.75,E,N,S),
  z('press','Buchpresse',0,-2.60,2.60,.20,S),
  z('cellarhall','Kellertreppenhaus',0,W,E,N,S),
  z('backroom','Hinterraum',1,1.05,7.15,N,-2.65),
  z('staff-wc','Personal-WC',1,7.15,E,N,-2.65),
  z('salon','Salon und Lesebühne',1,4.45,E,-2.65,S),
  z('shop','Antiquariat',1,W,E,N,S),
  z('bedroom','Schlafzimmer',2,-6.73,-2.25,N,-1.0),
  z('living','Wohnzimmer',2,UW,KITCHEN_WEST,.88,UF),
  z('kitchen','Küche und Essbereich',2,KITCHEN_WEST,1.65,.88,UF),
  z('bath','Bad und WC',2,1.05,BATH_EAST,N,-1.27),
  z('writing','Schreibstube',2,BATH_EAST,RE,N,-1.27),
  z('writing','Schreibstube',2,3.55,RE,-1.27,-.30),
  z('nook','Geheime Lesehöhle',2,4.98,UE,-.30,UF),
  z('nook','Geheime Lesehöhle',2,3.04,4.98,1.20,UF),
  z('landing','Privater Flur',2,UW,UE,N,UF),
]);
export const ACCESS_ANCHORS=Object.freeze({
 street:[0,S],checkout:[2.20,2.00],nook:[6.92,-.30],nookSpawn:[6.72,.08],
 stairFront:[-.60,.20],sealed:[5.75,3.72],
});
export function planRoomAt(floor,x,z){return ROOM_ZONES.find(room=>room.floor===floor&&x>=room.bounds[0]&&x<=room.bounds[1]&&z>=room.bounds[2]&&z<=room.bounds[3])??null}
export function partitionSegments(wall) {
  let prev=wall.lo;
  const segments=[];
  for(const door of [...wall.doors].sort((a,b)=>a.at-b.at)){
    const start=door.at-DOOR_WIDTH/2,end=door.at+DOOR_WIDTH/2;
    if(start>prev)segments.push([prev,start]);
    prev=end;
  }
  if(wall.hi>prev)segments.push([prev,wall.hi]);return segments;
}

import {floorContains,UPPER_SHELL} from '../shell-plan.mjs';
import {doorFit,doorFrameBlocksPoint,leafBlocksPoint} from '../aperture-fit.mjs';
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {NOOK,NOOK_OBSTACLES,entryArea,isInNook} from '../nook-plan.mjs';
import {PARTITIONS,partitionSegments,DOOR_WIDTH} from '../building-plan.mjs';
import {inRecess,EAST_RECESSES} from '../plan-windows.mjs';
const html=readFileSync(new URL('../interior.html',import.meta.url),'utf8');

test('only the exact public deep link enters the reading nook',()=>{
  assert.equal(entryArea('?v=054&raum=lesehoehle'),'nook');
  assert.equal(entryArea('?entry=door'),'shop');
  assert.equal(entryArea('?raum=https://elsewhere.test'),null);
  assert.equal(entryArea('?raum=nook'),null);
  assert.match(html,/const initialArea=entryArea\(location.search\)/);
  assert.match(html,/currentArea=initialArea;houseView.floor=initialArea==='nook'\?2:1/);
  assert.doesNotMatch(html,/chatgpt\.site|\/api\/scene/);
});

test('bounds, spawn and doorway leave a continuous clear approach',()=>{
  assert.equal(isInNook(...NOOK.spawn),true);
  assert.equal(isInNook(NOOK.door[0],NOOK.door[1]-.1),false);
  assert.equal(isInNook(NOOK.door[0],NOOK.door[1]+.1),true);
  const player=.19;
  const blocked=(x,z)=>NOOK_OBSTACLES.some(([mx,mz,w,d])=>Math.abs(x-mx)<w/2+player&&Math.abs(z-mz)<d/2+player);
  for(let z=NOOK.door[1];z<=2.25;z+=.025)assert.equal(blocked(NOOK.door[0],z),false,z);
  for(let x=NOOK.door[0];x<=8.38;x+=.025)assert.equal(blocked(x,2.25),false,x);
  assert.match(html,/secretDoor=planDoors.get\('nook'\)/);
  assert.match(html,/for\(const \[x,z,w,d\] of NOOK_OBSTACLES\)obstacle\(2,x,z,w,d\)/);
  assert.match(html,/roomAt\(navigation.floor,player.pos.x,player.pos.z\)\?\.name/);
});

test('existing scene carries a modeled stone hearth, room shelving and the live renderer only',()=>{
  assert.match(html,/const nookBooks=bookShelf\(/);
  assert.match(html,/roundFrame=roundWindow\(/);
  assert.match(html,/Feuerstelle aus warmem Stein/);
  assert.match(html,/editableSofa.rotation.y=-Math.PI\/2/);
  assert.match(html,/inspectables.push\(hiddenShelf.group\)/);
});

test('actual walking collision blocks the closed secret shelf but opens both ways',()=>{
  const geometry=html.slice(html.indexOf('  const planDoors=new Map();'),html.indexOf('  catacombDoor.leaf.material='));
  const algorithm=html.slice(html.indexOf('  function hitRect('),html.indexOf('  function moveNav('));
  // Execute the same wall construction and physical collision source as the scene.
  const scene=new Function('PARTITIONS','NOOK_OBSTACLES','partitionSegments','DOOR_WIDTH','inRecess','EAST_RECESSES','floorContains','UPPER_SHELL','doorFit','doorFrameBlocksPoint','leafBlocksPoint',`
    const ROHBAU=true,levels={upper:5.1},baseByFloor=[-4.8,0,5.1],H=4.5,plasterMat=null,stoneMat=null,RADIUS=.19,elevations=[-4.625,.175,5.275];
    const WEST_RECESSES=[{x:-6.65,z:-.55},{x:-6.35,z:-2.42},{x:-6.73,z:-1}];
    const wallBoxes=[],doors=[],windowBarriers=[],casements=[];
    function wall(w,h,d,m,x,y,z){wallBoxes.push({x0:x-w/2,x1:x+w/2,z0:z-d/2,z1:z+d/2,y0:y-h/2,y1:y+h/2});}
    function makeDoor(x,floor,z,{secret,axis}){const fit=doorFit({axis,secret:false});const g={position:{x:axis==='z'?x+fit.hingeU:x+fit.hingeV,z:axis==='x'?z+fit.hingeU:z+fit.hingeV},rotation:{y:0}};const d={x,z,floor,floorIndex:baseByFloor.indexOf(floor),axis,secret,fit,g,leaves:[{g,axis,span:fit.leafSpan,depth:fit.leafDepth,sign:1}]};doors.push(d);return d;}
    const furniture=NOOK_OBSTACLES.map(([x,z,w,d])=>({floor:2,x0:x-w/2,x1:x+w/2,z0:z-d/2,z1:z+d/2}));
    ${geometry}
    ${algorithm}
    return {solid,secretDoor};
  `)(PARTITIONS,NOOK_OBSTACLES,partitionSegments,DOOR_WIDTH,inRecess,EAST_RECESSES,floorContains,UPPER_SHELL,doorFit,doorFrameBlocksPoint,leafBlocksPoint);
  const {solid,secretDoor}=scene;
  const [x,z]=NOOK.door;
  assert.equal(solid(x,z,2),true);
  secretDoor.g.rotation.y=-Math.PI/2;
  for(let dz=-.50;dz<.60;dz+=.01)assert.equal(solid(x,z+dz,2),false,'door approach dz='+dz);
  assert.equal(solid(4.98,.42,2),true,'new pocket is separated from the reading nook');
  assert.equal(solid(x-.88,z,2),true,'no walking through wall next to the secret shelf');
});

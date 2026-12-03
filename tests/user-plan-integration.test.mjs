import {perforatedRects,openingFit,doorFit,barrierFromRun,windowBlocksPoint,doorFrameBlocksPoint,leafBlocksPoint} from '../aperture-fit.mjs';
import {UPPER_SHELL,CELLAR_CHAMFER,floorContains,profiledRuns} from '../shell-plan.mjs';
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {PLAN_WINDOWS,NOOK_ROUND,COURTYARD_DOOR_X,WEST_RECESSES,EAST_RECESSES,outerRuns,inRecess} from '../plan-windows.mjs';
import {DOOR_WIDTH,PARTITIONS,partitionSegments,planRoomAt} from '../building-plan.mjs';
import {NOOK_OBSTACLES} from '../nook-plan.mjs';
import {PLAN_CONTENTS} from '../plan-contents.mjs';
const read=n=>readFileSync(new URL('../'+n,import.meta.url),'utf8');
const readJs=async (n,from,to)=>await import('data:text/javascript;base64,'+Buffer.from(from?read(n).replace(from,to):read(n)).toString('base64'));
const {checkOpenings} = await readJs('world-utils.js');
const {shopDomain,gardenBlocked} = await readJs('garden-plan.js','./plan-windows.mjs',new URL('../plan-windows.mjs',import.meta.url).href);
const html=read('interior.html');
const extract=(a,b)=>{const i=html.indexOf(a),j=html.indexOf(b,i);assert.ok(i>=0&&j>i,[a,b].join(' / '));return html.slice(i,j);};

function sceneGeometry(rohbau=false){
 const inputs={PLAN_WINDOWS,NOOK_ROUND,COURTYARD_DOOR_X,WEST_RECESSES,EAST_RECESSES,outerRuns,inRecess,UPPER_SHELL,CELLAR_CHAMFER,floorContains,profiledRuns,DOOR_WIDTH,PARTITIONS,partitionSegments,NOOK_OBSTACLES,PLAN_CONTENTS,checkOpenings,shopDomain,gardenBlocked,perforatedRects,openingFit,doorFit,barrierFromRun,windowBlocksPoint,doorFrameBlocksPoint,leafBlocksPoint};
 return new Function(...Object.keys(inputs), `
   const ROHBAU=${rohbau},W=18,D=10.5,H=4.5,levels={cellar:-4.8,shop:0,upper:5.1},elevations=[-4.625,.175,5.275];
   const stoneMat=null,plasterMat=null,foundationMat=null,facadeMat=null,house=null,casements=[],wallBoxes=[];
   const wall=(w,h,d,m,x,y,z)=>{wallBoxes.push({x0:x-w/2,x1:x+w/2,z0:z-d/2,z1:z+d/2,y0:y-h/2,y1:y+h/2});return {rotation:{}};};
   const wallAttachment=()=>{},simpleWindow=()=>({rotation:{}}),addMesh=()=>({}),
      THREE={BoxGeometry:class {}},doors=[];
   function makeDoor(x,y,z,o){
     const axis=o.axis||'x',fit=doorFit({axis,width:DOOR_WIDTH,swing:o.swing??-1,secret:o.secret&&!ROHBAU,paired:o.paired});
     const leaves=(o.paired?[1,-1]:[1]).map(sign=>{
      const pos=axis==='z'?{x:x+fit.hingeU*sign,z:z+fit.hingeV}:{x:x+fit.hingeV,z:z+fit.hingeU*sign};
      return {axis,sign,span:fit.leafSpan,depth:fit.leafDepth,g:{position:pos,rotation:{y:o.locked?0:(o.swing??-1)*sign*1.50}}};
     });
     const d={x,z,fit,leaves,floor:y,floorIndex:[levels.cellar,levels.shop,levels.upper].indexOf(y),axis,secret:!!o.secret,locked:!!o.locked,id:o.id,g:leaves[0].g};
     doors.push(d);return d;
   }
   ${extract('  function perforatedWall(', '  // Square opening filled')}
   ${extract('  const entranceDoor=makeDoor(', '  catacombDoor.leaf.material=')}
   ${extract('  const layoutBlocks=[];', "    if(kind==='counter')continue;")}
   }
   function bookShelf(){return {rotation:{}}}
   const [table,rug,markEditable]=[()=>{},()=>{},()=>{}];
   ${extract('  const shopRearShelves=new Map();','  const oldCounter=')}
   for(const hit of [...${JSON.stringify([...html.matchAll(/layoutBlocks\.push\(\[([\d.,-]+)\]\)/g)].map(m=>m[1].split(',').map(Number)))},[1,-8.37,-1.62,.49,1.32],[1,-8.35,1.35,.48,1.46],[1,-6.55,3.75,1.25,1.25]])layoutBlocks.push(hit);
   ${extract('  const furniture=[];', '  function moveNav(')}
   if(ROHBAU)furniture.length=0;
   const reaches=(f,x,z)=>!solid(x,z,f);
   return {facadeWindows,wallBoxes,reaches,doors,solid};
 `)(...Object.values(inputs));
}

test('scene constructs correctly framed, non-overlapping traced windows and one round opening',()=>{
 const scene=sceneGeometry();
 assert.equal(scene.facadeWindows.length,28);
 assert.equal(PLAN_WINDOWS.filter(o=>o.floor===0).length,0);
 assert.equal(PLAN_WINDOWS.filter(o=>o.floor===1).length,14);
 assert.equal(PLAN_WINDOWS.filter(o=>o.floor===2).length,14);
 assert.match(html,/roundFrame=roundWindow\(roundWallAt,roundCy,roundCz,roundR\)/);
});

for(const rohbau of [false,true])test('actual navigation reaches every usable room and the garden ('+(rohbau?'unfurnished':'furnished')+')',()=>{
 const {solid}=sceneGeometry(rohbau);
 const expected=[
  ['archive','cellarhall','press','storage','vault','workshop'],
  ['backroom','salon','shop','staff-wc'],
  ['bath','bedroom','kitchen','landing','living','nook','writing']
 ];
 for(let f=0;f<3;f++){
  const scale=7,seen=new Set(),reached=new Set(),q=[[-5,4]];
  let garden=false;
  while(q.length){
   const [i,j]=q.pop(),key=i+','+j;if(seen.has(key))continue;seen.add(key);
   const x=i/scale,z=j/scale;
   if(i<-69||i>87||j<-109||j>46||solid(x,z,f)||(x>-2.25&&x<1.05&&z<.20))continue;
   if(f===1&&z<-6)garden=true;
   reached.add(planRoomAt(f,x,z)?.id);
   q.push([i-1,j],[i+1,j],[i,j-1],[i,j+1]);
  }
  assert.deepEqual([...reached].filter(Boolean).sort(),expected[f],`floor ${f}`);
  if(f===1)assert.equal(garden,true);
 }
});

test('cutaway updates every live roof slab without an undefined roof reference',()=>{
 const setup=html.match(/  (?:const roofSlabs=planFloor|for\(const slab of planFloor)\(9\.9[^\n]*;[^\n]*/)?.[0];
 assert.ok(setup);
 const current=html.match(/  (?:roofSlab\.visible|for\(const slab of roofSlabs\))[^\n]*;/)?.[0];
 assert.ok(current);
 const slabs=[{userData:{},visible:false},{userData:{},visible:false}];
 new Function('planFloor','plasterMat','walkMode','houseView','selection',setup+current)(()=>slabs,null,true,{roof:false},2);
 assert.ok(slabs.every(s=>s.visible&&s.userData.roof));
});

test('expanded rear study cannot bypass the secret door through the upper wall',()=>{
 const scene=sceneGeometry(true);
 assert.ok(!scene.solid(9.60,-.65,2),'the rear study actually extends east');
 assert.ok(scene.solid(9.60,-.30,2),'the partition reaches the enlarged side wall');
 assert.ok(!scene.solid(9.60,.05,2),'the reading nook is separately usable');
});

test('enlarged basement rooms retain real two-way doorway clearance and sealed catacombs',()=>{
 const {solid,doors}=sceneGeometry(true);
 assert.equal(planRoomAt(0,-2.82,3.8)?.id,'workshop');
 assert.equal(planRoomAt(0,4.2,-1.03)?.id,'storage');
 assert.equal(planRoomAt(0,-2.38,4)?.id,'press');
 const checks=[['workshop',-2.60,1.55,'x'],['storage',2.12,-.55,'z']];
 for(const [id,x,z,axis] of checks){
  const door=doors.find(d=>d.id===id);
  assert.deepEqual([door.x,door.z,door.axis],[x,z,axis]);
  for(let n=-20;n<=20;n++)assert.equal(solid(x+(axis==='x'?n*.03:0),z+(axis==='z'?n*.03:0),0),false,id+' open '+n);
  door.leaves[0].g.rotation.y=0;
  assert.equal(solid(x,z,0),true,id+' closed');
 }
 const cat=doors.find(d=>d.id==='catacomb');
 assert.equal(cat.locked,true);
 assert.equal(solid(cat.x,cat.z,0),true);
});

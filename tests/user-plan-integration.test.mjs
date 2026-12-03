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

function sceneGeometry(){
 const inputs={PLAN_WINDOWS,NOOK_ROUND,COURTYARD_DOOR_X,WEST_RECESSES,EAST_RECESSES,outerRuns,inRecess,DOOR_WIDTH,PARTITIONS,partitionSegments,NOOK_OBSTACLES,PLAN_CONTENTS,checkOpenings,shopDomain,gardenBlocked};
 return new Function(...Object.keys(inputs), `
   const W=18,D=10.5,H=4.5,levels={cellar:-4.8,shop:0,upper:5.1},elevations=[-4.625,.175,5.275];
   const stoneMat=null,plasterMat=null,foundationMat=null,facadeMat=null,house=null, wallBoxes=[];
   const wall=(w,h,d,m,x,y,z)=>wallBoxes.push({x0:x-w/2,x1:x+w/2,z0:z-d/2,z1:z+d/2,y0:y-h/2,y1:y+h/2});
   const wallAttachment=()=>{},simpleWindow=()=>({rotation:{}}),addMesh=()=>({}),
      THREE={BoxGeometry:class {}},doors=[];
   function makeDoor(x,y,z,o){
     const axis=o.axis||'x',position={x:axis==='z'?x-.62:x,z:axis==='x'?z-.62:z};
     const d={floor:y,axis,secret:!!o.secret,locked:!!o.locked,id:o.id,g:{position,rotation:{y:o.locked?0:(o.swing||-1)*Math.PI/2}}};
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
 assert.match(html,/roundFrame=roundWindow\(W\/2,roundCy,roundCz,1\)/);
});

test('with furniture in place, the actual navigation reaches every usable room and the garden',()=>{
 const {solid}=sceneGeometry();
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
   if(i<-63||i>63||j<-109||j>37||solid(x,z,f)||(x>-2.25&&x<1.05&&z<.20))continue;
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

import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {runInNewContext} from 'node:vm';
const get=name=>readFileSync(new URL('../'+name,import.meta.url),'utf8');

test('Draufsicht button is one tap from the floor rail and gets a pressed state',()=>{
  const html=get('interior.html');
  assert.match(html,/<nav id="floorRail"[^>]*>[\s\S]*id="floorTopView"[^>]*aria-pressed="false"[\s\S]*Draufsicht[\s\S]*<\/nav>/);
  assert.match(html,/floorTopView\.setAttribute\('aria-pressed',String\(topViewActive\)\)/);
});

test('top view preserves the walking floor, reveals the shell and toggles back on that floor',()=>{
  const html=get('interior.html');
  const src=html.match(/  function toggleTopView\(\)\{.*?\n  \}/s);
  assert.ok(src);
  const hits=[];
  class Vector3{
    constructor(x,y,z){Object.assign(this,{x,y,z});}
    clone(){return new Vector3(this.x,this.y,this.z);}
    add(v){this.x+=v.x;this.y+=v.y;this.z+=v.z;return this;}
  }
  const ctx={THREE:{Vector3},walkMode:true,navigation:{floor:1},houseView:{floor:-1,roof:true},
    setWalkMode:(walk,key)=>{hits.push(['leave-walk',walk,key]);ctx.walkMode=walk;},
    applyHouseView:()=>hits.push(['shell',ctx.houseView.floor,ctx.houseView.roof]),
    normalPolarMinimum:.035,currentArea:null,roomFocus:'nook',topViewActive:false,topViewRoof:false,
    controls:{minPolarAngle:.035},baseByFloor:[-4.8,0,5.1],setActiveButton:()=>{},
    fitPosition:v=>v,reducedCameraMotion:{matches:true},
    tweenCamera:(position,target,duration)=>hits.push(['camera',position,target,duration]),
    goView:key=>hits.push(['oblique',key]),updateCompactUI:()=>{}
  };
  runInNewContext(src[0],ctx);
  ctx.toggleTopView();
  assert.deepEqual(hits[0],['leave-walk',false,'shop']);
  assert.deepEqual(hits[1],['shell',1,false]);
  assert.equal(hits[2][1].x,hits[2][2].x);
  assert.ok(hits[2][1].y-hits[2][2].y>=24);
  assert.ok(hits[2][1].z-hits[2][2].z<.001);
  assert.equal(hits[2][3],1);
  ctx.toggleTopView();
  assert.deepEqual(hits.at(-1),['oblique','shop']);
  assert.equal(ctx.houseView.roof,true);
  assert.equal(ctx.topViewActive,false);
});

test('overhead view shows the complete footprint, not an oblique automatic cutaway',()=>{
  assert.match(get('interior.html'),/modeFor=c=>topViewActive&&!walkMode\?'full':automaticWallMode/);
});

import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {NOOK,NOOK_OBSTACLES,isInNook} from '../nook-plan.mjs';
import {PUBLIC_VERO,samplePublicVero} from '../vero-public.mjs';
const html=readFileSync(new URL('../interior.html',import.meta.url),'utf8');

test('local Vero alternates stationary actions with a continuous two-way walk within the Lesehöhle',()=>{
  let last=null,thePhases=new Set();
  for(let t=0;t<19;t+=.01){
    const p=samplePublicVero(t);thePhases.add(p.phase);
    assert.ok(isInNook(p.x,p.z));
    assert.ok(p.x<=8.4);
    for(const [x,z,w,d] of NOOK_OBSTACLES)assert.ok(Math.abs(p.x-x)>=w/2+.24||Math.abs(p.z-z)>=d/2+.24,'solid furniture at '+t);
    if(last)assert.ok(Math.hypot(p.x-last.x,p.z-last.z)<.02,'trajectory has a teleport at '+t);
    last=p;
  }
  assert.deepEqual([...thePhases],['Fenster','geht','liest','zurück']);
  assert.deepEqual(PUBLIC_VERO.window,[samplePublicVero(0).x,samplePublicVero(0).z]);
});
test('book is closed while moving, opens only while reading; static preference may hold reading',()=>{
  for(let t=0;t<=18.2;t+=.1){const p=samplePublicVero(t);
    if(p.phase!=='liest')assert.equal(p.open,0);else assert.ok(p.reading>=0 && p.open<=1);
  }
  const p=samplePublicVero(10);assert.ok(p.open>.98&&p.reading>.98);
  assert.deepEqual(samplePublicVero(1,{still:true}),samplePublicVero(500,{still:true}));
  assert.equal(samplePublicVero(1,{still:true}).walk,0);
});
test('real scene mounts exactly one public resident and a moving held book, not live API or external GLB',()=>{
  assert.equal((html.match(/artifact\('vero',/g)||[]).length,1);
  assert.match(html,/samplePublicVero\(t,\{still:veroStill.matches\}\)/);
  assert.match(html,/veroLeg.*rotation\.x/);
  assert.match(html,/veroPageGroups.*rotation\.z/);
  assert.match(html,/nicht mit dem bestehenden Vero-Chat verbunden/);
  assert.doesNotMatch(html,/chatgpt\.site|\/api\/scene/);
});
test('from the initial portrait deep-link angle, the viewer can see Vero both by the window and while reading',()=>{
  const aspect=390/844,halfFov=Math.atan(Math.tan(Math.PI/8)*aspect);
  for(const [x,z] of [PUBLIC_VERO.window,PUBLIC_VERO.reader]){
    const center=Math.atan2(NOOK.spawn[0]-x,NOOK.spawn[1]-z);
    const delta=Math.atan2(Math.sin(center-NOOK.spawnYaw),Math.cos(center-NOOK.spawnYaw));
    assert.ok(Math.abs(delta)<halfFov-.02,delta);
  }
  assert.match(html,/NOOK.spawn\[1\]\), yaw:NOOK.spawnYaw/);
});

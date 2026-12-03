import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {streetFrame,sceneLayout,neutralLook,nudgeLook,doorBounds,panoramaDragSpan} from '../entrance-geometry.mjs';

for (const [w,h] of [[390,844],[428,926],[1366,768],[844,390]]) {
 test(`wide street shows new scenery in both directions (${w}×${h})`,()=>{
  const f=streetFrame(w,h),base=sceneLayout(w,h,neutralLook,f);
  const x = delta => sceneLayout(w,h,nudgeLook(neutralLook,delta,0),f).x;
  assert.ok(x(-1)-base.x > w*.3);
  assert.ok(base.x-x(1) > w*.3);
  assert.ok(base.height>h);
  const door=doorBounds(f);
  assert.ok(Math.abs((door.x-.5)*base.width+base.x)<w*.23);
  for (const [dx,dy] of [[1,1],[-1,-1],[-1,1],[1,-1]]) {
   const g=sceneLayout(w,h,nudgeLook(neutralLook,dx,dy),f);
   assert.ok(Math.abs(g.x)<= (g.width-w)/2+.001);
   assert.ok(Math.abs(g.y)<= (g.height-h)/2+.001);
  }
  assert.ok(w*.7/panoramaDragSpan(w)>.55);
 });
}
test('Both entry pages point to the same full width asset and use updated geometry',()=>{
 for(const page of ['index.html','entrance.html']){
  const html=readFileSync(new URL('../'+page,import.meta.url),'utf8');
  assert.match(html,/src="assets\/buchhaim-strassenpanorama\.webp\?v=050"/);
  assert.match(html,/entrance\.mjs\?v=060/);
  assert.match(html,/interior\.html\?v=060&amp;entry=door/);
 }
});

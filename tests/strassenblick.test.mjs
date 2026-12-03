import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import {sceneLayout,nudgeLook,neutralLook,FRAME} from '../entrance-geometry.mjs';

test('Vier Richtungen zeigen Pixel jenseits der ursprünglichen Bildgrenzen',()=>{
  const w=1672,h=941,range=(q)=>({
    left:(q.width-w)/2-q.x,right:(q.width+w)/2-q.x,
    top:(q.height-h)/2-q.y,bottom:(q.height+h)/2-q.y,
  });
  assert.equal(FRAME.innerWidth,w);
  assert.equal(FRAME.innerHeight,h);
  const base=range(sceneLayout(w,h,neutralLook));
  assert.equal(base.left,FRAME.left);
  assert.equal(base.top,FRAME.top);
  assert.equal(base.right,FRAME.left+w);
  assert.equal(base.bottom,FRAME.top+h);
  for(const [x,y,edge,sign] of [[-1,0,'left',-1],[1,0,'right',1],[0,-1,'top',-1],[0,1,'bottom',1]]){
    const l=nudgeLook(neutralLook,x,y), q=sceneLayout(w,h,l);
    assert.equal(q.look.zoom,1,'looking should not zoom');
    assert((range(q)[edge]-base[edge])*sign>=100,'each view needs real additional scenery');
  }
});
test('Außenansicht beginnt auf der Straße und nutzt das erweiterte Bild',()=>{
  const page=readFileSync(new URL('../index.html',import.meta.url),'utf8');
  assert.match(page,/src="assets\/buchhaim-strassenpanorama\.webp\?v=050"/);
  assert.match(page,/href="interior\.html\?v=063&amp;entry=door"/);
  assert.equal(page.match(/data-look="/g).length,4);
});

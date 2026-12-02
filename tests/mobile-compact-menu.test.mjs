import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const get=name=>readFileSync(new URL('../'+name,import.meta.url),'utf8');

test('mobile menu starts shut and contextual back coexists with the immersive restore control',()=>{
  const html=get('interior.html'),css=get('interior-touch.css');
  assert.ok(html.includes('id="mobileBack"'));
  assert.ok(html.includes('collapseRail(compactMobile.matches)'));
  assert.ok(html.includes("if(walkMode)setWalkMode(false);else goView('overview');"));
  assert.ok(css.includes('body.quiet #mobileBack'));
  assert.ok(html.includes('id="quietExit"'));
});

test('mobile camera, house, bookmarks and editor retain a route via the expandable menu',()=>{
  const html=get('interior.html'),css=get('interior-touch.css');
  for(const name of ['view','camera','journey','settings','edit']) assert.ok(html.includes('data-panel="'+name+'"'));
  for(const id of ['floorCycle','roofToggle','topView','saveVisit','restoreVisit','editToggle','editPanel']) assert.ok(html.includes('id="'+id+'"'));
  assert.ok(css.includes('#railTools:not([hidden])'));
  assert.ok(css.includes('#quickDock,#sceneStatus,#sceneHome'));
  assert.ok(html.includes("if(kind==='edit'&&!editMode)kind=null"));
});

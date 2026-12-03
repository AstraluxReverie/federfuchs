import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {runInNewContext} from 'node:vm';
const get=name=>readFileSync(new URL('../'+name,import.meta.url),'utf8');

test('three direct named floor buttons replace duplicated floor steppers, respect quiet mode',()=>{
  const html=get('interior.html'),css=get('interior-touch.css');
  const rail=html.match(/<nav id="floorRail"[^>]*>(.*?)<\/nav>/s);
  assert.ok(rail);
  for(const label of ['Keller','Erdgeschoss','Wohnbereich']) assert.ok(rail[1].includes(label));
  assert.equal((rail[1].match(/data-floor-jump=/g)||[]).length,3);
  assert.match(css,/body\.quiet #floorRail/);
  assert.match(css,/#floorRail button[^}]*min-height:44px/);
});

test('direct floor jump preserves walk mode and uses established spawn, respects active/stairs/edit cases',()=>{
  const html=get('interior.html');
  const block=html.match(/function jumpToFloor\(floor\)\{.*?\n  \}/s);
  assert.ok(block);
  const hits=[];
  const ctx={walkMode:true,editMode:false,navigation:{floor:1,flight:null},houseView:{floor:-1},goView:k=>hits.push(k),resetInput:()=>hits.push('reset'),updateCompactUI:()=>hits.push('update'),changeEditorFloor:f=>hits.push(f),setDrawer:k=>hits.push(k),compactMobile:{matches:false}};
  runInNewContext(block[0],ctx);
  ctx.jumpToFloor(0);assert.deepEqual(hits.splice(0),['reset','cellar','update']);
  ctx.jumpToFloor(1);assert.deepEqual(hits.splice(0),[]);
  ctx.navigation.flight=0;ctx.jumpToFloor(1);assert.deepEqual(hits.splice(0),['reset','shop','update']);
  ctx.walkMode=false;ctx.jumpToFloor(2);assert.deepEqual(hits.splice(0),['upper','update']);
  ctx.editMode=true;ctx.jumpToFloor(0);assert.deepEqual(hits.splice(0),[0,'update']);
  ctx.jumpToFloor(99);assert.deepEqual(hits,[]);
  assert.match(html,/walkMode\?\(navigation.flight===null\?navigation.floor:-1\):houseView.floor/);
});

test('keyboard floor shortcuts do not target the removed stepper buttons',()=>{
  const html=get('interior.html');
  assert.doesNotMatch(html,/getElementById\('quickFloor(?:Up|Down)'\)/);
  assert.match(html,/PageUp[^\n]*jumpToFloor/);
  assert.match(html,/PageDown[^\n]*jumpToFloor/);
});

test('opening a menu or leaving walk mode does not hide the direct floor buttons',()=>{
  assert.doesNotMatch(get('interior-touch.css'),/body:not\(\.railCollapsed\) #floorRail/);
});

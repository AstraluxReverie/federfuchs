import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
const source=name=>readFile(new URL('../'+name,import.meta.url),'utf8');

test('near facades hide automatically, far and interior walls stay full, walking keeps all walls',async()=>{
  const {automaticWallMode}=await import('../design-standard.js');
  assert.equal(typeof automaticWallMode,'function');
  assert.equal(automaticWallMode('front',4,4,false),'off');
  assert.equal(automaticWallMode('right',4,4,false),'off');
  assert.equal(automaticWallMode('back',4,4,false),'full');
  assert.equal(automaticWallMode('left',-4,-4,false),'off');
  assert.equal(automaticWallMode('back',-4,-4,false),'off');
  assert.equal(automaticWallMode(null,-4,-4,false),'full');
  assert.equal(automaticWallMode('left',-4,-4,true),'full');
});

test('legacy saved wall modes no longer override, travel data survive',async()=>{
  const {validateVisit}=await import('../rooms.js');
  const base={version:1,floor:2,scope:'single',roof:false,target:[0,1,2],camera:[2,3,4],room:'nook'};
  for(const mode of ['full','half','off','auto',undefined]) {
    const saved=validateVisit({...base,mode});
    assert.ok(saved);
    assert.equal(saved.mode,undefined);
    assert.deepEqual(saved.camera,[2,3,4]);
    assert.equal(saved.room,'nook');
  }
  assert.equal(validateVisit({...base,camera:[0,1,2]}),null);
});

test('only wall chooser was removed; roof, floor, and view access remain',async()=>{
  const html=await source('interior.html');
  assert.doesNotMatch(html,/data-wallmode|quickWalls|houseView\.mode/);
  assert.match(html,/modeFor=c=>[^\n]*automaticWallMode\(c.facadeSide,.*walkMode/);
  for(const id of ['quickRoof','quickTop','floorCycle','roofToggle','houseViewToggle']) assert.ok(html.includes('id="'+id+'"'));
});

import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
test('Kamera und Außenansicht nähern sich dem Ziel ohne Sprung oder Überziehen',async()=>{
 const {smoothValue}=await import('../smooth-input.mjs');
 let a=45;
 for(let i=0;i<45;i++){const prior=a;a=smoothValue(a,30,16,55,.03);assert(a<=prior&&a>=30);if(!i)assert(a>30);}
 assert.equal(a,30);
 const once=smoothValue(0,1,32,55,0);
 const twice=smoothValue(smoothValue(0,1,16,55,0),1,16,55,0);
 assert(Math.abs(once-twice)<1e-10);
});
test('Fingerbewegung wirkt auf beiden Achsen entgegengesetzt zur bisherigen Touchrichtung',async()=>{
 const {lookDragDelta}=await import('../smooth-input.mjs');
 assert.deepEqual(lookDragDelta(20,-10,true),[.09,-.038]);
 assert.deepEqual(lookDragDelta(20,-10,false),[-.08,.032]);
});
test('Street swipe uses cached size and paints once per animation frame',async()=>{
 const {dragBeyondSlop,dragScale}=await import('../smooth-input.mjs');
 assert.deepEqual(dragBeyondSlop(3,4,7),[0,0]);
 assert.deepEqual(dragBeyondSlop(20,0,7),[13,0]);
 assert.equal(dragScale(900,600,0,1),150);
 const exterior=readFileSync(new URL('../entrance.mjs',import.meta.url),'utf8');
 const input=exterior.slice(exterior.indexOf("stage.addEventListener('pointermove'"),exterior.indexOf('function stop'));
 assert.doesNotMatch(input,/clientWidth|clientHeight|style\./);
 assert.match(exterior,/requestAnimationFrame\(paintLook\)/);
});
test('Touch-Wisch kann Capture vom Bild übernehmen, ohne den Zug zu beenden',async()=>{
 const {captureEndedAtOwner}=await import('../smooth-input.mjs');
 const stage={},figure={},door={};
 assert.equal(captureEndedAtOwner({target:figure,pointerId:4},stage,4),false);
 assert.equal(captureEndedAtOwner({target:door,pointerId:4},stage,4),false);
 assert.equal(captureEndedAtOwner({target:stage,pointerId:15},stage,4),false);
 assert.equal(captureEndedAtOwner({target:stage,pointerId:4},stage,4),true);
 const exterior=readFileSync(new URL('../entrance.mjs',import.meta.url),'utf8');
 assert.match(exterior,/if\(captureEndedAtOwner\(e,stage,pointer\?\.id\)\)stop\(e\)/);
});

import test from 'node:test';
import assert from 'node:assert/strict';
test('Zwei Finger auseinander zoomen hinein, zusammen hinaus; Grenzen bleiben fest',async()=>{
 const {pinchFov}=await import('../walk-zoom.mjs');
 assert(pinchFov(45,100,150)<45);
 assert(pinchFov(45,100,65)>45);
 assert.equal(pinchFov(45,100,700),25);
 assert.equal(pinchFov(45,100,1),70);
});
test('Nach dem Pinch dreht der noch aufliegende Finger die Kamera nicht',async()=>{
 const {createWalkPinch}=await import('../walk-zoom.mjs');
 let lens=45;const p=createWalkPinch(()=>lens,v=>lens=v);
 assert.equal(p.down(1,0,0),false);
 assert.equal(p.down(2,100,0),true);
 assert.equal(p.move(2,150,0),true);assert(lens<45);
 assert.equal(p.end(2),true);
 assert.equal(p.move(1,15,0),true);
 assert.equal(p.end(1),true);
 assert.equal(p.down(3,10,10),false);
});
test('Unterbrechung entfernt beide Berührungen sauber',async()=>{
 const {createWalkPinch}=await import('../walk-zoom.mjs');
 let lens=45;const p=createWalkPinch(()=>lens,v=>lens=v);
 p.down(1,0,0);p.down(2,100,0);assert(p.locked());
 p.reset();
 assert.equal(p.move(2,150,0),false);
 assert.equal(lens,45);assert.equal(p.locked(),false);
});

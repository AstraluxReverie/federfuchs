import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const get=p=>readFileSync(new URL('../'+p,import.meta.url),'utf8');

test('Die Straße füllt die Seite und lädt im Hochformat mehr Himmel und Boden',async()=>{
 const css=get('entrance.css'),page=get('index.html');
 assert.match(css,/#stage\s*\{[^}]*height:100dvh/);
 assert.match(page,/data-fallback-portrait="assets\/buchhaim-strasse-hoch\.webp/);
 assert.match(css,/assets\/tuerblick-hd\.webp/);
 const {streetFrame,sceneLayout,neutralLook}=await import('../entrance-geometry.mjs');
 const geometry=(w,h,x,y)=>sceneLayout(w,h,{...neutralLook,x,y},streetFrame(w,h));
 for(const [w,h] of [[320,568],[390,844],[430,932]]){
   const b=geometry(w,h,0,0),u=geometry(w,h,0,-1),d=geometry(w,h,0,1);
   assert(u.y-b.y>=75);
   assert(b.y-d.y>=75);
   assert(b.width>=w&&b.height>=h);
   assert(u.height===d.height&&u.width===d.width);
 }
});
test('Die Türmarkierung bleibt über der selben Tür im Hochformat',async()=>{
 const {FRAME,PORTRAIT_FRAME,doorBounds,approachZoom,sceneLayout,neutralLook}=await import('../entrance-geometry.mjs');
 for(const [w,h,f] of [[320,568,PORTRAIT_FRAME],[390,844,PORTRAIT_FRAME],[1366,800,FRAME],[844,390,FRAME]]){
   const g=sceneLayout(w,h,neutralLook,f),door=doorBounds(f);
   const cx=(door.x-.5)*g.width+g.x+w*.5;
   const cy=(door.y-.5)*g.height+g.y+h*.5;
   assert(cx>w*.13&&cx<w*.88&&cy>h*.17&&cy<h*.84);
   assert(approachZoom(g,h,door)*door.height*g.height>=h*.98);
 }
});

import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const get=path=>readFileSync(new URL('../'+path,import.meta.url),'utf8');

test('Gehmodus bietet zwei beschriftete Vier-Richtungsfelder statt runder Sticks',()=>{
 const html=get('interior.html');
 assert.equal((html.match(/data-pad-direction="/g)||[]).length,8);
 assert.doesNotMatch(html,/class="stickWrap"/);
 assert.match(html,/id="hideInterface"[^>]*>UI ausblenden/);
 assert.match(get('interior-touch.css'),/--pad-size:44px/);
});
test('Ruheansicht lässt nur die 3D-Szene sichtbar und ein Tipp blendet das UI wieder ein',()=>{
 const css=get('interior-touch.css'),html=get('interior.html');
 assert.match(css,/body\.quiet\s*>\s*:not\(#app\):not\(#quietExit\)/);
 assert.match(css,/body\.quiet #quietExit[^}]*clip-path:inset\(50%\)/);
 assert.match(html,/if\(document\.body\.classList\.contains\('quiet'\)\)\{quiet\(false\);return;\}/);
});
function mock(){
 let now=0,id=0;const todo=new Map(),values=[];
 return {values,clock:{now:()=>now,schedule:(f,ms)=>{todo.set(++id,[now+ms,f]);return id;},cancel:i=>todo.delete(i)},
 tick(t){now+=t;for(const [i,[at,f]] of [...todo])if(at<=now&&todo.delete(i))f();}};
}
test('Kurzer Tipp wirkt kurz, längeres Drücken endet sofort beim Loslassen',async()=>{
 const {createDirectionPress}=await import('../direction-pad.mjs');const m=mock();
 const p=createDirectionPress((x,y)=>m.values.push([x,y]),{...m.clock,tapMs:120});
 assert.equal(p.start(11,'up'),true);m.tick(15);p.release(11);assert.deepEqual(m.values.at(-1),[0,-1]);
 m.tick(104);assert.deepEqual(m.values.at(-1),[0,-1]);m.tick(1);assert.deepEqual(m.values.at(-1),[0,0]);
 p.start(12,'right');m.tick(180);assert.deepEqual(m.values.at(-1),[1,0]);
 p.release(12);assert.deepEqual(m.values.at(-1),[0,0]);
});
test('Zweiter Finger kann denselben Pad nicht kapern; Abbruch stoppt ohne Nachlauf',async()=>{
 const {createDirectionPress}=await import('../direction-pad.mjs');const m=mock();
 const p=createDirectionPress((x,y)=>m.values.push([x,y]),{...m.clock,tapMs:120});
 p.start(1,'left');assert.equal(p.start(2,'down'),false);p.release(2);
 assert.deepEqual(m.values.at(-1),[-1,0]);p.cancel(1);assert.deepEqual(m.values.at(-1),[0,0]);
 p.tap('down');assert.deepEqual(m.values.at(-1),[0,1]);m.tick(120);assert.deepEqual(m.values.at(-1),[0,0]);
});

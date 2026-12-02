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
test('Gehmodus startet mit geschlossenem Werkzeugmenü und stellt Übersicht wieder her',()=>{
 const html=get('interior.html');
 assert.match(html,/id="railToggle"[^>]+aria-controls="railTools"/);
 assert.match(html,/let railBeforeWalk=null;/);
 assert.match(html,/function syncWalkRail\(on\)\{[\s\S]*railBeforeWalk=railCollapsed;[\s\S]*collapseRail\(true\);[\s\S]*collapseRail\(railBeforeWalk\);/);
 assert.match(html,/classList\.toggle\('walk', on\);\s+syncWalkRail\(on\);/);
 assert.match(html,/if\(key==='overview'&&walkMode\)\{setWalkMode\(false,'overview'\);return;\}/);
});
test('Mobile Gehansicht bietet großflächige Menü- und Ausblendentasten am oberen Rand',()=>{
 const css=get('interior-touch.css');
 assert.match(css,/body\.walk #toolRail button,body\.walk #hideInterface\s*\{[^}]*min-height:44px/);
 assert.match(css,/body\.walk #hideInterface\s*\{[^}]*right:max\(10px,env\(safe-area-inset-right\)\)/);
 assert.match(css,/body\.walk #sceneStatus,body\.walk #sceneWalkExit\{display:none!important\}/);
});
test('Öffnen der Werkzeuge im Gehen überschreibt die Einstellung der Übersicht nicht',async()=>{
 const vm=await import('node:vm');
 const js=get('interior.html');
 const subject=js.slice(js.indexOf('  let railBeforeWalk=null;'),js.indexOf("  railToggle.addEventListener('click'"));
 const calls=[],button={title:'',setAttribute:(k,value)=>calls.push([k,value]),querySelector:()=>label},label={textContent:''};
 const scope={panelButtons:[{dataset:{panel:'walk'},...button}],railCollapsed:false,
   collapseRail(value){calls.push(value);scope.railCollapsed=value;},setDrawer(value){calls.push(['drawer',value]);}};
 vm.runInNewContext(subject,scope);
 scope.syncWalkRail(true);assert.equal(scope.railCollapsed,true);assert.equal(label.textContent,'Übersicht');
 scope.collapseRail(false);scope.syncWalkRail(true);assert.equal(scope.railCollapsed,false);
 scope.syncWalkRail(false);assert.equal(scope.railCollapsed,false);assert.equal(label.textContent,'Gehen');
 scope.collapseRail(true);scope.syncWalkRail(true);scope.collapseRail(false);scope.syncWalkRail(false);
 assert.equal(scope.railCollapsed,true);assert.ok(calls.some(v=>Array.isArray(v)&&v[0]==='drawer'));
});

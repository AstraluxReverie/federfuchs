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
test('Querformat hält Nahaktionen zwischen den Daumenfeldern, Hochformat oberhalb',()=>{
 const css=get('interior-touch.css');
 const n=name=>Number(css.match(new RegExp(name+':(\\d+)px'))?.[1]);
 const pad=n('--walk-pad-width'),margin=n('--walk-edge'),gap=n('--walk-clearance'),action=n('--walk-action-limit');
 const limit=Number(css.match(/\(orientation:landscape\) and \(min-width:(\d+)px\)/)?.[1]);
 assert.equal(pad,136);assert.ok(margin>=8&&gap>=8&&action>=144);
 assert.match(css,/--walk-corridor:calc\(100dvw - var\(--walk-left\) - var\(--walk-right\) - 2 \* var\(--walk-pad-width\) - 2 \* var\(--walk-clearance\)\)/);
 assert.match(css,/#interactDoor,body\.walk #quickStand\{\s*bottom:var\(--walk-bottom\);\s*max-width:min\(var\(--walk-action-limit\),var\(--walk-corridor\)\)/);
 for(const [w,left,right] of [[568,0,0],[667,44,0],[812,44,44],[844,47,47],[932,59,59]]){
  assert.ok(w>=limit);
  const x1=Math.max(margin,left)+pad,x2=w-Math.max(margin,right)-pad;
  const mid=(x1+x2)/2,button=Math.min(x2-x1-2*gap,action);
  assert.ok(button>=144&&mid-button/2>=x1+gap&&mid+button/2<=x2-gap);
 }
 assert.match(css,/bottom:calc\(var\(--walk-bottom\) \+ var\(--walk-pad-height\) \+ var\(--walk-clearance\)\)/);
});
test('Sitzen zeigt nur Aufstehen, hält das Griffeld frei und unterbindet Türaktionen',()=>{
 const css=get('interior-touch.css'),html=get('interior.html');
 assert.match(css,/body\.walk\.walk-seated #mobileControls\{display:none!important\}/);
 assert.match(html,/classList\.toggle\('walk-seated',walkMode&&!!seatedState\)/);
 assert.match(html,/function useDoor\(\)\{if\(seatedState\)return;/);
 assert.match(html,/const d=walkMode&&!seatedState&&navigation\.flight===null\?nearestDoor\(\):null;/);
});
test('Kontextaktion reagiert auf echte Zustandswechsel und aktualisiert nicht ständig den Text',async()=>{
 const vm=await import('node:vm');
 const js=get('interior.html');
 const subject=js.slice(js.indexOf('  function useDoor('),js.indexOf('  // A touch of hidden movement'));
 let writes=0,txt='';
 const interaction={hidden:true,addEventListener(){},get textContent(){return txt;},set textContent(t){txt=t;writes++;}};
 const door={open:false,secret:true,floorIndex:1,leaves:[{g:{rotation:{y:0}},swing:-1}],x:0,z:0};
 const scope={ROHBAU:true,interaction,addEventListener(){},walkMode:true,seatedState:null,navigation:{floor:1,flight:null},
  nearestDoor:()=>door,doors:[door],sweepAllowsDoor:()=>true,RADIUS:.19,locationLabel:{},roomAt:()=>null,player:{pos:{x:1,z:0}}};
 vm.runInNewContext(subject,scope);
 scope.updateDoors();assert.equal(interaction.hidden,false);assert.equal(txt,'Tür öffnen');
 scope.updateDoors();assert.equal(writes,1);
 scope.useDoor();assert.equal(door.open,true);scope.updateDoors();assert.equal(txt,'Tür schließen');
 scope.seatedState={};scope.updateDoors();assert.equal(interaction.hidden,true);
 scope.useDoor();assert.equal(door.open,true);
});
test('Ruheansicht erklärt den Rückweg einmal und räumt danach den Bildschirm frei',async()=>{
 const vm=await import('node:vm');
 const js=get('interior.html');
 const subject=js.slice(js.indexOf('  const hideInterface='),js.indexOf('  function audioBurst'));
 const classes=new Set(),timeouts=new Map(),events={},focus=[];
 let id=0;
 const button=name=>({isConnected:true,setAttribute(){},addEventListener:(key,f)=>events[name+key]=f,focus:()=>focus.push(name)});
 const hide=button('hide'),show=button('show'),settings=button('settings');
 const body={classList:{contains:c=>classes.has(c),toggle(c,flag){flag?classes.add(c):classes.delete(c);},add:c=>classes.add(c),remove:c=>classes.delete(c)}};
 const scope={document:{body,activeElement:body,getElementById:name=>name==='hideInterface'?hide:show},quietBtn:settings,
  resetInput(){},addEventListener:(k,f)=>events[k]=f,setTimeout:(f,ms)=>(timeouts.set(++id,{f,ms}),id),clearTimeout:i=>timeouts.delete(i)};
 vm.runInNewContext(subject,scope);
 events.hideclick({currentTarget:hide});
 assert.deepEqual([...classes],['quiet','quietIntro']);assert.equal(focus.at(-1),'show');
 assert.equal(timeouts.size,1);const t=[...timeouts.values()][0];assert.ok(t.ms>=2000&&t.ms<=4000);
 t.f();assert.deepEqual([...classes],['quiet']);
 events.showclick({currentTarget:show});assert.equal(focus.at(-1),'hide');
 events.settingsclick({currentTarget:settings});assert.deepEqual([...classes],['quiet']);
 let prevented=false;
 events.keydown({code:'Escape',preventDefault(){prevented=true;}});
 assert.equal(prevented,true);assert.equal(focus.at(-1),'settings');assert.equal(classes.size,0);
});
test('Kurz sichtbarer Rückweg hat ein großes Ziel und respektiert den Displayausschnitt',()=>{
 const css=get('interior-touch.css');
 assert.match(css,/body\.quiet\.quietIntro #quietExit[^}]*min-height:44px/);
 assert.match(css,/body\.quiet\.quietIntro #quietExit[^}]*safe-area-inset-bottom/);
 assert.match(css,/body\.quiet\.quietIntro #quietExit[^}]*clip-path:none/);
 assert.match(get('interior.html'),/id="quietExit"[^>]+aria-keyshortcuts="Escape"/);
});

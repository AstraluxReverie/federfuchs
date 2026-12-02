import { neutralLook,nudgeLook,sceneLayout,FRAME,PORTRAIT_FRAME,doorBounds,approachZoom,streetFrame,panoramaDragSpan } from './entrance-geometry.mjs?v=050';
import {smoothValue,dragBeyondSlop,dragScale,captureEndedAtOwner} from './smooth-input.mjs?v=045';

const byId = id => document.getElementById(id);
const stage = byId('stage');
const scene = byId('scene');
const picture = byId('panorama');
const nav = stage.querySelector('nav');
let usingFallback=false;
const menu = byId('menu');
const enter = byId('enter');
const soundControl = byId('sound');
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let look = {...neutralLook}, shown = {...neutralLook}, viewWidth=0, viewHeight=0, dragX=1, dragY=1;
let lookFrame=0,lastPaint=0;
let pointer = null, dragged = false, entering = false, ready = false;
let leavingTimer,navigationTimer,approachTimer;
let frame=FRAME,portal=doorBounds(frame);

function draw(approach = false) {
  if (!ready || !viewWidth || !viewHeight) return;
  const g=sceneLayout(viewWidth,viewHeight,shown,frame);
  const zoom=approach?approachZoom(g,viewHeight,portal):g.look.zoom;
  const x=approach?-(portal.x-.5)*g.width*zoom:g.x;
  const y=approach?-(portal.y-.5)*g.height*zoom:g.y;
  scene.style.transform = 'translate(-50%,-50%) translate3d('+x+'px,'+y+'px,0) scale('+zoom+')';
}
function measureStage(){
  viewWidth=stage.clientWidth;
  viewHeight=stage.clientHeight;
  if(!viewWidth||!viewHeight)return;
  frame=usingFallback?(picture.currentSrc.includes('buchhaim-strasse-hoch.webp')?PORTRAIT_FRAME:FRAME):streetFrame(viewWidth,viewHeight);
  portal=doorBounds(frame);
  const g=sceneLayout(viewWidth,viewHeight,neutralLook,frame);
  scene.style.width=g.width+'px';
  scene.style.aspectRatio=frame.width+'/'+frame.height;
  for(const key of ['left','top','width','height'])scene.style.setProperty('--door-'+key,(portal[key]*100)+'%');
  dragX=usingFallback?dragScale(g.width,viewWidth):panoramaDragSpan(viewWidth);
  dragY=Math.max(46,(g.height-viewHeight)/3);
  draw(entering&&!reduce.matches);
}
function cancelLookFrame(){
  if(lookFrame)cancelAnimationFrame(lookFrame);
  lookFrame=0;lastPaint=0;
}
function requestLookFrame(){
  if(!lookFrame&&ready&&!entering)lookFrame=requestAnimationFrame(paintLook);
}
function paintLook(now){
  lookFrame=0;
  if(!ready||entering){lastPaint=0;return;}
  const elapsed=lastPaint?Math.min(64,now-lastPaint):1000/60;
  const follow=pointer&&dragged?19:58;
  lastPaint=now;
  for(const axis of ['x','y'])shown[axis]=reduce.matches?look[axis]:smoothValue(shown[axis],look[axis],elapsed,follow,.0008);
  draw();
  if(shown.x!==look.x||shown.y!==look.y)requestLookFrame();
  else lastPaint=0;
}
function status() {
  ready = picture.complete && picture.naturalWidth > 0;
  stage.classList.toggle('ready',ready);
  nav.hidden = !ready;
  scene.hidden = !ready;
  byId('missing').hidden = ready;
  measureStage();
}
function imageFailed(){
  if(!usingFallback){
    usingFallback=true;
    picture.src=matchMedia('(orientation: portrait)').matches?picture.dataset.fallbackPortrait:picture.dataset.fallback;
    return;
  }
  status();
}
picture.addEventListener('load',status);
picture.addEventListener('error',imageFailed);
if(picture.complete){if(picture.naturalWidth)status();else imageFailed();}
new ResizeObserver(measureStage).observe(stage);
function lookBy(dx,dy) {
  if(!ready||entering)return;
  look=nudgeLook(look,dx,dy);
  requestLookFrame();
}
nav.querySelectorAll('[data-look]').forEach(button=>{
  button.addEventListener('click',()=>{
    const [x,y]=button.dataset.look.split(',').map(Number);
    lookBy(x*.65,y*.65);
  });
});
byId('book').addEventListener('click',()=>menu.showModal());
byId('reset').addEventListener('click',()=>{
  look={...neutralLook};
  requestLookFrame();
  menu.close();
});
stage.addEventListener('pointerdown',e=>{
  if(!ready||entering||!e.isPrimary||(e.pointerType!=='touch'&&e.button!==0)||e.target.closest('button'))return;
  pointer={id:e.pointerId,x:e.clientX,y:e.clientY};
  dragged=false;
});
stage.addEventListener('pointermove',e=>{
  if(!pointer||e.pointerId!==pointer.id||entering)return;
  let dx=e.clientX-pointer.x,dy=e.clientY-pointer.y;
  if(!dragged){
    [dx,dy]=dragBeyondSlop(dx,dy,7);
    if(!dx&&!dy)return;
    dragged=true;
    try{stage.setPointerCapture(e.pointerId);}catch{}
    stage.classList.add('dragging');
  }
  lookBy(-dx/dragX,-dy/dragY);
  pointer.x=e.clientX;
  pointer.y=e.clientY;
});
function stop(e){
  if(e.pointerId!==pointer?.id)return;
  pointer=null;
  stage.classList.remove('dragging');
}
stage.addEventListener('pointerup',stop);
stage.addEventListener('pointercancel',stop);
stage.addEventListener('lostpointercapture',e=>{if(captureEndedAtOwner(e,stage,pointer?.id))stop(e);});
stage.addEventListener('click',e=>{
  if(dragged&&e.detail!==0&&e.target.closest('#door')){e.preventDefault();e.stopImmediatePropagation();}
},true);
addEventListener('keydown',e=>{
  if(menu.open||entering||e.target.closest?.('button,a,input,textarea,select'))return;
  const move={ArrowLeft:[-.65,0],ArrowRight:[.65,0],ArrowUp:[0,-.65],ArrowDown:[0,.65]}[e.key];
  if(move&&ready){e.preventDefault();lookBy(...move);}
});

const Audio = window.AudioContext || window.webkitAudioContext;
let audio, gain, timer, audible=false;
soundControl.hidden=!Audio;
function tone(frequency, length, volume, type='sine', start=0, destination=gain){
  if(!audio||audio.state!=='running')return;
  const t=audio.currentTime+start;
  const oscillator=audio.createOscillator(), envelope=audio.createGain();
  oscillator.type=type;
  oscillator.frequency.setValueAtTime(frequency,t);
  oscillator.frequency.exponentialRampToValueAtTime(frequency*.83,t+length);
  envelope.gain.setValueAtTime(.0001,t);
  envelope.gain.exponentialRampToValueAtTime(volume,t+.035);
  envelope.gain.exponentialRampToValueAtTime(.0001,t+length);
  oscillator.connect(envelope).connect(destination);
  oscillator.start(t);oscillator.stop(t+length+.02);
}
function texture(length, volume, frequency, start=0, destination=gain) {
  if(!audio||audio.state!=='running')return;
  const buffer=audio.createBuffer(1,Math.ceil(audio.sampleRate*length),audio.sampleRate);
  const channel=buffer.getChannelData(0);
  for(let i=0;i<channel.length;i++)channel[i]=(Math.random()*2-1)*Math.sin(Math.PI*i/channel.length)*volume;
  const n=audio.createBufferSource(),f=audio.createBiquadFilter();
  n.buffer=buffer;f.type='bandpass';f.frequency.value=frequency;f.Q.value=1.5;
  n.connect(f).connect(destination);n.start(audio.currentTime+start);
}
function street(){
  if(!audible||entering)return;
  const kind=Math.random();
  if(kind<.32){texture(1.7,.15,470);texture(.45,.09,1180,.5);}
  else if(kind<.53){tone(680,1.3,.04);tone(1020,.9,.025,'sine',.04);}
  else if(kind<.82){for(let i=0;i<4;i++){texture(.13,.25,125,.31*i);tone(65,.14,.026,'triangle',.31*i);}}
  else {texture(.45,.12,1560);texture(.65,.09,1950,.74);}
  timer=setTimeout(street,2300+Math.random()*2800);
}
function syncSoundControl(){
  soundControl.setAttribute('aria-pressed',String(audible));
  soundControl.textContent=audible?'Klang ausschalten':'Klang einschalten';
}
soundControl.addEventListener('click',async ()=>{
  if(!Audio||entering)return;
  try {
    clearTimeout(timer);
    if(audible){audible=false;await audio.suspend();}
    else{
      if(!audio){audio=new Audio();gain=audio.createGain();gain.gain.value=.56;gain.connect(audio.destination);}
      await audio.resume();audible=audio.state==='running';
      gain.gain.setValueAtTime(.56,audio.currentTime);
      street();
    }
  } catch {audible=false;}
  syncSoundControl();
});
function doorSound(){
  clearTimeout(timer);
  if(!audible||!audio||audio.state!=='running')return;
  gain.gain.setTargetAtTime(.001,audio.currentTime,.21);
  const entryGain=audio.createGain();entryGain.gain.value=.4;entryGain.connect(audio.destination);
  texture(.74,.30,420,0,entryGain);tone(152,.31,.045,'triangle',.06,entryGain);
  tone(980,.72,.036,'sine',.34,entryGain);
  setTimeout(()=>entryGain.disconnect(),1250);
}
function goInside(e){
  if(e.defaultPrevented||e.metaKey||e.ctrlKey||e.shiftKey||e.altKey||e.button!==0)return;
  if(!ready||reduce.matches){doorSound();return;}
  e.preventDefault();
  if(entering)return;
  entering=true;
  cancelLookFrame();
  const target=e.currentTarget.href;
  document.body.classList.add('entering');
  byId('status').textContent='Das Antiquariat wird geöffnet.';
  doorSound();
  const prefetch=document.createElement('link');
  prefetch.rel='prefetch';prefetch.href=target;document.head.append(prefetch);
  approachTimer=setTimeout(()=>draw(true),175);
  leavingTimer=setTimeout(()=>document.body.classList.add('leaving'),1190);
  navigationTimer=setTimeout(()=>location.assign(target),1485);
}
for(const link of [byId('door'),enter])link.addEventListener('click',goInside);
addEventListener('pagehide',()=>{
  cancelLookFrame();
  clearTimeout(timer);clearTimeout(leavingTimer);clearTimeout(navigationTimer);clearTimeout(approachTimer);
  audible=false;syncSoundControl();
  audio?.close().catch(()=>{});
  audio=null;gain=null;
});
addEventListener('pageshow',e=>{
  if(!e.persisted)return;
  entering=false;dragged=false;pointer=null;
  stage.classList.remove('dragging');
  shown={...look};
  document.body.classList.remove('entering','leaving');
  byId('status').textContent='';
  draw();
});
if('serviceWorker' in navigator&&location.protocol==='https:'){
  navigator.serviceWorker.register('./sw.js?v=052',{scope:'./',updateViaCache:'none'}).catch(()=>{});
}

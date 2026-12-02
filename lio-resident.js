import {planLio} from './lio-behavior.mjs?v=043';
import {createLioContact} from './lio-contact.mjs?v=049';

function props(THREE,counter){
  const scene=new THREE.Group();
  scene.name='Lios Leseplatz';scene.position.set(.33,1.207,.015);scene.rotation.y=.27;
  counter.add(scene);
  const velvet=new THREE.MeshPhysicalMaterial({color:0x233d6c,roughness:.92,sheen:1,sheenRoughness:.78,sheenColor:0x728bbc});
  const seams=new THREE.MeshStandardMaterial({color:0x415b9b,roughness:1});
  const brass=new THREE.MeshStandardMaterial({color:0x967447,metalness:.48,roughness:.47});
  const shade=new THREE.MeshStandardMaterial({color:0xe9bb73,emissive:0xffa756,emissiveIntensity:.3,roughness:.85,side:THREE.DoubleSide});
  function mesh(geo,mat,x,y,z,parent=scene){
    const c=new THREE.Mesh(geo,mat);c.position.set(x,y,z);parent.add(c);return c;
  }
  const pad=mesh(new THREE.SphereGeometry(1,28,14),velvet,0,.047,-.045);
  pad.scale.set(.30,.055,.219);
  const contact=createLioContact(THREE);contact.visible=false;scene.add(contact);
  const seam=mesh(new THREE.TorusGeometry(1,.018,6,40),seams,0,.038,-.045);
  seam.rotation.x=-Math.PI/2;seam.scale.set(.298,.217,.34);
  const lamp=new THREE.Group();lamp.name='Lios kleine Leselampe';lamp.position.set(.39,0,-.17);scene.add(lamp);
  mesh(new THREE.CylinderGeometry(.062,.077,.022,16),brass,0,.011,0,lamp);
  mesh(new THREE.CylinderGeometry(.009,.013,.26,10),brass,0,.145,0,lamp);
  mesh(new THREE.ConeGeometry(.095,.12,24,1,true),shade,0,.31,0,lamp);
  mesh(new THREE.SphereGeometry(.052,12,8),new THREE.MeshBasicMaterial({color:0xe2a85c}),0,.28,0,lamp);
  mesh(new THREE.SphereGeometry(.013,10,6),brass,0,.373,0,lamp);
  const pool=new THREE.PointLight(0xffc690,.32,1.35,2);pool.position.set(-.024,.265,.022);lamp.add(pool);
  return {scene,contact};
}

export function createLioResident(THREE,{house,counter,stove,louie}){
  const {scene:desk,contact}=props(THREE,counter);
  const hearth=new THREE.Group();
  hearth.name='Lios Schlafplatz vor dem Kamin';hearth.position.set(-.56,.022,.73);
  hearth.rotation.y=.54;
  stove.add(hearth);
  const louieHome={parent:louie.parent??house,p:louie.position.clone(),q:louie.quaternion.clone()};
  const eye=new THREE.Vector3(), local=new THREE.Vector3();
  let model=null, mixer=null, actions={}, action=null, head=null, book=null;
  let clock=0, greeted=false, waveUntil=0, readAfter=2.8, place='counter';

  function position(next){
    if(place===next)return;
    place=next;
    (place==='fire'?hearth:desk).add(model);
    model.position.set(0,place==='fire'?0:.104,0);
    model.rotation.set(0,0,0);
    if(book)book.visible=place==='counter';
    contact.visible=place==='counter';
    if(place==='fire'){
      stove.add(louie);louie.position.set(.47,.021,.84);louie.rotation.set(0,1.05,0);
    }else{
      louieHome.parent.add(louie);louie.position.copy(louieHome.p);louie.quaternion.copy(louieHome.q);
      louie.visible=counter.visible;
    }
  }

  function play(name,force=false){
    const next=actions[name]??actions.Idle;
    if(!next||(next===action&&!force))return;
    if(next===action){next.reset().play();return;}
    next.reset().fadeIn(.32).play();
    if(action)action.fadeOut(.32);
    action=next;
  }

  async function load(){
    const {GLTFLoader}=await import('./vendor/loaders/GLTFLoader.js');
    const gltf=await new GLTFLoader().loadAsync('./assets/lio-federfuchs.glb?v=049');
    const present=new Set(gltf.animations.map(a=>a.name));
    for(const n of ['Idle','Wave','Read','Sleep'])if(!present.has(n))throw Error('Missing Lio animation: '+n);
    model=gltf.scene;model.name='Lio';
    desk.add(model);model.position.set(0,.104,0);contact.visible=true;
    model.traverse(o=>{if(o.isMesh){o.castShadow=true;o.receiveShadow=true;}});
    mixer=new THREE.AnimationMixer(model);
    for(const clip of gltf.animations){
      const a=mixer.clipAction(clip);
      if(clip.name==='Wave'||clip.name==='Sleep'){
        a.setLoop(THREE.LoopOnce,1);a.clampWhenFinished=true;
      }
      actions[clip.name]=a;
    }
    head=model.getObjectByName('FaceAim');book=model.getObjectByName('BookRoot');
    play('Idle');
  }

  load().catch(e=>console.warn('Lio konnte nicht geladen werden',e));
  function wave(){
    if(!mixer||place!=='counter')return false;
    greeted=true;waveUntil=clock+actions.Wave.getClip().duration+.08;readAfter=waveUntil+2.2;
    play('Wave',true);return true;
  }
  function update(dt,{camera,area,mood,near}){
    if(!mixer)return;
    clock+=dt;
    const goal=planLio({area,mood,near,greeted});
    position(goal.place);
    if(place==='fire'){
      louie.visible=stove.visible;
      waveUntil=0;play('Sleep');
    }else if(goal.action==='Wave'){
      wave();
    }else if(clock>=waveUntil)play(clock<readAfter?'Idle':goal.action);
    mixer.update(dt);
    if(!head||!camera)return;
    const look=place==='counter'&&(area==='shop'||area==='overview');
    let yaw=0,pitch=0;
    if(look){
      camera.getWorldPosition(eye);
      head.getWorldPosition(local);
      const h=model.worldToLocal(local);
      const c=model.worldToLocal(eye);
      c.sub(h);
      const weight=action===actions.Read ? .28 : 1;
      yaw=THREE.MathUtils.clamp(Math.atan2(c.x,c.z),-.48,.48)*weight;
      pitch=THREE.MathUtils.clamp(-Math.atan2(c.y,Math.hypot(c.x,c.z)),-.25,.25)*weight;
    }
    head.rotation.y=THREE.MathUtils.lerp(head.rotation.y,yaw,1-Math.exp(-4.2*dt));
    head.rotation.x=THREE.MathUtils.lerp(head.rotation.x,pitch,1-Math.exp(-4.2*dt));
  }
  return {update,wave,get model(){return model;},get atFire(){return place==='fire';}};
}

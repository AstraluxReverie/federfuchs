// Fixed-room optical finish. The floor's geometry, original albedo/grain,
// books and collisions remain untouched. No shadow or post-processing pass.
const X=8.825, Z=5.08;
const clamp=(v,lo=0,hi=1)=>Math.min(hi,Math.max(lo,v));
const smooth=(a,b,x)=>{const t=clamp((x-a)/(b-a));return t*t*(3-2*t);};
const falloff=(distance,start,end)=>1-smooth(start,end,distance);
const rectDistance=(x,z,x0,x1,z0,z1)=>Math.hypot(Math.max(x0-x,0,x-x1),Math.max(z0-z,0,z-z1));
export const shopFloorUV=(x,z)=>[clamp((x+X)/(2*X)),clamp((z+Z)/(2*Z))];

export function shopFloorFinishAt(x,z){
  // Light owed by the fixed wainscot / floor contact, with an open threshold.
  const sides=falloff(X-Math.abs(x),.019,.41);
  const frontBack=falloff(Z-Math.abs(z),.016,.37)*smooth(.60,.82,Math.abs(x));
  const sofa=falloff(rectDistance(x,z,2.77,5.22,4.24,5.03),.02,.37);
  const ao=1-Math.max(sides*.30,frontBack*.29,sofa*.39);
  // Foot-polished boards from the threshold to the front of the counter.
  // Fixed grain variance is subdued, and worn high-traffic timber is not wet.
  const track=Math.exp(-.5*((z-(4.17+.083*x))/.47)**2)*smooth(-5.4,-3.6,x)*(1-smooth(.5,1.4,x));
  const grain=.026*Math.sin(x*63+z*2.7)+.018*Math.cos(x*31-z*12);
  return {ao,roughness:clamp(.89-.21*track+grain,.65,.95)};
}
export function bakeShopFloor(){
  const width=256,height=128,pixels=new Uint8Array(width*height*4);
  for(let j=0;j<height;j++)for(let i=0;i<width;i++){
    const {ao,roughness}=shopFloorFinishAt(X*(2*i/(width-1)-1),Z*(2*j/(height-1)-1));
    const k=(j*width+i)*4;
    pixels[k]=Math.round(ao*255);pixels[k+1]=Math.round(roughness*255);
    pixels[k+2]=0;pixels[k+3]=255;
  }
  return {pixels,width,height};
}
export function installShopFloorFinish(THREE,floor){
  const {pixels,width,height}=bakeShopFloor();
  const packed=new THREE.DataTexture(pixels,width,height,THREE.RGBAFormat,THREE.UnsignedByteType);
  packed.name='Federfuchs · Bodenpatina und Kontakt';
  packed.channel=1;packed.colorSpace=THREE.NoColorSpace;packed.generateMipmaps=true;
  packed.magFilter=THREE.LinearFilter;packed.minFilter=THREE.LinearMipmapLinearFilter;packed.needsUpdate=true;
  const materials=new Map();
  floor.updateMatrixWorld(true);
  floor.traverse(o=>{
    if(!o.isMesh)return;
    const pos=o.geometry.attributes.position,uv=new Float32Array(pos.count*2),point=new THREE.Vector3();
    for(let i=0;i<pos.count;i++){
      point.fromBufferAttribute(pos,i).applyMatrix4(o.matrixWorld);
      uv.set(shopFloorUV(point.x,point.z),i*2);
    }
    o.geometry.setAttribute('uv1',new THREE.BufferAttribute(uv,2));
    const apply=m=>{
      if(!m.isMeshStandardMaterial)return m;
      if(materials.has(m))return materials.get(m);
      const tuned=m.clone();
      tuned.aoMap=packed;tuned.aoMapIntensity=.94;
      // Iron fasteners and dark board gaps retain their original material response.
      if(m.name.startsWith('Weathered dark oak')){tuned.roughnessMap=packed;tuned.roughness=1;}
      materials.set(m,tuned);return tuned;
    };
    o.material=Array.isArray(o.material)?o.material.map(apply):apply(o.material);
  });
  return packed;
}
const DARK=Object.freeze({windowBounce:0,windowColor:0x839bb5,pendantRange:7.3,pendantScale:1});
const CUES=Object.freeze({
  day:Object.freeze({windowBounce:.81,windowColor:0xc2d7e7,pendantRange:7.9,pendantScale:.95}),
  evening:Object.freeze({windowBounce:.44,windowColor:0x9bb7d5,pendantRange:7.6,pendantScale:1.04}),
  night:Object.freeze({windowBounce:.12,windowColor:0x7691ad,pendantRange:7.3,pendantScale:1.12})
});
export function shopLightCue(mood,visible){
  return visible?(Object.hasOwn(CUES,mood)?CUES[mood]:CUES.evening):DARK;
}

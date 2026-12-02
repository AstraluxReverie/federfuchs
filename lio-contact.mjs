const cushion={x:.30,y:.055,z:.219,centerY:.047,centerZ:-.045};
const spots=[
  [-.059,.091,.032,.030,.48],
  [.059,.091,.032,.030,.48],
  [.156,-.024,.062,.060,.30],
  [0,-.045,.108,.073,.28]
];
export function lioPadSurface(x,z) {
  const d=(x/cushion.x)**2+((z-cushion.centerZ)/cushion.z)**2;
  return cushion.centerY+cushion.y*Math.sqrt(Math.max(0,1-d));
}
export function lioContactAlpha(x,z) {
  const edge=(x/cushion.x)**2+((z-cushion.centerZ)/cushion.z)**2;
  if(edge>=1)return 0;
  let open=1;
  for(const [cx,cz,sx,sz,weight] of spots)open*=1-weight*Math.exp(-.5*(((x-cx)/sx)**2+((z-cz)/sz)**2));
  return (1-open)*Math.min(1,(1-edge)*5);
}
export function createLioContact(THREE){
  const res=80,w=.61,d=.45,z0=cushion.centerZ;
  const bytes=new Uint8Array(res*res*4);
  for(let j=0;j<res;j++)for(let i=0;i<res;i++){
    const x=((i+.5)/res-.5)*w;
    const z=(.5-(j+.5)/res)*d+z0;
    const index=(j*res+i)*4;
    bytes[index]=bytes[index+1]=bytes[index+2]=255;
    bytes[index+3]=Math.round(255*lioContactAlpha(x,z));
  }
  const map=new THREE.DataTexture(bytes,res,res,THREE.RGBAFormat);
  map.needsUpdate=true;
  const geo=new THREE.PlaneGeometry(w,d,36,28);
  const position=geo.attributes.position;
  for(let i=0;i<position.count;i++){
    const x=position.getX(i),z=-position.getY(i)+z0;
    position.setXYZ(i,x,lioPadSurface(x,z)+.0017,z);
  }
  position.needsUpdate=true;geo.computeBoundingSphere();geo.computeVertexNormals();
  const mat=new THREE.MeshBasicMaterial({color:0x091122,map,transparent:true,opacity:.88,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-1});
  const mesh=new THREE.Mesh(geo,mat);
  mesh.name='Weicher Kontaktschatten auf Lios Samtkissen';
  mesh.raycast=()=>{}; // pure appearance
  return mesh;
}

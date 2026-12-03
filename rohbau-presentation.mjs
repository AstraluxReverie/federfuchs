// Floor-only drafting marks. No geometry participates in collision or interactions.
export function createPlanFootprints(T,obstacles,elevations) {
  const sets=elevations.map(()=>[]),seen=new Set();
  for(const {floor,x0,x1,z0,z1} of obstacles) {
    if(!sets[floor]||![x0,x1,z0,z1].every(Number.isFinite)||x1-x0<.08||z1-z0<.08) continue;
    const key=[floor,x0,x1,z0,z1].map(n=>n.toFixed(2)).join('|');
    if(seen.has(key))continue;
    seen.add(key);
    const dx=Math.min(.18,(x1-x0)*.24),dz=Math.min(.18,(z1-z0)*.24);
    for(const [x,z,sx,sz] of [[x0,z0,1,1],[x1,z0,-1,1],[x0,z1,1,-1],[x1,z1,-1,-1]]) {
      sets[floor].push(x,0,z,x+sx*dx,0,z,x,0,z,x,0,z+sz*dz);
    }
  }
  const material=new T.LineBasicMaterial({color:0x9db5a8,transparent:true,opacity:.66,depthWrite:false});
  return sets.flatMap((points,floor)=>{
    if(!points.length)return [];
    const geometry=new T.BufferGeometry();
    geometry.setAttribute('position',new T.Float32BufferAttribute(points,3));
    const mesh=new T.LineSegments(geometry,material);
    mesh.name='Möbelstellflächen · Planung';
    mesh.position.y=elevations[floor]+.011;
    mesh.raycast=()=>{};
    return [{floor,mesh}];
  });
}

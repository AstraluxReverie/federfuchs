const radians=Math.PI/180;
const distance=(a,b)=>Math.max(1,Math.hypot(a[0]-b[0],a[1]-b[1]));
export function pinchFov(startFov,startDistance,currentDistance,min=25,max=70) {
  const scale=Math.max(1,startDistance)/Math.max(1,currentDistance);
  const lens=2*Math.atan(Math.tan(startFov*radians/2)*scale)/radians;
  return Math.max(min,Math.min(max,lens));
}
export function createWalkPinch(getFov,setFov) {
  const touches=new Map();
  let active=false,baseline=null;
  function seed(){
    const a=[...touches].slice(0,2);
    baseline=a.length===2?{ids:a.map(t=>t[0]),distance:distance(a[0][1],a[1][1]),fov:getFov()}:null;
  }
  return {
    down(id,x,y){
      touches.set(id,[x,y]);
      if(touches.size>=2){active=true;if(!baseline)seed();}
      return active;
    },
    move(id,x,y){
      if(!touches.has(id))return false;
      touches.set(id,[x,y]);
      if(baseline){
        const [a,b]=baseline.ids.map(i=>touches.get(i));
        if(a&&b)setFov(pinchFov(baseline.fov,baseline.distance,distance(a,b)));
      }
      return active;
    },
    end(id){
      if(!touches.has(id))return false;
      const was=active;touches.delete(id);
      if(!touches.size){active=false;baseline=null;}
      else if(baseline?.ids.includes(id))seed();
      return was;
    },
    locked:()=>active,
    reset(){touches.clear();active=false;baseline=null;}
  };
}

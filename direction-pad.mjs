const vectors = {up:[0,-1],down:[0,1],left:[-1,0],right:[1,0]};

export function createDirectionPress(output,{
  tapMs=120, now=()=>performance.now(),
  schedule=(fn,ms)=>setTimeout(fn,ms), cancel=timer=>clearTimeout(timer)
}={}) {
  let pointer=null,started=0,timer=null;
  function clearTimer(){if(timer!==null){cancel(timer);timer=null;}}
  function stop(){clearTimer();pointer=null;output(0,0);}
  function choose(direction){return Object.hasOwn(vectors,direction)?vectors[direction]:null;}
  return {
    start(id,direction){
      if(pointer!==null)return false;
      const move=choose(direction);
      if(!move)return false;
      clearTimer();
      pointer=id;started=now();
      output(...move);
      return true;
    },
    release(id){
      if(pointer===null||pointer!==id)return;
      pointer=null;
      const remaining=tapMs-(now()-started);
      if(remaining>0)timer=schedule(stop,remaining);else stop();
    },
    cancel(id){
      if(id===undefined||pointer===id)stop();
    },
    tap(direction){
      if(pointer!==null)return false;
      const move=choose(direction);
      if(!move)return false;
      clearTimer();
      output(...move);timer=schedule(stop,tapMs);
      return true;
    }
  };
}

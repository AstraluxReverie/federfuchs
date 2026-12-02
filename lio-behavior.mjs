export function planLio({mood='day',area='shop',near=false,greeted=false}={}){
  if(area==='nook'&&(mood==='evening'||mood==='night'))return {place:'fire',action:'Sleep'};
  return {place:'counter',action:area==='shop'&&near&&!greeted?'Wave':'Read'};
}

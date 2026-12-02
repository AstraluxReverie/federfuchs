export const FRAME = Object.freeze({width:2220,height:1290,innerWidth:1672,innerHeight:941,left:274,top:175});
const clamp = (n, floor, ceil) => Math.min(ceil, Math.max(floor, n));
export const neutralLook = Object.freeze({x:0, y:0, zoom:1});
export const doorCenter = Object.freeze({
  x:(FRAME.left + 850 + 67)/FRAME.width,
  y:(FRAME.top + 503 + 125)/FRAME.height
});
export function nudgeLook(look, dx, dy) {
  return {x:clamp(look.x + dx,-1,1),y:clamp(look.y + dy,-1,1),zoom:1};
}
export function sceneLayout(stageWidth, stageHeight, look = neutralLook) {
  const scale = Math.max(stageHeight / FRAME.innerHeight, stageWidth / FRAME.innerWidth);
  const height = FRAME.height * scale;
  const width = FRAME.width * scale;
  const maxX = Math.max(0, (width - stageWidth) / 2);
  const maxY = Math.max(0, (height - stageHeight) / 2);
  const centerX = (FRAME.width/2 - FRAME.left - FRAME.innerWidth/2)*scale - Math.max(0,FRAME.innerWidth*scale-stageWidth)*.075;
  const centerY = (FRAME.height/2 - FRAME.top - FRAME.innerHeight/2)*scale;
  const offset = (center,extent,dir) => dir < 0 ? center + (extent-center)*-dir : center - (extent+center)*dir;
  return {width,height,x:clamp(offset(centerX,maxX,look.x),-maxX,maxX),y:clamp(offset(centerY,maxY,look.y),-maxY,maxY),look};
}

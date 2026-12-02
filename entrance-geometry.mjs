const ratio = 1672 / 941;
const clamp = (n, floor, ceil) => Math.min(ceil, Math.max(floor, n));
export const neutralLook = Object.freeze({x:0, y:0, zoom:1});
export function nudgeLook(look, dx, dy) {
  return {x:clamp(look.x + dx,-1,1),y:clamp(look.y + dy,-1,1),zoom:Math.max(1.26,look.zoom)};
}
export function sceneLayout(stageWidth, stageHeight, look = neutralLook) {
  const height = Math.max(stageHeight, stageWidth / ratio);
  const width = height * ratio;
  const maxX = Math.max(0, (width * look.zoom - stageWidth) / 2);
  const maxY = Math.max(0, (height * look.zoom - stageHeight) / 2);
  const center = -Math.max(0, width - stageWidth) * .075;
  return {width,height,x:clamp(center - look.x * maxX,-maxX,maxX),y:-look.y * maxY,look};
}

export const FRAME=Object.freeze({
  width:2220,height:1290,innerWidth:1672,innerHeight:941,left:274,top:175,doorLeft:1124,doorTop:678
});
export const PORTRAIT_FRAME=Object.freeze({
  width:1800,height:3260,innerWidth:1380,innerHeight:2320,left:235,top:460,doorLeft:914,doorTop:1663
});
// Both orientations share the same 3:2 street painting and the same portal coordinates.
const STREET={width:3072,height:2048,doorLeft:1537,doorTop:1044,doorWidth:81,doorHeight:151};
const STREET_WIDE=Object.freeze({...STREET,innerWidth:1520,innerHeight:850,left:785,top:563});
const STREET_TALL=Object.freeze({...STREET,innerWidth:840,innerHeight:1405,left:1125,top:315});
export const streetFrame=(w,h)=>w<h?STREET_TALL:STREET_WIDE;
// Give a thumb consistent travel on the new panorama, regardless of image width.
export const panoramaDragSpan=w=>Math.max(72,w*1.08);
const clamp=(n,lo,hi)=>Math.min(hi,Math.max(lo,n));
export const neutralLook=Object.freeze({x:0,y:0,zoom:1});
export function doorBounds(frame=FRAME){
  const left=frame.doorLeft/frame.width,top=frame.doorTop/frame.height,width=(frame.doorWidth??134)/frame.width,height=(frame.doorHeight??250)/frame.height;
  return {left,top,width,height,x:left+width/2,y:top+height/2};
}
export function approachZoom(g,viewHeight,bounds=doorBounds()){
  return Math.max(4.65,viewHeight*1.055/(g.height*bounds.height));
}
export function nudgeLook(look,dx,dy){
  return {x:clamp(look.x+dx,-1,1),y:clamp(look.y+dy,-1,1),zoom:1};
}
export function sceneLayout(stageWidth,stageHeight,look=neutralLook,frame=FRAME){
  const scale=Math.max(stageHeight/frame.innerHeight,stageWidth/frame.innerWidth);
  const height=frame.height*scale,width=frame.width*scale;
  const maxX=Math.max(0,(width-stageWidth)/2),maxY=Math.max(0,(height-stageHeight)/2);
  const centerX=(frame.width/2-frame.left-frame.innerWidth/2)*scale-Math.max(0,frame.innerWidth*scale-stageWidth)*.075;
  const centerY=(frame.height/2-frame.top-frame.innerHeight/2)*scale;
  const offset=(center,extent,dir)=>dir<0?center+(extent-center)*-dir:center-(extent+center)*dir;
  return {width,height,x:clamp(offset(centerX,maxX,look.x),-maxX,maxX),y:clamp(offset(centerY,maxY,look.y),-maxY,maxY),look};
}

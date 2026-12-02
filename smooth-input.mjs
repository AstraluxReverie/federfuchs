export function smoothValue(shown,target,elapsedMs,timeConstantMs,epsilon=.001){
  if(elapsedMs<=0)return shown;
  const next=target+(shown-target)*Math.exp(-elapsedMs/timeConstantMs);
  return Math.abs(next-target)<=epsilon?target:next;
}
export function lookDragDelta(dx,dy,touch){
  return touch?[dx*.0045,dy*.0038]:[-dx*.004,-dy*.0032];
}
export function dragBeyondSlop(dx,dy,threshold){
  const length=Math.hypot(dx,dy);
  if(length<=threshold)return [0,0];
  const rest=1-threshold/length;
  return [dx*rest,dy*rest];
}
export function dragScale(sceneSize,viewport){
  return Math.max(72,(sceneSize-viewport)/2);
}
export function captureEndedAtOwner(event,owner,pointerId){
  // Touch assigns implicit capture to the touched child. Moving capture to
  // the stage raises a bubbling lostpointercapture on that child, not on us.
  return pointerId!=null&&event.pointerId===pointerId&&event.target===owner;
}

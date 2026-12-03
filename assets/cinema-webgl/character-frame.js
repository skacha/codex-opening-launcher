// 人物仅使用屏幕空间的完整原画；一个缩放系数同时决定宽和高。
const clamp=x=>Math.max(0,Math.min(1,x));
const ease=x=>{x=clamp(x);return x*x*x*(x*(x*6-15)+10)};
const ramp=(t,a,b)=>ease((t-a)/(b-a));
export function characterFrame(t,width,height,aspect){
  if(![t,width,height,aspect].every(Number.isFinite)||width<=0||height<=0||aspect<=0)throw Error('人物画幅参数无效');
  const approach=ramp(t,7,10.7),close=ramp(t,2.7,3.8)*(1-ramp(t,4.5,5.9)),appear=ramp(t,1.25,2.7);
  const h=Math.min(height*(.70+.09*close-.09*approach),width*.70/aspect),w=h*aspect;
  const marginX=width*.04,marginY=height*.07;
  const centerX=Math.max(marginX+w/2,Math.min(width-marginX-w/2,width*(.5-.29*approach)));
  const centerY=Math.max(marginY+h/2,Math.min(height-marginY-h/2,height*(.515+.004*Math.sin(t*1.05)+.02*(1-appear))));
  return {left:centerX-w/2,top:centerY-h/2,width:w,height:h,opacity:appear*(1-ramp(t,9,10.9))};
}
export function assertCharacterFrame(frame,width,height,aspect){
  const error=Math.abs(frame.width/frame.height/aspect-1);
  if(error>1e-10||frame.left<-.01||frame.top<-.01||frame.left+frame.width>width+.01||frame.top+frame.height>height+.01)throw Error('人物比例或画幅边界检查失败');
  return error;
}

// 单视图重建的体积约束：头、躯干、裙摆与腿部分区，避免整张图成为薄片。
export const legJoints={
  hanging:{hip:[.07,.28,.02],knee:[.06,-.34,.04],ankle:[.07,-1.04,.02]},
  raised:{hip:[-.13,.28,.02],knee:[-.14,-.2965,.25],ankle:[-.13,-.9645,.04]}
};
function sphereSection(x,y,cx,cy,rx,ry,rz,cz){const r=1-((x-cx)/rx)**2-((y-cy)/ry)**2;return r>0?[cz-rz*Math.sqrt(r),cz+rz*Math.sqrt(r)]:null}
function smooth(a,b,v){const t=Math.max(0,Math.min(1,(v-a)/(b-a)));return t*t*(3-2*t)}
function limbSection(x,y,a,b,r){const dx=b[0]-a[0],dy=b[1]-a[1],u=Math.max(0,Math.min(1,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy))),px=a[0]+dx*u,py=a[1]+dy*u,d=Math.hypot(x-px,y-py);if(d>=r*1.7)return null;const z=a[2]+(b[2]-a[2])*u,h=Math.sqrt(Math.max(0,r*r-d*d));return[z-h,z+h,1-smooth(r*.4,r*1.7,d)]}
export function bodyVolume(x,y,depth){
  let front=(depth-.34)*.23,back=front-.025;
  const parts=[[0,1.045,.165,.235,.16,0],[0,.815,.078,.135,.075,0],[0,.55,.225,.29,.14,0],[0,.26,.16,.22,.12,0],[0,.08,.235,.22,.15,0]];
  parts.push([0,-.72,.58,.78,.28,-.02]);
  // 前抬膝盖同时顶起附近衣褶；保留从髋到膝、再到踝的完整空间链条。
  if(x>-.28&&x<-.01&&y>-.48&&y<-.12)parts.push([-.14,-.2965,.12,.17,.12,.13]);
  for(const part of parts){const p=sphereSection(x,y,...part);if(p){front=Math.max(front,p[1]);back=Math.min(back,p[0])}}
  // 连续空间权重替代逐像素肤色二值判定，避免肤色阴影处的高度突变和锯齿破面。
  if(y<.2){for(const leg of Object.values(legJoints)){const toe=[leg.ankle[0],leg.ankle[1]-.13,leg.ankle[2]+.015];for(const [a,b,r] of [[leg.hip,leg.knee,.075],[leg.knee,leg.ankle,.055],[leg.ankle,toe,.047]]){const p=limbSection(x,y,a,b,r);if(p){const w=p[2]*(1-smooth(-.1,.2,y));front=front*(1-w)+p[1]*w;back=back*(1-w)+p[0]*w}}}}
  return {front,back:Math.min(back,front-.02)};
}

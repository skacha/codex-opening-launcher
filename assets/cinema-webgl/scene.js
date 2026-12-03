/* 舞台独立环绕；人物为无形变的屏幕空间原画。 */
import * as THREE from '../vendor/three/three.module.js';
import {CSS3DObject,CSS3DRenderer} from '../vendor/three/CSS3DRenderer.js';
import {characterFrame,assertCharacterFrame} from './character-frame.js';
const $=s=>document.querySelector(s),host=window.__CODEX_HOST_CONFIG__||{};
const clamp=x=>Math.max(0,Math.min(1,x)),ease=x=>{x=clamp(x);return x*x*x*(x*(x*6-15)+10)},ramp=(t,a,b)=>ease((t-a)/(b-a));
function post(event,data={}){if(window.chrome?.webview)window.chrome.webview.postMessage({event,...data})}
window.addEventListener('error',e=>post('failure',{message:e.message}));window.addEventListener('unhandledrejection',e=>post('failure',{message:String(e.reason)}));
try{
const renderer=new THREE.WebGLRenderer({canvas:$('#world'),antialias:true,alpha:false,preserveDrawingBuffer:true,powerPreference:'high-performance'});
renderer.setClearColor(0xf7f3fb);renderer.outputColorSpace=THREE.SRGBColorSpace;renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=.94;renderer.shadowMap.enabled=true;renderer.shadowMap.type=THREE.PCFSoftShadowMap;
renderer.debug.onShaderError=(gl,program,vertex,fragment)=>{throw new Error('三维着色器编译失败：'+gl.getShaderInfoLog(vertex)+' / '+gl.getShaderInfoLog(fragment))};
const scene=new THREE.Scene();scene.background=new THREE.Color(0xf7f3fb);scene.fog=new THREE.FogExp2(0xf7f3fb,.026);
// 自建环境光贴图用于材质反射，不把角色灰度深度图当作颜色图。
const skyCanvas=document.createElement('canvas');skyCanvas.width=2048;skyCanvas.height=1024;const skyContext=skyCanvas.getContext('2d'),skyGradient=skyContext.createLinearGradient(0,0,0,1024);skyGradient.addColorStop(0,'#fdfbff');skyGradient.addColorStop(.53,'#f6f0ff');skyGradient.addColorStop(1,'#d8c9ed');skyContext.fillStyle=skyGradient;skyContext.fillRect(0,0,2048,1024);for(let i=0;i<8;i++){const g=skyContext.createLinearGradient(i*256,0,i*256+100,0);g.addColorStop(0,'rgba(255,255,255,0)');g.addColorStop(.5,'rgba(255,255,255,.8)');g.addColorStop(1,'rgba(255,255,255,0)');skyContext.fillStyle=g;skyContext.fillRect(i*256,0,100,1024)}const skyTexture=new THREE.CanvasTexture(skyCanvas);skyTexture.mapping=THREE.EquirectangularReflectionMapping;skyTexture.colorSpace=THREE.SRGBColorSpace;const pmrem=new THREE.PMREMGenerator(renderer);scene.environment=pmrem.fromEquirectangular(skyTexture).texture;scene.background=skyTexture;
const camera=new THREE.PerspectiveCamera(36,16/9,.05,100),cssScene=new THREE.Scene(),cssRenderer=new CSS3DRenderer();$('#css-world').appendChild(cssRenderer.domElement);
scene.add(new THREE.HemisphereLight(0xffffff,0xb7a5d1,1.05));
const key=new THREE.DirectionalLight(0xfffbff,1.65);key.position.set(-3,7,6);key.castShadow=true;key.shadow.mapSize.set(4096,4096);key.shadow.camera.left=-4;key.shadow.camera.right=4;key.shadow.camera.top=4;key.shadow.camera.bottom=-4;key.shadow.normalBias=.008;key.shadow.bias=-.0001;key.shadow.radius=3;scene.add(key);
const rim=new THREE.DirectionalLight(0xc0a5ff,1.35);rim.position.set(4,5,-5);scene.add(rim);const fill=new THREE.DirectionalLight(0xffffff,.65);fill.position.set(5,3,5);scene.add(fill);
const pearl=new THREE.MeshStandardMaterial({color:0xf9f6fd,roughness:.26,metalness:.18}),silver=new THREE.MeshStandardMaterial({color:0xd7c6ec,roughness:.22,metalness:.58}),glow=new THREE.MeshBasicMaterial({color:0xc4a6ec,transparent:true,opacity:.52});
function mesh(geometry,material,x=0,y=0,z=0){const m=new THREE.Mesh(geometry,material);m.position.set(x,y,z);scene.add(m);return m}
const floor=mesh(new THREE.CircleGeometry(100,160),pearl);floor.rotation.x=-Math.PI/2;floor.receiveShadow=true;
const plinth=mesh(new THREE.CylinderGeometry(2.05,2.22,.16,128),pearl,0,.08);plinth.receiveShadow=true;plinth.castShadow=true;
// 地台中央的柔和环境阴影；人物移向工作区时同步减淡。
const shadowCanvas=document.createElement('canvas');shadowCanvas.width=512;shadowCanvas.height=512;const shadowContext=shadowCanvas.getContext('2d'),shadowGradient=shadowContext.createRadialGradient(256,256,8,256,256,252);shadowGradient.addColorStop(0,'rgba(91,65,123,.20)');shadowGradient.addColorStop(.45,'rgba(112,87,146,.09)');shadowGradient.addColorStop(1,'rgba(132,108,160,0)');shadowContext.fillStyle=shadowGradient;shadowContext.fillRect(0,0,512,512);const contact=mesh(new THREE.PlaneGeometry(1.55,.82),new THREE.MeshBasicMaterial({map:new THREE.CanvasTexture(shadowCanvas),transparent:true,depthWrite:false,toneMapped:false}),0,.165,.02);contact.rotation.x=-Math.PI/2;
const rings=[];
for(let i=0;i<8;i++){const r=mesh(new THREE.TorusGeometry(2.15+i*.54,i%3===0?.016:.006,8,256),i%3===0?silver:glow,0,.025+i*.002);r.rotation.x=Math.PI/2;rings.push(r)}
for(let i=0;i<12;i++){const a=i*Math.PI/6,r=10.5;const pillar=mesh(new THREE.CylinderGeometry(.028,.055,6.6,12),silver,Math.cos(a)*r,3.3,Math.sin(a)*r);pillar.castShadow=true;
const arch=mesh(new THREE.TorusGeometry(8.7,.026,8,160,Math.PI),silver);arch.rotation.y=a;arch.position.y=.03;}
const gimbals=[];
const orbitMaterial=silver.clone();orbitMaterial.transparent=true;orbitMaterial.opacity=.32;orbitMaterial.depthWrite=false;
for(let i=0;i<4;i++){const group=new THREE.Group();group.position.y=1.8;const ring=new THREE.Mesh(new THREE.TorusGeometry(2.8+i*.20,.007+i*.0015,8,320),orbitMaterial);group.add(ring);for(let n=0;n<28;n++){const a=n*Math.PI/14,bead=new THREE.Mesh(new THREE.BoxGeometry(.014,.042,.02),n%7===0?glow:orbitMaterial);bead.position.set(Math.cos(a)*(2.8+i*.20),Math.sin(a)*(2.8+i*.20),0);bead.rotation.z=a;group.add(bead)}scene.add(group);gimbals.push(group)}
const heroFrame=$('#hero-frame'),heroImage=$('#hero-image');await heroImage.decode();const heroAspect=heroImage.naturalWidth/heroImage.naturalHeight;let currentCharacterFrame;
function panelTexture(i){const c=document.createElement('canvas');c.width=768;c.height=460;const x=c.getContext('2d');x.fillStyle='rgba(253,251,255,.88)';x.fillRect(0,0,768,460);x.strokeStyle='#c4b1dc';x.lineWidth=2;x.strokeRect(2,2,764,456);x.fillStyle='#9d86b6';x.font='18px Consolas';x.fillText(['IDEATION','CONTEXT','CREATION','REVIEW','WORKSPACE','CONNECTION'][i],42,52);x.font='34px Segoe UI';x.fillStyle='#5e4a73';x.fillText(['Imagine the next.','Every detail connected.','Make it real.','A clearer perspective.','A world of possibilities.','Build together.'][i],42,113);x.strokeStyle='#bea3dd';x.lineWidth=3;x.beginPath();for(let n=0;n<=120;n++){const px=42+n*5.5,py=260+Math.sin(n*.07+i)*35+Math.cos(n*.14)*18;if(n===0)x.moveTo(px,py);else x.lineTo(px,py)}x.stroke();x.strokeStyle='#e7deef';x.lineWidth=1;for(let j=0;j<4;j++){x.beginPath();x.moveTo(42,210+j*48);x.lineTo(720,210+j*48);x.stroke()}x.fillStyle='#b19ac7';for(let n=0;n<26;n++)x.fillRect(42+n*25,400-((n*19+i*11)%70),7,((n*19+i*11)%70)+1);const tx=new THREE.CanvasTexture(c);tx.colorSpace=THREE.SRGBColorSpace;tx.anisotropy=8;return tx}
const panels=[];for(let i=0;i<6;i++){const a=(i/6)*Math.PI*2+.1,p=mesh(new THREE.PlaneGeometry(1.25,.75),new THREE.MeshBasicMaterial({map:panelTexture(i),transparent:true,opacity:.65,side:THREE.DoubleSide,depthWrite:false,toneMapped:false}));p.userData={a};panels.push(p)}
const screenElement=document.createElement('div');screenElement.className='screen-frame';screenElement.innerHTML=$('#screen-template').innerHTML;const cssScreen=new CSS3DObject(screenElement);cssScreen.scale.setScalar(4/942);cssScreen.position.set(2.8,1.9,-2.5);cssScene.add(cssScreen);
const overlay=$('#screen-overlay');overlay.innerHTML=$('#screen-template').innerHTML;

function resize(){const w=window.innerWidth,h=window.innerHeight;renderer.setPixelRatio(Math.min(3,window.devicePixelRatio||1));renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();cssRenderer.setSize(w,h)}resize();window.addEventListener('resize',resize);
const endDistance=(522*(4/942))/(2*Math.tan(THREE.MathUtils.degToRad(18))*.725),viewHeight=2*endDistance*Math.tan(THREE.MathUtils.degToRad(18)),viewWidth=viewHeight*16/9;
const endCamera=new THREE.Vector3(2.8+.009*viewWidth,1.9-.0435*viewHeight,-2.5+endDistance),endLook=new THREE.Vector3(endCamera.x,endCamera.y,-2.5);
const orbitEnd=new THREE.Vector3(Math.sin(.46)*6.7,2.65,Math.cos(.46)*6.7),flight=new THREE.CatmullRomCurve3([orbitEnd,new THREE.Vector3(4.9,2.7,4.5),new THREE.Vector3(4.45,2.15,2.55),endCamera]);
let frozen=false,start=0,complete=false;const sent={};
function render(t){resize();const awaken=ramp(t,1.25,2.7),dolly=ramp(t,2.7,3.8)*(1-ramp(t,4.5,5.9)),yaw=-.38+.84*ramp(t,0,7),radius=9-2.3*ramp(t,0,3)-1.35*dolly,approach=ramp(t,7,11.1),exit=ramp(t,11.7,13.5);
if(t<=7){camera.position.set(Math.sin(yaw)*radius,2.35+.3*ramp(t,0,7),Math.cos(yaw)*radius);camera.lookAt(0,1.6+.25*dolly,0)}else{camera.position.copy(flight.getPoint(approach));camera.lookAt(new THREE.Vector3(0,1.6,0).lerp(endLook,approach))}
// 整张原画保持比例，只有屏幕空间位移和等比缩放。
currentCharacterFrame=characterFrame(t,window.innerWidth,window.innerHeight,heroAspect);assertCharacterFrame(currentCharacterFrame,window.innerWidth,window.innerHeight,heroAspect);for(const name of ['left','top','width','height'])heroFrame.style[name]=currentCharacterFrame[name]+'px';heroFrame.style.opacity=currentCharacterFrame.opacity;
contact.material.opacity=awaken*(1-ramp(t,7,8))*.6;
gimbals.forEach((g,i)=>{g.rotation.set(.35+i*.55,t*(i%2?-.045:.05)+i*.65,.3+i*.4)});
panels.forEach((p,i)=>{const a=p.userData.a+t*.055;p.position.set(Math.sin(a)*3.8,1.85+Math.sin(a*2+i)*.65+Math.sin(t*.8+i)*.035,Math.cos(a)*3.8);p.quaternion.copy(camera.quaternion);camera.updateMatrixWorld();const projected=p.position.clone().project(camera),avoid=ramp(Math.abs(projected.x),.17,.5);p.material.opacity=.65*ramp(t,1.7+i*.12,3.1+i*.12)*(1-ramp(t,9,11))*(.035+.965*avoid)});
key.position.x=-3+Math.sin(t*.28)*1.2;$('header').style.opacity=1-ramp(t,9.5,11.1);$('footer').style.opacity=1-ramp(t,11.3,12.3);
// 自动触发的图标按压与扩散只属于画面演出，不向系统发送鼠标事件。
const press=ramp(t,.9,1.01)*(1-ramp(t,1.07,1.22)),pulse=ramp(t,1.02,2.45),introFade=ramp(t,1.6,2.5),pointerTravel=ramp(t,.24,.86);
$('#launch-intro').style.opacity=1-introFade;$('#emblem-core').style.transform='scale('+(1-.07*press+.12*pulse)+')';$('#launch-emblem').style.transform='translate(-50%,-50%) scale('+(1+introFade*.24)+')';$('#activation-pulse').style.transform='translate(-50%,-50%) scale('+(1+9*pulse)+')';$('#activation-pulse').style.opacity=(t<1.02?0:1-pulse)*.75;$('#auto-pointer').style.transform='translate('+(104*(1-pointerTravel)+12)+'px,'+(82*(1-pointerTravel)+14)+'px) scale('+(1-.16*press)+')';$('#auto-pointer').style.opacity=ramp(t,.12,.3)*(1-ramp(t,1.2,1.6));$('#connection-state').textContent=t<1.02?'CONNECTING…':'CONNECTION ESTABLISHED';
$('#caption').textContent=t<3?'CONNECTING YOUR WORKSPACE':t<7?'A WORLD OF POSSIBILITIES':t<11?'ENTERING YOUR WORKSPACE':'YOUR WORKSPACE IS READY';$('#phase').textContent=t<3?'01 / CONNECT':t<7?'02 / ORBIT':t<11?'03 / APPROACH':'04 / ENTER CODEX';
renderer.render(scene,camera);cssRenderer.render(cssScene,camera);
if(t>=11.1){$('#css-world').style.opacity=0;overlay.style.opacity=1;const u=ramp(t,11.7,13.5),box=[.123*(1-u),.094*(1-u),.736+.264*u,.725+.275*u];['left','top','width','height'].forEach((n,i)=>overlay.style[n]=box[i]*100+'%');overlay.style.borderRadius=10*(1-exit)+'px';const inner=overlay.querySelector('.workspace'),scale=box[2]*1280/942;inner.style.transform='scale('+scale+')';inner.style.height=box[3]*720/scale+'px';inner.querySelector('.body').style.height='calc(100% - 38px)'}else{$('#css-world').style.opacity=ramp(t,3,4.3);overlay.style.opacity=0}
}
function tick(ms){if(frozen)return;if(!start)start=ms;const t=(ms-start)/1000;render(t);[1.2,5.2,9.6].forEach((at,i)=>{if(t>=at&&!sent[i]){sent[i]=true;post('voice-start',{index:[1,4,5][i]});post('voice-end',{index:[1,4,5][i],completed:true})}});if(t>=14.4&&!complete){complete=true;post('complete',{skipped:false,statistics:{renderer:'WebGL 三维环绕 / 无形变平面角色'}});return}requestAnimationFrame(tick)}
window.__CODEX_CAPTURE__={seek:(index,seconds)=>{
  frozen=true;render(seconds);
  const box=heroImage.getBoundingClientRect(),style=getComputedStyle(heroImage),parentStyle=getComputedStyle(heroFrame);
  const observedAspect=box.width/box.height;
  // 同时检查实际浏览器布局；CSS 子像素取整的容差低于千分之一。
  if(Math.abs(observedAspect/heroAspect-1)>.0002||style.transform!=='none'||parentStyle.transform!=='none'||style.objectFit!=='contain'||box.left<-.03||box.top<-.03||box.right>innerWidth+.03||box.bottom>innerHeight+.03)throw Error('原画实际布局发生非等比变换或越界');
  return{renderer:'WebGL 三维环绕 / 无形变平面角色',character:currentCharacterFrame,sourceAspect:heroAspect,observedAspect,camera:camera.position.toArray()};
},stop:()=>{frozen=true}};
render(0);post('ready');if(!host.capture)requestAnimationFrame(tick);
}catch(error){post('failure',{message:String(error)})}

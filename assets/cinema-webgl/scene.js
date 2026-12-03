/* 真三维场景与透视相机；角色为封闭深度浮雕网格，不将透明立绘作为平面广告牌旋转。 */
import * as THREE from '../vendor/three/three.module.js';
import {CSS3DObject,CSS3DRenderer} from '../vendor/three/CSS3DRenderer.js';
import {bodyVolume,legJoints} from './character-volume.js';
const $=s=>document.querySelector(s),host=window.__CODEX_HOST_CONFIG__||{};
const clamp=x=>Math.max(0,Math.min(1,x)),ease=x=>{x=clamp(x);return x*x*x*(x*(x*6-15)+10)},ramp=(t,a,b)=>ease((t-a)/(b-a));
function post(event,data={}){if(window.chrome?.webview)window.chrome.webview.postMessage({event,...data})}
window.addEventListener('error',e=>post('failure',{message:e.message}));window.addEventListener('unhandledrejection',e=>post('failure',{message:String(e.reason)}));
try{
const renderer=new THREE.WebGLRenderer({canvas:$('#world'),antialias:true,alpha:false,preserveDrawingBuffer:true,powerPreference:'high-performance'});
renderer.setClearColor(0xf7f3fb);renderer.outputColorSpace=THREE.SRGBColorSpace;renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=1.12;renderer.shadowMap.enabled=true;renderer.shadowMap.type=THREE.PCFSoftShadowMap;
renderer.debug.onShaderError=(gl,program,vertex,fragment)=>{throw new Error('三维着色器编译失败：'+gl.getShaderInfoLog(vertex)+' / '+gl.getShaderInfoLog(fragment))};
const scene=new THREE.Scene();scene.background=new THREE.Color(0xf7f3fb);scene.fog=new THREE.FogExp2(0xf7f3fb,.026);
// 自建环境光贴图用于材质反射，不把角色灰度深度图当作颜色图。
const skyCanvas=document.createElement('canvas');skyCanvas.width=2048;skyCanvas.height=1024;const skyContext=skyCanvas.getContext('2d'),skyGradient=skyContext.createLinearGradient(0,0,0,1024);skyGradient.addColorStop(0,'#fdfbff');skyGradient.addColorStop(.53,'#f6f0ff');skyGradient.addColorStop(1,'#d8c9ed');skyContext.fillStyle=skyGradient;skyContext.fillRect(0,0,2048,1024);for(let i=0;i<8;i++){const g=skyContext.createLinearGradient(i*256,0,i*256+100,0);g.addColorStop(0,'rgba(255,255,255,0)');g.addColorStop(.5,'rgba(255,255,255,.8)');g.addColorStop(1,'rgba(255,255,255,0)');skyContext.fillStyle=g;skyContext.fillRect(i*256,0,100,1024)}const skyTexture=new THREE.CanvasTexture(skyCanvas);skyTexture.mapping=THREE.EquirectangularReflectionMapping;skyTexture.colorSpace=THREE.SRGBColorSpace;const pmrem=new THREE.PMREMGenerator(renderer);scene.environment=pmrem.fromEquirectangular(skyTexture).texture;scene.background=skyTexture;
const camera=new THREE.PerspectiveCamera(36,16/9,.05,100),cssScene=new THREE.Scene(),cssRenderer=new CSS3DRenderer();$('#css-world').appendChild(cssRenderer.domElement);
scene.add(new THREE.HemisphereLight(0xffffff,0xc4b2dc,2.1));
const key=new THREE.DirectionalLight(0xfffbff,2.7);key.position.set(-3,7,6);key.castShadow=true;key.shadow.mapSize.set(2048,2048);key.shadow.camera.left=-6;key.shadow.camera.right=6;key.shadow.camera.top=6;key.shadow.camera.bottom=-6;key.shadow.normalBias=.018;key.shadow.bias=-.0001;scene.add(key);
const rim=new THREE.DirectionalLight(0xc0a5ff,2.1);rim.position.set(4,5,-5);scene.add(rim);const fill=new THREE.DirectionalLight(0xffffff,1.5);fill.position.set(5,3,5);scene.add(fill);
const pearl=new THREE.MeshStandardMaterial({color:0xf9f6fd,roughness:.26,metalness:.18}),silver=new THREE.MeshStandardMaterial({color:0xd7c6ec,roughness:.22,metalness:.58}),glow=new THREE.MeshBasicMaterial({color:0xc4a6ec,transparent:true,opacity:.52});
function mesh(geometry,material,x=0,y=0,z=0){const m=new THREE.Mesh(geometry,material);m.position.set(x,y,z);scene.add(m);return m}
const floor=mesh(new THREE.CircleGeometry(100,160),pearl);floor.rotation.x=-Math.PI/2;floor.receiveShadow=true;
const plinth=mesh(new THREE.CylinderGeometry(2.05,2.22,.16,128),pearl,0,.08);plinth.receiveShadow=true;plinth.castShadow=true;
const rings=[];
for(let i=0;i<8;i++){const r=mesh(new THREE.TorusGeometry(2.15+i*.54,i%3===0?.016:.006,8,256),i%3===0?silver:glow,0,.025+i*.002);r.rotation.x=Math.PI/2;rings.push(r)}
for(let i=0;i<12;i++){const a=i*Math.PI/6,r=10.5;const pillar=mesh(new THREE.CylinderGeometry(.028,.055,6.6,12),silver,Math.cos(a)*r,3.3,Math.sin(a)*r);pillar.castShadow=true;
const arch=mesh(new THREE.TorusGeometry(8.7,.026,8,160,Math.PI),silver);arch.rotation.y=a;arch.position.y=.03;}
const gimbals=[];
for(let i=0;i<4;i++){const group=new THREE.Group();group.position.y=1.8;const ring=new THREE.Mesh(new THREE.TorusGeometry(3.2+i*.27,.009+i*.002,8,320),silver);group.add(ring);for(let n=0;n<28;n++){const a=n*Math.PI/14,bead=new THREE.Mesh(new THREE.BoxGeometry(.018,.055,.025),n%7===0?glow:silver);bead.position.set(Math.cos(a)*(3.2+i*.27),Math.sin(a)*(3.2+i*.27),0);bead.rotation.z=a;group.add(bead)}scene.add(group);gimbals.push(group)}
const loader=new THREE.TextureLoader();
const [color,depth]=await Promise.all([loader.loadAsync('../dragon/dragon-subtle-knee-v3.png'),loader.loadAsync('../dragon/dragon-subtle-knee-depth-v3.png')]);color.colorSpace=THREE.SRGBColorSpace;color.anisotropy=Math.min(16,renderer.capabilities.getMaxAnisotropy());
function pixels(image,blur=0){const c=document.createElement('canvas');c.width=256;c.height=384;const x=c.getContext('2d',{willReadFrequently:true});if(blur)x.filter='blur('+blur+'px)';x.drawImage(image,0,0,256,384);return x.getImageData(0,0,256,384).data}
const rgba=pixels(color.image),height=pixels(depth.image,6),geometry=new THREE.PlaneGeometry(1.94,2.91,256,384),pos=geometry.attributes.position,uv=geometry.attributes.uv;
const frontZ=[],backZ=[];
// 悬浮姿态保留双脚自然垂落的高低差，不把脚掌和裙摆压平到地面。
for(let i=0;i<pos.count;i++){const u=uv.getX(i),v=uv.getY(i),x=Math.min(255,Math.floor(u*255)),y=Math.min(383,Math.floor((1-v)*383)),pixel=(y*256+x)*4,d=height[pixel]/255,volume=bodyVolume(pos.getX(i),pos.getY(i),d);pos.setZ(i,volume.front);frontZ.push(volume.front);backZ.push(volume.back)}
const original=Array.from(geometry.index.array),indices=[],edgeCounts=new Map();
function visible(i){const x=Math.min(255,Math.floor(uv.getX(i)*255)),y=Math.min(383,Math.floor((1-uv.getY(i))*383));return rgba[(y*256+x)*4+3]>110}
for(let n=0;n<original.length;n+=3){const tri=original.slice(n,n+3);if(!tri.every(visible))continue;indices.push(...tri);for(let j=0;j<3;j++){const a=tri[j],b=tri[(j+1)%3],k=Math.min(a,b)+':'+Math.max(a,b),old=edgeCounts.get(k);edgeCounts.set(k,old?{a,b,count:old.count+1}:{a,b,count:1})}}
geometry.setIndex(indices);geometry.computeVertexNormals();
const character=new THREE.Group();character.position.y=1.635;scene.add(character);
// 前后表面和侧壁共用同一个形变函数，避免翼部摆动时出现轮廓裂口。
const flowCode=`vec3 animatePosition(vec3 p){float side=smoothstep(.37,.80,abs(p.x));float wing=side*smoothstep(-.3,.1,p.y)*(1.-smoothstep(.8,1.,p.y));float cloth=1.-smoothstep(-.9,0.,p.y);float free=smoothstep(-1.24,-.98,p.y);p.z+=(sin(motionTime*1.4+p.x*4.)*.028*wing+sin(motionTime*1.15+p.y*3.)*.007*cloth)*free;p.x+=sin(motionTime*.95+p.y*3.)*.005*side*free;p.y+=sin(motionTime*1.25)*.006*smoothstep(-.7,.6,p.y);return p;}`;
// 颜色层使用彩色原画，只叠加温和的法线明暗。
const heroMaterial=new THREE.ShaderMaterial({uniforms:{portrait:{value:color},motionTime:{value:0}},vertexShader:'uniform float motionTime;'+flowCode+'varying vec2 portraitUv;varying vec3 portraitNormal;void main(){portraitUv=uv;portraitNormal=normalize(normalMatrix*normal);gl_Position=projectionMatrix*modelViewMatrix*vec4(animatePosition(position),1.);}',fragmentShader:'uniform sampler2D portrait;varying vec2 portraitUv;varying vec3 portraitNormal;void main(){vec4 paint=texture2D(portrait,portraitUv);if(paint.a<.25)discard;float light=.83+.17*max(dot(normalize(portraitNormal),normalize(vec3(-.3,.5,1.))),0.);gl_FragColor=vec4(paint.rgb*light,paint.a);\n#include <colorspace_fragment>\n}',toneMapped:false});
const animatedShaders=[];
function animateMaterial(material){material.onBeforeCompile=shader=>{shader.uniforms.motionTime={value:0};shader.vertexShader='uniform float motionTime;\n'+flowCode+'\n'+shader.vertexShader;shader.vertexShader=shader.vertexShader.replace('#include <begin_vertex>','vec3 transformed=animatePosition(position);');animatedShaders.push(shader)}}
const hero=new THREE.Mesh(geometry,heroMaterial);hero.castShadow=true;hero.customDepthMaterial=new THREE.MeshDepthMaterial({map:color,alphaTest:.25,depthPacking:THREE.RGBADepthPacking});character.add(hero);
const backGeo=geometry.clone(),bp=backGeo.attributes.position;for(let i=0;i<bp.count;i++)bp.setZ(i,backZ[i]);backGeo.setIndex(indices.flatMap((v,i)=>i%3===0?[indices[i+2],indices[i+1],indices[i]]:[]));backGeo.computeVertexNormals();const back=new THREE.Mesh(backGeo,new THREE.MeshStandardMaterial({color:0xe0d5ef,roughness:.75,side:THREE.FrontSide}));back.castShadow=true;character.add(back);
const wallVerts=[];for(const {a,b,count} of edgeCounts.values()){if(count!==1)continue;const p=[new THREE.Vector3().fromBufferAttribute(pos,a),new THREE.Vector3().fromBufferAttribute(pos,b),new THREE.Vector3().fromBufferAttribute(bp,a),new THREE.Vector3().fromBufferAttribute(bp,b)];[0,2,1,1,2,3].forEach(i=>wallVerts.push(p[i].x,p[i].y,p[i].z))}
const walls=new THREE.BufferGeometry();walls.setAttribute('position',new THREE.Float32BufferAttribute(wallVerts,3));walls.computeVertexNormals();character.add(new THREE.Mesh(walls,new THREE.MeshStandardMaterial({color:0xe5d8f4,roughness:.82,side:THREE.DoubleSide})));
animateMaterial(hero.customDepthMaterial);animateMaterial(back.material);animateMaterial(character.children[2].material);
function panelTexture(i){const c=document.createElement('canvas');c.width=768;c.height=460;const x=c.getContext('2d');x.fillStyle='rgba(253,251,255,.88)';x.fillRect(0,0,768,460);x.strokeStyle='#c4b1dc';x.lineWidth=2;x.strokeRect(2,2,764,456);x.fillStyle='#9d86b6';x.font='18px Consolas';x.fillText(['IDEATION','CONTEXT','CREATION','REVIEW','WORKSPACE','CONNECTION'][i],42,52);x.font='34px Segoe UI';x.fillStyle='#5e4a73';x.fillText(['Imagine the next.','Every detail connected.','Make it real.','A clearer perspective.','A world of possibilities.','Build together.'][i],42,113);x.strokeStyle='#bea3dd';x.lineWidth=3;x.beginPath();for(let n=0;n<=120;n++){const px=42+n*5.5,py=260+Math.sin(n*.07+i)*35+Math.cos(n*.14)*18;if(n===0)x.moveTo(px,py);else x.lineTo(px,py)}x.stroke();x.strokeStyle='#e7deef';x.lineWidth=1;for(let j=0;j<4;j++){x.beginPath();x.moveTo(42,210+j*48);x.lineTo(720,210+j*48);x.stroke()}x.fillStyle='#b19ac7';for(let n=0;n<26;n++)x.fillRect(42+n*25,400-((n*19+i*11)%70),7,((n*19+i*11)%70)+1);const tx=new THREE.CanvasTexture(c);tx.colorSpace=THREE.SRGBColorSpace;tx.anisotropy=8;return tx}
const panels=[];for(let i=0;i<6;i++){const a=(i/6)*Math.PI*2+.1,p=mesh(new THREE.PlaneGeometry(1.25,.75),new THREE.MeshBasicMaterial({map:panelTexture(i),transparent:true,opacity:.65,side:THREE.DoubleSide,depthWrite:false,toneMapped:false}));p.userData={a};panels.push(p)}
const screenElement=document.createElement('div');screenElement.className='screen-frame';screenElement.innerHTML=$('#screen-template').innerHTML;const cssScreen=new CSS3DObject(screenElement);cssScreen.scale.setScalar(4/942);cssScreen.position.set(2.8,1.9,-2.5);cssScene.add(cssScreen);
const overlay=$('#screen-overlay');overlay.innerHTML=$('#screen-template').innerHTML;
const starsGeometry=new THREE.BufferGeometry(),starPositions=[];for(let i=0;i<500;i++){const a=i*2.399963,r=2+(i*.731%1)*11;starPositions.push(Math.cos(a)*r,.4+(i*.173%1)*6,Math.sin(a)*r)}starsGeometry.setAttribute('position',new THREE.Float32BufferAttribute(starPositions,3));const stars=new THREE.Points(starsGeometry,new THREE.PointsMaterial({color:0xbda4df,size:.018,transparent:true,opacity:.55,sizeAttenuation:true}));scene.add(stars);
function resize(){const w=window.innerWidth,h=window.innerHeight;renderer.setPixelRatio(Math.min(3,window.devicePixelRatio||1));renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();cssRenderer.setSize(w,h)}resize();window.addEventListener('resize',resize);
const endDistance=(522*(4/942))/(2*Math.tan(THREE.MathUtils.degToRad(18))*.725),viewHeight=2*endDistance*Math.tan(THREE.MathUtils.degToRad(18)),viewWidth=viewHeight*16/9;
const endCamera=new THREE.Vector3(2.8+.009*viewWidth,1.9-.0435*viewHeight,-2.5+endDistance),endLook=new THREE.Vector3(endCamera.x,endCamera.y,-2.5);
const orbitEnd=new THREE.Vector3(Math.sin(.75)*6.7,2.65,Math.cos(.75)*6.7),flight=new THREE.CatmullRomCurve3([orbitEnd,new THREE.Vector3(5.1,2.7,3.4),new THREE.Vector3(4.45,2.15,2.55),endCamera]);
let frozen=false,start=0,complete=false;const sent={};
function render(t){resize();const awaken=ramp(t,1.25,2.7),yaw=-.58+1.33*ramp(t,0,7),radius=9-2.3*ramp(t,0,3),approach=ramp(t,7,11.1),exit=ramp(t,11.7,13.5);
if(t<=7){camera.position.set(Math.sin(yaw)*radius,2.35+.3*ramp(t,0,7),Math.cos(yaw)*radius);camera.lookAt(0,1.6,0)}else{camera.position.copy(flight.getPoint(approach));camera.lookAt(new THREE.Vector3(0,1.6,0).lerp(endLook,approach))}
// 整体缓慢浮沉，裙摆最低处也高于地台；局部呼吸不拉伸脚踝。
character.scale.set(1,1,1);character.rotation.y=Math.atan2(camera.position.x,camera.position.z)*.82;character.rotation.z=Math.sin(t*.65)*.006;character.position.y=1.86+.04*Math.sin(t*1.05)-3.2*(1-awaken);heroMaterial.uniforms.motionTime.value=t;
for(const shader of animatedShaders)shader.uniforms.motionTime.value=t;
gimbals.forEach((g,i)=>{g.rotation.set(.35+i*.55,t*(i%2?-.045:.05)+i*.65,.3+i*.4)});
panels.forEach((p,i)=>{const a=p.userData.a+t*.055;p.position.set(Math.sin(a)*3.8,1.85+Math.sin(a*2+i)*.65+Math.sin(t*.8+i)*.035,Math.cos(a)*3.8);p.quaternion.copy(camera.quaternion);camera.updateMatrixWorld();const projected=p.position.clone().project(camera),avoid=ramp(Math.abs(projected.x),.17,.5);p.material.opacity=.65*ramp(t,1.7+i*.12,3.1+i*.12)*(1-ramp(t,9,11))*(.035+.965*avoid)});stars.rotation.y=t*.012;
key.position.x=-3+Math.sin(t*.28)*1.2;$('header').style.opacity=1-ramp(t,9.5,11.1);$('footer').style.opacity=1-ramp(t,11.3,12.3);
// 自动触发的图标按压与扩散只属于画面演出，不向系统发送鼠标事件。
const press=ramp(t,.9,1.01)*(1-ramp(t,1.07,1.22)),pulse=ramp(t,1.02,2.45),introFade=ramp(t,1.6,2.5),pointerTravel=ramp(t,.24,.86);
$('#launch-intro').style.opacity=1-introFade;$('#emblem-core').style.transform='scale('+(1-.07*press+.12*pulse)+')';$('#launch-emblem').style.transform='translate(-50%,-50%) scale('+(1+introFade*.24)+')';$('#activation-pulse').style.transform='translate(-50%,-50%) scale('+(1+9*pulse)+')';$('#activation-pulse').style.opacity=(t<1.02?0:1-pulse)*.75;$('#auto-pointer').style.transform='translate('+(104*(1-pointerTravel)+12)+'px,'+(82*(1-pointerTravel)+14)+'px) scale('+(1-.16*press)+')';$('#auto-pointer').style.opacity=ramp(t,.12,.3)*(1-ramp(t,1.2,1.6));$('#connection-state').textContent=t<1.02?'CONNECTING…':'CONNECTION ESTABLISHED';
$('#caption').textContent=t<3?'CONNECTING YOUR WORKSPACE':t<7?'A WORLD OF POSSIBILITIES':t<11?'ENTERING YOUR WORKSPACE':'YOUR WORKSPACE IS READY';$('#phase').textContent=t<3?'01 / CONNECT':t<7?'02 / ORBIT':t<11?'03 / APPROACH':'04 / ENTER CODEX';
renderer.render(scene,camera);cssRenderer.render(cssScene,camera);
if(t>=11.1){$('#css-world').style.opacity=0;overlay.style.opacity=1;const u=ramp(t,11.7,13.5),box=[.123*(1-u),.094*(1-u),.736+.264*u,.725+.275*u];['left','top','width','height'].forEach((n,i)=>overlay.style[n]=box[i]*100+'%');overlay.style.borderRadius=10*(1-exit)+'px';const inner=overlay.querySelector('.workspace'),scale=box[2]*1280/942;inner.style.transform='scale('+scale+')';inner.style.height=box[3]*720/scale+'px';inner.querySelector('.body').style.height='calc(100% - 38px)'}else{$('#css-world').style.opacity=ramp(t,3,4.3);overlay.style.opacity=0}
}
function tick(ms){if(frozen)return;if(!start)start=ms;const t=(ms-start)/1000;render(t);[1.2,5.2,9.6].forEach((at,i)=>{if(t>=at&&!sent[i]){sent[i]=true;post('voice-start',{index:[1,4,5][i]});post('voice-end',{index:[1,4,5][i],completed:true})}});if(t>=14.4&&!complete){complete=true;post('complete',{skipped:false,statistics:{renderer:'WebGL 三维环绕 / 深度浮雕角色'}});return}requestAnimationFrame(tick)}
window.__CODEX_CAPTURE__={seek:(index,seconds)=>{frozen=true;render(seconds);return{renderer:'WebGL 三维环绕 / 分区体积角色',vertices:pos.count,camera:camera.position.toArray(),legJoints}},stop:()=>{frozen=true}};
render(0);post('ready');if(!host.capture)requestAnimationFrame(tick);
}catch(error){post('failure',{message:String(error)})}

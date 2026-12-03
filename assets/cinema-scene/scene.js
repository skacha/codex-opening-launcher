/* 原创白紫空间时间线：统一时钟驱动角色、镜头、粒子和屏幕，支持确定性截图。 */
(function(){'use strict';
var $=function(s){return document.querySelector(s)},host=window.__CODEX_HOST_CONFIG__||{},canvas=$('#particles'),ctx=canvas.getContext('2d'),start=0,frozen=false,complete=false,sent={};
var clamp=function(x){return Math.max(0,Math.min(1,x))},smooth=function(x){x=clamp(x);return x*x*(3-2*x)},ramp=function(t,a,b){return smooth((t-a)/(b-a))};
function post(event,data){if(window.chrome&&window.chrome.webview)window.chrome.webview.postMessage(Object.assign({event:event},data||{}))}
function render(t){
 var reveal=ramp(t,.8,2.2),arrival=ramp(t,1.2,4),orbit=ramp(t,3.4,7.8),retreat=ramp(t,8.2,10.5),screen=ramp(t,8.6,11),zoom=ramp(t,11.3,13.5);
 $('#intro').style.opacity=1-reveal;$('.environment').style.transform='scale('+(1.05+.025*Math.sin(t*.24))+') translateX('+(Math.sin(t*.22)*.6)+'%)';
 $('#world').style.transform='rotateY('+(-8+12*orbit)+'deg) scale('+(1+.035*Math.sin(t*.3))+')';$('#world').style.opacity=1-ramp(t,10.4,12.3);
 $('#character').style.transform='translateX(-50%) translateY('+((1-arrival)*65+Math.sin(t*1.3)*5)+'px) rotateY('+(-8+16*Math.sin(t*.32))+'deg) rotateZ('+(Math.sin(t*.6)*.7)+'deg) scale('+(arrival*.12+.88-retreat*.28)+')';
 $('#character').style.opacity=arrival*(1-retreat);$('.scan').style.top=(20+((t*.24)%1)*70)+'%';$('.scan').style.opacity=(1-ramp(t,4.2,5))*.5*arrival;
 ['.left','.right'].forEach(function(sel,i){var direction=i?1:-1;$(sel).style.opacity=ramp(t,3,4.5)*(1-screen);$(sel).style.transform='translateY('+(Math.sin(t*.8+i)*12)+'px) translateX('+(direction*(1-arrival)*130)+'px) rotateY('+(-direction*(16+orbit*8))+'deg) rotateZ('+(direction*(1.5+Math.sin(t*.4)))+'deg)'});
 document.querySelectorAll('.signal i').forEach(function(n,i){n.style.transform='scaleY('+(1+Math.sin(t*3+i)*.7)+')'});
 var portal=$('#portal');portal.style.opacity=screen;portal.style.transform='rotateY('+((1-screen)*-25)+'deg) rotateZ('+((1-screen)*-5)+'deg)';
 // 结束段坐标与原生 DWM 窗口关键帧完全一致，交接画面不会跳到另一块屏幕。
 var times=[12.65,13,13.5,13.65],boxes=[[.123,.094,.736,.725],[.074,.061,.845,.825],[0,0,1,1],[0,0,1,1]],k=0;while(k<2&&t>times[k+1])k++;var u=clamp((t-times[k])/(times[k+1]-times[k]));
 var box=boxes[k].map(function(v,i){return v+(boxes[k+1][i]-v)*u});['left','top','width','height'].forEach(function(name,i){portal.style[name]=(box[i]*100)+'%'});portal.style.borderRadius=(12*(1-zoom))+'px';
 $('header').style.opacity=1-zoom;$('footer').style.opacity=1-zoom;
 $('#caption').textContent=t<3?'AWAKENING THE CONNECTION':t<7?'SYNCHRONIZING YOUR WORKSPACE':t<10?'IDEAS INTO WORKING CODE':'YOUR WORKSPACE IS READY';$('#phase').textContent=t<3?'01 / AWAKEN':t<7?'02 / CONNECT':t<10?'03 / MATERIALIZE':'04 / ENTER CODEX';
 var w=1280,h=720;canvas.width=w;canvas.height=h;ctx.clearRect(0,0,w,h);for(var i=0;i<100;i++){var z=((i*.618+t*.035)%1),angle=i*2.399+t*.03,x=w/2+Math.cos(angle)*(40+z*700),y=h*.48+Math.sin(angle)*(20+z*360);ctx.fillStyle='rgba(163,138,201,'+((1-z)*.45)+')';ctx.beginPath();ctx.arc(x,y,.5+z*1.7,0,Math.PI*2);ctx.fill()}
}
function tick(ms){if(frozen)return;if(!start)start=ms;var t=(ms-start)/1000;render(t);[1.2,5.2,9.6].forEach(function(at,i){if(t>=at&&!sent[i]){sent[i]=true;post('voice-start',{index:[1,4,5][i]});post('voice-end',{index:[1,4,5][i],completed:true})}});if(t>=14.4&&!complete){complete=true;post('complete',{skipped:false,statistics:{renderer:'原创空间动效 / WebView2'}});return}requestAnimationFrame(tick)}
window.__CODEX_CAPTURE__={seek:function(index,seconds){frozen=true;render(seconds);return{renderer:'原创空间动效 / WebView2'}},stop:function(){frozen=true}};
window.addEventListener('error',function(e){post('failure',{message:e.message})});
Promise.all(Array.from(document.images).map(function(img){return img.decode()})).then(function(){render(0);post('ready');if(!host.capture)requestAnimationFrame(tick)}).catch(function(){post('failure',{message:'原创素材加载失败'})});
})();

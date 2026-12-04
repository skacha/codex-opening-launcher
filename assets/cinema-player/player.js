// 视频帧回调与解码器质量计数分别记录，避免把计时器次数当成实际视频帧率。
(()=>{const v=document.querySelector('#film');let count=0,first=0,last=0,longGaps=0,maxGap=0,presented=false;const intervals=[];
function metrics(){const q=v.getVideoPlaybackQuality();const ordered=intervals.slice().sort((a,b)=>a-b);return{presentedCallbacks:count,callbackFps:count>1?(count-1)*1000/(last-first):0,totalVideoFrames:q.totalVideoFrames,droppedVideoFrames:q.droppedVideoFrames,p95FrameMs:ordered[Math.floor(ordered.length*.95)]||0,maxFrameMs:maxGap,gapsOver50ms:longGaps};}
function post(event,more={}){window.chrome.webview.postMessage({event,time:v.currentTime,running:!v.paused&&!v.ended,metrics:metrics(),...more});}
function frame(now,info){if(!presented){presented=true;post('presented');}if(info.mediaTime>.5&&info.mediaTime<11){if(!first)first=now;if(last){const gap=now-last;intervals.push(gap);maxGap=Math.max(maxGap,gap);if(gap>50)longGaps++;}last=now;count++;}if(count%6===0||v.currentTime>11)post('frame');v.requestVideoFrameCallback(frame);}
v.requestVideoFrameCallback(frame);v.addEventListener('loadeddata',()=>post('ready',{width:v.videoWidth,height:v.videoHeight,duration:v.duration}));
for(const name of ['playing','pause','waiting','seeked'])v.addEventListener(name,()=>post('state'));v.addEventListener('ended',()=>post('ended'));v.addEventListener('error',()=>post('failure',{message:'成品视频解码失败 '+(v.error?.code||'')}));
window.chrome.webview.addEventListener('message',async e=>{try{const m=e.data;if(m.command==='play')await v.play();else if(m.command==='pause')v.pause();else if(m.command==='volume'){v.volume=m.value;v.muted=m.value===0;}else if(m.command==='seek')v.currentTime=m.value;}catch(error){post('failure',{message:String(error)})}});
})();

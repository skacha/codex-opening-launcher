import assert from 'node:assert/strict';
import {characterFrame,assertCharacterFrame} from './character-frame.js';
// 跨完整时间轴和不同画幅，检查原画宽高比、等比缩放、边界及位置连续性。
let samples=0,maxAspectError=0,maxStep=0;
for(const [w,h] of [[3840,2160],[2560,1409],[1920,1040],[1280,720],[1200,1200],[720,1280],[5120,1440]]){
  let previous;
  for(let i=0;i<=14400;i++){
    const frame=characterFrame(i/1000,w,h,1024/1536);
    maxAspectError=Math.max(maxAspectError,assertCharacterFrame(frame,w,h,1024/1536));
    assert(Math.abs(frame.width/(1024/1536)-frame.height)<1e-9);
    assert(frame.opacity>=0&&frame.opacity<=1);
    if(previous){const step=Math.max(Math.abs(frame.left-previous.left),Math.abs(frame.top-previous.top),Math.abs(frame.width-previous.width),Math.abs(frame.height-previous.height));maxStep=Math.max(maxStep,step);assert(step<2,'人物位移或缩放出现跳变');}
    previous=frame;samples++;
  }
}
assert.throws(()=>characterFrame(0,0,720,2/3));
console.log(JSON.stringify({samples,maxAspectError,maxPixelsPerMillisecond:maxStep,结果:'完整时间轴原画比例、边界与连续性检查通过'}));

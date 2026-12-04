"""原配乐保持单位增益，只在人声自身不足以留出峰值余量时降低人声。"""
import sys,wave,json
from pathlib import Path
from collections import deque
import numpy as np

def read(path):
    with wave.open(str(path),'rb') as f:
        if (f.getnchannels(),f.getsampwidth(),f.getframerate()) != (2,2,48000):
            raise ValueError('混音输入必须为 48 kHz 双声道 16 位 PCM')
        return np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).astype(np.float64)/32768

def main(folder):
    original=read(folder/'original-unity.wav');voice=read(folder/'narration-only.wav')
    if original.shape!=voice.shape:raise ValueError('原声和人声的样本数不一致')
    maximum=.7;ceiling=.92
    if np.max(np.abs(original))>ceiling:raise ValueError('原声自身超过预留峰值；停止处理而不自动降低原声')
    # 按人声正负方向计算可用余量，不缩放原声样本。
    allowed=np.full_like(voice,maximum)
    np.divide(ceiling-original,voice,out=allowed,where=voice>1e-10)
    np.divide(-ceiling-original,voice,out=allowed,where=voice < -1e-10)
    allowed=np.clip(allowed.min(axis=1),0,maximum)
    # 提前 10 ms 降低人声，平滑释放；原声始终直接参与相加。
    lookahead=480;queue=deque();forward=np.empty(len(allowed))
    for i in range(len(allowed)-1,-1,-1):
        while queue and queue[0]>i+lookahead:queue.popleft()
        while queue and allowed[queue[-1]]>=allowed[i]:queue.pop()
        queue.append(i);forward[i]=allowed[queue[0]]
    gain=np.empty(len(allowed));previous=maximum;release=np.exp(-1/(.08*48000));attack=np.exp(-1/(.002*48000))
    for i,target in enumerate(forward):
        coefficient=attack if target<previous else release
        previous=coefficient*previous+(1-coefficient)*target
        previous=min(previous,allowed[i]);gain[i]=previous
    mixed=original+voice*gain[:,None]
    samples=np.rint(mixed*32768).astype('<i2')
    with wave.open(str(folder/'soundtrack.wav'),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(48000);f.writeframes(samples.tobytes())
    quiet=np.max(np.abs(voice),axis=1)<1e-10
    error=float(np.max(np.abs(samples[quiet].astype(np.float64)/32768-original[quiet]))) if quiet.any() else 0
    report={'originalGain':1.0,'maximumVoiceGain':maximum,'peak':float(np.max(np.abs(mixed))),
            'musicOnlySamples':int(quiet.sum()),'musicOnlyMaximumError':error,'frames':len(mixed)}
    if error>1/32768 or np.max(np.abs(mixed))>ceiling+1e-9:raise ValueError('原声保持或峰值检查失败')
    (folder/'unity-mix-report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('原配乐单位增益混音完成，人声单独控制峰值',flush=True)

if __name__=='__main__':main(Path(sys.argv[1]))

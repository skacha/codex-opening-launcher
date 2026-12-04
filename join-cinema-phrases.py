"""仅在两段完整合成语音之间留停顿，不在单词波形中切开或插入静音。"""
import json
import sys
import wave
from pathlib import Path
import numpy as np

def read_segment(path):
    with wave.open(str(path),'rb') as f:
        rate=f.getframerate()
        if f.getnchannels()!=2 or f.getsampwidth()!=2:
            raise ValueError('分句必须是双声道 16 位 PCM')
        samples=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2').reshape(-1,2).copy()
    # 仅去除系统合成器首尾静音；完整保留两个短句内部的发音与连读。
    active=np.flatnonzero(np.max(np.abs(samples.astype(np.int32)),axis=1)>66)
    if not len(active):raise ValueError('分句没有有效人声')
    pad=round(rate*.010)
    start=max(0,int(active[0])-pad);end=min(len(samples),int(active[-1])+1+pad)
    trimmed=samples[start:end].copy()
    head=(int(active[0])-start)/rate
    tail=(end-int(active[-1])-1)/rate
    # 淡化只在低于阈值的边缘留白内进行，避免触碰清晰发音。
    edge=min(round(rate*.005),pad)
    trimmed[:edge]=np.rint(trimmed[:edge]*np.linspace(0,1,edge)[:,None]).astype('<i2')
    trimmed[-edge:]=np.rint(trimmed[-edge:]*np.linspace(1,0,edge)[:,None]).astype('<i2')
    return rate,trimmed,head,tail

def main(folder):
    rate,first,head1,tail1=read_segment(folder/'final-part-0.wav')
    rate2,second,head2,tail2=read_segment(folder/'final-part-1.wav')
    if rate!=rate2:raise ValueError('两段语音采样率不一致')
    # 停顿按前句有效尾音到后句有效起音计算；扣除安全留白，避免双重停顿。
    pause=.4
    gap=round((pause-tail1-head2)*rate)
    if gap<0:raise ValueError('分句留白超过预设停顿')
    samples=np.concatenate((first,np.zeros((gap,2),dtype='<i2'),second))
    offset=(len(first)+gap)/rate+head2
    with wave.open(str(folder/'cue-2.wav'),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(rate);f.writeframes(samples.tobytes())
    report={'Seconds':len(samples)/rate,'AndOffset':offset,'PauseSeconds':pause,
            'PauseStartOffset':len(first)/rate-tail1,'Peak':float(np.max(np.abs(samples.astype(np.int32)))/32768),
            'FirstPhrase':'All systems are online.','SecondPhrase':'And at your service.',
            'FirstSegmentSeconds':len(first)/rate,'SecondSegmentSeconds':len(second)/rate,
            'InsertedZeroSamples':gap,'Rate':rate,'ContinuousSecondPhrase':True}
    (folder/'phrase-join-report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))

if __name__=='__main__':main(Path(sys.argv[1]))

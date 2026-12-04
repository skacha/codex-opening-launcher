"""倾斜界面单独校正透视和字形，补齐此前稳定段修复前的空档。"""
import sys,json
from pathlib import Path
sys.path.insert(0,r'F:\Codex\Tools\video-repair-python')
import cv2,numpy as np
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parent
WORK=ROOT/'artifacts/upstream-4k'
SOURCE=WORK/'startup-4k.mp4'
OUTPUT=WORK/'text-repaired-frames'
REGULAR=r'C:\Windows\Fonts\msyh.ttc'
BOLD=r'C:\Windows\Fonts\msyhbd.ttc'
MONO=r'C:\Windows\Fonts\consola.ttf'
# 坐标为倾斜段自身的展开平面，不能复用后面界面的屏幕坐标。
LABELS=[
((104,20,234,72),'Codex',32,True),((378,17,520,68),'启动动画',26,True),
((1690,30,1798,77),'审阅',23,False),((96,126,220,180),'新任务',26,False),
((44,231,118,280),'项目',23,False),((94,291,328,342),'white-dragon-boot',23,False),
((72,358,223,411),'启动动画',25,False),((72,425,245,480),'角色与场景',25,False),
((44,538,123,590),'最近',23,False),((72,598,251,653),'代码与界面',25,False),
((72,660,251,716),'镜头与动作',25,False),((102,984,242,1040),'工作区',26,False),
((424,816,748,878),'描述你想构建的内容',25,False),((478,896,562,951),'默认',22,False),
((418,1009,525,1062),'终端',23,False),((1658,1012,1872,1065),'本地 · 工作区就绪',22,False),
((1425,115,1535,172),'更改',28,True),((1425,210,1555,265),'boot.tsx',24,False),
((1822,207,1890,267),'+8',23,False),((1377,702,1600,763),'6 个组件已就绪',23,False)]
CODE=['export const Boot = () => {','  return (','    <Workspace','      ready={true}','    />','  );','};']

def layers():
    im=Image.new('RGBA',(3840,2160));d=ImageDraw.Draw(im);mask=np.zeros((2160,3840),np.uint8)
    for rect,text,size,bold in LABELS:
        if text in ('工作区','终端','本地 · 工作区就绪'):continue
        x0,y0,x1,y1=[v*2 for v in rect];font=ImageFont.truetype(BOLD if bold else REGULAR,size*2)
        b=d.textbbox((0,0),text,font=font);d.text((x0+8-b[0],(y0+y1-b[3]+b[1])/2-b[1]),text,font=font,fill='#3d414f' if not bold else '#202432')
        cv2.rectangle(mask,(x0,y0),(x1,y1),255,-1)
    cv2.rectangle(mask,(1376*2,279*2),(1880*2,595*2),255,-1)
    for i,line in enumerate(CODE):
        y=(292+i*40)*2
        d.text((1389*2,y),str(i+1),font=ImageFont.truetype(MONO,42),fill='#8b91a0')
        d.text((1435*2,y),line,font=ImageFont.truetype(MONO,44),fill='#344147')
    return np.array(im),mask

def main():
    cap=cv2.VideoCapture(str(SOURCE));cap.set(cv2.CAP_PROP_POS_FRAMES,222);ok,reference=cap.read()
    if not ok:raise RuntimeError('倾斜参考帧读取失败')
    rgba,regions=layers()
    q=cv2.getPerspectiveTransform(np.float32([[0,0],[1920,0],[1920,1080],[0,1080]]),np.float32([[420,-100],[3800,260],[3560,1985],[172,1830]]))
    to_full=q@np.diag([.5,.5,1.])
    anchors=np.zeros_like(regions);anchors[:,:700]=255;anchors[:,2750:]=255
    roi=cv2.resize(cv2.warpPerspective(anchors,to_full,(3840,2160)),(1920,1080))
    small=cv2.resize(reference,(1920,1080));sift=cv2.SIFT_create(nfeatures=5000,contrastThreshold=.012)
    kp,des=sift.detectAndCompute(cv2.cvtColor(small,cv2.COLOR_BGR2GRAY),roi)
    matcher=cv2.BFMatcher();audit=[]
    cap.set(cv2.CAP_PROP_POS_FRAMES,216)
    for index in range(216,230):
        ok,frame=cap.read()
        if not ok:raise RuntimeError('倾斜段提前结束')
        k,desc=sift.detectAndCompute(cv2.cvtColor(cv2.resize(frame,(1920,1080)),cv2.COLOR_BGR2GRAY),None)
        matches=[m for m,n in matcher.knnMatch(des,desc,k=2) if m.distance<.75*n.distance]
        src=np.float32([kp[m.queryIdx].pt for m in matches]);dst=np.float32([k[m.trainIdx].pt for m in matches])
        h,good=cv2.findHomography(src,dst,cv2.RANSAC,2.5)
        if h is None or int(good.sum())<18:raise RuntimeError('倾斜段跟踪不足：'+str(index)+'，内点 '+str(0 if good is None else int(good.sum())))
        errors=np.linalg.norm(cv2.perspectiveTransform(src.reshape(1,-1,2),h)[0]-dst,axis=1)
        median=float(np.median(errors[good.ravel()>0]));audit.append({'frame':index,'inliers':int(good.sum()),'medianErrorPixels1080':median})
        transform=np.diag([2.,2.,1.])@h@np.diag([.5,.5,1.])@to_full
        # 先在原片中去掉旧字，再投影高分辨率字体；人物不进入变换。
        region=cv2.warpPerspective(regions,transform,(3840,2160),flags=cv2.INTER_NEAREST)
        gray=cv2.cvtColor(frame,cv2.COLOR_BGR2GRAY);bg=cv2.GaussianBlur(gray,(0,0),9).astype(np.int16)
        ink=np.uint8(((gray<170)|((gray<212)&(gray.astype(np.int16)<bg-12)))&(region>0))*255
        ink=cv2.dilate(ink,np.ones((5,5),np.uint8));clean=cv2.inpaint(frame,ink,5,cv2.INPAINT_TELEA)
        text=cv2.warpPerspective(rgba,transform,(3840,2160),flags=cv2.INTER_CUBIC)
        a=text[:,:,3:4].astype(np.float32)/255
        result=np.uint8(np.clip(clean*(1-a)+text[:,:,:3][:,:,::-1]*a,0,255))
        cv2.imwrite(str(OUTPUT/f'{index+1:08d}.png'),result,[cv2.IMWRITE_PNG_COMPRESSION,2])
    cap.release();(WORK/'early-text-audit.json').write_text(json.dumps(audit,indent=2),encoding='utf8')
    print('倾斜段 14 帧文字重绘完成',flush=True)

if __name__=='__main__':main()

"""按源画面页脚自身锚点重绘工作区与终端，避免屏幕坐标文字漂移。"""
import sys,json,argparse
from pathlib import Path
sys.path.insert(0,r'F:\Codex\Tools\video-repair-python')
import cv2,numpy as np
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parent
WORK=ROOT/'artifacts/upstream-4k'
SOURCE=WORK/'startup-4k.mp4'
OUTPUT=WORK/'text-repaired-frames'
REF_RECTS=[(525,1620,850,1755),(1005,1660,1260,1765),(2870,1660,3270,1765)]
CENTERS=[(650,1688),(1120,1717),(3080,1717)]
REGIONS=[(515,1635,835,1745),(1010,1680,1240,1755),(2870,1680,3270,1755)]

def track():
    cap=cv2.VideoCapture(str(SOURCE));sift=cv2.SIFT_create(nfeatures=4000,contrastThreshold=.009)
    templates=[[] for _ in REF_RECTS]
    # 两个参考覆盖初始透视和正面展示，降低生成字形随运镜变化造成的匹配缺失。
    for n in (264,222):
        cap.set(1,n);ok,f=cap.read()
        if not ok:raise RuntimeError('页脚参考帧读取失败')
        for j,rect in enumerate(REF_RECTS):
            if n==264:
                x,y,r,b=rect;k,d=sift.detectAndCompute(cv2.cvtColor(f[y:b,x:r],cv2.COLOR_BGR2GRAY),None)
                points=np.float32([np.array(v.pt)+[x,y] for v in k])
            else:
                k,desc=sift.detectAndCompute(cv2.cvtColor(f[1400:2100],cv2.COLOR_BGR2GRAY),None)
                original,des=templates[j][0]
                matches=[m for m,other in cv2.BFMatcher().knnMatch(des,desc,k=2) if m.distance<.84*other.distance]
                src=np.float32([original[m.queryIdx] for m in matches]);dst=np.float32([np.array(k[m.trainIdx].pt)+[0,1400] for m in matches])
                mat,good=cv2.estimateAffinePartial2D(src,dst,method=cv2.RANSAC,ransacReprojThreshold=4)
                if mat is None or int(good.sum())<5:continue
                corners=cv2.transform(np.float32([[[rect[0],rect[1]],[rect[2],rect[3]]]]),mat)[0]
                x,y=np.int32(corners.min(axis=0)-15);r,b=np.int32(corners.max(axis=0)+15)
                x=max(0,x);y=max(0,y);r=min(3840,r);b=min(2160,b)
                k,d=sift.detectAndCompute(cv2.cvtColor(f[y:b,x:r],cv2.COLOR_BGR2GRAY),None)
                actual=np.float32([np.array(v.pt)+[x,y] for v in k])
                points=cv2.transform(actual[None,:,:],cv2.invertAffineTransform(mat))[0]
            templates[j].append((points,d))
    records=[]
    for n in range(216,303):
        cap.set(1,n);ok,f=cap.read()
        if not ok:raise RuntimeError('源画面提前结束')
        k,d=sift.detectAndCompute(cv2.cvtColor(f[1400:2100],cv2.COLOR_BGR2GRAY),None)
        entry={'frame':n,'blocks':[]}
        for j,references in enumerate(templates):
            a=[];b=[]
            for points,dr in references:
                matches=[m for m,other in cv2.BFMatcher().knnMatch(dr,d,k=2) if m.distance<.84*other.distance]
                for m in matches:
                    target=np.array(k[m.trainIdx].pt)+[0,1400]
                    if j==0 and not (220<target[0]<1000):continue
                    if j==1 and not (730<target[0]<1450):continue
                    if j==2 and not (2600<target[0]<3840):continue
                    a.append(points[m.queryIdx]);b.append(target)
            mat=None;count=0;error=None
            if len(a)>=4:
                mat,inliers=cv2.estimateAffinePartial2D(np.float32(a),np.float32(b),method=cv2.RANSAC,ransacReprojThreshold=4,maxIters=3000)
                if mat is not None:
                    count=int(inliers.sum());scale=float(np.hypot(mat[0,0],mat[1,0]));angle=float(np.arctan2(mat[1,0],mat[0,0]))
                    center=mat@np.array([*CENTERS[j],1])
                    if count<7 or not .8<scale<1.65 or abs(angle)>.35:mat=None
                    else:
                        errors=np.linalg.norm(np.float32(a)@mat[:,:2].T+mat[:,2]-b,axis=1)
                        error=float(np.median(errors[inliers.ravel()>0]))
            entry['blocks'].append({'samples':None if mat is None else [*center,scale,angle],'inliers':count,'medianError4K':error})
        records.append(entry)
    cap.release()
    for j in range(len(REGIONS)):
        valid=[i for i,r in enumerate(records) if r['blocks'][j]['samples'] is not None]
        if len(valid)<50:raise RuntimeError('页脚可靠锚点不足：'+str(j))
        samples=np.array([np.interp(np.arange(len(records)),valid,[records[i]['blocks'][j]['samples'][c] for i in valid]) for c in range(4)]).T
        for i,r in enumerate(records):
            # 对称三帧滤波不引入时间偏移；平移和字号来自同一组真实页脚特征。
            v=samples[i].copy()
            if 0<i<len(records)-1:v[:2]=np.mean(samples[i-1:i+2,:2],axis=0)
            v[2:]=np.median(samples[max(0,i-2):min(len(records),i+3),2:],axis=0)
            x,y,s,angle=v;c=np.cos(angle)*s;z=np.sin(angle)*s
            mat=np.array([[c,-z,0],[z,c,0]],dtype=float)
            mat[:,2]=[x,y]-mat[:,:2]@CENTERS[j]
            r['blocks'][j]['matrix']=mat.tolist()
    (WORK/'footer-tracking.json').write_text(json.dumps(records,indent=2),encoding='utf8')
    return records

def render(records,probe=False):
    layer=Image.new('RGBA',(3840,2160));d=ImageDraw.Draw(layer)
    font=r'C:\Windows\Fonts\msyh.ttc'
    def label(x,y,text,size,color,right=False):
        face=ImageFont.truetype(font,size);box=d.textbbox((0,0),text,font=face)
        # 使用实际字形边界居中，避免 lm 锚点的字体留白把文字压到图标下方。
        px=x-box[2] if right else x-box[0]
        d.text((px,y-(box[1]+box[3])/2),text,font=face,fill=color)
    d.ellipse((535,1663,585,1713),fill='#c2c9df')
    label(618,1688,'工作区',38,'#343641')
    d.rounded_rectangle((1028,1701,1063,1731),radius=5,outline='#777c8a',width=2)
    d.line((1036,1709,1042,1715,1036,1721),fill='#777c8a',width=2)
    d.line((1046,1722,1055,1722),fill='#777c8a',width=2)
    label(1088,1717,'终端',30,'#777c8a')
    label(3230,1717,'本地 · 工作区就绪',30,'#777c8a',right=True)
    rgba=np.array(layer)
    for r in records:
        n=r['frame']
        if probe and n not in (216,222,230,234,240,246,264,285,299):continue
        p=OUTPUT/f'{n+1:08d}.png';frame=cv2.imread(str(p))
        if frame is None:raise RuntimeError('缺少待修复页脚帧')
        for j,rect in enumerate(REGIONS):
            mat=np.vstack((np.array(r['blocks'][j]['matrix']),[0,0,1]))
            x,y,right,bottom=rect
            points=cv2.perspectiveTransform(np.float32([[[x,y],[right,y],[right,bottom],[x,bottom]]]),mat)[0]
            bx,by,bw,bh=cv2.boundingRect(points);l=max(0,bx-6);t=max(0,by-6);rr=min(3840,bx+bw+6);bb=min(2160,by+bh+6)
            patch=frame[t:bb,l:rr].copy();gray=cv2.cvtColor(patch,cv2.COLOR_BGR2GRAY)
            mask=np.zeros((bb-t,rr-l),np.uint8);cv2.fillConvexPoly(mask,np.int32(points-[l,t]),255)
            ink=np.uint8((gray<205)&(mask>0))*255;ink=cv2.dilate(ink,np.ones((5,5),np.uint8))
            if j==0:
                # 原头像是浅色圆面，不能仅以深色字形阈值清除，否则会留下双重轮廓。
                angles=np.linspace(0,2*np.pi,48,endpoint=False)
                circle=np.float32([np.stack((564+38*np.cos(angles),1682+38*np.sin(angles)),axis=1)])
                outline=cv2.perspectiveTransform(circle,mat)[0]-[l,t]
                cv2.fillConvexPoly(ink,np.int32(outline),255)
            clean=cv2.inpaint(patch,ink,5,cv2.INPAINT_TELEA)
            shift=np.array([[1,0,-l],[0,1,-t],[0,0,1]])@mat@np.array([[1,0,x],[0,1,y],[0,0,1]])
            text=cv2.warpPerspective(rgba[y:bottom,x:right],shift,(rr-l,bb-t),flags=cv2.INTER_CUBIC)
            a=text[:,:,3:4]/255
            frame[t:bb,l:rr]=np.uint8(np.clip(clean*(1-a)+text[:,:,:3][:,:,::-1]*a,0,255))
        cv2.imwrite(str(p),frame,[cv2.IMWRITE_PNG_COMPRESSION,2])
    print('工作区与终端已按原片页脚锚点跟随重绘。',flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--track-only',action='store_true');parser.add_argument('--reuse-tracking',action='store_true');parser.add_argument('--probe',action='store_true');args=parser.parse_args()
    records=json.loads((WORK/'footer-tracking.json').read_text()) if args.reuse_tracking else track()
    if not args.track_only:render(records,args.probe)

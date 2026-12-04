"""按界面平面跟踪重排成片文字；不对人物做生成或几何变形。"""
import sys
from pathlib import Path
sys.path.insert(0, r'F:\Codex\Tools\video-repair-python')
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import json
import argparse

ROOT = Path(__file__).resolve().parent
WORK = ROOT / 'artifacts/upstream-4k'
SOURCE = WORK / 'startup-4k.mp4'
W, H = 3840, 2160
REGULAR = r'C:\Windows\Fonts\msyh.ttc'
BOLD = r'C:\Windows\Fonts\msyhbd.ttc'
MONO = r'C:\Windows\Fonts\consola.ttf'
# 每项为原参考帧中的覆盖矩形、正确文字、字号、字重和颜色。
LABELS = [
    ((626,260,810,326),'Codex',46,True,'#181c29'),
    ((1013,245,1233,316),'启动动画',40,True,'#262735'),
    ((2940,240,3140,316),'审阅',31,False,'#666778'),
    ((610,403,790,468),'新任务',38,False,'#262735'),
    ((533,530,637,591),'项目',32,False,'#777985'),
    ((610,616,948,681),'white-dragon-boot',32,False,'#343641'),
    ((570,705,781,773),'启动动画',34,False,'#343641'),
    ((570,802,801,865),'角色与场景',34,False,'#343641'),
    ((532,956,638,1021),'最近',32,False,'#777985'),
    ((570,1047,812,1112),'代码与界面',34,False,'#343641'),
    ((570,1137,812,1207),'镜头与动作',34,False,'#343641'),
    ((610,1650,791,1725),'工作区',38,False,'#343641'),
    ((1700,518,2077,625),'开始构建',80,True,'#232432'),
    ((1700,636,2077,702),'让想法成为现实。',38,False,'#686a7a'),
    ((1105,1432,1512,1500),'描述你想构建的内容',35,False,'#787b8a'),
    ((1178,1544,1275,1600),'默认',29,False,'#787b8a'),
    ((1080,1684,1190,1750),'终端',30,False,'#787b8a'),
    ((2900,1683,3230,1751),'本地 · 工作区就绪',30,False,'#787b8a'),
    ((2575,374,2740,445),'更改',40,True,'#292c38'),
    ((2580,511,2750,576),'boot.tsx',34,False,'#353946'),
    ((3159,512,3230,570),'+8',30,False,'#57908f'),
    ((2510,1187,2815,1255),'6 个组件已就绪',31,False,'#787b8a'),
]
CODE_RECT = (2505,605,3130,1020)
CODE = ['export const Boot = () => {', '  return (', '    <Workspace', '      ready={true}', '    />', '  );', '};']

def make_layer():
    layer = Image.new('RGBA',(W,H))
    draw = ImageDraw.Draw(layer)
    mask = np.zeros((H,W),np.uint8)
    for rect,text,size,bold,color in LABELS:
        x0,y0,x1,y1=rect
        font=ImageFont.truetype(BOLD if bold else REGULAR,size)
        # 以实际字形边界居中，避免字体的升降部留白导致上下偏移。
        box=draw.textbbox((0,0),text,font=font)
        x=x0+(x1-x0-(box[2]-box[0]))/2-box[0] if text in ('开始构建','让想法成为现实。') else x0+8-box[0]
        y=y0+(y1-y0-(box[3]-box[1]))/2-box[1]
        draw.text((x,y),text,font=font,fill=color)
        cv2.rectangle(mask,(x0,y0),(x1,y1),255,-1)
    x0,y0,x1,y1=CODE_RECT
    cv2.rectangle(mask,(x0,y0),(x1,y1),255,-1)
    for i,line in enumerate(CODE):
        y=622+i*59
        draw.text((2521,y),str(i+1),font=ImageFont.truetype(MONO,31),fill='#9296a0')
        draw.text((2595,y),line,font=ImageFont.truetype(MONO,28),fill='#344147')
    return np.array(layer),mask

def track():
    cap=cv2.VideoCapture(str(SOURCE));cap.set(cv2.CAP_PROP_POS_FRAMES,264)
    ok,ref=cap.read()
    if not ok: raise RuntimeError('无法读取界面参考帧')
    ref=cv2.resize(ref,(1920,1080))
    # 仅在稳定的界面侧栏、顶部与代码区取参考点，排除人物和场景。
    roi=np.zeros((1080,1920),np.uint8)
    rects=[item[0] for item in LABELS]+[CODE_RECT]
    for x0,y0,x1,y1 in rects:cv2.rectangle(roi,(x0//2-12,y0//2-12),(x1//2+12,y1//2+12),255,-1)
    sift=cv2.SIFT_create(nfeatures=4500,contrastThreshold=.012)
    kp,des=sift.detectAndCompute(cv2.cvtColor(ref,cv2.COLOR_BGR2GRAY),roi)
    bf=cv2.BFMatcher()
    cap.set(cv2.CAP_PROP_POS_FRAMES,0)
    records=[]
    for index in range(338):
        ok,frame=cap.read()
        if not ok:raise RuntimeError('视频提前结束')
        record={'frame':index,'inliers':0,'matrix':None,'local':[]}
        if index>=200:
            small=cv2.resize(frame,(1920,1080))
            k,d=sift.detectAndCompute(cv2.cvtColor(small,cv2.COLOR_BGR2GRAY),None)
            matches=[] if d is None else [m for m,n in bf.knnMatch(des,d,k=2) if m.distance<.7*n.distance]
            if len(matches)>=18:
                src=np.float32([kp[m.queryIdx].pt for m in matches]);dst=np.float32([k[m.trainIdx].pt for m in matches])
                mat,good=cv2.findHomography(src,dst,cv2.RANSAC,2.2)
                n=int(good.sum()) if good is not None else 0
                if mat is not None and n>=18:
                    # 检查左右栏均有可信点，拒绝只跟到一个图标的局部解。
                    spread=src[good.ravel()>0]
                    if np.ptp(spread[:,0])>800:
                        record.update(inliers=n,matrix=mat.tolist())
                for rect in rects:
                    x0,y0,x1,y1=np.array(rect)/2
                    cx=(x0+x1)/2;cy=(y0+y1)/2
                    # 先按单个文字块拟合；不足时仅向同一栏寻找邻近锚点。
                    local=None
                    for margin in (10,35,90,220,600):
                        choose=(src[:,0]>=x0-margin)&(src[:,0]<=x1+margin)&(src[:,1]>=y0-margin)&(src[:,1]<=y1+margin)
                        if cx<490:choose&=src[:,0]<490
                        elif cx>1240:choose&=src[:,0]>1240
                        else:choose&=(src[:,0]>490)&(src[:,0]<1240)
                        if np.count_nonzero(choose)<4:continue
                        a,g=cv2.estimateAffinePartial2D(src[choose],dst[choose],method=cv2.RANSAC,ransacReprojThreshold=2,maxIters=3000)
                        if a is not None and int(g.sum())>=4:
                            scale=float(np.hypot(a[0,0],a[1,0]));angle=float(np.arctan2(a[1,0],a[0,0]))
                            if .65<scale<1.65 and abs(angle)<.5:
                                local=np.vstack((a,[0,0,1])).tolist();break
                    record['local'].append(local)
        records.append(record)
    cap.release()
    # 对短暂遮挡中的单块文字按前后锚点插值，不使用偏向代码区的整屏变换。
    for j in range(len(rects)):
        valid=[i for i,r in enumerate(records) if len(r['local'])>j and r['local'][j] is not None]
        if not valid:raise RuntimeError('文字块没有找到跟踪锚点：'+str(j))
        for i in range(216,338):
            if len(records[i]['local'])<=j:records[i]['local']=[None]*len(rects)
            if records[i]['local'][j] is not None:continue
            a=max([v for v in valid if v<i],default=valid[0]);b=min([v for v in valid if v>i],default=valid[-1])
            u=0 if a==b else (i-a)/(b-a)
            records[i]['local'][j]=((1-u)*np.array(records[a]['local'][j])+u*np.array(records[b]['local'][j])).tolist()
    # 初始倾斜面板用整平面透视锚点，局部文字过小时禁止放大不可信的匹配。
    valid_global=[i for i,r in enumerate(records) if r['matrix'] is not None]
    for i in range(216,230):
        if records[i]['matrix'] is None:
            a=max([v for v in valid_global if v<i],default=valid_global[0]);b=min([v for v in valid_global if v>i],default=valid_global[-1])
            u=0 if a==b else max(0,min(1,(i-a)/(b-a)))
            records[i]['matrix']=((1-u)*np.array(records[a]['matrix'])+u*np.array(records[b]['matrix'])).tolist()
        records[i]['local']=[records[i]['matrix'] for _ in rects]
    (WORK/'text-tracking.json').write_text(json.dumps(records),encoding='utf8')
    return records

def stabilize(records):
    # 按文字中心、缩放及角度去除单帧匹配跳点，保持字号和基线连续。
    rects=[item[0] for item in LABELS]+[CODE_RECT]
    # 初始透视段改用包含图标和边线的独立参考，避免短文字产生歧义匹配。
    cap=cv2.VideoCapture(str(SOURCE));cap.set(cv2.CAP_PROP_POS_FRAMES,264);ok,reference=cap.read()
    if not ok:raise RuntimeError('初始透视参考缺失')
    reference=cv2.resize(reference,(1920,1080));roi=np.zeros((1080,1920),np.uint8)
    for a,b in [((250,110),(485,865)),((495,110),(1640,172)),((1245,180),(1638,875))]:cv2.rectangle(roi,a,b,255,-1)
    sift=cv2.SIFT_create(nfeatures=2500,contrastThreshold=.018);kp,des=sift.detectAndCompute(cv2.cvtColor(reference,cv2.COLOR_BGR2GRAY),roi)
    early={};matcher=cv2.BFMatcher()
    cap.set(cv2.CAP_PROP_POS_FRAMES,216)
    for i in range(216,230):
        ok,frame=cap.read()
        if not ok:raise RuntimeError('初始透视帧缺失')
        k,d=sift.detectAndCompute(cv2.cvtColor(cv2.resize(frame,(1920,1080)),cv2.COLOR_BGR2GRAY),None)
        matches=[] if d is None else [m for m,n in matcher.knnMatch(des,d,k=2) if m.distance<.7*n.distance]
        if len(matches)>=18:
            mat,good=cv2.findHomography(np.float32([kp[m.queryIdx].pt for m in matches]),np.float32([k[m.trainIdx].pt for m in matches]),cv2.RANSAC,2.2)
            if mat is not None and int(good.sum())>=18:early[i]=mat
    cap.release()
    if not early:raise RuntimeError('初始透视段未能可靠跟踪')
    for i in range(216,230):
        a=max([v for v in early if v<=i],default=min(early));b=min([v for v in early if v>=i],default=max(early));u=0 if a==b else (i-a)/(b-a)
        records[i]['local']=[((1-u)*early[a]+u*early[b]).tolist() for _ in rects]
    for j,rect in enumerate(rects):
        center=np.array([(rect[0]+rect[2])/4,(rect[1]+rect[3])/4,1.])
        samples=[]
        for i in range(230,338):
            a=np.array(records[i]['local'][j]);p=a@center
            samples.append([p[0],p[1],np.hypot(a[0,0],a[1,0]),np.arctan2(a[1,0],a[0,0])])
        for n,i in enumerate(range(230,338)):
            x,y,s,angle=np.median(samples[max(0,n-2):min(len(samples),n+3)],axis=0)
            a=np.array([[s*np.cos(angle),-s*np.sin(angle),0],[s*np.sin(angle),s*np.cos(angle),0],[0,0,1.]])
            a[:2,2]=[x,y]-a[:2,:2]@center[:2]
            records[i]['local'][j]=a.tolist()
    return records

def render(records,probe=False,start=0,end=338):
    output=WORK/'text-repaired-frames';output.mkdir(exist_ok=True)
    rgba,regions=make_layer()
    cap=cv2.VideoCapture(str(SOURCE))
    selected={204,210,216,228,240,264,300,324,337}
    for r in records:
        index=r['frame'];ok,frame=cap.read()
        if not ok:raise RuntimeError('读取成片失败')
        if index<start or index>=end:continue
        if probe and index not in selected:continue
        if index>=230:
            rects=[item[0] for item in LABELS]+[CODE_RECT]
            for j,rect in enumerate(rects):
                if index>=230 and j in (11,16,17):continue
                if index<246 and j in (12,13):continue
                mat=np.array(r['local'][j]);mat[0,2]*=2;mat[1,2]*=2;mat[2,0]/=2;mat[2,1]/=2
                x0,y0,x1,y1=rect
                # 每个文字块独立抹除旧字形，避免原片内部布局变化带来重影。
                points=cv2.perspectiveTransform(np.float32([[[x0,y0],[x1,y0],[x1,y1],[x0,y1]]]),mat)[0]
                rx,ry,rw,rh=cv2.boundingRect(points)
                left=max(0,rx-10);top=max(0,ry-10);right=min(W,rx+rw+10);bottom=min(H,ry+rh+10)
                if right<=left or bottom<=top:continue
                patch=frame[top:bottom,left:right].copy()
                gray=cv2.cvtColor(patch,cv2.COLOR_BGR2GRAY)
                background=cv2.GaussianBlur(gray,(0,0),9).astype(np.int16)
                erase=np.uint8((gray<170)|((gray<210)&(gray.astype(np.int16)<background-12)))*255
                erase=cv2.dilate(erase,np.ones((5,5),np.uint8))
                erase[:7,:]=0;erase[-7:,:]=0;erase[:,:7]=0;erase[:,-7:]=0
                clean=cv2.inpaint(patch,erase,7,cv2.INPAINT_TELEA)
                frame[top:bottom,left:right]=clean
                # 裁剪后只对小图层做仿射采样，输出真实字体而非生成字形。
                part=rgba[y0:y1,x0:x1]
                shift=np.array([[1,0,-left],[0,1,-top],[0,0,1.]])@mat@np.array([[1,0,x0],[0,1,y0],[0,0,1.]])
                warped=cv2.warpPerspective(part,shift,(right-left,bottom-top),flags=cv2.INTER_CUBIC)
                alpha=warped[:,:,3:4].astype(np.float32)/255
                frame[top:bottom,left:right]=np.uint8(np.clip(clean*(1-alpha)+warped[:,:,:3][:,:,::-1]*alpha,0,255))
            if index>=230:
                # 页脚随面板外框变化，独立重排，避免原片放大时状态行漂移。
                times=np.array([9.58,10,11,12.65,13,13.5,14.1])
                bounds=np.array([[415,164,3370,1800],[422,164,3370,1800],[464,198,3312,1772],[472,203,3298,1769],[284,132,3529,1914],[0,0,3840,2160],[0,0,3840,2160]])
                x0,y0,x1,y1=[int(np.interp(index/24,times,bounds[:,c])) for c in range(4)]
                scale=(x1-x0)/2848
                # 仅清除三个页脚文字区的深色字形，不用色块盖住原背景或边框。
                footer_mask=np.zeros((H,W),np.uint8)
                for a,b in [(.035,.17),(.16,.33),(.80,.99)]:
                    # 主区状态行的清理范围避开输入框下边线和页脚分隔线。
                    band=.11 if a<.1 else .055
                    cv2.rectangle(footer_mask,(max(0,int(x0+a*(x1-x0))),max(0,int(y1-band*(y1-y0)))),(min(W-1,int(x0+b*(x1-x0))),min(H-1,y1-12)),255,-1)
                footer_ink=np.uint8((cv2.cvtColor(frame,cv2.COLOR_BGR2GRAY)<200)&(footer_mask>0))*255
                footer_ink=cv2.dilate(footer_ink,np.ones((5,5),np.uint8))
                frame=cv2.inpaint(frame,footer_ink,5,cv2.INPAINT_TELEA)
                im=Image.fromarray(cv2.cvtColor(frame,cv2.COLOR_BGR2RGB));draw=ImageDraw.Draw(im)
                font=ImageFont.truetype(REGULAR,max(20,int(32*scale)));y=int(y1-.035*(y1-y0))
                draw.text((int(x0+.055*(x1-x0)),int(y1-.055*(y1-y0))),'工作区',font=font,fill='#454958',anchor='lm')
                draw.text((int(x0+.22*(x1-x0)),y),'终端',font=font,fill='#777c8a',anchor='lm')
                draw.text((int(x1-95*scale),y),'本地 · 工作区就绪',font=font,fill='#777c8a',anchor='rm')
                frame=cv2.cvtColor(np.array(im),cv2.COLOR_RGB2BGR)
        cv2.imwrite(str(output/f'{index+1:08d}.png'),frame,[cv2.IMWRITE_PNG_COMPRESSION,2])
    cap.release()

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--probe',action='store_true');parser.add_argument('--reuse-tracking',action='store_true');parser.add_argument('--start-frame',type=int,default=0);parser.add_argument('--end-frame',type=int,default=338);args=parser.parse_args()
    records=json.loads((WORK/'text-tracking.json').read_text()) if args.reuse_tracking else track()
    print(json.dumps({'tracked':sum(r['matrix'] is not None for r in records),'first':next((r['frame'] for r in records if r['matrix'] is not None),None)}),flush=True)
    render(stabilize(records),args.probe,args.start_frame,args.end_frame)

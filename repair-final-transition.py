"""将末尾界面作为一个整体缩放，消除独立文字跟踪带来的跳字和残影。"""
import json
import sys
from pathlib import Path
sys.path.insert(0, r'F:\Codex\Tools\video-repair-python')
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import importlib.util
import argparse
import shutil

ROOT = Path(__file__).resolve().parent
WORK = ROOT / 'artifacts/upstream-4k'
spec = importlib.util.spec_from_file_location('typography', ROOT/'repair-cinema-text.py')
typography = importlib.util.module_from_spec(spec)
spec.loader.exec_module(typography)
W, H = 3840, 2160

def panel():
    # 统一在参考坐标中绘制；所有字形、图标、分隔线仅接受同一个相机矩阵。
    im = Image.new('RGBA', (W,H))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((464,198,3312,1772), radius=30, fill='#f1f4f5', outline='#bdb2e0', width=3)
    d.rectangle((468,230,977,1740), fill='#e6ebf1')
    d.rectangle((980,344,2467,1664), fill='#f5f7f7')
    d.rectangle((2470,344,3307,1664), fill='#f0f5f4')
    d.rounded_rectangle((542,701,944,779), radius=13, fill='#dce2ec')
    for coords in [(978,201,978,1768),(980,343,3308,343),(2468,344,2468,1665),(980,1665,3308,1665),(2470,469,3308,469)]:
        d.line(coords,fill='#d2d8df',width=2)
    d.rounded_rectangle((1070,1402,2410,1630),radius=27,outline='#c6cdd5',width=2)
    d.rectangle((2578,604,3250,1030),fill='#dcece0')
    for y in range(663,1030,59):d.line((2578,y,3250,y),fill='#edf4ef',width=2)
    # 标准几何图标与文字分开，避免原片生成图标中的伪字形一并被放大。
    cap=cv2.VideoCapture(str(WORK/'startup-4k.mp4'));cap.set(1,264);ok,ref=cap.read();cap.release()
    if not ok:raise RuntimeError('无法读取标识参考帧')
    logo=Image.fromarray(cv2.cvtColor(ref[260:337,548:625],cv2.COLOR_BGR2RGB)).convert('RGBA')
    logo_mask=Image.new('L',logo.size);ImageDraw.Draw(logo_mask).rounded_rectangle((0,0,76,76),radius=15,fill=255)
    logo.putalpha(logo_mask)
    im.alpha_composite(logo,(548,260))
    d=ImageDraw.Draw(im)
    for x,y in [(574,438),(1133,1571)]:
        d.line((x-14,y,x+14,y),fill='#505664',width=2);d.line((x,y-14,x,y+14),fill='#505664',width=2)
    d.rounded_rectangle((554,637,589,663),radius=4,outline='#454958',width=3)
    d.line((554,637,554,630,568,630,575,637),fill='#454958',width=3)
    d.ellipse((2283,1526,2357,1600),fill='#222838')
    d.line((2320,1580,2320,1547),fill='white',width=3)
    d.line((2307,1560,2320,1547,2333,1560),fill='white',width=3)
    d.ellipse((535,1663,585,1713),fill='#c2c9df')
    d.rounded_rectangle((1028,1701,1063,1731),radius=5,outline='#777c8a',width=2)
    d.line((1036,1709,1042,1715,1036,1721),fill='#777c8a',width=2)
    d.line((1046,1722,1055,1722),fill='#777c8a',width=2)
    d.line((2528,390,2528,426,2554,426,2554,400,2544,390,2528,390),fill='#454958',width=3)
    d.line((2544,390,2544,400,2554,400),fill='#454958',width=2)
    d.text((2520,523),'‹›',font=ImageFont.truetype(typography.MONO,33),fill='#454958')
    d.text((3204,268),'···',font=ImageFont.truetype(typography.BOLD,30),fill='#454958')
    layer,_=typography.make_layer()
    im.alpha_composite(Image.fromarray(layer))
    return np.array(im)

def smooth_samples(t, values):
    # 单调三次插值保持缩放连续；斜率同号时取调和平均，防止超调和停顿。
    keys=np.array([12.5,12.625,12.75,12.875,13,13.125,13.25,13.375,13.5,13.75,14.1])
    values=np.array(values,dtype=float)
    delta=np.diff(values)/np.diff(keys)
    slopes=np.zeros(len(keys));slopes[0]=delta[0];slopes[-1]=delta[-1]
    for j in range(1,len(keys)-1):
        if delta[j-1]*delta[j]>0:slopes[j]=2/(1/delta[j-1]+1/delta[j])
    i=min(len(keys)-2,max(0,int(np.searchsorted(keys,t)-1)))
    h=keys[i+1]-keys[i];u=np.clip((t-keys[i])/h,0,1)
    return (2*u**3-3*u*u+1)*values[i]+(u**3-2*u*u+u)*h*slopes[i]+(-2*u**3+3*u*u)*values[i+1]+(u**3-u*u)*h*slopes[i+1]

def render(refresh_baseline=False):
    template=panel()
    # 单独保留页脚的透明字形层，交叉转场只混合背景，字形始终只绘制一次。
    footer=Image.new('RGBA',(W,H));words,_=typography.make_layer()
    footer_rects=((505,1620,850,1755),(1000,1670,1250,1762),(2860,1670,3280,1762))
    for x0,y0,x1,y1 in footer_rects:
        footer.alpha_composite(Image.fromarray(words[y0:y1,x0:x1]),(x0,y0))
    fd=ImageDraw.Draw(footer)
    fd.ellipse((535,1663,585,1713),fill='#c2c9df')
    fd.rounded_rectangle((1028,1701,1063,1731),radius=5,outline='#777c8a',width=2)
    fd.line((1036,1709,1042,1715,1036,1721),fill='#777c8a',width=2)
    fd.line((1046,1722,1055,1722),fill='#777c8a',width=2)
    footer=np.array(footer)
    baseline=WORK/'final-transition-baseline';baseline.mkdir(exist_ok=True)
    for n in range(300,303):
        dest=baseline/f'{n+1:08d}.png'
        if refresh_baseline or not dest.exists():
            previous=ROOT/'artifacts/before-transition-stability/startup.mp4'
            if previous.exists() and not refresh_baseline:
                video=cv2.VideoCapture(str(previous));video.set(1,n);ok,frame=video.read();video.release()
                if not ok:raise RuntimeError('基准帧读取失败')
                cv2.imwrite(str(dest),frame)
            else:shutil.copyfile(WORK/'text-repaired-frames'/dest.name,dest)
    cap=cv2.VideoCapture(str(WORK/'startup-4k.mp4'))
    cap.set(1,300)
    yy,xx=np.mgrid[:H,:W]
    report=[]
    for n in range(300,338):
        ok,source=cap.read()
        if not ok:raise RuntimeError('末尾帧缺失')
        t=n/24
        width=smooth_samples(t,[2824,2848,2920,3024,3244,3520,3712,3816,3860,3890,3910])
        cx=smooth_samples(t,[1884,1890,1896,1904,1906,1920,1920,1920,1920,1920,1920])
        cy=smooth_samples(t,[986,989,994,1002,1022,1044,1052,1064,1080,1084,1086])
        scale=width/2848
        mat=np.array([[scale,0,cx-1888*scale],[0,scale,cy-985*scale]],dtype=np.float64)
        warped=cv2.warpAffine(template,mat,(W,H),flags=cv2.INTER_CUBIC)
        alpha=warped[:,:,3:4].astype(np.float32)/255
        rgb=warped[:,:,:3][:,:,::-1]
        clean=source*(1-alpha)+rgb*alpha
        # 只保留原片光波的淡紫色环带；其余旧界面整面替换，避免残字和重复输入框。
        if n<=317:
            # 低通去除旧字形，再以连续色差提取环光，禁止二值阈值造成斑点与断环。
            soft=cv2.GaussianBlur(source,(0,0),14).astype(np.float32)
            radius=np.sqrt((xx-1910)**2+(yy-990)**2)
            # 按半径取环光的角向中位数，保留源光波的明暗层次，排除旧文字的模糊残影。
            radii=np.arange(2700,dtype=float)
            angles=np.linspace(0,2*np.pi,360,endpoint=False)
            sx=np.int32(np.clip(1910+radii[:,None]*np.cos(angles),0,W-1))
            sy=np.int32(np.clip(990+radii[:,None]*np.sin(angles),0,H-1))
            profile=np.median(soft[sy,sx],axis=1)
            profile=cv2.GaussianBlur(profile[None,:,:],(49,1),10)[0]
            radial_color=profile[np.minimum(np.int32(radius),2699)]
            b,g,r=[radial_color[:,:,j] for j in range(3)]
            purple=np.clip((np.minimum(b,r)-g-2)/6,0,1)*np.clip((g-85)/65,0,1)
            # 环带范围随源光波扩散；避开边框、输入框、二进制字符等局部紫色元素。
            inner=smooth_samples(t,[130,240,430,650,920,1270,1700,2200,2600,2800,3000])
            outer=inner+800
            band=np.clip((radius-inner)/100,0,1)*np.clip((outer-radius)/150,0,1)
            wave=(purple*band)[:,:,None]*alpha
            clean=clean*(1-wave)+radial_color*wave
        current_path=WORK/'text-repaired-frames'/f'{n+1:08d}.png'
        if n<303:
            # 缓存过渡前的三帧，直接重复运行也不会累积混合。
            old=cv2.imread(str(baseline/f'{n+1:08d}.png'))
            if old is None:raise RuntimeError('无法读取过渡前的基准画面')
            blend=(n-299)/4
            region=np.zeros((H,W),np.uint8)
            for rect in footer_rects:
                x0,y0,x1,y1=rect
                pts=cv2.transform(np.float32([[[x0,y0],[x1,y0],[x1,y1],[x0,y1]]]),mat)[0]
                cv2.fillConvexPoly(region,np.int32(pts),255)
            texts=cv2.warpAffine(footer,mat,(W,H),flags=cv2.INTER_CUBIC)
            glyph=cv2.dilate(np.uint8(texts[:,:,3]>0)*255,np.ones((3,3),np.uint8))
            old_ink=np.uint8((cv2.cvtColor(old,cv2.COLOR_BGR2GRAY)<211)&(region>0))*255
            old_ink=cv2.dilate(old_ink,np.ones((5,5),np.uint8))
            old=cv2.inpaint(old,old_ink,5,cv2.INPAINT_TELEA)
            # 先清除新旧字形，再混合背景；避免实色补丁或半透明重字。
            background=cv2.inpaint(np.uint8(clean),glyph,5,cv2.INPAINT_TELEA)
            clean=old*(1-blend)+background*blend
            opacity=texts[:,:,3:4].astype(np.float32)/255
            clean=clean*(1-opacity)+texts[:,:,:3][:,:,::-1]*opacity
        cv2.imwrite(str(current_path),np.uint8(np.clip(clean,0,255)),[cv2.IMWRITE_PNG_COMPRESSION,2])
        report.append({'frame':n,'seconds':t,'sharedScale':scale,'center':[cx,cy]})
    cap.release()
    (WORK/'final-transition-transform.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('末尾 38 帧已使用统一界面和连续缩放重绘。',flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--refresh-baseline',action='store_true')
    render(parser.parse_args().refresh_baseline)

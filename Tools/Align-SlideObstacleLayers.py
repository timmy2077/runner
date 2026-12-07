"""Register separately cropped user layers to their original sprites without editing pixels."""
from pathlib import Path
import json
from PIL import Image, ImageDraw
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/slide-obstacle-layers'
ART=ROOT/'Assets/Art/Obstacles/Childhood/SchoolSet'
WORK.mkdir(exist_ok=True)
items=[]

def register(original,layer,scale):
    target=np.asarray(original,dtype=np.int16)
    resized=layer.resize((round(layer.width*scale),round(layer.height*scale)),Image.Resampling.LANCZOS)
    pixels=np.asarray(resized,dtype=np.int16)
    oh,ow=target.shape[:2];h,w=pixels.shape[:2]
    assert w<=ow and h<=oh
    ys,xs=np.where(pixels[:,:,3]>=240)
    # Cover the full cutout, including outline and fine texture, deterministically.
    selected=np.linspace(0,len(xs)-1,min(650,len(xs)),dtype=int)
    yy,xx=np.mgrid[0:oh-h+1,0:ow-w+1]
    score=np.zeros(xx.shape,dtype=np.float64)
    for p in selected:
        a=target[yy+ys[p],xx+xs[p]];b=pixels[ys[p],xs[p]]
        score+=np.abs(a[:,:,:3]-b[:3]).mean(axis=2)+np.maximum(0,240-a[:,:,3])*1.5
    score/=len(selected)
    y,x=np.unravel_index(np.argmin(score),score.shape)
    return dict(scale=scale,x=int(x),y=int(y),meanError=float(score[y,x]),resizedSize=list(resized.size))

for name,id in [('足球训练门_滑铲','TrainingGoal'),('乒乓球桌_滑铲','PingPongTable')]:
    original=Image.open(ART/(name+'.png')).convert('RGBA')
    entry=dict(name=name,id=id,original=(ART/(name+'.png')).relative_to(ROOT).as_posix(),originalSize=list(original.size),layers=[])
    composed=Image.new('RGBA',original.size)
    for suffix,role in [('底层','Background'),('顶层','Foreground')]:
        path=ART/(name+suffix+'.png');layer=Image.open(path).convert('RGBA')
        # User exports are at 300 DPI while original artwork is 72 DPI.
        fit=register(original,layer,72/300)
        fit.update(role=role,path=path.relative_to(ROOT).as_posix(),sourceSize=list(layer.size))
        entry['layers'].append(fit)
        resized=layer.resize(tuple(fit['resizedSize']),Image.Resampling.LANCZOS)
        composed.alpha_composite(resized,(fit['x'],fit['y']))
        print(id,role,fit['x'],fit['y'],fit['scale'],'mean pixel error',round(fit['meanError'],2))
    comparison=Image.new('RGBA',(original.width*3,original.height),'#d5e3ce')
    comparison.alpha_composite(original,(0,0));comparison.alpha_composite(composed,(original.width,0))
    diff=Image.fromarray(np.abs(np.asarray(original,dtype=int)-np.asarray(composed,dtype=int)).astype('uint8'))
    comparison.alpha_composite(diff,(original.width*2,0))
    comparison.convert('RGB').save(WORK/(id+'-registration.png'))
    items.append(entry)
(WORK/'alignment.json').write_text(json.dumps(dict(items=items),ensure_ascii=False,indent=2),encoding='utf-8')

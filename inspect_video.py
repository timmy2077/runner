import sys,json
from pathlib import Path
sys.path.insert(0,str(Path('video_deps').resolve()))
import imageio_ffmpeg as ff
import numpy as np
from PIL import Image,ImageDraw
out=Path('video_qa');out.mkdir(exist_ok=True)
reader=ff.read_frames('C:/Users/chensiman/Downloads/豆包 (4).mp4',pix_fmt='rgb24')
meta=next(reader);print(json.dumps(meta,ensure_ascii=False))
w,h=meta['size'];fps=meta['fps'];samples=[];metrics=[];first=None;last=None
for i,frame in enumerate(reader):
    a=np.frombuffer(frame,dtype=np.uint8).reshape(h,w,3)
    if first is None:first=a.copy()
    last=a.copy()
    mask=a.max(axis=2)>45
    yy,xx=np.where(mask)
    metrics.append([i/fps,int(xx.min()),int(yy.min()),int(xx.max()),int(yy.max()),float(np.mean(a[:20,:20])),float(np.mean(a[-20:,-20:]))])
    if i%round(fps/2)==0:
        im=Image.fromarray(a);im.save(out/f'sample-{len(samples):02d}.png');samples.append((i/fps,im))
cols=4;tw=400;th=300
sheet=Image.new('RGB',(cols*tw,((len(samples)+cols-1)//cols)*th),'#cccccc');d=ImageDraw.Draw(sheet)
for j,(t,im) in enumerate(samples):
    im.thumbnail((tw-8,th-28));sheet.paste(im,((j%cols)*tw+4,(j//cols)*th+24));d.text(((j%cols)*tw+8,(j//cols)*th+5),f'{t:.2f}s',fill='black')
sheet.save(out/'contact.png');Image.fromarray(last).save(out/'last.png')
print('Frame count',len(metrics),'duration',len(metrics)/fps)
print('Bounds min margins',min(x[1] for x in metrics),min(x[2] for x in metrics),min(w-1-x[3] for x in metrics),min(h-1-x[4] for x in metrics))
print('First last mean difference',np.abs(first.astype(float)-last).mean())
(out/'analysis.json').write_text(json.dumps({'metadata':meta,'frames':metrics},ensure_ascii=False),encoding='utf-8')

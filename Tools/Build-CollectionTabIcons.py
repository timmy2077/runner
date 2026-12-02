"""Explicit replacement of the two existing code-drawn tab icons; preserve their GUIDs."""
from pathlib import Path
from PIL import Image, ImageDraw
import math, shutil, hashlib, json
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'Assets/Resources/JourneyUI/CollectionBook'
OUT=ROOT/'outputs/collection-tab-icons'
OUT.mkdir(parents=True,exist_ok=True)
S=8; INK='#513427'; CREAM='#FFF3D3'; GOLD='#B9854B'; HAIR='#75482F'
def path(d,parts,fill,stroke=INK,width=1.8):
    pts=[];current=None
    for part in parts:
        if len(part)==2:pts.append(part);current=part
        else:
            a=current;b,c,e=part
            for i in range(1,25):
                t=i/24;u=1-t
                pts.append(tuple(u**3*a[k]+3*u*u*t*b[k]+3*u*t*t*c[k]+t**3*e[k] for k in (0,1)))
            current=e
    p=[(round(x*S),round(y*S)) for x,y in pts]
    if fill:d.polygon(p,fill=fill)
    if stroke:d.line(p+[p[0]],fill=stroke,width=round(width*S),joint='curve')
def line(d,pts,color=INK,width=1.7):
    d.line([(round(x*S),round(y*S)) for x,y in pts],fill=color,width=round(width*S),joint='curve')
def ellipse(d,bounds,fill,stroke=None,width=1.5):
    d.ellipse(tuple(round(x*S) for x in bounds),fill=fill,outline=stroke,width=round(width*S))
def person(d):
    # Warm coat, neck and portrait silhouette, matching the existing six-stage character palette.
    path(d,[(12,57),((13,45),(20,43),(26,43)),(38,43),((46,43),(52,48),(52,57)),((44,61),(20,61),(12,57))],GOLD)
    path(d,[(26,39),(26,46),((28,51),(36,51),(39,45)),(38,37)],CREAM)
    path(d,[(23,45),(30,51),(25,55),(20,47)],CREAM,width=1.2)
    path(d,[(39,44),(33,51),(38,55),(44,47)],CREAM,width=1.2)
    line(d,[(31.5,52),(31.5,59)],width=1.2)
    ellipse(d,(13,25,23,37),CREAM,INK)
    ellipse(d,(43,24,52,36),CREAM,INK)
    path(d,[(20,20),((20,11),(43,10),(46,23)),(46,33),((46,43),(39,47),(32,46)),((24,46),(18,41),(18,33)),(18,24)],CREAM)
    # Swept irregular hair rather than a generic account symbol.
    path(d,[(16,31),(13,24),(16,23),(13,19),(18,18),(17,14),(24,14),(24,10),((31,13),(38,6),(44,12)),(48,11),(47,16),((55,19),(50,26),(46,29)),(43,22),((38,25),(34,24),(30,20)),((28,25),(23,26),(21,25)),(20,33)],HAIR)
    ellipse(d,(25,29,28,34),INK);ellipse(d,(37,29,40,34),INK)
    line(d,[(24,27),(28,26)],width=1.2);line(d,[(37,26),(41,27)],width=1.2)
    line(d,[(30,39),(33,40),(36,38)],width=1.35)
    ellipse(d,(22,35,27,37),'#D9A16C');ellipse(d,(38,35,43,37),'#D9A16C')
def boss(d):
    # A compact, expressive shadow demon with upward wisps, readable at a 42px tab size.
    path(d,[(15,27),((12,23),(12,14),(16,9)),((17,16),(22,15),(25,14)),((29,11),(35,11),(39,14)),((44,16),(47,13),(49,8)),((53,15),(53,23),(49,28)),((54,35),(51,45),(47,49)),(51,57),(41,54),(35,59),(29,55),(22,59),(18,53),(11,55),(15,46),((11,40),(10,32),(15,27))],HAIR,width=2)
    path(d,[(20,27),((24,21),(40,21),(44,27)),((51,38),(45,49),(32,50)),((20,49),(13,39),(20,27))],GOLD,width=1.6)
    # Broad pale eyes and angled eyebrows; no gradients or reflections.
    path(d,[(20,30),(29,33),(28,39),((23,40),(20,37),(20,30))],CREAM,width=1.2)
    path(d,[(35,33),(44,30),((44,37),(41,40),(36,39)),(35,33)],CREAM,width=1.2)
    line(d,[(18,27),(29,31)],width=2.5);line(d,[(35,31),(46,27)],width=2.5)
    path(d,[(26,42),((30,44),(35,44),(39,41)),((36,49),(29,49),(26,42))],INK,stroke=None)
    path(d,[(28,43),(31,44),(30,47)],CREAM,stroke=None)
    path(d,[(35,44),(38,42),(36,47)],CREAM,stroke=None)
    path(d,[(28,18),(32,22),(36,18),(32,16)],CREAM,stroke=None)
def outlined(im):
    alpha=np.asarray(im.getchannel('A'));expanded=np.zeros_like(alpha);radius=round(2.4*S)
    for dy in range(-radius,radius+1):
        dxmax=int(math.sqrt(radius**2-dy**2))
        for dx in range(-dxmax,dxmax+1):
            y0,y1=max(0,dy),min(alpha.shape[0],alpha.shape[0]+dy);x0,x1=max(0,dx),min(alpha.shape[1],alpha.shape[1]+dx)
            np.maximum(expanded[y0:y1,x0:x1],alpha[y0-dy:y1-dy,x0-dx:x1-dx],out=expanded[y0:y1,x0:x1])
    white=Image.new('RGBA',im.size,'white');white.putalpha(Image.fromarray(expanded));white.alpha_composite(im)
    return white
def monochrome(im,name):
    # Exactly one RGB color; facial marks and garment seams are transparent cutouts.
    alpha=im.getchannel('A');result=Image.new('RGBA',im.size,CREAM);result.putalpha(alpha)
    d=ImageDraw.Draw(result);clear=(0,0,0,0)
    if name=='PersonIcon':
        line(d,[(20,30),(21,25),(25,25),(28,23),(30,21),(35,24),(39,24),(43,23),(46,29)],clear,1.7)
        ellipse(d,(25,29,28,34),clear);ellipse(d,(37,29,40,34),clear)
        line(d,[(30,39),(33,40),(36,38)],clear,1.6)
        path(d,[(22,46),(30,52),(25,55)],None,clear,1.5)
        path(d,[(41,45),(33,52),(38,55)],None,clear,1.5)
        line(d,[(31.5,53),(31.5,59)],clear,1.4)
    else:
        path(d,[(20,30),(29,33),(28,39),((23,40),(20,37),(20,30))],clear,stroke=None)
        path(d,[(35,33),(44,30),((44,37),(41,40),(36,39)),(35,33)],clear,stroke=None)
        path(d,[(26,42),((30,44),(35,44),(39,41)),((36,49),(29,49),(26,42))],clear,stroke=None)
        path(d,[(28,43),(31,44),(30,47)],CREAM,stroke=None)
        path(d,[(35,44),(38,42),(36,47)],CREAM,stroke=None)
    # Transparent pixels retain the same RGB too, so UI tinting remains predictable.
    alpha=result.getchannel('A');result=Image.new('RGBA',im.size,CREAM);result.putalpha(alpha)
    return result

report={}
for name,paint in [('PersonIcon',person),('BossIcon',boss)]:
    target=ART/(name+'.png');backup=OUT/(name+'.before.png')
    if not backup.exists():shutil.copyfile(target,backup)
    colored_backup=OUT/(name+'.color.png')
    if not colored_backup.exists():shutil.copyfile(target,colored_backup)
    im=Image.new('RGBA',(64*S,64*S));paint(ImageDraw.Draw(im));im=monochrome(im,name)
    im.save(target);report[name]={'size':im.size,'sha256':hashlib.sha256(target.read_bytes()).hexdigest()}
(OUT/'assets.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
preview=Image.new('RGB',(800,440),'#C97E6C')
for x,name in [(70,'PersonIcon'),(440,'BossIcon')]:
    im=Image.open(ART/(name+'.png'));im.thumbnail((290,290));preview.paste(im,(x,38),im)
    small=Image.open(ART/(name+'.png')).resize((42,43),Image.Resampling.LANCZOS)
    preview.paste(small,(x+120,355),small)
preview.save(OUT/'icon-preview.png')
print('Replaced two tab sprites with single-color cream portraits and transparent cutouts; GUID metadata preserved.')

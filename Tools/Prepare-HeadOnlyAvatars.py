"""Explicit head-only avatar revision. Defaults to previews; --install preserves Sprite metas."""
from pathlib import Path
from collections import deque
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import argparse, hashlib, json, shutil, math

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/Resources/JourneyUI/LevelHUD'
OUT = ROOT / 'outputs/head-avatar-update'
NAMES = ['Infancy', 'Childhood', 'Adolescence', 'Youth', 'MiddleAge', 'OldAge']
SCALE = 4

def bezier(points):
    a,b,c,d=points
    return [((1-t)**3*a[0]+3*(1-t)**2*t*b[0]+3*(1-t)*t*t*c[0]+t**3*d[0],
             (1-t)**3*a[1]+3*(1-t)**2*t*b[1]+3*(1-t)*t*t*c[1]+t**3*d[1]) for t in [i/80 for i in range(81)]]

# Coordinates follow each existing portrait's jaw, excluding neck and clothing.
JAW = {
    'Infancy': ((131,221),(166,255),(239,250),(267,190)),
    'Adolescence': ((76,119),(83,123),(92,125),(101,122)),
    'Youth': ((99,150),(110,158),(126,162),(143,158)),
    'MiddleAge': ((74,140),(86,150),(102,157),(119,154)),
    'OldAge': ((97,141),(107,153),(127,159),(146,155)),
}
LEFT = {'Infancy':[(0,218),(65,218),(88,225),(110,225)],
        'Adolescence':[(0,123),(66,123)],'Youth':[(0,157),(87,157)],
        'MiddleAge':[(0,141),(65,142)],'OldAge':[(0,145),(86,145)]}

def remove_old_border(im):
    w,h=im.size;px=list(im.get_flattened_data());seen=bytearray(w*h);queue=deque()
    def light(p):
        r,g,b,a=p
        return a>0 and r>210 and g>200 and b>180 and r-b<65
    for i,p in enumerate(px):
        if not light(p):continue
        x,y=i%w,i//w
        if x==0 or y==0 or x==w-1 or y==h-1 or any(px[j][3]<32 for j in (i-1,i+1,i-w,i+w)):
            seen[i]=1;queue.append(i)
    while queue:
        i=queue.popleft();x,y=i%w,i//w
        for j in ([i-1] if x else [])+([i+1] if x<w-1 else [])+([i-w] if y else [])+([i+w] if y<h-1 else []):
            if not seen[j] and light(px[j]):seen[j]=1;queue.append(j)
    im.putdata([(*p[:3],0) if seen[i] else p for i,p in enumerate(px)])
    return im

def prepare(name,src):
    # Childhood uses the exact head-only drawing approved by the user.
    if name=='Childhood':
        approved=ROOT/'outputs/resized-images/image-0 (32)-150x150-white-outline.png'
        if not approved.exists():raise FileNotFoundError('Approved childhood avatar missing: '+str(approved))
        return Image.open(approved).convert('RGBA')
    im=remove_old_border(Image.open(src).convert('RGBA'))
    w,h=im.size;im=im.resize((w*SCALE,h*SCALE),Image.Resampling.LANCZOS)
    jaw=bezier(JAW[name]);cut=LEFT[name]+jaw+[(w,jaw[-1][1])]
    mask=Image.new('L',im.size);draw=ImageDraw.Draw(mask)
    points=[(round(x*SCALE),round(y*SCALE)) for x,y in [(0,0),(w,0)]+list(reversed(cut))]
    draw.polygon(points,fill=255)
    im.putalpha(ImageChops.multiply(im.getchannel('A'),mask))
    if name=='Infancy':
        # Close the former neck notch with the neighboring cheek color.
        skin=im.getpixel((150*SCALE,224*SCALE))
        # Replace the entire former neck join, including the old hooked jaw
        # stroke, and meet the right cheek tangentially instead of mid-chin.
        patch=[(131,216),(150,218),(180,217),(220,211),(261,187),(267,190)]+list(reversed(jaw))
        ImageDraw.Draw(im).polygon([(round(x*SCALE),round(y*SCALE)) for x,y in patch],fill=skin)
    ImageDraw.Draw(im).line([(round(x*SCALE),round(y*SCALE)) for x,y in jaw],fill='#432615',width=round((7.5 if name=='Infancy' else 3.5)*SCALE),joint='curve')
    # Retain the primary head component, removing old disconnected edge dust.
    alpha=im.getchannel('A').point(lambda a:255 if a>=128 else 0)
    # Remove disconnected speckles left by the original low-resolution cutout.
    seed=(w*SCALE//2,h*SCALE//2)
    assert alpha.getpixel(seed)==255, name+' head seed is not opaque'
    ImageDraw.floodfill(alpha,seed,128,thresh=0)
    alpha=alpha.point(lambda a:255 if a==128 else 0)
    bounds=alpha.getbbox();im=im.crop(bounds);alpha=alpha.crop(bounds)
    im.putalpha(alpha)
    im.thumbnail((440,420),Image.Resampling.LANCZOS)
    canvas=Image.new('RGBA',(600,600));canvas.alpha_composite(im,((600-im.width)//2,(600-im.height)//2))
    shape=canvas.getchannel('A');outline=shape.copy()
    # Circular dilation avoids the square corners of Pillow's box MaxFilter.
    for i in range(64):
        angle=i*math.tau/64
        outline=ImageChops.lighter(outline,ImageChops.offset(shape,round(12*math.cos(angle)),round(12*math.sin(angle))))
    outline=outline.filter(ImageFilter.GaussianBlur(.65))
    white=Image.new('RGBA',canvas.size,'white');white.putalpha(outline)
    white.alpha_composite(canvas)
    return white.resize((150,150),Image.Resampling.LANCZOS)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--install',action='store_true');args=parser.parse_args()
    OUT.mkdir(parents=True,exist_ok=True);backup=OUT/'originals';backup.mkdir(exist_ok=True)
    manifest=OUT/'installed-hashes.json'
    installed=json.loads(manifest.read_text(encoding='utf-8')) if manifest.exists() else {}
    report={};sheet=Image.new('RGB',(660,460),'#65858a');draw=ImageDraw.Draw(sheet)
    for i,name in enumerate(NAMES):
        path=ART/f'Head{name}.png';original=backup/path.name
        if not original.exists():shutil.copy2(path,original)
        meta=path.with_suffix('.png.meta');meta_before=hashlib.sha256(meta.read_bytes()).hexdigest()
        dst=OUT/path.name
        current=hashlib.sha256(path.read_bytes()).digest()
        previous=hashlib.sha256(dst.read_bytes()).digest() if dst.exists() else None
        avatar=prepare(name,original)
        assert avatar.size==(150,150) and avatar.mode=='RGBA'
        if args.install:
            # Capture the previous preview before writing the revision, so
            # an explicitly requested refinement can update its own output.
            if current.hex()!=installed.get(path.name) and current not in (hashlib.sha256(original.read_bytes()).digest(),previous):
                raise RuntimeError('Portrait changed since backup; preserve user edit: '+str(path))
        avatar.save(dst)
        if args.install:
            if path.read_bytes()!=dst.read_bytes():shutil.copy2(dst,path)
            installed[path.name]=hashlib.sha256(dst.read_bytes()).hexdigest()
        assert hashlib.sha256(meta.read_bytes()).hexdigest()==meta_before
        report[path.name]={'size':[150,150],'image_sha256':hashlib.sha256(dst.read_bytes()).hexdigest(),'meta_sha256':meta_before,'installed':args.install}
        x=(i%3)*220+35;y=(i//3)*230+30;sheet.paste(avatar,(x,y),avatar)
        draw.text(((i%3)*220+20,(i//3)*230+195),name,fill='white')
    sheet.save(OUT/'after.png');(OUT/'validation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    if args.install:manifest.write_text(json.dumps(installed,indent=2),encoding='utf-8')
    print('Prepared six 150x150 transparent head-only avatars; Sprite metadata preserved. Installed:',args.install)

if __name__=='__main__':main()

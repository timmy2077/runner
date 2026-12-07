"""Remove reflected color bands from the new SchoolSet only; preserve alpha and asset identity."""
from pathlib import Path
import argparse,hashlib,json,zipfile
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-school-matte'
SET=ROOT/'outputs/childhood-school-set'
ART=ROOT/'Assets/Art/Obstacles/Childhood/SchoolSet'
parser=argparse.ArgumentParser();parser.add_argument('--apply',action='store_true');args=parser.parse_args()
FONT=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),22)
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def preview(items,path,cols=6,width=1680,ch=330):
    out=Image.new('RGB',(width,((len(items)+cols-1)//cols)*ch),'#FFF4DF');d=ImageDraw.Draw(out);cw=width//cols
    for n,(name,path_or_image) in enumerate(items):
        im=path_or_image.copy() if isinstance(path_or_image,Image.Image) else Image.open(path_or_image).convert('RGBA')
        im.thumbnail((cw-30,ch-65),Image.Resampling.LANCZOS);x,y=n%cols,n//cols
        out.paste(im,(x*cw+(cw-im.width)//2,y*ch+(ch-65-im.height)//2),im)
        d.text((x*cw+cw//2,(y+1)*ch-29),name,font=FONT,fill='#493327',anchor='mm')
    out.save(path)
def matte(image,name):
    original=np.array(image);out=original.copy();hsv=np.array(image.convert('HSV')).astype(float)
    h,s,v=[hsv[:,:,i] for i in range(3)];rgb=original[:,:,:3].astype(float)
    # Keep hand-drawn dark contour/creases exactly. No alpha, resizing, warping or regeneration.
    contour=(v<=108)|((rgb[:,:,0]<137)&(rgb[:,:,1]<94)&(rgb[:,:,2]<74))
    eligible=(original[:,:,3]>0)&~contour
    family=np.zeros(h.shape,dtype=int)
    for k,(lo,hi) in enumerate(((0,14),(14,31),(31,55),(55,115),(115,137),(137,177),(177,220),(220,246),(246,256)),1):
        family[(h>=lo)&(h<hi)]=k
    family[family==9]=1
    family[s<100]=0 # Separate ivory paper/netting from orange wood, including softly shaded rims.
    if name=='午餐盒':family[(s<150)&(v>160)]=0 # Ivory latch is a separate material, not orange plastic.
    palette=[]
    for group in range(9):
        region=eligible&(family==group)
        if region.sum()<5:continue
        # A material has a matte base and, when present, one darker face. Bright stripes
        # and their gradients merge into the same base; hue families keep natural colors.
        samples=region&(original[:,:,3]>=242)
        if samples.sum()<5:samples=region
        split=np.quantile(v[samples],.58)*.71
        for shade,mask in [('shadow',region&(v<split)),('base',region&(v>=split))]:
            if mask.sum()<3:continue
            stable=mask&samples
            if stable.sum()<3:stable=mask
            color=np.rint(np.median(rgb[stable],axis=0)).astype('uint8')
            out[:,:,:3][mask]=color
            palette.append({'family':group,'face':shade,'rgb':color.tolist(),'pixels':int(mask.sum())})
    cleaned=np.array(Image.fromarray(out).filter(ImageFilter.MedianFilter(3)))
    out[:,:,:3][eligible]=cleaned[:,:,:3][eligible]
    if name=='沙坑木框_平台':
        material=Image.new('L',image.size);d=ImageDraw.Draw(material);w,h=image.size
        d.polygon([(round(w*.157),round(h*.175)),(round(w*.846),round(h*.175)),(round(w*.901),round(h*.428)),(round(w*.098),round(h*.428))],fill=255)
        fill=np.array(material)>0
        out[:,:,:3][fill&eligible]=[237,197,105] # Sand remains sand; do not merge it with the wood frame.
    assert np.array_equal(original[:,:,3],out[:,:,3])
    assert np.array_equal(original[:,:,:3][contour],out[:,:,:3][contour])
    return Image.fromarray(out),palette

WORK.mkdir(exist_ok=True)
if not args.apply:
    assert not (WORK/'validation.txt').exists(),'Already installed; preserve later manual edits.'
    (WORK/'Before').mkdir(exist_ok=True);(WORK/'Prepared').mkdir(exist_ok=True)
    manifest=json.loads((SET/'manifest.json').read_text(encoding='utf-8'))
    plan={'scope':'Only 24 new Childhood/SchoolSet sprites','items':[],'preservedHashes':{}}
    for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps'):
        for p in (ROOT/folder).rglob('*'):
            if p.is_file():plan['preservedHashes'][str(p.relative_to(ROOT))]=sha(p)
    for item in manifest['sprites']:
        p=ROOT/item['file'];before=WORK/'Before'/p.name
        if before.exists():assert before.read_bytes()==p.read_bytes(),'Source changed after preview.'
        else:before.write_bytes(p.read_bytes())
        updated,palette=matte(Image.open(before).convert('RGBA'),item['name']);target=WORK/'Prepared'/p.name;updated.save(target)
        plan['items'].append({'name':item['name'],'path':item['file'],'size':list(updated.size),'beforeHash':sha(p),'afterHash':sha(target),'palette':palette})
    (WORK/'plan.json').write_bytes(json.dumps(plan,ensure_ascii=False,indent=2).encode('utf-8'))
    preview([(i['name'],WORK/'Before'/(i['name']+'.png')) for i in plan['items']],WORK/'Before-overview.png')
    preview([(i['name'],WORK/'Prepared'/(i['name']+'.png')) for i in plan['items']],WORK/'After-overview.png')
    preview([(i['name'],WORK/'Prepared'/(i['name']+'.png')) for i in plan['items'][:12]],WORK/'After-first12.png')
    print('Prepared 24 matte variants for review; project assets unchanged.')
else:
    assert not (WORK/'validation.txt').exists(),'Already installed; preserve later manual edits.'
    plan=json.loads((WORK/'plan.json').read_text(encoding='utf-8'))
    for p,digest in plan['preservedHashes'].items():assert sha(ROOT/p)==digest,p
    for i in plan['items']:
        before=Image.open(ROOT/i['path']).convert('RGBA');after=Image.open(WORK/'Prepared'/(i['name']+'.png')).convert('RGBA')
        assert sha(WORK/'Prepared'/(i['name']+'.png'))==i['afterHash']
        assert before.size==after.size==tuple(i['size']) and np.array_equal(np.array(before)[:,:,3],np.array(after)[:,:,3])
    for i in plan['items']:
        p=ROOT/i['path'];p.write_bytes((WORK/'Prepared'/p.name).read_bytes());(SET/'Prepared'/p.name).write_bytes(p.read_bytes())
    changed={i['path'] for i in plan['items']}
    for p,digest in plan['preservedHashes'].items():
        if p not in changed:assert sha(ROOT/p)==digest,p
    manifest=json.loads((SET/'manifest.json').read_text(encoding='utf-8'))
    for item,i in zip(manifest['sprites'],plan['items']):
        assert item['name']==i['name'];item['generationSha256']=item['sha256'];item['sha256']=i['afterHash']
        item['matteRevision']={'tool':'Tools/Matte-ChildhoodSchoolSprites.py','beforeHash':i['beforeHash'],'alphaAndGeometryUnchanged':True}
        manifest['installedHashes'][i['path']]=i['afterHash']
    (SET/'manifest.json').write_bytes(json.dumps(manifest,ensure_ascii=False,indent=2).encode('utf-8'))
    images=[(i['name'],ROOT/i['path']) for i in plan['items']]
    preview(images,SET/'ChildhoodSchool-24-overview.png')
    for b in range(3):preview(images[b*8:b*8+8],SET/f'Batch-{b+1:02}-overview.png',4,1280,370)
    with zipfile.ZipFile(SET/'童年校园素材24种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for item in manifest['sprites']:z.write(ROOT/item['file'],item['name']+'.png')
        z.write(SET/'manifest.json','manifest.json')
    (WORK/'validation.txt').write_bytes(b'PASS: 24 SchoolSet PNGs made matte; exact alpha, dimensions and dark outlines preserved; all metadata, GUIDs, prefabs, maps and earlier obstacle images unchanged. No runtime or collision changes.\n')
    print('PASS: 24 new SchoolSet sprites updated; all other assets and geometry preserved; previews and image ZIP refreshed.')

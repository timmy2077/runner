"""Prepare six action props. --install copies only new assets after isolated Unity QA."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse,hashlib,json,re,uuid
import numpy as np
root=Path(__file__).resolve().parents[1]
out=root/'outputs/childhood-action-obstacles'
dest='Assets/Art/Obstacles/Childhood/ActionObstacles'
prefabs='Assets/Prefabs/Obstacles/Childhood'
parser=argparse.ArgumentParser();parser.add_argument('--install',action='store_true');args=parser.parse_args()
if args.install:
    plan=json.loads((out/'plan.json').read_text(encoding='utf-8'))
    assert 'CHILDHOOD ACTION OBSTACLES PASSED' in (out/'validation.txt').read_text(encoding='utf-8')
    qa=root/'Logs/JourneyValidation/StageMapCleanupQA'
    targets=[]
    for folder in (dest,prefabs):
        source=qa/folder
        for path in sorted(source.rglob('*')):
            if path.is_file(): targets.append((path,root/path.relative_to(qa)))
        targets.append((Path(str(source)+'.meta'),Path(str(root/folder)+'.meta')))
    parent_meta=root/'Assets/Prefabs/Obstacles.meta'
    if not parent_meta.exists():targets.append((qa/'Assets/Prefabs/Obstacles.meta',parent_meta))
    assert len(list((qa/dest).glob('*.png')))==6
    assert len(list((qa/prefabs).rglob('*.prefab')))==12
    for source,target in targets:
        assert source.exists(),source
        assert not target.exists(),f'Preserve existing asset: {target}'
    for path,digest in plan['existingHashes'].items():
        assert hashlib.sha256((root/path).read_bytes()).hexdigest()==digest,path
    for source,target in targets:
        target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(source.read_bytes())
    for path,digest in plan['existingHashes'].items():
        assert hashlib.sha256((root/path).read_bytes()).hexdigest()==digest,path
    (out/'installed-files.json').write_text(json.dumps({str(t.relative_to(root)):hashlib.sha256(t.read_bytes()).hexdigest()
           for _,t in targets},ensure_ascii=False,indent=2),encoding='utf-8')
    print('Installed six PNGs and twelve lane-specific prefabs; previous assets unchanged.');raise SystemExit

assert not (root/dest).exists() and not (root/prefabs).exists(),'Preserve existing assets.'
prepared=out/'Prepared';prepared.mkdir(exist_ok=True)
sheet=Image.open(out/'GameplayObstacles.generated.png').convert('RGBA')
slide_sheet=Image.open(out/'SlideObstacles.generated.png').convert('RGBA')
names=['低横杆_滑铲','长课桌_滑铲','晾衣架_滑铲','长木箱_平台','矮柜_平台','体操垫_平台']
ids=['LowBeam','ActivityTable','Clothesline','LongCrate','LowCabinet','GymMats']
# Reviewed underside / front lip pixels in the generated source; no painted pixel resampling.
surface_y=[430,420,500,735,737,736]
# Natural material colors requested by the user; preserve outlines and existing shading.
palettes=[('D4C4A0','6A7274','78907A'),('7A5135','6E7475','BB9367'),
          ('D7CCB5','85907E','B28A54'),('68706C',None,'B18A5D'),
          ('BCAA89','77867A','BA966A'),('70886D','A3A69A','D0C1A1')]
def natural_colors(pixels,palette):
    hsv=np.array(Image.fromarray(pixels).convert('HSV'));h,s,v=hsv[:,:,0],hsv[:,:,1],hsv[:,:,2]
    masks=[(((h<18)|(h>240))&(s>65)&(v>95),205),
           ((h>=118)&(h<=175)&(s>60)&(v>90),180),
           ((h>=18)&(h<48)&(s>65)&(v>115),225)]
    for (mask,reference),color in zip(masks,palette):
        if color is None:continue
        target=np.array([int(color[k:k+2],16) for k in (0,2,4)])
        shade=np.clip(v.astype(float)/reference,.64,1.13)
        pixels[:,:,:3][mask]=np.clip(target[None,:]*shade[mask,None],0,255).astype('uint8')
    return pixels
template=(root/'Assets/Art/Obstacles/Childhood/书.png.meta').read_text(encoding='utf-8-sig')
plan={'model':'gpt-image-2.5-flare','artFolder':dest,'prefabFolder':prefabs,'items':[],
      'existingHashes':{str(p.relative_to(root)):hashlib.sha256(p.read_bytes()).hexdigest()
                       for folder in ('Assets/Art/Obstacles/Childhood','Assets/Prefabs/StageMaps/Childhood')
                       for p in (root/folder).rglob('*') if p.is_file()}}
preview=Image.new('RGB',(1500,860),'#FFF4DF');draw=ImageDraw.Draw(preview)
font=ImageFont.truetype(str(root/'Assets/Fronts/MISANS-NORMAL.TTF'),27)
for i,name in enumerate(names):
    x,y=i%3,i//3
    region=(x*512,0 if i<3 else 512,(x+1)*512,1024)
    pixels=np.array((slide_sheet if i<3 else sheet).crop(region));a=pixels[:,:,3].copy();a[a<12]=0;a[a>=242]=255
    pixels[:,:,3]=a;pixels[a==0,:3]=0;cell=Image.fromarray(pixels);bbox=cell.getchannel('A').getbbox()
    assert bbox and bbox[0]>0 and bbox[1]>0 and bbox[2]<512 and bbox[3]<cell.height,(name,bbox)
    cell=Image.fromarray(natural_colors(pixels,palettes[i]))
    trimmed=cell.crop(bbox);sprite=Image.new('RGBA',(trimmed.width+8,trimmed.height+8));sprite.alpha_composite(trimmed,(4,4))
    path=prepared/(name+'.png');sprite.save(path)
    meta=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
    meta=re.sub(r'  spriteID: .*','  spriteID: '+uuid.uuid4().hex,meta)
    for key,value in [('spritePivot','{x: 0.5, y: 0}'),('spritePixelsToUnits','100'),('spriteMeshType','1')]:
        meta=re.sub(r'  '+key+r': .*','  '+key+': '+value,meta)
    meta=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',meta)
    path.with_suffix('.png.meta').write_text(meta,encoding='utf-8')
    surface=(bbox[3]-(surface_y[i]-region[1]))/trimmed.height
    plan['items'].append({'name':name,'id':ids[i],'slide':i<3,'path':dest+'/'+path.name,
                          'pixelWidth':sprite.width,'pixelHeight':sprite.height,'bodyWidth':trimmed.width,'bodyHeight':trimmed.height,
                          'surfaceFraction':surface,'sourceRegion':region,'trimBounds':bbox,
                          'palette':list(palettes[i]),'source':'SlideObstacles.generated.png' if i<3 else 'GameplayObstacles.generated.png'})
    thumb=sprite.copy();thumb.thumbnail((450,330),Image.Resampling.LANCZOS)
    preview.paste(thumb,(x*500+250-thumb.width//2,y*430+185-thumb.height//2),thumb)
    draw.text((x*500+250,y*430+389),name,font=font,fill='#493327',anchor='mm')
preview.save(out/'GameplayObstacles-overview.png')
(out/'plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
print('Prepared six complete transparent sprites and reviewed surface lines; source hashes saved.')

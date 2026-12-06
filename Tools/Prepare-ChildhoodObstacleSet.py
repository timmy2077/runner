"""Split the approved nine-prop AI sheet; never overwrite existing project sprites."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
import re, uuid, json, zipfile

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-obstacle-set'
DEST=ROOT/'Assets/Art/Obstacles/Childhood'
SOURCE=WORK/'ChildhoodObstacles.generated.png'
NAMES=['书包','课桌','跳绳','足球','秋千','低单杠','水洼','树根','小猫']
sheet=Image.open(SOURCE).convert('RGBA')
template=(DEST/'书.png.meta').read_text(encoding='utf-8-sig')
manifest={'model':'gpt-image-2.5-flare','source':str(SOURCE.relative_to(ROOT)),
          'requestedSize':[1536,1536],'actualSize':list(sheet.size),'sprites':[]}
preview=Image.new('RGB',(1200,1110),'#FFF4DF')
draw=ImageDraw.Draw(preview)
font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),28)
for index,name in enumerate(NAMES):
    x,y=index%3,index//3
    region=(round(x*sheet.width/3),round(y*sheet.height/3),round((x+1)*sheet.width/3),round((y+1)*sheet.height/3))
    pixels=np.array(sheet.crop(region))
    alpha=pixels[:,:,3].astype(np.float32)
    alpha[alpha<12]=0
    alpha[alpha>=242]=255
    pixels[:,:,3]=np.clip(np.rint(alpha),0,255).astype(np.uint8)
    pixels[pixels[:,:,3]==0,:3]=0
    sprite=Image.fromarray(pixels)
    bounds=sprite.getchannel('A').getbbox()
    assert bounds and bounds[0]>0 and bounds[1]>0 and bounds[2]<sprite.width and bounds[3]<sprite.height, f'{name}: inspect cell clipping'
    sprite=sprite.crop(bounds)
    padded=Image.new('RGBA',(sprite.width+8,sprite.height+8))
    padded.alpha_composite(sprite,(4,4))
    target=DEST/(name+'.png')
    if target.exists(): raise FileExistsError(f'Preserve existing sprite: {target}')
    padded.save(target)
    meta=target.with_suffix('.png.meta')
    if meta.exists(): raise FileExistsError(f'Preserve existing metadata: {meta}')
    text=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
    text=re.sub(r'  spriteID: .*','  spriteID: '+uuid.uuid4().hex,text)
    text=re.sub(r'  spritePivot: .*','  spritePivot: {x: 0.5, y: 0}',text)
    text=re.sub(r'  spritePixelsToUnits: .*','  spritePixelsToUnits: 100',text)
    text=re.sub(r'  spriteMeshType: .*','  spriteMeshType: 1',text)
    text=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',text)
    meta.write_text(text,encoding='utf-8')
    arr=np.array(padded)
    assert arr[:,:,3].min()==0 and arr[:,:,3].max()==255
    assert not np.any(arr[[0,-1],:,3]) and not np.any(arr[:,[0,-1],3])
    manifest['sprites'].append({'name':name,'path':str(target.relative_to(ROOT)),
                                'size':list(padded.size),'sourceRegion':region,'trimBounds':bounds})
    thumb=padded.copy();thumb.thumbnail((345,292),Image.Resampling.LANCZOS)
    preview.paste(thumb,(x*400+200-thumb.width//2,y*370+170-thumb.height//2),thumb)
    draw.text((x*400+200,y*370+325),name,font=font,fill='#493327',anchor='mm')
    print(f'{name}: {padded.width} x {padded.height}, RGBA Single Sprite')
preview.save(WORK/'ChildhoodObstacles-overview.png')
(WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
with zipfile.ZipFile(WORK/'童年障碍素材_九件套.zip','w',zipfile.ZIP_DEFLATED) as z:
    for name in NAMES: z.write(DEST/(name+'.png'),name+'.png')
    z.write(WORK/'manifest.json','manifest.json')
print('PASS: nine independent transparent sprites, padded anti-aliased edges, original files preserved.')

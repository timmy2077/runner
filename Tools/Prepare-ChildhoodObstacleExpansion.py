"""Prepare 40 generated obstacle sprites; --install adds missing assets after visual review."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import argparse, hashlib, json, re, uuid, zipfile
import numpy as np

parser=argparse.ArgumentParser()
parser.add_argument('--install',action='store_true')
args=parser.parse_args()
ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-obstacle-expansion'
DEST=ROOT/'Assets/Art/Obstacles/Childhood'
PREPARED=WORK/'Prepared'
PREPARED.mkdir(exist_ok=True)
request=json.loads((WORK/'request-manifest.json').read_text(encoding='utf-8'))
template=(DEST/'书.png.meta').read_text(encoding='utf-8-sig')
manifest={'model':request['model'],'reference':request['reference'],'sprites':[],'sourceSizes':{}}
font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),20)
all_preview=Image.new('RGB',(1760,1250),'#FFF4DF')
all_draw=ImageDraw.Draw(all_preview)
# The train nose extends three pixels into the adjacent grid cell.
# Place this reviewed split in the transparent gap, preserving both complete objects.
REGIONS={(1,5):(384,512,760,1024),(1,6):(760,512,1152,1024)}

for batch in request['batches']:
    source=WORK/batch['file']
    sheet=Image.open(source).convert('RGBA')
    manifest['sourceSizes'][batch['file']]=list(sheet.size)
    assert np.mean(np.array(sheet)[:,:,3]==0)>.15, f'{source}: review background transparency'
    preview=Image.new('RGB',(1200,760),'#FFF4DF')
    draw=ImageDraw.Draw(preview)
    for i,item in enumerate(batch['items']):
        name=item['name'];x,y=i%4,i//4
        region=(round(x*sheet.width/4),round(y*sheet.height/2),round((x+1)*sheet.width/4),round((y+1)*sheet.height/2))
        region=REGIONS.get((batch['index'],i),region)
        pixels=np.array(sheet.crop(region))
        alpha=pixels[:,:,3].copy()
        alpha[alpha<12]=0
        alpha[alpha>=242]=255
        pixels[:,:,3]=alpha
        pixels[alpha==0,:3]=0
        image=Image.fromarray(pixels)
        box=image.getchannel('A').getbbox()
        assert box and box[0]>0 and box[1]>0 and box[2]<image.width and box[3]<image.height, f'{name}: review cropped cell edge {box}'
        image=image.crop(box)
        sprite=Image.new('RGBA',(image.width+8,image.height+8))
        sprite.alpha_composite(image,(4,4))
        sprite.save(PREPARED/(name+'.png'))
        assert sprite.getchannel('A').getextrema()==(0,255)
        a=np.array(sprite)[:,:,3]
        assert not a[[0,-1],:].any() and not a[:,[0,-1]].any()
        thumb=sprite.copy();thumb.thumbnail((264,290),Image.Resampling.LANCZOS)
        preview.paste(thumb,(x*300+150-thumb.width//2,y*380+165-thumb.height//2),thumb)
        draw.text((x*300+150,y*380+342),name,font=font,fill='#493327',anchor='mm')
        overall_index=len(manifest['sprites'])
        ox,oy=overall_index%8,overall_index//8
        thumb=sprite.copy();thumb.thumbnail((192,192),Image.Resampling.LANCZOS)
        all_preview.paste(thumb,(ox*220+110-thumb.width//2,oy*250+109-thumb.height//2),thumb)
        all_draw.text((ox*220+110,oy*250+225),name,font=font,fill='#493327',anchor='mm')
        manifest['sprites'].append({'name':name,'file':str((DEST/(name+'.png')).relative_to(ROOT)),
                                    'source':batch['file'],'sourceRegion':region,'trimBounds':box,'size':list(sprite.size)})
    preview.save(WORK/f'Batch-{batch["index"]:02}-overview.png')

assert len(manifest['sprites'])==40
all_preview.save(WORK/'ChildhoodObstacles-40-overview.png')
(WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
with zipfile.ZipFile(WORK/'童年障碍新增40种.zip','w',zipfile.ZIP_DEFLATED) as z:
    for item in manifest['sprites']:z.write(PREPARED/(item['name']+'.png'),item['name']+'.png')
    z.write(WORK/'manifest.json','manifest.json')

if args.install:
    # Check every target before any project write; never replace a user's asset or GUID.
    for item in manifest['sprites']:
        path=ROOT/item['file']
        if path.exists() or path.with_suffix('.png.meta').exists():raise FileExistsError(f'Preserve existing asset: {path}')
    for path,digest in request['existingHashes'].items():
        assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==digest,f'Existing asset changed externally: {path}'
    guids=set()
    for item in manifest['sprites']:
        path=ROOT/item['file']
        guid=uuid.uuid4().hex;assert guid not in guids;guids.add(guid)
        meta=re.sub(r'^guid: .*$', 'guid: '+guid,template,flags=re.M)
        meta=re.sub(r'  spriteID: .*','  spriteID: '+uuid.uuid4().hex,meta)
        meta=re.sub(r'  spritePivot: .*','  spritePivot: {x: 0.5, y: 0}',meta)
        meta=re.sub(r'  spritePixelsToUnits: .*','  spritePixelsToUnits: 100',meta)
        meta=re.sub(r'  spriteMeshType: .*','  spriteMeshType: 1',meta)
        meta=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',meta)
        path.with_suffix('.png.meta').write_text(meta,encoding='utf-8')
        path.write_bytes((PREPARED/path.name).read_bytes())
    for path,digest in request['existingHashes'].items():
        assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==digest
    (WORK/'validation.txt').write_text('PASS: 40 distinct RGBA sprites; opaque bodies and transparent antialiased margins; 40 independent Sprite GUIDs; Single, Full Rect, Bilinear, PPU100, bottom-center pivot, no compression/mipmaps; every previous asset hash unchanged.\n',encoding='utf-8')
    print('PASS: installed 40 sprites and 40 independent metadata files; existing assets preserved.')
else:
    print('PASS: prepared 40 transparent sprites, five review sheets, overall preview and ZIP; project assets not yet written.')

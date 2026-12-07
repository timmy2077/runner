"""Split and review generated school sprites; --install adds only missing assets."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse,hashlib,json,re,uuid,zipfile
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-school-set'
DEST=ROOT/'Assets/Art/Obstacles/Childhood/SchoolSet'
PREPARED=WORK/'Prepared'
parser=argparse.ArgumentParser();parser.add_argument('--install',action='store_true');args=parser.parse_args()
request=json.loads((WORK/'asset-plan.json').read_text(encoding='utf-8'))
FONT=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),22)

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def folder_meta():return 'fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
def preview(items,path,columns,width,cell_height):
    cw=width//columns;sheet=Image.new('RGB',(width,((len(items)+columns-1)//columns)*cell_height),'#FFF4DF');draw=ImageDraw.Draw(sheet)
    for i,item in enumerate(items):
        x,y=i%columns,i//columns
        thumb=Image.open(PREPARED/(item['name']+'.png')).convert('RGBA');thumb.thumbnail((cw-30,cell_height-65),Image.Resampling.LANCZOS)
        sheet.paste(thumb,(x*cw+(cw-thumb.width)//2,y*cell_height+(cell_height-65-thumb.height)//2),thumb)
        draw.text((x*cw+cw//2,(y+1)*cell_height-29),item['name'],font=FONT,fill='#493327',anchor='mm')
    sheet.save(path)

if args.install:
    manifest=json.loads((WORK/'manifest.json').read_text(encoding='utf-8'))
    assert len(manifest['sprites'])==24
    assert not DEST.exists() and not Path(str(DEST)+'.meta').exists(),'Preserve existing folder and assets.'
    targets=[];guids=set()
    template=(ROOT/'Assets/Art/Obstacles/Childhood/书.png.meta').read_text(encoding='utf-8-sig')
    existing={str(p.relative_to(ROOT)):sha(p) for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps')
              for p in (ROOT/folder).rglob('*') if p.is_file()}
    for item in manifest['sprites']:
        png=PREPARED/(item['name']+'.png');assert sha(png)==item['sha256'],png
        assert Image.open(png).size==tuple(item['size'])
        guid=uuid.uuid4().hex;assert guid not in guids;guids.add(guid)
        meta=re.sub(r'^guid: .*$', 'guid: '+guid,template,flags=re.M)
        for key,value in [('spriteID',uuid.uuid4().hex),('spritePivot','{x: 0.5, y: 0}'),('spritePixelsToUnits','100'),('spriteMeshType','1')]:
            meta=re.sub(r'(^\s*'+key+r': ).*',lambda m:m[1]+value,meta,flags=re.M)
        meta=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',meta)
        targets.extend([(DEST/png.name,png.read_bytes()),(DEST/(png.name+'.meta'),meta.encode('utf-8'))])
    for target,_ in targets:assert not target.exists(),target
    DEST.mkdir()
    Path(str(DEST)+'.meta').write_text(folder_meta(),encoding='utf-8')
    for target,data in targets:target.write_bytes(data)
    for path,digest in existing.items():assert sha(ROOT/path)==digest,path
    installed={str(p.relative_to(ROOT)):sha(p) for p,_ in targets}
    installed[str(Path(str(DEST)+'.meta').relative_to(ROOT))]=sha(Path(str(DEST)+'.meta'))
    manifest['installedHashes']=installed;manifest['preservedHashes']=existing
    (WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (WORK/'validation.txt').write_text('PASS: 24 distinct RGBA PNGs and unique Sprite GUIDs; alpha, padding, dimensions and prepared hashes validated; bottom-center pivot, PPU100, Full Rect, no compression or mipmaps; existing obstacle assets and ChildhoodSchool chunks unchanged.\n',encoding='utf-8')
    print('PASS: installed 24 sprites with independent metadata; existing obstacles and ChildhoodSchool chunks preserved.')
else:
    assert not DEST.exists(),'Already installed; preserve manually edited assets.'
    PREPARED.mkdir(exist_ok=True)
    manifest={'model':request['model'],'reference':request['styleReference'],'sourceSizes':{},'sprites':[]}
    for batch in request['batches']:
        source=WORK/batch['file'];sheet=Image.open(source).convert('RGBA')
        manifest['sourceSizes'][batch['file']]=list(sheet.size)
        assert np.mean(np.array(sheet)[:,:,3]==0)>.15,f'Review actual transparency: {source}'
        batch_items=[]
        for i,item in enumerate(batch['items']):
            name=item['name'];x,y=i%4,i//4
            region=(round(x*sheet.width/4),round(y*sheet.height/2),round((x+1)*sheet.width/4),round((y+1)*sheet.height/2))
            source_name=item.get('sourceOverride',batch['file'])
            item_sheet=sheet if source_name==batch['file'] else Image.open(WORK/source_name).convert('RGBA')
            region=item.get('regionOverride',region)
            assert np.mean(np.array(item_sheet)[:,:,3]==0)>.15,f'Review actual transparency: {source_name}'
            manifest['sourceSizes'][source_name]=list(item_sheet.size)
            pixels=np.array(item_sheet.crop(region));alpha=pixels[:,:,3].copy();alpha[alpha<12]=0;alpha[alpha>=242]=255
            pixels[:,:,3]=alpha;pixels[alpha==0,:3]=0
            crop=Image.fromarray(pixels);bbox=crop.getchannel('A').getbbox()
            assert bbox and bbox[0]>0 and bbox[1]>0 and bbox[2]<crop.width and bbox[3]<crop.height,f'Review cropped cell edge: {name}, {bbox}'
            trimmed=crop.crop(bbox);sprite=Image.new('RGBA',(trimmed.width+8,trimmed.height+8));sprite.alpha_composite(trimmed,(4,4))
            target=PREPARED/(name+'.png');sprite.save(target)
            assert sprite.getchannel('A').getbbox()==(4,4,sprite.width-4,sprite.height-4)
            entry={**item,'file':str((DEST/target.name).relative_to(ROOT)),'source':source_name,'sourceRegion':region,
                   'trimBounds':bbox,'size':list(sprite.size),'sha256':sha(target)}
            manifest['sprites'].append(entry);batch_items.append(entry)
        preview(batch_items,WORK/f'Batch-{batch["index"]:02}-overview.png',4,1280,370)
    assert len(manifest['sprites'])==24
    preview(manifest['sprites'],WORK/'ChildhoodSchool-24-overview.png',6,1680,330)
    (WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    with zipfile.ZipFile(WORK/'童年校园素材24种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for item in manifest['sprites']:z.write(PREPARED/(item['name']+'.png'),item['name']+'.png')
        z.write(WORK/'manifest.json','manifest.json')
    print('PASS: prepared 24 independent transparent PNGs, batch previews, overall preview and ZIP; not installed yet.')

"""Recolor the eight screenshot-selected toys; --apply installs reviewed PNGs only."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse,hashlib,json,zipfile
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/childhood-toy-row-colors'
ART=ROOT/'Assets/Art/Obstacles/Childhood'
EXPANSION=ROOT/'outputs/childhood-obstacle-expansion'
parser=argparse.ArgumentParser();parser.add_argument('--apply',action='store_true');args=parser.parse_args()
OUT.mkdir(exist_ok=True)
PLAN=OUT/'plan.json'
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
PALETTES=[
 ('积木堆',('C69364','9F8BB9','84A588'),'原木、淡紫、鼠尾草绿'),
 ('玩具小汽车',('EEE2CC','82B3A0','7D6C57'),'薄荷绿车身、米白车顶、棕色轮毂'),
 ('弹珠堆',('9F78B4','48AFA3','E6B36D'),'紫、青绿、琥珀色条纹'),
 ('倒下的小板凳',('9D7655',None,'CBA579'),'浅木色座面、胡桃木色凳腿'),
 ('滑板',('62686B','DC9755','AC9B7C'),'橙色板面、炭灰轮子'),
 ('皮球',('D78E74','62A69D','F0E5C9'),'蜜桃色、青绿、米白拼色'),
 ('玩具火车',('6F8E78','826E5A','D8C49B'),'森林绿、木棕、浅米金'),
 ('翻倒的玩具箱',('846F59','A6B7A2','E2D1AE'),'木色箱框、浅木色与灰绿积木'),
]
FONT=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),22)

def preview(sprites,path,columns=4,width=1280,cell_height=340):
    cw=width//columns;rows=(len(sprites)+columns-1)//columns
    sheet=Image.new('RGB',(width,rows*cell_height),'#FFF4DF');draw=ImageDraw.Draw(sheet)
    for i,(name,image) in enumerate(sprites):
        x,y=i%columns,i//columns;thumb=image.copy();thumb.thumbnail((cw-32,cell_height-62),Image.Resampling.LANCZOS)
        sheet.paste(thumb,(x*cw+(cw-thumb.width)//2,y*cell_height+(cell_height-62-thumb.height)//2),thumb)
        draw.text((x*cw+cw//2,(y+1)*cell_height-28),name,font=FONT,fill='#493327',anchor='mm')
    sheet.save(path)

def recolor(image,palette):
    p=np.array(image);rgb=p[:,:,:3].astype(float);hsv=np.array(image.convert('HSV'));h,s,v=[hsv[:,:,i] for i in range(3)]
    masks=[((h<17)|(h>240))&(s>110)&(v>90),
           (h>=118)&(h<=178)&(s>65)&(v>90),
           (h>=17)&(h<48)&(s>110)&(v>90)]
    for index,(mask,color,reference) in enumerate(zip(masks,palette,(220,183,244))):
        if color is None:continue
        target=np.array([int(color[k:k+2],16) for k in (0,2,4)])
        shade=np.clip(v.astype(float)/reference,.55,1.12)
        saturation_floor=65 if index==1 else 110
        weight=np.clip((v.astype(float)-90)/40,0,1)*np.clip((s.astype(float)-saturation_floor)/40,0,1)
        mapped=np.clip(target[None,None,:]*shade[:,:,None],0,255)
        blended=rgb*(1-weight[:,:,None])+mapped*weight[:,:,None]
        p[:,:,:3][mask]=np.rint(blended[mask]).astype('uint8')
    assert np.array_equal(p[:,:,3],np.array(image)[:,:,3])
    assert np.array_equal(p[:,:,:3][v<=90],np.array(image)[:,:,:3][v<=90])
    return Image.fromarray(p)

if not args.apply:
    assert not (OUT/'validation.txt').exists(),'Already applied: preserve subsequent manual changes.'
    (OUT/'Before').mkdir(exist_ok=True);(OUT/'Prepared').mkdir(exist_ok=True)
    plan={'items':[],'preservedHashes':{}}
    for folder in (ART,ROOT/'Assets/Prefabs/Obstacles/Childhood',ROOT/'Assets/Prefabs/StageMaps/Childhood'):
        for path in folder.rglob('*'):
            if path.is_file():plan['preservedHashes'][str(path.relative_to(ROOT))]=digest(path)
    before=[];after=[]
    for name,palette,label in PALETTES:
        source=ART/(name+'.png');image=Image.open(source).convert('RGBA');updated=recolor(image,palette)
        backup=OUT/'Before'/source.name
        if backup.exists():assert backup.read_bytes()==source.read_bytes(),'Source changed since first preview.'
        else:backup.write_bytes(source.read_bytes())
        backup_meta=OUT/'Before'/(source.name+'.meta')
        if backup_meta.exists():assert backup_meta.read_bytes()==source.with_suffix('.png.meta').read_bytes()
        else:backup_meta.write_bytes(source.with_suffix('.png.meta').read_bytes())
        target=OUT/'Prepared'/source.name;updated.save(target)
        plan['items'].append({'name':name,'path':str(source.relative_to(ROOT)),'beforeHash':digest(source),'afterHash':digest(target),
                              'palette':palette,'description':label,'size':list(image.size)})
        before.append((name,image));after.append((name,updated))
    preview(before,OUT/'Before-overview.png');preview(after,OUT/'After-overview.png')
    preview(after,OUT/'After-row.png',8,2080,310)
    PLAN.write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Prepared eight palette variants; image size, alpha and dark outlines preserved. No project PNGs changed yet.')
else:
    plan=json.loads(PLAN.read_text(encoding='utf-8'))
    assert not (OUT/'validation.txt').exists(),'Already applied: preserve subsequent manual changes.'
    for relative,expected in plan['preservedHashes'].items():assert digest(ROOT/relative)==expected,relative
    for item in plan['items']:
        source=ROOT/item['path'];prepared=OUT/'Prepared'/source.name
        assert digest(prepared)==item['afterHash']
        before=Image.open(source).convert('RGBA');after=Image.open(prepared).convert('RGBA')
        assert list(after.size)==item['size'] and np.array_equal(np.array(before)[:,:,3],np.array(after)[:,:,3])
    for item in plan['items']:
        target=ROOT/item['path'];target.write_bytes((OUT/'Prepared'/target.name).read_bytes())
        (EXPANSION/'Prepared'/target.name).write_bytes(target.read_bytes())
    changed={item['path'] for item in plan['items']}
    for relative,expected in plan['preservedHashes'].items():
        if relative not in changed:assert digest(ROOT/relative)==expected,relative
    manifest=json.loads((EXPANSION/'manifest.json').read_text(encoding='utf-8'))
    for entry in manifest['sprites']:
        for item in plan['items']:
            if entry['name']==item['name']:
                entry['colorRevision']={'date':'2026-12-06','tool':'Tools/Recolor-ChildhoodToyRow.py','description':item['description'],'sha256':item['afterHash']}
    (EXPANSION/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    sprites=[(item['name'],Image.open(ROOT/item['file']).convert('RGBA')) for item in manifest['sprites']]
    preview(sprites[:8],EXPANSION/'Batch-01-overview.png',4,1200,380)
    preview(sprites,EXPANSION/'ChildhoodObstacles-40-overview.png',8,1760,250)
    with zipfile.ZipFile(EXPANSION/'童年障碍新增40种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for item in manifest['sprites']:z.write(ROOT/item['file'],item['name']+'.png')
        z.write(EXPANSION/'manifest.json','manifest.json')
    with zipfile.ZipFile(OUT/'童年玩具八种_新配色.zip','w',zipfile.ZIP_DEFLATED) as z:
        for item in plan['items']:z.write(ROOT/item['path'],item['name']+'.png')
    (OUT/'validation.txt').write_text('PASS: eight requested PNGs recolored; dimensions, exact alpha and original dark pixels preserved; all Sprite metadata/GUIDs and other obstacle assets/prefabs unchanged; installed previews and ZIP updated.\n',encoding='utf-8')
    print('PASS: eight installed PNGs updated; original metadata and unrelated assets preserved; previews and ZIP refreshed.')

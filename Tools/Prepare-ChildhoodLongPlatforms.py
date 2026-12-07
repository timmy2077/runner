"""Add four 12-unit platform sprites without stretching their end caps or replacing short variants."""
from pathlib import Path
import argparse,hashlib,json,re,uuid
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-long-platforms'
ART=ROOT/'Assets/Art/Obstacles/Childhood/SchoolSet'
parser=argparse.ArgumentParser();parser.add_argument('--install',action='store_true');args=parser.parse_args()
WORK.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
specs=[('公园长椅','ParkBench',49),('校园小舞台','SchoolStage',53),('沙坑木框','Sandpit',60),('体育跳箱','VaultingBox',77)]
if not args.install:
    assert not (WORK/'installed.json').exists(),'Already installed; preserve later changes.'
    (WORK/'Prepared').mkdir(exist_ok=True)
    plan={'artFolder':'Assets/Art/Obstacles/Childhood/SchoolSet','prefabFolder':'Assets/Prefabs/Obstacles/Childhood/SchoolSet','items':[],'preservedHashes':{}}
    for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps'):
        for p in (ROOT/folder).rglob('*'):
            if p.is_file():plan['preservedHashes'][str(p.relative_to(ROOT))]=sha(p)
    overview=Image.new('RGB',(1600,960),'#FFF4DF');draw=ImageDraw.Draw(overview)
    font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),25)
    for n,(name,id,line) in enumerate(specs):
        source=ART/(name+'_平台.png');im=Image.open(source).convert('RGBA');body=im.crop((4,4,im.width-4,im.height-4))
        wanted=round(body.width*12/4.35);left=round(body.width*.35);right=round(body.width*.65)
        result=Image.new('RGBA',(wanted+8,body.height+8))
        result.alpha_composite(body.crop((0,0,left,body.height)),(4,4))
        # Only repeat the flat middle strip. Legs, rounded corners and perspective ends stay intact.
        middle_width=wanted-left-(body.width-right)
        strip=body.crop((body.width//2-2,0,body.width//2+2,body.height))
        repeated=Image.new('RGBA',(middle_width,body.height))
        for x in range(0,middle_width,strip.width):repeated.paste(strip,(x,0))
        result.alpha_composite(repeated,(4+left,4));result.alpha_composite(body.crop((right,0,body.width,body.height)),(4+left+middle_width,4))
        assert result.getchannel('A').getbbox()==(4,4,result.width-4,result.height-4)
        path=WORK/'Prepared'/(name+'_长平台.png');result.save(path)
        item={'name':name+'_长平台','id':'Long'+id,'slide':False,'path':str((ART/path.name).relative_to(ROOT)).replace('\\','/'),
            'pixelWidth':result.width,'pixelHeight':result.height,'bodyWidth':wanted,'bodyHeight':body.height,
            'surfaceFraction':(im.height-4-line)/(im.height-8),'source':str(source.relative_to(ROOT)),
            'widthWorld':12,'colliderWidth':11.7,'colliderTop':.9,'middlePixelsAdded':wanted-body.width,'sha256':sha(path)}
        plan['items'].append(item)
        thumb=result.copy();thumb.thumbnail((1450,170),Image.Resampling.LANCZOS)
        overview.paste(thumb,((1600-thumb.width)//2,n*240+15),thumb)
        draw.text((800,n*240+215),name+'长平台 · 12 世界单位',font=font,fill='#493327',anchor='mm')
    (WORK/'plan.json').write_bytes(json.dumps(plan,ensure_ascii=False,indent=2).encode('utf-8'));overview.save(WORK/'LongPlatforms-overview.png')
    print('Prepared four long matte platform sprites; end caps and short variants retained.')
else:
    plan=json.loads((WORK/'plan.json').read_text(encoding='utf-8'))
    assert not (WORK/'installed.json').exists(),'Already installed.'
    for p,d in plan['preservedHashes'].items():assert sha(ROOT/p)==d,p
    targets=[]
    for i in plan['items']:
        p=ROOT/i['path'];source=WORK/'Prepared'/p.name;assert sha(source)==i['sha256']
        meta=Path(str(ROOT/i['source'])+'.meta').read_text(encoding='utf-8-sig')
        meta=re.sub(r'^guid: .*$',lambda m:'guid: '+uuid.uuid4().hex,meta,flags=re.M)
        meta=re.sub(r'(^\s*spriteID: ).*',lambda m:m[1]+uuid.uuid4().hex,meta,flags=re.M)
        targets.extend([(p,source.read_bytes()),(Path(str(p)+'.meta'),meta.encode('utf-8'))])
    for p,_ in targets:assert not p.exists(),p
    for p,data in targets:p.write_bytes(data)
    for p,d in plan['preservedHashes'].items():assert sha(ROOT/p)==d,p
    (WORK/'installed.json').write_bytes(json.dumps({str(p.relative_to(ROOT)):sha(p) for p,_ in targets},ensure_ascii=False,indent=2).encode('utf-8'))
    print('Installed four NEW long sprites and unique metadata; all previous images/prefabs/maps preserved.')

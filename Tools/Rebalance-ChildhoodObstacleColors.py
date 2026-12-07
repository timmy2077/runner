"""Rebalance the previously recolored toys/action props; keep alpha, metadata and geometry."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse,hashlib,json,zipfile
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/childhood-balanced-colors'
EXP=ROOT/'outputs/childhood-obstacle-expansion'
ACTION=ROOT/'outputs/childhood-action-obstacles'
ART=ROOT/'Assets/Art/Obstacles/Childhood'
parser=argparse.ArgumentParser();parser.add_argument('--apply',action='store_true');args=parser.parse_args()
FONT=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),22)
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def preview(items,path,cols=4,width=1280,ch=330):
    cw=width//cols;im=Image.new('RGB',(width,((len(items)+cols-1)//cols)*ch),'#FFF4DF');draw=ImageDraw.Draw(im)
    for i,item in enumerate(items):
        x,y=i%cols,i//cols;sprite=Image.open(item['image']).convert('RGBA');sprite.thumbnail((cw-32,ch-64),Image.Resampling.LANCZOS)
        im.paste(sprite,(x*cw+(cw-sprite.width)//2,y*ch+(ch-64-sprite.height)//2),sprite)
        draw.text((x*cw+cw//2,(y+1)*ch-28),item['name'],font=FONT,fill='#493327',anchor='mm')
    im.save(path)
def map_colors(image,colors):
    a=np.array(image);original=a.copy();rgb=a[:,:,:3].astype(float);hsv=np.array(image.convert('HSV'));h,s,v=[hsv[:,:,i] for i in range(3)]
    masks=[((h<17)|(h>240))&(s>110)&(v>90),(h>=118)&(h<=178)&(s>65)&(v>90),(h>=17)&(h<48)&(s>110)&(v>90)]
    for i,(mask,color,reference) in enumerate(zip(masks,colors,(220,183,244))):
        if color is None:continue
        target=np.array([int(color[k:k+2],16) for k in (0,2,4)])
        shade=np.clip(v.astype(float)/reference,.55,1.12);sf=65 if i==1 else 110
        w=np.clip((v.astype(float)-90)/40,0,1)*np.clip((s.astype(float)-sf)/40,0,1)
        mapped=np.clip(target[None,None,:]*shade[:,:,None],0,255)
        a[:,:,:3][mask]=np.rint((rgb*(1-w[:,:,None])+mapped*w[:,:,None])[mask]).astype('uint8')
    assert np.array_equal(a[:,:,3],original[:,:,3])
    assert np.array_equal(a[:,:,:3][v<=90],original[:,:,:3][v<=90])
    return Image.fromarray(a)

TOYS=[
 ('积木堆',('DCA343','4D82BA','C86A57'),'金黄、蓝色、砖红积木'),
 ('玩具小汽车',('C85443','E7B044','50555B'),'暖黄车身、红色车顶、炭灰轮毂'),
 ('弹珠堆',('CA6557','588DBB','A184BC'),'红、蓝、紫色条纹'),
 ('倒下的小板凳',None,'保留原木色座面与胡桃木色凳腿'),
 ('滑板',None,'保留橙色板面与炭灰轮子'),
 ('皮球',('E56C54','4F8DBA','FFF1D6'),'红、蓝、奶油白拼色'),
 ('玩具火车',('487958','C15A48','50555B'),'常见绿色玩具车头、红色车厢、深灰轮子'),
 ('翻倒的玩具箱',('C65D4A','798EB8','CBA26B'),'木色箱体、砖红箱框、蓝色小积木'),
]
ACTIONS=[
 ('低横杆_滑铲',('E8DBC3','577EAD','D8A33F'),'金黄软横杆、蓝色支柱、米白绑带'),
 ('长课桌_滑铲',('927052','585D60','BD8B55'),'原木桌面、棕色桌沿、灰色桌腿'),
 ('晾衣架_滑铲',('D687A6','7998C3','B98E59'),'自然竹架、粉色与蓝色布'),
 ('长木箱_平台',None,'保留自然木色箱体与灰色包角'),
 ('矮柜_平台',('D7C5A0','8189A4','BA9265'),'浅木色台面、米色柜门、灰蓝框架'),
 ('体操垫_平台',('C65B4A','4E7EAD','E5D4AF'),'常见红色与蓝色运动软垫、米白绑带'),
]

if not args.apply:
    assert not (OUT/'validation.txt').exists(),'Already applied; preserve later edits.'
    OUT.mkdir(exist_ok=True);(OUT/'Before').mkdir(exist_ok=True);(OUT/'Prepared').mkdir(exist_ok=True)
    previous=json.loads((ROOT/'outputs/childhood-toy-row-colors/plan.json').read_text(encoding='utf-8'))
    action_plan=json.loads((ACTION/'plan.json').read_text(encoding='utf-8'))
    action_hashes=json.loads((ACTION/'installed-files.json').read_text(encoding='utf-8'))
    expected={entry['name']:entry['afterHash'] for entry in previous['items']}
    plan={'date':'2026-12-07','items':[],'preservedHashes':{}}
    for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps'):
        for path in (ROOT/folder).rglob('*'):
            if path.is_file():plan['preservedHashes'][str(path.relative_to(ROOT))]=sha(path)
    for group,specs in [('toys',TOYS),('actions',ACTIONS)]:
        for name,colors,label in specs:
            target=(ART if group=='toys' else ART/'ActionObstacles')/(name+'.png')
            key=str(target.relative_to(ROOT));current=Image.open(target).convert('RGBA')
            wanted=expected[name] if group=='toys' else action_hashes[key]
            assert sha(target)==wanted,f'Source changed since previous delivery; preserve manual edit: {target}'
            if colors is None:result=current.copy()
            else:
                if group=='toys':original=Image.open(ROOT/'outputs/childhood-toy-row-colors/Before'/target.name).convert('RGBA')
                else:
                    spec=next(i for i in action_plan['items'] if i['name']==name)
                    source=Image.open(ACTION/spec['source']).convert('RGBA').crop(tuple(spec['sourceRegion']))
                    pixels=np.array(source);alpha=pixels[:,:,3].copy();alpha[alpha<12]=0;alpha[alpha>=242]=255
                    pixels[:,:,3]=alpha;pixels[alpha==0,:3]=0
                    cut=Image.fromarray(pixels).crop(tuple(spec['trimBounds']))
                    original=Image.new('RGBA',(cut.width+8,cut.height+8));original.alpha_composite(cut,(4,4))
                assert original.size==current.size and np.array_equal(np.array(original)[:,:,3],np.array(current)[:,:,3])
                result=map_colors(original,colors)
            backup=OUT/'Before'/target.name
            if backup.exists():assert backup.read_bytes()==target.read_bytes()
            else:backup.write_bytes(target.read_bytes())
            prepared=OUT/'Prepared'/target.name
            if colors is None:prepared.write_bytes(target.read_bytes())
            else:result.save(prepared)
            plan['items'].append({'name':name,'group':group,'path':key,'palette':colors,'description':label,'size':list(current.size),
                                  'beforeHash':sha(target),'afterHash':sha(prepared),'changed':sha(target)!=sha(prepared)})
    (OUT/'plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
    for group in ('toys','actions'):
        items=[{**i,'image':str(OUT/'Prepared'/(i['name']+'.png'))} for i in plan['items'] if i['group']==group]
        preview(items,OUT/(group+'-overview.png'),4 if group=='toys' else 3,1280,350)
    preview([{**i,'image':str(OUT/'Prepared'/(i['name']+'.png'))} for i in plan['items']],OUT/'Childhood-balanced-overview.png')
    print('Prepared 14 reviewed props: 11 recolored, 3 natural/orange designs retained. No project PNGs changed yet.')
else:
    plan=json.loads((OUT/'plan.json').read_text(encoding='utf-8'));assert not (OUT/'validation.txt').exists(),'Already applied.'
    for path,digest in plan['preservedHashes'].items():assert sha(ROOT/path)==digest,path
    for item in plan['items']:
        prepared=OUT/'Prepared'/(item['name']+'.png');current=Image.open(ROOT/item['path']).convert('RGBA');updated=Image.open(prepared).convert('RGBA')
        assert sha(prepared)==item['afterHash'] and current.size==updated.size==tuple(item['size'])
        assert np.array_equal(np.array(current)[:,:,3],np.array(updated)[:,:,3])
    for item in plan['items']:
        target=ROOT/item['path']
        if item['changed']:target.write_bytes((OUT/'Prepared'/target.name).read_bytes())
        prepared=(EXP if item['group']=='toys' else ACTION)/'Prepared'/target.name
        prepared.write_bytes(target.read_bytes())
    changed={i['path'] for i in plan['items'] if i['changed']}
    for path,digest in plan['preservedHashes'].items():
        if path not in changed:assert sha(ROOT/path)==digest,path
    manifest=json.loads((EXP/'manifest.json').read_text(encoding='utf-8'))
    for entry in manifest['sprites']:
        revised=next((i for i in plan['items'] if i['group']=='toys' and i['name']==entry['name']),None)
        if revised:entry['colorRevision']={'date':plan['date'],'tool':'Tools/Rebalance-ChildhoodObstacleColors.py','description':revised['description'],'sha256':revised['afterHash']}
    (EXP/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    all40=[{**i,'image':str(ROOT/i['file'])} for i in manifest['sprites']]
    preview(all40[:8],EXP/'Batch-01-overview.png',4,1200,380)
    preview(all40,EXP/'ChildhoodObstacles-40-overview.png',8,1760,250)
    with zipfile.ZipFile(EXP/'童年障碍新增40种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for i in manifest['sprites']:z.write(ROOT/i['file'],i['name']+'.png')
        z.write(EXP/'manifest.json','manifest.json')
    ap=json.loads((ACTION/'plan.json').read_text(encoding='utf-8'))
    for entry in ap['items']:
        revised=next(i for i in plan['items'] if i['group']=='actions' and i['name']==entry['name'])
        entry['colorRevision']={'date':plan['date'],'tool':'Tools/Rebalance-ChildhoodObstacleColors.py','description':revised['description'],'sha256':revised['afterHash']}
    (ACTION/'plan.json').write_text(json.dumps(ap,ensure_ascii=False,indent=2),encoding='utf-8')
    action_items=[{**i,'image':str(ROOT/i['path'])} for i in plan['items'] if i['group']=='actions']
    preview(action_items,ACTION/'GameplayObstacles-overview.png',3,1500,430)
    hashes=json.loads((ACTION/'installed-files.json').read_text(encoding='utf-8'))
    for i in action_items:hashes[i['path']]=sha(ROOT/i['path'])
    (ACTION/'installed-files.json').write_text(json.dumps(hashes,ensure_ascii=False,indent=2),encoding='utf-8')
    with zipfile.ZipFile(OUT/'童年期配色调整14种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for i in plan['items']:z.write(ROOT/i['path'],i['name']+'.png')
        z.write(OUT/'plan.json','plan.json')
    (OUT/'validation.txt').write_text('PASS: 14 designs reviewed, 11 PNGs recolored; exact alpha and dimensions preserved; all metadata/GUIDs, prefab collision/layout, other Childhood PNGs and all Infancy assets unchanged; canonical previews and ZIP updated.\n',encoding='utf-8')
    print('PASS: applied 11 RGB-only image changes; metadata, geometry and unrelated assets unchanged; canonical previews updated.')

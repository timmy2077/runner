"""Explicit first-time preparation and additive installation of eight campus sprites."""
from pathlib import Path
import argparse, hashlib, json, re, uuid, zipfile
from PIL import Image, ImageDraw, ImageFont
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/adolescence-campus-supplement'
REL=Path('Assets/Art/Obstacles/Adolescence')
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
MODEL='gpt-image-2.5-sunburst'
ITEMS=[
    ('掀盖下水道口_坑洞','OpenManhole','坑洞','one uncovered round campus manhole: an oval dark charcoal opening flush with a narrow muted-grey iron rim, its round iron lid tilted open beside the RIGHT edge, a simple radial pattern on the lid, deep opening remains fully visible; no tall masonry cylinder','铁灰、深棕'),
    ('缺盖排水沟_坑洞','UncoveredDrain','坑洞','one short rectangular campus storm-drain opening with its centre grate MISSING, narrow off-white concrete rim flush to pavement, dark empty cavity, one small surviving dark-grey grate section at the far RIGHT end; no pipes or long trench extending out of the cell','混凝土灰、深灰'),
    ('操场破损凹坑_坑洞','TrackPothole','坑洞','one wide irregular shallow collapse in a red rubber school running track, thin jagged brick-red torn rubber edge surrounding a dark brown recessed centre, tiny integral sand-colored aggregate visible only along the broken INNER rim; no separate stones or ground patch','砖红、土棕'),
    ('塌陷地砖坑_坑洞','CollapsedPavers','坑洞','one modest campus pavement sinkhole with three cracked warm-grey paving slabs leaning inward along the edges, thin irregular polygonal rim and deep dark-brown centre, the entire damage confined to a compact isolated horizontal footprint; no large square background tile','暖灰、深棕'),
    ('校园自行车_移动','CampusBicycle','移动物件','one riderless ordinary school commuter bicycle in LEFT-facing clean side profile, front wheel and handlebars on LEFT, matte muted blue frame, black tires, brown saddle, small grey rear rack, complete two wheels level with each other, transparent wheel spokes and frame gaps; no kickstand, rider, luggage or background','灰蓝、黑、棕'),
    ('校园滑板_移动','CampusSkateboard','移动物件','one riderless ordinary skateboard in LEFT-facing side profile, flat maple wooden deck with gently upturned ends, muted purple top grip area, small dark-grey trucks and four terracotta wheels, a little top surface visible, all wheels and deck complete; no graphics or rider','原木、紫、陶红'),
    ('图书馆推书车_移动','LibraryBookCart','移动物件','one compact library book trolley shown from its long side, matte sage-green metal frame, three shelves holding upright navy burgundy mustard and cream books, a simple pushing handle at the RIGHT and two fully visible grey caster wheels level at the bottom, readable leftward-moving silhouette; no person or readable text','灰绿、多色书脊'),
    ('体育器材球车_移动','SportsBallTrolley','移动物件','one wheeled school sports-equipment ball trolley in side view, orange metal tube frame and grey mesh basket holding two orange basketballs and one cream volleyball, pushing handle at the RIGHT, four small black caster wheels with the two near wheels fully visible; compact complete silhouette, no people or loose balls','橙、灰铁、米白'),
]

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def prompts():
    WORK.mkdir(parents=True,exist_ok=True)
    assert not (WORK/'asset-plan.json').exists(),'Keep existing plan and generation results.'
    base='''Create FOUR complete isolated 2D game sprites matching the attached reference drawing STYLE only. They are extra assets for the ADOLESCENT HIGH-SCHOOL stage of a Chinese side-scrolling runner. Chunky rounded cartoon forms, clear dark-brown hand-drawn contour, clean SOLID matte colors, minimal hard-edged secondary color shapes. No glossy reflections, lighting gradients, shine streaks, white sticker borders, white halos, glow, grain, labels, letters, characters or arrows. TRUE TRANSPARENT ALPHA background, no checkerboard illustration, no ground plane, no cast shadow, no scene or rectangular backdrop. Do not draw the reference books.\nEXACT GRID: TWO equal columns by TWO equal rows, 1536x1024 canvas, each cell 768x512. ONE complete sprite per cell, ordered top-left, top-right, bottom-left, bottom-right. Every part including lids, wheels and handles stays at least 32 pixels inside its cell. No dividers, numbering, overlapping or extra objects.\n'''
    plan=dict(model=MODEL,reference='Assets/Art/Obstacles/Childhood/书.png',batches=[])
    for index,start in enumerate((0,4),1):
        items=[dict(name=n,id=i,category=c,description=d,colors=color) for n,i,c,d,color in ITEMS[start:start+4]]
        text=base
        if index==1:
            text+='''CAMERA AND HOLES: All four are HORIZONTAL ground openings seen from an elevated side-view camera, like flattened ovals or receding shallow rectangles with their long axes running left-to-right. This is decorative ground-hole ART, not a protruding rock or box. Dark interiors must be OPAQUE solid dark brown/charcoal to read as depth; only the space OUTSIDE the damage/rim is transparent. Keep rims thin and flush, not raised platforms. No grass, surrounding pavement rectangle, road, barrier tape, cones, warning signs or disconnected debris.\n'''
        else:
            text+='''CAMERA AND MOVEMENT: Elevated side profile suitable for left-to-right side-scrolling. Vehicles and carts are oriented LEFT, presenting their broad long sides, NOT facing toward the camera or diagonally away into depth. They are clean STILL SPRITES with wheels and bodies intact, no motion blur, speed lines, riders, ground or exhaust. Wheel centres have truly transparent gaps where appropriate.\n'''
        for i,item in enumerate(items,1):text+=f'Cell {i}: {item["description"]}.\n'
        (WORK/f'prompt-{index:02}.txt').write_text(text,encoding='utf-8')
        plan['batches'].append(dict(index=index,file=f'Batch-{index:02}.generated.png',items=items))
    (WORK/'asset-plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Prepared 4 campus holes and 4 moving-prop prompts, without submitting images.')

def prepare():
    assert not (WORK/'installation.json').exists(),'Already installed; do not overwrite subsequent sprite edits with the original sheets.'
    plan=json.loads((WORK/'asset-plan.json').read_text(encoding='utf-8'))
    prepared=WORK/'Prepared';prepared.mkdir(exist_ok=True);entries=[]
    for batch in plan['batches']:
        sheet=Image.open(WORK/batch['file']).convert('RGBA')
        assert np.mean(np.asarray(sheet)[:,:,3]==0)>.15,'No real transparent background.'
        for i,item in enumerate(batch['items']):
            x,y=i%2,i//2;region=(round(x*sheet.width/2),round(y*sheet.height/2),round((x+1)*sheet.width/2),round((y+1)*sheet.height/2))
            pixels=np.array(sheet.crop(region));alpha=pixels[:,:,3].copy();alpha[alpha<12]=0;alpha[alpha>=242]=255
            pixels[:,:,3]=alpha;pixels[alpha==0,:3]=0
            cell=Image.fromarray(pixels);box=cell.getchannel('A').getbbox()
            assert box and box[0]>0 and box[1]>0 and box[2]<cell.width and box[3]<cell.height,f'Clipped cell: {item["name"]}'
            trim=cell.crop(box);trim.thumbnail((760,760),Image.Resampling.LANCZOS)
            sprite=Image.new('RGBA',(trim.width+8,trim.height+8));sprite.alpha_composite(trim,(4,4))
            target=prepared/(item['name']+'.png');sprite.save(target)
            entries.append(dict(**item,file=(REL/target.name).as_posix(),size=list(sprite.size),sha256=sha(target),source=batch['file'],sourceRegion=region))
    assert len(entries)==8
    manifest=dict(model=MODEL,sprites=entries)
    (WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),23)
    preview=Image.new('RGB',(1600,800),'#FFF4DF');draw=ImageDraw.Draw(preview)
    for i,item in enumerate(entries):
        x,y=i%4*400,i//4*400;thumb=Image.open(prepared/(item['name']+'.png'));thumb.thumbnail((365,310),Image.Resampling.LANCZOS)
        preview.paste(thumb,(x+(400-thumb.width)//2,y+15+(310-thumb.height)//2),thumb)
        draw.text((x+200,y+360),item['name'],font=font,fill='#493327',anchor='mm')
    preview.save(WORK/'CampusSupplement-8-overview.png')
    with zipfile.ZipFile(WORK/'少年期校园补充8种.zip','w',zipfile.ZIP_DEFLATED) as z:
        for item in entries:z.write(prepared/(item['name']+'.png'),item['name']+'.png')
        z.write(WORK/'manifest.json','manifest.json')
    print('Prepared 8 true-alpha cropped sprites, overview and ZIP for visual review.')

def install():
    assert not (WORK/'installation.json').exists(),'Already installed. Preserve subsequent edits.'
    manifest=json.loads((WORK/'manifest.json').read_text(encoding='utf-8'))
    projects=[ROOT]+([QA] if QA.exists() else [])
    assert all((p/REL).is_dir() for p in projects),'Expected existing adolescent asset directories.'
    targets=[]
    template=(ROOT/'Assets/Art/Obstacles/Adolescence/满载书包.png.meta').read_text(encoding='utf-8-sig')
    for item in manifest['sprites']:
        source=WORK/'Prepared'/(item['name']+'.png');assert sha(source)==item['sha256']
        meta=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
        meta=re.sub(r'(^\s*spriteID: ).*',lambda m:m[1]+uuid.uuid4().hex,meta,flags=re.M)
        for project in projects:
            targets.extend([(project/item['file'],source.read_bytes()),(project/(item['file']+'.meta'),meta.encode('utf-8'))])
    for path,_ in targets:assert not path.exists(),f'Never overwrite existing asset: {path}'
    before={str(path):sha(path) for project in projects for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps') for path in (project/folder).rglob('*') if path.is_file()}
    for path,data in targets:path.write_bytes(data)
    for path,digest in before.items():assert sha(Path(path))==digest,f'Existing asset changed: {path}'
    for item in manifest['sprites']:
        im=Image.open(ROOT/item['file']);assert im.mode=='RGBA' and list(im.size)==item['size'] and max(im.size)<=768
        assert im.getchannel('A').getbbox()==(4,4,im.width-4,im.height-4)
        for project in projects:assert sha(project/item['file'])==item['sha256']
    (WORK/'installation.json').write_text(json.dumps(dict(installed={str(p.relative_to(ROOT)):sha(p) for p,_ in targets},preserved=before),ensure_ascii=False,indent=2),encoding='utf-8')
    (WORK/'validation.txt').write_text('PASS: 8 new transparent sprites, 4 campus holes + 4 mobile objects; complete grid cells, dimensions, four-pixel padding and image hashes verified. Additive installation to formal and active QA projects. Existing obstacle art, obstacle prefabs and stage-map prefabs unchanged. Artwork only; movement and hole collisions not configured.\n',encoding='utf-8')
    print('Installed 8 NEW sprites into formal and active QA; all existing obstacle and map assets preserved.')

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=('prompts','prepare','install'));args=parser.parse_args()
    {'prompts':prompts,'prepare':prepare,'install':install}[args.action]()

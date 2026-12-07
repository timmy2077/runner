"""Prepare, slice and explicitly install 20 new adolescent obstacle sprites; never overwrite assets."""
from pathlib import Path
import argparse, hashlib, json, re, uuid, zipfile
from PIL import Image, ImageDraw, ImageFont
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / 'outputs/adolescence-obstacle-set'
DEST = ROOT / 'Assets/Art/Obstacles/Adolescence'
MODEL = 'gpt-image-2.5-sunburst'
REFERENCE = 'Assets/Art/Obstacles/Childhood/书.png'
ITEMS = [
    ('满载书包', 'SchoolBackpack', '普通障碍', 'one upright navy-blue secondary-school backpack, tan zipper tabs, thick bulging pockets, no hanging loose straps', '藏蓝、棕黄'),
    ('竖立教辅书', 'StudyBooks', '普通障碍', 'three thick closed exam-preparation books standing upright together, varied heights, purple green and burnt-orange covers, blank spines', '紫、绿、橙'),
    ('捆扎试卷堆', 'ExamPaperBundle', '普通障碍', 'a substantial squat bundle of ivory exam papers tied with dull-red string, uneven paper edges, a few simple dark ink lines but NO readable letters or numbers', '米白、暗红'),
    ('篮球球筐', 'BasketballCart', '普通障碍', 'one low grey metal mesh sports basket holding three orange basketballs, squat compact basket, no tall handle', '灰铁、橙'),
    ('校园垃圾桶', 'CampusBin', '普通障碍', 'a closed forest-green school outdoor trash bin with a simple hinged lid and two small charcoal wheels, no writing or logo', '深绿、炭灰'),
    ('收纳纸箱', 'StorageBoxes', '普通障碍', 'two chunky taped cardboard archive boxes stacked with a small offset, natural kraft brown, closed lids, no labels', '牛皮纸棕'),
    ('社团音箱', 'ClubSpeaker', '普通障碍', 'a squat black school music-club amplifier with two large round speaker grilles, dark-grey frame, muted orange corner caps, no controls sticking up', '炭黑、暗橙'),
    ('校园路锥', 'CampusCone', '普通障碍', 'one sturdy orange traffic cone with one cream-white band and a broad dark rubber base, rounded cartoon silhouette', '橙、米白、深灰'),
    ('卷起体操垫', 'RolledGymMat', '普通障碍', 'one tightly rolled violet gymnastics mat standing upright on its circular end, visible thick spiral at the top, secured with one beige strap', '紫、米色'),
    ('乐器硬盒', 'InstrumentCase', '普通障碍', 'one closed deep-burgundy violin hard case resting upright at a slight tilt on its wide end, small tan handle and brass latches, NO instrument outside', '酒红、黄铜'),
    ('校园花盆', 'CampusPlanter', '普通障碍', 'one squat terracotta flowerpot with a compact rounded leafy green shrub, visible small soil patch, no flowers or trailing stems', '陶土橙、叶绿'),
    ('折叠公告牌', 'NoticeBoard', '普通障碍', 'a compact A-frame school noticeboard, honey-brown wooden frame and a blank deep-blue panel, feet close together, no lettering or chalk', '木棕、深蓝'),
    ('课桌通道_滑铲', 'ClassDesk', '滑铲障碍', 'a single classroom desk with honey-brown wooden top and grey metal legs, the desktop runs steeply into screen depth; empty below desktop, NO drawer, chair or low brace', '木棕、灰铁'),
    ('田径跨栏_滑铲', 'AthleticsHurdle', '滑铲障碍', 'one athletics training hurdle with a matte off-white overhead bar with two small red blocks, blue steel feet only at depth ends; fully open below the bar, no low rail', '米白、红、蓝'),
    ('校门横杆_滑铲', 'SchoolBarrier', '滑铲障碍', 'a lowered school gate barrier: a matte orange-and-cream horizontal beam spanning into screen depth between two short dark-grey supports at the depth ends, no gate panels, fully transparent below the beam', '橙、米白、深灰'),
    ('车棚通道_滑铲', 'BicycleCanopy', '滑铲障碍', 'one small campus bicycle-shelter canopy, muted leaf-green shallow roof and honey-brown posts only at the near and far depth ends, completely empty under the roof, NO bicycles, no back wall or braces', '叶绿、木棕'),
    ('木质讲台_平台', 'WoodPodium', '可跑平台', 'a very low wide wooden classroom podium, continuous flat honey-brown top with dark-brown front panel, squat horizontal rectangle, no lectern, no step or object above it', '蜂蜜木色、深棕'),
    ('体育看台_平台', 'SportsBleacher', '可跑平台', 'a very low wide solid concrete sports bleacher block, uninterrupted flat muted-brick-red top, off-white concrete front, NO seats, rails or extra upper step', '砖红、米白'),
    ('器材箱_平台', 'EquipmentChest', '可跑平台', 'a broad very low closed school sports-equipment chest with a completely flat uninterrupted navy-blue lid, dusty-blue front and small silver latches below the top, no protruding handles', '藏蓝、灰蓝、银灰'),
    ('低矮书柜_平台', 'LowBookCabinet', '可跑平台', 'a very low wide honey-wood classroom book cabinet with a continuous flat empty top and three shallow compartments of colorful book spines BELOW the top surface, no text', '木棕、多色书脊'),
]

def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def folder_meta(): return f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'

def prompts():
    WORK.mkdir(parents=True, exist_ok=True)
    assert not (WORK / 'asset-plan.json').exists(), 'Keep existing task plan and generation outputs.'
    base = '''Create independent transparent PNG obstacle sprites for the ADOLESCENT high-school stage of a 2D side-scrolling runner. The attached book image is ONLY a drawing-style reference: crisp chunky dark-brown slightly hand-drawn contour, rounded cartoon proportions, matte flat material colors, very sparse hard-edged secondary color areas. Keep each object's familiar real-world colors. No gradient shading, reflections, glossy highlights, shiny streaks, glows, grain, white sticker outline, ground shadow, ground tile, scene, frame, labels, letters, logos, characters or decorative particles. TRUE transparent alpha everywhere outside the objects and in their holes. All objects are self-contained and have a consistent elevated side-view camera. Each complete object must stay inside its own cell with at least 28 pixels transparent margin on all sides. Do not draw separators or the reference book itself.\n'''
    plan = dict(stage='Adolescence', model=MODEL, styleReference=REFERENCE, targetArtFolder=str(DEST.relative_to(ROOT)).replace('\\','/'), batches=[])
    for index, (start, end, cols, rows) in enumerate([(0,6,3,2),(6,12,3,2),(12,16,4,1),(16,20,2,2)], 1):
        items = [dict(name=n,id=i,category=c,description=d,colors=color) for n,i,c,d,color in ITEMS[start:end]]
        text = base + f'EXACT LAYOUT: {cols} equal columns by {rows} equal rows on a 1536x1024 canvas. EXACTLY {len(items)} distinct complete objects, one per cell, read left-to-right then top-to-bottom.\n'
        if index == 3:
            text += '''The SECOND attached reference specifies REQUIRED depth projection. All four obstacles must be tall narrow silhouettes, not wide front-facing arches: rear support up-left, front support down-right, overhead structure runs diagonally from upper-left to lower-right at about 55-65 degrees. Each fills about 300x750 pixels in its 384x1024 cell. The character runs horizontally left-to-right through the open central gap UNDER the overhead edge. Place all posts only at depth ends, never in the horizontal central passage. The underside at horizontal center must be about 45 percent of the total sprite height above its bottom. No floor bars, braces, legs or meshes blocking this gap. Match the second reference's orientation, NOT its subject.\n'''
        elif index == 4:
            text += '''All four platforms must be horizontal wide LOW shapes, about 3.5-4 times as wide as tall, with a continuous level top landing surface and slight top-plane depth visible. Long front edge faces the viewer. No upright objects, tall backrests or decorations on their tops.\n'''
        for i,item in enumerate(items,1): text += f'Cell {i}: {item["description"]}.\n'
        (WORK / f'prompt-{index:02}.txt').write_text(text,encoding='utf-8')
        plan['batches'].append(dict(index=index,file=f'Batch-{index:02}.generated.png',columns=cols,rows=rows,items=items))
    (WORK/'asset-plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Prepared 20 items: 12 normal, 4 slide-under, 4 platforms; no image request submitted.')

def prepare():
    plan=json.loads((WORK/'asset-plan.json').read_text(encoding='utf-8'))
    prepared=WORK/'Prepared'; prepared.mkdir(exist_ok=True)
    entries=[]
    for batch in plan['batches']:
        sheet=Image.open(WORK/batch['file']).convert('RGBA')
        assert np.mean(np.array(sheet)[:,:,3]==0)>.15, f'No real transparency: {batch["file"]}'
        cols,rows=batch['columns'],batch['rows']
        for i,item in enumerate(batch['items']):
            x,y=i%cols,i//cols
            region=(round(x*sheet.width/cols),round(y*sheet.height/rows),round((x+1)*sheet.width/cols),round((y+1)*sheet.height/rows))
            pixels=np.array(sheet.crop(region)); alpha=pixels[:,:,3].copy();alpha[alpha<12]=0;alpha[alpha>=242]=255
            pixels[:,:,3]=alpha;pixels[alpha==0,:3]=0
            cell=Image.fromarray(pixels); bbox=cell.getchannel('A').getbbox()
            assert bbox and bbox[0]>0 and bbox[1]>0 and bbox[2]<cell.width and bbox[3]<cell.height, f'Cell cut off: {item["name"]} {bbox}'
            trimmed=cell.crop(bbox)
            if max(trimmed.size)>760:
                trimmed.thumbnail((760,760),Image.Resampling.LANCZOS)
            sprite=Image.new('RGBA',(trimmed.width+8,trimmed.height+8));sprite.alpha_composite(trimmed,(4,4))
            target=prepared/(item['name']+'.png');sprite.save(target)
            entries.append(dict(**item,file=str((DEST/target.name).relative_to(ROOT)).replace('\\','/'),size=list(sprite.size),sha256=sha(target),source=batch['file'],sourceRegion=region))
    assert len(entries)==20 and len({e['id'] for e in entries})==20
    manifest=dict(model=plan['model'],reference=plan['styleReference'],sprites=entries)
    (WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),23)
    preview=Image.new('RGB',(1600,1440),'#FFF4DF');draw=ImageDraw.Draw(preview)
    for i,item in enumerate(entries):
        x,y=i%5*320,i//5*360
        thumb=Image.open(prepared/(item['name']+'.png'));thumb.thumbnail((280,285),Image.Resampling.LANCZOS)
        preview.paste(thumb,(x+(320-thumb.width)//2,y+10+(285-thumb.height)//2),thumb)
        draw.text((x+160,y+316),item['name'],font=font,fill='#493327',anchor='mm')
    preview.save(WORK/'Adolescence-20-overview.png')
    with zipfile.ZipFile(WORK/'少年期障碍素材20种.zip','w',zipfile.ZIP_DEFLATED) as archive:
        for entry in entries: archive.write(prepared/(entry['name']+'.png'),entry['name']+'.png')
        archive.write(WORK/'manifest.json','manifest.json')
    print('Prepared and checked 20 independent transparent PNGs, overview and ZIP.')

def install():
    manifest=json.loads((WORK/'manifest.json').read_text(encoding='utf-8'))
    assert not DEST.exists() and not Path(str(DEST)+'.meta').exists(), 'Never overwrite existing adolescent assets.'
    qa=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
    qa_dest=qa/DEST.relative_to(ROOT)
    if qa.exists(): assert not qa_dest.exists() and not Path(str(qa_dest)+'.meta').exists(), 'Preserve existing QA adolescent assets.'
    template=(ROOT/'Assets/Art/Obstacles/Childhood/书.png.meta').read_text(encoding='utf-8-sig')
    existing={str(p.relative_to(ROOT)):sha(p) for folder in ('Assets/Art/Obstacles','Assets/Prefabs/Obstacles','Assets/Prefabs/StageMaps') for p in (ROOT/folder).rglob('*') if p.is_file()}
    targets=[]
    for item in manifest['sprites']:
        png=WORK/'Prepared'/(item['name']+'.png');assert sha(png)==item['sha256']
        meta=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
        for key,value in [('spriteID',uuid.uuid4().hex),('spritePivot','{x: 0.5, y: 0}'),('spritePixelsToUnits','100'),('spriteMeshType','1'),('enableMipMap','0')]:
            meta=re.sub(r'(^\s*'+key+r': ).*',lambda m:m[1]+value,meta,flags=re.M)
        meta=re.sub(r'maxTextureSize: \d+','maxTextureSize: 1024',meta)
        meta=re.sub(r'textureCompression: \d+','textureCompression: 0',meta)
        targets.extend([(DEST/png.name,png.read_bytes()),(DEST/(png.name+'.meta'),meta.encode('utf-8'))])
    assert len(manifest['sprites'])==20
    DEST.mkdir();Path(str(DEST)+'.meta').write_text(folder_meta(),encoding='utf-8')
    for path,data in targets: assert not path.exists();path.write_bytes(data)
    for path,digest in existing.items():assert sha(ROOT/path)==digest, f'Existing asset changed: {path}'
    if qa.exists():
        qa_dest.mkdir()
        Path(str(qa_dest)+'.meta').write_bytes(Path(str(DEST)+'.meta').read_bytes())
        for path,data in targets: (qa_dest/path.name).write_bytes(data)
        for path,_ in targets: assert sha(path)==sha(qa_dest/path.name)
        manifest['syncedQA']='Logs/JourneyValidation/StageMapCleanupQA'
    manifest['installedHashes']={str(p.relative_to(ROOT)):sha(p) for p,_ in targets}
    (WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (WORK/'validation.txt').write_text('PASS: 20 distinct true-alpha sprites: 12 normal, 4 slide-under, 4 flat platforms; cropped dimensions, independent GUIDs, PPU100 bottom-center pivot, no compression/mipmaps; existing obstacles and stage prefabs unchanged.\n',encoding='utf-8')
    print('Installed 20 new adolescent sprites in formal and active QA projects; existing obstacle art and maps preserved.')

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=['prompts','prepare','install']);args=parser.parse_args()
    {'prompts':prompts,'prepare':prepare,'install':install}[args.action]()

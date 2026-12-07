"""Prepare supplied portraits and weapon icons, without generating or replacing art."""
from pathlib import Path
from PIL import Image, ImageFilter
import hashlib,json,re,uuid

ROOT=Path(__file__).resolve().parents[1]
SOURCE=Path('C:/Users/chensiman/Downloads/浮生游戏素材/卡组')
OUT=ROOT/'outputs/character-flashcards'
PREP=OUT/'Prepared'
ENTRIES=[
('ChildFrog','青蛙',1,'青蛙水枪','青蛙造型水枪','蹦蹦跳跳，快乐长大。'),
('ChildPupil','小学生',1,'纸飞机',None,'把小小心愿折进纸飞机。'),
('ChildHero','嘉豪',1,'玩具拳套',None,'披上披风，就有了勇气。'),
('TeenStudent','出生',2,'课本',None,'翻过这一页，再向前一步。'),
('TeenAthlete','体育生',2,'接力棒',None,'接过这一棒，跑向下一程。'),
('TeenRebel','小混混',2,'棒球棍',None,'桀骜的外表，藏着少年心事。'),
('YouthSuit','西装',3,'长柄雨伞',None,'穿过风雨，奔向自己的生活。'),
('YouthCourier','外卖员',3,'外卖保温箱','外卖','把每一份温热送到。'),
('YouthUntidy','邋遢男',3,'可乐瓶',None,'日子慢一点，也有滋味。'),
('MiddleWorker','工人',4,'扳手',None,'用双手，撑起平凡的日常。'),
('MiddleBelly','啤酒肚',4,'酒瓶',None,'忙碌过后，给自己歇口气。'),
('MiddleAngler','钓鱼佬',4,'钓鱼竿',None,'等一尾鱼，也等一阵清风。')]

def meta(template,limit):
    text=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
    text=re.sub(r'(?m)^(\s*maxTextureSize:) \d+',r'\g<1> '+str(limit),text)
    return text

def fit(source,size,padding=8):
    image=Image.open(source).convert('RGBA')
    # Only bound the visible silhouette; retain original colours and antialiased edges.
    alpha=image.getchannel('A')
    bounds=alpha.point(lambda v:255 if v>=32 else 0).getbbox()
    assert bounds, 'Empty supplied artwork'
    bounds=(max(0,bounds[0]-2),max(0,bounds[1]-2),min(image.width,bounds[2]+2),min(image.height,bounds[3]+2))
    crop=image.crop(bounds);crop.thumbnail((size[0]-padding*2,size[1]-padding*2),Image.Resampling.LANCZOS)
    canvas=Image.new('RGBA',size)
    canvas.alpha_composite(crop,((size[0]-crop.width)//2,(size[1]-crop.height)//2))
    return canvas

def main():
    assert not PREP.exists(), 'Prepared files exist; preserve prior output'
    portrait_template=(ROOT/'Assets/Resources/JourneyArt/RouteCharacterPreview.png.meta').read_text(encoding='utf-8-sig')
    icon_template=(ROOT/'Assets/Resources/JourneyUI/CardDeck/足球.png.meta').read_text(encoding='utf-8-sig')
    art=PREP/'Assets/Resources/JourneyUI/CardDeck/CharacterCards';art.mkdir(parents=True)
    manifest=[]
    for ident,name,stage,weapon,weapon_file,quote in ENTRIES:
        source=SOURCE/(name+'.png');target=art/(ident+'Portrait.png')
        fit(source,(584,1056)).save(target,optimize=True)
        Path(str(target)+'.meta').write_text(meta(portrait_template,2048),encoding='utf-8')
        weapon_path=None
        if weapon_file:
            weapon_source=SOURCE/(weapon_file+'.png')
            if ident=='ChildFrog':weapon_source=ROOT/'outputs/frog-water-gun/青蛙造型水枪_卡组尺寸256x256.png'
            weapon_target=art/(ident+'Weapon.png')
            fit(weapon_source,(256,256),4).save(weapon_target,optimize=True)
            Path(str(weapon_target)+'.meta').write_text(meta(icon_template,256),encoding='utf-8')
            weapon_path='Assets/Resources/JourneyUI/CardDeck/CharacterCards/'+weapon_target.name
        manifest.append(dict(id=ident,name='初中生' if name=='出生' else name,source=str(source),stage=stage,
            portrait='Assets/Resources/JourneyUI/CardDeck/CharacterCards/'+target.name,weapon=weapon,
            weaponSprite=weapon_path,quote=quote,sourceSize=list(Image.open(source).size),portraitSize=[584,1056],
            sourceSHA256=hashlib.sha256(source.read_bytes()).hexdigest()))
    (OUT/'cards.json').write_text(json.dumps({'cards':manifest},ensure_ascii=False,indent=2),encoding='utf-8')
    print('Prepared 12 portraits at existing portrait canvas size 584x1056 and two available weapon icons at 256x256.')

if __name__=='__main__':main()

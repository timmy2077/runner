"""Make three matte long sprites, revert our player edits, patch only Boss fill."""
from pathlib import Path
import hashlib,json,re,uuid,sys
from PIL import Image,ImageDraw
from importlib.machinery import SourceFileLoader
p=SourceFileLoader('healthprep',str(Path(__file__).with_name('Prepare-HUDHealthBars.py'))).load_module()
ROOT=p.ROOT
OUT=ROOT/'outputs/boss-long-health-bars'
HUD=ROOT/'Assets/Prefabs/UI/GameHUD.prefab'
assert not (OUT/'prepared.json').exists(), 'Already prepared; protect subsequent user edits'
OUT.mkdir(parents=True,exist_ok=True)
data=HUD.read_bytes(); text=data.decode('utf-8-sig').replace('\r\n','\n'); b=p.blocks(text)
old=p.blocks((ROOT/'outputs/hud-health-bars/GameHUD.before.prefab').read_text(encoding='utf-8-sig'))
previous=p.blocks((ROOT/'outputs/hud-health-bars/Prepared/Assets/Prefabs/UI/GameHUD.prefab').read_text(encoding='utf-8-sig'))
# Revert only our previous player's sprite/tint fields, never unrelated user edits.
for key in ['m_Sprite','m_Color','m_FillOrigin']:
    expected=re.search(r'^  '+key+r': (.*)$',previous['8507350190103268374'],re.M)[1]
    actual=re.search(r'^  '+key+r': (.*)$',b['8507350190103268374'],re.M)[1]
    assert expected==actual, 'Player fill edited since our change; manual rebase needed'
    value=re.search(r'^  '+key+r': (.*)$',old['8507350190103268374'],re.M)[1]
    b['8507350190103268374']=p.replace(b['8507350190103268374'],key,value)
for parent,child in [('639917213044540519','8200000000000001002'),('1757950173484662446','8200000000000001007')]:
    b[parent]=b[parent].replace('  - {fileID: '+child+'}\n','')
b['6358596052911698580']=b['6358596052911698580'].replace('  - component: {fileID: 8200000000000001005}\n','')
for i in range(1001,1010): b.pop('820000000000000'+str(i),None)
controller=next(k for k,v in b.items() if '  playerHealthBar:' in v)
b[controller]=re.sub(r'^  playerHealthBar: .*\n','',b[controller],flags=re.M)
metadata=(ROOT/'Assets/Resources/JourneyUI/LevelHUD/HealthBarWhite.png.meta').read_text(encoding='utf-8-sig')
assets=[];guids=[]
for name,color in [('Red','#D85149'),('Orange','#E59942'),('Yellow','#E9C65D')]:
    rel='Assets/Resources/JourneyUI/LevelHUD/BossHealth'+name+'.png';assets.extend([rel,rel+'.meta'])
    target=OUT/'Prepared'/rel;target.parent.mkdir(parents=True,exist_ok=True)
    # No horizontal padding. Supersampled silhouette for smooth clean ends.
    img=Image.new('RGBA',(4096,256),(0,0,0,0))
    ImageDraw.Draw(img).rounded_rectangle((0,0,4095,255),radius=128,fill=color)
    img.resize((2048,128),Image.Resampling.LANCZOS).save(target)
    g=uuid.uuid4().hex;guids.append(g)
    meta=re.sub(r'^guid: .*$', 'guid: '+g,metadata,flags=re.M)
    meta=re.sub(r'(?m)^(\s*maxTextureSize:) \d+',r'\g<1> 2048',meta)
    meta=re.sub(r'(?m)^(\s*spriteMeshType:) \d+',r'\g<1> 1',meta)
    meta=re.sub(r'(?m)^(\s*spriteID:) .*',r'\g<1> '+uuid.uuid4().hex,meta)
    Path(str(target)+'.meta').write_text(meta,encoding='utf-8')
fill='9222759772022109794'
b[fill]=p.replace(b[fill],'m_Sprite','{fileID: 21300000, guid: '+guids[0]+', type: 3}')
b[fill]=p.replace(b[fill],'m_Color','{r: 1, g: 1, b: 1, a: 1}')
# Uniform 2-unit inset, replacing the padded old sprite and asymmetric inset.
b['6418686274078707663']=p.replace(b['6418686274078707663'],'m_AnchoredPosition','{x: -2, y: -2}')
b['6418686274078707663']=p.replace(b['6418686274078707663'],'m_SizeDelta','{x: -4, y: -4}')
c='8200000000000001010'
b[c]=b[c][:b[c].index('  empty:')]+''.join('  '+field+': {fileID: 21300000, guid: '+g+', type: 3}\n' for field,g in zip(['redSprite','orangeSprite','yellowSprite'],guids))+'  orangeThreshold: 0.66\n  yellowThreshold: 0.33\n'
result=text[:text.index('--- !u!')]+''.join(b.values())
candidate=OUT/'Prepared/Assets/Prefabs/UI/GameHUD.prefab';candidate.parent.mkdir(parents=True,exist_ok=True);candidate.write_text(result,encoding='utf-8')
(OUT/'GameHUD.before.prefab').write_bytes(data)
(OUT/'prepared.json').write_text(json.dumps(dict(sourceSHA256=hashlib.sha256(data).hexdigest(),assets=assets),indent=2),encoding='utf-8')
assert b['8507350190103268374']==old['8507350190103268374']
print('Prepared Boss-only long red/orange/yellow sprites; restored player fill; removed both grey layers.')

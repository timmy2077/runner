"""Package the approved color and monochrome artwork as independent state sprites."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import re, shutil, uuid, json

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'Assets/Resources/JourneyUI/CollectionBook'
OUT=ROOT/'outputs/collection-tab-icons'
font=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),27)
small=ImageFont.truetype(str(ROOT/'Assets/Fronts/MISANS-NORMAL.TTF'),20)
sheet=Image.new('RGB',(760,680),'#FFF9DE');draw=ImageDraw.Draw(sheet)
draw.text((32,20),'图鉴页签 · 选中 / 未选中',font=font,fill='#513427')
draw.text((185,75),'选中：彩色',font=font,fill='#513427')
draw.text((475,75),'未选中：单色',font=font,fill='#513427')
report=[]
for row,kind in enumerate(['Person','Boss']):
    y=132+row*262
    for col,state in enumerate(['Selected','Unselected']):
        source=OUT/(kind+'Icon.color.png') if state=='Selected' else ART/(kind+'Icon.png')
        target=ART/(kind+'Icon'+state+'.png')
        if not target.exists():shutil.copyfile(source,target)
        meta=Path(str(target)+'.meta')
        if not meta.exists():
            template=(ART/(kind+'Icon.png.meta')).read_text(encoding='utf-8-sig')
            template=re.sub(r'^guid: \w+', 'guid: '+uuid.uuid4().hex,template,flags=re.M)
            meta.write_text(template,encoding='utf-8')
        im=Image.open(target).convert('RGBA')
        assert im.size==(512,512)
        assert im.getchannel('A').getextrema()==(0,255)
        colors={pixel[:3] for pixel in im.get_flattened_data() if pixel[3]}
        assert (len(colors)==1)==(state=='Unselected')
        x=135+col*300
        draw.rounded_rectangle((x,y,x+235,y+224),radius=15,fill='#C17F6E')
        preview=im.resize((188,188),Image.Resampling.LANCZOS);sheet.paste(preview,(x+24,y+8),preview)
        thumb=im.resize((42,43),Image.Resampling.LANCZOS);sheet.paste(thumb,(x+178,y+172),thumb)
        draw.text((x,y+230),kind+' · '+state,font=small,fill='#513427')
        report.append(str(target.relative_to(ROOT)))
sheet.save(OUT/'state-preview.png')
(OUT/'state-assets.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('Prepared four independent 512px transparent state sprites; previous generic icons unchanged.')

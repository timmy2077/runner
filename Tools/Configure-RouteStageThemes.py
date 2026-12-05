"""Explicit one-time route revision on the current GameHUD, preserving layout."""
from pathlib import Path
import hashlib
import json
import re
import secrets

ROOT=Path(__file__).resolve().parents[1]
BOOK=ROOT/'Assets/Prefabs/UI/GameHUD.prefab'
ART=ROOT/'Assets/Resources/JourneyUI/LevelHUD'
OUT=ROOT/'outputs/route-stage-themes'
NAMES=('Infancy','Childhood','Adolescence','Youth','MiddleAge','OldAge')
PALETTES=(('#C7808D','#EDB9C1'),('#D9B15B','#F1D48A'),('#6F9DBB','#B4D3E5'),
          ('#45654B','#78977D'),('#79503D','#A7775D'),('#76685F','#A09387'))


def main():
    raw=BOOK.read_bytes();text=raw.decode('utf-8-sig');nl='\r\n' if '\r\n' in text else '\n'
    text=text.replace('\r\n','\n')
    matches=list(re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S))
    blocks={m[2]:m[0] for m in matches};types={m[2]:m[1] for m in matches}
    def f(i,key):
        m=re.search(r'^  '+key+r': (.*)$',blocks[i],re.M);return m[1] if m else None
    def ref(v):return re.search(r'fileID: (-?\d+)',v)[1]
    def setf(i,key,v):
        blocks[i],n=re.subn(r'(?m)(^  '+key+r': ).*$',lambda m:m[1]+v,blocks[i]);assert n==1,(i,key)
    def gid(name):return next(i for i in blocks if types[i]=='1' and f(i,'m_Name')==name)
    rects={ref(f(i,'m_GameObject')):i for i in blocks if types[i]=='224' and f(i,'m_GameObject')}
    def image(go):return next(i for i in blocks if types[i]=='114' and f(i,'m_GameObject')=='{fileID: '+go+'}' and f(i,'m_Sprite') is not None)
    def guid(name):return re.search(r'(?m)^guid: (\w+)',(ART/(name+'.png.meta')).read_text())[1]
    def sprite(name):return '{fileID: 21300000, guid: '+guid(name)+', type: 3}'
    def color(value):
        return '{'+', '.join(f'{channel}: {int(value[1+n:3+n],16)/255:.9g}' for channel,n in zip('rgb',(0,2,4)))+', a: 1}'
    def fresh():
        ident=str(secrets.randbelow(8_000_000_000_000_000_000)+1)
        while ident in blocks:ident=str(secrets.randbelow(8_000_000_000_000_000_000)+1)
        return ident
    plate,sky,marker,end=map(gid,('RoutePlate','Skyline','ChildhoodSilhouette','RouteEnd'))
    hud=next(i for i in blocks if '  routePortrait:' in blocks[i])
    assert '  routeThemes:' not in blocks[hud], 'Already configured; preserve current authored themes.'

    def add_image(name,parent,position,size,anchor_min,anchor_max,pivot,art,tint):
        old=[plate]+re.findall(r'component: \{fileID: (-?\d+)\}',blocks[plate])
        mapping={i:fresh() for i in old}
        for i in old:
            clone=blocks[i]
            clone=re.sub(r'(?m)^(--- !u!\d+ &)-?\d+',lambda m:m[1]+mapping[i],clone)
            clone=re.sub(r'fileID: (-?\d+)',lambda m:'fileID: '+mapping.get(m[1],m[1]),clone)
            if types[i]=='224':
                clone=re.sub(r'  m_Children:\n(?:  - \{fileID: -?\d+\}\n)+','  m_Children: []\n',clone)
            blocks[mapping[i]]=clone;types[mapping[i]]=types[i]
        go=mapping[plate];rect=mapping[rects[plate]];im=mapping[image(plate)]
        setf(go,'m_Name',name);setf(rect,'m_Father','{fileID: '+parent+'}')
        for key,value in [('m_AnchoredPosition',position),('m_SizeDelta',size),('m_AnchorMin',anchor_min),('m_AnchorMax',anchor_max),('m_Pivot',pivot)]:setf(rect,key,value)
        setf(im,'m_Sprite',sprite(art));setf(im,'m_Color',color(tint));setf(im,'m_RaycastTarget','0')
        assert '  m_Children: []' in blocks[parent]
        blocks[parent]=blocks[parent].replace('  m_Children: []','  m_Children:\n  - {fileID: '+rect+'}')
        return im

    interior=add_image('RouteFill',rects[plate],'{x: 0, y: 0}','{x: 0, y: 0}',
                       '{x: 0, y: 0}','{x: 1, y: 1}','{x: 0.5, y: 0.5}','RouteInterior',PALETTES[1][0])
    add_image('FinishFlag',rects[end],'{x: 0, y: -62.5}','{x: 32, y: 60}',
              '{x: 0.5, y: 0.5}','{x: 0.5, y: 0.5}','{x: 0.125, y: 0}','FinishFlag','#FFFFFF')
    setf(image(plate),'m_Sprite',sprite('RouteOutline'))
    setf(image(sky),'m_Sprite',sprite('RouteScenery'));setf(image(sky),'m_Color',color(PALETTES[1][1]))
    setf(marker,'m_Name','StageSilhouette')
    setf(image(marker),'m_Sprite',sprite('RouteChildhood'));setf(image(marker),'m_Color',color('#FFF2D1'))
    setf(image(marker),'m_PreserveAspect','1')
    setf(hud,'routePortrait','{fileID: '+image(marker)+'}')
    portraits='  stagePortraits:\n'+''.join('  - '+sprite('Route'+n)+'\n' for n in NAMES)
    blocks[hud],n=re.subn(r'  stagePortraits:\n.*?(?=  playerCardPortraits:)',lambda m:portraits,blocks[hud],flags=re.S);assert n==1
    blocks[hud]+='  routeBackground: {fileID: '+interior+'}\n  routeScenery: {fileID: '+image(sky)+'}\n  routeThemes:\n'
    for dark,light in PALETTES:blocks[hud]+='  - background: '+color(dark)+'\n    scenery: '+color(light)+'\n'
    result=text[:matches[0].start()]+''.join(blocks.values())
    assert BOOK.read_bytes()==raw,'Concurrent HUD edit detected; preserve source'
    OUT.mkdir(parents=True,exist_ok=True)
    (OUT/('GameHUD.before-'+hashlib.sha256(raw).hexdigest()[:12]+'.prefab')).write_bytes(raw)
    BOOK.write_bytes(result.replace('\n',nl).encode('utf-8-sig' if raw.startswith(b'\xef\xbb\xbf') else 'utf-8'))
    (OUT/'themes.json').write_text(json.dumps(dict(stages=NAMES,palettes=PALETTES,marker_color='#FFF2D1',added_nodes=['RoutePlate/RouteFill','RouteEnd/FinishFlag']),indent=2),encoding='utf-8')
    print('Configured actual HUD: six two-tone stage palettes, six beige stage figures, endpoint flag; original transforms retained.')


if __name__=='__main__':main()

"""Add missing editable lane shadows to existing stage prefabs; explicit --install."""
from pathlib import Path
import argparse, hashlib, json, re, shutil, uuid
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT/'Assets/Art/StageMaps'
OUT = ROOT/'outputs/all-stage-lane-shadows'
SCRIPT_GUID = '1c9e7b4a6d2f4e8b9a0c5d3f7e1b8a26'
STAGES = ['Infancy','Childhood','Adolescence','YoungAdult','MiddleAge','OldAge']
# Bounds follow each actual artwork's floor/track/curb, rather than Childhood's Y.
BANDS = {'Infancy':(616,758,897), 'Adolescence':(675,775,898),
         'YoungAdult':(689,804,909), 'MiddleAge':(674,786,898)}

def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def blocks(text):
    return {m.group(2):(m.group(1),m.group(0)) for m in re.finditer(
        r'--- !u!(\d+) &(\d+)\r?\n.*?(?=--- !u!|\Z)',text,re.S)}
def field(text,name): return re.search(r'^  '+name+r': (.+)$',text,re.M).group(1).strip()
def fileid(text,name): return re.search(name+r': \{fileID: (\d+)\}',text).group(1)

def make_masks():
    result={}
    for stage in STAGES:
        image=Image.open(ART/(stage+'.png')).convert('RGB')
        assert image.size==(1672,941)
        rgb=np.array(image).astype(float)
        preview=image.convert('RGBA')
        info={}
        for lane in ['Near','Far']:
            name=stage+lane+'LaneShadow.png'
            if stage=='Childhood':
                source=ART/name
                meta=Path(str(source)+'.meta').read_text(encoding='utf-8')
                top=771 if lane=='Near' else 639
                mask=Image.open(source).convert('RGBA')
                data=dict(name=name,top=top,height=mask.height,guid=re.search(r'^guid: (\w+)',meta,re.M).group(1),existing=True)
            else:
                alpha=np.zeros((941,1672),dtype=np.uint8)
                if stage=='OldAge':
                    lo,hi,seed=(765,910,830) if lane=='Near' else (640,760,695)
                    alpha[lo:hi]=np.rint(np.clip((rgb[lo:hi,:,0]-rgb[lo:hi,:,1]-4)/24,0,1)*255).astype(np.uint8)
                    for x in range(1672):
                        first=last=seed
                        while first>lo and alpha[first-1,x]>0: first-=1
                        while last<hi-1 and alpha[last+1,x]>0: last+=1
                        alpha[:first,x]=0;alpha[last+1:,x]=0
                        assert last-first>80
                        alpha[first+2:last-1,x]=255
                else:
                    top,split,bottom=BANDS[stage]
                    lo,hi=(split,bottom) if lane=='Near' else (top,split)
                    alpha[lo:hi]=255
                rows=np.flatnonzero(alpha.max(axis=1));top,bottom=int(rows.min()),int(rows.max()+1)
                mask=Image.new('RGBA',(1672,bottom-top),(255,255,255,0))
                mask.putalpha(Image.fromarray(alpha[top:bottom]))
                mask.save(OUT/name)
                data=dict(name=name,top=top,height=bottom-top,guid=uuid.uuid4().hex,existing=False)
            data['y']=(470.5-data['top']-data['height']/2)/100
            info[lane]=data
            overlay=Image.new('RGBA',mask.size,(0,0,0,0))
            overlay.putalpha(mask.getchannel('A').point(lambda a:round(a*50/255)))
            preview.alpha_composite(overlay,(0,data['top']))
        preview.crop((0,600,1672,930)).save(OUT/(stage+'-preview.png'))
        result[stage]=info
    return result

def make_prefab(path,info):
    raw=path.read_bytes();text=raw.decode('utf-8');original=blocks(text)
    if SCRIPT_GUID in text:
        return None
    root_t=next(k for k,(kind,b) in original.items() if kind=='4' and field(b,'m_Father')=='{fileID: 0}')
    root_go=fileid(original[root_t][1],'m_GameObject')
    maps=[]
    for k,(kind,b) in original.items():
        if kind=='212':
            go=fileid(b,'m_GameObject')
            name=field(original[go][1],'m_Name')
            if name.startswith('StageMap') or path.stem.endswith('Background') and go==root_go:
                t=next(t for t,(typ,v) in original.items() if typ=='4' and fileid(v,'m_GameObject')==go)
                maps.append((t,go,k,name))
    maps.sort(key=lambda m:m[3])
    assert len(maps)==(1 if path.stem.endswith('Background') else 2),(path,maps)
    template=blocks((ROOT/'Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab').read_text(encoding='utf-8'))
    template_go=template['642194993134391681'][1]
    template_t=template['5665062351666196318'][1]
    template_r=template['7595905845046121450'][1]
    template_c=next(b for kind,b in template.values() if kind=='114' and SCRIPT_GUID in b)
    next_id=7200000000000000000
    def identity():
        nonlocal next_id
        next_id+=1
        assert str(next_id) not in original
        return str(next_id)
    controller=identity(); additions=[]; groups={'Near':[],'Far':[]};changed=set()
    for map_t,map_go,map_r,name in maps:
        children=[]
        for lane in ['Near','Far']:
            g,t,r=identity(),identity(),identity();data=info[lane]
            g_text=template_go;t_text=template_t;r_text=template_r
            for old,new in [('642194993134391681',g),('5665062351666196318',t),('7595905845046121450',r)]:
                g_text=g_text.replace(old,new);t_text=t_text.replace(old,new);r_text=r_text.replace(old,new)
            g_text=g_text.replace('m_Name: Line1','m_Name: '+lane+'LaneShadow')
            if lane=='Near': g_text=g_text.replace('m_IsActive: 1','m_IsActive: 0')
            t_text=re.sub(r'm_LocalPosition: \{[^\r\n]+',f"m_LocalPosition: {{x: 0, y: {data['y']:.6f}, z: 0}}",t_text)
            t_text=re.sub(r'm_Father: \{fileID: \d+\}','m_Father: {fileID: '+map_t+'}',t_text)
            r_text=re.sub(r'(m_Sprite: \{fileID: 21300000, guid: )\w+',r'\g<1>'+data['guid'],r_text)
            order=int(field(original[map_r][1],'m_SortingOrder'))+1
            r_text=re.sub(r'm_SortingOrder: -?\d+','m_SortingOrder: '+str(order),r_text)
            additions.extend([g_text,t_text,r_text]);children.append(t);groups[lane].append(g)
        old=blocks(text)[map_t][1]
        child_lines='\n'.join('  - {fileID: '+c+'}' for c in children)
        if 'm_Children: []' in old:
            new=old.replace('m_Children: []','m_Children:\n'+child_lines)
        else:
            new=old.replace('  m_Father:',''+child_lines+'\n  m_Father:',1)
        text=text.replace(old,new,1);changed.add(map_t)
    old=blocks(text)[root_go][1]
    new=old.replace('  m_Layer:', '  - component: {fileID: '+controller+'}\n  m_Layer:',1)
    text=text.replace(old,new,1);changed.add(root_go)
    c=template_c
    c=re.sub(r'&\d+', '&'+controller,c,count=1)
    c=re.sub(r'm_GameObject: \{fileID: \d+\}', 'm_GameObject: {fileID: '+root_go+'}',c)
    c=c[:c.index('  line1:')]+f"  line1: {{fileID: {groups['Near'][0]}}}\n  line2: {{fileID: {groups['Far'][0]}}}\n"
    for lane,fieldname in [('Near','additionalLine1'),('Far','additionalLine2')]:
        c+='  '+fieldname+(':' if len(groups[lane])>1 else ': []')+'\n'
        for go in groups[lane][1:]: c+='  - {fileID: '+go+'}\n'
    text=text.rstrip()+'\n'+''.join(additions)+c
    final=blocks(text)
    assert all(final[k][1]==v[1] for k,v in original.items() if k not in changed)
    assert len(final)==len(original)+len(maps)*6+1
    return dict(raw=raw,result=text,changed=sorted(changed),preserved=len(original)-len(changed),mapCount=len(maps))

def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--install',action='store_true');args=p.parse_args()
    OUT.mkdir(parents=True,exist_ok=True)
    if args.install and (ART/'InfancyNearLaneShadow.png').exists():raise SystemExit('Already installed; preserving existing assets.')
    maps_hash={str(p.relative_to(ROOT)):sha(p) for s in STAGES for p in [ART/(s+'.png'),ART/(s+'.png.meta')]}
    info=make_masks();plans={}
    for stage in STAGES:
        for path in sorted((ROOT/'Assets/Prefabs/StageMaps'/stage).glob('*.prefab')):
            plan=make_prefab(path,info[stage])
            if plan: plans[path]=plan
    if args.install:
        meta_template=(ART/'ChildhoodNearLaneShadow.png.meta').read_text(encoding='utf-8')
        for stage in STAGES:
            for data in info[stage].values():
                if data['existing']:continue
                dest=ART/data['name'];assert not dest.exists()
                shutil.copy2(OUT/data['name'],dest)
                meta=re.sub(r'^guid: \w+','guid: '+data['guid'],meta_template,count=1,flags=re.M)
                meta=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,meta)
                Path(str(dest)+'.meta').write_text(meta,encoding='utf-8')
        for path,plan in plans.items():
            assert path.read_bytes()==plan['raw'],'Source changed during preparation: '+str(path)
            backup=OUT/'Before'/path.relative_to(ROOT);backup.parent.mkdir(parents=True,exist_ok=True)
            assert not backup.exists();backup.write_bytes(plan['raw'])
            shutil.copy2(Path(str(path)+'.meta'),Path(str(backup)+'.meta'))
            path.write_bytes(plan['result'].encode('utf-8'))
            assert sha(Path(str(path)+'.meta'))==sha(Path(str(backup)+'.meta'))
    assert all(sha(ROOT/name)==digest for name,digest in maps_hash.items())
    report=dict(installed=args.install,stages=info,sourceMaps=maps_hash,prefabs=[dict(
        path=str(path.relative_to(ROOT)).replace('\\','/'),mapCount=plan['mapCount'],
        changedBlocks=plan['changed'],preservedBlocks=plan['preserved'],
        beforeHash=hashlib.sha256(plan['raw']).hexdigest(),afterHash=hashlib.sha256(plan['result'].encode('utf-8')).hexdigest())
        for path,plan in plans.items()])
    (OUT/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    canvas=Image.new('RGB',(1000,6*217),'white');draw=ImageDraw.Draw(canvas)
    for i,stage in enumerate(STAGES):
        draw.text((4,i*217+2),stage,fill='black')
        im=Image.open(OUT/(stage+'-preview.png')).resize((1000,197))
        canvas.paste(im,(0,i*217+16))
    canvas.save(OUT/'preview-all.jpg',quality=94)
    print(json.dumps(dict(installed=args.install,prefabs=len(plans),newMasks=10,preservedBackgrounds=True),indent=2))

if __name__=='__main__':main()

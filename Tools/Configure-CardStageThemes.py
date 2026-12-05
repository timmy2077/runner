"""Explicit palette revision for existing card art and the six Resources skins."""
from pathlib import Path
from PIL import Image
import argparse, hashlib, json, re, shutil, uuid
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'Assets/Resources/JourneyUI/CardDeck'
CAT=ROOT/'Assets/Resources/JourneyCardSkinCatalog.asset'
OUT=ROOT/'outputs/card-stage-themes'
STAGES=['Infancy','Childhood','Adolescence','YoungAdult','MiddleAge','OldAge']
COLORS=['D87078','D4B536','3264A0','406040','784028','988880']
BADGES=['PinkRadialBadge','ChildRadialBadge','Mask group','YouthRadialBadge','MiddleAgeRadialBadge','ElderRadialBadge']
OLD=[(222,79,121),(238,187,40),(56,129,220),(69,119,85),(133,81,55),(140,128,118)]

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--install',action='store_true');args=parser.parse_args()
    OUT.mkdir(parents=True,exist_ok=True);backup=OUT/'originals';backup.mkdir(exist_ok=True)
    sources=[ART/'CardBrandWithArrows.png',CAT]+[ART/(b+'.png') for b in BADGES]
    for src in sources:
        if not (backup/src.name).exists():shutil.copy2(src,backup/src.name)
    manifest=OUT/'installed-hashes.json'
    installed=json.loads(manifest.read_text()) if manifest.exists() else {}
    source=np.array(Image.open(backup/'CardBrandWithArrows.png').convert('RGBA'))
    rgb=source[:,:,:3].astype(float)
    # Change the pink ink only, preserving the white keyline and original alpha.
    pink=np.clip((rgb[:,:,0]-rgb[:,:,1])/164,0,1)[:,:,None]
    outputs={};report={}
    catalog=(backup/CAT.name).read_text(encoding='utf-8-sig')
    blocks=re.split(r'(?=^  - stage: )',catalog,flags=re.M)
    for i,stage in enumerate(STAGES):
        target=np.array(tuple(bytes.fromhex(COLORS[i])),dtype=float)
        title=source.copy();title[:,:,:3]=np.clip(np.rint(rgb+pink*(target-np.array((242,78,124)))),0,255).astype('uint8')
        assert np.array_equal(title[:,:,3],source[:,:,3])
        assert np.array_equal(title[:,:,:3][(rgb==255).all(axis=2)],rgb[(rgb==255).all(axis=2)])
        name=f'CardBrand{stage}.png';Image.fromarray(title).save(OUT/name);outputs[ART/name]=OUT/name
        badge=np.array(Image.open(backup/(BADGES[i]+'.png')).convert('RGBA'))
        brgb=badge[:,:,:3].astype(float)
        # Keep the source polygon, faceted solid fills and neutral outline.
        chroma=brgb.max(axis=2)-brgb.min(axis=2)
        colored=(chroma>12)&(badge[:,:,3]>0)
        recolored=np.clip(np.rint(brgb+target-np.array(OLD[i])),0,255).astype('uint8')
        badge[:,:,:3][colored]=recolored[colored]
        name=BADGES[i]+'.png';Image.fromarray(badge).save(OUT/name);outputs[ART/name]=OUT/name
        block=next(b for b in blocks if b.startswith(f'  - stage: {i}\n'))
        updated=re.sub(r'(?m)^(    cardBackground: .*\n)',r'\1    cardBrand: JourneyUI/CardDeck/CardBrand'+stage+'\n',block)
        color='{r: %.9f, g: %.9f, b: %.9f, a: 1}'%tuple(target/255)
        updated=re.sub(r'(?m)^    itemBackground: .*','    itemBackground: '+color,updated)
        if i==3:updated=re.sub(r'(?m)^    itemName: .*','    itemName: "电脑"',updated)
        blocks[blocks.index(block)]=updated
        report[stage]={'color':'#'+COLORS[i],'brand':'CardBrand'+stage+'.png','badge':BADGES[i]+'.png'}
    (OUT/CAT.name).write_text(''.join(blocks),encoding='utf-8')
    outputs[CAT]=OUT/CAT.name
    if args.install:
        for dst,src in outputs.items():
            if dst.exists():
                original=backup/dst.name
                allowed=[sha(src),installed.get(str(dst.relative_to(ROOT)))]
                if original.exists():allowed.append(sha(original))
                if sha(dst) not in allowed:raise RuntimeError('Preserve newer user edit: '+str(dst))
        template=(ART/'CardBrandWithArrows.png.meta').read_text(encoding='utf-8-sig')
        for dst,src in outputs.items():
            meta=Path(str(dst)+'.meta');before=sha(meta) if meta.exists() else None
            shutil.copy2(src,dst)
            if not meta.exists():
                text=re.sub(r'(?m)^guid: .*','guid: '+uuid.uuid4().hex,template)
                text=re.sub(r'(?m)^(\s*)spriteID: .*',lambda m:m[1]+'spriteID: '+uuid.uuid4().hex,text)
                meta.write_text(text,encoding='utf-8')
            if before:assert sha(meta)==before
            installed[str(dst.relative_to(ROOT))]=sha(dst)
        manifest.write_text(json.dumps(installed,indent=2),encoding='utf-8')
    report['installed']=args.install
    (OUT/'theme-manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Prepared six exact stage palettes, image lettering, existing badges and catalog. Installed:',args.install)

if __name__=='__main__':main()

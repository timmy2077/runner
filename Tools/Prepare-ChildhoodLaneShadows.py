"""Extract lane silhouettes from the existing map. Preview first; explicit install only."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import shutil
import uuid
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'outputs/childhood-lane-contours'
ART = ROOT / 'Assets/Art/StageMaps'
PREFAB = ROOT / 'Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab'
MAP = ART / 'Childhood.png'
MAP_TRANSFORMS = ['6432050100308848284', '5897608142624330817']

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def block(text, kind, identity):
    return re.search(r'--- !u!' + kind + ' &' + identity + r'\r?\n.*?(?=--- !u!|\Z)', text, re.S).group()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    state_path = OUT / 'validation.json'
    if args.install and (ART / 'ChildhoodNearLaneShadow.png').exists():
        raise SystemExit('Existing lane masks found: stopped to preserve manual edits.')
    image = Image.open(MAP).convert('RGB')
    assert image.size == (1672, 941)
    map_hash, prefab_hash = sha(MAP), sha(PREFAB)
    map_meta_hash, prefab_meta_hash = sha(Path(str(MAP)+'.meta')), sha(Path(str(PREFAB)+'.meta'))
    rgb = np.array(image).astype(float)
    # Dirt is warm orange, grass green/yellow. This follows each leaf in the baked art.
    dirt = np.clip((rgb[:, :, 0] - rgb[:, :, 1] - 4) / 24, 0, 1)
    entries = {}
    preview = image.copy()
    near_preview, far_preview = image.copy(), image.copy()
    for lane, lo, hi in [('Near', 766, 910), ('Far', 624, 759)]:
        alpha = np.zeros((image.height, image.width), dtype=np.uint8)
        alpha[lo:hi] = np.rint(dirt[lo:hi] * 255).astype(np.uint8)
        # Grass borders close both lanes; retain only the continuous dirt contour.
        for x in range(image.width):
            top = bottom = 830 if lane == 'Near' else 690
            assert alpha[top, x] == 255
            while top > lo and alpha[top-1, x] > 0:
                top -= 1
            while bottom < hi-1 and alpha[bottom+1, x] > 0:
                bottom += 1
            # Exclude disconnected pale flowers in the grass, including at tile edges.
            alpha[:top, x] = 0
            alpha[bottom+1:, x] = 0
            assert bottom-top > 85
            alpha[top+2:bottom-1, x] = 255
        rows = np.flatnonzero(alpha.max(axis=1))
        y0, y1 = int(rows.min()), int(rows.max()+1)
        mask = Image.new('RGBA', image.size, (255, 255, 255, 0))
        mask.putalpha(Image.fromarray(alpha))
        name = f'Childhood{lane}LaneShadow.png'
        mask.crop((0, y0, image.width, y1)).save(OUT / name)
        overlay = Image.new('RGBA', image.size, (0, 0, 0, 0))
        overlay.putalpha(Image.fromarray(np.rint(alpha * (50 / 255)).astype(np.uint8)))
        preview = Image.alpha_composite(preview.convert('RGBA'), overlay)
        target = near_preview if lane == 'Near' else far_preview
        target = Image.alpha_composite(target.convert('RGBA'), overlay)
        if lane == 'Near': near_preview = target
        else: far_preview = target
        entries[lane] = dict(name=name, top=y0, bottom=y1,
            y=(image.height/2 - (y0+y1)/2)/100,
            width=image.width, height=y1-y0,
            opaqueDirtPixels=int((alpha == 255).sum()),
            grassProtectedPixels=int((alpha[lo:hi] == 0).sum()),
            guid=uuid.uuid4().hex)
        assert (alpha[:lo] == 0).all() and (alpha[hi:] == 0).all()
        # No inset at either horizontal edge, no rounded corners.
        assert (alpha[lo:hi, 0] == 255).sum() > 85
        assert (alpha[lo:hi, -1] == 255).sum() > 85
    preview.save(OUT / 'both-lanes.png')
    near_preview.save(OUT / 'near-shadow.png')
    far_preview.save(OUT / 'far-shadow.png')
    preview.crop((0, 615, 1672, 915)).save(OUT / 'lane-detail.png')

    if args.install:
        assert sha(MAP) == map_hash and sha(PREFAB) == prefab_hash
        for source in [PREFAB, Path(str(PREFAB)+'.meta'),
                       ROOT/'Assets/Script/Runtime/Presentation/ChunkLaneLines.cs',
                       ROOT/'Assets/Documention/六时期地图配置指引.md',
                       ROOT/'Assets/Documention/SCRIPT_INDEX.md']:
            backup = OUT / (source.name + '.before')
            assert not backup.exists(), 'Existing backup: review before installing again.'
            shutil.copy2(source, backup)
        for info in entries.values():
            shutil.copy2(OUT/info['name'], ART/info['name'])
            meta = (ART/'LaneShadowRect.png.meta').read_text(encoding='utf-8')
            meta = re.sub(r'^guid: \w+', 'guid: '+info['guid'], meta, count=1, flags=re.M)
            meta = meta.replace('maxTextureSize: 32', 'maxTextureSize: 2048')
            meta = meta.replace('spritePixelsToUnits: 8', 'spritePixelsToUnits: 100')
            meta = meta.replace('filterMode: 0', 'filterMode: 1')
            meta = re.sub(r'spriteID: \w+', 'spriteID: '+uuid.uuid4().hex, meta)
            Path(str(ART/info['name'])+'.meta').write_text(meta, encoding='utf-8')
        raw = PREFAB.read_bytes()
        text = raw.decode('utf-8')
        extra = []
        # Keep the original GameObject/component identities and lane-toggle references.
        lanes = [('Near', '642194993134391681', '5665062351666196318', '7595905845046121450',
                  '7100000000000000001', '7100000000000000002', '7100000000000000003'),
                 ('Far', '7233217561452836035', '5172111991260523269', '1296703364822043463',
                  '7100000000000000004', '7100000000000000005', '7100000000000000006')]
        for lane, go, transform, renderer, new_go, new_transform, new_renderer in lanes:
            info = entries[lane]
            old_t = block(text, '4', transform)
            new_t = re.sub(r'm_LocalPosition: \{[^\r\n]+',
                f"m_LocalPosition: {{x: 0, y: {info['y']:.6f}, z: 0}}", old_t)
            new_t = re.sub(r'm_LocalScale: \{[^\r\n]+', 'm_LocalScale: {x: 1, y: 1, z: 1}', new_t)
            new_t = new_t.replace('m_Father: {fileID: 4447651450366164495}',
                                  'm_Father: {fileID: '+MAP_TRANSFORMS[0]+'}')
            text = text.replace(old_t, new_t, 1)
            old_r = block(text, '212', renderer)
            new_r = re.sub(r'(m_Sprite: \{fileID: 21300000, guid: )\w+',
                            r'\g<1>'+info['guid'], old_r)
            new_r = new_r.replace('m_SortingOrder: -1', 'm_SortingOrder: -99')
            text = text.replace(old_r, new_r, 1)
            go_block = block(text, '1', go)
            go_block = re.sub(r'm_Name: Line[12]', f'm_Name: {lane}LaneShadow', go_block)
            extra_t = new_t.replace(MAP_TRANSFORMS[0], MAP_TRANSFORMS[1])
            combined = go_block + extra_t + new_r
            for before, after in [(go, new_go), (transform, new_transform), (renderer, new_renderer)]:
                assert ('&'+after) not in text
                combined = combined.replace(before, after)
            extra.append(combined)
        for map_t, children in [(MAP_TRANSFORMS[0], ['5665062351666196318','5172111991260523269']),
                                (MAP_TRANSFORMS[1], ['7100000000000000002','7100000000000000005'])]:
            old = block(text, '4', map_t)
            assert 'm_Children: []' in old
            text = text.replace(old, old.replace('m_Children: []',
                'm_Children:\n'+'\n'.join('  - {fileID: '+v+'}' for v in children)), 1)
        root_t = block(text, '4', '4447651450366164495')
        new_root = re.sub(r'  - \{fileID: (5665062351666196318|5172111991260523269)\}\r?\n', '', root_t)
        text = text.replace(root_t, new_root, 1)
        controller = block(text, '114', '8824716503947123355')
        text = text.replace(controller, controller.rstrip()+
            '\n  additionalLine1:\n  - {fileID: 7100000000000000001}'+
            '\n  additionalLine2:\n  - {fileID: 7100000000000000004}\n', 1)
        text = text.rstrip()+'\n'+''.join(extra)
        assert PREFAB.read_bytes() == raw
        PREFAB.write_bytes(text.encode('utf-8'))
        assert sha(MAP) == map_hash and sha(Path(str(MAP)+'.meta')) == map_meta_hash
        assert sha(Path(str(PREFAB)+'.meta')) == prefab_meta_hash
    report = dict(mapHash=map_hash, prefabBeforeHash=prefab_hash,
                  masks=entries, installed=args.install,
                  sourceUnchanged=sha(MAP)==map_hash,
                  method='Per-pixel dirt/grass silhouette, cropped transparent Sprite; 100 PPU.')
    state_path.write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(report, indent=2))

if __name__ == '__main__':
    main()

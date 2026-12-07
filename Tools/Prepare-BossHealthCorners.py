"""Explicit, one-time migration: clip Boss fill to the authored track's inner contour."""
from pathlib import Path
import hashlib
import json
import re
import uuid
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/boss-health-corners'
HUD = Path('Assets/Prefabs/UI/GameHUD.prefab')
ART = Path('Assets/Resources/JourneyUI/LevelHUD')
FILL, FILL_RECT, TRACK_IMAGE, TRACK_RECT = '9222759772022109794', '6418686274078707663', '6134436190495811570', '1757950173484662446'
IDS = [str(8300000000000001100 + i) for i in range(5)]


def blocks(text):
    return {m[1]: m[0] for m in re.finditer(r'^--- !u!\d+ &(\d+).*?(?=^--- !u!|\Z)', text, re.M | re.S)}


def field(block, key):
    return re.search(r'^  ' + key + r': (.*)$', block, re.M)[1]


def put(block, key, value):
    result, count = re.subn(r'(?m)^(  ' + re.escape(key) + r':).*$', lambda m: m[1] + ' ' + value, block)
    assert count == 1, key
    return result


def metadata(source, guid, full_rect=False):
    text = source.read_text(encoding='utf-8-sig')
    text = re.sub(r'^guid: .*$', 'guid: ' + guid, text, flags=re.M)
    text = re.sub(r'(?m)^(\s*spriteID:) .*', r'\g<1> ' + uuid.uuid4().hex, text)
    text = re.sub(r'(?m)^(\s*spriteMeshType:) \d+', r'\g<1> 1', text)
    text = re.sub(r'(?m)^(\s*textureCompression:) \d+', r'\g<1> 0', text)
    if full_rect:
        text = re.sub(r'^  spriteBorder: .*$', '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', text, flags=re.M)
    return text


def patch_hud(source, mask_guid, solid_guid=None):
    original = source.read_bytes()
    # Older QA contains CR-CR-LF line endings that Unity's importer misreads.
    text = original.decode('utf-8-sig').replace('\r\r\n', '\n').replace('\r\n', '\n')
    b = blocks(text)
    assert all(i not in b for i in IDS), 'Mask already installed; preserve subsequent edits'
    go, rect, renderer, image, mask = IDS
    fill_go = re.search(r'm_GameObject: \{fileID: (\d+)\}', b[FILL])[1]
    old_renderer = re.findall(r'component: \{fileID: (\d+)\}', b[fill_go])[1]
    mapping = {fill_go: go, FILL_RECT: rect, old_renderer: renderer, FILL: image}
    for old, new in mapping.items():
        # The mask Image inherits the track's authored Simple/Sliced mode and multiplier.
        source_block = b[TRACK_IMAGE] if old == FILL else b[old]
        result = source_block
        for before, after in mapping.items():
            result = re.sub(r'(?<=&)' + before + r'\b', after, result)
            result = result.replace('{fileID: ' + before + '}', '{fileID: ' + after + '}')
        if old == FILL:
            result = re.sub(r'(?<=&)'+TRACK_IMAGE+r'\b', image, result)
            track_go = re.search(r'm_GameObject: \{fileID: (\d+)\}', b[TRACK_IMAGE])[1]
            result = result.replace('{fileID: ' + track_go + '}', '{fileID: ' + go + '}')
            result = put(result, 'm_Sprite', '{fileID: 21300000, guid: ' + mask_guid + ', type: 3}')
            result = put(result, 'm_Color', '{r: 1, g: 1, b: 1, a: 1}')
            result = put(result, 'm_RaycastTarget', '0')
        elif old == fill_go:
            result = put(result, 'm_Name', 'BossHealthMask')
            result = result.replace('  m_Layer:', '  - component: {fileID: ' + mask + '}\n  m_Layer:', 1)
        elif old == FILL_RECT:
            result = put(result, 'm_AnchoredPosition', '{x: 0, y: 0}')
            result = put(result, 'm_SizeDelta', '{x: 0, y: 0}')
            result = result.replace('  m_Children: []', '  m_Children:\n  - {fileID: ' + FILL_RECT + '}')
        b[new] = result
    b[mask] = f'''--- !u!114 &{mask}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 31a19414c41e5ae4aae2af33fee712f6, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  m_ShowMaskGraphic: 0
'''
    b[TRACK_RECT] = b[TRACK_RECT].replace('  - {fileID: ' + FILL_RECT + '}', '  - {fileID: ' + rect + '}', 1)
    b[FILL_RECT] = put(b[FILL_RECT], 'm_Father', '{fileID: ' + rect + '}')
    if solid_guid:
        b[FILL] = put(b[FILL], 'm_Sprite', '{fileID: 21300000, guid: ' + solid_guid + ', type: 3}')
    # Only the parent and optional sprite reference change on the existing fill.
    changed = [k for k, v in blocks(text).items() if b[k] != v]
    assert set(changed) <= {TRACK_RECT, FILL_RECT, FILL}, changed
    return original, text[:text.index('--- !u!')] + ''.join(b.values()), changed


def main():
    assert not (OUT / 'prepared.json').exists(), 'Already prepared; do not overwrite user edits'
    OUT.mkdir(parents=True, exist_ok=True)
    prepared = OUT / 'Prepared'
    (prepared / ART).mkdir(parents=True, exist_ok=True)
    source = Image.open(ROOT / ART / 'ReferenceMeterTrack.png').convert('RGBA')
    interior = source.getpixel((source.width // 2, source.height // 2))
    mask = Image.new('RGBA', source.size, (255, 255, 255, 0))
    mask.putalpha(Image.eval(source.convert('RGB').split()[0], lambda value: 255 if value == interior[0] else 0))
    # The existing track has exactly three flat colors, including transparent pixels.
    for pixel, alpha in zip(source.get_flattened_data(), mask.getchannel('A').get_flattened_data()):
        assert bool(alpha) == (pixel == interior)
    mask_path = ART / 'BossHealthInnerMask.png'
    mask.save(prepared / mask_path)
    mask_guid = uuid.uuid4().hex
    Path(str(prepared / mask_path) + '.meta').write_text(metadata(ROOT / ART / 'ReferenceMeterTrack.png.meta', mask_guid), encoding='utf-8')
    assets = [str(mask_path), str(mask_path) + '.meta']
    hashes = {}
    for name in ['Red', 'Orange', 'Yellow']:
        path = ART / ('BossHealth' + name + '.png')
        old = Image.open(ROOT / path).convert('RGBA')
        color = old.getpixel((old.width // 2, old.height // 2))
        Image.new('RGBA', old.size, color).save(prepared / path)
        backup = OUT / 'backup/Main' / path
        backup.parent.mkdir(parents=True, exist_ok=True)
        backup.write_bytes((ROOT / path).read_bytes())
        hashes[str(path)] = hashlib.sha256((ROOT / path).read_bytes()).hexdigest()
        assets.append(str(path))
    # Older QA uses the original shared green sprite. Keep its color and drain direction,
    # replacing only its Boss copy with a solid source; do not change the player's shared art.
    legacy = ART / 'BossHealthLegacySolid.png'
    old = Image.open(ROOT / ART / 'ReferenceMeterFill.png').convert('RGBA')
    Image.new('RGBA', old.size, old.getpixel((old.width // 2, old.height // 2))).save(prepared / legacy)
    legacy_guid = uuid.uuid4().hex
    Path(str(prepared / legacy) + '.meta').write_text(metadata(ROOT / ART / 'ReferenceMeterFill.png.meta', legacy_guid, True), encoding='utf-8')
    assets.extend([str(legacy), str(legacy) + '.meta'])
    projects = {}
    for name, base, solid_guid in [('Main', ROOT, None), ('StageMapCleanupQA', ROOT / 'Logs/JourneyValidation/StageMapCleanupQA', legacy_guid)]:
        original, result, changed = patch_hud(base / HUD, mask_guid, solid_guid)
        backup = OUT / 'backup' / name / HUD
        backup.parent.mkdir(parents=True, exist_ok=True); backup.write_bytes(original)
        target = prepared / name / HUD
        target.parent.mkdir(parents=True, exist_ok=True); target.write_text(result, encoding='utf-8')
        projects[name] = dict(sourceSHA256=hashlib.sha256(original).hexdigest(), changedOriginalBlocks=changed)
    (OUT / 'prepared.json').write_text(json.dumps(dict(projects=projects, assets=assets, imageHashes=hashes), indent=2), encoding='utf-8')
    print('Prepared exact inner-contour masks for both authored HUD variants. No gameplay code or user layout changed.')


if __name__ == '__main__':
    main()

"""Explicit migration from the user's saved Childhood/Card03, never a runtime hook."""
from pathlib import Path
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT / 'Assets/Prefabs/UI/CollectionBook.prefab'
OUT = ROOT / 'outputs/collection-slot-layout-sync'


def main():
    original = BOOK.read_bytes()
    text = original.decode('utf-8-sig')
    newline = '\r\n' if '\r\n' in text else '\n'
    text = text.replace('\r\n', '\n')
    matches = list(re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S))
    blocks = {m[2]: m[0] for m in matches}
    types = {m[2]: m[1] for m in matches}

    def field(ident, name):
        return re.search(r'^  '+re.escape(name)+r': (.*)$', blocks[ident], re.M)[1]

    def ref(value):
        return re.search(r'fileID: (-?\d+)', value)[1]

    def replace(ident, name, value):
        blocks[ident], count = re.subn(r'(?m)(^  '+re.escape(name)+r': ).*$', lambda m: m[1]+value, blocks[ident])
        assert count == 1, (ident, name)

    rects = {ref(field(i, 'm_GameObject')): i for i in blocks if types[i] == '224' and '  m_GameObject:' in blocks[i]}
    names = {i: field(i, 'm_Name') for i in blocks if types[i] == '1' and '  m_Name:' in blocks[i]}
    children = {}
    for go, rect in rects.items():
        children.setdefault(ref(field(rect, 'm_Father')), []).append(go)

    def child(go, name):
        return next((c for c in children.get(rects[go], []) if names.get(c) == name), None)

    binding = next(i for i in blocks if '\n  groups:\n' in blocks[i])
    groups = re.search(r'\n  groups:\n(.*?)(?=\n  \w+:)', blocks[binding], re.S)[1]
    sample_group = re.search(r'^  - stage: 1\n    boss: 0\n(.*?)(?=^  - stage:|\Z)', groups, re.M | re.S)[1]
    sample_button = re.findall(r'^    - button: \{fileID: (-?\d+)', sample_group, re.M)[2]
    sample = ref(field(sample_button, 'm_GameObject'))
    sample_locked = child(sample, 'LockedState')
    sample_marker = child(sample_locked, 'UnknownMarker')
    sample_caption = child(sample_locked, 'LockedCaption')
    assert child(sample, 'CollectionStatus') is None and child(sample_locked, 'UnlockHint') is None
    sample_y = re.search(r'y: ([^}]+)', field(rects[sample], 'm_AnchoredPosition'))[1]
    marker_position = field(rects[sample_marker], 'm_AnchoredPosition')
    caption_position = field(rects[sample_caption], 'm_AnchoredPosition')
    guid = re.search(r'(?m)^guid: (\w+)', (ROOT/'Assets/Resources/JourneyUI/CollectionBook/UnknownQuestion.png.meta').read_text())[1]
    slots = re.findall(r'^    - button: \{fileID: (-?\d+)', groups, re.M)
    deleted = set()

    def remove_tree(go):
        for descendant in children.get(rects[go], []):
            remove_tree(descendant)
        deleted.add(go)
        for ident in blocks:
            if re.search(r'^  m_GameObject: \{fileID: '+go+r'\}$', blocks[ident], re.M):
                deleted.add(ident)

    for button in slots:
        go = ref(field(button, 'm_GameObject'))
        position = re.sub(r'y: [^}]+', 'y: '+sample_y, field(rects[go], 'm_AnchoredPosition'))
        replace(rects[go], 'm_AnchoredPosition', position)
        locked = child(go, 'LockedState')
        marker, caption = child(locked, 'UnknownMarker'), child(locked, 'LockedCaption')
        replace(rects[marker], 'm_AnchoredPosition', marker_position)
        replace(rects[caption], 'm_AnchoredPosition', caption_position)
        for parent, name in ((go, 'CollectionStatus'), (locked, 'UnlockHint')):
            target = child(parent, name)
            if target is not None:
                remove_tree(target)
        component = next(i for i in blocks if types[i] == '114' and re.search(r'^  m_GameObject: \{fileID: '+marker+r'\}$', blocks[i], re.M))
        body = blocks[component]
        color = re.search(r'^  m_fontColor: (.*)$', body, re.M)
        color = color[1] if color else field(component, 'm_Color')
        head = body[:body.index('  m_Material:')]
        head = re.sub(r'(m_Script: \{fileID: 11500000, guid: )\w+', r'\g<1>fe87c0e1cc204ed48ad3b37840f39efc', head)
        blocks[component] = head + f'''  m_Material: {{fileID: 0}}
  m_Color: {color}
  m_RaycastTarget: 0
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {{fileID: 21300000, guid: {guid}, type: 3}}
  m_Type: 0
  m_PreserveAspect: 1
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
'''

    blocks[binding] = re.sub(r'(?m)^(      (?:collectionStatus|lockedHint): )\{fileID: -?\d+\}', r'\g<1>{fileID: 0}', blocks[binding])
    for ident in blocks:
        if ident in deleted:
            continue
        blocks[ident] = re.sub(r'^  - \{fileID: (-?\d+)\}\n', lambda m: '' if m[1] in deleted else m[0], blocks[ident], flags=re.M)
    prefix = text[:matches[0].start()]
    updated = prefix + ''.join(blocks[m[2]] for m in matches if m[2] not in deleted)
    assert len(slots) == 22
    for ident in deleted:
        assert not re.search(r'fileID: '+ident+r'(?:[,}])', updated), 'Dangling reference '+ident
    assert BOOK.read_bytes() == original, 'Concurrent prefab edit; preserve source'
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / ('CollectionBook.before-'+hashlib.sha256(original).hexdigest()[:12]+'.prefab')
    if not backup.exists():
        backup.write_bytes(original)
    BOOK.write_bytes(updated.replace('\n', newline).encode('utf-8-sig' if original.startswith(b'\xef\xbb\xbf') else 'utf-8'))
    report = dict(sample='ChildhoodSleevePage/Card03', bound_slots=len(slots), slot_y=sample_y,
                  marker_position=marker_position, caption_position=caption_position,
                  removed_objects_and_components=len(deleted), question_sprite=guid)
    (OUT/'sync.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()

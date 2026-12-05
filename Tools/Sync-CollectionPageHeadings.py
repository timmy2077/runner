"""Explicitly sync the saved Childhood right-page headings; preserve other edits."""
from pathlib import Path
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT / 'Assets/Prefabs/UI/CollectionBook.prefab'
OUT = ROOT / 'outputs/collection-page-heading-sync'


def main():
    original = BOOK.read_bytes()
    text = original.decode('utf-8-sig')
    blocks = {m[2]: m for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S)}

    def field(ident, key):
        m = re.search(r'^  '+re.escape(key)+r': ([^\r\n]*)', blocks[ident][3], re.M)
        return m[1] if m else None

    def ref(value):
        return re.search(r'fileID: (-?\d+)', value)[1]

    names = {i: field(i, 'm_Name') for i, b in blocks.items() if b[1] == '1'}
    rects = {ref(field(i, 'm_GameObject')): i for i, b in blocks.items() if b[1] == '224' and field(i, 'm_GameObject')}
    children = {}
    for go, rect in rects.items():
        children.setdefault(ref(field(rect, 'm_Father')), {})[names.get(go)] = rect
    pages = {name: rects[go] for go, name in names.items() if name and name.endswith('SleevePage') and go in rects}
    sample = children[pages['ChildhoodSleevePage']]
    title = field(sample['PageHeading'], 'm_AnchoredPosition')
    description = field(sample['StageDescription'], 'm_AnchoredPosition')
    edits, changes = [], []
    for page in ('ChildhoodSleevePage', 'AdolescenceSleevePage', 'YoungAdultSleevePage', 'MiddleAgeSleevePage', 'BossSleevePage'):
        nodes = children[pages[page]]
        for name, value in ((('BossCaption' if page == 'BossSleevePage' else 'PageHeading'), title),
                            (('BossRightNote' if page == 'BossSleevePage' else 'StageDescription'), description)):
            ident = nodes[name]
            match = re.search(r'^  m_AnchoredPosition: ([^\r\n]*)', blocks[ident][3], re.M)
            if match[1] != value:
                edits.append((blocks[ident].start(3)+match.start(1), blocks[ident].start(3)+match.end(1), value))
                changes.append(dict(node=page+'/'+name, before=match[1], after=value))
    for start, end, value in sorted(edits, reverse=True):
        text = text[:start]+value+text[end:]
    assert BOOK.read_bytes() == original, 'Concurrent user edit; preserve source'
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / ('CollectionBook.before-'+hashlib.sha256(original).hexdigest()[:12]+'.prefab')
    if not backup.exists():
        backup.write_bytes(original)
    if edits:
        BOOK.write_bytes(text.encode('utf-8-sig' if original.startswith(b'\xef\xbb\xbf') else 'utf-8'))
    report = dict(sample='ChildhoodSleevePage', title=title, description=description, changes=changes)
    (OUT/'sync.json').write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf-8')
    print(json.dumps(report, ensure_ascii=False))


if __name__ == '__main__':
    main()

"""Copy only the authored childhood Card01/Sleeve size to the bound collectible slots."""
from pathlib import Path
import hashlib
import json
import re

ROOT = Path(__file__).resolve().parents[1]
BOOK = ROOT / 'Assets/Prefabs/UI/CollectionBook.prefab'
OUT = ROOT / 'outputs/collection-sleeve-size-sync'


def field(body, name):
    return re.search(r'^  '+name+r': (.*)$', body, re.M)[1]


def ref(value):
    return re.search(r'fileID: (\d+)', value)[1]


def main():
    original = BOOK.read_bytes()
    text = original.decode('utf-8-sig')
    blocks = {m[2]: m for m in re.finditer(r'^--- !u!(\d+) &(\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)', text, re.M | re.S)}
    binding = next(m[3] for m in blocks.values() if '\n  groups:\n' in m[3] and '\n  characterSpreads:\n' in m[3])
    groups = re.search(r'\n  groups:\n(.*?)(?=\n  \w+:)', binding, re.S)[1]
    buttons = re.findall(r'^    - button: \{fileID: (\d+)', groups, re.M)
    sample = re.search(r'^  - stage: 1\n    boss: 0\n.*?^    - button: \{fileID: (\d+)', groups, re.M | re.S)[1]
    rects = {ref(field(m[3], 'm_GameObject')): ident for ident, m in blocks.items()
             if m[1] == '224' and '\n  m_GameObject:' in m[3]}

    def sleeve(button):
        parent = rects[ref(field(blocks[button][3], 'm_GameObject'))]
        return next(m for m in blocks.values() if m[1] == '224'
                    and '\n  m_GameObject:' in m[3]
                    and ref(field(m[3], 'm_Father')) == parent
                    and field(blocks[ref(field(m[3], 'm_GameObject'))][3], 'm_Name') == 'Sleeve')

    size = field(sleeve(sample)[3], 'm_SizeDelta')
    edits = []
    for button in buttons:
        block = sleeve(button)
        match = re.search(r'^  m_SizeDelta: (.*)$', block[3], re.M)
        if match[1] != size:
            edits.append((block.start(3)+match.start(1), block.start(3)+match.end(1), size))
    for start, end, replacement in sorted(edits, reverse=True):
        text = text[:start]+replacement+text[end:]
    if BOOK.read_bytes() != original:
        raise RuntimeError('Prefab changed during sync; preserve current user edits.')
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / 'CollectionBook.before.prefab'
    if not backup.exists():
        backup.write_bytes(original)
    if edits:
        BOOK.write_bytes(text.encode('utf-8-sig' if original.startswith(b'\xef\xbb\xbf') else 'utf-8'))
    report = dict(sample='ChildhoodSleevePage/Card01/Sleeve', size=size, bound_slots=len(buttons),
                  updated_sleeves=len(edits), before_sha256=hashlib.sha256(original).hexdigest(),
                  after_sha256=hashlib.sha256(BOOK.read_bytes()).hexdigest())
    (OUT/'sync.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(report))


if __name__ == '__main__':
    main()

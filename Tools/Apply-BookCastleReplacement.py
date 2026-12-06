"""Install only four reviewed images/import settings after isolated Unity validation."""
from pathlib import Path
import hashlib
import json
import re
import shutil

root = Path(__file__).resolve().parent.parent
output = root / 'outputs/childhood-book-castle-update'
qa = root / 'Logs/JourneyValidation/StageMapCleanupQA'
plan = json.loads((output / 'plan.json').read_text(encoding='utf-8'))
digest = lambda path: hashlib.sha256(path.read_bytes()).hexdigest()
prefab = Path('Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab')
assert digest(root / prefab) == digest(qa / prefab) == plan['prefabHash'], 'Prefab changed; stop installation.'
log = (output / 'unity-validation.log').read_text(encoding='utf-8', errors='replace')
assert 'BOOK CASTLE IMPORT PASSED' in log and 'CHILDHOOD PREVIEW PASSED' in log
pending = []
for item in plan['items']:
    source = root / item['path']
    imported = qa / item['path']
    assert digest(source) == item['pngHash'] and digest(Path(str(source)+'.meta')) == item['metaHash'], 'Source changed; stop installation.'
    assert digest(imported) == digest(output / 'Prepared' / source.name), 'QA image differs from reviewed image.'
    metadata = Path(str(imported)+'.meta').read_text(encoding='utf-8-sig')
    assert re.search(r'^guid: (\w+)', metadata, re.M)[1] == item['guid']
    assert float(re.search(r'spritePixelsToUnits: ([\d.]+)', metadata)[1]) > 0
    pending.extend([(imported, source), (Path(str(imported)+'.meta'), Path(str(source)+'.meta'))])
for imported, source in pending:
    shutil.copy2(imported, source)
assert digest(root / prefab) == plan['prefabHash']
(output / 'applied.json').write_text(json.dumps({
    'prefabUnchanged': True,
    'files': [{ 'path': str(source.relative_to(root)), 'sha256': digest(source) } for _, source in pending]
}, ensure_ascii=False, indent=2), encoding='utf-8')
print('Installed four textures and import settings. Prefab bytes unchanged; all GUIDs preserved.')

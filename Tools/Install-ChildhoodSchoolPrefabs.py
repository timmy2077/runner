"""Install only missing prefab assets after isolated Unity validation and visual review."""
from pathlib import Path
import hashlib,json,zipfile
ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-school-set'
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
REL=Path('Assets/Prefabs/Obstacles/Childhood/SchoolSet')
assert (WORK/'prefab-validation.txt').read_text(encoding='utf-8').startswith('CHILDHOOD SCHOOL PREFABS PASSED')
manifest=json.loads((WORK/'manifest.json').read_text(encoding='utf-8'))
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
for key in ('preservedHashes','installedHashes'):
    for path,digest in manifest[key].items():assert sha(ROOT/path)==digest,path
assert len(list((QA/REL).rglob('*.prefab')))==16
targets=[(p,ROOT/p.relative_to(QA)) for p in (QA/REL).rglob('*') if p.is_file()]
targets.append((Path(str(QA/REL)+'.meta'),Path(str(ROOT/REL)+'.meta')))
for source,target in targets:assert source.exists() and not target.exists(),target
for source,target in targets:
    target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(source.read_bytes())
for key in ('preservedHashes','installedHashes'):
    for path,digest in manifest[key].items():assert sha(ROOT/path)==digest,path
manifest['prefabHashes']={str(target.relative_to(ROOT)):sha(target) for _,target in targets}
(WORK/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
with zipfile.ZipFile(WORK/'童年校园素材24种.zip','w',zipfile.ZIP_DEFLATED) as z:
    for item in manifest['sprites']:z.write(ROOT/item['file'],item['name']+'.png')
    z.write(WORK/'manifest.json','manifest.json')
print('PASS: installed 16 near/far gameplay prefabs; imported art and original obstacle/chunk hashes preserved.')

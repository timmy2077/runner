"""Install only the eight newly authored long-platform prefabs after isolated Unity validation."""
from pathlib import Path
import json,hashlib
ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-long-platforms'
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
assert (WORK/'prefab-validation.txt').read_text(encoding='utf-8').startswith('CHILDHOOD LONG PLATFORMS PASSED')
plan=json.loads((WORK/'plan.json').read_text(encoding='utf-8'))
installed=json.loads((WORK/'installed.json').read_text(encoding='utf-8'))
for p,d in {**plan['preservedHashes'],**installed}.items():assert sha(ROOT/p)==d,p
targets=[]
for item in plan['items']:
    for lane in ('Near','Far'):
        path=Path(plan['prefabFolder'])/'Platforms'/(item['id']+'_'+lane+'.prefab')
        for relative in (path,Path(str(path)+'.meta')):
            source=QA/relative;target=ROOT/relative;assert source.exists() and not target.exists(),target
            targets.append((source,target))
for source,target in targets:target.write_bytes(source.read_bytes())
for p,d in {**plan['preservedHashes'],**installed}.items():assert sha(ROOT/p)==d,p
(WORK/'prefab-installed.json').write_bytes(json.dumps({str(t.relative_to(ROOT)):sha(t) for _,t in targets},ensure_ascii=False,indent=2).encode('utf-8'))
print('PASS: eight NEW near/far long-platform prefabs installed; source assets and all short variants preserved.')

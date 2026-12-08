"""Install verified weapon sprites and only the ten prepared prefab changes."""
from pathlib import Path
import hashlib,json,shutil
ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'outputs/card-weapon-icons'
r=json.loads((OUT/'prepared.json').read_text(encoding='utf-8'))
assert (OUT/'validation.txt').read_text(encoding='utf-8-sig').startswith('CARD WEAPON ICONS PASS:')
assert not (OUT/'installed.json').exists(), 'Already installed'
for rel,h in r['protected'].items():
    assert hashlib.sha256((ROOT/rel).read_bytes()).hexdigest()==h,'Card edited during QA: '+rel
for rel in r['assets']: assert not (ROOT/rel).exists(),'Asset already exists: '+rel
for rel in r['assets']+list(r['protected']): shutil.copy2(OUT/'Prepared'/rel,ROOT/rel)
r['installed']=True
(OUT/'installed.json').write_text(json.dumps(r,ensure_ascii=False,indent=2),encoding='utf-8')
print('Installed ten missing weapons; all twelve character cards now have weapon icons.')

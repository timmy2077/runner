"""Install the tested Boss-only patch, guarding concurrent HUD edits."""
from pathlib import Path
import hashlib,json,shutil
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/boss-long-health-bars'
report=json.loads((OUT/'prepared.json').read_text(encoding='utf-8'))
assert (OUT/'validation.txt').read_text(encoding='utf-8-sig').startswith('BOSS LONG HEALTH BARS PASSED')
assert not (OUT/'installed.json').exists(), 'Already installed'
hud=ROOT/'Assets/Prefabs/UI/GameHUD.prefab'
assert hashlib.sha256(hud.read_bytes()).hexdigest()==report['sourceSHA256'], 'User HUD changed; rebase first'
for relative in report['assets']: assert not (ROOT/relative).exists(), 'Asset exists: '+relative
for relative in report['assets']: shutil.copy2(OUT/'Prepared'/relative,ROOT/relative)
shutil.copy2(OUT/'Prepared/Assets/Prefabs/UI/GameHUD.prefab',hud)
report['installedSHA256']=hashlib.sha256(hud.read_bytes()).hexdigest()
(OUT/'installed.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('Installed Boss-only long red/orange/yellow bars; player restored.')

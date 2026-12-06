"""Install the explicitly validated Boss assets and only ChunkSpawner scene bindings."""
from pathlib import Path
import hashlib
import json
import re

root=Path(__file__).resolve().parent.parent
qa=root/'Logs/JourneyValidation/StageMapCleanupQA'
out=root/'outputs/boss-arena'
baseline=json.loads((out/'source-hashes.json').read_text(encoding='utf-8-sig'))
digest=lambda p:hashlib.sha256(p.read_bytes()).hexdigest().upper()
assert (out/'validation.txt').read_text(encoding='utf-8').startswith('BOSS ARENA PASSED'), 'Runtime validation did not pass.'
assert re.search(r'^BOSS ARENA PASSED', (out/'unity-validation.log').read_text(encoding='utf-8',errors='replace'),re.M)
pending={}
for path in (out/'changed-assets.txt').read_text(encoding='utf-8-sig').splitlines():
    source=root/path
    assert path.startswith('Assets/') and '..' not in Path(path).parts
    assert (qa/path).is_file(), path
    if path in baseline: assert source.exists() and digest(source)==baseline[path], 'Source edited during QA: '+path
    else: assert not source.exists(), 'New asset path now occupied: '+path
    if source.exists() and path.endswith('.meta'):
        original=re.search(rb'^guid: (\w+)',source.read_bytes(),re.M)[1]
        assert original==re.search(rb'^guid: (\w+)',(qa/path).read_bytes(),re.M)[1], 'GUID changed: '+path
    pending[path]=(qa/path).read_bytes()

# Keep every HUD layout/color byte; update only the four optional Boss portrait bindings.
hud='Assets/Prefabs/UI/GameHUD.prefab'
hud_bytes=(root/hud).read_bytes()
portrait_pattern=rb'(?m)^  bossPortraits:\r?\n(?:  - [^\r\n]*\r?\n)+'
portraits=re.search(portrait_pattern,pending[hud])[0]
pending[hud]=re.sub(portrait_pattern,lambda _:portraits,hud_bytes,count=1)

# Unity scene serialization can touch unrelated editor data. Transfer only the existing
# ChunkSpawner component block, including removal of BossChunk from the ordinary groups.
spawner_guid=re.search(r'^guid: (\w+)',(root/'Assets/Script/Runtime/Generation/ChunkSpawner.cs.meta').read_text(),re.M)[1]
def spawner_block(data):
    blocks=re.split(rb'(?=^--- !u!)',data,flags=re.M)
    found=[b for b in blocks if b.startswith(b'--- !u!114 ') and ('guid: '+spawner_guid+',').encode() in b]
    assert len(found)==1
    return found[0]
for line in (out/'scene-bindings.txt').read_text(encoding='utf-8-sig').splitlines():
    path,guid,local_id=line.split('|')
    assert digest(root/path)==baseline[path], 'Scene edited during QA: '+path
    original=(root/path).read_bytes(); replacement=spawner_block((qa/path).read_bytes())
    assert ('guid: '+guid+',').encode() in replacement and b'  bossWarningSeconds: 2' in replacement
    pending[path]=original.replace(spawner_block(original),replacement,1)

backup=out/'Before'
for path,data in pending.items():
    target=root/path
    if target.exists():
        saved=backup/path;saved.parent.mkdir(parents=True,exist_ok=True)
        assert not saved.exists() or saved.read_bytes()==target.read_bytes(), 'Protect original backup: '+path
        saved.write_bytes(target.read_bytes())
for path,data in pending.items():
    target=root/path;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data)
(out/'applied.json').write_text(json.dumps({'files':[{'path':p,'sha256':digest(root/p)} for p in pending]},ensure_ascii=False,indent=2),encoding='utf-8')
print('Installed',len(pending),'validated files; preserved source GUIDs and unrelated scene/HUD edits.')

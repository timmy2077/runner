"""Install only the verified new BossCard branch and its data bindings, preserving authored HUD bytes."""
from pathlib import Path
import hashlib
import json
import re

root = Path(__file__).resolve().parents[1]
out = root / 'outputs/boss-health-hud'
source = root / 'Assets/Prefabs/UI/GameHUD.prefab'
qa = root / 'Logs/JourneyValidation/StageMapCleanupQA/Assets/Prefabs/UI/GameHUD.prefab'
assert not (out / 'applied.json').exists(), 'Already installed; edit the existing prefab in Unity.'
assert (out / 'validation.txt').read_text(encoding='utf-8').startswith('BOSS HEALTH HUD PASSED'), 'Runtime QA did not pass.'
before = source.read_bytes()
digest = lambda data: hashlib.sha256(data).hexdigest().upper()
assert digest(before) == (out / 'source-sha256.txt').read_text(encoding='utf-8-sig').strip(), 'HUD changed during QA; preserve edits.'
assert before == (out / 'GameHUD-before.prefab').read_bytes(), 'Backup mismatch.'
newline = b'\r\n' if b'\r\n' in before else b'\n'

def blocks(data):
    return {int(re.match(rb'--- !u!\d+ &(\d+)', block)[1]): block
            for block in re.split(rb'(?=^--- !u!)', data, flags=re.M) if block.startswith(b'--- !u!')}

old = blocks(before)
generated = blocks(qa.read_bytes())
new = {key: value for key, value in generated.items() if key not in old}
assert new and set(old).issubset(generated), 'Existing nodes were removed or reassigned.'
boss_go = [key for key, value in new.items() if b'  m_Name: BossCard\n' in value.replace(b'\r\n', b'\n')]
assert len(boss_go) == 1
boss_rect = [key for key, value in new.items() if value.startswith(b'--- !u!224 ') and
             re.search(rb'^  m_GameObject: \{fileID: '+str(boss_go[0]).encode()+rb'\}', value, re.M)]
assert len(boss_rect) == 1
boss_rect = boss_rect[0]
parent = int(re.search(rb'^  m_Father: \{fileID: (\d+)\}', new[boss_rect], re.M)[1])
assert parent in old and parent in generated
hud_id = [key for key, value in old.items() if b'  remainingProgress:' in value and b'  bossPortraits:' in value]
assert len(hud_id) == 1
hud_id = hud_id[0]
hud = old[hud_id]
for field in ('bossName', 'bossStatus', 'bossPortrait', 'bossProgress'):
    pattern = rb'(?m)^  '+field.encode()+rb': \{fileID: (\d+)\}'
    match = re.search(pattern, generated[hud_id])
    assert match and int(match[1]) in new, field
    hud, count = re.subn(pattern, lambda _: match[0], hud)
    assert count == 1
assert b'  bossCard:' not in hud, 'BossCard already bound.'
hud += b'  bossCard: {fileID: '+str(boss_go[0]).encode()+b'}'+newline

# Add exactly one child to the existing artwork transform; preserve every other node and reference.
parent_block = old[parent]
assert b'  m_Children: []' not in parent_block
parent_block, count = re.subn(rb'(?m)^  m_Father:',
    lambda _: b'  - {fileID: '+str(boss_rect).encode()+b'}'+newline+b'  m_Father:', parent_block)
assert count == 1
merged = before.replace(old[hud_id], hud, 1).replace(old[parent], parent_block, 1)
for block in new.values():
    normalized = block.replace(b'\r\n', b'\n')
    normalized = re.sub(rb'[ \t]+$', b'', normalized, flags=re.M)
    merged += normalized.replace(b'\n', newline)
merged_blocks = blocks(merged)
for key, value in old.items():
    if key not in (hud_id, parent):
        assert merged_blocks[key] == value, 'Existing HUD component changed: '+str(key)
assert len(merged_blocks) == len(old)+len(new)
for block in new.values():
    for local_id in re.findall(rb'\{fileID: (\d+)\}', block):
        assert int(local_id) == 0 or int(local_id) in merged_blocks, 'Unresolved local reference.'
source.write_bytes(merged)
(out / 'applied.json').write_text(json.dumps({
    'path': 'Assets/Prefabs/UI/GameHUD.prefab', 'beforeHash': digest(before),
    'afterHash': digest(merged), 'addedBlocks': len(new),
    'preservedExistingBlocks': len(old)-2,
    'bossNode': 'SafeArea/LevelHUDArtwork/BossCard'
}, indent=2), encoding='utf-8')
print('Installed verified BossCard; preserved all existing HUD blocks except new child/bindings.')

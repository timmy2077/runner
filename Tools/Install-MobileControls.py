"""Install only the validated new HUD branch and two bindings; keep existing authored blocks."""
from pathlib import Path
import hashlib
import json
import re

root = Path(__file__).resolve().parents[1]
out = root / 'outputs/runner-mobile-controls'
source = root / 'Assets/Prefabs/UI/GameHUD.prefab'
qa = root / 'Logs/JourneyValidation/StageMapCleanupQA/Assets/Prefabs/UI/GameHUD.prefab'
assert not (out / 'applied.json').exists(), 'Already installed; edit the existing prefab in Unity.'
assert (out / 'validation.txt').read_text().startswith('MOBILE CONTROLS PASSED'), 'Unity integration validation failed.'
before = source.read_bytes()
digest = lambda data: hashlib.sha256(data).hexdigest().upper()
assert digest(before) == (out / 'source-sha256.txt').read_text(encoding='utf-8-sig').strip(), 'HUD changed during validation; preserve user edits.'
assert before == (out / 'GameHUD-before.prefab').read_bytes(), 'Backup mismatch.'
newline = b'\r\n' if b'\r\n' in before else b'\n'

def blocks(data):
    return {int(re.match(rb'--- !u!\d+ &(\d+)', block)[1]): block
            for block in re.split(rb'(?=^--- !u!)', data, flags=re.M) if block.startswith(b'--- !u!')}

old = blocks(before)
generated = blocks(qa.read_bytes())
assert set(old).issubset(generated), 'Existing IDs removed/reassigned.'
new = {key: value for key, value in generated.items() if key not in old}
touch = [key for key, value in new.items() if b'  m_Name: TouchControls\n' in value.replace(b'\r\n', b'\n')]
assert len(touch) == 1
touch_id = touch[0]
touch_rect = [key for key, value in new.items() if value.startswith(b'--- !u!224 ')
              and re.search(rb'^  m_GameObject: \{fileID: '+str(touch_id).encode()+rb'\}', value, re.M)]
assert len(touch_rect) == 1
touch_rect = touch_rect[0]
parent = int(re.search(rb'^  m_Father: \{fileID: (\d+)\}', new[touch_rect], re.M)[1])
assert parent in old
screen_id = [key for key, value in old.items() if b'  touchControls:' in value and b'  actions:' in value]
assert len(screen_id) == 1
screen_id = screen_id[0]
screen = old[screen_id]
assert b'  touchControls: {fileID: 0}' in screen
screen = screen.replace(b'  touchControls: {fileID: 0}', b'  touchControls: {fileID: '+str(touch_id).encode()+b'}', 1)
for action in (15, 17):
    pattern = rb'(?m)^  - action: '+str(action).encode()+rb'\r?\n    button: \{fileID: (\d+)\}'
    current, proposed = re.search(pattern, screen), re.search(pattern, generated[screen_id])
    assert current and current[1] == b'0' and proposed and int(proposed[1]) in new, 'Missing/occupied binding.'
    replacement = proposed[0].replace(b'\r\n', b'\n').replace(b'\n', newline)
    screen = screen[:current.start()] + replacement + screen[current.end():]
parent_block = old[parent]
assert b'  m_Children: []' not in parent_block
parent_block, count = re.subn(rb'(?m)^  m_Father:',
    lambda _: b'  - {fileID: '+str(touch_rect).encode()+b'}'+newline+b'  m_Father:', parent_block)
assert count == 1
merged = before.replace(old[screen_id], screen, 1).replace(old[parent], parent_block, 1)
for block in new.values():
    merged += block.replace(b'\r\n', b'\n').replace(b'\n', newline)
after = blocks(merged)
for key, value in old.items():
    if key not in (screen_id, parent):
        assert after[key] == value, 'Unrelated authored component changed: '+str(key)
for block in new.values():
    for local_id in re.findall(rb'\{fileID: (\d+)\}', block):
        assert int(local_id) == 0 or int(local_id) in after, 'Unresolved local reference.'
source.write_bytes(merged)
(out / 'applied.json').write_text(json.dumps({
    'beforeHash': digest(before), 'afterHash': digest(merged), 'addedBlocks': len(new),
    'preservedExistingBlocks': len(old)-2,
    'updatedExistingBlocks': ['SafeArea children: append TouchControls', 'JourneyScreenView: Jump/Slide/touchControls only'],
    'path': 'Assets/Prefabs/UI/GameHUD.prefab'
}, indent=2))
print('Installed validated controls; retained all existing HUD visuals and bindings.')

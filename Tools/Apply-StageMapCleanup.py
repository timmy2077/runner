"""Install only checked independent map prefabs, then archive/remove the exact old assets.

Requires a successful isolated Unity migration plus six-stage runtime verification.
Every source asset must still match the captured baseline. Never runs automatically.
"""
from pathlib import Path
import hashlib
import json
import re
import shutil

ROOT=Path(__file__).resolve().parents[1]
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
OUT=ROOT/'outputs/stage-map-cleanup'
LEGACY=[f'Assets/Prefabs/Level{i}' for i in range(1,7)]+['Assets/Scenes/0.unity','Assets/Scenes/1.unity']


def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()


def removing(path):return any(path==p or path==p+'.meta' or path.startswith(p+'/') for p in LEGACY)


def main():
    assert not (OUT/'applied.json').exists(),'Already applied; preserve manual edits.'
    assert 'STAGE MAP CONSOLIDATION PASSED' in (OUT/'migration.txt').read_text(encoding='utf-8-sig')
    assert 'STAGE MAP RUNTIME PASSED' in (OUT/'runtime-validation.txt').read_text(encoding='utf-8-sig')
    manifest=json.loads((OUT/'migration.json').read_text(encoding='utf-8-sig'))
    assert set(manifest['deleted'])==set(LEGACY)
    baseline=json.loads((OUT/'source-baseline.json').read_text(encoding='utf-8'))
    for relative,expected in baseline.items():assert digest(ROOT/relative)==expected,'Source edited during migration: '+relative
    updates=[p for p in manifest['changed'] if not removing(p)]
    assert len([p for p in updates if p.startswith('Assets/Prefabs/StageMaps/')])==16
    for relative in updates:
        assert relative in baseline and (QA/relative).is_file()
        assert relative.startswith('Assets/Prefabs/StageMaps/') or (relative.startswith('Assets/Scenes/Start') and relative.endswith('.unity')) or relative=='Assets/Resources/LifeJourneySettings.asset'
        if relative.endswith('.prefab'):
            text=(QA/relative).read_text(encoding='utf-8-sig')
            assert not re.search(r'^PrefabInstance:',text,re.M),'New map is not independent: '+relative
    # The GUID stays fixed; changed subobject IDs have already been repaired by Unity QA.
    for p in (ROOT/'Assets/Prefabs/StageMaps').rglob('*.prefab.meta'):
        assert digest(p)==digest(QA/p.relative_to(ROOT))
    old_files=[]
    for relative in LEGACY:
        p=(ROOT/relative).resolve()
        assert p.is_relative_to((ROOT/'Assets').resolve())
        assert p.is_dir() if 'Prefabs/' in relative else p.is_file()
        files=list(p.rglob('*')) if p.is_dir() else [p]
        files.append(Path(str(p)+'.meta'))
        for f in files:
            if not f.is_file():continue
            rel=f.relative_to(ROOT).as_posix()
            assert rel in baseline,'Untracked new content in deletion target: '+rel
            old_files.append(rel)
    old_guids={re.search(r'^guid: (\w+)',(ROOT/p).read_text(encoding='utf-8-sig'),re.M)[1] for p in old_files if p.endswith('.meta')}
    # Verify exact candidate project contents before modifying the primary checkout.
    for p in (ROOT/'Assets').rglob('*'):
        if p.suffix not in ('.prefab','.unity','.asset','.anim','.controller','.mat'):continue
        rel=p.relative_to(ROOT).as_posix()
        if removing(rel):continue
        text=((QA/rel) if rel in updates else p).read_text(encoding='utf-8-sig')
        assert not old_guids.intersection(re.findall(r'guid: ([a-f0-9]{32})',text)),'Old reference remains: '+rel
    backup=OUT/'Before'
    assert not backup.exists(),'Backup must never be overwritten.'
    for relative in sorted(set(old_files+updates)):
        source=ROOT/relative;dest=backup/relative;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,dest)
    for relative in updates:shutil.copy2(QA/relative,ROOT/relative)
    # All directory targets were resolved and verified above; remove only the fixed list.
    for relative in LEGACY:
        p=(ROOT/relative).resolve()
        assert p.is_relative_to((ROOT/'Assets').resolve())
        if p.is_dir():shutil.rmtree(p)
        else:p.unlink()
        Path(str(p)+'.meta').unlink()
    for relative in updates:assert digest(ROOT/relative)==digest(QA/relative)
    for relative,expected in baseline.items():
        if relative not in updates and not removing(relative):assert digest(ROOT/relative)==expected
    report=dict(passed=True,updated=updates,removed=LEGACY,archived_files=len(old_files),
                backup=str(backup),active_map_guids_preserved=True,stage_images_unchanged=True,
                independently_verified_in_unity=True)
    (OUT/'applied.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(report,ensure_ascii=False,indent=2))


if __name__=='__main__':main()

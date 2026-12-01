"""Install verified assets only, refusing to overwrite concurrent prefab/script edits."""
from pathlib import Path
import hashlib, json, shutil, zipfile

root=Path(__file__).resolve().parents[1]
qa=root/'Logs/JourneyValidation/SettingsReferenceQA'
out=root/'outputs/font-clarity'
assert 'FONT CLARITY VALIDATION PASSED' in (out/'validation.txt').read_text(encoding='utf-8')
data=json.loads((qa/'font-migration.json').read_text(encoding='utf-8'))
hashes=json.loads((out/'source-hashes.json').read_text())
for name in data['changes']:
    assert hashlib.sha256((root/name).read_bytes()).hexdigest()==hashes[name], f'Newer edits preserved: {name}'
files=list(data['changes'])+['Assets/Script/Runtime/UI/JourneyUIFont.cs','Assets/Script/Runtime/UI/JourneyUIFont.cs.meta',
    'Assets/Resources/JourneyUI/Fonts.meta',
    'Assets/Resources/JourneyUI/MainMenuReference/MainMenuHandwritingSDF.asset',
    'Assets/Resources/JourneyUI/MainMenuReference/SkyMeadow.png',
    'Assets/Resources/JourneyUI/MainMenuReference/SkyMeadow.png.meta']
files+= [str(p.relative_to(qa)).replace('\\','/') for p in (qa/'Assets/Resources/JourneyUI/Fonts').iterdir() if p.is_file()]
backup=out/'before-project-fonts.zip'
assert not backup.exists(),'An installation backup already exists; inspect before reinstalling.'
with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED) as z:
    for name in files:
        if (root/name).exists():z.write(root/name,name)
for name in files:
    dst=root/name;dst.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(qa/name,dst)
(out/'installed-files.json').write_text(json.dumps(files,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'Installed {len(files)} verified files. Backup: {backup}')

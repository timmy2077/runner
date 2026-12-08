"""Create a source-only cold-import project; support long Unity asset paths."""
from pathlib import Path
import json
import os
import shutil
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'outputs/render-portability'
QA = ROOT / 'Logs/JourneyValidation/RenderPortabilityQA'


def main():
    assert not QA.exists(), 'Use a new project for a true cold import; never overwrite an open QA project'
    OUTPUT.mkdir(parents=True, exist_ok=True)
    QA.mkdir(parents=True)
    archive = OUTPUT / 'repository-source.zip'
    revision = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
    subprocess.run(['git', 'archive', '--format=zip', '--output=' + str(archive), 'HEAD',
                    'Assets', 'Packages', 'ProjectSettings'], cwd=ROOT, check=True)
    destination = Path('\\\\?\\' + str(QA)) if os.name == 'nt' else QA
    with zipfile.ZipFile(archive) as bundle:
        for entry in bundle.infolist():
            parts = Path(entry.filename).parts
            assert '..' not in parts and parts[0] in ['Assets', 'Packages', 'ProjectSettings']
            path = destination.joinpath(*parts)
            if entry.is_dir():
                path.mkdir(parents=True, exist_ok=True)
            else:
                path.parent.mkdir(parents=True, exist_ok=True)
                with bundle.open(entry) as source, path.open('wb') as target:
                    shutil.copyfileobj(source, target)
    for name in ['manifest.json', 'packages-lock.json']:
        shutil.copy2(ROOT / 'Packages' / name, QA / 'Packages' / name)
    shutil.copy2(ROOT / 'Tools/Validate-RenderPortability.cs', QA / 'Assets/Editor/RenderPortabilityValidation.cs')
    assert not (QA / 'Library').exists()
    (OUTPUT / 'source.json').write_text(json.dumps(dict(revision=revision, copiedLibrary=False,
        packageOverrides=['manifest.json', 'packages-lock.json']), indent=2), encoding='utf-8')
    print('Prepared source-only project: ' + str(QA))


if __name__ == '__main__':
    main()

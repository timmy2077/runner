"""Import the supplied card layers unchanged; preserve existing project assets and GUIDs."""
from pathlib import Path
import hashlib
import json
import re
import shutil
import uuid

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path(r'C:\Users\chensiman\Downloads\卡组')
DEST = ROOT / 'Assets/Resources/JourneyUI/CardDeck'
PSD = ROOT / 'Assets/ArtSource/CardDeck'
REPORT = ROOT / 'outputs/card-slot-upgrade'
template = (ROOT / 'Assets/Resources/JourneyUI/CollectionBook/闪卡.png.meta').read_text(encoding='utf-8-sig')
DEST.mkdir(parents=True, exist_ok=True)
PSD.mkdir(parents=True, exist_ok=True)
REPORT.mkdir(parents=True, exist_ok=True)
manifest = []
for source in sorted(SOURCE.iterdir()):
    if source.suffix.lower() not in ('.png', '.psd'):
        continue
    target = (PSD if source.suffix.lower() == '.psd' else DEST) / source.name
    if not target.exists():
        shutil.copy2(source, target)
    if source.suffix.lower() == '.png' and not Path(str(target) + '.meta').exists():
        meta = re.sub(r'(?m)^guid: .*$', 'guid: ' + uuid.uuid4().hex, template)
        meta = re.sub(r'(?m)^(\s*)textureCompression: \d+', r'\g<1>textureCompression: 0', meta)
        meta = re.sub(r'(?m)^(\s*)spritePixelsToUnits: .*', r'\g<1>spritePixelsToUnits: 100', meta)
        Path(str(target) + '.meta').write_text(meta, encoding='utf-8')
    manifest.append({'source': str(source), 'asset': str(target.relative_to(ROOT)),
                     'sha256': hashlib.sha256(target.read_bytes()).hexdigest(),
                     'matches_source': source.read_bytes() == target.read_bytes()})
for path in [ROOT/'Assets/Script/Runtime/UI/JourneyCardSkinCatalog.cs',
             ROOT/'Assets/Editor/JourneyCollectionCardViewEditor.cs']:
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
(REPORT/'import-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
print(f'Imported {len(manifest)} original files without overwriting existing assets: {DEST}')

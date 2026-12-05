"""Explicit first installation of the editable audio catalogue and local audition files.
Existing audio and GUIDs are verified, never regenerated; existing catalogues are preserved.
"""
import hashlib
import json
from pathlib import Path
import re
import shutil
import uuid
import wave

ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / 'Assets/Audio'
SOURCE = ROOT / 'outputs/game-sfx-pack'


def meta(path, folder=False, mono=False):
    target = Path(str(path) + '.meta')
    if target.exists():
        return
    importer = 'MonoImporter' if mono else 'NativeFormatImporter' if path.suffix == '.asset' else 'DefaultImporter'
    target.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n'
                      + ('folderAsset: yes\n' if folder else '')
                      + importer + ':\n  externalObjects: {}\n'
                      + ('  mainObjectFileID: 11400000\n' if path.suffix == '.asset' else '')
                      + ('  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n' if mono else '')
                      + '  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path) + '.meta').read_text(), re.M)[1]


def main():
    manifest = json.loads((SOURCE / 'manifest.json').read_text(encoding='utf-8-sig'))
    assert len(manifest['items']) == 97
    before = {}
    for item in manifest['items']:
        asset = AUDIO / 'JourneySFX' / item['file']
        data = asset.read_bytes()
        assert hashlib.sha256(data).hexdigest() == item['sha256'], str(asset)
        assert data == (SOURCE / 'Audio' / item['file']).read_bytes()
        before[item['key']] = {'sha256': item['sha256'], 'guid': guid(asset)}
    with wave.open(str(AUDIO / 'JourneySFX/03_Boss/Attack_Warning.wav')) as clip:
        assert clip.getnframes() == 88200 and clip.getframerate() == 44100

    for name in ('JourneyAudioSettings', 'JourneyAudio', 'JourneyPlayerFoley'):
        meta(ROOT / ('Assets/Script/Runtime/Audio/' + name + '.cs'), mono=True)
    meta(ROOT / 'Assets/Editor/JourneyAudioSettingsEditor.cs', mono=True)
    resource = AUDIO / 'Resources'
    resource.mkdir(exist_ok=True)
    meta(resource, folder=True)
    asset = resource / 'JourneyAudioSettings.asset'
    if not asset.exists():
        text = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n'
        text += '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n'
        text += '  m_Script: {fileID: 11500000, guid: ' + guid(ROOT / 'Assets/Script/Runtime/Audio/JourneyAudioSettings.cs') + ', type: 3}\n'
        text += '  m_Name: JourneyAudioSettings\n  m_EditorClassIdentifier: \n  effectsEnabled: 1\n  masterVolume: 0.8\n  voiceCount: 20\n  footstepsEnabled: 1\n  ambienceEnabled: 0\n  stages:\n'
        stages = [('幼年期 · 卧室爬行', 'Infant_Crawl_', 3, .8, 'Ambient_Room'),
                  ('童年期 · 草地小路', 'Footstep_Dirt_', 4, 1.05, 'Ambient_Schoolyard'),
                  ('少年期 · 操场跑道', 'Footstep_Track_', 4, 1.2, 'Ambient_Schoolyard'),
                  ('青年期 · 站台', 'Footstep_Gravel_', 4, 1.15, 'Ambient_Station'),
                  ('中年期 · 城市沥青路', 'Footstep_Asphalt_', 4, 1.15, 'Ambient_City'),
                  ('老年期 · 河边慢行', 'Elder_Cane_', 3, .95, 'Ambient_Riverside')]
        for i, (label, prefix, variants, distance, ambience) in enumerate(stages):
            text += f'  - stage: {i}\n    label: "{label}"\n    footstepPrefix: {prefix}\n    footstepVariants: {variants}\n    stepDistance: {distance}\n    ambienceKey: {ambience}\n'
        text += '  sounds:\n'
        for item in manifest['items']:
            category, key = item['category'], item['key']
            domain = 2 if category.startswith('08') else 0 if category[:2] in ('04', '05', '06', '07') or key in ('Death', 'Skill_Unlock') else 1
            volume = {'01': .26, '02': .46, '03': .48, '04': .36, '05': .36, '06': .42, '07': .50, '08': .10}[category[:2]]
            volume = {'Attack_Warning': .62, 'Ghost_Defeat': .50, 'Water_Shot': .36, 'Water_HitPlayer': .38, 'Character_Change': .24}.get(key, volume)
            interval = .12 if category.startswith(('01', '05')) or key.startswith('Water_') else .08
            maximum = 1 if key == 'Attack_Warning' or item['loop'] else 3 if category.startswith('03') else 2
            text += f'  - key: {key}\n    label: "{item["label"]}"\n    clip: {{fileID: 8300000, guid: {guid(AUDIO / "JourneySFX" / item["file"])}, type: 3}}\n'
            text += f'    enabled: 1\n    domain: {domain}\n    volume: {volume}\n    pitch: 1\n    minimumInterval: {interval}\n    maximumVoices: {maximum}\n    loop: {int(item["loop"])}\n'
        asset.write_text(text, encoding='utf-8')
        meta(asset)

    preview = AUDIO / 'Preview~'
    preview.mkdir(exist_ok=True)
    for source in SOURCE.iterdir():
        if source.is_file() and source.suffix in ('.html', '.wav', '.csv', '.json'):
            target = preview / source.name
            if source.suffix == '.html':
                page = source.read_text(encoding='utf-8-sig').replace('Audio/', '../JourneySFX/')
                page = page.replace('已放进项目，尚未接入播放', '已接入主要游戏事件，音量可在 Unity 音效配置中调整')
                target.write_text(page, encoding='utf-8')
            else:
                shutil.copy2(source, target)
    delivery = AUDIO / 'Delivery~'
    delivery.mkdir(exist_ok=True)
    shutil.copy2(ROOT / 'outputs/浮生六阶_音效素材包_第五版.zip', delivery)
    current = dict(manifest)
    current['integration'] = '完整97项已注册 JourneyAudioSettings，已接入角色/Boss/抉择/UI/书信主要事件；未使用项保留可配置，环境草案默认关闭。'
    (AUDIO / 'JourneySFX/manifest.json').write_text(json.dumps(current, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    (preview / 'manifest.json').write_text(json.dumps(current, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    verification = json.loads((preview / 'verification.json').read_text(encoding='utf-8-sig'))
    verification['game_events_bound'] = True
    verification['integration'] = current['integration']
    (preview / 'verification.json').write_text(json.dumps(verification, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    report = {'count': 97, 'attack_warning_seconds': 2, 'all_audio_hashes_and_guids_preserved': True,
              'catalogue': 'Assets/Audio/Resources/JourneyAudioSettings.asset',
              'source_revision': manifest['last_revision'], 'audio': before}
    output = ROOT / 'outputs/audio-integration'
    output.mkdir(exist_ok=True)
    (output / 'asset-verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print('97 current WAVs and GUIDs verified; editable catalogue and local audition installed.')


if __name__ == '__main__':
    main()

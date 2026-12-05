"""Explicit revision: distinct menu composition, silent collection/ending, preserve six stage cues.
Backups and hashes make the requested replacement reviewable. Refuses a repeated migration.
"""
from pathlib import Path
import csv
import hashlib
import importlib.util
import json
import re
import shutil
import subprocess
import wave
import zipfile

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('journey_music_builder',ROOT/'Tools/Build-JourneyMusic.py')
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)


def main():
    output=ROOT/'outputs/music-revision02'
    if output.exists():raise SystemExit('Revision already applied; current assets preserved.')
    old=json.loads((b.DEST/'manifest.json').read_text(encoding='utf-8'))
    assert old['count']==9
    kept={t['file']:hashlib.sha256((b.DEST/(t['file']+'.ogg')).read_bytes()).hexdigest()
          for t in old['items'] if t['key'] not in ('MainMenu','Collection','Ending')}
    meta_hashes={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in b.DEST.glob('*.ogg.meta')}
    output.mkdir(parents=True)
    shutil.copytree(b.DEST,output/'Before/JourneyMusic')
    shutil.copy2(b.AUDIO/'Resources/JourneyMusicSettings.asset',output/'Before/JourneyMusicSettings.asset')
    for directory in ('MIDI','Masters'):
        target=output/'Before'/directory;target.mkdir()
        for p in (b.SOURCES/directory).glob('01_MainMenu.*'):shutil.copy2(p,target/p.name)
    track=b.TRACKS[0]
    events,parts=b.compose_menu(track)
    b.save_midi(track,events,parts,b.SOURCES/'MIDI/01_MainMenu.mid')
    (b.SOURCES/'MIDI/01_MainMenu.json').write_text(json.dumps(dict(track,parts=parts,notes=events),ensure_ascii=False),encoding='utf-8')
    samples=b.render(track,events,parts)
    wav=b.SOURCES/'Masters/01_MainMenu.wav'
    with wave.open(str(wav),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(b.SR)
        f.writeframes((b.np.clip(samples,-.999,.999)*32767).astype('<i2').tobytes())
    ogg=b.DEST/'01_MainMenu.ogg'
    subprocess.run([b.imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-y','-i',str(wav),'-c:a','libvorbis','-q:a','6',str(ogg)],check=True)
    menu=dict(track,duration=len(samples)/b.SR,samples=len(samples),peak=float(b.np.max(b.np.abs(samples))),
              rms=float(b.np.sqrt(b.np.mean(samples.astype(b.np.float64)**2))),
              seam_delta=float(b.np.max(b.np.abs(samples[0]-samples[-1]))),midi_notes=len(events),
              sha256=hashlib.sha256(ogg.read_bytes()).hexdigest(),guid=b.guid(ogg))
    manifest=dict(old,count=7,composition='Independent F-major 3/4 menu theme plus six related stage cues; collection and ending have no BGM.',
                  revision='menu-independent02',silent_contexts=['Collection','Ending'],
                  items=[menu]+[t for t in old['items'] if t['key'] not in ('MainMenu','Collection','Ending')])
    (b.DEST/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    # Archive obsolete files outside Unity import; do not leave unused music references in Resources.
    unused=b.SOURCES/'Unused';unused.mkdir(exist_ok=True)
    for stem in ('08_Collection','09_Ending'):
        for p in list(b.DEST.glob(stem+'.*'))+list((b.SOURCES/'MIDI').glob(stem+'.*'))+list((b.SOURCES/'Masters').glob(stem+'.*')):
            target=unused/p.name
            assert not target.exists()
            shutil.move(str(p),str(target))
    asset=b.AUDIO/'Resources/JourneyMusicSettings.asset'
    text=asset.read_text(encoding='utf-8-sig').replace('主界面 · 浮生 · 初见','主界面 · 纸鸢与晨光（独立旋律）')
    for context,label in [(7,'图鉴（无背景音乐）'),(8,'结局（无背景音乐）')]:
        pattern=rf'  - context: {context}\n.*?(?=  - context:|\Z)'
        replacement=f'  - context: {context}\n    label: "{label}"\n    clip: {{fileID: 0}}\n    enabled: 0\n    volume: 0\n    loop: 0\n'
        text,count=re.subn(pattern,lambda _:replacement,text,flags=re.S);assert count==1
    asset.write_text(text,encoding='utf-8')
    with (b.DEST/'音乐清单.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['场景','曲名','BPM','时长秒','乐器','情绪','循环','文件'])
        for t in manifest['items']:w.writerow([t['scene'],t['title'],t['bpm'],round(t['duration'],3),t['instruments'],t['mood'],t['loop'],t['file']+'.ogg'])
        w.writerow(['图鉴','无背景音乐','','','','','','']);w.writerow(['结局','无背景音乐','','','','','',''])
    page_path=b.AUDIO/'MusicPreview~/音乐试听.html'
    previous=page_path.read_text(encoding='utf-8')
    head=previous[:previous.index('<article>')]
    head=head.replace('九场景音乐试听','七首音乐试听').replace('九场景音乐','主界面与六时期音乐')
    head=re.sub(r'<p>.*?</p>','<p>主界面为独立 F 大调三拍子旋律，六时期保留各自音乐。图鉴和结局无背景音乐。每首保留可编辑 MIDI 和 WAV 母带。</p>',head,count=1)
    page=head
    for t in manifest['items']:
        page+=f'<article><h2>{t["scene"]} · {t["title"]}</h2><p>{t["instruments"]}<br>{t["mood"]} · {t["bpm"]} BPM · {t["duration"]:.1f} 秒</p><audio controls preload="none" loop src="../JourneyMusic/{t["file"]}.ogg?v=menu-independent02"></audio></article>'
    page+='<p>图鉴、结局：无背景音乐；界面和书本音效继续正常播放。</p>'
    page+=previous[previous.index('<script>'):]
    page_path.write_text(page,encoding='utf-8')
    package=b.AUDIO/'Delivery~/浮生六阶_七首音乐包_第二版.zip'
    with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
        for p in b.DEST.rglob('*'):
            if p.is_file() and p.suffix!='.meta':z.write(p,'JourneyMusic/'+p.relative_to(b.DEST).as_posix())
        for p in (b.SOURCES/'MIDI').iterdir():z.write(p,'EditableMIDI/'+p.name)
        z.writestr('音乐试听.html',page.replace('../JourneyMusic/','JourneyMusic/'))
    assert len(list(b.DEST.glob('*.ogg')))==7
    for stem,h in kept.items():assert hashlib.sha256((b.DEST/(stem+'.ogg')).read_bytes()).hexdigest()==h
    for stem in ['01_MainMenu']+list(kept):
        assert hashlib.sha256((b.DEST/(stem+'.ogg.meta')).read_bytes()).hexdigest()==meta_hashes[stem+'.ogg.meta']
    assert menu['seam_delta']<1e-5 and menu['peak']<.9
    report=dict(passed=True,active_tracks=7,menu=menu,all_six_stage_audio_unchanged=True,
                all_active_audio_guids_preserved=True,silent_contexts=manifest['silent_contexts'],package=str(package),before_hashes=kept)
    (output/'verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print('Installed distinct F-major 3/4 menu track; collection/ending silent; six stage tracks and seven GUIDs preserved.')


if __name__=='__main__':main()

"""Explicit menu legato revision and independent collection score. Preserve user configuration.

Back up before installing; preserve six stage audio, active GUIDs and all SFX.
Refuse to repeat the migration over subsequently edited assets.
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
spec=importlib.util.spec_from_file_location('builder',ROOT/'Tools/Build-JourneyMusic.py')
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)


def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()


def lead_gaps(events,bpm):
    lead=sorted(e for e in events if e[1]==0)
    gaps=[max(0,right[0]-left[0]-left[3])*60/bpm for left,right in zip(lead,lead[1:])]
    return dict(over_100ms=sum(g>.1 for g in gaps),maximum_ms=max(gaps)*1000)


def main():
    output=ROOT/'outputs/music-smooth03'
    if output.exists():raise SystemExit('Revision already applied; existing edits preserved.')
    old=json.loads((b.DEST/'manifest.json').read_text(encoding='utf-8'))
    assert old['count']==7
    settings=b.AUDIO/'Resources/JourneyMusicSettings.asset'
    original_settings=settings.read_text(encoding='utf-8-sig')
    kept={t['file']:digest(b.DEST/(t['file']+'.ogg')) for t in old['items'] if t['key']!='MainMenu'}
    sfx={p:digest(p) for p in (b.AUDIO/'JourneySFX').rglob('*.wav')}
    guids={p.name:digest(p) for p in b.DEST.glob('*.ogg.meta')}
    output.mkdir(parents=True)
    shutil.copytree(b.DEST,output/'Before/JourneyMusic')
    shutil.copy2(settings,output/'Before/JourneyMusicSettings.asset')
    for folder in ['MIDI','Masters']:
        (output/'Before'/folder).mkdir()
        for p in (b.SOURCES/folder).glob('01_MainMenu.*'):shutil.copy2(p,output/'Before'/folder/p.name)
    previous=json.loads((b.SOURCES/'MIDI/01_MainMenu.json').read_text(encoding='utf-8'))
    rendered=[]
    for track in (b.TRACKS[0],b.TRACKS[-1]):
        print('Rendering',track['title'],flush=True)
        events,parts=b.compose(track)
        assert lead_gaps(events,track['bpm'])['over_100ms']==0
        b.save_midi(track,events,parts,b.SOURCES/'MIDI'/(track['file']+'.mid'))
        (b.SOURCES/'MIDI'/(track['file']+'.json')).write_text(json.dumps(dict(track,parts=parts,notes=events),ensure_ascii=False),encoding='utf-8')
        pcm=b.render(track,events,parts)
        wav=b.SOURCES/'Masters'/(track['file']+'.wav')
        with wave.open(str(wav),'wb') as f:
            f.setnchannels(2);f.setsampwidth(2);f.setframerate(b.SR)
            f.writeframes((b.np.clip(pcm,-.999,.999)*32767).astype('<i2').tobytes())
        ogg=b.DEST/(track['file']+'.ogg')
        subprocess.run([b.imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-y','-i',str(wav),'-c:a','libvorbis','-q:a','6',str(ogg)],check=True)
        if not Path(str(ogg)+'.meta').exists():
            archived=b.SOURCES/'Unused'/(ogg.name+'.meta')
            if archived.exists():shutil.copy2(archived,Path(str(ogg)+'.meta'))
            else:b.meta(ogg)
        raw=subprocess.run([b.imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-i',str(ogg),'-f','f32le','-ac','2','-ar',str(b.SR),'-'],stdout=subprocess.PIPE,check=True).stdout
        encoded=b.np.frombuffer(raw,dtype='<f4').reshape(-1,2)
        blocks=encoded[:len(encoded)//4410*4410].reshape(-1,4410,2)
        rms_blocks=b.np.sqrt(b.np.mean(blocks**2,axis=(1,2)))
        assert len(encoded)==len(pcm) and float(b.np.max(b.np.abs(encoded)))<.95
        assert float(b.np.max(b.np.abs(encoded[0]-encoded[-1])))<.01
        assert int(b.np.count_nonzero(rms_blocks<1e-5))==0
        rendered.append(dict(track,duration=len(pcm)/b.SR,samples=len(pcm),peak=float(b.np.max(b.np.abs(pcm))),
                             rms=float(b.np.sqrt(b.np.mean(pcm.astype(b.np.float64)**2))),seam_delta=float(b.np.max(b.np.abs(pcm[0]-pcm[-1]))),
                             encoded_peak=float(b.np.max(b.np.abs(encoded))),encoded_seam_delta=float(b.np.max(b.np.abs(encoded[0]-encoded[-1]))),
                             silent_100ms_windows=int(b.np.count_nonzero(rms_blocks<1e-5)),lead_gaps=lead_gaps(events,track['bpm']),
                             midi_notes=len(events),sha256=digest(ogg),guid=b.guid(ogg)))
    items=[rendered[0]]+[t for t in old['items'] if t['key']!='MainMenu']+[rendered[1]]
    manifest=dict(old,count=8,composition='Independent legato F-major menu, independent Bb-major collection, six stage cues; ending has no BGM.',
                  revision='smooth-collection03',silent_contexts=['Ending'],items=items)
    (b.DEST/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    entry=rendered[1]
    block=f'  - context: 7\n    label: "图鉴 · {entry["title"]}（独立旋律）"\n    clip: {{fileID: 8300000, guid: {entry["guid"]}, type: 3}}\n    enabled: 1\n    volume: {entry["volume"]}\n    loop: 1\n'
    config,n=re.subn(r'  - context: 7\n.*?(?=  - context:|\Z)',lambda _:block,original_settings,flags=re.S)
    assert n==1
    settings.write_text(config,encoding='utf-8')
    with (b.DEST/'音乐清单.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['场景','曲名','BPM','时长秒','乐器','情绪','循环','文件'])
        for t in items:w.writerow([t['scene'],t['title'],t['bpm'],round(t['duration'],3),t['instruments'],t['mood'],t['loop'],t['file']+'.ogg'])
        w.writerow(['结局','无背景音乐','','','','','',''])
    preview=b.AUDIO/'MusicPreview~/音乐试听.html'
    oldpage=preview.read_text(encoding='utf-8')
    head=oldpage[:oldpage.index('<article>')].replace('七首音乐试听','八首音乐试听').replace('主界面与六时期音乐','主界面、图鉴与六时期音乐')
    head=re.sub(r'<p>.*?</p>','<p>主界面改为连奏钢琴和流动和弦；图鉴使用独立的舒缓旋律《纸页间的微光》。六时期保留原曲，结局无背景音乐。</p>',head,count=1)
    page=head
    for t in items:
        page+=f'<article><h2>{t["scene"]} · {t["title"]}</h2><p>{t["instruments"]}<br>{t["mood"]} · {t["bpm"]} BPM · {t["duration"]:.1f} 秒</p><audio controls preload="none" loop src="../JourneyMusic/{t["file"]}.ogg?v=smooth-collection03"></audio></article>'
    page+='<p>结局无背景音乐。图鉴的翻书与操作音效正常播放。</p>'+oldpage[oldpage.index('<script>'):]
    preview.write_text(page,encoding='utf-8')
    package=b.AUDIO/'Delivery~/浮生六阶_八首音乐包_第三版.zip'
    with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
        for p in b.DEST.rglob('*'):
            if p.is_file() and p.suffix!='.meta':z.write(p,'JourneyMusic/'+p.relative_to(b.DEST).as_posix())
        for p in (b.SOURCES/'MIDI').iterdir():z.write(p,'EditableMIDI/'+p.name)
        z.writestr('音乐试听.html',page.replace('../JourneyMusic/','JourneyMusic/'))
        guide=ROOT/'Assets/Documention/音乐配置与使用指引.md'
        if guide.exists():z.write(guide,guide.name)
    for stem,h in kept.items():assert digest(b.DEST/(stem+'.ogg'))==h
    for p,h in sfx.items():assert digest(p)==h
    for name,h in guids.items():assert digest(b.DEST/name)==h
    assert len(list(b.DEST.glob('*.ogg')))==8
    report=dict(passed=True,active_tracks=8,rendered=rendered,old_menu_lead_gaps=lead_gaps(previous['notes'],previous['bpm']),
                six_stage_audio_unchanged=True,sfx_unchanged=len(sfx),existing_music_guids_preserved=True,silent_contexts=['Ending'],package=str(package))
    (output/'verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print('PASS: legato menu, independent collection, six stage cues and SFX preserved.',flush=True)


if __name__=='__main__':main()

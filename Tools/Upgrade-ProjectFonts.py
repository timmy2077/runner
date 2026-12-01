"""Explicit isolated migration: retains component IDs, bindings and all RectTransforms."""
from pathlib import Path
import argparse, re, json

parser = argparse.ArgumentParser()
parser.add_argument('--root', required=True)
args = parser.parse_args()
root = Path(args.root).resolve()
assert (root/'font-manifest.tsv').exists(), 'Prepare font assets in the isolated QA project first.'
native = '5f7201a12d95ffc409449d95f23cf332'
tmp = 'f4688fdb7df04437aeb418b961361dc5'
manifest = {v[0]: v[1:] for v in (line.split('\t') for line in (root/'font-manifest.tsv').read_text().splitlines())}
font_paths = {}
for p in (root/'Assets').rglob('*.meta'):
    if p.with_suffix('').suffix.lower() not in ('.ttf','.otf'): continue
    font_paths[re.search(r'guid: (\w+)',p.read_text())[1]] = str(p.with_suffix('')).replace('\\','/')

template_src=(root/'Assets/Prefabs/UI/MainMenu.prefab').read_text(encoding='utf-8-sig')
template=next(b for b in re.split(r'(?=^--- !u!)',template_src,flags=re.M) if 'm_fontAsset:' in b)
template=template[template.index('  m_text:'):]
changes=[]; text_count=0; effects=[]
def migrate(b):
    global text_count
    if 'guid: '+native not in b: return b
    text_count+=1
    def val(key):
        return re.search(r'^\s*'+key+r': (.*)$',b,re.M)[1]
    font_guid=re.search(r'guid: (\w+)',val('m_Font'))[1]
    font_path=font_paths[font_guid]
    style=int(val('m_FontStyle'))
    family='HandwritingSDF' if '乐米' in font_path else 'RobotoBoldSDF' if 'Roboto' in font_path else 'MiSansBoldSDF' if '-BOLD.' in font_path or style&1 else 'MiSansRegularSDF'
    guid,material=manifest[family]
    align=int(val('m_Alignment'));size=float(val('m_FontSize')); spacing=float(val('m_LineSpacing'))
    # Match native line spacing in font design units (TMP spacing is additive).
    line_spacing=(spacing-1)*(108 if family=='HandwritingSDF' else 86.4)
    replacements={
        'm_fontAsset':f'{{fileID: 11400000, guid: {guid}, type: 2}}',
        'm_sharedMaterial':f'{{fileID: {material}, guid: {guid}, type: 2}}',
        'm_fontColor':val('m_Color'),'m_fontSize':f'{size:g}','m_fontSizeBase':f'{size:g}',
        'm_enableAutoSizing':val('m_BestFit'),'m_fontSizeMin':val('m_MinSize'),'m_fontSizeMax':val('m_MaxSize'),
        'm_fontStyle':'0','m_HorizontalAlignment':str([1,2,4][align%3]),
        'm_VerticalAlignment':str([256,512,1024][align//3]),
        'm_enableWordWrapping':'1' if val('m_HorizontalOverflow')=='0' else '0',
        'm_overflowMode':'3' if val('m_VerticalOverflow')=='0' else '0',
        'm_lineSpacing':f'{line_spacing:g}', 'm_isRichText':val('m_RichText'),
    }
    tail=template
    for k,v in replacements.items(): tail=re.sub(r'^  '+k+r': .*$',lambda _: '  '+k+': '+v,tail,flags=re.M)
    # Keep Unity's exact multiline string serialization; only rename the field.
    serialized_text=b[b.index('  m_Text:'):].replace('  m_Text:','  m_text:',1).rstrip()+'\n'
    tail=re.sub(r'^  m_text:.*?\n(?=  m_isRightToLeft:)',lambda _: serialized_text,tail,flags=re.S)
    head=b[:b.index('  m_FontData:')].replace('guid: '+native,'guid: '+tmp)
    return head+tail

for p in sorted((root/'Assets').rglob('*.prefab')):
    if 'TextMesh Pro' in str(p): continue
    before=p.read_text(encoding='utf-8-sig')
    blocks=re.split(r'(?=^--- !u!)',before,flags=re.M)
    text_gos=set(re.search(r'm_GameObject: \{fileID: (\d+)',b)[1] for b in blocks if 'guid: '+native in b)
    for b in blocks:
        if 'm_EffectColor:' in b and re.search(r'm_GameObject: \{fileID: (\d+)',b)[1] in text_gos:
            effects.append({'path':str(p.relative_to(root)).replace('\\','/'),'component':re.search(r'&(-?\d+)',b)[1]})
    after=''.join(migrate(b) for b in blocks)
    if after!=before:
        p.write_text(after,encoding='utf-8',newline='\n'); changes.append(str(p.relative_to(root)).replace('\\','/'))

# Own bindings use standard TextMeshProUGUI components, retaining serialized field names/IDs.
for folder in ['Assets/Script/Runtime','Assets/Editor']:
    for p in (root/folder).rglob('*.cs'):
        before=p.read_text(encoding='utf-8-sig')
        if not re.search(r'(?<![.\w])Text\b',re.sub(r'^using .*?;','',before,flags=re.M)): continue
        if 'using UnityEngine.UI;' not in before: continue
        after=before.replace('using UnityEngine.UI;','using UnityEngine.UI;\nusing TMPro;\nusing Text = TMPro.TextMeshProUGUI;')
        for a,b in {'resizeTextForBestFit':'enableAutoSizing','resizeTextMinSize':'fontSizeMin','resizeTextMaxSize':'fontSizeMax','supportRichText':'richText',
                    'HorizontalWrapMode.Wrap':'true','HorizontalWrapMode.Overflow':'false',
                    'VerticalWrapMode.Truncate':'TextOverflowModes.Truncate','VerticalWrapMode.Overflow':'TextOverflowModes.Overflow',
                    'horizontalOverflow':'enableWordWrapping','verticalOverflow':'overflowMode',
                    'TextAnchor.UpperLeft':'TextAlignmentOptions.TopLeft','TextAnchor.UpperCenter':'TextAlignmentOptions.Top',
                    'TextAnchor.MiddleLeft':'TextAlignmentOptions.MidlineLeft','TextAnchor.MiddleCenter':'TextAlignmentOptions.Midline',
                    'TextAnchor.MiddleRight':'TextAlignmentOptions.MidlineRight'}.items(): after=after.replace(a,b)
        after=re.sub(r'int oldSize\s*=\s*(.*?\.fontSize)',r'float oldSize = \1',after)
        # LayoutGroup.childAlignment remains a Unity UI enum.
        after=re.sub(r'childAlignment\s*=\s*TextAlignmentOptions.Midline', 'childAlignment = TextAnchor.MiddleCenter', after)
        # Fonts stay native in legacy appearance settings; resolve them only at assignment.
        after=re.sub(r'\.font\s*=\s*(strong\?bold:regular|settings\.fontOverride|font)\s*;',r'.font = JourneyUIFont.Resolve(\1);',after)
        after=after.replace('text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;', 'text.font = JourneyUIFont.Resolve(font, bold);text.fontStyle=FontStyles.Normal;')
        after=after.replace('view.detailDescription.lineSpacing=1.35f','view.detailDescription.lineSpacing=30.24f')
        if p.name=='JourneyDebugTools.cs':
            after=after.replace('Font font;', 'TMP_FontAsset font;')
            after=re.sub(r'font = Font.CreateDynamicFontFromOSFont\(.*?;', 'font = JourneyUIFont.Regular;',after)
            after=after.replace('.font = JourneyUIFont.Resolve(font);','.font = font;')
        if after!=before: p.write_text(after,encoding='utf-8',newline='\n');changes.append(str(p.relative_to(root)).replace('\\','/'))

(root/'font-migration.json').write_text(json.dumps({'nativeConverted':text_count,'changes':changes,'textEffects':effects},ensure_ascii=False,indent=2),encoding='utf-8')
print(f'Converted {text_count} text components; {len(changes)} files; {len(effects)} text effects to audit.')

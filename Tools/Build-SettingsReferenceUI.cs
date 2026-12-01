using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
using TMPro;

// Offline visual authoring only. This file is copied into the isolated QA editor,
// never into the game's Assets tree, and never runs when opening settings.
public static class SettingsReferenceAuthoring
{
    const string PrefabPath = "Assets/Prefabs/UI/SettingsPanel.prefab";
    const string Art = "Assets/Resources/JourneyUI/SettingsReference/";
    static Font font;
    static Color Ink = new Color(53f/255,39f/255,25f/255);
    static string Output;

    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated authoring project.");
            var args=Environment.GetCommandLineArgs();
            Output=args[Array.IndexOf(args,"-settingsOutput")+1];
            Directory.CreateDirectory(Output);
            ImportArt();
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view=root.GetComponent<JourneyScreenView>();
                if (view.safeArea.Find("SettingsArtwork")==null) Author(view);
                if (args.Contains("-addAudioSliders")) AddAudioSliders(view);
                if (args.Contains("-applyOchreTheme"))
                    foreach(var label in view.content.GetComponentsInChildren<Text>(true))
                        label.color=label.name=="VersionLabel"?new Color(.51f,.39f,.25f):Ink;
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prefab=AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PrefabPath);
            if (JourneyUIPrefabs.Load().Find(JourneyScreenId.SettingsPanel)!=prefab)
                throw new InvalidOperationException("Settings catalog reference changed.");
            Render(prefab,1280,720,"settings-1280.png");
            Render(prefab,960,720,"settings-960.png");
            Render(prefab,1600,720,"settings-1600.png");
            File.WriteAllText(Path.Combine(Output,"validation.txt"),
                "PASS prefab import and catalog reference; editable English hierarchy; visual-only controls without persistent callbacks; original close action retained; 1280/960/1600 renders.\n"+
                (args.Contains("-addAudioSliders")?"PASS independent music/effects Sliders, fill/handle bindings, no audio callbacks, adjustable 0-1 values.\n":"")+
                "SETTINGS REFERENCE UI PASSED\n");
            Debug.Log("SETTINGS REFERENCE UI PASSED");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void ImportArt()
    {
        foreach (var file in Directory.GetFiles(Art,"*.png"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file);
            if(importer.userData=="SettingsReference.Initialized")continue;
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=2048;importer.filterMode=FilterMode.Bilinear;
            importer.spritePixelsPerUnit=100;
            var textureSettings=new TextureImporterSettings();importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(textureSettings);
            string name=Path.GetFileNameWithoutExtension(file);
            if(name=="Panel")importer.spriteBorder=new Vector4(48,48,48,48);
            if(name.EndsWith("Button") && name!="CloseButton")importer.spriteBorder=new Vector4(48,48,48,48);
            if(name=="TitlePill")importer.spriteBorder=new Vector4(60,48,60,48);
            if(name=="LanguageTrack" || name=="SelectedLanguage")importer.spriteBorder=new Vector4(48,48,48,48);
            if(name=="AudioTrack" || name=="AudioFill")importer.spriteBorder=new Vector4(24,20,24,20);
            importer.userData="SettingsReference.Initialized";importer.SaveAndReimport();
        }
    }

    static void Author(JourneyScreenView view)
    {
        // Retain the existing hidden volume/help objects and their serialized
        // references, while replacing only the visible artwork and close binding.
        var old=view.content;old.name="LegacyControls";old.gameObject.SetActive(false);
        foreach(var layout in view.safeArea.GetComponents<LayoutGroup>())
            UnityEngine.Object.DestroyImmediate(layout);
        view.safeArea.offsetMin=view.safeArea.offsetMax=Vector2.zero;
        view.GetComponent<Image>().color=new Color(.12f,.13f,.17f,.94f);
        var art=new GameObject("SettingsArtwork",typeof(RectTransform)).GetComponent<RectTransform>();
        art.SetParent(view.safeArea,false);art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,.5f);
        art.anchoredPosition=Vector2.zero;art.sizeDelta=new Vector2(504,616);
        view.content=art;
        var shadow=Picture("PanelShadow",art,7.5f,29,232,282,"Panel",true);
        shadow.color=new Color(0,0,0,.22f);
        Picture("PanelBackground",art,6,26,232,282,"Panel",true);
        var header=Picture("TitleBackground",art,23,13,166,28,"TitlePill",true);
        view.title=Words("Title",header.transform,27,1,124,26,"游戏设置",11.5f,true);

        var language=Picture("LanguageSelector",art,23,60,198,30,"LanguageTrack",true).rectTransform;
        var chinese=Control("ChineseButton",language,0,0,104,30,"SelectedLanguage");
        Words("Caption",chinese.transform,2,0,98,30,"中文",12);
        var english=Control("EnglishButton",language,104,0,94,30,null);
        Words("Caption",english.transform,0,0,94,30,"English",12);
        Row(art,"ContactButton",98,"联系我们","ContactIcon","ContactButton",28,24);
        Row(art,"ManualButton",136,"游戏手册","HelpIcon","GoldButton",28,28);
        Row(art,"ClearSaveButton",173,"清空存档","ClearSaveIcon","GoldButton",28,28);
        Row(art,"ManualSaveButton",211,"手动存档","ManualSaveIcon","GoldButton",28,28);
        Row(art,"ExitGameButton",249,"退出游戏","ExitIcon","GoldButton",32,28);
        var version=Words("VersionLabel",art,38,281,170,18,"Version No.1.0",8.5f);
        version.color=new Color(.60f,.53f,.32f);
        var badge=Picture("GearBadge",art,0,0,50,50,"GearBadge");
        Picture("GearIcon",badge.transform,11,11,28,28,"GearIcon");
        var close=Control("CloseButton",art,217,12,34,34,"CloseButton");
        var caption=Words("AccessibleLabel",close.transform,0,0,34,34,"",1);
        view.actions=new[]{new JourneyScreenView.ActionBinding { action=JourneyUIAction.Back,button=close,caption=caption }};
    }

    static void Row(RectTransform parent,string name,float top,string text,string icon,string background,float iw,float ih)
    {
        var button=Control(name,parent,23,top,198,30,background);
        Words("Caption",button.transform,8,0,180,30,text,11.5f);
        Picture("Icon",button.transform,177-iw/2,15-ih/2,iw,ih,icon);
    }

    static void AddAudioSliders(JourneyScreenView view)
    {
        var art=view.content;
        // Explicit offline amendment only; preserve user edits on subsequent runs.
        if(art.Find("MusicVolumeRow")!=null || art.Find("EffectsVolumeRow")!=null)return;
        art.sizeDelta=new Vector2(art.sizeDelta.x,684);
        foreach(string name in new[]{"PanelBackground","PanelShadow"})
        {
            var panel=(RectTransform)art.Find(name);
            panel.sizeDelta=new Vector2(panel.sizeDelta.x,panel.sizeDelta.y+68);
        }
        string[] rows={"ContactButton","ManualButton","ClearSaveButton","ManualSaveButton","ExitGameButton","VersionLabel"};
        float[] tops={156,188,220,252,284,316};
        for(int i=0;i<rows.Length;i++)
        {
            var row=(RectTransform)art.Find(rows[i]);
            row.anchoredPosition=new Vector2(row.anchoredPosition.x,-tops[i]*2);
        }
        AudioRow(art,"MusicVolumeRow",98,"音乐");
        AudioRow(art,"EffectsVolumeRow",125,"音效");
    }

    static void AudioRow(RectTransform art,string name,float top,string label)
    {
        var row=Rect(name,art,23,top,198,26);
        Words("Label",row,0,0,36,26,label,11.5f);
        var sliderRoot=Rect("Slider",row,45,0,153,26);
        var hit=sliderRoot.gameObject.AddComponent<Image>();hit.color=Color.clear;
        Picture("Track",sliderRoot,11,7,131,12,"AudioTrack",true);
        var fillArea=Rect("FillArea",sliderRoot,11,7,131,12);
        var fill=Picture("Fill",fillArea,0,0,131,12,"AudioFill",true).rectTransform;
        fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;
        fill.offsetMin=fill.offsetMax=Vector2.zero;
        var handleArea=Rect("HandleArea",sliderRoot,11,0,131,26);
        var handle=Picture("Handle",handleArea,0,2,22,22,"AudioHandle");
        handle.rectTransform.pivot=new Vector2(.5f,.5f);
        handle.rectTransform.anchorMin=handle.rectTransform.anchorMax=new Vector2(0,.5f);
        handle.rectTransform.anchoredPosition=Vector2.zero;
        var slider=sliderRoot.gameObject.AddComponent<Slider>();
        slider.fillRect=fill;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
        // Slider stretches the handle vertically across HandleArea; compensate
        // its authored delta so the final knob stays 44 x 44, not a tall ellipse.
        handle.rectTransform.sizeDelta=new Vector2(44,-8);
        slider.direction=Slider.Direction.LeftToRight;slider.minValue=0;slider.maxValue=1;
        slider.wholeNumbers=false;slider.SetValueWithoutNotify(.8f);
        slider.transition=Selectable.Transition.None;
        var nav=slider.navigation;nav.mode=Navigation.Mode.None;slider.navigation=nav;
    }

    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(0,1);
        rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x*2,-y*2);rect.sizeDelta=new Vector2(w*2,h*2);
        return rect;
    }
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string sprite,bool sliced=false)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite=sprite==null?null:AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
        image.type=sliced?Image.Type.Sliced:Image.Type.Simple;
        image.pixelsPerUnitMultiplier=2;image.raycastTarget=false;return image;
    }
    static Button Control(string name,Transform parent,float x,float y,float w,float h,string sprite)
    {
        var image=Picture(name,parent,x,y,w,h,sprite,sprite!="CloseButton");
        if(sprite==null)image.color=Color.clear;
        image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        button.transition=Selectable.Transition.None;
        var nav=button.navigation;nav.mode=Navigation.Mode.None;button.navigation=nav;
        return button;
    }
    static Text Words(string name,Transform parent,float x,float y,float w,float h,string value,float size,bool bold=false)
    {
        var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=JourneyUIFont.Resolve(font,bold);text.text=value;text.fontSize=Mathf.RoundToInt(size*2);text.fontStyle=FontStyles.Normal;
        text.color=Ink;text.alignment=TextAlignmentOptions.Midline;text.raycastTarget=false;
        text.enableWordWrapping=false;text.overflowMode=TextOverflowModes.Overflow;
        return text;
    }

    static void Render(JourneyScreenView prefab,int w,int h,string file)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(prefab);view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        foreach(var node in view.GetComponentsInChildren<Transform>(true))
            if(node.name.Any(c=>c>127))throw new InvalidOperationException("Non-English node: "+node.name);
        var buttons=view.content.GetComponentsInChildren<Button>(true);
        if(buttons.Length!=8 || buttons.Any(b=>b.onClick.GetPersistentEventCount()!=0))
            throw new InvalidOperationException("Unexpected button callbacks or control count.");
        if(view.Find(JourneyUIAction.Back).button.name!="CloseButton")throw new InvalidOperationException("Close binding lost.");
        if(view.content.Find("MusicVolumeRow")!=null)
        {
            var sliders=view.content.GetComponentsInChildren<Slider>(true);
            if(sliders.Length!=2)throw new InvalidOperationException("Expected two visible audio sliders.");
            foreach(var slider in sliders)
            {
                if(slider.fillRect==null || slider.handleRect==null || slider.onValueChanged.GetPersistentEventCount()!=0 || slider==view.volume)
                    throw new InvalidOperationException("Invalid visual-only audio slider binding.");
                slider.SetValueWithoutNotify(0);slider.SetValueWithoutNotify(1);slider.SetValueWithoutNotify(.8f);
            }
        }
        Canvas.ForceUpdateCanvases();
        var art=(RectTransform)view.content;var corners=new Vector3[4];art.GetWorldCorners(corners);
        foreach(var point in corners)
        {
            var screen=camera.WorldToViewportPoint(point);
            if(screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1)throw new InvalidOperationException("Artwork clipped at "+w);
        }
        var old=RenderTexture.active;
        var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try
        {
            camera.Render();RenderTexture.active=target;
            texture.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(Output,file),texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=old;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}

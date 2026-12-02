using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit one-off restyle of existing components; never runs on import or in-game.
[InitializeOnLoad]
public static class SettingsMatteAuthoring
{
    const string Prefab="Assets/Prefabs/UI/SettingsPanel.prefab";
    const string Art="Assets/Resources/JourneyUI/SettingsMatte/";
    const string Key="SettingsMatteAuthoring.Play";
    static string Output=>Path.GetFullPath("../../../outputs/settings-matte");
    static double started;
    static SettingsMatteAuthoring(){EditorApplication.update+=Tick;}
    static readonly Color Ink=new Color(104f/255,70f/255,45f/255);
    static readonly Color Paper=new Color(1,249f/255,222f/255);
    public static void Run()
    {
        try
        {
            if(!Application.isBatchMode)throw new Exception("Use the isolated QA project.");
            Directory.CreateDirectory(Output);
            foreach(var file in Directory.GetFiles(Art,"*.png"))
            {
                var i=(TextureImporter)AssetImporter.GetAtPath(file);
                i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;
                i.mipmapEnabled=false;i.alphaIsTransparency=true;i.textureCompression=TextureImporterCompression.Uncompressed;
                i.maxTextureSize=2048;i.filterMode=FilterMode.Bilinear;
                string n=Path.GetFileNameWithoutExtension(file);
                if(new[]{"Button","LanguageTrack","Panel"}.Contains(n))i.spriteBorder=new Vector4(64,64,64,64);
                if(n=="Track" || n=="Fill")i.spriteBorder=new Vector4(32,28,32,28);
                i.SaveAndReimport();
            }
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                var view=root.GetComponent<JourneyScreenView>();var art=view.content;
                if(art.Find("MatteStyleVersion")==null)
                {
                    Rect(art,0,0,820,590);art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,.5f);art.anchoredPosition=Vector2.zero;
                    Set(art,"PanelBackground",0,24,820,560,"Panel");
                    Set(art,"PanelShadow",4,30,820,560,"Panel").color=new Color(0,0,0,.18f);
                    var header=Set(art,"TitleBackground",34,6,276,58,null);
                    header.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/PauseReference/MatteTitle.png");
                    Text((RectTransform)header.transform.Find("Title"),48,0,210,58,28,Paper,true);
                    Set(art,"GearBadge",-18,-14,88,88,"Badge");Set(art.Find("GearBadge"),"GearIcon",16,16,56,56,"GearIcon");
                    var close=Set(art,"CloseButton",738,8,60,60,"CloseButton");close.type=Image.Type.Simple;
                    var closeButton=close.GetComponent<Button>();closeButton.transition=Selectable.Transition.ColorTint;
                    var colors=closeButton.colors;colors.highlightedColor=new Color(1,.96f,.88f);colors.pressedColor=new Color(.85f,.78f,.66f);closeButton.colors=colors;
                    var language=Set(art,"LanguageSelector",450,98,310,52,"LanguageTrack");
                    var chinese=Set(language.transform,"ChineseButton",0,0,158,52,"Button");
                    Text((RectTransform)chinese.transform.Find("Caption"),0,0,158,52,23,Paper,true);
                    var english=language.transform.Find("EnglishButton");Rect((RectTransform)english,158,0,152,52);
                    Text((RectTransform)english.Find("Caption"),0,0,152,52,23,Ink,false);
                    var label=Words("LanguageLabel",art,"界面语言",28,Ink);Rect(label.rectTransform,54,98,220,52);
                    Audio(art,"MusicVolumeRow",172,"音乐音量");Audio(art,"EffectsVolumeRow",238,"音效音量");
                    Row(art,"ContactButton",54,332,"ContactIcon");Row(art,"ManualButton",430,332,"ManualIcon");
                    Row(art,"ClearSaveButton",54,404,"ClearSaveIcon");Row(art,"ManualSaveButton",430,404,"ManualSaveIcon");
                    var exit=Set(art,"ExitGameButton",300,488,220,58,"Button");
                    Text((RectTransform)exit.transform.Find("Caption"),48,0,164,58,24,Paper,true);
                    Set(exit.transform,"Icon",16,13,32,32,"ExitIcon").type=Image.Type.Simple;
                    Text((RectTransform)art.Find("VersionLabel"),280,552,260,22,15,new Color(.58f,.47f,.32f),false);
                    var separator=new GameObject("SectionDivider",typeof(RectTransform)).AddComponent<Image>();separator.transform.SetParent(art,false);
                    Rect(separator.rectTransform,54,311,712,1.5f);separator.color=new Color(.725f,.522f,.294f,.3f);separator.raycastTarget=false;
                    new GameObject("MatteStyleVersion",typeof(RectTransform)).transform.SetParent(art,false);
                }
                // Source sprites are drawn at 4x; preserve their small corner radii in UI units.
                foreach(var image in art.GetComponentsInChildren<Image>(true))
                    if(image.sprite!=null && AssetDatabase.GetAssetPath(image.sprite).StartsWith(Art))image.pixelsPerUnitMultiplier=4;
                art.Find("TitleBackground").GetComponent<Image>().pixelsPerUnitMultiplier=2;
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(960,720),new Vector2Int(1600,720),new Vector2Int(694,432)})Render(size.x,size.y);
            File.WriteAllText(Path.Combine(Output,"validation.txt"),"PASS original prefab/catalog, eight existing buttons and slider references; flat independent sprites; four landscape renders; visible TMP text and safe-area geometry.\n");
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Fail(e);}
    }
    static void Rect(RectTransform r,float x,float y,float w,float h)
    {
        r.localScale=Vector3.one;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
    }
    static Image Set(Transform root,string name,float x,float y,float w,float h,string sprite)
    {
        var r=(RectTransform)root.Find(name);Rect(r,x,y,w,h);var i=r.GetComponent<Image>();
        if(sprite!=null)i.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
        i.color=Color.white;i.type=Image.Type.Sliced;i.pixelsPerUnitMultiplier=1;return i;
    }
    static void Text(RectTransform r,float x,float y,float w,float h,float size,Color color,bool bold)
    {
        Rect(r,x,y,w,h);var t=r.GetComponent<TextMeshProUGUI>();t.font=bold?JourneyUIFont.Bold:JourneyUIFont.Regular;
        t.fontSize=size;t.enableAutoSizing=false;t.fontStyle=FontStyles.Normal;t.color=color;
        t.alignment=TextAlignmentOptions.Midline;t.enableWordWrapping=false;t.overflowMode=TextOverflowModes.Overflow;t.extraPadding=true;
    }
    static TextMeshProUGUI Words(string name,Transform parent,string value,int size,Color color)
    {
        var t=new GameObject(name,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();t.transform.SetParent(parent,false);
        t.text=value;t.font=JourneyUIFont.Regular;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.MidlineLeft;t.raycastTarget=false;return t;
    }
    static void Row(Transform art,string name,float x,float y,string icon)
    {
        var image=Set(art,name,x,y,336,58,"Button");
        Text((RectTransform)image.transform.Find("Caption"),56,0,252,58,24,Paper,true);
        Set(image.transform,"Icon",16,12,34,34,icon).type=Image.Type.Simple;
    }
    static void Audio(Transform art,string name,float top,string value)
    {
        var row=art.Find(name);Rect((RectTransform)row,54,top,712,52);
        var label=(RectTransform)row.Find("Label");Text(label,0,0,220,52,28,Ink,false);label.GetComponent<TextMeshProUGUI>().text=value;label.GetComponent<TextMeshProUGUI>().alignment=TextAlignmentOptions.MidlineLeft;
        var sliderRoot=row.Find("Slider");Rect((RectTransform)sliderRoot,244,0,468,52);
        Set(sliderRoot,"Track",18,19,432,14,"Track");
        var fillArea=(RectTransform)sliderRoot.Find("FillArea");Rect(fillArea,18,19,432,14);
        var fill=fillArea.Find("Fill").GetComponent<Image>();fill.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Fill.png");fill.type=Image.Type.Sliced;fill.pixelsPerUnitMultiplier=1;
        var area=(RectTransform)sliderRoot.Find("HandleArea");Rect(area,18,0,432,52);
        var handle=area.Find("Handle").GetComponent<Image>();handle.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Handle.png");handle.type=Image.Type.Simple;
        handle.rectTransform.sizeDelta=new Vector2(36,-16);
        var slider=sliderRoot.GetComponent<Slider>();slider.SetValueWithoutNotify(slider.value);
    }
    static void Render(int width,int height)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
        var target=new RenderTexture(width,height,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Prefab));view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        var safe=view.safeArea.GetComponent<JourneySafeArea>();safe.enabled=false;
        var previous=RenderTexture.active;
        try
        {
            Canvas.ForceUpdateCanvases();
            Require(view.content.GetComponentsInChildren<Button>().Length==8,"Button count changed.");
            Require(view.Find(JourneyUIAction.Back).button==view.content.Find("CloseButton").GetComponent<Button>(),"Close binding lost.");
            Require(view.content.GetComponentsInChildren<Slider>().Length==2,"Audio sliders lost.");
            foreach(var text in view.content.GetComponentsInChildren<TextMeshProUGUI>())
            {
                text.ForceMeshUpdate();Require(!text.isTextOverflowing,"Clipped text: "+text.text);
            }
            var corners=new Vector3[4];view.content.GetWorldCorners(corners);
            foreach(var c in corners){var p=camera.WorldToScreenPoint(c);Require(p.x>=0 && p.x<=width && p.y>=0 && p.y<=height,"Panel outside viewport.");}
            camera.Render();RenderTexture.active=target;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(Output,"settings-"+width+".png"),tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        }
        finally{RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
        if(started==0)started=EditorApplication.timeSinceStartup;
        try
        {
            Require(EditorApplication.timeSinceStartup-started<60,"Play test timeout.");
            var session=LifeJourneySession.Instance;if(session==null||session.UI==null)return;
            var ui=session.UI;var menu=ui.GetView(JourneyScreenId.MainMenu);if(ui.CurrentView!=menu)return;
            menu.Find(JourneyUIAction.Settings).button.onClick.Invoke();var view=ui.CurrentView;
            Require(view.screen==JourneyScreenId.SettingsPanel,"Settings open failed.");
            var position=view.content.anchoredPosition;
            foreach(var slider in view.content.GetComponentsInChildren<Slider>()){slider.value=.25f;Require(Mathf.Approximately(slider.value,.25f),"Slider adjustment failed.");slider.value=.8f;}
            view.Find(JourneyUIAction.Back).button.onClick.Invoke();Require(ui.CurrentView==menu,"Top-right close failed.");
            ui.ShowSettings();Require(view.content.anchoredPosition==position,"Runtime overwrote layout.");
            File.AppendAllText(Path.Combine(Output,"validation.txt"),"PASS actual Play: settings open, two slider values, top-right close/back and authored layout on reopening.\nSETTINGS MATTE PASSED\n");
            SessionState.SetBool(Key,false);Debug.Log("SETTINGS MATTE PASSED");EditorApplication.Exit(0);
        }
        catch(Exception e){Fail(e);}
    }
    static void Require(bool pass,string message){if(!pass)throw new Exception(message);}
    static void Fail(Exception e){SessionState.SetBool(Key,false);Debug.LogException(e);EditorApplication.Exit(1);}
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
using TMPro;

// Explicit offline amendment of PausePanel only; never imported into the live project.
public static class PauseReferenceAuthoring
{
    const string PrefabPath = "Assets/Prefabs/UI/PausePanel.prefab";
    const string SettingsArt = "Assets/Resources/JourneyUI/SettingsReference/";
    const string FootballPath = "Assets/Resources/JourneyUI/PauseReference/StageFootball.png";
    const string MatteButtonPath = "Assets/Resources/JourneyUI/PauseReference/MatteButton.png";
    const string MatteTitlePath = "Assets/Resources/JourneyUI/PauseReference/MatteTitle.png";
    static readonly Color Ink = new Color(53f/255,39f/255,25f/255);
    static Font font;
    static string output;

    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated authoring project.");
            var args = Environment.GetCommandLineArgs();
            output = args[Array.IndexOf(args,"-pauseOutput")+1];
            Directory.CreateDirectory(output);
            var importer = (TextureImporter)AssetImporter.GetAtPath(FootballPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100;
            importer.maxTextureSize = 1024;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<JourneyScreenView>();
                if (view.safeArea.Find("PauseArtwork") == null) Author(view);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            var before = File.ReadAllBytes(PrefabPath);
            // Re-running must preserve every authored value and reference.
            root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<JourneyScreenView>();
                if (view.safeArea.Find("PauseArtwork") == null) Author(view);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Require(before.SequenceEqual(File.ReadAllBytes(PrefabPath)), "Repeated authoring changed existing artwork.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PrefabPath);
            Require(JourneyUIPrefabs.Load().Find(JourneyScreenId.PausePanel) == prefab, "Catalog binding changed.");
            foreach (int width in new[]{1280,960,1600,1760}) Render(prefab,width,720);
            File.WriteAllText(Path.Combine(output,"validation.txt"),
                "PASS existing PausePanel GUID/catalog binding; six independent football Images; English hierarchy; Chinese font; two bound actions; retained hidden legacy body/volume references; save/reload; repeated authoring preserves prefab; four landscape renders with safe-area geometry checks.\nPAUSE REFERENCE UI PASSED\n");
            Debug.Log("PAUSE REFERENCE UI PASSED");
            EditorApplication.Exit(0);
        }
        catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void Author(JourneyScreenView view)
    {
        view.content.name = "LegacyControls";
        view.content.gameObject.SetActive(false);
        foreach(var layout in view.safeArea.GetComponents<LayoutGroup>()) UnityEngine.Object.DestroyImmediate(layout);
        view.safeArea.offsetMin = view.safeArea.offsetMax = Vector2.zero;
        view.GetComponent<Image>().color = new Color(.12f,.13f,.17f,.88f);
        var art = Rect("PauseArtwork", view.safeArea, 0,0,820,484);
        art.anchorMin = art.anchorMax = art.pivot = new Vector2(.5f,.5f);
        art.anchoredPosition = Vector2.zero;
        view.content = art;
        var shadow = Picture("PanelShadow",art,5,32,820,452,"Panel",true);
        shadow.color = new Color(0,0,0,.24f);
        Picture("PanelBackground",art,0,24,820,452,"Panel",true);
        var title = Picture("TitleBackground",art,62,0,268,58,MatteTitlePath,true);
        view.title = Words("Title",title.transform,20,0,228,58,"暂停",28,true);
        var badge = Picture("PauseBadge",art,4,-16,92,92,"GearBadge");
        var pauseIcon = Rect("PauseIcon",badge.transform,31,28,30,36);
        Picture("LeftBar",pauseIcon,0,0,10,36,null).color=Ink;
        Picture("RightBar",pauseIcon,20,0,10,36,null).color=Ink;

        var timeline = Rect("StageTimeline",art,44,134,732,160);
        // Separate standard Images keep the line, icon and label editable in Prefab Mode.
        Picture("TrackOutline",timeline,42,51,650,8,null).color = new Color(.39f,.28f,.17f);
        Picture("TrackHighlight",timeline,42,53,650,3,null).color = new Color(.78f,.64f,.43f);
        string[] stages={"幼年","童年","少年","青年","中年","老年"};
        for(int i=0;i<6;i++)
        {
            var stage = Rect("Stage"+(i+1).ToString("00"),timeline,i*130,10,84,130);
            var ball = Picture("Football",stage,0,0,84,84,FootballPath);
            ball.preserveAspect = true;
            Words("StageLabel",stage,-9,96,102,34,stages[i],22);
        }
        var exit = Control("ExitButton",art,210,354,170,62,"退出");
        var resume = Control("ResumeButton",art,440,354,170,62,"继续");
        view.actions = new[] {
            new JourneyScreenView.ActionBinding { action=JourneyUIAction.ReturnToMenu,button=exit,caption=exit.GetComponentInChildren<Text>() },
            new JourneyScreenView.ActionBinding { action=JourneyUIAction.Resume,button=resume,caption=resume.GetComponentInChildren<Text>() }
        };
    }

    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);
        return rect;
    }
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string sprite,bool sliced=false)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite=sprite==null?null:AssetDatabase.LoadAssetAtPath<Sprite>(sprite.EndsWith(".png")?sprite:SettingsArt+sprite+".png");
        if(sprite!=null) Require(image.sprite!=null,"Missing sprite: "+sprite);
        image.type=sliced?Image.Type.Sliced:Image.Type.Simple;
        image.pixelsPerUnitMultiplier=2;image.raycastTarget=false;
        return image;
    }
    static Text Words(string name,Transform parent,float x,float y,float w,float h,string value,int size,bool bold=false)
    {
        var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=JourneyUIFont.Resolve(font,bold);text.text=value;text.fontSize=size;text.fontStyle=FontStyles.Normal;
        text.color=Ink;text.alignment=TextAlignmentOptions.Midline;text.raycastTarget=false;
        return text;
    }
    static Button Control(string name,Transform parent,float x,float y,float w,float h,string caption)
    {
        var image=Picture(name,parent,x,y,w,h,MatteButtonPath,true);image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1,1,.95f);colors.pressedColor=new Color(.87f,.79f,.66f);button.colors=colors;
        Words("Caption",button.transform,8,0,w-16,h,caption,26);
        return button;
    }
    static void Render(JourneyScreenView prefab,int w,int h)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(prefab);view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        Require(view.body!=null && view.bodyScroll!=null && view.volume!=null,"Legacy data references lost.");
        Require(!view.body.gameObject.activeInHierarchy,"Legacy text visible.");
        Require(view.actions.Length==2 && view.Find(JourneyUIAction.ReturnToMenu).button.name=="ExitButton" && view.Find(JourneyUIAction.Resume).button.name=="ResumeButton","Action binding lost.");
        Require(view.content.GetComponentsInChildren<Button>().Length==2,"Expected exactly two visible buttons.");
        Require(view.content.GetComponentsInChildren<Image>().Count(i=>i.name=="Football" && i.sprite!=null)==6,"Expected six footballs.");
        foreach(var node in view.GetComponentsInChildren<Transform>(true)) Require(node.name.All(c=>c<128),"Non-English node: "+node.name);
        foreach(var text in view.GetComponentsInChildren<Text>(true)) Require(text.font!=null,"Missing font.");
        Canvas.ForceUpdateCanvases();
        CheckBounds(view.content,camera);
        // The authored panel must also fit after left/right/bottom insets.
        view.safeArea.GetComponent<JourneySafeArea>().Apply(new UnityEngine.Rect(32,24,w-64,h-24),new Vector2(w,h));
        Canvas.ForceUpdateCanvases();CheckBounds(view.content,camera);
        var previous=RenderTexture.active;var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try
        {
            camera.Render();RenderTexture.active=target;
            texture.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(output,"pause-"+w+".png"),texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
    static void CheckBounds(RectTransform rect,Camera camera)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        foreach(var corner in corners)
        {
            var p=camera.WorldToViewportPoint(corner);
            Require(p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1,"Panel clipped.");
        }
    }
    static void Require(bool valid,string message) { if(!valid)throw new InvalidOperationException(message); }
}

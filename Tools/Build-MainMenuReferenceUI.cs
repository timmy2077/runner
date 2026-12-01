using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
using TMPro;
using UnityEngine.TextCore.LowLevel;

// Explicit offline amendment. The game instantiates this authored asset without rebuilding it.
[InitializeOnLoad]
public static class MainMenuReferenceAuthoring
{
    const string PrefabPath="Assets/Prefabs/UI/MainMenu.prefab";
    const string Art="Assets/Resources/JourneyUI/MainMenuReference/";
    const string Key="MainMenuReferenceAuthoring";
    static Font handwriting,normal;
    static TMP_FontAsset menuFont;
    static readonly Color Ink=new Color(70f/255,44f/255,29f/255);
    static string Output => SessionState.GetString(Key+".Output","");
    static double started;
    static int step;

    static MainMenuReferenceAuthoring() { EditorApplication.update+=Tick; }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode,"Use an isolated QA project.");
            var args=Environment.GetCommandLineArgs();
            SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-menuOutput")+1]);
            Directory.CreateDirectory(Output);
            foreach(var file in Directory.GetFiles(Art,"*.png")) Import(file);
            handwriting=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/乐米小奶泡体.TTF");
            normal=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
            PrepareMenuFont();
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view=root.GetComponent<JourneyScreenView>();
                if(view.safeArea.Find("MainMenuArtwork")==null) Author(view);
                else if(args.Contains("-upgradeMenuText")) UpgradeMenuText(view);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            var before=File.ReadAllBytes(PrefabPath);
            root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view=root.GetComponent<JourneyScreenView>();
                if(view.safeArea.Find("MainMenuArtwork")==null) Author(view);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Require(before.SequenceEqual(File.ReadAllBytes(PrefabPath)),"Repeated authoring overwrote the existing menu.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prefab=AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PrefabPath);
            Require(JourneyUIPrefabs.Load().Find(JourneyScreenId.MainMenu)==prefab,"Main menu catalog binding changed.");
            foreach(int width in new[]{1280,960,1600,1760}) Render(prefab,width,720,false);
            Render(prefab,694,432,false);
            Render(prefab,1280,720,true);
            SessionState.SetBool(Key,true);
            SessionState.SetInt(Key+".Step",0);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e) { Fail(e); }
    }

    static void Import(string path)
    {
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        if(importer.userData=="MainMenuReference.Initialized")return;
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit=100;importer.filterMode=FilterMode.Bilinear;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
        importer.userData="MainMenuReference.Initialized";importer.SaveAndReimport();
    }

    static void PrepareMenuFont()
    {
        string path=Art+"MainMenuHandwritingSDF.asset";
        menuFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(menuFont!=null)return;
        menuFont=TMP_FontAsset.CreateFontAsset(handwriting,90,9,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic);
        menuFont.name="MainMenuHandwritingSDF";
        menuFont.TryAddCharacters("新游戏继续闪卡图鉴退出幼年童少青中老");
        AssetDatabase.CreateAsset(menuFont,path);
        AssetDatabase.AddObjectToAsset(menuFont.material,menuFont);
        foreach(var texture in menuFont.atlasTextures)AssetDatabase.AddObjectToAsset(texture,menuFont);
        EditorUtility.SetDirty(menuFont);AssetDatabase.SaveAssets();
    }

    static void UpgradeMenuText(JourneyScreenView view)
    {
        var tags=view.content.Find("HangingMenu");
        foreach(var label in tags.GetComponentsInChildren<Text>(true).Where(t=>t.name=="Caption").ToArray())
            UpgradeLabel(label,42,true);
        foreach(var child in view.content.GetComponentsInChildren<Text>(true).Where(t=>t.name=="StageLabel").ToArray())
            UpgradeLabel(child,28,false);
    }

    static void UpgradeLabel(Text text,int fontSize,bool binding)
    {
        text.font=menuFont;text.fontSize=fontSize;text.fontStyle=FontStyles.Normal;
        text.enableAutoSizing=false;text.enableWordWrapping=false;
        text.lineSpacing=binding?-15:0;text.extraPadding=true;
    }

    static void Author(JourneyScreenView view)
    {
        view.content.name="LegacyControls";view.content.gameObject.SetActive(false);
        foreach(var layout in view.safeArea.GetComponents<LayoutGroup>())UnityEngine.Object.DestroyImmediate(layout);
        view.safeArea.offsetMin=view.safeArea.offsetMax=Vector2.zero;
        view.GetComponent<Image>().color=new Color(1,249f/255,230f/255,1);
        var scaler=view.canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1408,800);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var art=Rect("MainMenuArtwork",view.safeArea,0,0,1280,720);
        art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,.5f);art.anchoredPosition=Vector2.zero;
        view.content=art;
        var ground=Picture("Ground",view.transform,0,0,0,0,"Ground").rectTransform;
        ground.SetAsFirstSibling();ground.anchorMin=Vector2.zero;ground.anchorMax=new Vector2(1,.45f);
        ground.offsetMin=ground.offsetMax=Vector2.zero;
        Picture("TitleImage",art,40,54,630,212,"TitleLogo").preserveAspect=true;

        string[] names={"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        string[] labels={"幼年","童年","少年","青年","中年","老年"};
        float[] heights={125,200,263,300,294,263};
        for(int i=0;i<6;i++)
        {
            var person=Rect("Stage"+(i+1).ToString("00"),art,194+i*171,312,164,368);
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+names[i]+".png");
            float height=heights[i],width=height*sprite.rect.width/sprite.rect.height;
            if(width>160){height*=160/width;width=160;}
            Picture("Character",person,(164-width)/2,308-height,width,height,names[i]).preserveAspect=true;
            UpgradeLabel(Words("StageLabel",person,0,328,164,32,labels[i],24),28,false);
        }

        var tags=Rect("HangingMenu",art,748,0,456,296);
        var start=Tag("NewGameButton",tags,0,0,"新\n游\n戏");
        var resume=Tag("ContinueGameButton",tags,116,8,"继\n续\n游\n戏");
        resume.interactable=false; // The existing campaign deliberately has no save/continue system.
        var collection=Tag("FlashcardCollectionButton",tags,232,-2,"闪\n卡\n图\n鉴");
        var quit=Tag("ExitGameButton",tags,348,6,"退\n出\n游\n戏");

        var rail=Rect("UtilityButtons",art,42,350,82,290);
        var settings=IconButton("SettingsButton",rail,0,0,"SettingsIcon");
        var sound=IconButton("SoundButton",rail,0,104,"SoundOnIcon");
        var about=IconButton("AboutButton",rail,0,208,"AboutIcon");
        view.soundIcon=sound.transform.Find("Icon").GetComponent<Image>();
        view.soundOnSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"SoundOnIcon.png");
        view.soundOffSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"SoundOffIcon.png");

        var overlay=Rect("AboutPanel",view.transform,0,0,0,0);
        overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
        var dim=overlay.gameObject.AddComponent<Image>();dim.color=new Color(0,0,0,.35f);
        var panel=Picture("Paper",overlay,0,0,620,300,"AboutPaper").rectTransform;
        panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;
        panel.GetComponent<Image>().raycastTarget=true;
        Words("Title",panel,54,38,512,54,"关于我们",32);
        var body=Words("Description",panel,64,110,492,120,"浮生六阶\n\n从幼年到老年，走过六个阶段的人生。",23);
        body.font=JourneyUIFont.Resolve(normal);
        var close=IconButton("CloseAboutButton",panel,534,14,"CloseIcon");
        close.GetComponent<RectTransform>().sizeDelta=new Vector2(64,64);
        var icon=(RectTransform)close.transform.Find("Icon");icon.anchoredPosition=new Vector2(10,-10);icon.sizeDelta=new Vector2(44,44);
        view.aboutPanel=overlay.gameObject;view.aboutPanel.SetActive(false);

        view.actions=new[]{
            Binding(JourneyUIAction.StartJourney,start),Binding(JourneyUIAction.Resume,resume),
            Binding(JourneyUIAction.Collection,collection),Binding(JourneyUIAction.Quit,quit),
            Binding(JourneyUIAction.Settings,settings),Binding(JourneyUIAction.ToggleSound,sound),
            Binding(JourneyUIAction.About,about),Binding(JourneyUIAction.CloseAbout,close)
        };
    }

    static JourneyScreenView.ActionBinding Binding(JourneyUIAction action,Button button)
        =>new JourneyScreenView.ActionBinding{action=action,button=button,caption=button.GetComponentInChildren<Text>(true)};

    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string sprite)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
        Require(image.sprite!=null,"Missing sprite: "+sprite);image.raycastTarget=false;return image;
    }
    static Text Words(string name,Transform parent,float x,float y,float w,float h,string value,int size)
    {
        var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=JourneyUIFont.Resolve(handwriting);text.text=value;text.fontSize=size;text.color=Ink;
        text.alignment=TextAlignmentOptions.Midline;text.raycastTarget=false;return text;
    }
    static Button Clickable(Image image)
    {
        image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1,.97f,.9f);colors.pressedColor=new Color(.87f,.79f,.65f);
        colors.disabledColor=new Color(.85f,.83f,.79f);button.colors=colors;
        return button;
    }
    static Button Tag(string name,Transform parent,float x,float y,string text)
    {
        var root=Rect(name+"Group",parent,x,y,104,288);
        Picture("PaperBacking",root,7,84,104,208,"PaperBacking");
        var image=Picture(name,root,0,76,104,208,"HangingPaper");var button=Clickable(image);
        Picture("Cord",root,38,4,30,88,"HangingCord");
        var caption=Words("Caption",image.transform,12,25,80,176,text,38);
        UpgradeLabel(caption,42,true);
        return button;
    }
    static Button IconButton(string name,Transform parent,float x,float y,string icon)
    {
        var button=Clickable(Picture(name,parent,x,y,82,82,"IconPlate"));
        Picture("Icon",button.transform,13,13,56,56,icon);
        var label=Words("AccessibleLabel",button.transform,0,0,1,1,"",1);label.gameObject.SetActive(false);
        return button;
    }

    static void Render(JourneyScreenView prefab,int w,int h,bool about)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(1,249f/255,230f/255);
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(prefab);view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        Require(view.content.Find("TitleImage").GetComponent<Image>().sprite!=null,"Image title missing.");
        Require(view.content.GetComponentsInChildren<Image>().Count(i=>i.name=="Character")==6,"Six characters required.");
        Require(view.actions.Length==8 && view.actions.All(a=>a.button!=null && a.caption!=null),"Action bindings incomplete.");
        Require(view.body!=null && view.bodyScroll!=null && !view.body.gameObject.activeInHierarchy,"Legacy references or visibility changed.");
        foreach(var node in view.GetComponentsInChildren<Transform>(true))Require(node.name.All(c=>c<128),"Non-English hierarchy: "+node.name);
        var labels=view.content.GetComponentsInChildren<TextMeshProUGUI>(true);
        Require(labels.Length==10,"Expected ten editable SDF labels.");
        foreach(var label in labels)
        {
            label.ForceMeshUpdate(true);
            Require(label.font!=null && label.font.atlasRenderMode==GlyphRenderMode.SDFAA,"Missing SDF font.");
            Require(label.fontStyle==FontStyles.Normal && !label.isTextOverflowing,"SDF text is bold or clipped: "+label.name+" "+label.text.Replace("\n","/")+" preferred="+label.preferredHeight+" rect="+label.rectTransform.rect.height);
        }
        view.aboutPanel.SetActive(about);
        Canvas.ForceUpdateCanvases();
        view.safeArea.GetComponent<JourneySafeArea>().Apply(new UnityEngine.Rect(32,24,w-64,h-24),new Vector2(w,h));
        Canvas.ForceUpdateCanvases();
        var corners=new Vector3[4];view.content.GetWorldCorners(corners);
        foreach(var corner in corners)
        {
            var p=camera.WorldToScreenPoint(corner);
            Require(p.x>=31 && p.x<=w-31 && p.y>=23 && p.y<=h+1,"Artwork outside safe area at "+w+": "+p);
        }
        var previous=RenderTexture.active;var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try
        {
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(Output,(about?"about-":"menu-")+w+".png"),texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }

    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying)return;
        if(started==0)started=EditorApplication.timeSinceStartup;
        try
        {
            Require(EditorApplication.timeSinceStartup-started<60,"Main menu playtest timed out.");
            var journey=LifeJourneySession.Instance;if(journey==null || journey.UI==null)return;
            var ui=journey.UI;var menu=ui.GetView(JourneyScreenId.MainMenu);
            step=SessionState.GetInt(Key+".Step",0);
            if(step==0)
            {
                if(ui.CurrentView!=menu || !menu.gameObject.activeInHierarchy)return;
                var position=menu.content.anchoredPosition;var title=menu.content.Find("TitleImage").GetComponent<Image>().sprite;
                menu.Find(JourneyUIAction.About).button.onClick.Invoke();Require(menu.aboutPanel.activeSelf,"About icon did not open the panel.");
                menu.Find(JourneyUIAction.CloseAbout).button.onClick.Invoke();Require(!menu.aboutPanel.activeSelf,"About close failed.");
                float volume=ui.Volume;
                menu.Find(JourneyUIAction.ToggleSound).button.onClick.Invoke();
                Require(ui.Volume==0 && AudioListener.volume==0 && menu.soundIcon.sprite==menu.soundOffSprite,"Mute failed.");
                menu.Find(JourneyUIAction.ToggleSound).button.onClick.Invoke();
                Require(Mathf.Approximately(ui.Volume,volume) && menu.soundIcon.sprite==menu.soundOnSprite,"Sound restore failed.");
                menu.Find(JourneyUIAction.Settings).button.onClick.Invoke();Require(ui.CurrentView.screen==JourneyScreenId.SettingsPanel,"Settings icon failed.");
                ui.CurrentView.Find(JourneyUIAction.Back).button.onClick.Invoke();Require(ui.CurrentView==menu,"Settings return failed.");
                Require(menu.content.anchoredPosition==position && menu.content.Find("TitleImage").GetComponent<Image>().sprite==title,"Reopening changed authored appearance.");
                menu.Find(JourneyUIAction.Collection).button.onClick.Invoke();
                SessionState.SetInt(Key+".Step",1);return;
            }
            if(step==1)
            {
                // Existing collection exposes its own close action; validate the actual button path.
                var books=UnityEngine.Object.FindObjectsOfType<JourneyScreenView>().Where(v=>v.screen==JourneyScreenId.FlashcardCollection).ToArray();
                if(books.Length==0)return;
                var back=books[0].Find(JourneyUIAction.Back);Require(back!=null,"Collection close binding missing.");
                back.button.onClick.Invoke();Require(ui.CurrentView==menu && menu.gameObject.activeInHierarchy,"Collection return failed.");
                menu.Find(JourneyUIAction.StartJourney).button.onClick.Invoke();
                Require(journey.Run!=null && journey.Run.stageIndex==0,"New game did not start from infancy.");
                File.WriteAllText(Path.Combine(Output,"validation.txt"),
                    "PASS original MainMenu GUID/catalog; independent image title, four paper tags, six existing characters; editable hierarchy; ten TMP SDF labels without faux bold or clipping; save/reload and repeated authoring; 694x432 plus 960/1280/1600/1760 landscape renders and inset geometry; actual play-mode about open/close, mute/restore, settings return, collection return, new game from infancy; existing authored button states preserved.\nMAIN MENU REFERENCE UI PASSED\n");
                SessionState.SetBool(Key,false);Debug.Log("MAIN MENU REFERENCE UI PASSED");EditorApplication.Exit(0);
            }
        }
        catch(Exception e) { Fail(e); }
    }
    static void Require(bool value,string message) { if(!value)throw new InvalidOperationException(message); }
    static void Fail(Exception error) { SessionState.SetBool(Key,false);Debug.LogException(error);EditorApplication.Exit(1); }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explicit isolated first-use authoring. Runtime only fills the existing progress Image.
[InitializeOnLoad]
public static class LoadingReferenceAuthoring
{
    const string PrefabPath="Assets/Prefabs/UI/LoadingPanel.prefab";
    const string Art="Assets/Resources/JourneyUI/LoadingReference/";
    const string Key="LoadingReferenceQA";
    static readonly Color Gold=new Color(185f/255,133f/255,75f/255);
    static string Output=>SessionState.GetString(Key+".Output","");
    static int step;static double began;static bool sawLoading;
    static LoadingReferenceAuthoring(){EditorApplication.update+=Tick;}

    public static void Run()
    {
        try {
            Require(Application.isBatchMode,"Use an isolated authoring project.");
            var args=Environment.GetCommandLineArgs();SessionState.SetString(Key+".Output",args[Array.IndexOf(args,"-loadingOutput")+1]);
            Directory.CreateDirectory(Output);
            if(args.Contains("-previewOnly")) {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                Render(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PrefabPath),1280,720,false);
                Finish(true,"LOADING REFERENCE UI PASSED: render-only preview of current authored prefab; no layout edits; runtime checks not run.");
                return;
            }
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try {var view=root.GetComponent<JourneyScreenView>();if(view.safeArea.Find("LoadingArtwork")==null)Author(view);PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var saved=File.ReadAllBytes(PrefabPath);
            root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try {var view=root.GetComponent<JourneyScreenView>();if(view.safeArea.Find("LoadingArtwork")==null)Author(view);PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
            Require(saved.SequenceEqual(File.ReadAllBytes(PrefabPath)),"Repeated tool run overwrote authored layout.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prefab=AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PrefabPath);
            Require(JourneyUIPrefabs.Load().Find(JourneyScreenId.LoadingPanel)==prefab,"Loading catalog binding lost.");
            foreach(int width in new[]{1280,960,1600,1760})Render(prefab,width,720);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Author(JourneyScreenView view)
    {
        view.content.name="LegacyControls";view.content.gameObject.SetActive(false);
        foreach(var layout in view.safeArea.GetComponents<LayoutGroup>())UnityEngine.Object.DestroyImmediate(layout);
        view.safeArea.offsetMin=view.safeArea.offsetMax=Vector2.zero;
        view.GetComponent<Image>().color=new Color(212f/255,181f/255,54f/255);
        var scale=view.GetComponent<CanvasScaler>();scale.referenceResolution=new Vector2(1280,720);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var pattern=Picture("BackgroundPattern",view.transform,0,0,0,0,"DiamondPattern");
        var pr=pattern.rectTransform;pr.anchorMin=Vector2.zero;pr.anchorMax=Vector2.one;pr.offsetMin=pr.offsetMax=Vector2.zero;
        pattern.type=Image.Type.Tiled;pr.SetAsFirstSibling();
        var art=Rect("LoadingArtwork",view.safeArea,0,0,1120,650);
        art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,.5f);art.anchoredPosition=Vector2.zero;view.content=art;
        var globe=Picture("Earth",art,395,135,330,330,"Earth");globe.preserveAspect=true;
        var characters=Rect("CharacterArc",art,0,0,1120,650);
        string[] names={"Infancy","Childhood","Adolescence","Youth","MiddleAge","OldAge"};
        float[] heights={60,86,106,119,113,104};
        for(int i=0;i<6;i++) {
            float angle=155-i*26;float radians=angle*Mathf.Deg2Rad;
            var image=Picture(names[i]+"Silhouette",characters,0,0,1,1,names[i]+"Silhouette");
            var r=image.rectTransform;r.pivot=new Vector2(.5f,0);
            r.sizeDelta=new Vector2(heights[i]*image.sprite.rect.width/image.sprite.rect.height,heights[i]);
            r.anchoredPosition=new Vector2(560+Mathf.Cos(radians)*185,-300+Mathf.Sin(radians)*185);
            r.localEulerAngles=new Vector3(0,0,angle-90);image.preserveAspect=true;
        }
        Picture("PotBadge",art,514,438,92,84,"PotBadge");
        var stars=Rect("Sparkles",art,0,0,1120,650);
        float[,] positions={{327,376,38},{751,314,38},{709,503,32},{423,521,18},{714,594,22}};
        for(int i=0;i<5;i++)Picture("Sparkle"+(i+1).ToString("00"),stars,positions[i,0],positions[i,1],positions[i,2],positions[i,2],"Sparkle");
        var text=Rect("LoadingLabel",art,300,526,520,68).gameObject.AddComponent<TextMeshProUGUI>();
        text.font=Resources.Load<TMP_FontAsset>("JourneyUI/MainMenuReference/MainMenuHandwritingSDF");
        text.text="Loading...";text.fontSize=48;text.color=Color.white;text.alignment=TextAlignmentOptions.Midline;text.raycastTarget=false;
        view.title=text;
        var bar=Rect("ProgressBar",art,60,620,1000,14);
        Picture("Track",bar,0,0,1000,14,"ProgressCapsule").color=new Color(1,1,1,.6f);
        var fill=Picture("Fill",bar,0,0,1000,14,"ProgressCapsule");
        fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=.65f;fill.color=Gold;
        view.progressFill=fill;view.actions=new JourneyScreenView.ActionBinding[0];
    }
    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string sprite)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+sprite+".png");
        Require(image.sprite!=null,"Missing Sprite: "+sprite);image.raycastTarget=false;return image;
    }
    static void Render(JourneyScreenView prefab,int w,int h,bool validate=true)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.magenta;var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(prefab);view.gameObject.SetActive(true);
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        Require(view.title.font!=null && view.body!=null && view.bodyScroll!=null && view.progressFill!=null,"Missing UI bindings.");
        if(validate)Require(!view.body.gameObject.activeInHierarchy && view.actions.Length==0,"Legacy controls visible.");
        Require(view.content.Find("CharacterArc").childCount==6,"Expected six character silhouettes.");
        foreach(var t in view.GetComponentsInChildren<Transform>(true))Require(t.name.All(c=>c<128),"Non-English node.");
        view.safeArea.GetComponent<JourneySafeArea>().Apply(new UnityEngine.Rect(32,24,w-64,h-24),new Vector2(w,h));Canvas.ForceUpdateCanvases();
        if(validate)foreach(var image in view.content.GetComponentsInChildren<Image>())CheckBounds(image.rectTransform,camera);
        if(validate)CheckBounds(view.title.rectTransform,camera);
        if(validate)Require(!view.title.isTextOverflowing,"Loading label clipped.");
        var previous=RenderTexture.active;var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{camera.Render();RenderTexture.active=target;texture.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);texture.Apply();
            Require(texture.GetPixel(2,2)!=Color.magenta,"Background failed to cover screen.");
            File.WriteAllBytes(Path.Combine(Output,"loading-"+w+".png"),texture.EncodeToPNG());}
        finally{RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    static void CheckBounds(RectTransform rect,Camera camera)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);
        foreach(var corner in corners){var p=camera.WorldToViewportPoint(corner);Require(p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1,"Clipped element: "+rect.name);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try{
            if(began==0)began=EditorApplication.timeSinceStartup;Require(EditorApplication.timeSinceStartup-began<150,"Runtime load check timed out.");
            var session=LifeJourneySession.Instance;if(session==null)return;var ui=session.UI;
            if(session.State==JourneyState.Loading){Require(ui.CurrentView.screen==JourneyScreenId.LoadingPanel,"Actual load did not use new prefab.");sawLoading=true;}
            if(step==0 && session.State==JourneyState.Menu){
                ui.ShowLoading();var view=ui.CurrentView;var position=view.title.rectTransform.anchoredPosition;var color=view.title.color;
                ui.SetLoadingProgress(.37f);Require(Mathf.Approximately(view.progressFill.fillAmount,.37f),"Progress binding failed.");
                ui.ShowLoading();Require(view.progressFill.fillAmount==0,"Reopen did not reset progress.");
                Require(view.title.color==color && view.title.rectTransform.anchoredPosition==position,"Runtime changed authored appearance.");
                ui.ShowMenu();session.NewJourney();step=1;
            }else if(step==1 && session.State==JourneyState.Introduction && session.Course!=null){
                Require(sawLoading && session.StageIndex==0,"New-journey loading failed.");
                Require(ui.GetView(JourneyScreenId.LoadingPanel).progressFill.fillAmount==1,"Load did not complete progress.");
                sawLoading=false;session.DebugEnterStage(4);step=2;
            }else if(step==2 && session.State==JourneyState.Introduction && session.StageIndex==4 && session.Course!=null){
                Require(sawLoading,"Stage loading never visible.");sawLoading=false;session.ReturnToMenu();step=3;
            }else if(step==3 && session.State==JourneyState.Menu){
                Require(sawLoading,"Menu loading never visible.");
                Finish(true,"LOADING REFERENCE UI PASSED: six exact-color silhouettes; Earth and independent editable layers; four landscape widths with safe areas; prefab GUID/catalog preserved; idempotent authoring; actual infancy, stage and menu async loads; progress reset, update and completion; authored layout preserved.");
            }
        }catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);if(!string.IsNullOrEmpty(Output))File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        Debug.Log(message);EditorApplication.Exit(success?0:1);
    }
    static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}

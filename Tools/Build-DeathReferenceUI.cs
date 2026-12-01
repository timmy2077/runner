using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Explicit offline amendment. No import-time or runtime generation of authored UI.
[InitializeOnLoad]
public static class DeathReferenceAuthoring
{
    const string PathName = "Assets/Prefabs/UI/DeathPanel.prefab";
    const string Art = "Assets/Resources/JourneyUI/SettingsReference/";
    const string Matte = "Assets/Resources/JourneyUI/PauseReference/";
    const string Key = "DeathReferenceQA";
    static readonly Color Ink = new Color(53f/255,39f/255,25f/255);
    static string Output => SessionState.GetString(Key + ".Output", "");
    static int step;
    static double began;
    static Font font;

    static DeathReferenceAuthoring() { EditorApplication.update += Tick; }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Use an isolated authoring project.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args,"-deathOutput")+1]);
            Directory.CreateDirectory(Output);
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
            var root = PrefabUtility.LoadPrefabContents(PathName);
            try
            {
                var view = root.GetComponent<JourneyScreenView>();
                if (view.safeArea.Find("DeathArtwork") == null) Author(view);
                PrefabUtility.SaveAsPrefabAsset(root,PathName);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            var before = File.ReadAllBytes(PathName);
            root = PrefabUtility.LoadPrefabContents(PathName);
            try
            {
                var view = root.GetComponent<JourneyScreenView>();
                if (view.safeArea.Find("DeathArtwork") == null) Author(view);
                PrefabUtility.SaveAsPrefabAsset(root,PathName);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Require(before.SequenceEqual(File.ReadAllBytes(PathName)), "Repeat run changed authored prefab.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(PathName);
            Require(JourneyUIPrefabs.Load().Find(JourneyScreenId.DeathPanel) == prefab,"Catalog binding lost.");
            var stages = LifeJourneySettings.Load().stages;
            for(int i=0;i<6;i++) Render(prefab,1280,720,stages[i],"death-stage-"+i);
            foreach(int width in new[]{960,1600,1760}) Render(prefab,width,720,stages[2],"death-"+width);
            // Exercise the actual game path, including death -> menu and death -> new infancy.
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }
        catch(Exception e) { Finish(false,e.ToString()); }
    }

    static void Author(JourneyScreenView view)
    {
        UnityEngine.Object.DestroyImmediate(view.content.gameObject);
        foreach(var layout in view.safeArea.GetComponents<LayoutGroup>()) UnityEngine.Object.DestroyImmediate(layout);
        view.safeArea.offsetMin = view.safeArea.offsetMax = Vector2.zero;
        view.GetComponent<Image>().color = new Color(.12f,.13f,.17f,.88f);
        var art = Rect("DeathArtwork",view.safeArea,0,0,820,484);
        art.anchorMin=art.anchorMax=art.pivot=new Vector2(.5f,.5f);
        art.anchoredPosition=Vector2.zero;
        view.content=art;
        Picture("PanelShadow",art,5,32,820,452,Art+"Panel.png",true).color=new Color(0,0,0,.24f);
        Picture("PanelBackground",art,0,24,820,452,Art+"Panel.png",true);
        var title=Picture("TitleBackground",art,62,0,268,58,Matte+"MatteTitle.png",true);
        view.title=Words("Title",title.transform,20,0,228,58,"此生落幕",28);
        var badge=Picture("EndBadge",art,4,-16,92,92,Art+"GearBadge.png");
        Words("Symbol",badge.transform,10,10,72,72,"终",36);
        view.stage=Words("StageLabel",art,70,134,680,42,"少年期",22);
        var scroll=Rect("DeathMessageScroll",art,70,188,680,130).gameObject.AddComponent<ScrollRect>();
        scroll.horizontal=false; scroll.vertical=true; scroll.movementType=ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity=24;
        var viewport=Rect("Viewport",scroll.transform,0,0,680,130);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
        var text=Words("DeathMessage",viewport,0,0,680,130,"压力太重，你走不下去了。",30);
        text.enableWordWrapping=true;text.overflowMode=TextOverflowModes.Overflow;
        var fitter=text.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport=viewport;scroll.content=text.rectTransform;
        view.body=text;view.bodyScroll=scroll;
        var exit=Control("ExitButton",art,210,354,170,62,"退出");
        var rebirth=Control("RebirthButton",art,440,354,170,62,"重生");
        view.actions=new[]{
            new JourneyScreenView.ActionBinding{action=JourneyUIAction.ReturnToMenu,button=exit,caption=exit.GetComponentInChildren<Text>()},
            new JourneyScreenView.ActionBinding{action=JourneyUIAction.StartJourney,button=rebirth,caption=rebirth.GetComponentInChildren<Text>()}
        };
    }

    static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);return rect;
    }
    static Image Picture(string name,Transform parent,float x,float y,float w,float h,string path,bool sliced=false)
    {
        var image=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);Require(image.sprite!=null,"Missing sprite: "+path);
        image.type=sliced?Image.Type.Sliced:Image.Type.Simple;image.pixelsPerUnitMultiplier=2;image.raycastTarget=false;return image;
    }
    static Text Words(string name,Transform parent,float x,float y,float w,float h,string value,int size)
    {
        var text=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=JourneyUIFont.Resolve(font);text.text=value;text.fontSize=size;text.color=Ink;
        text.alignment=TextAlignmentOptions.Midline;text.raycastTarget=false;return text;
    }
    static Button Control(string name,Transform parent,float x,float y,float w,float h,string caption)
    {
        var image=Picture(name,parent,x,y,w,h,Matte+"MatteButton.png",true);image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.highlightedColor=new Color(1,1,.95f);colors.pressedColor=new Color(.87f,.79f,.66f);button.colors=colors;
        Words("Caption",button.transform,8,0,w-16,h,caption,26);return button;
    }
    static void Render(JourneyScreenView prefab,int w,int h,LifeStageProfile profile,string file)
    {
        var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.13f,.17f);
        var target=new RenderTexture(w,h,24);camera.targetTexture=target;
        var view=UnityEngine.Object.Instantiate(prefab);view.gameObject.SetActive(true);
        view.body.text=profile.deathText;view.stage.text=profile.title;
        view.canvas.renderMode=RenderMode.ScreenSpaceCamera;view.canvas.worldCamera=camera;view.canvas.planeDistance=1;
        Require(view.actions.Length==2 && view.Find(JourneyUIAction.ReturnToMenu).caption.text=="退出" && view.Find(JourneyUIAction.StartJourney).caption.text=="重生","Action binding or captions lost.");
        Require(view.content.GetComponentsInChildren<Button>().Length==2,"Expected two visible buttons.");
        Require(view.GetComponentsInChildren<Transform>(true).All(t=>t.name.All(c=>c<128) && t.name!="Football" && t.name!="StageTimeline"),"Invalid hierarchy.");
        foreach(var text in view.GetComponentsInChildren<Text>()) Require(text.font!=null,"Missing font.");
        view.safeArea.GetComponent<JourneySafeArea>().Apply(new UnityEngine.Rect(32,24,w-64,h-24),new Vector2(w,h));
        Canvas.ForceUpdateCanvases();
        var corners=new Vector3[4];view.content.GetWorldCorners(corners);
        foreach(var corner in corners) { var p=camera.WorldToViewportPoint(corner);Require(p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1,"Panel clipped."); }
        Require(view.body.preferredWidth <= view.body.rectTransform.rect.width && view.body.preferredHeight <= view.bodyScroll.viewport.rect.height,"Stage quote clipped.");
        var previous=RenderTexture.active;var texture=new Texture2D(w,h,TextureFormat.RGB24,false);
        try {
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new UnityEngine.Rect(0,0,w,h),0,0);texture.Apply();
            File.WriteAllBytes(System.IO.Path.Combine(Output,file+".png"),texture.EncodeToPNG());
        }
        finally {
            RenderTexture.active=previous;camera.targetTexture=null;target.Release();
            UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(view.gameObject);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !Application.isPlaying) return;
        try {
            if(began==0) began=EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-began<150,"Runtime validation timed out.");
            var session=LifeJourneySession.Instance;if(session==null)return;
            var ui=session.UI;
            if(step==0 && session.State==JourneyState.Menu) { session.NewJourney();step=1; }
            else if(step==1 && session.State==JourneyState.Introduction && session.Course!=null) {
                session.Settings.deathFadeSeconds=.05f;session.BeginStage();session.Die();step=2;
            }
            else if(step==2 && session.State==JourneyState.Dead) {
                Require(ui.CurrentView.body.text==session.Profile.deathText && ui.CurrentView.stage.text==session.Profile.title,"Actual death text incorrect.");
                var view=ui.CurrentView;var size=view.body.fontSize;var pos=view.body.rectTransform.anchoredPosition;
                foreach(var stage in session.Settings.stages) {
                    ui.ShowDeath(stage.deathText);Require(view.body.text==stage.deathText,"Stage death copy overwritten.");
                }
                Require(view.body.fontSize==size && view.body.rectTransform.anchoredPosition==pos,"Runtime changed authored appearance.");
                view.Find(JourneyUIAction.ReturnToMenu).button.onClick.Invoke();step=3;
            }
            else if(step==3 && session.State==JourneyState.Menu) { session.DebugEnterStage(5);step=4; }
            else if(step==4 && session.State==JourneyState.Introduction && session.StageIndex==5 && session.Course!=null) {
                session.BeginStage();session.Die();step=5;
            }
            else if(step==5 && session.State==JourneyState.Dead) {
                Require(ui.CurrentView.body.text==session.Settings.stages[5].deathText,"Old-age death text incorrect.");
                ui.CurrentView.Find(JourneyUIAction.StartJourney).button.onClick.Invoke();step=6;
            }
            else if(step==6 && session.State==JourneyState.Introduction && session.Course!=null) {
                Require(session.StageIndex==0 && session.Run.deaths==0,"Rebirth did not start a fresh infancy.");
                Finish(true,"DEATH REFERENCE UI PASSED: six quotes; four landscape widths; safe area; English nodes; two actual buttons; death -> menu; old-age death -> fresh infancy; no runtime restyling; repeat authoring preserved.");
            }
        }
        catch(Exception e) { Finish(false,e.ToString()); }
    }
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);
        if(!string.IsNullOrEmpty(Output))File.WriteAllText(System.IO.Path.Combine(Output,"validation.txt"),message);
        Debug.Log(message);EditorApplication.Exit(success?0:1);
    }
    static void Require(bool value,string message) { if(!value)throw new InvalidOperationException(message); }
}

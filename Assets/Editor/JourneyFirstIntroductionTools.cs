using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor.Animations;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit first creation; existing authored prefabs are never regenerated.
[InitializeOnLoad]
public static class JourneyFirstIntroductionTools
{
    public const string PrefabPath = "Assets/Prefabs/UI/FirstJourneyIntroduction.prefab";
    public const string ArtPath = "Assets/Resources/JourneyUI/FirstIntroduction/LifeScroll.png";
    // Explicit replacement of the final title screen; the preceding scroll remains authored as-is.
    public static void ReplaceTitleWithNaming(GameObject root)
    {
        var view=root.GetComponent<JourneyFirstIntroductionView>();
        if(view.endCard!=null)UnityEngine.Object.DestroyImmediate(view.endCard.gameObject);
        if(view.enterGroup!=null)UnityEngine.Object.DestroyImmediate(view.enterGroup.gameObject);
        if(view.enterButton!=null)UnityEngine.Object.DestroyImmediate(view.enterButton.gameObject);
        view.endCard=null;view.enterGroup=null;view.enterButton=null;view.continueAtEndCard=true;
    }
    const string PreviewKey = "JourneyFirstIntroduction.PreviewRequested";
    static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
    static readonly Color Ink = new Color32(76, 61, 44, 255);
    static readonly Color Ochre = new Color32(185, 133, 75, 255);

    static JourneyFirstIntroductionTools() => EditorApplication.update += StartRequestedPreview;

    [MenuItem("浮生六阶/首次开局/修正宽屏留白（保留已有内容）")]
    public static void UseFullBleedArtwork()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if (!ConfigureFullBleedArtwork(root)) return;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    // Explicit authoring only. Background covers the display; controls retain viewport anchors.
    static bool ConfigureFullBleedArtwork(GameObject root)
    {
        var view = root.GetComponent<JourneyFirstIntroductionView>();
        var frame = (RectTransform)root.transform.Find("FilmFrame");
        if (frame.Find("PanoramaFrame") != null) return false;
        if (!view.animationConfigured || view.scrollTrack == null || view.scrollStart == null || view.scrollEnd == null)
            throw new InvalidOperationException("请先恢复原视频动画，再修正宽屏留白。");
        frame.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.None;
        frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one;
        frame.offsetMin = frame.offsetMax = Vector2.zero;
        var panorama = Region("PanoramaFrame", frame, Vector2.zero, Vector2.one);
        // Crop excess sky on wide screens while retaining the ground and characters' feet.
        panorama.pivot = new Vector2(.5f, 0);
        panorama.offsetMin = panorama.offsetMax = Vector2.zero;
        var fit = panorama.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9;
        view.scrollTrack.SetParent(panorama, false);
        view.scrollStart.SetParent(panorama, false);
        view.scrollEnd.SetParent(panorama, false);
        panorama.SetAsFirstSibling();
        view.Sample(view.Elapsed);
        return true;
    }

    [MenuItem("浮生六阶/首次开局/打开介绍预制体")]
    public static void OpenPrefab()
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (asset != null) { Selection.activeObject = asset; AssetDatabase.OpenAsset(asset); }
        else Debug.LogWarning("请先执行“创建缺失介绍并接入”。");
    }

    [MenuItem("浮生六阶/首次开局/预览完整开局（运行游戏）")]
    public static void PreviewNewGame()
    {
        if (EditorApplication.isPlaying)
        {
            LifeJourneySession.Instance?.DebugPreviewFirstIntroduction();
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        SessionState.SetBool(PreviewKey, true);
        EditorApplication.EnterPlaymode();
    }

    static void StartRequestedPreview()
    {
        if (!SessionState.GetBool(PreviewKey, false)) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode) { SessionState.SetBool(PreviewKey, false); return; }
        var session = LifeJourneySession.Instance;
        if (!Application.isPlaying || session == null || session.State != JourneyState.Menu) return;
        SessionState.SetBool(PreviewKey, false);
        session.DebugPreviewFirstIntroduction();
    }

    [MenuItem("浮生六阶/首次开局/升级为左右滑动（保留已有内容）")]
    public static void UpgradeToHorizontalBrowsing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if (root.GetComponent<JourneyFirstIntroductionView>().horizontalScroll != null) return;
            ConfigureHorizontalBrowsing(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("浮生六阶/首次开局/恢复原视频动画并支持滑动进度")]
    public static void RestoreOriginalAnimation()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if(root.GetComponent<JourneyFirstIntroductionView>().animationConfigured)return;
            ConfigureOriginalAnimation(root);
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    static void ConfigureOriginalAnimation(GameObject root)
    {
        var view=root.GetComponent<JourneyFirstIntroductionView>();
        var frame=root.transform.Find("FilmFrame") as RectTransform;
        var track=frame.Find("ScrollTrack") as RectTransform;
        var end=view.endCard.transform as RectTransform;
        float oldSpan=track.anchorMax.x-track.anchorMin.x;
        float storySpan=oldSpan-1;
        // Restore the original panorama geometry; keep all authored image/text components.
        end.SetParent(frame,false);end.anchorMin=Vector2.zero;end.anchorMax=Vector2.one;
        end.offsetMin=end.offsetMax=Vector2.zero;
        var endPaper=end.GetComponent<Image>();if(endPaper!=null)endPaper.enabled=false;
        view.endCard.blocksRaycasts=false;
        foreach(RectTransform child in track)
        {
            var min=child.anchorMin;var max=child.anchorMax;var lo=child.offsetMin;var hi=child.offsetMax;
            min.x*=oldSpan/storySpan;max.x*=oldSpan/storySpan;
            child.anchorMin=min;child.anchorMax=max;child.offsetMin=lo;child.offsetMax=hi;
        }
        track.anchorMax=new Vector2(track.anchorMin.x+storySpan,track.anchorMax.y);
        track.offsetMin=track.offsetMax=Vector2.zero;
        var enter=view.enterButton.transform as RectTransform;
        var enterMin=enter.anchorMin;var enterMax=enter.anchorMax;var enterLo=enter.offsetMin;var enterHi=enter.offsetMax;
        enter.SetParent(frame,false);enter.anchorMin=enterMin;enter.anchorMax=enterMax;enter.offsetMin=enterLo;enter.offsetMax=enterHi;
        view.enterGroup=enter.GetComponent<CanvasGroup>()??enter.gameObject.AddComponent<CanvasGroup>();
        view.scrollTrack=track;
        view.scrollStart=frame.Find("ScrollStart") as RectTransform;
        view.scrollEnd=frame.Find("ScrollEnd") as RectTransform;
        if(view.scrollStart==null)view.scrollStart=Region("ScrollStart",frame,new Vector2(0,.5f),new Vector2(0,.5f));
        if(view.scrollEnd==null)view.scrollEnd=Region("ScrollEnd",frame,new Vector2(1-storySpan,.5f),new Vector2(1-storySpan,.5f));
        view.scrollStart.gameObject.SetActive(true);view.scrollEnd.gameObject.SetActive(true);
        var veil=frame.Find("WhiteVeil");
        if(veil==null)veil=Picture("WhiteVeil",frame,Vector2.zero,Vector2.one,null,new Color32(255,253,246,255),false).transform;
        view.whiteVeil=veil.GetComponent<CanvasGroup>()??veil.gameObject.AddComponent<CanvasGroup>();
        veil.gameObject.SetActive(true);veil.SetSiblingIndex(track.GetSiblingIndex()+1);
        end.SetSiblingIndex(veil.GetSiblingIndex()+1);enter.SetSiblingIndex(end.GetSiblingIndex()+1);
        if(view.skipButton!=null)view.skipButton.transform.SetSiblingIndex(enter.GetSiblingIndex()+1);
        view.reveals=new[]
        {
            new JourneyFirstIntroductionView.Reveal{group=track.Find("Narration01").GetComponent<CanvasGroup>(),appearAt=1.2f,disappearAt=5.3f},
            new JourneyFirstIntroductionView.Reveal{group=track.Find("Narration02").GetComponent<CanvasGroup>(),appearAt=5.5f,disappearAt=9.7f},
            new JourneyFirstIntroductionView.Reveal{group=track.Find("Narration03").GetComponent<CanvasGroup>(),appearAt=9.5f,disappearAt=12.6f}
        };
        var inputTrack=Region("TimelineInputTrack",frame,Vector2.zero,new Vector2(storySpan+1,1));
        inputTrack.pivot=new Vector2(0,.5f);inputTrack.offsetMin=inputTrack.offsetMax=Vector2.zero;
        view.horizontalScroll.content=inputTrack;
        var controls=Region("PlaybackControls",frame,Vector2.zero,Vector2.one);
        view.playbackControls=controls.gameObject.AddComponent<CanvasGroup>();
        foreach(string name in new[]{"PreviousButton","NextButton","BrowseHint","BrowseScrollbar"})
        {
            var node=frame.Find(name);if(node!=null)node.SetParent(controls,false);
        }
        var hint=controls.Find("BrowseHint").GetComponent<TextMeshProUGUI>();hint.text="左右滑动控制进度 · 点击画面播放/暂停";
        hint.enableWordWrapping=false;hint.fontSize=18;
        view.playbackButton=Button("PlaybackButton",controls,new Vector2(.46f,.15f),new Vector2(.54f,.20f),"暂停",22,new Color32(250,246,236,240),Ink);
        view.playbackCaption=view.playbackButton.GetComponentInChildren<TextMeshProUGUI>();
        view.playbackControls.alpha=0;view.playbackControls.blocksRaycasts=false;
        view.animationConfigured=true;view.autoPlayOnOpen=true;
        view.Sample(0);
    }

    [MenuItem("浮生六阶/首次开局/改为金色连续箭头导航")]
    public static void RestyleGoldenNavigation()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            if(root.GetComponent<JourneyFirstIntroductionView>().goldenNavigationConfigured)return;
            ConfigureGoldenNavigation(root);
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    static void ConfigureGoldenNavigation(GameObject root)
    {
        const string folder="Assets/Resources/JourneyUI/FirstIntroduction/";
        string spritePath=folder+"AdvanceChevron.png",clipPath=folder+"AdvanceArrows.anim",controllerPath=folder+"AdvanceArrows.controller";
        var importer=(TextureImporter)AssetImporter.GetAtPath(spritePath);
        if(importer==null)throw new InvalidOperationException("缺少 AdvanceChevron.png。");
        if(importer.textureType!=TextureImporterType.Sprite)
        {
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
        var view=root.GetComponent<JourneyFirstIntroductionView>();
        var controls=view.playbackControls.transform;
        view.horizontalScroll.horizontalScrollbar=null;
        view.previousButton=null;view.playbackButton=null;view.playbackCaption=null;
        foreach(string name in new[]{"PreviousButton","BrowseScrollbar","BrowseHint","PlaybackButton"})
        {
            var obsolete=controls.Find(name);if(obsolete!=null)UnityEngine.Object.DestroyImmediate(obsolete.gameObject);
        }
        var next=view.nextButton;var rect=(RectTransform)next.transform;
        rect.anchorMin=rect.anchorMax=new Vector2(.93f,.09f);rect.pivot=new Vector2(.5f,.5f);
        rect.sizeDelta=new Vector2(123,64);rect.anchoredPosition=Vector2.zero;
        var background=next.GetComponent<Image>();background.sprite=null;background.color=Color.clear;
        foreach(Transform child in next.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        for(int i=0;i<3;i++)
        {
            var image=Picture("AdvanceArrow"+(i+1).ToString("00"),next.transform,new Vector2((i+.1f)/3,.08f),new Vector2((i+.9f)/3,.92f),sprite,Ochre,false);
            image.preserveAspect=true;image.gameObject.AddComponent<CanvasGroup>();
        }
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if(clip==null)
        {
            clip=new AnimationClip{name="AdvanceArrows",frameRate=30};
            // Three rounded chevrons, one-second cycle (half the original playback speed).
            float[] opacity={.28f,.48f,1};float[] appear={0,0,0},clear={.16f,.25f,.34f};
            for(int i=0;i<3;i++)
            {
                var curve=new AnimationCurve();
                if(appear[i]>0){curve.AddKey(0,0);curve.AddKey(appear[i]-.01f,0);}
                curve.AddKey(appear[i],opacity[i]);curve.AddKey(clear[i]-.01f,opacity[i]);curve.AddKey(clear[i],0);
                float returnAt=.40f+i*.05f;
                if(returnAt<.5f){curve.AddKey(returnAt-.01f,0);curve.AddKey(returnAt,opacity[i]);}
                curve.AddKey(.5f,i<3?opacity[i]:0);
                var keys=curve.keys;for(int k=0;k<keys.Length;k++)keys[k].time*=2;curve.keys=keys;
                for(int k=0;k<curve.length;k++){AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.Constant);AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.Constant);}
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("AdvanceArrow"+(i+1).ToString("00"),typeof(CanvasGroup),"m_Alpha"),curve);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,clipPath);
        }
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null)
        {
            controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var state=controller.layers[0].stateMachine.AddState("AdvanceArrows");state.motion=clip;
            controller.layers[0].stateMachine.defaultState=state;
        }
        var animator=next.GetComponent<Animator>();if(animator==null)animator=next.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController=controller;animator.updateMode=AnimatorUpdateMode.UnscaledTime;
        animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        view.alwaysShowNavigation=true;view.goldenNavigationConfigured=true;
        view.Sample(0);
    }

    [MenuItem("浮生六阶/首次开局/调整为三个慢速箭头")]
    public static void UseThreeSlowArrows()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        const string path="Assets/Resources/JourneyUI/FirstIntroduction/AdvanceArrows.anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var next=root.GetComponent<JourneyFirstIntroductionView>().nextButton.transform;
            var fourth=next.Find("AdvanceArrow04");
            if(fourth==null)return; // Explicit one-time migration; preserve subsequent hand edits.
            UnityEngine.Object.DestroyImmediate(fourth.gameObject);
            ((RectTransform)next).sizeDelta=new Vector2(123,((RectTransform)next).sizeDelta.y);
            for(int i=0;i<3;i++)
            {
                var arrow=(RectTransform)next.Find("AdvanceArrow"+(i+1).ToString("00"));
                arrow.anchorMin=new Vector2((i+.1f)/3,arrow.anchorMin.y);
                arrow.anchorMax=new Vector2((i+.9f)/3,arrow.anchorMax.y);
            }
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if(binding.path=="AdvanceArrow04"){AnimationUtility.SetEditorCurve(clip,binding,null);continue;}
                var curve=AnimationUtility.GetEditorCurve(clip,binding);var keys=curve.keys;
                for(int k=0;k<keys.Length;k++)
                {
                    keys[k].time*=2;
                    if(binding.path=="AdvanceArrow03")keys[k].value/=.72f;
                }
                curve.keys=keys;AnimationUtility.SetEditorCurve(clip,binding,curve);
            }
            EditorUtility.SetDirty(clip);
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    [MenuItem("浮生六阶/首次开局/追加一页介绍（片尾前）")]
    public static void AppendStoryPage()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null && stage.assetPath == PrefabPath)
        {
            var page = AppendPage(stage.prefabContentsRoot,true);
            EditorSceneManager.MarkSceneDirty(stage.scene);
            Selection.activeObject = page.gameObject;
            return;
        }
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try { AppendPage(root,false); PrefabUtility.SaveAsPrefabAsset(root,PrefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        if (!Application.isBatchMode) OpenPrefab();
    }

    static RectTransform AppendPage(GameObject root, bool undo)
    {
        var view = root.GetComponent<JourneyFirstIntroductionView>();
        if (view.horizontalScroll == null) throw new InvalidOperationException("请先升级为左右滑动。");
        var track = view.animationConfigured ? view.scrollTrack : view.horizontalScroll.content;
        var end = view.endCard!=null ? view.endCard.transform as RectTransform : null;
        float oldSpan = track.anchorMax.x-track.anchorMin.x;
        float newSpan = oldSpan+1;
        if (undo) { Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("追加开场介绍页"); Undo.RecordObject(track,"扩展长卷"); Undo.RecordObject(view,"延长介绍动画"); }
        foreach(RectTransform child in track)
        {
            if (undo) Undo.RecordObject(child,"保留已有内容布局");
            var min=child.anchorMin;var max=child.anchorMax;
            var offsetMin=child.offsetMin;var offsetMax=child.offsetMax;
            min.x*=oldSpan/newSpan;max.x*=oldSpan/newSpan;
            if(child==end){min.x+=1/newSpan;max.x+=1/newSpan;}
            child.anchorMin=min;child.anchorMax=max;child.offsetMin=offsetMin;child.offsetMax=offsetMax;
        }
        var trackMin=track.offsetMin;var trackMax=track.offsetMax;
        track.anchorMax=new Vector2(track.anchorMax.x+1,track.anchorMax.y);
        track.offsetMin=trackMin;track.offsetMax=trackMax;
        int number=1;
        while(track.Find("StoryPage"+number.ToString("00"))!=null)number++;
        float pageStart=view.animationConfigured?oldSpan:oldSpan-1;
        var page=Region("StoryPage"+number.ToString("00"),track,new Vector2(pageStart/newSpan,0),new Vector2((pageStart+1)/newSpan,1));
        var paper=page.gameObject.AddComponent<Image>();paper.color=new Color32(255,253,246,255);paper.raycastTarget=true;
        Label("ChapterLabel",page,new Vector2(.15f,.72f),new Vector2(.85f,.79f),"沿途的故事",24,Ochre);
        Label("NarrationText",page,new Vector2(.15f,.50f),new Vector2(.85f,.71f),"在这里，写下属于这一生的故事。",40,Ink).enableWordWrapping=true;
        var art=Picture("ChapterArtwork",page,new Vector2(.2f,.17f),new Vector2(.8f,.45f),null,Color.white,false);
        art.preserveAspect=true;art.gameObject.SetActive(false);
        if(view.animationConfigured)
        {
            var group=page.gameObject.AddComponent<CanvasGroup>();
            float start=view.duration-2;
            view.reveals=view.reveals.Concat(new[]{new JourneyFirstIntroductionView.Reveal{group=group,appearAt=start,disappearAt=start+4.5f}}).ToArray();
            var keys=view.scrollProgress.keys;
            float ratio=(oldSpan-1)/(newSpan-1);
            for(int i=0;i<keys.Length;i++){keys[i].value*=ratio;keys[i].inTangent*=ratio;keys[i].outTangent*=ratio;}
            view.scrollProgress=new AnimationCurve(keys);view.scrollProgress.AddKey(new Keyframe(view.duration+3,1));
            var whiteKeys=view.whiteOpacity.keys;
            for(int i=0;i<whiteKeys.Length;i++)if(whiteKeys[i].time>=view.endCardAt-.5f)whiteKeys[i].time+=5;
            view.whiteOpacity=new AnimationCurve(whiteKeys);
            view.duration+=5;view.endCardAt+=5;view.enterAt+=5;
            if(undo){Undo.RecordObject(view.scrollEnd,"延长横移范围");Undo.RecordObject(view.horizontalScroll.content,"延长滑动范围");}
            view.scrollEnd.anchorMin=view.scrollEnd.anchorMax=new Vector2(1-newSpan,.5f);
            view.horizontalScroll.content.anchorMax=new Vector2(newSpan+1,1);
            group.alpha=0;
        }
        else if(end!=null)page.SetSiblingIndex(end.GetSiblingIndex());
        if(undo)Undo.RegisterCreatedObjectUndo(page.gameObject,"追加介绍页");
        return page;
    }

    [MenuItem("浮生六阶/首次开局/创建缺失介绍并接入")]
    public static void CreateMissingAndBind()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        if (Font == null || !File.Exists(ArtPath)) throw new InvalidOperationException("缺少 MiSansRegularSDF 或首次开局长卷插画。");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            CreatePrefab();
        }
        var catalog = JourneyUIPrefabs.Load();
        if (catalog == null) throw new InvalidOperationException("缺少 JourneyUIPrefabs.asset。");
        if (catalog.Find(JourneyScreenId.FirstJourneyIntroduction) == null)
        {
            var screen = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<JourneyScreenView>();
            catalog.screens = catalog.screens.Concat(new[] { screen }).ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }

    static void CreatePrefab()
    {
        var root = new GameObject("FirstJourneyIntroduction", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        try
        {
            root.layer = 5;
            var screen = root.AddComponent<JourneyScreenView>();
            screen.screen = JourneyScreenId.FirstJourneyIntroduction;
            screen.canvas = root.GetComponent<Canvas>();
            screen.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            screen.canvas.sortingOrder = 110;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            var view = root.AddComponent<JourneyFirstIntroductionView>();
            Picture("InputBlocker", root.transform, Vector2.zero, Vector2.one, null, new Color32(250, 246, 236, 255), true);
            var frame = Region("FilmFrame", root.transform, Vector2.zero, Vector2.one);
            frame.gameObject.AddComponent<RectMask2D>();
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9;
            screen.safeArea = frame;
            screen.content = frame;
            var track = Region("ScrollTrack", frame, Vector2.zero, new Vector2(1.6875f,1));
            track.pivot = new Vector2(0,.5f);
            track.offsetMin = track.offsetMax = Vector2.zero;
            Picture("LifeScrollArtwork", track, Vector2.zero, Vector2.one,
                AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath), Color.white, false);
            Narration(track, "Narration01", .22f, "初来人间", "从蹒跚起步，\n到迎风奔跑。");
            Narration(track, "Narration02", .49f, "沿途选择", "你会遇见选择，\n也会学会告别。");
            Narration(track, "Narration03", .76f, "六段时光", "走过六段时光，\n把这一生留在心里。");
            var end = Region("EndCard", frame, Vector2.zero, Vector2.one);
            view.endCard = end.gameObject.AddComponent<CanvasGroup>();
            view.endCard.alpha = 0;
            view.endCard.blocksRaycasts = false;
            Label("EndEyebrow", end, new Vector2(.22f,.66f), new Vector2(.78f,.70f), "一生 · 六程", 22, Ochre);
            screen.title = Label("GameTitle", end, new Vector2(.15f,.47f), new Vector2(.85f,.64f), "浮生六阶", 90, Ochre);
            screen.title.characterSpacing = 20;
            screen.body = Label("EndCaption", end, new Vector2(.15f,.37f), new Vector2(.85f,.44f), "人生不可重来。每次重生，都从幼年开始。", 27, Ink);
            view.enterButton = Button("EnterJourneyButton", frame, new Vector2(.415f,.20f), new Vector2(.585f,.27f), "开始这一生", 28, Ochre, Color.white);
            view.enterButton.interactable = false;
            ConfigureHorizontalBrowsing(root);
            ConfigureOriginalAnimation(root);
            ConfigureGoldenNavigation(root);
            ConfigureFullBleedArtwork(root);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            ReplaceTitleWithNaming(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void Narration(Transform parent, string name, float x, string eyebrow, string body)
    {
        var rect = Region(name, parent, new Vector2(x-.15f,.39f), new Vector2(x+.15f,.64f));
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1;
        group.blocksRaycasts = false;
        Label("ChapterLabel", rect, new Vector2(0,.74f), Vector2.one, eyebrow, 22, Ochre);
        var text = Label("NarrationText", rect, Vector2.zero, new Vector2(1,.72f), body, 46, Ink);
        text.lineSpacing = 18;
    }

    static void ConfigureHorizontalBrowsing(GameObject root)
    {
        var view = root.GetComponent<JourneyFirstIntroductionView>();
        var frame = root.transform.Find("FilmFrame") as RectTransform;
        var track = frame != null ? frame.Find("ScrollTrack") as RectTransform : null;
        var end = view.endCard.transform as RectTransform;
        if (frame == null || track == null || end == null) throw new InvalidOperationException("介绍预制体缺少长卷或片尾节点。");
        // Add a full viewport at the right. Re-anchor existing content without changing
        // its widths, offsets, text, artwork or placement relative to the panorama.
        float oldSpan = track.anchorMax.x - track.anchorMin.x;
        if (oldSpan <= 0) throw new InvalidOperationException("长卷需要使用横向拉伸锚点。");
        float newSpan = oldSpan + 1;
        foreach (RectTransform child in track)
        {
            var min = child.anchorMin; var max = child.anchorMax;
            var offsetMin = child.offsetMin; var offsetMax = child.offsetMax;
            min.x *= oldSpan / newSpan; max.x *= oldSpan / newSpan;
            child.anchorMin = min; child.anchorMax = max;
            child.offsetMin = offsetMin; child.offsetMax = offsetMax;
            var group = child.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1;
        }
        var trackMax = track.anchorMax; trackMax.x += 1; track.anchorMax = trackMax;
        track.offsetMin = track.offsetMax = Vector2.zero;
        end.SetParent(track,false);
        end.anchorMin = new Vector2(oldSpan/newSpan,0); end.anchorMax = Vector2.one;
        end.offsetMin = end.offsetMax = Vector2.zero;
        view.endCard.alpha = 1; view.endCard.interactable = view.endCard.blocksRaycasts = true;
        var paper = end.GetComponent<Image>() ?? end.gameObject.AddComponent<Image>();
        paper.color = new Color32(255,253,246,255); paper.raycastTarget = true;
        var enter = view.enterButton.transform as RectTransform;
        var enterMin = enter.anchorMin; var enterMax = enter.anchorMax;
        var enterOffsetMin = enter.offsetMin; var enterOffsetMax = enter.offsetMax;
        enter.SetParent(end,false);
        enter.anchorMin = enterMin; enter.anchorMax = enterMax;
        enter.offsetMin = enterOffsetMin; enter.offsetMax = enterOffsetMax;
        var enterGroup = enter.GetComponent<CanvasGroup>();
        if (enterGroup != null) { enterGroup.alpha = 1; enterGroup.interactable = enterGroup.blocksRaycasts = true; }
        foreach (string name in new[] { "WhiteVeil", "ScrollStart", "ScrollEnd" })
        {
            var obsolete = frame.Find(name);
            if (obsolete != null) obsolete.gameObject.SetActive(false);
        }
        var input = frame.GetComponent<Image>() ?? frame.gameObject.AddComponent<Image>();
        input.color = Color.clear; input.raycastTarget = true;
        var scroll = frame.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = frame; scroll.content = track;
        scroll.horizontal = true; scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true; scroll.decelerationRate = .135f; scroll.scrollSensitivity = 65;
        view.horizontalScroll = scroll;
        view.previousButton = Button("PreviousButton",frame,new Vector2(.29f,.045f),new Vector2(.33f,.10f),"←",26,new Color32(250,246,236,240),Ink);
        view.nextButton = Button("NextButton",frame,new Vector2(.67f,.045f),new Vector2(.71f,.10f),"→",26,new Color32(250,246,236,240),Ink);
        Label("BrowseHint",frame,new Vector2(.34f,.095f),new Vector2(.66f,.14f),"左右拖动，慢慢看",20,Ink);
        var bar = Picture("BrowseScrollbar",frame,new Vector2(.35f,.061f),new Vector2(.65f,.071f),null,new Color32(185,133,75,38),true);
        var handle = Picture("Handle",bar.transform,Vector2.zero,Vector2.one,null,Ochre,true);
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.LeftToRight; scrollbar.transition = Selectable.Transition.None;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        scroll.horizontalScrollbar = scrollbar;
        view.previousButton.interactable = false;
        view.enterButton.interactable = false;
        // These controls remain above the scrolling pages.
        if(view.skipButton!=null)
        {
            view.skipButton.gameObject.SetActive(true);
            view.skipButton.transform.SetAsLastSibling();
        }
    }

    static RectTransform Region(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    static Image Picture(string name, Transform parent, Vector2 min, Vector2 max, Sprite sprite, Color color, bool raycast)
    {
        var image = Region(name,parent,min,max).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.color = color; image.raycastTarget = raycast;
        return image;
    }
    static TextMeshProUGUI Label(string name, Transform parent, Vector2 min, Vector2 max, string text, float size, Color color)
    {
        var label = Region(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = Font; label.fontSharedMaterial = Font.material;
        label.text = text; label.fontSize = size; label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false; label.raycastTarget = false;
        return label;
    }
    static Button Button(string name, Transform parent, Vector2 min, Vector2 max, string text, float size, Color color, Color ink)
    {
        var image = Picture(name,parent,min,max,null,color,true);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        Label("Label",image.transform,Vector2.zero,Vector2.one,text,size,ink);
        return button;
    }
}

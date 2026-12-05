using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

// Explicit first creation only. Existing prefabs, clips and visual edits are preserved.
public static class JourneyBirthSequenceTools
{
    public const string NamingPath = "Assets/Prefabs/UI/NamingPanel.prefab";
    public const string LetterPath = "Assets/Prefabs/UI/WelcomeLetterPanel.prefab";
    public const string Art = "Assets/Resources/JourneyUI/BirthLetter/";
    static readonly Color Gold = new Color32(185,133,75,255), Paper = new Color32(255,243,211,255), Ink = new Color32(92,65,41,255);
    static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset");
    static TMP_FontAsset Bold => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/Fonts/MiSansBoldSDF.asset");

    [MenuItem("浮生六阶/取名与欢迎信/创建缺失预制体并接入")]
    public static void CreateMissingAndBind()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出播放模式。");
        CreateMissing(JourneyScreenId.NamingPanel); CreateMissing(JourneyScreenId.WelcomeLetterPanel);
        var catalog = JourneyUIPrefabs.Load();
        if (catalog == null) throw new InvalidOperationException("缺少 JourneyUIPrefabs。");
        var screens = (catalog.screens ?? new JourneyScreenView[0]).ToList();
        foreach (var id in new[]{JourneyScreenId.NamingPanel,JourneyScreenId.WelcomeLetterPanel})
            if (!screens.Any(v=>v!=null && v.screen==id)) screens.Add(AssetDatabase.LoadAssetAtPath<JourneyScreenView>(id==JourneyScreenId.NamingPanel?NamingPath:LetterPath));
        catalog.screens = screens.ToArray(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
    }

    [MenuItem("浮生六阶/取名与欢迎信/打开取名预制体")]
    public static void OpenNaming() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(NamingPath));
    [MenuItem("浮生六阶/取名与欢迎信/打开欢迎信预制体")]
    public static void OpenLetter() => AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<GameObject>(LetterPath));

    public static JourneyScreenView CreateMissing(JourneyScreenId id)
    {
        string path = id==JourneyScreenId.NamingPanel ? NamingPath : LetterPath;
        var existing=AssetDatabase.LoadAssetAtPath<JourneyScreenView>(path); if(existing!=null)return existing;
        var screen=Screen(id);
        try { if(id==JourneyScreenId.NamingPanel) Naming(screen); else Letter(screen);
            return PrefabUtility.SaveAsPrefabAsset(screen.gameObject,path).GetComponent<JourneyScreenView>(); }
        finally { UnityEngine.Object.DestroyImmediate(screen.gameObject); }
    }

    static JourneyScreenView Screen(JourneyScreenId id)
    {
        var r=Rect(id.ToString(),null,Vector2.zero,new Vector2(1280,720));
        var view=r.gameObject.AddComponent<JourneyScreenView>();view.screen=id;
        view.canvas=r.gameObject.AddComponent<Canvas>();view.canvas.renderMode=RenderMode.ScreenSpaceOverlay;view.canvas.sortingOrder=2100;
        var scaler=r.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        r.gameObject.AddComponent<GraphicRaycaster>();r.gameObject.AddComponent<Image>().color=new Color32(30,33,41,245);
        view.safeArea=Stretch("SafeArea",r);view.safeArea.gameObject.AddComponent<JourneySafeArea>();
        return view;
    }

    static void Naming(JourneyScreenView screen)
    {
        var view=screen.gameObject.AddComponent<JourneyNamingView>();
        var content=Rect("NamingContent",screen.safeArea,Vector2.zero,new Vector2(720,430));screen.content=content;
        var border=Picture("PanelWhiteOutline",content,Vector2.zero,new Vector2(720,430),"LetterPaper");border.type=Image.Type.Sliced;
        // Independent solid layers keep the input panel fully editable and matte.
        var panel=Rect("PanelBackground",content,Vector2.zero,new Vector2(700,410));panel.gameObject.AddComponent<Image>().color=Paper;
        var header=Rect("TitleBar",content,new Vector2(0,172),new Vector2(700,66));header.gameObject.AddComponent<Image>().color=Gold;
        screen.title=Text("Title",header,Vector2.zero,new Vector2(650,56),32,"为这一生，取一个名字",Bold);screen.title.color=Color.white;
        Text("Description",content,new Vector2(0,98),new Vector2(620,50),23,"每一个故事，都从一个名字开始。");
        var input=Rect("NameInput",content,new Vector2(0,20),new Vector2(530,74));
        input.gameObject.AddComponent<Image>().color=Color.white;
        var outline=input.gameObject.AddComponent<Outline>();outline.effectColor=Gold;outline.effectDistance=new Vector2(2,-2);
        var viewport=Rect("TextViewport",input,Vector2.zero,new Vector2(490,60));viewport.gameObject.AddComponent<RectMask2D>();
        var value=Text("Text",viewport,Vector2.zero,new Vector2(490,60),30,"");value.richText=false;
        var placeholder=Text("Placeholder",viewport,Vector2.zero,new Vector2(490,60),25,"请输入名字");placeholder.color=new Color32(165,142,115,255);
        view.nameInput=input.gameObject.AddComponent<TMP_InputField>();view.nameInput.textViewport=viewport;view.nameInput.textComponent=value;view.nameInput.placeholder=placeholder;
        view.nameInput.lineType=TMP_InputField.LineType.SingleLine;view.nameInput.contentType=TMP_InputField.ContentType.Standard;
        view.nameInput.characterLimit=0;view.nameInput.richText=false;view.nameInput.customCaretColor=true;view.nameInput.caretColor=Gold;
        view.characterCount=Text("CharacterCount",content,new Vector2(235,-40),new Vector2(80,34),20,"0 / 6");
        view.validation=Text("ValidationText",content,new Vector2(0,-82),new Vector2(620,40),21,"请输入你的名字（最多六个字）");
        view.confirmButton=Button("ConfirmNameButton",content,new Vector2(0,-153),new Vector2(260,60),"确定名字");
        view.confirmButton.interactable=false;screen.body=view.validation;
        ApplyNamingStyle(screen);
        ConfigureNamingEntrance(screen, new Color32(255,253,246,255), AnimationCurve.EaseInOut(0,1,1.2f,0), 1.2f);
    }

    // Explicit migration or first creation only. Existing input layout is preserved.
    public static void ConfigureNamingEntrance(JourneyScreenView screen,Color paper,AnimationCurve opacity,float seconds)
    {
        paper.a=1;screen.GetComponent<Image>().color=paper;
        var view=screen.GetComponent<JourneyNamingView>();
        var veil=screen.transform.Find("EntranceVeil") as RectTransform;
        if(veil==null)veil=Stretch("EntranceVeil",screen.transform);
        var image=veil.GetComponent<Image>();if(image==null)image=veil.gameObject.AddComponent<Image>();image.color=paper;image.raycastTarget=true;
        var group=veil.GetComponent<CanvasGroup>();if(group==null)group=veil.gameObject.AddComponent<CanvasGroup>();view.entranceVeil=group;
        view.entranceVeil.alpha=0;view.entranceVeil.blocksRaycasts=false;
        view.entranceOpacity=opacity;view.entranceSeconds=seconds;
        veil.SetAsLastSibling();
    }

    // Initial creation or an explicit offline migration only; never called by a runtime view.
    public static void ApplyNamingStyle(JourneyScreenView screen)
    {
        var content=screen.content;content.sizeDelta=new Vector2(820,476);
        var oldBorder=content.Find("PanelWhiteOutline");
        if(oldBorder!=null)UnityEngine.Object.DestroyImmediate(oldBorder.gameObject);
        NamingImage(content.Find("PanelBackground"),new Vector2(0,-12),new Vector2(820,452),"SettingsMatte/Panel",4);
        var header=content.Find("TitleBar");
        NamingImage(header,new Vector2(-240,210),new Vector2(268,58),"PauseReference/MatteTitle",2);
        NamingText(screen.title,Vector2.zero,new Vector2(220,58),28,"取个名字",true,new Color32(255,249,222,255));
        NamingText(content.Find("Description").GetComponent<TextMeshProUGUI>(),new Vector2(0,126),new Vector2(660,42),26,
            "每一个故事，都从一个名字开始。",false,Ink);
        var view=screen.GetComponent<JourneyNamingView>();
        NamingImage(view.nameInput.transform,new Vector2(0,38),new Vector2(600,76),"SettingsMatte/LanguageTrack",4);
        var inputOutline=view.nameInput.GetComponent<Outline>();if(inputOutline!=null)UnityEngine.Object.DestroyImmediate(inputOutline);
        view.nameInput.targetGraphic=view.nameInput.GetComponent<Image>();
        var inputColors=view.nameInput.colors;inputColors.normalColor=Color.white;inputColors.highlightedColor=Color.white;
        inputColors.selectedColor=Color.white;inputColors.pressedColor=new Color(1,.98f,.92f);view.nameInput.colors=inputColors;
        NamingRect(view.nameInput.textViewport,Vector2.zero,new Vector2(548,60));
        NamingText(view.nameInput.textComponent,Vector2.zero,new Vector2(548,60),30,"",false,Ink);
        NamingText((TextMeshProUGUI)view.nameInput.placeholder,Vector2.zero,new Vector2(548,60),25,"请输入名字",false,new Color32(156,129,97,255));
        NamingText(view.characterCount,new Vector2(268,-20),new Vector2(64,30),18,"0 / 6",false,new Color32(143,119,88,255));
        view.characterCount.alignment=TextAlignmentOptions.MidlineRight;
        NamingText(view.validation,new Vector2(0,-70),new Vector2(660,38),22,"请输入你的名字（最多六个字）",false,new Color32(143,119,88,255));
        NamingImage(view.confirmButton.transform,new Vector2(0,-151),new Vector2(220,62),"PauseReference/MatteButton",2);
        var buttonOutline=view.confirmButton.GetComponent<Outline>();if(buttonOutline!=null)UnityEngine.Object.DestroyImmediate(buttonOutline);
        NamingText(view.confirmButton.transform.Find("Caption").GetComponent<TextMeshProUGUI>(),Vector2.zero,new Vector2(200,56),25,"确定名字",true,Ink);
        var colors=view.confirmButton.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,1,.95f);
        colors.selectedColor=Color.white;colors.pressedColor=new Color(.87f,.79f,.66f);
        colors.disabledColor=new Color(.85f,.81f,.74f,.7f);colors.fadeDuration=.1f;view.confirmButton.colors=colors;
        var badge=content.Find("NameBadge");
        if(badge==null)badge=Rect("NameBadge",content,Vector2.zero,new Vector2(92,92));
        NamingImage(badge,new Vector2(-382,210),new Vector2(92,92),"SettingsMatte/Badge",4).type=Image.Type.Simple;
        var symbol=badge.Find("NameSymbol");
        if(symbol==null)symbol=Text("NameSymbol",badge,Vector2.zero,new Vector2(70,70),38,"名",Bold).transform;
        NamingText(symbol.GetComponent<TextMeshProUGUI>(),Vector2.zero,new Vector2(70,70),38,"名",true,Ink);
        badge.SetAsLastSibling();
    }
    static void NamingRect(RectTransform rect,Vector2 position,Vector2 size)
    {
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.localScale=Vector3.one;
        rect.anchoredPosition=position;rect.sizeDelta=size;
    }
    static Image NamingImage(Transform target,Vector2 position,Vector2 size,string sprite,float multiplier)
    {
        NamingRect((RectTransform)target,position,size);var image=target.GetComponent<Image>()??target.gameObject.AddComponent<Image>();
        image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/"+sprite+".png");
        if(image.sprite==null)throw new InvalidOperationException("Missing naming artwork: "+sprite);
        image.color=Color.white;image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=multiplier;
        image.raycastTarget=target.GetComponent<Selectable>()!=null;return image;
    }
    static void NamingText(TMP_Text text,Vector2 position,Vector2 size,float fontSize,string value,bool bold,Color color)
    {
        NamingRect(text.rectTransform,position,size);text.font=bold?Bold:Font;text.fontStyle=FontStyles.Normal;
        text.text=value;text.fontSize=fontSize;text.enableAutoSizing=false;text.color=color;text.alignment=TextAlignmentOptions.Midline;
        text.enableWordWrapping=false;text.extraPadding=true;text.raycastTarget=false;
    }

    static void Letter(JourneyScreenView screen)
    {
        var view=screen.gameObject.AddComponent<JourneyWelcomeLetterView>();
        var content=Rect("LetterContent",screen.safeArea,Vector2.zero,new Vector2(1120,690));screen.content=content;
        var rig=Rect("EnvelopeMotion",content,new Vector2(0,-80),new Vector2(580,350));
        rig.gameObject.AddComponent<CanvasGroup>();
        Picture("EnvelopeBack",rig,Vector2.zero,new Vector2(580,350),"EnvelopeBack");
        // Overlap the Sprite's transparent bottom padding with the back plate to seal the hinge.
        var flap=Rect("FlapHinge",rig,new Vector2(0,157),new Vector2(580,235));flap.pivot=new Vector2(.5f,0);
        Picture("Flap",flap,Vector2.zero,new Vector2(580,235),"EnvelopeFlap");
        var letter=Rect("LetterMotion",rig,Vector2.zero,new Vector2(550,350));
        Picture("Paper",letter,Vector2.zero,new Vector2(550,350),"LetterPaper");
        view.recipient=Text("Recipient",letter,new Vector2(0,124),new Vector2(450,40),22,"TO：你的名字",Bold);view.recipient.alignment=TextAlignmentOptions.Left;
        view.message=Text("WelcomeMessage",letter,new Vector2(0,3),new Vector2(450,210),22,"欢迎“你的名字”降世……\n\n从今天起，这世间多了一个独一无二的你。\n愿你勇敢奔跑，也能安心停下。\n愿每一次相遇，都成为值得珍藏的回忆。\n\n你的故事，就从这一刻开始。");
        view.message.enableAutoSizing=true;view.message.fontSizeMin=17;view.message.fontSizeMax=22;view.message.richText=false;
        view.signature=Text("Signature",letter,new Vector2(0,-125),new Vector2(450,35),20,"——from.浮生六阶");view.signature.alignment=TextAlignmentOptions.Right;view.signature.richText=false;
        var front=Picture("EnvelopeFront",rig,Vector2.zero,new Vector2(580,350),"EnvelopeFront");front.gameObject.AddComponent<CanvasGroup>();
        var seal=Picture("GiftSeal",rig,new Vector2(0,-172),new Vector2(92,92),"GiftSeal");
        Text("LetterHeading",content,new Vector2(0,290),new Vector2(600,46),26,"",Bold).color=Paper;
        // Title is below the animated extraction area; hide it during movement.
        Find(content,"LetterHeading").gameObject.AddComponent<CanvasGroup>();
        view.continueButton=Button("ContinueJourneyButton",content,new Vector2(0,-310),new Vector2(250,58),"开启这一生");
        view.continueGroup=view.continueButton.gameObject.AddComponent<CanvasGroup>();
        view.continueGroup.alpha=0;view.continueGroup.blocksRaycasts=false;
        screen.title=view.recipient;screen.body=view.message;
        var clip=OpeningClip();view.openingClip=clip;
        string controllerPath=Art+"EnvelopeOpening.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null) {
            controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var state=controller.layers[0].stateMachine.AddState("EnvelopeOpening");state.motion=clip;controller.layers[0].stateMachine.defaultState=state;
        }
        view.animator=screen.gameObject.AddComponent<Animator>();view.animator.runtimeAnimatorController=controller;view.animator.updateMode=AnimatorUpdateMode.UnscaledTime;
        view.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        ConfigureGiftSeal(view);
        ConfigureLetterArrival(view);
        ConfigureSealedPaper(view);
    }

    [MenuItem("浮生六阶/取名与欢迎信/修复封口时信纸露边")]
    public static void RepairSealedPaper()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(LetterPath);
        try {
            ConfigureSealedPaper(root.GetComponent<JourneyWelcomeLetterView>());
            PrefabUtility.SaveAsPrefabAsset(root,LetterPath);
        } finally {PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    static void ConfigureSealedPaper(JourneyWelcomeLetterView view)
    {
        var letter=Find(view.transform,"LetterMotion");
        var group=letter.GetComponent<CanvasGroup>();if(group==null)group=letter.gameObject.AddComponent<CanvasGroup>();
        const string path="SafeArea/LetterContent/EnvelopeMotion/LetterMotion";
        var binding=EditorCurveBinding.FloatCurve(path,typeof(CanvasGroup),"m_Alpha");
        if(AnimationUtility.GetEditorCurve(view.openingClip,binding)==null) {
            Curve(view.openingClip,path,typeof(CanvasGroup),"m_Alpha",0,0,.34f,0,.4f,1,view.openingClip.length,1);
            EditorUtility.SetDirty(view.openingClip);
        }
        group.alpha=AnimationUtility.GetEditorCurve(view.openingClip,binding).Evaluate(view.closedPoseTime);
        group.interactable=false;group.blocksRaycasts=false;
    }

    [MenuItem("浮生六阶/取名与欢迎信/添加信封甩入与待拆晃动")]
    public static void EnableLetterArrival()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(LetterPath);
        try {
            var view=root.GetComponent<JourneyWelcomeLetterView>();
            if(view.presentationRoot!=null && view.arrivalClip!=null && view.sealedIdleClip!=null && view.openedPoseClip!=null)return;
            ConfigureLetterArrival(view);
            PrefabUtility.SaveAsPrefabAsset(root,LetterPath);
        } finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    // Separate curves target LetterContent only. Existing EnvelopeOpening paths and keys stay intact.
    static void ConfigureLetterArrival(JourneyWelcomeLetterView view)
    {
        var content=(RectTransform)Find(view.transform,"LetterContent");
        var hint=content.Find("OpenHint");
        if(hint==null) {
            var rig=(RectTransform)Find(content,"EnvelopeMotion");
            var text=Text("OpenHint",content,new Vector2(rig.anchoredPosition.x,rig.anchoredPosition.y+rig.rect.height*.5f+66),new Vector2(600,64),30,"拆开看看吧~");
            text.color=Paper;hint=text.transform;
        }
        var hintGroup=hint.GetComponent<CanvasGroup>();if(hintGroup==null)hintGroup=hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha=0;hintGroup.interactable=false;hintGroup.blocksRaycasts=false;
        var position=content.anchoredPosition;float angle=content.localEulerAngles.z;
        view.presentationRoot=content;
        view.arrivalClip=PresentationClip("EnvelopeArrival",false,clip=> {
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.x",0,position.x-1100,.45f,position.x-220,.78f,position.x+26,.96f,position.x-7,1.1f,position.x);
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.y",0,position.y-680,.45f,position.y-55,.78f,position.y+18,.96f,position.y-5,1.1f,position.y);
            Curve(clip,"",typeof(RectTransform),"localEulerAnglesRaw.z",0,angle-32,.45f,angle+12,.78f,angle-5,.96f,angle+1.5f,1.1f,angle);
            Curve(clip,"OpenHint",typeof(CanvasGroup),"m_Alpha",0,0,.85f,0,1.1f,1);
        });
        view.sealedIdleClip=PresentationClip("EnvelopeSealedIdle",true,clip=> {
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.x",0,position.x,2.4f,position.x);
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.y",0,position.y,.6f,position.y+2.5f,1.2f,position.y,1.8f,position.y-2.5f,2.4f,position.y);
            Curve(clip,"",typeof(RectTransform),"localEulerAnglesRaw.z",0,angle,.6f,angle+1.35f,1.2f,angle,1.8f,angle-1.35f,2.4f,angle);
            Curve(clip,"OpenHint",typeof(CanvasGroup),"m_Alpha",0,1,2.4f,1);
        });
        view.openedPoseClip=PresentationClip("EnvelopeOpenedPose",false,clip=> {
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.x",0,position.x,.1f,position.x);
            Curve(clip,"",typeof(RectTransform),"m_AnchoredPosition.y",0,position.y,.1f,position.y);
            Curve(clip,"",typeof(RectTransform),"localEulerAnglesRaw.z",0,angle,.1f,angle);
            Curve(clip,"OpenHint",typeof(CanvasGroup),"m_Alpha",0,0,.1f,0);
        });
    }

    static AnimationClip PresentationClip(string name,bool loop,Action<AnimationClip> author)
    {
        string path=Art+name+".anim";
        var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(existing!=null)return existing;
        var clip=new AnimationClip{name=name,frameRate=60};author(clip);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,path);return clip;
    }

    [MenuItem("浮生六阶/取名与欢迎信/启用点击封印拆信")]
    public static void EnableGiftSealOpening()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("请先退出播放模式。");
        var root=PrefabUtility.LoadPrefabContents(LetterPath);
        try
        {
            var view=root.GetComponent<JourneyWelcomeLetterView>();
            if(view.giftSealButton!=null)return;
            ConfigureGiftSeal(view);
            view.openingClip.SampleAnimation(root,view.closedPoseTime);
            PrefabUtility.SaveAsPrefabAsset(root,LetterPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
    }

    static void ConfigureGiftSeal(JourneyWelcomeLetterView view)
    {
        var image=Find(view.transform,"GiftSeal").GetComponent<Image>();
        image.raycastTarget=true;
        var button=image.GetComponent<Button>();if(button==null)button=image.gameObject.AddComponent<Button>();
        button.targetGraphic=image;button.transition=Selectable.Transition.None;
        button.navigation=new Navigation{mode=Navigation.Mode.None};
        view.giftSealButton=button;
    }

    static AnimationClip OpeningClip()
    {
        string path=Art+"EnvelopeOpening.anim";var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(existing!=null)return existing;
        var clip=new AnimationClip{name="EnvelopeOpening",frameRate=60};
        const string rig="SafeArea/LetterContent/EnvelopeMotion";
        Curve(clip,rig,typeof(CanvasGroup),"m_Alpha",0,0,.10f,1,1.3f,1);
        foreach(string axis in new[]{"x","y"})Curve(clip,rig,typeof(RectTransform),"m_LocalScale."+axis,0,.88f,.12f,1.03f,.2f,1,1.3f,1);
        Curve(clip,rig+"/FlapHinge",typeof(RectTransform),"m_LocalScale.y",0,-1,.12f,-1,.2f,.04f,.3f,1,1.3f,1);
        Curve(clip,rig+"/LetterMotion",typeof(RectTransform),"m_AnchoredPosition.y",0,0,.34f,0,.54f,247,.64f,260,.76f,155,.9f,0,.98f,8,1.07f,0,1.3f,0);
        Curve(clip,rig,typeof(RectTransform),"localEulerAnglesRaw.z",0,0,.64f,0,.76f,-6,.88f,3,.99f,-1,1.10f,0,1.3f,0);
        Curve(clip,rig+"/LetterMotion",typeof(RectTransform),"localEulerAnglesRaw.z",0,0,.64f,0,.76f,-2,.88f,1.5f,1,0,1.3f,0);
        Curve(clip,rig+"/EnvelopeFront",typeof(CanvasGroup),"m_Alpha",0,1,.68f,1,.84f,0,1.3f,0);
        foreach(string axis in new[]{"x","y"})Curve(clip,rig+"/GiftSeal",typeof(RectTransform),"m_LocalScale."+axis,0,1,.12f,1,.3f,0,.94f,0,1.08f,1.18f,1.22f,1,1.3f,1);
        Curve(clip,"SafeArea/LetterContent/LetterHeading",typeof(CanvasGroup),"m_Alpha",0,0,1.08f,0,1.3f,1);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,path);return clip;
    }
    static void Curve(AnimationClip clip,string path,Type type,string property,params float[] pairs)
    {
        var keys=new Keyframe[pairs.Length/2];for(int i=0;i<keys.Length;i++)keys[i]=new Keyframe(pairs[i*2],pairs[i*2+1]);
        var curve=new AnimationCurve(keys);for(int i=0;i<keys.Length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);}
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,type,property),curve);
    }

    static Transform Find(Transform parent,string name)=>parent.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();if(parent!=null)r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
    }
    static RectTransform Stretch(string name,Transform parent)
    {
        var r=Rect(name,parent,Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
    }
    static Image Picture(string name,Transform parent,Vector2 pos,Vector2 size,string asset)
    {
        var image=Rect(name,parent,pos,size).gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+asset+".png");
        if(image.sprite==null)throw new Exception("Missing envelope layer: "+asset);image.raycastTarget=false;return image;
    }
    static TextMeshProUGUI Text(string name,Transform parent,Vector2 pos,Vector2 size,float fontSize,string value,TMP_FontAsset font=null)
    {
        var text=Rect(name,parent,pos,size).gameObject.AddComponent<TextMeshProUGUI>();text.font=font??Font;text.text=value;text.fontSize=fontSize;text.color=Ink;text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.richText=false;return text;
    }
    static Button Button(string name,Transform parent,Vector2 pos,Vector2 size,string value)
    {
        var r=Rect(name,parent,pos,size);r.gameObject.AddComponent<Image>().color=Gold;
        var outline=r.gameObject.AddComponent<Outline>();outline.effectColor=Color.white;outline.effectDistance=new Vector2(2,-2);
        var button=r.gameObject.AddComponent<Button>();var label=Text("Caption",r,Vector2.zero,size,25,value,Bold);label.color=Color.white;return button;
    }
}

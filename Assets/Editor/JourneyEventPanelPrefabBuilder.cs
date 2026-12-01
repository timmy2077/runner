using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Initial asset creation only. Existing authored prefabs are never regenerated.
public static class JourneyEventPanelPrefabBuilder
{
    public const string Path = "Assets/Prefabs/UI/EventChoicePanel.prefab";
    static Font regular, bold;
    static readonly Color Ink = new Color(.34f,.28f,.20f);

    [MenuItem("浮生六阶/UI/打开三选一界面预制体")]
    public static void Open()
    {
        var asset = EnsurePrefab(); Selection.activeObject = asset; AssetDatabase.OpenAsset(asset);
    }

    public static void BuildBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch method only.");
        EnsurePrefab(); Debug.Log("EVENT UI PREFAB BUILT"); EditorApplication.Exit(0);
    }

    static GameObject EnsurePrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        if (existing != null) { BindSettings(existing); return existing; }
        regular = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
        bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-BOLD.TTF");
        if (regular == null || bold == null) throw new InvalidOperationException("Project Chinese fonts missing.");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        var root = Box("EventChoicePanel", null);
        try
        {
            var view = root.gameObject.AddComponent<JourneyEventPanelView>();
            view.canvas = root.gameObject.AddComponent<Canvas>(); view.canvas.renderMode = RenderMode.ScreenSpaceOverlay; view.canvas.sortingOrder = 2100;
            var scale = root.gameObject.AddComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280,720); scale.matchWidthOrHeight = 1;
            root.gameObject.AddComponent<GraphicRaycaster>();
            view.backdrop = root.gameObject.AddComponent<Image>(); view.backdrop.color = new Color(.035f,.045f,.08f,.86f);
            var dots = Stretch("BackgroundHalftone", root).gameObject.AddComponent<Image>(); dots.sprite = Art("Halftone"); dots.type = Image.Type.Tiled; dots.raycastTarget = false;
            view.safeArea = Stretch("SafeArea", root, 24); view.safeArea.gameObject.AddComponent<JourneySafeArea>();
            var fit = view.safeArea.gameObject.AddComponent<VerticalLayoutGroup>();
            fit.childAlignment = TextAnchor.MiddleCenter; fit.childControlWidth = fit.childControlHeight = true;
            fit.childForceExpandWidth = fit.childForceExpandHeight = false;
            view.content = Box("Content", view.safeArea);
            var bounds = view.content.gameObject.AddComponent<LayoutElement>(); bounds.preferredWidth = 1160; bounds.preferredHeight = 656;
            view.content.sizeDelta = new Vector2(1160,656);
            view.choicePage = Stretch("ChoicePage", view.content).gameObject;
            BuildChoices(view);
            view.resultPage = Stretch("ResultPage", view.content).gameObject;
            BuildResult(view); view.resultPage.SetActive(false);
            if (!view.HasBindings) throw new InvalidOperationException("Incomplete prefab bindings.");
            var saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Path);
            BindSettings(saved); AssetDatabase.SaveAssets(); return saved;
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    static void BindSettings(GameObject prefab)
    {
        var settings = AssetDatabase.LoadAssetAtPath<LifeEventSettings>("Assets/Resources/LifeEventSettings.asset");
        if (settings == null) throw new InvalidOperationException("LifeEventSettings missing.");
        if (settings.panelPrefab == null)
        {
            settings.panelPrefab = prefab.GetComponent<JourneyEventPanelView>(); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        }
    }

    static void BuildChoices(JourneyEventPanelView view)
    {
        var page = (RectTransform)view.choicePage.transform;
        var heading = TopCenter("MainHeading", page, 0, 190, 60);
        var title = Words("HeadingText", heading, "请选择", 40, new Color(.82f,.94f,.96f), true);
        Stroke(title.gameObject, new Color(.04f,.09f,.12f,.95f), 2);
        var left = Positioned("LeftFlourish", heading, -205, 8, 182, 40); ArtImage(left, Art("HeadingFlourish"));
        var right = Positioned("RightFlourish", heading, 387, 8, 182, 40); ArtImage(right, Art("HeadingFlourish")); right.localScale = new Vector3(-1,1,1);
        view.eventTitle = Words("EventTitle", TopStretch("EventTitleArea", page, 56, 32), "童年期 · 给自己一份支持", 24, new Color(.87f,.88f,.83f));
        view.prompt = Words("PromptText", TopStretch("PromptArea", page, 91, 30), "每个人都可以有自己的节奏。选择一份陪你走过这段时期的帮助。", 20, new Color(.70f,.75f,.76f));
        var cards = Stretch("Cards", page); cards.offsetMin = new Vector2(0,122); cards.offsetMax = new Vector2(0,-132);
        var row = cards.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 22;
        row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = true;
        string[] titles = { "一次守护", "多一点观察", "从容起步" };
        string[] answers = { "允许别人帮助我", "先看清前面的路", "留一点喘息的时间" };
        string[] effects = { "本期抵挡一次障碍接触，随后短暂保护。", "本期 Boss 危险预告延长<color=#287B2B>0.5</color>秒。", "本期每次抉择后继续前行，保护<color=#287B2B>3</color>秒。" };
        string[] art = { "Guard", "Observe", "Recovery" };
        for (int i = 0; i < 3; i++)
        {
            var card = new JourneyEventPanelView.Choice(); view.choices[i] = card;
            var rect = Box("Card" + (i+1).ToString("00"), cards); rect.sizeDelta = new Vector2(372,402);
            var weight = rect.gameObject.AddComponent<LayoutElement>(); weight.flexibleWidth = 1;
            var frame = rect.gameObject.AddComponent<Image>(); frame.sprite = Art("CardFrame"); frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 1.45f;
            card.button = rect.gameObject.AddComponent<Button>(); card.button.targetGraphic = frame;
            card.button.transition = Selectable.Transition.None; card.button.navigation = new Navigation { mode = Navigation.Mode.None };
            card.selectedOutline = Stroke(rect.gameObject, new Color(.48f,.94f,.84f,.9f),3); card.selectedOutline.enabled = false;
            var header = TopStretch("CardHeader", rect, 18, 53, 27);
            card.title = Words("CardTitle", header, titles[i],29,Color.white,true);
            card.title.enableAutoSizing = true; card.title.fontSizeMin = 21; card.title.fontSizeMax = 29;
            Stroke(card.title.gameObject,new Color(.04f,.12f,.17f),1.5f);
            var illustration = TopStretch("Artwork", rect,86,120,30);
            illustration.pivot = new Vector2(.5f,.5f); illustration.anchoredPosition = new Vector2(0,-146);
            card.artwork = ArtImage(illustration,Art(art[i])); card.defaultArtwork = card.artwork.sprite;
            card.answer = Words("AnswerText",TopStretch("AnswerArea",rect,210,45,25), answers[i],25,Ink,true);
            card.answer.enableAutoSizing = true; card.answer.fontSizeMin = 19; card.answer.fontSizeMax = 25;
            var effect = Stretch("EffectScroll",rect); effect.offsetMin = new Vector2(24,28); effect.offsetMax = new Vector2(-24,-264);
            card.scroll = Scroll(effect,effects[i],24,Ink,true,out card.effect); card.effect.richText = true;
            var mark = Box("SelectedMark",rect); mark.anchorMin = mark.anchorMax = mark.pivot = new Vector2(1,0);
            mark.anchoredPosition = new Vector2(-17,18); mark.sizeDelta = new Vector2(34,34);
            var badge = mark.gameObject.AddComponent<Image>(); badge.sprite = Art("ConfirmButton"); badge.type = Image.Type.Sliced;
            Words("CheckmarkText",mark,"✓",23,new Color(.03f,.29f,.25f),true);
            card.selectedMark = mark.gameObject; card.selectedMark.SetActive(false);
        }
        view.selection = Words("SelectionText",BottomStretch("SelectionArea",page,88,28),"请选择一张卡，再确认。",19,new Color(.88f,.91f,.86f));
        var footer = BottomStretch("Footer",page,9,68);
        var confirm = BottomCenter("ConfirmButton",footer,0,300,68);
        view.confirm = MakeButton(confirm,"确认选择",true,out Text caption);
        caption.rectTransform.offsetMin = new Vector2(47,6);
        ArtImage(Positioned("CrownIcon",confirm,45,13,42,42),Art("Crown"));
        var colors = view.confirm.colors; colors.disabledColor = new Color(.62f,.70f,.69f,1); view.confirm.colors = colors;
        var leave = Box("LeaveButton",footer); leave.anchorMin = leave.anchorMax = leave.pivot = new Vector2(1,.5f);
        leave.anchoredPosition = Vector2.zero; leave.sizeDelta = new Vector2(248,40);
        view.leave = MakeButton(leave,"结束此生，返回主界面",false,out view.leaveCaption);
        var hint = Box("KeyboardHint",footer); hint.anchorMin = hint.anchorMax = hint.pivot = new Vector2(0,.5f);
        hint.sizeDelta = new Vector2(245,40);
        view.keyboardHint = Words("HintText",hint,"1 / 2 / 3 选择 · Enter 确认",17,new Color(.61f,.68f,.70f)); view.keyboardHint.alignment = TextAlignmentOptions.MidlineLeft;
    }

    static void BuildResult(JourneyEventPanelView view)
    {
        var page = (RectTransform)view.resultPage.transform;
        view.resultTitle = Words("ResultTitle",TopStretch("TitleArea",page,6,48),"童年期 · 给自己一份支持",30,new Color(.87f,.91f,.87f),true);
        view.resultPrompt = Words("PromptText",TopStretch("PromptArea",page,64,60),"每次选择都会留下经历。",23,new Color(.78f,.83f,.81f));
        var body = Stretch("ResultContent",page); body.offsetMin = new Vector2(20,100); body.offsetMax = new Vector2(-20,-140);
        var row = body.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 24; row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = true;
        var art = Box("ResultArtwork",body); var fixedWidth = art.gameObject.AddComponent<LayoutElement>(); fixedWidth.preferredWidth = 270;
        view.resultArtwork = ArtImage(art,Art("Guard"));
        var scroll = Box("ResultScroll",body); var flexible = scroll.gameObject.AddComponent<LayoutElement>(); flexible.flexibleWidth = 1;
        view.resultScroll = Scroll(scroll,"你选择了：允许别人帮助我\n\n这一次，你选择了接受帮助。\n\n经历：一次守护\n本期抵挡一次障碍接触，随后短暂保护。",25,new Color(.96f,.94f,.88f),false,out view.resultText);
        view.continueButton = MakeButton(BottomCenter("ContinueButton",page,10,300,68),"继续前行 · Enter",true,out view.continueCaption);
        var leave = Box("LeaveButton",page); leave.anchorMin = leave.anchorMax = leave.pivot = new Vector2(1,0);
        leave.anchoredPosition = new Vector2(0,24); leave.sizeDelta = new Vector2(248,40);
        view.resultLeave = MakeButton(leave,"结束此生，返回主界面",false,out view.resultLeaveCaption);
    }

    static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/EventChoice/"+name+".png");
    static RectTransform Box(string name,Transform parent)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); if (parent != null) rect.SetParent(parent,false); return rect;
    }
    static RectTransform Stretch(string name,Transform parent,float margin=0)
    {
        var r=Box(name,parent); r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=Vector2.one*margin; r.offsetMax=-Vector2.one*margin; return r;
    }
    static RectTransform Positioned(string name,Transform parent,float x,float top,float width,float height)
    {
        var r=Box(name,parent); r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,-top); r.sizeDelta=new Vector2(width,height); return r;
    }
    static RectTransform TopStretch(string name,Transform parent,float top,float height,float inset=0)
    {
        var r=Box(name,parent); r.anchorMin=new Vector2(0,1); r.anchorMax=Vector2.one; r.pivot=new Vector2(.5f,1);
        r.anchoredPosition=new Vector2(0,-top); r.sizeDelta=new Vector2(-2*inset,height); return r;
    }
    static RectTransform BottomStretch(string name,Transform parent,float bottom,float height)
    {
        var r=Box(name,parent); r.anchorMin=Vector2.zero; r.anchorMax=new Vector2(1,0); r.pivot=new Vector2(.5f,0);
        r.anchoredPosition=new Vector2(0,bottom); r.sizeDelta=new Vector2(0,height); return r;
    }
    static RectTransform TopCenter(string name,Transform parent,float top,float width,float height)
    {
        var r=Box(name,parent); r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,1); r.anchoredPosition=new Vector2(0,-top); r.sizeDelta=new Vector2(width,height); return r;
    }
    static RectTransform BottomCenter(string name,Transform parent,float bottom,float width,float height)
    {
        var r=Box(name,parent); r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,0); r.anchoredPosition=new Vector2(0,bottom); r.sizeDelta=new Vector2(width,height); return r;
    }
    static Text Words(string name,Transform parent,string text,int size,Color color,bool strong=false)
    {
        var words=Stretch(name,parent).gameObject.AddComponent<Text>(); words.font = JourneyUIFont.Resolve(strong?bold:regular); words.text=text; words.fontSize=size; words.color=color;
        words.alignment=TextAlignmentOptions.Midline; words.raycastTarget=false; words.richText=false;
        words.enableWordWrapping=true; words.overflowMode=TextOverflowModes.Truncate; return words;
    }
    static Image ArtImage(RectTransform rect,Sprite sprite)
    {
        var image=rect.gameObject.AddComponent<Image>(); image.sprite=sprite; image.preserveAspect=true; image.raycastTarget=false; return image;
    }
    static Outline Stroke(GameObject target,Color color,float size)
    {
        var o=target.AddComponent<Outline>(); o.effectColor=color; o.effectDistance=new Vector2(size,-size); return o;
    }
    static Button MakeButton(RectTransform rect,string text,bool primary,out Text caption)
    {
        var image=rect.gameObject.AddComponent<Image>(); image.sprite=primary?Art("ConfirmButton"):null; image.type=Image.Type.Sliced; image.color=primary?Color.white:Color.clear;
        var b=rect.gameObject.AddComponent<Button>(); b.targetGraphic=image; b.navigation=new Navigation {mode=Navigation.Mode.None};
        caption=Words("ButtonText",rect,text,primary?30:18,primary?new Color(.025f,.25f,.23f):new Color(.88f,.91f,.86f),primary);
        caption.rectTransform.offsetMin=Vector2.one*6; caption.rectTransform.offsetMax=-Vector2.one*6; return b;
    }
    static ScrollRect Scroll(RectTransform rect,string text,int size,Color color,bool strong,out Text words)
    {
        var s=rect.gameObject.AddComponent<ScrollRect>(); s.horizontal=false; s.movementType=ScrollRect.MovementType.Clamped;
        var viewport=Stretch("Viewport",rect); viewport.gameObject.AddComponent<RectMask2D>(); viewport.gameObject.AddComponent<Image>().color=Color.clear;
        var body=Box("DescriptionText",viewport); body.anchorMin=new Vector2(0,1); body.anchorMax=Vector2.one; body.pivot=new Vector2(.5f,1); body.sizeDelta=Vector2.zero;
        words=body.gameObject.AddComponent<Text>(); words.font = JourneyUIFont.Resolve(strong?bold:regular); words.text=text; words.fontSize=size; words.color=color; words.raycastTarget=false;
        words.enableWordWrapping=true; words.overflowMode=TextOverflowModes.Truncate; words.richText=false;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize; s.viewport=viewport; s.content=body; return s;
    }
}

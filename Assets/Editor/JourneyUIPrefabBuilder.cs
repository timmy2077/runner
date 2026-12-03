using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Explicit, first-use creation. Existing prefabs and their Inspector references are preserved.
public static class JourneyUIPrefabBuilder
{
    const string Folder = "Assets/Prefabs/UI/";
    const string CatalogPath = "Assets/Resources/JourneyUIPrefabs.asset";
    static Font font;
    static readonly Color Paper = new Color(.96f, .94f, .88f);
    static readonly Color Ink = new Color(.19f, .15f, .12f);

    [MenuItem("浮生六阶/UI/打开界面预制体文件夹")]
    public static void OpenFolder()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>("Assets/Prefabs/UI");
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    [MenuItem("浮生六阶/UI/创建缺失的界面预制体")]
    public static void CreateMissing()
    {
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fronts/MISANS-NORMAL.TTF");
        if (font == null) throw new InvalidOperationException("MiSans font is missing.");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        var catalog = AssetDatabase.LoadAssetAtPath<JourneyUIPrefabs>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<JourneyUIPrefabs>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }
        var screens = new List<JourneyScreenView>(catalog.screens ?? new JourneyScreenView[0]);
        foreach (JourneyScreenId id in Enum.GetValues(typeof(JourneyScreenId)))
        {
            var existing = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(Folder + id + ".prefab");
            if (existing == null && id == JourneyScreenId.FirstJourneyIntroduction)
            {
                JourneyFirstIntroductionTools.CreateMissingAndBind();
                existing = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(JourneyFirstIntroductionTools.PrefabPath);
            }
            else if (existing == null && (id == JourneyScreenId.NamingPanel || id == JourneyScreenId.WelcomeLetterPanel))
                existing = JourneyBirthSequenceTools.CreateMissing(id);
            else if (existing == null) existing = CreateScreen(id);
            if (!screens.Exists(item => item != null && item.screen == id)) screens.Add(existing);
        }
        catalog.screens = screens.ToArray();
        if (catalog.flashcardItem == null)
        {
            var item = AssetDatabase.LoadAssetAtPath<JourneyFlashcardItemView>(Folder + "FlashcardListItem.prefab");
            catalog.flashcardItem = item != null ? item : CreateListItem();
        }
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("UI PREFABS CREATED: " + screens.Count + " screens and one list item; existing assets preserved.");
    }

    public static void BuildBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch project.");
        CreateMissing();
        EditorApplication.Exit(0);
    }

    static JourneyScreenView CreateScreen(JourneyScreenId id)
    {
        var root = Box(id.ToString(), null);
        try
        {
            var view = root.gameObject.AddComponent<JourneyScreenView>();
            view.screen = id;
            view.canvas = root.gameObject.AddComponent<Canvas>();
            view.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            view.canvas.sortingOrder = id == JourneyScreenId.FlashcardCollection ? 2200 : 2000;
            var scale = root.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.matchWidthOrHeight = 1;
            root.gameObject.AddComponent<GraphicRaycaster>();
            if (id != JourneyScreenId.GameHUD)
                root.gameObject.AddComponent<Image>().color = id == JourneyScreenId.FlashcardCollection ? Paper : new Color(.035f, .04f, .05f, .88f);
            view.safeArea = Stretch("SafeArea", root, id == JourneyScreenId.FlashcardCollection ? 26 : 16);
            view.safeArea.gameObject.AddComponent<JourneySafeArea>();
            if (id == JourneyScreenId.GameHUD) { BuildHUD(view); JourneyLevelHUDTools.AuthorMissing(view); }
            else if (id == JourneyScreenId.FlashcardCollection) BuildCollection(view);
            else if (id == JourneyScreenId.StageIntroduction) BuildSimpleStageIntroduction(view);
            else BuildDialog(view);
            return Save(root, Folder + id + ".prefab").GetComponent<JourneyScreenView>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    // Initial creation or explicit offline authoring only. Runtime fills these two TMP fields.
    public static void BuildSimpleStageIntroduction(JourneyScreenView view)
    {
        var root = (RectTransform)view.transform;
        root.localScale = Vector3.one;
        var background = view.GetComponent<Image>();
        background.sprite = null; background.color = new Color32(255,249,230,255); background.raycastTarget = true;
        var scaler = view.GetComponent<CanvasScaler>();
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1280,720);
        view.content = view.safeArea;
        view.safeArea.anchorMin = Vector2.zero; view.safeArea.anchorMax = Vector2.one;
        view.safeArea.offsetMin = new Vector2(32,32); view.safeArea.offsetMax = new Vector2(-32,-32);
        if(view.title==null)view.title=Box("Title",view.safeArea).gameObject.AddComponent<Text>();
        if(view.body==null)view.body=Box("Description",view.safeArea).gameObject.AddComponent<Text>();
        var oldTitleParent = view.title.transform.parent;
        view.title.transform.SetParent(view.safeArea,false);
        view.title.name = "Title"; view.body.name = "Description";
        if(oldTitleParent!=view.safeArea && oldTitleParent.childCount==0)
            UnityEngine.Object.DestroyImmediate(oldTitleParent.gameObject);
        var contentFit=view.body.GetComponent<ContentSizeFitter>();
        if(contentFit!=null)UnityEngine.Object.DestroyImmediate(contentFit);
        StageText(view.title,new Vector2(0,168),new Vector2(1020,88),56,JourneyUIFont.Bold,new Color32(185,133,75,255));
        view.title.characterSpacing=5;
        StageText(view.body,new Vector2(0,-48),new Vector2(1020,320),26,JourneyUIFont.Regular,new Color32(92,65,41,255));
        view.body.lineSpacing=10;view.body.paragraphSpacing=8;
        view.title.text="幼年期";
        view.body.text="世界很大，你还很小。向着那束光，慢慢爬。\n遇到封住的路，可以停下，等一个间隙。";
        view.bodyScroll=null;view.actions=new JourneyScreenView.ActionBinding[0];
    }
    static void StageText(Text text,Vector2 position,Vector2 size,int fontSize,TMP_FontAsset fontAsset,Color color)
    {
        var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=position;rect.sizeDelta=size;rect.localScale=Vector3.one;
        text.font=fontAsset;text.fontSharedMaterial=fontAsset.material;text.fontStyle=FontStyles.Normal;
        text.fontSize=fontSize;text.enableAutoSizing=false;text.color=color;text.alignment=TextAlignmentOptions.Center;
        text.enableWordWrapping=true;text.overflowMode=TextOverflowModes.Overflow;
        text.richText=false;text.extraPadding=true;text.raycastTarget=false;
    }

    static void BuildDialog(JourneyScreenView view)
    {
        var fit = view.safeArea.gameObject.AddComponent<VerticalLayoutGroup>();
        fit.childAlignment = TextAnchor.MiddleCenter;
        fit.childControlWidth = fit.childControlHeight = true;
        fit.childForceExpandWidth = fit.childForceExpandHeight = false;
        view.content = Box("Content", view.safeArea);
        var bounds = Size(view.content, 650); bounds.preferredWidth = 820;
        bounds.flexibleWidth = bounds.flexibleHeight = 0;
        var column = Column(view.content, 12);
        column.padding = new RectOffset(28, 28, 20, 20);
        view.title = TextRow("Title", view.content, "标题", 34, 72, Paper);
        view.title.enableAutoSizing = true; view.title.fontSizeMin = 22; view.title.fontSizeMax = 34;
        view.bodyScroll = ScrollText("BodyScroll", view.content, 23, Paper, out var body);
        view.body = body;
        var flexible = Size(view.bodyScroll.transform, 0); flexible.minHeight = 70; flexible.flexibleHeight = 1;
        var actions = new List<JourneyScreenView.ActionBinding>();
        switch (view.screen)
        {
            case JourneyScreenId.MainMenu:
                SetCopy(view, "浮生六阶", "从幼年到暮年，走过只属于你的一生。\n每个选择都留下经历，每次重生都从幼年出发。");
                Add(actions, view.content, JourneyUIAction.StartJourney, "开始人生");
                Add(actions, view.content, JourneyUIAction.Collection, "闪卡图鉴");
                Add(actions, view.content, JourneyUIAction.Settings, "设置与操作");
                Add(actions, view.content, JourneyUIAction.Quit, "退出游戏"); break;
            case JourneyScreenId.SettingsPanel:
                SetCopy(view, "设置与操作", "角色自动前进；↑ / W 进入远道，↓ / S 回近道，Tab 换道。\n空格跳跃，Shift 冲刺，C 滑铲，Z 停下，Esc 暂停。\n可用能力随年龄变化。人生途中退出后，下次从幼年重新开始。\n所有数据只在本次运行中有效，退出后全部重置。");
                Volume(view); Add(actions, view.content, JourneyUIAction.Back, "返回"); break;
            case JourneyScreenId.StageIntroduction:
                SetCopy(view, "幼年期", "时期介绍与可用能力将在游戏中显示。\n准备好后，重新开始这一程。");
                Add(actions, view.content, JourneyUIAction.RestartStage, "重新开始这一程");
                Add(actions, view.content, JourneyUIAction.ReturnToMenu, "结束本次人生并返回"); break;
            case JourneyScreenId.PausePanel:
                SetCopy(view, "歇一会儿", "当前时期 · 回忆 0/18\n时期操作说明");
                Add(actions, view.content, JourneyUIAction.Resume, "继续走");
                Add(actions, view.content, JourneyUIAction.Memories, "回看记住的瞬间");
                Add(actions, view.content, JourneyUIAction.History, "回看人生抉择");
                Volume(view); Add(actions, view.content, JourneyUIAction.ReturnToMenu, "结束本次人生并返回"); break;
            case JourneyScreenId.ResumeCountdown:
                SetCopy(view, "慢慢来", "准备继续这一程。");
                view.countdown = TextRow("Countdown", view.content, "3", 60, 110, Paper); break;
            case JourneyScreenId.DeathPanel:
                SetCopy(view, "这一生，走到这里了", "人生不能倒带，但可以重活一世。");
                Add(actions, view.content, JourneyUIAction.StartJourney, "重活一世 · 从幼年期开始");
                Add(actions, view.content, JourneyUIAction.ReturnToMenu, "返回主界面"); break;
            case JourneyScreenId.StageTransition:
                SetCopy(view, "幼年期 → 童年期", "上一程的告别，与下一程的开始。");
                Add(actions, view.content, JourneyUIAction.NextStage, "走向下一程");
                Add(actions, view.content, JourneyUIAction.ReturnToMenu, "结束本次人生并返回"); break;
            case JourneyScreenId.EndingPanel:
                SetCopy(view, "这一生，已经走过", "这一生的结局。\n记住的瞬间：0/18");
                Add(actions, view.content, JourneyUIAction.Memories, "回看这一生");
                Add(actions, view.content, JourneyUIAction.History, "这一生的选择");
                Add(actions, view.content, JourneyUIAction.StartJourney, "重活一世");
                Add(actions, view.content, JourneyUIAction.ReturnToMenu, "回到起点"); break;
            case JourneyScreenId.MemoryPanel:
                SetCopy(view, "幼年期 · 回忆", "—— 还有一个瞬间，留在那段路上。 ——");
                Add(actions, view.content, JourneyUIAction.Previous, "上一程");
                Add(actions, view.content, JourneyUIAction.Next, "下一程");
                Add(actions, view.content, JourneyUIAction.Back, "返回"); break;
            case JourneyScreenId.ChoiceHistoryPanel:
                SetCopy(view, "人生抉择", "还没有记下的选择。走进人生事件点，留下你的回答。");
                Add(actions, view.content, JourneyUIAction.Previous, "上一个选择");
                Add(actions, view.content, JourneyUIAction.Next, "下一个选择");
                Add(actions, view.content, JourneyUIAction.Back, "返回"); break;
            case JourneyScreenId.LoadingPanel: SetCopy(view, "正在走向下一程", "请稍候……"); break;
        }
        view.actions = actions.ToArray();
    }

    static void BuildHUD(JourneyScreenView view)
    {
        view.content = view.safeArea;
        var shade = Stretch("FearShade", view.transform);
        shade.SetAsFirstSibling();
        view.fearShade = shade.gameObject.AddComponent<Image>();
        view.fearShade.color = new Color(.02f, .025f, .03f, .18f); view.fearShade.raycastTarget = false;
        var header = Top("Header", view.safeArea, 10, 94, 0);
        header.gameObject.AddComponent<Image>().color = new Color(.09f, .1f, .12f, .92f);
        view.stage = Words("StageLabel", Top("StageArea", header, 10, 35, 18), "幼年期    近道", 25, Paper);
        view.stage.rectTransform.offsetMax = new Vector2(-150, 0); view.stage.alignment = TextAlignmentOptions.MidlineLeft;
        view.progress = Words("ProgressLabel", Top("ProgressArea", header, 46, 28, 18), "0%   0 / 100 米   ·   回忆 0/18", 20, Paper);
        view.progress.rectTransform.offsetMax = new Vector2(-150, 0); view.progress.alignment = TextAlignmentOptions.MidlineRight;
        var track = Bottom("ProgressTrack", header, 13, 5, 20);
        track.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .15f);
        view.progressFill = Stretch("ProgressFill", track).gameObject.AddComponent<Image>();
        view.progressFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        view.progressFill.color = Paper; view.progressFill.type = Image.Type.Filled;
        view.progressFill.fillMethod = Image.FillMethod.Horizontal; view.progressFill.fillAmount = .25f;
        var actions = new List<JourneyScreenView.ActionBinding>();
        var pause = Add(actions, header, JourneyUIAction.Pause, "暂停");
        var pauseRect = (RectTransform)pause.button.transform;
        pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = Vector2.one;
        pauseRect.anchoredPosition = new Vector2(-12, -12); pauseRect.sizeDelta = new Vector2(110, 42);
        view.demon = Words("DemonLabel", Top("DemonArea", view.safeArea, 126, 36, 20), "心魔状态", 22, Paper);
        view.hazard = Words("HazardLabel", Top("HazardArea", view.safeArea, 172, 32, 20), "前方有危险，请及时躲避", 23, Paper);
        view.notification = Words("NotificationLabel", Top("NotificationArea", view.safeArea, 218, 56, 20), "记住了一个瞬间", 23, Paper);
        var controls = Bottom("TouchControls", view.safeArea, 20, 56, 20);
        var row = controls.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 14; row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = true;
        view.touchControls = controls.gameObject;
        Add(actions, controls, JourneyUIAction.Stop, "停下 · Z", true);
        Add(actions, controls, JourneyUIAction.Jump, "跳跃 · 空格");
        Add(actions, controls, JourneyUIAction.Sprint, "冲刺 · Shift", true);
        Add(actions, controls, JourneyUIAction.Slide, "滑铲 · C", true);
        Add(actions, controls, JourneyUIAction.SwitchLane, "换道 · Tab");
        view.actions = actions.ToArray();
    }

    static void BuildCollection(JourneyScreenView screen)
    {
        var view = screen.gameObject.AddComponent<JourneyFlashcardView>(); view.screen = screen;
        screen.content = screen.safeArea;
        Column(screen.safeArea, 12);
        screen.title = TextRow("Title", screen.safeArea, "闪卡图鉴  ·  留下这一生的选择", 30, 44, Ink);
        view.collectionCount = TextRow("CollectionCount", screen.safeArea, "已收集 0 / 12  ·  童年、少年、青年、中年的第二次抉择获得", 18, 30, Ink);
        var body = Box("CollectionBody", screen.safeArea); Size(body, 0).flexibleHeight = 1;
        var row = body.gameObject.AddComponent<HorizontalLayoutGroup>(); row.spacing = 20;
        row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = true;
        var listRoot = Box("FlashcardList", body); var listSize = Size(listRoot, 0); listSize.flexibleWidth = 1; listSize.minWidth = 180;
        var viewport = Stretch("Viewport", listRoot); viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(.90f, .88f, .82f);
        view.list = Box("Items", viewport); view.list.anchorMin = new Vector2(0, 1); view.list.anchorMax = Vector2.one;
        view.list.pivot = new Vector2(.5f, 1); view.list.sizeDelta = Vector2.zero;
        var listColumn = Column(view.list, 8); listColumn.padding = new RectOffset(10, 10, 10, 10);
        view.list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        view.listScroll = listRoot.gameObject.AddComponent<ScrollRect>();
        view.listScroll.viewport = viewport; view.listScroll.content = view.list; view.listScroll.horizontal = false;
        view.listScroll.movementType = ScrollRect.MovementType.Clamped;
        var detail = Box("CardDetail", body); var detailSize = Size(detail, 0); detailSize.flexibleWidth = 1.2f; detailSize.minWidth = 260;
        detail.gameObject.AddComponent<Image>().color = new Color(1, .98f, .93f);
        var inside = Stretch("DetailContent", detail, 16); view.detailContent = inside.gameObject; Column(inside, 8);
        view.detailTitle = TextRow("CardTitle", inside, "尚未遇见的自己", 26, 44, Ink);
        var artRoot = Box("ArtworkArea", inside); var artSize = Size(artRoot, 0); artSize.flexibleHeight = 1; artSize.minHeight = 100;
        view.artwork = Stretch("Artwork", artRoot).gameObject.AddComponent<Image>();
        view.artwork.preserveAspect = true; view.artwork.raycastTarget = false;
        view.lockedArtwork = Stretch("LockedArtwork", artRoot).gameObject.AddComponent<Image>();
        view.lockedArtwork.preserveAspect = true; view.lockedArtwork.raycastTarget = false;
        view.lockedArtwork.color = new Color(.4f, .42f, .43f, .6f);
        view.descriptionScroll = ScrollText("DescriptionScroll", inside, 20, Ink, out var description);
        view.description = description; view.description.text = "在这一时期的第二次抉择中，遇见另一种可能。";
        Size(view.descriptionScroll.transform, 120);
        view.emptyState = Words("EmptyState", detail, "还没有卡片", 28, Ink).gameObject; view.emptyState.SetActive(false);
        var actions = new List<JourneyScreenView.ActionBinding>(); Add(actions, screen.safeArea, JourneyUIAction.Back, "返回", false, true);
        screen.actions = actions.ToArray();
    }

    static JourneyFlashcardItemView CreateListItem()
    {
        var root = Box("FlashcardListItem", null);
        try
        {
            root.sizeDelta = new Vector2(400, 62); Size(root, 62);
            var view = root.gameObject.AddComponent<JourneyFlashcardItemView>();
            var background = root.gameObject.AddComponent<Image>(); background.color = new Color(.86f, .88f, .84f);
            view.button = root.gameObject.AddComponent<Button>(); view.button.targetGraphic = background;
            view.button.navigation = new Navigation { mode = Navigation.Mode.None };
            view.caption = Words("Caption", root, "童年  ·  尚未遇见", 20, Ink);
            view.caption.rectTransform.offsetMin = new Vector2(14, 6); view.caption.rectTransform.offsetMax = new Vector2(-70, -6);
            view.caption.alignment = TextAlignmentOptions.MidlineLeft; view.caption.enableAutoSizing = true;
            view.caption.fontSizeMin = 16; view.caption.fontSizeMax = 20;
            var badge = Box("LockedBadge", root); badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1, .5f);
            badge.anchoredPosition = new Vector2(-10, 0); badge.sizeDelta = new Vector2(60, 40);
            Words("Label", badge, "未解锁", 16, new Color(.4f, .4f, .36f)); view.lockedBadge = badge.gameObject;
            var mark = Stretch("SelectedMark", root); mark.anchorMax = new Vector2(0, 1); mark.sizeDelta = new Vector2(5, 0);
            mark.gameObject.AddComponent<Image>().color = new Color(.2f, .55f, .48f); view.selectedMark = mark.gameObject;
            view.selectedMark.SetActive(false);
            return Save(root, Folder + "FlashcardListItem.prefab").GetComponent<JourneyFlashcardItemView>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root.gameObject); }
    }

    static void SetCopy(JourneyScreenView view, string title, string body) { view.title.text = title; view.body.text = body; }
    static GameObject Save(RectTransform root, string path) => PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
    static RectTransform Box(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent != null) rect.SetParent(parent, false); return rect;
    }
    static RectTransform Stretch(string name, Transform parent, float padding = 0)
    {
        var rect = Box(name, parent); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * padding; rect.offsetMax = -Vector2.one * padding; return rect;
    }
    static RectTransform Top(string name, Transform parent, float top, float height, float inset)
    {
        var rect = Box(name, parent); rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2(0, -top); rect.sizeDelta = new Vector2(-inset * 2, height); return rect;
    }
    static RectTransform Bottom(string name, Transform parent, float bottom, float height, float inset)
    {
        var rect = Box(name, parent); rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(1, 0); rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, bottom); rect.sizeDelta = new Vector2(-inset * 2, height); return rect;
    }
    static LayoutElement Size(Transform rect, float height)
    {
        var item = rect.GetComponent<LayoutElement>(); if (item == null) item = rect.gameObject.AddComponent<LayoutElement>();
        item.preferredHeight = height; return item;
    }
    static VerticalLayoutGroup Column(RectTransform rect, float spacing)
    {
        var group = rect.gameObject.AddComponent<VerticalLayoutGroup>(); group.spacing = spacing;
        group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandHeight = false; group.childForceExpandWidth = true; return group;
    }
    static Text Words(string name, Transform parent, string value, int size, Color color)
    {
        var text = Stretch(name, parent).gameObject.AddComponent<Text>(); text.font = JourneyUIFont.Resolve(font); text.text = value;
        text.fontSize = size; text.color = color; text.raycastTarget = false; text.richText = false;
        text.alignment = TextAlignmentOptions.Midline; text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Truncate; return text;
    }
    static Text TextRow(string name, RectTransform parent, string value, int size, float height, Color color)
    {
        var rect = Box(name, parent); Size(rect, height); return Words("Text", rect, value, size, color);
    }
    static ScrollRect ScrollText(string name, Transform parent, int size, Color color, out Text text)
    {
        var root = Box(name, parent); var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        var viewport = Stretch("Viewport", root); viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        var body = Box("TextContent", viewport); body.anchorMin = new Vector2(0, 1); body.anchorMax = Vector2.one;
        body.pivot = new Vector2(.5f, 1); body.sizeDelta = Vector2.zero;
        text = body.gameObject.AddComponent<Text>(); text.font = JourneyUIFont.Resolve(font); text.fontSize = size; text.color = color;
        text.alignment = TextAlignmentOptions.Top; text.raycastTarget = false; text.richText = false;
        text.enableWordWrapping = true; text.overflowMode = TextOverflowModes.Truncate;
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = body; return scroll;
    }
    static JourneyScreenView.ActionBinding Add(List<JourneyScreenView.ActionBinding> actions, Transform parent, JourneyUIAction action, string caption, bool hold = false, bool light = false)
    {
        var rect = Box(action + "Button", parent); var layout = Size(rect, 46); layout.flexibleWidth = 1;
        var image = rect.gameObject.AddComponent<Image>(); image.color = light ? new Color(.86f, .88f, .84f) : new Color(.24f, .25f, .25f, .96f);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.navigation = new Navigation { mode = Navigation.Mode.None };
        var text = Words("Caption", rect, caption, 22, light ? Ink : Paper);
        text.rectTransform.offsetMin = new Vector2(8, 4); text.rectTransform.offsetMax = new Vector2(-8, -4);
        text.enableAutoSizing = true; text.fontSizeMin = 16; text.fontSizeMax = 22;
        var binding = new JourneyScreenView.ActionBinding { action = action, button = button, caption = text };
        if (hold) binding.hold = rect.gameObject.AddComponent<JourneyHoldButton>();
        actions.Add(binding); return binding;
    }
    static void Volume(JourneyScreenView view)
    {
        TextRow("VolumeLabel", view.content, "声音", 20, 34, Paper);
        var root = Box("VolumeSlider", view.content); Size(root, 30);
        root.gameObject.AddComponent<Image>().color = new Color(.25f, .25f, .25f);
        var area = Stretch("HandleArea", root); area.offsetMin = new Vector2(11, 0); area.offsetMax = new Vector2(-11, 0);
        var handle = Box("Handle", area); handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(22, 0);
        var image = handle.gameObject.AddComponent<Image>(); image.color = Paper;
        view.volume = root.gameObject.AddComponent<Slider>(); view.volume.handleRect = handle; view.volume.targetGraphic = image;
        view.volume.minValue = 0; view.volume.maxValue = 1; view.volume.value = .8f;
    }
}

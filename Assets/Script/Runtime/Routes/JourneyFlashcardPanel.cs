using System;
using UnityEngine;
using UnityEngine.UI;

public class JourneyFlashcardPanel : MonoBehaviour
{
    JourneyRouteRuntime routes;
    RectTransform canvas, page, list, detail;
    Font font;
    Action onClose;
    JourneyRouteDefinition selected;
    bool portrait;
    readonly Color paper = new Color(0.96f, 0.94f, 0.88f);
    readonly Color ink = new Color(0.19f, 0.15f, 0.12f);

    public void Initialize(JourneyRouteRuntime owner)
    {
        routes = owner;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Arial" }, 24);
        var root = new GameObject("Flashcard Collection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<RectTransform>();
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = 2200;
        var scale = root.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1280, 720);
        scale.matchWidthOrHeight = 1;
        root.AddComponent<Image>().color = paper;
        Hide();
    }

    public void Show(Action close)
    {
        onClose = close;
        canvas.gameObject.SetActive(true);
        portrait = Screen.height > Screen.width;
        foreach (Transform child in canvas) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        page = Rect("Collection page", canvas, 26);
        page.gameObject.AddComponent<JourneySafeArea>();
        var column = page.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 12;
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandHeight = false;
        Label(page, "闪卡图鉴  ·  留下这一生的选择", 30, 44);
        int count = 0;
        foreach (var item in routes.Settings != null ? routes.Settings.routes : new JourneyRouteDefinition[0])
            if (item != null && JourneyFlashcardCollection.Data.Contains(item.routeId)) count++;
        Label(page, "已收集 " + count + " / " + (routes.Settings != null ? routes.Settings.routes.Length : 0) + "  ·  童年、少年、青年、中年的第二次抉择获得", 18, 30);
        var body = new GameObject("Collection and card", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
        body.SetParent(page, false);
        body.GetComponent<LayoutElement>().flexibleHeight = 1;
        HorizontalOrVerticalLayoutGroup row = portrait
            ? (HorizontalOrVerticalLayoutGroup)body.gameObject.AddComponent<VerticalLayoutGroup>()
            : body.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 20;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = true;
        BuildList(body);
        detail = new GameObject("Card detail", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
        detail.SetParent(body, false);
        detail.GetComponent<LayoutElement>().flexibleWidth = 1.2f;
        detail.gameObject.AddComponent<Image>().color = new Color(1, 0.98f, 0.93f);
        MakeButton(page, "返回", () => { Hide(); onClose?.Invoke(); }, 46);
        if (selected == null && routes.Settings != null && routes.Settings.routes.Length > 0) selected = routes.Settings.routes[0];
        ShowDetail(selected);
    }

    void BuildList(Transform parent)
    {
        var root = new GameObject("Flashcard list", typeof(RectTransform), typeof(ScrollRect), typeof(LayoutElement));
        root.transform.SetParent(parent, false);
        var size = root.GetComponent<LayoutElement>();
        // Share available width so the detail card remains readable on 4:3 tablets too.
        size.preferredWidth = 0;
        size.flexibleWidth = 1;
        if (portrait) size.preferredHeight = 220;
        var viewport = Rect("Viewport", root.transform, 0);
        viewport.gameObject.AddComponent<Image>().color = new Color(0.90f, 0.88f, 0.82f);
        viewport.gameObject.AddComponent<RectMask2D>();
        list = new GameObject("Cards", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
        list.SetParent(viewport, false);
        list.anchorMin = new Vector2(0, 1); list.anchorMax = Vector2.one; list.pivot = new Vector2(0.5f, 1);
        list.sizeDelta = Vector2.zero;
        var layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = root.GetComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = list; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        foreach (var item in routes.Settings != null ? routes.Settings.routes : new JourneyRouteDefinition[0])
        {
            if (item == null) continue;
            var entry = item;
            bool unlocked = JourneyFlashcardCollection.Data.Contains(item.routeId);
            var button = MakeButton(list, unlocked ? StageTitle(item.stage) + "  ·  " + item.cardTitle : StageTitle(item.stage) + "  ·  尚未遇见", () => ShowDetail(entry), 62);
            button.GetComponent<Image>().color = unlocked ? Color.Lerp(paper, item.accent, 0.24f) : new Color(0.84f, 0.83f, 0.79f);
        }
    }

    void ShowDetail(JourneyRouteDefinition item)
    {
        selected = item;
        foreach (Transform child in detail) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        var inside = Rect("Inside", detail, 16);
        var layout = inside.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8; layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandHeight = false;
        if (item == null) { Label(inside, "还没有卡片", 28, 44); return; }
        bool unlocked = JourneyFlashcardCollection.Data.Contains(item.routeId);
        Label(inside, unlocked ? item.cardTitle : "尚未遇见的自己", 26, 40);
        var art = new GameObject("Card art", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        art.transform.SetParent(inside, false);
        art.GetComponent<LayoutElement>().flexibleHeight = 1;
        art.GetComponent<LayoutElement>().minHeight = 120;
        var image = art.GetComponent<Image>();
        image.sprite = !unlocked && routes.Settings != null && routes.Settings.lockedSilhouette != null ? routes.Settings.lockedSilhouette
            : unlocked && item.cardSprite != null ? item.cardSprite : item.characterSprite;
        image.preserveAspect = true;
        image.color = unlocked ? Color.white : new Color(0.4f, 0.42f, 0.43f, 0.6f);
        image.raycastTarget = false;
        Label(inside, unlocked ? item.description + "\n" + item.cardQuote : "在这一时期的第二次抉择中，遇见另一种可能。", 20, 74);
    }

    void Update()
    {
        if (canvas == null || !canvas.gameObject.activeSelf) return;
        if (portrait != (Screen.height > Screen.width)) Show(onClose);
        if (Input.GetKeyDown(KeyCode.Escape)) { Hide(); onClose?.Invoke(); }
    }

    public void Hide() { if (canvas != null) canvas.gameObject.SetActive(false); }
    public static string StageTitle(LifeStage stage)
    {
        switch (stage) { case LifeStage.Childhood: return "童年"; case LifeStage.Adolescence: return "少年"; case LifeStage.YoungAdult: return "青年"; case LifeStage.MiddleAge: return "中年"; default: return "人生"; }
    }

    Button MakeButton(Transform parent, string caption, Action action, float height)
    {
        var root = new GameObject("Card button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        root.transform.SetParent(parent, false);
        root.GetComponent<LayoutElement>().preferredHeight = height;
        root.GetComponent<Image>().color = new Color(0.86f, 0.88f, 0.84f);
        var button = root.GetComponent<Button>(); button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => action());
        var text = Rect("Caption", root.transform, 8).gameObject.AddComponent<Text>();
        SetText(text, caption, 20);
        return button;
    }
    Text Label(Transform parent, string caption, int size, float height)
    {
        var root = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        root.transform.SetParent(parent, false); root.GetComponent<LayoutElement>().preferredHeight = height;
        var text = root.GetComponent<Text>(); SetText(text, caption, size); return text;
    }
    void SetText(Text text, string caption, int size)
    {
        text.font = font; text.text = caption; text.fontSize = size; text.color = ink;
        text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.supportRichText = false;
    }
    static RectTransform Rect(string name, Transform parent, float margin)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margin; rect.offsetMax = Vector2.one * -margin; return rect;
    }
}

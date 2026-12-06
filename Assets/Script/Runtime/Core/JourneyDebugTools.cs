using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Attached only in the Editor or a Development Build.
public class JourneyDebugTools : MonoBehaviour
{
    public bool AllSkillsUnlocked { get; private set; }
    public bool Visible
    {
        get => panel != null && panel.gameObject.activeSelf;
        set
        {
            if (value == Visible || (!Application.isEditor && !Debug.isDebugBuild)) return;
            if (value)
            {
                resumeWhenClosed = journey.IsPlaying;
                if (resumeWhenClosed) journey.TogglePause();
                stage = Mathf.Max(0, journey.StageIndex);
                BuildPanel();
                panel.gameObject.SetActive(true);
            }
            else
            {
                panel.gameObject.SetActive(false);
                bool resume = resumeWhenClosed && journey.State == JourneyState.Paused;
                resumeWhenClosed = false;
                if (resume) journey.ResumeAfterEvent();
            }
        }
    }

    LifeJourneySession journey;
    RectTransform canvas, panel, body, viewport, entryRect;
    ScrollRect scroller;
    GridLayoutGroup stageGrid;
    TMP_FontAsset font;
    Text currentLabel, progressLabel, statusLabel;
    Slider progressSlider;
    Button entry, skillsButton;
    PlayerController lastPlayer;
    Button[] stageButtons;
    int stage;
    float progress;
    bool resumeWhenClosed;
    string status = "点击任意时期均从该关起点重新开始；滑块仅用于当前关卡传送。";

    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        if (!Application.isEditor && !Debug.isDebugBuild) { enabled = false; return; }
        font = JourneyUIFont.Regular;
        canvas = Rect("Journey Test Interface", transform);
        var layer = canvas.gameObject.AddComponent<Canvas>();
        layer.renderMode = RenderMode.ScreenSpaceOverlay;
        layer.sortingOrder = 10000;
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        canvas = JourneySafeArea.Create(canvas);
        entryRect = Rect("测试 · F8", canvas);
        entryRect.anchorMin = entryRect.anchorMax = entryRect.pivot = Vector2.one;
        entryRect.anchoredPosition = new Vector2(-150, -24);
        entryRect.sizeDelta = new Vector2(130, 42);
        entry = MakeButton(entryRect, "测试 · F8", () => Visible = !Visible);
        panel = Rect("测试台", canvas);
        Stretch(panel);
        panel.gameObject.AddComponent<Image>().color = new Color(0.025f, 0.035f, 0.045f, 0.98f);
        viewport = Rect("测试视口", panel);
        Stretch(viewport);
        viewport.offsetMin = new Vector2(20, 16);
        viewport.offsetMax = new Vector2(-20, -16);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroller = panel.gameObject.AddComponent<ScrollRect>();
        scroller.viewport = viewport;
        scroller.horizontal = false;
        scroller.scrollSensitivity = 30;
        scroller.movementType = ScrollRect.MovementType.Clamped;
        var close = Rect("关闭测试台", panel);
        close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
        close.anchoredPosition = new Vector2(-20, -16);
        close.sizeDelta = new Vector2(100, 40);
        MakeButton(close, "关闭 · F8", () => Visible = false);
        panel.gameObject.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8)) Visible = !Visible;
        entry.interactable = journey.State != JourneyState.Loading;
        float headerWidth = Mathf.Min(1240, canvas.rect.width - 32);
        entryRect.anchoredPosition = new Vector2(-(canvas.rect.width - headerWidth) * 0.5f - 134, -22);
        var player = PlayerController.Instance;
        if (player != null && player != lastPlayer)
        {
            lastPlayer = player;
            player.SetDebugAllSkills(AllSkillsUnlocked);
        }
        if (!Visible) return;
        currentLabel.text = "当前：" + (journey.Profile != null ? journey.Profile.title : "主界面") +
            "  ·  " + Mathf.RoundToInt(journey.Progress * 100) + "%";
        progressLabel.text = "当前关卡传送进度：" + Mathf.RoundToInt(progress * 100) + "%";
        statusLabel.text = status;
        skillsButton.GetComponentInChildren<Text>().text = AllSkillsUnlocked ? "恢复时期技能限制（已解锁全部）" : "一键解锁全部技能（跳跃 / 冲刺等）";
        for (int i = 0; i < stageButtons.Length; i++)
            stageButtons[i].GetComponent<Image>().color = i == stage
                ? new Color(0.28f, 0.46f, 0.43f) : new Color(0.20f, 0.24f, 0.28f);
        body.sizeDelta = new Vector2(Mathf.Min(760, canvas.rect.width - 40), body.sizeDelta.y);
        stageGrid.cellSize = new Vector2((body.rect.width - 16) / 3, 48);
    }

    void BuildPanel()
    {
        if (body != null)
        {
            body.name = "Retired test content";
            body.gameObject.SetActive(false);
            Destroy(body.gameObject);
        }
        body = Rect("测试内容", viewport);
        body.anchorMin = body.anchorMax = new Vector2(0.5f, 1);
        body.pivot = new Vector2(0.5f, 1);
        body.sizeDelta = new Vector2(Mathf.Min(760, canvas.rect.width - 40), 0);
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroller.content = body;
        var layout = body.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        Label(body, "浮生六阶 · 阶段测试台", 28, 42);
        currentLabel = Label(body, "", 20, 30);
        Label(body, "点时期从头重开该关；加载后点击“重新开始这一程”开始。", 18, 30);
        var grid = Rect("六时期", body);
        grid.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;
        var gridLayout = stageGrid = grid.gameObject.AddComponent<GridLayoutGroup>();
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = 3;
        gridLayout.spacing = new Vector2(8, 8);
        float width = Mathf.Min(760, canvas.rect.width - 40);
        gridLayout.cellSize = new Vector2((width - 16) / 3, 48);
        stageButtons = new Button[journey.Settings.stages.Length];
        for (int i = 0; i < stageButtons.Length; i++)
        {
            int destination = i;
            stageButtons[i] = Button(grid, journey.Settings.stages[i].title, () => EnterStage(destination));
        }
        progressLabel = Label(body, "", 20, 28);
        var sliderRoot = Rect("起始进度", body);
        sliderRoot.gameObject.AddComponent<LayoutElement>().preferredHeight = 30;
        sliderRoot.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.20f, 0.23f);
        var fill = Rect("已选进度", sliderRoot);
        fill.gameObject.AddComponent<Image>().color = new Color(0.3f, 0.55f, 0.5f);
        Stretch(fill);
        var handle = Rect("滑块", sliderRoot);
        handle.sizeDelta = new Vector2(24, 30);
        handle.gameObject.AddComponent<Image>().color = new Color(0.94f, 0.89f, 0.7f);
        progressSlider = sliderRoot.gameObject.AddComponent<Slider>();
        progressSlider.minValue = 0;
        progressSlider.maxValue = 0.99f;
        progressSlider.fillRect = fill;
        progressSlider.handleRect = handle;
        progressSlider.targetGraphic = handle.GetComponent<Image>();
        progressSlider.value = progress;
        progressSlider.onValueChanged.AddListener(value => progress = value);
        Button(body, "重新开始当前时期（从关卡起点）", () => EnterStage(stage));
        skillsButton = Button(body, "一键解锁全部技能（跳跃 / 冲刺等）", () => SetAllSkillsUnlocked(!AllSkillsUnlocked));
        var actions = Row(body, "进度测试");
        Button(actions, "传送到滑块进度", () => Seek(progress));
        Button(actions, "进入 Boss 区域", () =>
        {
            var definition = journey.Profile != null ? journey.Settings.demonSettings.Find(journey.Profile.demon) : null;
            if (definition != null) Seek(journey.Course != null && journey.Course.HasBossArena
                ? (journey.Course.BossStartX + .5f - journey.Course.StartX) / journey.Course.TotalDistance
                : definition.startProgress + 0.002f);
            else status = "先进入童年、少年、青年或中年；幼年和老年没有 Boss。";
        });
        actions = Row(body, "辅助");
        Button(actions, "切换测试免伤", () =>
        {
            var player = PlayerController.Instance;
            if (player == null) { status = "请先进入一个时期。"; return; }
            player.DebugInvulnerable = !player.DebugInvulnerable;
            status = "当前时期测试免伤：" + (player.DebugInvulnerable ? "开启" : "关闭");
        });
        Button(actions, "开始当前时期 / 继续", () =>
        {
            resumeWhenClosed = false;
            Visible = false;
            if (journey.State == JourneyState.Introduction) journey.BeginStage();
            else if (journey.State == JourneyState.Paused) journey.ResumeAfterEvent();
        });
        actions = Row(body, "其他测试");
        Button(actions, "前往关卡终点", () => Seek(0.998f));
        Button(actions, "切换跑道", () => PlayerController.Instance?.ToggleLane());
        Button(actions, "测试死亡", () =>
        {
            Visible = false;
            if (journey.State == JourneyState.Introduction) journey.BeginStage();
            if (journey.State == JourneyState.Paused) journey.ResumeAfterEvent();
            journey.Die();
        });
        actions = Row(body, "抉择预览");
        if (journey.IsStageScene && journey.Events.Settings?.events != null)
            foreach (var item in journey.Events.Settings.events)
                if (item != null && (int)item.stage == journey.StageIndex)
                {
                    string eventId = item.eventId;
                    Button(actions, "预览 · " + item.title, () =>
                    {
                        if (!journey.Events.Preview(eventId, out status)) return;
                        resumeWhenClosed = false;
                        Visible = false;
                    });
                }
        statusLabel = Label(body, status, 18, 48);
        Button(body, "关闭测试台 / 返回游戏（F8）", () => Visible = false);
    }

    public void EnterStage(int destination)
    {
        if ((!Application.isEditor && !Debug.isDebugBuild) || journey.State == JourneyState.Loading
            || destination < 0 || destination >= journey.Settings.stages.Length)
        { status = "正在加载关卡，请稍候再试。"; return; }
        if (!journey.DebugEnterStage(destination, 0))
        { status = "关卡尚未准备好，请稍候再点击时期。"; return; }
        resumeWhenClosed = false;
        progress = 0;
        Visible = false;
    }

    public void SetAllSkillsUnlocked(bool unlocked)
    {
        if (!Application.isEditor && !Debug.isDebugBuild) return;
        AllSkillsUnlocked = unlocked;
        PlayerController.Instance?.SetDebugAllSkills(unlocked);
        status = unlocked ? "已解锁跳跃、二段跳、冲刺和滑铲；切换时期继续生效。空格跳跃，Shift 冲刺。"
            : "已恢复各时期原有能力限制。";
    }

    void Seek(float value)
    {
        status = journey.Course != null && journey.Course.SeekProgress(value)
            ? "已生成目标路段；关闭测试台可继续。"
            : "请先进入时期，或完成当前抉择后再传送。";
    }

    RectTransform Row(Transform parent, string name)
    {
        var row = Rect(name, parent);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        return row;
    }

    Button Button(Transform parent, string text, Action action)
    {
        var root = Rect(text, parent);
        root.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        return MakeButton(root, text, action);
    }

    Button MakeButton(RectTransform root, string text, Action action)
    {
        root.gameObject.AddComponent<Image>().color = new Color(0.20f, 0.24f, 0.28f);
        var button = root.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => action());
        var label = Label(root, text, 19, 0);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Midline;
        return button;
    }

    Text Label(Transform parent, string text, int size, float height)
    {
        var rect = Rect(text, parent);
        if (height > 0) rect.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = new Color(0.96f, 0.94f, 0.88f);
        label.text = text;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        result.SetParent(parent, false);
        return result;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

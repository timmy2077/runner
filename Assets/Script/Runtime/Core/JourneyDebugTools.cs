using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Editor entry stays visible; packaged builds expose it through the settings toggle.
[DisallowMultipleComponent]
public class JourneyDebugTools : MonoBehaviour
{
    public static bool Available => Application.isEditor || Debug.isDebugBuild ||
        (LifeJourneySession.Instance != null && LifeJourneySession.Instance.GetComponent<JourneyDebugTools>() != null);
    public bool EntryVisible => entry != null && entry.gameObject.activeSelf;

    // Keep existing serialized callers on the same entry-toggle behavior.
    public static void OpenFromSettings() => ToggleEntryFromSettings();

    public static void ToggleEntryFromSettings()
    {
        var session = LifeJourneySession.Instance;
        if (session == null) return;
        var tools = session.GetComponent<JourneyDebugTools>();
        // Creation does not open the panel; explicitly show the new packaged-build entry.
        if (tools == null)
        {
            tools = session.gameObject.AddComponent<JourneyDebugTools>();
            tools.SetEntryVisible(true);
        }
        else tools.SetEntryVisible(!tools.EntryVisible);
    }

    public void SetEntryVisible(bool show)
    {
        show |= keepEntryVisible;
        if (!show) Visible = false;
        if (entry != null) entry.gameObject.SetActive(show);
    }

    bool? tutorialBypassOverride;
    // Infancy and childhood contain authored lessons, including in direct/F8 stage tests.
    public bool SkipControlTutorials => tutorialBypassOverride ??
        (journey != null && journey.StageIndex > (int)LifeStage.Childhood && journey.IsTestRun);
    public bool Visible
    {
        get => panel != null && panel.gameObject.activeSelf;
        set
        {
            if (value == Visible || !Available || (value && journey.State == JourneyState.Loading)) return;
            if (value)
            {
                resumeWhenClosed = journey.IsPlaying;
                if (resumeWhenClosed) journey.TogglePause();
                stage = Mathf.Max(0, journey.StageIndex);
                if (body == null) BuildPanel();
                progressSlider.SetValueWithoutNotify(progress);
                RefreshEventPreviews();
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
    Button entry, tutorialButton, unlockFlashcardsButton, damageCheatButton, noclipButton;
    public bool DamageCheatEnabled { get; private set; }
    public bool InvincibleNoclipEnabled { get; private set; }
    PlayerController lastPlayer;
    Button[] stageButtons;
    int stage;
    float progress;
    bool resumeWhenClosed;
    bool keepEntryVisible;
    RectTransform eventActions;
    int eventStage = int.MinValue;
    bool debugInvulnerable;
    string status = "点击任意时期均从该关起点重新开始；滑块仅用于当前关卡传送。";

    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        keepEntryVisible = Application.isEditor;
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
        entry.gameObject.SetActive(keepEntryVisible);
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
            player.SetDebugObstacleNoclip(InvincibleNoclipEnabled);
            if (debugInvulnerable) player.DebugInvulnerable = true;
        }
        if (!Visible) return;
        if (noclipButton != null)
            noclipButton.GetComponentInChildren<Text>().text = InvincibleNoclipEnabled
                ? "无敌穿透：开启（点击关闭）" : "无敌穿透：关闭（点击开启）";
        if (damageCheatButton != null)
            damageCheatButton.GetComponentInChildren<Text>().text = DamageCheatEnabled
                ? "开挂伤害：20（点击关闭）" : "开挂伤害：关闭（点击变为20）";
        currentLabel.text = "当前：" + (journey.Profile != null ? journey.Profile.title : "主界面") +
            "  ·  " + Mathf.RoundToInt(journey.Progress * 100) + "%";
        progressLabel.text = "当前关卡传送进度：" + Mathf.RoundToInt(progress * 100) + "%";
        statusLabel.text = status;
        tutorialButton.GetComponentInChildren<Text>().text = SkipControlTutorials
            ? "恢复教学限制（当前已跳过教学）" : "跳过教学，恢复按键 / 按钮";
        for (int i = 0; i < stageButtons.Length; i++)
            stageButtons[i].GetComponent<Image>().color = i == stage
                ? new Color(0.28f, 0.46f, 0.43f) : new Color(0.20f, 0.24f, 0.28f);
        body.sizeDelta = new Vector2(Mathf.Min(760, canvas.rect.width - 40), body.sizeDelta.y);
        stageGrid.cellSize = new Vector2((body.rect.width - 16) / 3, 48);
    }

    void BuildPanel()
    {
        // Create once: reopening must preserve authored controls and Inspector edits.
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
        if (unlockFlashcardsButton == null)
        {
            var prefab = Resources.Load<GameObject>("JourneyUI/DebugTools/UnlockAllFlashcardsButton");
            if (prefab != null)
            {
                unlockFlashcardsButton = Instantiate(prefab, body, false).GetComponent<Button>();
                unlockFlashcardsButton.gameObject.name = "UnlockAllFlashcardsButton";
                unlockFlashcardsButton.onClick.AddListener(UnlockAllFlashcards);
            }
            else Debug.LogWarning("F8 闪卡测试按钮预制体未找到。", this);
        }
        else unlockFlashcardsButton.transform.SetParent(body, false);
        if (unlockFlashcardsButton != null) unlockFlashcardsButton.gameObject.SetActive(true);
        tutorialButton = Button(body, "跳过教学，恢复按键 / 按钮", () => SetSkipControlTutorials(!SkipControlTutorials));
        tutorialButton.gameObject.name = "ToggleControlTutorialButton";
        var extraPrefab = Resources.Load<GameObject>("JourneyUI/DebugTools/ExtraDebugControls");
        if (extraPrefab != null)
            Instantiate(extraPrefab, body, false).GetComponent<JourneyDebugExtraControls>().Initialize(this);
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
        noclipButton = Button(body, "无敌穿透：关闭（点击开启）", () =>
        {
            InvincibleNoclipEnabled = !InvincibleNoclipEnabled;
            PlayerController.Instance?.SetDebugObstacleNoclip(InvincibleNoclipEnabled);
            status = InvincibleNoclipEnabled ? "无敌穿透已开启：免伤并穿过障碍物，地面碰撞保留。" : "无敌穿透已关闭：恢复障碍碰撞；免伤开关保持独立。";
        });
        noclipButton.gameObject.name = "InvincibleNoclipButton";
        damageCheatButton = Button(actions, "开挂伤害：关闭（点击变为20）", () =>
        {
            DamageCheatEnabled = !DamageCheatEnabled;
            status = DamageCheatEnabled ? "开挂伤害已开启：每次命中20点伤害。" : "开挂伤害已关闭：恢复角色原有伤害。";
        });
        damageCheatButton.gameObject.name = "DamageCheatButton";
        Button(actions, "切换测试免伤", () =>
        {
            var player = PlayerController.Instance;
            if (player == null) { status = "请先进入一个时期。"; return; }
            player.DebugInvulnerable = !player.DebugInvulnerable;
            debugInvulnerable = player.DebugInvulnerable;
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
        eventActions = Row(body, "EventPreviews");
        statusLabel = Label(body, status, 18, 48);
        Button(body, "关闭测试台 / 返回游戏（F8）", () => Visible = false);
    }

    void RefreshEventPreviews()
    {
        if (eventStage == journey.StageIndex) return;
        eventStage = journey.StageIndex;
        foreach (Transform child in eventActions)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        if (journey.IsStageScene && journey.Events.Settings?.events != null)
            foreach (var item in journey.Events.Settings.events)
                if (item != null && (int)item.stage == journey.StageIndex)
                {
                    string eventId = item.eventId;
                    Button(eventActions, "预览 · " + item.title, () =>
                    {
                        if (!journey.Events.Preview(eventId, out status)) return;
                        resumeWhenClosed = false;
                        Visible = false;
                    });
                }
    }

    public void EnterStage(int destination)
    {
        if (!Available || journey.State == JourneyState.Loading
            || destination < 0 || destination >= journey.Settings.stages.Length)
        { status = "正在加载关卡，请稍候再试。"; return; }
        if (!journey.DebugEnterStage(destination, 0))
        { status = "关卡尚未准备好，请稍候再点击时期。"; return; }
        resumeWhenClosed = false;
        progress = 0;
        Visible = false;
    }

    public void UnlockAllFlashcards()
    {
        if (!Available) return;
        var routes = journey.Events != null ? journey.Events.Routes : null;
        int added = JourneyFlashcardCollection.UnlockAllConfiguredForTesting(journey.Settings,
            routes != null ? routes.Settings : JourneyRouteSettings.Load());
        var collection = GetComponent<JourneyFlashcardPanel>();
        collection?.RefreshCollection();
        status = "已解锁图鉴全部已配置闪卡，本次新增 " + added + " 张；关闭测试台后打开图鉴查看。退出运行后恢复。";
        if (statusLabel != null) statusLabel.text = status;
    }

    public void SetSkipControlTutorials(bool skip)
    {
        if (!Available) return;
        tutorialBypassOverride = skip;
        var tutorial = journey.UI != null ? journey.UI.ControlTutorial : null;
        if (skip) tutorial?.CancelTutorial();
        PlayerController.Instance?.ClearInput();
        tutorial?.RefreshPresentation();
        status = skip ? "已跳过教学，恢复本时期支持的按键与按钮；关闭测试台继续游戏。"
            : "已恢复教学限制，只有完成教学的操作可以使用。";
    }

    public void PreviewTutorial(JourneyTutorialAction action)
    {
        var player = PlayerController.Instance;
        var tutorial = journey.UI != null ? journey.UI.ControlTutorial : null;
        if (!Available || journey.Run == null || !journey.IsStageScene || journey.IsStageExiting
            || (journey.State != JourneyState.Playing && journey.State != JourneyState.Paused)
            || journey.Events?.Pending != null || tutorial == null || player == null
            || JourneyControlTutorial.Bit(action) == 0)
        { status = "请先开始一个时期，完成当前弹窗或过场后再预览教学。"; return; }
        if ((action == JourneyTutorialAction.Jump && player.EffectiveJumpForce <= 0)
            || (action == JourneyTutorialAction.Slide && !player.HasSlideAbility))
        { status = "当前时期不支持这个动作；请切换到支持该动作的时期。"; return; }
        SetSkipControlTutorials(false);
        resumeWhenClosed = false;
        Visible = false;
        if (journey.State == JourneyState.Paused) journey.ResumeAfterEvent();
        status = tutorial.Begin(action) ? "教学已开启，实际执行对应动作后解锁。" : "当前状态无法开启教学。";
    }

    public void ResetTutorialUnlocks()
    {
        if (!Available || journey.Run == null || journey.State == JourneyState.Loading)
        { status = "请先进入一个时期。"; return; }
        journey.Run.tutorialUnlockMask = 0;
        journey.UI?.ControlTutorial?.CancelTutorial();
        SetSkipControlTutorials(false);
        status = "已清空本轮基本操作和童年技能的教学解锁；基本操作可逐项预览，童年技能在Boss入场后自动教学。";
    }

    public void ResetSkillCooldown()
    {
        var skill = journey.UI != null && journey.UI.HUDView != null
            ? journey.UI.HUDView.GetComponentInChildren<JourneyStageSkillButtonView>(true) : null;
        if (!Available || !journey.IsStageScene || skill == null || journey.State == JourneyState.Loading)
        { status = "请先进入带技能按钮的时期。"; return; }
        if (!skill.HasSelectedRoute)
        { status = "普通形态没有技能按钮；先在走向卡中确认选择走向。"; return; }
        skill.ResetCooldown();
        skill.Refresh();
        status = "当前角色技能冷却已清除，关闭测试台后可以再次使用。";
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

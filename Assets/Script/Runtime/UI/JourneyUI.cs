using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class JourneyUI : MonoBehaviour
{
    public float Volume { get; private set; } = 0.8f;
    LifeJourneySession journey;
    Font font;
    RectTransform canvas, hudRoot, hud, modal, content, dialogSafeArea;
    Text stageLabel, progressLabel, messageLabel, hazardLabel, demonLabel, countdownLabel;
    Image progressFill, fearShade;
    float messageUntil, hazardUntil;
    bool countingDown;
    readonly Color ink = new Color(0.09f, 0.1f, 0.12f, 0.92f);
    readonly Color paper = new Color(0.96f, 0.94f, 0.88f, 1);
    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "PingFang SC", "Arial Unicode MS", "Arial" }, 24);
        var root = new GameObject("Journey Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<RectTransform>();
        var layer = root.GetComponent<Canvas>();
        layer.renderMode = RenderMode.ScreenSpaceOverlay;
        layer.sortingOrder = 2000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1;
        hudRoot = FullRect("Journey HUD", canvas);
        hud = JourneySafeArea.Create(hudRoot);
        modal = FullRect("Journey Dialog", canvas);
        modal.gameObject.AddComponent<Image>().color = new Color(0.035f, 0.04f, 0.05f, 0.88f);
        dialogSafeArea = JourneySafeArea.Create(modal);
        content = Rect("Content", dialogSafeArea, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 650));
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 20, 20);
        layout.spacing = 12;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        hudRoot.gameObject.SetActive(false);
        modal.gameObject.SetActive(false);
        AudioListener.volume = Volume;
    }

    void Update()
    {
        AdaptLayout();
        if (journey == null || stageLabel == null || !hudRoot.gameObject.activeSelf)
            return;
        if (journey.Profile != null)
            stageLabel.text = journey.Profile.title + (journey.IsTestRun ? "    测试人生" : "") + "    " + (PlayerController.Instance != null && PlayerController.Instance.LaneIndex == 1 ? "远道" : "近道")
                + (PlayerController.Instance != null && PlayerController.Instance.DebugAllSkillsUnlocked ? "    全技能测试" : "");
        string distance = journey.Course != null ? "   " + journey.Course.TravelledDistance.ToString("0.#") + " / " + journey.Course.TotalDistance.ToString("0.#") + " 米" : "";
        progressLabel.text = Mathf.FloorToInt(journey.Progress * 100) + "%" + distance + "   ·   回忆 " + journey.Run.MemoryCount + "/18";
        progressFill.fillAmount = journey.Progress;
        messageLabel.gameObject.SetActive(Time.unscaledTime < messageUntil);
        hazardLabel.gameObject.SetActive(Time.unscaledTime < hazardUntil && journey.IsPlaying);
        demonLabel.text = journey.EncounterActive && journey.Boss != null ? "心魔 · " + journey.Boss.Definition.title + "    " + journey.Boss.Status : "";
        bool fear = journey.EncounterActive && (journey.Profile.demon == MindDemon.Fear || journey.Profile.demon == MindDemon.Confusion);
        fearShade.color = new Color(0.02f, 0.025f, 0.03f, fear ? 0.18f : 0);
    }

    public void ShowMenu()
    {
        ClearHeldInput();
        Panel("浮生六阶", "从幼年到暮年，走过只属于你的一生。\n每个选择都留下经历，每次重生都从幼年出发。", 120);
        Button("开始人生", journey.NewJourney);
        Button("闪卡图鉴", () => { HideForEvent(); journey.Events.Routes.ShowCollection(ShowMenu); });
        Button("设置与操作", ShowSettings);
        Button("退出游戏", Quit);
    }

    public void ConfirmNewJourney(bool ignored = false) => journey.NewJourney();

    public void ShowSettings()
    {
        Panel("设置与操作", "角色自动前进；↑ / W 进入远道，↓ / S 回近道，Tab 换道。\n空格跳跃，Shift 冲刺，C 滑铲，Z 停下，Esc 暂停。\n可用能力随年龄变化。人生途中退出后，下次从幼年重新开始。\n所有数据只在本次运行中有效，退出后全部重置。", 220);
        AddVolume();
        Button("返回", ShowMenu);
    }

    public void ShowIntroduction(LifeStageProfile profile)
    {
        string change = "";
        if (profile.stage == LifeStage.YoungAdult)
            change = "\n\n冲刺离开了。你仍然能跳，也可以停下来等待。";
        if (profile.stage == LifeStage.MiddleAge)
            change = "\n\n二段跳离开了。接下来的路，一次落稳，再迈一步。";
        if (profile.stage == LifeStage.OldAge)
            change = "\n\n脚步慢了，跳跃也变小了。这段路，允许你慢慢走。";
        Panel(profile.title, profile.introduction + change + "\n\n" + profile.Controls, 230);
        Button("重新开始这一程", journey.RestartCurrentStage);
        Button("结束本次人生并返回", journey.ReturnToMenu);
    }

    public void ShowHUD()
    {
        countingDown = false;
        modal.gameObject.SetActive(false);
        ClearChildren(hud);
        hudRoot.gameObject.SetActive(true);
        if (fearShade == null)
        {
            fearShade = FullRect("Mind atmosphere", hudRoot).gameObject.AddComponent<Image>();
            fearShade.transform.SetAsFirstSibling();
        }
        fearShade.color = Color.clear;
        fearShade.raycastTarget = false;
        var top = Rect("Header", hud, new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(1240, 94));
        top.gameObject.AddComponent<Image>().color = ink;
        stageLabel = FixedText(top, "Stage", new Vector2(0, 1), new Vector2(18, -14), new Vector2(700, 35), 25);
        progressLabel = FixedText(top, "Progress", new Vector2(1, 1), new Vector2(-150, -20), new Vector2(370, 30), 20);
        progressLabel.rectTransform.anchoredPosition = new Vector2(-150, -48);
        progressLabel.alignment = TextAnchor.MiddleRight;
        var bar = Rect("Progress track", top, new Vector2(0.5f, 0), new Vector2(0, 13), new Vector2(1200, 5));
        bar.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.15f);
        progressFill = FullRect("Progress fill", bar).gameObject.AddComponent<Image>();
        progressFill.color = paper;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = 0;
        var pause = FixedButton(top, "暂停", new Vector2(1, 1), new Vector2(-12, -12), new Vector2(110, 42), journey.TogglePause);
        pause.navigation = new Navigation
        {
            mode = Navigation.Mode.None
        };
        demonLabel = FixedText(hud, "Demon", new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(850, 36), 22);
        demonLabel.alignment = TextAnchor.MiddleCenter;
        messageLabel = FixedText(hud, "Memory text", new Vector2(0.5f, 1), new Vector2(0, -218), new Vector2(1160, 52), 23);
        messageLabel.alignment = TextAnchor.MiddleCenter;
        hazardLabel = FixedText(hud, "Hazard warning", new Vector2(0.5f, 1), new Vector2(0, -172), new Vector2(1160, 28), 23);
        hazardLabel.alignment = TextAnchor.MiddleCenter;
        var controls = Rect("Touch controls", hud, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(740, 56));
        var row = controls.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 14;
        row.childForceExpandWidth = true;
        row.childForceExpandHeight = true;
        AddHold(controls, "停下 · Z", value => PlayerController.Instance?.SetTouchStop(value));
        if (PlayerController.Instance != null ? PlayerController.Instance.CanJump : journey.Profile.CanJump)
            AddButton(controls, "跳跃 · 空格", () => PlayerController.Instance?.RequestJump(), 50);
        if (PlayerController.Instance != null ? PlayerController.Instance.CanSprint : journey.Profile.canSprint)
            AddHold(controls, "冲刺 · Shift", value => PlayerController.Instance?.SetTouchSprint(value));
        if (PlayerController.Instance != null ? PlayerController.Instance.CanSlide : journey.Profile.canSlide)
            AddHold(controls, "滑铲 · C", value => PlayerController.Instance?.SetTouchSlide(value));
        AddButton(controls, "换道 · Tab", () => PlayerController.Instance?.ToggleLane(), 50);
        controls.gameObject.SetActive(Application.isMobilePlatform || journey.Settings.showTouchControls);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        AdaptLayout();
    }

    public void ShowDeath(string text)
    {
        Panel("这一生，走到这里了", text + "\n\n人生不能倒带，但可以重活一世。", 160);
        Button("重活一世 · 从幼年期开始", journey.NewJourney);
        Button("返回主界面", journey.ReturnToMenu);
    }

    public void ShowPause()
    {
        countingDown = false;
        Panel("歇一会儿", journey.Profile.title + "    回忆 " + journey.Run.MemoryCount + "/18\n" + journey.Profile.Controls, 100);
        Button("继续走", journey.Resume);
        Button("回看记住的瞬间", () => ShowMemoryPage(journey.StageIndex, ShowPause));
        Button("回看人生抉择", () => ShowEventHistory(0, ShowPause));
        AddVolume();
        Button("结束本次人生并返回", journey.ReturnToMenu);
    }

    public void ShowResumeCountdown()
    {
        if (countingDown)
            return;
        countingDown = true;
        Panel("慢慢来", "准备继续这一程。", 90);
        countdownLabel = Label(content, "3", 60, 100);
    }

    public void SetCountdown(int value)
    {
        if (countdownLabel != null)
            countdownLabel.text = value.ToString();
    }

    public void ShowTransition(LifeStageProfile previous, LifeStageProfile next)
    {
        Panel(previous.title + " → " + next.title, previous.departureText + "\n\n" + next.introduction, 220);
        Button("走向" + next.title, journey.NextStage);
        Button("结束本次人生并返回", journey.ReturnToMenu);
    }

    public void ShowEnding()
    {
        Panel("这一生，已经走过", journey.Settings.endingText + "\n\n记住的瞬间：" + journey.Run.MemoryCount + "/18", 240);
        Button("回看这一生", () => ShowMemoryPage(0, ShowEnding));
        Button("这一生的选择", () => ShowEventHistory(0, ShowEnding));
        Button("重活一世", () => ConfirmNewJourney(false));
        Button("回到起点", journey.ReturnToMenu);
    }

    public void ShowEventHistory(int index, Action back)
    {
        var records = journey.Run?.lifeEvents?.choices;
        if (records == null || records.Count == 0)
        {
            Panel("人生抉择", "还没有记下的选择。走进人生事件点，留下你的回答。", 160);
            Button("返回", back);
            return;
        }
        index = Mathf.Clamp(index, 0, records.Count - 1);
        var item = records[index];
        Panel("人生抉择 " + (index + 1) + "/" + records.Count + " · " + item.title,
            item.prompt + "\n\n你的回答：" + item.answer + "\n经历：" + item.traitName
            + "\n" + item.plannedEffect + "\n\n选择与阶段效果已记录。", 290);
        int current = index;
        if (index > 0) Button("上一个选择", () => ShowEventHistory(current - 1, back));
        if (index + 1 < records.Count) Button("下一个选择", () => ShowEventHistory(current + 1, back));
        Button("返回", back);
    }

    void ShowMemoryPage(int stage, Action back)
    {
        var run = journey.Run;
        var profile = journey.Settings.stages[stage];
        var text = new StringBuilder();
        for (int i = 0; i < 3; i++)
            text.AppendLine(run != null && run.HasMemory(stage, i) ? profile.memories[i] : "—— 还有一个瞬间，留在那段路上。 ——").AppendLine();
        Panel(profile.title + " · 回忆", text.ToString(), 230);
        if (stage > 0)
            Button("上一程", () => ShowMemoryPage(stage - 1, back));
        if (stage < 5)
            Button("下一程", () => ShowMemoryPage(stage + 1, back));
        Button("返回", back);
    }

    public void ShowLoading()
    {
        Panel("正在走向下一程", "请稍候……", 130);
    }

    public bool IsShowingDialog => (modal != null && modal.gameObject.activeSelf)
        || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult;

    public void HideModal()
    {
        countingDown = false;
        modal.gameObject.SetActive(false);
    }

    public void HideForEvent()
    {
        HideModal();
        hudRoot.gameObject.SetActive(false);
    }

    public void Notify(string text, float seconds)
    {
        if (messageLabel != null)
            messageLabel.text = text;
        messageUntil = Time.unscaledTime + seconds;
    }

    public void SetHazardHint(string text, float seconds)
    {
        if (hazardLabel != null)
            hazardLabel.text = text;
        hazardUntil = Time.unscaledTime + seconds;
    }

    public void ClearHeldInput()
    {
        PlayerController.Instance?.ClearInput();
    }

    void RestorePanel()
    {
        switch (journey.State)
        {
            case JourneyState.Dead:
                ShowDeath(journey.Profile.deathText);
                break;
            case JourneyState.Paused:
                ShowPause();
                break;
            case JourneyState.Ending:
                ShowEnding();
                break;
            default:
                ShowMenu();
                break;
        }
    }

    void AdaptLayout()
    {
        if (canvas == null) return;
        float width = Mathf.Max(320, hud.rect.width - 32);
        if (content != null) content.sizeDelta = new Vector2(Mathf.Min(820, dialogSafeArea.rect.width - 32), Mathf.Min(650, dialogSafeArea.rect.height - 24));
        if (hud == null || !hudRoot.gameObject.activeSelf) return;
        foreach (RectTransform child in hud)
        {
            float desired = child.name == "Header" ? 1240 : child.name == "Touch controls" ? 1000 : child.name == "Demon" ? 850 : 1160;
            if (child.name == "Mind atmosphere") continue;
            child.sizeDelta = new Vector2(Mathf.Min(desired, width), child.sizeDelta.y);
        }
        if (stageLabel != null) stageLabel.rectTransform.sizeDelta = new Vector2(Mathf.Min(700, width - 150), 35);
        var header = hud.Find("Header") as RectTransform;
        var bar = header != null ? header.Find("Progress track") as RectTransform : null;
        if (bar != null) bar.sizeDelta = new Vector2(header.rect.width - 40, 5);
    }

    void Panel(string title, string body, float bodyHeight)
    {
        ClearHeldInput();
        EnsureEventSystem();
        AdaptLayout();
        hudRoot.gameObject.SetActive(false);
        modal.gameObject.SetActive(true);
        ClearChildren(content);
        Label(content, title, 34, 56);
        Label(content, body, 23, bodyHeight);
    }

    void Button(string text, Action action)
    {
        AddButton(content, text, action, 46);
    }

    UnityEngine.UI.Button AddButton(Transform parent, string text, Action action, float height)
    {
        var root = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(UnityEngine.UI.Button), typeof(LayoutElement));
        root.transform.SetParent(parent, false);
        root.GetComponent<LayoutElement>().preferredHeight = height;
        root.GetComponent<Image>().color = new Color(0.24f, 0.25f, 0.25f, 0.96f);
        var button = root.GetComponent<UnityEngine.UI.Button>();
        button.onClick.AddListener(() => action());
        var label = FullRect("Label", root.GetComponent<RectTransform>()).gameObject.AddComponent<Text>();
        ConfigureText(label, text, 22);
        label.alignment = TextAnchor.MiddleCenter;
        if (parent == content && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            EventSystem.current.SetSelectedGameObject(root);
        return button;
    }

    void AddHold(Transform parent, string text, Action<bool> action)
    {
        var button = AddButton(parent, text, () =>
        {
        }, 50);
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.None
        };
        button.gameObject.AddComponent<JourneyHoldButton>().onHeld = action;
    }

    void AddVolume()
    {
        Label(content, "声音", 20, 26);
        var root = new GameObject("Volume", typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
        root.transform.SetParent(content, false);
        root.GetComponent<LayoutElement>().preferredHeight = 30;
        root.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 1);
        var handle = Rect("Handle", root.GetComponent<RectTransform>(), new Vector2(0, 0.5f), Vector2.zero, new Vector2(22, 30));
        handle.gameObject.AddComponent<Image>().color = paper;
        var slider = root.GetComponent<Slider>();
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = Volume;
        slider.onValueChanged.AddListener(value =>
        {
            Volume = value;
            AudioListener.volume = value;
            if (Camera.main != null)
                Camera.main.GetComponent<JourneyPresentation>()?.SetMasterVolume(value);
        });
    }

    Text Label(Transform parent, string value, int size, float height)
    {
        var root = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        root.transform.SetParent(parent, false);
        root.GetComponent<LayoutElement>().preferredHeight = height;
        var label = root.GetComponent<Text>();
        ConfigureText(label, value, size);
        label.alignment = TextAnchor.MiddleCenter;
        return label;
    }

    Text FixedText(RectTransform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
    {
        var label = Rect(name, parent, anchor, offset, size).gameObject.AddComponent<Text>();
        ConfigureText(label, "", fontSize);
        return label;
    }

    UnityEngine.UI.Button FixedButton(RectTransform parent, string text, Vector2 anchor, Vector2 offset, Vector2 size, Action action)
    {
        var button = AddButton(parent, text, action, size.y);
        var rect = button.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        return button;
    }

    void ConfigureText(Text label, string value, int size)
    {
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = paper;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        var shadow = label.GetComponent<Shadow>();
        if (shadow == null) shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.1f, 0.07f, 0.04f, 0.85f);
        shadow.effectDistance = new Vector2(1, -1);
    }

    static RectTransform FullRect(string name, RectTransform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static RectTransform Rect(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        return rect;
    }

    static void ClearChildren(Transform parent)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current == null)
            new GameObject("Journey EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    void Quit()
    {
        Application.Quit();
    }
}

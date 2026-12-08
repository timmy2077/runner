using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

// Loads authored screen prefabs; never creates or rearranges visual UI at runtime.
public class JourneyUI : MonoBehaviour
{
    public float Volume { get; private set; } = 0.8f;
    public float MusicVolume { get; private set; } = .8f;
    public float EffectsVolume { get; private set; } = .8f;
    public JourneyScreenView CurrentView { get; private set; }
    public JourneyScreenView HUDView => GetView(JourneyScreenId.GameHUD);
    public JourneyControlTutorialView ControlTutorial => HUDView != null ? HUDView.GetComponent<JourneyControlTutorialView>() : null;
    public bool BeginControlTutorial(JourneyTutorialAction action) => ControlTutorial != null && ControlTutorial.Begin(action);
    readonly Dictionary<JourneyScreenId, JourneyScreenView> views = new Dictionary<JourneyScreenId, JourneyScreenView>();
    LifeJourneySession journey;
    Action onBack;
    Action settingsReturn;
    CanvasGroup settingsBackdrop;
    bool backdropInteractable, backdropBlocksRaycasts;
    int memoryStage, historyIndex;
    float messageUntil, hazardUntil;
    bool countingDown;
    public JourneyBossWarningView BossWarningView { get; private set; }
    JourneyStageSkillButtonView routeSkill;
    float audibleVolume = 0.8f;

    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        var assets = JourneyUIPrefabs.Load();
        if (assets == null) { Debug.LogError("Missing Assets/Resources/JourneyUIPrefabs.asset", this); return; }
        foreach (JourneyScreenId id in Enum.GetValues(typeof(JourneyScreenId)))
        {
            if (id == JourneyScreenId.FlashcardCollection) continue;
            var prefab = assets.Find(id);
            if (prefab == null) { Debug.LogError("Missing UI prefab: " + id, assets); continue; }
            var view = Instantiate(prefab, transform, false);
            view.name = prefab.name;
            views.Add(id, view);
            foreach (var binding in view.actions)
            {
                var action = binding.action;
                if (binding.hold != null) binding.hold.onHeld = held => Hold(action, held);
                else if (binding.button != null) binding.button.onClick.AddListener(() => Invoke(action));
            }
            if (view.volume != null) view.volume.onValueChanged.AddListener(SetVolume);
            view.GetComponent<JourneySettingsView>()?.Initialize(this);
            view.gameObject.SetActive(false);
        }
        AudioListener.volume = Volume;
        if (assets.bossWarning != null)
        {
            BossWarningView = Instantiate(assets.bossWarning, transform, false);
            BossWarningView.name = assets.bossWarning.name;
            BossWarningView.Show(false);
        }
    }
    public void ShowBossWarning(bool visible) { if (BossWarningView != null) BossWarningView.Show(visible); }

    public JourneyScreenView GetView(JourneyScreenId id) => views.TryGetValue(id, out var view) ? view : null;

    JourneyScreenView Open(JourneyScreenId id, JourneyScreenView backdrop = null)
    {
        if (id != JourneyScreenId.GameHUD && id != JourneyScreenId.PausePanel && id != JourneyScreenId.ResumeCountdown)
            ShowBossWarning(false);
        ClearHeldInput();
        EnsureEventSystem();
        ReleaseSettingsBackdrop();
        foreach (var view in views.Values)
            if (view != backdrop) view.gameObject.SetActive(false);
        if (backdrop != null)
        {
            settingsBackdrop = backdrop.GetComponent<CanvasGroup>();
            if (settingsBackdrop != null)
            {
                backdropInteractable = settingsBackdrop.interactable;
                backdropBlocksRaycasts = settingsBackdrop.blocksRaycasts;
                settingsBackdrop.interactable = false;
                settingsBackdrop.blocksRaycasts = false;
            }
        }
        CurrentView = GetView(id);
        countingDown = id == JourneyScreenId.ResumeCountdown;
        if (CurrentView == null) throw new InvalidOperationException("UI prefab is not configured: " + id);
        CurrentView.gameObject.SetActive(true);
        if (id == JourneyScreenId.SettingsPanel || id == JourneyScreenId.MemoryPanel || id == JourneyScreenId.ChoiceHistoryPanel)
            JourneyAudio.Play("UI_Open");
        if (CurrentView.aboutPanel != null) CurrentView.aboutPanel.SetActive(false);
        RefreshSoundIcon();
        if (CurrentView.volume != null) CurrentView.volume.SetValueWithoutNotify(Volume);
        if (CurrentView.bodyScroll != null)
        {
            CurrentView.bodyScroll.StopMovement();
            CurrentView.bodyScroll.verticalNormalizedPosition = 1;
        }
        return CurrentView;
    }

    void Update()
    {
        var hud = HUDView;
        if (journey == null || hud == null || !hud.gameObject.activeSelf) return;
        RefreshRouteSkill();
        if (journey.Profile != null && hud.stage != null)
            hud.stage.text = journey.Profile.title + (journey.IsTestRun ? "    测试人生" : "") + "    "
                + (PlayerController.Instance != null && PlayerController.Instance.LaneIndex == 1 ? "远道" : "近道")
                + (PlayerController.Instance != null && PlayerController.Instance.DebugAllSkillsUnlocked ? "    全技能测试" : "");
        string distance = journey.Course != null ? "   " + journey.Course.TravelledDistance.ToString("0.#") + " / " + journey.Course.TotalDistance.ToString("0.#") + " 米" : "";
        if (hud.progress != null) hud.progress.text = Mathf.FloorToInt(journey.Progress * 100) + "%" + distance + "   ·   回忆 " + (journey.Run != null ? journey.Run.MemoryCount : 0) + "/18";
        if (hud.progressFill != null) hud.progressFill.fillAmount = journey.Progress;
        if (hud.notification != null) hud.notification.gameObject.SetActive(Time.unscaledTime < messageUntil);
        if (hud.hazard != null) hud.hazard.gameObject.SetActive(Time.unscaledTime < hazardUntil && journey.IsPlaying);
        if (hud.demon != null) hud.demon.text = journey.EncounterActive && journey.Boss != null ? "心魔 · " + journey.Boss.Definition.title + "    " + journey.Boss.Status : "";
        bool fear = journey.EncounterActive && (journey.Profile.demon == MindDemon.Fear || journey.Profile.demon == MindDemon.Confusion);
        if (hud.fearShade != null) hud.fearShade.gameObject.SetActive(fear);
        hud.GetComponent<JourneyLevelHUDView>()?.Refresh(journey);
    }

    public void ShowMenu() => Open(JourneyScreenId.MainMenu);
    public void ConfirmNewJourney(bool ignored = false) => journey.NewJourney();
    public void ShowSettings()
    {
        if (CurrentView != null && CurrentView.screen == JourneyScreenId.SettingsPanel) return;
        var backdrop = CurrentView != null && CurrentView.screen == JourneyScreenId.MainMenu ? CurrentView : null;
        if (journey != null && journey.State == JourneyState.Playing)
        {
            journey.TogglePause();
            settingsReturn = journey.Resume;
        }
        else if (CurrentView != null && CurrentView.screen == JourneyScreenId.PausePanel) settingsReturn = ShowPause;
        else settingsReturn = ShowMenu;
        Open(JourneyScreenId.SettingsPanel, backdrop);
    }
    void ReleaseSettingsBackdrop()
    {
        if (settingsBackdrop == null) return;
        settingsBackdrop.interactable = backdropInteractable;
        settingsBackdrop.blocksRaycasts = backdropBlocksRaycasts;
        settingsBackdrop.gameObject.SetActive(false);
        settingsBackdrop = null;
    }
    void CloseSettings()
    {
        JourneyAudio.Play("UI_Close");
        var callback = settingsReturn ?? ShowMenu;
        settingsReturn = null;
        callback();
    }

    public void ShowIntroduction(LifeStageProfile profile, Action completed = null)
    {
        string change = "";
        if (profile.stage == LifeStage.YoungAdult) change = "\n\n冲刺离开了。你仍然能跳，也可以停下来等待。";
        if (profile.stage == LifeStage.MiddleAge) change = "\n\n二段跳离开了。接下来的路，一次落稳，再迈一步。";
        if (profile.stage == LifeStage.OldAge) change = "\n\n脚步慢了，跳跃也变小了。这段路，允许你慢慢走。";
        var view = Open(JourneyScreenId.StageIntroduction);
        var start = view.Find(JourneyUIAction.RestartStage)?.button;
        if (start != null) start.gameObject.SetActive(true);
        view.title.text = profile.title;
        view.body.text = profile.introduction + change;
        var presenter = view.GetComponent<JourneyStageIntroductionView>();
        if (presenter == null)
        {
            presenter = view.gameObject.AddComponent<JourneyStageIntroductionView>();
            if (presenter.animator == null) presenter.animator = view.GetComponent<Animator>();
        }
        presenter.Present(completed);
    }

    public bool IsOpeningIntroduction => CurrentView != null
        && CurrentView.screen == JourneyScreenId.FirstJourneyIntroduction
        && CurrentView.GetComponent<JourneyFirstIntroductionView>()?.IsPresenting == true;
    public bool IsStageIntroductionPresenting => CurrentView != null
        && CurrentView.screen == JourneyScreenId.StageIntroduction
        && CurrentView.GetComponent<JourneyStageIntroductionView>()?.IsPresenting == true;
    public bool RepeatFirstIntroduction => GetView(JourneyScreenId.FirstJourneyIntroduction)
        ?.GetComponent<JourneyFirstIntroductionView>()?.playOnEveryNewLife == true;

    public bool HasStageIntroductionStartButton
    {
        get
        {
            var button = GetView(JourneyScreenId.StageIntroduction)?.Find(JourneyUIAction.RestartStage)?.button;
            return button != null && button.isActiveAndEnabled;
        }
    }

    public void ShowFirstIntroduction(Action completed)
    {
        var opening = GetView(JourneyScreenId.FirstJourneyIntroduction)?.GetComponent<JourneyFirstIntroductionView>();
        if (opening == null) { completed?.Invoke(); return; }
        Open(JourneyScreenId.FirstJourneyIntroduction);
        opening.Play(completed);
    }

    public bool IsBirthSequence => CurrentView != null && CurrentView.gameObject.activeSelf
        && (CurrentView.screen == JourneyScreenId.NamingPanel || CurrentView.screen == JourneyScreenId.WelcomeLetterPanel);

    public bool IsBirthSequencePresenting => IsBirthSequence &&
        ((CurrentView.GetComponent<JourneyNamingView>()?.IsPresenting ?? false)
        || (CurrentView.GetComponent<JourneyWelcomeLetterView>()?.IsPresenting ?? false));

    public void ShowNaming(Action<string> confirmed)
    {
        Open(JourneyScreenId.NamingPanel).GetComponent<JourneyNamingView>().Present(confirmed);
    }

    public void ShowWelcomeLetter(string playerName, Action completed)
    {
        Open(JourneyScreenId.WelcomeLetterPanel).GetComponent<JourneyWelcomeLetterView>().Present(playerName, completed);
    }

    public void ShowHUD()
    {
        var view = Open(JourneyScreenId.GameHUD);
        if (view.fearShade != null) view.fearShade.gameObject.SetActive(false);
        var player = PlayerController.Instance;
        SetActionVisible(view, JourneyUIAction.Jump, player != null ? player.EffectiveJumpForce > 0 : journey.Profile.CanJump);
        SetActionVisible(view, JourneyUIAction.Sprint, player != null ? player.CanSprint : journey.Profile.canSprint);
        SetActionVisible(view, JourneyUIAction.Slide, player != null ? player.HasSlideAbility : journey.Profile.canSlide);
        if (view.touchControls != null) view.touchControls.SetActive(Application.isMobilePlatform || journey.Settings.showTouchControls);
        RefreshRouteSkill();
        ControlTutorial?.RefreshPresentation();
        view.GetComponent<JourneyLevelHUDView>()?.Refresh(journey);
    }

    public void RefreshRouteSkill()
    {
        if (routeSkill == null && HUDView != null)
            routeSkill = HUDView.GetComponentInChildren<JourneyStageSkillButtonView>(true);
        if (routeSkill != null) routeSkill.Refresh();
    }

    public void ShowDeath(string text)
    {
        var view = Open(JourneyScreenId.DeathPanel);
        view.body.text = text;
        if (view.stage != null) view.stage.text = journey != null && journey.Profile != null ? journey.Profile.title : "";
    }

    public void ShowPause()
    {
        var view = Open(JourneyScreenId.PausePanel);
        view.body.text = journey.Profile.title + "    回忆 " + journey.Run.MemoryCount + "/18\n" + journey.Profile.Controls;
        view.GetComponent<JourneyStageProgressView>()?.Refresh(journey, false);
    }

    public void ShowResumeCountdown()
    {
        if (countingDown) return;
        Open(JourneyScreenId.ResumeCountdown).countdown.text = "3";
    }

    public void SetCountdown(int value)
    {
        JourneyAudio.Play("Countdown_Tick");
        var view = GetView(JourneyScreenId.ResumeCountdown);
        if (view != null) view.countdown.text = value.ToString();
    }

    public void ShowTransition(LifeStageProfile previous, LifeStageProfile next)
    {
        var view = Open(JourneyScreenId.StageTransition);
        view.title.text = previous.title + " → " + next.title;
        view.body.text = previous.departureText + "\n\n" + next.introduction;
        view.Find(JourneyUIAction.NextStage).caption.text = "走向" + next.title;
        view.GetComponent<JourneyStageProgressView>()?.Refresh(journey, true);
        view.GetComponent<JourneyStageIntroductionView>()?.Present(journey.NextStage);
    }

    public void ShowEnding()
    {
        var view = Open(JourneyScreenId.StageIntroduction);
        view.title.text = journey.Settings.endingTitle;
        view.body.text = journey.Settings.endingText;
        var start = view.Find(JourneyUIAction.RestartStage)?.button;
        if (start != null) start.gameObject.SetActive(false);
        view.GetComponent<JourneyStageIntroductionView>()?.Present(null);
    }

    public void ShowEventHistory(int index, Action back)
    {
        onBack = back;
        var view = Open(JourneyScreenId.ChoiceHistoryPanel);
        var records = journey.Run?.lifeEvents?.choices;
        bool hasRecords = records != null && records.Count > 0;
        historyIndex = hasRecords ? Mathf.Clamp(index, 0, records.Count - 1) : 0;
        SetActionVisible(view, JourneyUIAction.Previous, hasRecords && historyIndex > 0);
        SetActionVisible(view, JourneyUIAction.Next, hasRecords && historyIndex + 1 < records.Count);
        if (!hasRecords)
        {
            view.title.text = "人生抉择";
            view.body.text = "还没有记下的选择。走进人生事件点，留下你的回答。";
            return;
        }
        var item = records[historyIndex];
        view.title.text = "人生抉择 " + (historyIndex + 1) + "/" + records.Count + " · " + item.title;
        view.body.text = item.prompt + "\n\n你的回答：" + item.answer + "\n经历：" + item.traitName
            + "\n" + item.plannedEffect + "\n\n选择与阶段效果已记录。";
    }

    void ShowMemoryPage(int stage, Action back)
    {
        onBack = back;
        memoryStage = Mathf.Clamp(stage, 0, journey.Settings.stages.Length - 1);
        var profile = journey.Settings.stages[memoryStage];
        var text = new StringBuilder();
        for (int i = 0; i < 3; i++)
            text.AppendLine(journey.Run != null && journey.Run.HasMemory(memoryStage, i) ? profile.memories[i] : "—— 还有一个瞬间，留在那段路上。 ——").AppendLine();
        var view = Open(JourneyScreenId.MemoryPanel);
        view.title.text = profile.title + " · 回忆";
        view.body.text = text.ToString();
        SetActionVisible(view, JourneyUIAction.Previous, memoryStage > 0);
        SetActionVisible(view, JourneyUIAction.Next, memoryStage + 1 < journey.Settings.stages.Length);
    }

    public void ShowLoading()
    {
        Open(JourneyScreenId.LoadingPanel);
        SetLoadingProgress(0);
    }

    public float LoadingDuration => GetView(JourneyScreenId.LoadingPanel)?.GetComponent<JourneyLoadingView>()?.Duration ?? 2f;

    public void SetLoadingProgress(float progress)
    {
        var view = GetView(JourneyScreenId.LoadingPanel);
        if (view != null && view.progressFill != null) view.progressFill.fillAmount = Mathf.Clamp01(progress);
    }
    public bool IsShowingDialog => (CurrentView != null && CurrentView.screen != JourneyScreenId.GameHUD && CurrentView.gameObject.activeSelf)
        || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult;

    public void HideModal()
    {
        ReleaseSettingsBackdrop();
        countingDown = false;
        if (CurrentView != null && CurrentView.screen != JourneyScreenId.GameHUD)
        {
            CurrentView.gameObject.SetActive(false);
            CurrentView = null;
        }
    }

    public void HideForEvent()
    {
        ReleaseSettingsBackdrop();
        countingDown = false;
        foreach (var view in views.Values) view.gameObject.SetActive(false);
        CurrentView = null;
        ClearHeldInput();
    }

    public void Notify(string text, float seconds)
    {
        if (HUDView != null && HUDView.notification != null) HUDView.notification.text = text;
        messageUntil = Time.unscaledTime + seconds;
    }

    public void SetHazardHint(string text, float seconds)
    {
        if (HUDView != null && HUDView.hazard != null) HUDView.hazard.text = text;
        hazardUntil = Time.unscaledTime + seconds;
    }

    public void ClearHeldInput() => PlayerController.Instance?.ClearInput();

    void Invoke(JourneyUIAction action)
    {
        if (action == JourneyUIAction.Back || action == JourneyUIAction.ReturnToMenu) JourneyAudio.Play("UI_Back");
        else if (action == JourneyUIAction.About) JourneyAudio.Play("UI_Open");
        else if (action == JourneyUIAction.CloseAbout) JourneyAudio.Play("UI_Close");
        else if (action == JourneyUIAction.Previous || action == JourneyUIAction.Next) JourneyAudio.Play("Book_Page_01");
        // Common button feedback is authored on JourneyButtonClickSound; avoid a second click here.
        switch (action)
        {
            case JourneyUIAction.StartJourney: journey.NewJourney(); break;
            case JourneyUIAction.Collection: HideForEvent(); journey.Events.Routes.ShowCollection(ShowMenu); break;
            case JourneyUIAction.Settings: ShowSettings(); break;
            case JourneyUIAction.About: if (CurrentView.aboutPanel != null) CurrentView.aboutPanel.SetActive(true); break;
            case JourneyUIAction.CloseAbout: if (CurrentView.aboutPanel != null) CurrentView.aboutPanel.SetActive(false); break;
            case JourneyUIAction.ToggleSound: SetVolume(Volume > 0 ? 0 : audibleVolume); break;
            case JourneyUIAction.Quit: Application.Quit(); break;
            case JourneyUIAction.Back: if (CurrentView.screen == JourneyScreenId.SettingsPanel) CloseSettings(); else onBack?.Invoke(); break;
            case JourneyUIAction.RestartStage:
                if (CurrentView != null && CurrentView.screen == JourneyScreenId.StageIntroduction) journey.BeginStage();
                else journey.RestartCurrentStage();
                break;
            case JourneyUIAction.ReturnToMenu: journey.ReturnToMenu(); break;
            case JourneyUIAction.Pause: journey.TogglePause(); break;
            case JourneyUIAction.Resume: journey.Resume(); break;
            case JourneyUIAction.Memories: ShowMemoryPage(CurrentView.screen == JourneyScreenId.EndingPanel ? 0 : journey.StageIndex, CurrentView.screen == JourneyScreenId.EndingPanel ? (Action)ShowEnding : ShowPause); break;
            case JourneyUIAction.History: ShowEventHistory(0, CurrentView.screen == JourneyScreenId.EndingPanel ? (Action)ShowEnding : ShowPause); break;
            case JourneyUIAction.NextStage: journey.NextStage(); break;
            case JourneyUIAction.Previous: Page(-1); break;
            case JourneyUIAction.Next: Page(1); break;
            case JourneyUIAction.Jump: PlayerController.Instance?.RequestJump(); break;
            case JourneyUIAction.Slide: PlayerController.Instance?.RequestSlide(); break;
            case JourneyUIAction.SwitchLane: PlayerController.Instance?.ToggleLane(); break;
        }
    }

    void Page(int direction)
    {
        if (CurrentView.screen == JourneyScreenId.MemoryPanel) ShowMemoryPage(memoryStage + direction, onBack);
        else ShowEventHistory(historyIndex + direction, onBack);
    }

    void Hold(JourneyUIAction action, bool held)
    {
        var player = PlayerController.Instance;
        if (action == JourneyUIAction.Stop) player?.SetTouchStop(held);
        if (action == JourneyUIAction.Sprint) player?.SetTouchSprint(held);
        if (action == JourneyUIAction.Slide) player?.SetTouchSlide(held);
    }

    void SetVolume(float value)
    {
        Volume = Mathf.Clamp01(value);
        if (Volume > 0) audibleVolume = Volume;
        AudioListener.volume = Volume;
        if (Camera.main != null) Camera.main.GetComponent<JourneyPresentation>()?.SetMasterVolume(Volume);
        RefreshSoundIcon();
    }

    public void SetMusicVolume(float value) { MusicVolume = Mathf.Clamp01(value); JourneyAudioChannel.RefreshSources(); }
    public void SetEffectsVolume(float value) { EffectsVolume = Mathf.Clamp01(value); JourneyAudioChannel.RefreshSources(); JourneyAudio.Play("UI_Slider"); }

    void RefreshSoundIcon()
    {
        var menu = GetView(JourneyScreenId.MainMenu);
        if (menu != null && menu.soundIcon != null)
            menu.soundIcon.sprite = Volume > 0 ? menu.soundOnSprite : menu.soundOffSprite;
    }

    static void SetActionVisible(JourneyScreenView view, JourneyUIAction action, bool visible)
    {
        var binding = view.Find(action);
        if (binding != null && binding.button != null) binding.button.gameObject.SetActive(visible);
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current == null) new GameObject("JourneyEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EventSystem.current.SetSelectedGameObject(null);
    }
}

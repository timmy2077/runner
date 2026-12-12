using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class LifeJourneySession : MonoBehaviour
{
    public static LifeJourneySession Instance { get; private set; }
    public LifeJourneySettings Settings { get; private set; }
    public JourneyRunState Run { get; private set; }
    public JourneyState State { get; private set; } = JourneyState.Menu;
    public LifeStageProfile Profile { get; private set; }
    public int StageIndex { get; private set; } = -1;
    public float Progress { get; private set; }
    public float OldAgeRouteProgress => oldAgeFarewell != null
        ? Mathf.Lerp(oldAgeDanmaku.BeforeFarewellProgress, 1, oldAgeFarewell.RouteProgress)
        : oldAgeDanmaku != null ? oldAgeDanmaku.RouteProgress : 0;
    public bool IsStageScene => StageIndex >= 0 && Profile != null;
    public bool IsPlaying => IsStageScene && State == JourneyState.Playing;
    public bool EncounterActive => IsPlaying && Encounter != null && Encounter.IsPresent;
    public JourneyUI UI { get; private set; }
    public LifeEventDirector Events { get; private set; }
    public LifeCourseGenerator Course { get; private set; }
    public JourneyEncounterDirector Encounter { get; private set; }
    public JourneyBossController Boss => Encounter != null ? Encounter.Actor : null;
    public bool EncounterResolved => !IsStageScene || Profile.demon == MindDemon.None || (Run != null && (Run.demonMask & (1 << StageIndex)) != 0);
    // Compatibility entry point for the original player and validation code.
    public bool BossDefeated => EncounterResolved;
    public bool IsStageExiting { get; private set; }
    public bool HasPlayerExitedScreen { get; private set; }
    public float StageExitStartX { get; private set; }
    public float StageExitDistance { get; private set; }
    // Same 1.02 viewport threshold and leftmost visible edge as UpdateStageExit.
    public float ScreenExitRunDistance
    {
        get
        {
            var player = PlayerController.Instance;
            var camera = Camera.main;
            if (player == null || camera == null) return 0;
            float left = player.GetComponent<Collider2D>().bounds.min.x;
            foreach (var renderer in player.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && renderer.gameObject.activeInHierarchy) left = Mathf.Min(left, renderer.bounds.min.x);
            float depth = camera.WorldToViewportPoint(player.transform.position).z;
            float edge = camera.ViewportToWorldPoint(new Vector3(1.02f, .5f, depth)).x;
            return Mathf.Max(0, edge - left);
        }
    }

    float debugProgress;
    public bool IsTestRun { get; private set; }
    int restartStageToBegin = -1;
    bool openingRequested, hasSeenOpening;
    bool startedFromStageScene;
    float deathTimer;
    bool resuming;
    Coroutine resumeCountdown;
    JourneyPresentation presentation;
    JourneyOldAgeDanmaku oldAgeDanmaku;
    JourneyOldAgeFarewell oldAgeFarewell;
    AsyncOperation loading;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null)
            new GameObject("Life Journey").AddComponent<LifeJourneySession>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (Application.isMobilePlatform)
            Application.targetFrameRate = 60;
        Settings = LifeJourneySettings.Load();
        Run = null;
        gameObject.AddComponent<JourneyAudio>();
        var musicRoot = new GameObject("JourneyMusic");
        musicRoot.transform.SetParent(transform, false);
        musicRoot.AddComponent<JourneyMusic>();
        UI = gameObject.AddComponent<JourneyUI>();
        Events = gameObject.AddComponent<LifeEventDirector>();
        oldAgeDanmaku = gameObject.AddComponent<JourneyOldAgeDanmaku>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        gameObject.AddComponent<JourneyDebugTools>();
#endif
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1;
        }
    }

    void Start()
    {
        // Entering Play Mode can restore the initial scene without a Single sceneLoaded event.
        // Initialize that scene before the player and route Start methods run.
        if (Settings != null && State == JourneyState.Menu && !UI.IsShowingDialog)
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || Settings == null)
            return;
        CancelOldAgeFarewell();
        StageIndex = Settings.FindStage(scene.name);
        Events.ClearRuntime();
        Course = null;
        Encounter = null;
        Progress = 0;
        IsStageExiting = HasPlayerExitedScreen = false;
        StageExitStartX = StageExitDistance = 0;
        Profile = IsValidStage(StageIndex) ? Settings.stages[StageIndex] : null;
        JourneyAudioChannel.RefreshSources();
        Events.Routes.ResetForStage();
        if (Profile == null)
        {
            restartStageToBegin = -1;
            Run = null;
            startedFromStageScene = false;
            IsTestRun = false;
            State = JourneyState.Menu;
            Time.timeScale = 1;
            UI.ShowMenu();
            return;
        }

        // Opening a stage directly in the editor starts a fresh session for that stage.
        if (Run == null || Run.stageIndex != StageIndex || Run.finished)
        {
            startedFromStageScene = true;
            IsTestRun = Application.isEditor || Debug.isDebugBuild;
            Run = new JourneyRunState
            {
                stageIndex = StageIndex,
                completedStages = (1 << StageIndex) - 1,
                routeSeed = NewRouteSeed()
            };
        }
        JourneyFlashcardCollection.Unlock("stage_" + StageIndex);
        oldAgeDanmaku?.ResetForStage();
        SetState(JourneyState.Introduction);
        presentation = Camera.main != null ? Camera.main.gameObject.AddComponent<JourneyPresentation>() : null;
        var encounterRoot = new GameObject("Journey Encounters");
        SceneManager.MoveGameObjectToScene(encounterRoot, scene);
        Encounter = encounterRoot.AddComponent<JourneyEncounterDirector>();
        Encounter.Initialize(this);
        // A restart keeps the completed loading frame until the new course is ready.
        bool showOpening = StageIndex == 0 && openingRequested && !startedFromStageScene;
        openingRequested = false;
        if (showOpening)
            UI.ShowFirstIntroduction(() => { hasSeenOpening = true; BeginBirthSequence(); });
        else if (StageIndex == 0 && !startedFromStageScene && string.IsNullOrEmpty(Run.playerName))
            BeginBirthSequence();
        else if (restartStageToBegin != StageIndex) UI.ShowIntroduction(Profile);
    }




    bool IsValidStage(int stage) => Settings != null && stage >= 0 && stage < Settings.stages.Length;
    void Update()
    {
        if (Settings == null)
            return;
        // Wait for course/player Start initialization. An authored introduction with
        // its start controls removed also proceeds here, instead of trapping the run.
        bool introductionHasNoEntry = UI.CurrentView != null && UI.CurrentView.screen == JourneyScreenId.StageIntroduction
            && !UI.HasStageIntroductionStartButton;
        if ((restartStageToBegin == StageIndex || introductionHasNoEntry) && !UI.IsStageIntroductionPresenting
            && State == JourneyState.Introduction && loading == null
            && Course != null && PlayerController.Instance != null && PlayerController.Instance.Profile == Profile)
        {
            restartStageToBegin = -1;
            BeginStage();
        }
        if (IsStageScene && Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
        if (IsPlaying)
        {
            Run.elapsedSeconds += Time.deltaTime;
            if (Course != null)
            {
                Progress = IsStageExiting ? 1 : Course.Progress;
                if (Progress >= 1 && BossDefeated && !IsStageExiting) BeginStageExit();
                if (IsStageExiting) UpdateStageExit();
            }

        }

        if (Profile != null && Profile.stage == LifeStage.OldAge)
            Progress = OldAgeRouteProgress;

        if (State == JourneyState.Ending && Input.GetKeyDown(KeyCode.Escape)) ReturnToMenu();

        if (State == JourneyState.Dying)
        {
            deathTimer += Time.unscaledDeltaTime;
            if (presentation != null)
                presentation.SetDeath(Mathf.Clamp01(deathTimer / Settings.deathFadeSeconds));
            if (deathTimer >= Settings.deathFadeSeconds)
            {
                SetState(JourneyState.Dead);
                UI.ShowDeath(Profile.deathText);
            }
        }
    }

    public static string DemonTitle(MindDemon demon)
    {
        switch (demon)
        {
            case MindDemon.Fear:
                return "恐惧";
            case MindDemon.Anxiety:
                return "焦虑";
            case MindDemon.Confusion:
                return "迷茫";
            case MindDemon.Pressure:
                return "压力";
            case MindDemon.Death:
                return "死亡";
            default:
                return "";
        }
    }

    public void RegisterCourse(LifeCourseGenerator course)
    {
        Course = course;
        if (debugProgress > 0)
        {
            course.SeekProgress(debugProgress);
            debugProgress = 0;
        }
        Progress = course.Progress;
    }

    void SetState(JourneyState state)
    {
        State = state;
        if (state != JourneyState.Paused)
            resuming = false;
        Time.timeScale = state == JourneyState.Playing || state == JourneyState.Menu || state == JourneyState.Loading ? 1 : 0;
        if (state == JourneyState.Playing && UI != null && UI.ControlTutorial != null
            && UI.ControlTutorial.IsWaitingForInput)
            Time.timeScale = 0;
        if (state != JourneyState.Playing && PlayerController.Instance != null)
            PlayerController.Instance.ClearInput();
    }

    public void BeginStage()
    {
        if (State != JourneyState.Introduction || UI.IsBirthSequencePresenting)
            return;
        SetState(JourneyState.Playing);
        UI.ShowHUD();
        if (StageIndex > 0)
        {
            var previous = Settings.stages[StageIndex - 1];
            if ((!previous.CanJump && Profile.CanJump)
                || (!previous.canSprint && Profile.canSprint) || (!previous.canSlide && Profile.canSlide))
                JourneyAudio.Play("Skill_Unlock");
        }
        UI.Notify(Profile.Controls, 7);
    }

    public void NewJourney()
    {
        if (loading != null || UI.IsOpeningIntroduction || UI.IsBirthSequence) return;
        openingRequested = !hasSeenOpening || UI.RepeatFirstIntroduction;
        if (Run != null) JourneyAudio.Play("Rebirth");
        startedFromStageScene = false;
        IsTestRun = false;
        debugProgress = 0;
        restartStageToBegin = -1;
        Run = new JourneyRunState { routeSeed = NewRouteSeed() };
        LoadStage(0);
    }

    // Serialized legacy button adapters always start a new life.
    public void NewJourney(bool ignored) => NewJourney();



    public void RestartCurrentStage()
    {
        if (!IsStageScene || !IsValidStage(StageIndex) || loading != null || State == JourneyState.Loading
            || State == JourneyState.Dying || State == JourneyState.Dead) return;
        int stage = StageIndex;
        restartStageToBegin = stage;
        debugProgress = 0;
        Run = new JourneyRunState { playerName = Run != null ? Run.playerName : "", tutorialUnlockMask = Run != null ? Run.tutorialUnlockMask : 0,
            stageIndex = stage, routeSeed = NewRouteSeed(), completedStages = (1 << stage) - 1 };
        LoadStage(stage);
    }

    void BeginBirthSequence()
    {
        if (State != JourneyState.Introduction || Run == null) return;
        UI.ShowNaming(name =>
        {
            if (State != JourneyState.Introduction || Run == null) return;
            Run.playerName = name;
            JourneyAudio.Play("Name_Confirm");
            UI.ShowWelcomeLetter(name, BeginBirthIntroduction);
        });
    }

    void BeginBirthIntroduction()
    {
        if (State != JourneyState.Introduction || Run == null || Profile == null) return;
        UI.ShowIntroduction(Profile, BeginStage);
    }



    public void DebugPreviewFirstIntroduction()
    {
        if ((!JourneyDebugTools.Available) || loading != null) return;
        hasSeenOpening = false;
        NewJourney();
    }

    public bool DebugEnterStage(int stage, float progress = 0)
    {
        if ((!JourneyDebugTools.Available) || !IsValidStage(stage) || loading != null) return false;
        IsTestRun = true;
        startedFromStageScene = true;
        restartStageToBegin = -1;
        debugProgress = Mathf.Clamp(progress, 0, 0.99f);
        Run = new JourneyRunState { stageIndex = stage, routeSeed = NewRouteSeed(), completedStages = (1 << stage) - 1 };
        LoadStage(stage);
        return true;
    }

    public void CancelStageExitForTesting()
    {
        if (!JourneyDebugTools.Available) return;
        IsStageExiting = HasPlayerExitedScreen = false;
        StageExitStartX = StageExitDistance = 0;
        PlayerController.Instance?.CancelStageExitRun();
        if (Camera.main != null) Camera.main.GetComponent<CameraFollow>()?.ReleaseStageExit();
    }

    public void Die()
    {
        if (!IsPlaying)
            return;
        Run.deaths++;
        JourneyAudio.Play("Death");
        Encounter?.CancelAttacks();
        deathTimer = 0;
        SetState(JourneyState.Dying);
        if (PlayerController.Instance != null)
            PlayerController.Instance.FreezeBody();
        UI.HideModal();
        UI.Notify("", 0);
    }

    public void TogglePause()
    {
        if (State == JourneyState.Playing)
        {
            JourneyAudio.Play("UI_Pause");
            SetState(JourneyState.Paused);
            UI.ShowPause();
        }
        else if (State == JourneyState.Paused)
            Resume();
    }

    public void Resume()
    {
        if (State != JourneyState.Paused || resuming)
            return;
        resuming = true;
        JourneyAudio.Play("UI_Resume");
        UI.ShowResumeCountdown();
        resumeCountdown = StartCoroutine(ResumeCountdown(3));
    }

    IEnumerator ResumeCountdown(int seconds)
    {
        for (int i = seconds; i > 0; i--)
        {
            UI.SetCountdown(i);
            yield return new WaitForSecondsRealtime(1);
            if (State != JourneyState.Paused)
                yield break;
        }

        resumeCountdown = null;
        SetState(JourneyState.Playing);
        JourneyAudio.Play("Countdown_Go");
        UI.ShowHUD();
    }

    public void SetEventState(JourneyState state)
    {
        if (state != JourneyState.EventChoice && state != JourneyState.EventResult) return;
        SetState(state);
        UI.HideForEvent();
        UI.ClearHeldInput();
    }

    public void ResumeAfterEvent()
    {
        if (State != JourneyState.EventChoice && State != JourneyState.EventResult && State != JourneyState.Paused) return;
        CancelResumeCountdown();
        UI.ClearHeldInput();
        SetState(JourneyState.Playing);
        UI.ShowHUD();
    }

    public void PauseAfterEventPreview()
    {
        SetState(JourneyState.Paused);
        UI.ShowPause();
    }




    public void CompleteStage()
    {
        if (!IsPlaying || !BossDefeated || !HasPlayerExitedScreen)
            return;
        Run.completedStages |= 1 << StageIndex;
        JourneyAudio.Play("Stage_Complete");
        if (StageIndex == Settings.stages.Length - 1)
        {
            Run.finished = true;
            SetState(JourneyState.Ending);
            UI.ShowEnding();
        }
        else
        {
            Run.stageIndex = StageIndex + 1;
            SetState(JourneyState.Transition);
            UI.ShowTransition(Profile, Settings.stages[StageIndex + 1]);
        }
    }

    public void BeginStageExit()
    {
        if (oldAgeDanmaku != null && oldAgeDanmaku.ControlsEnding) return;
        if (!IsPlaying || IsStageExiting || !BossDefeated) return;
        StageExitStartX = PlayerController.Instance != null ? PlayerController.Instance.transform.position.x : 0;
        StageExitDistance = ScreenExitRunDistance;
        IsStageExiting = true;
        Progress = 1;
        Encounter?.CancelAttacks();
        UI.ShowBossWarning(false);
        PlayerController.Instance?.BeginStageExitRun();
        if (Camera.main != null) Camera.main.GetComponent<CameraFollow>()?.LockForStageExit();
    }

    public void BeginOldAgeReflectionInput()
    {
        if (!IsPlaying || Profile.stage != LifeStage.OldAge) return;
        UI.ClearHeldInput();
        SetState(JourneyState.ReflectionInput);
    }

    public void ResumeOldAgeReflection()
    {
        if (State != JourneyState.ReflectionInput) return;
        UI.ClearHeldInput();
        SetState(JourneyState.Playing);
    }

    public void FinishOldAgeReflection()
    {
        if (!IsPlaying || Profile.stage != LifeStage.OldAge || Run == null) return;
        var prefab = Resources.Load<JourneyOldAgeFarewell>("JourneyUI/OldAge/OldAgeFarewell");
        if (prefab == null)
        {
            Debug.LogError("缺少老年期墓碑离场预制体。", this);
            return;
        }
        Encounter?.CancelAttacks();
        SetState(JourneyState.Farewell);
        UI.ShowFarewellHUD();
        oldAgeFarewell = Instantiate(prefab, transform);
        oldAgeFarewell.Begin(PlayerController.Instance, CompleteOldAgeFarewell);
    }

    void CompleteOldAgeFarewell()
    {
        if (State != JourneyState.Farewell || Run == null) return;
        Run.completedStages |= 1 << StageIndex;
        Run.finished = true;
        UI.ClearHeldInput();
        PlayerController.Instance?.FreezeBody();
        SetState(JourneyState.Ending);
        UI.ShowEnding();
    }

    void CancelOldAgeFarewell()
    {
        if (oldAgeFarewell == null) return;
        oldAgeFarewell.Cancel();
        Destroy(oldAgeFarewell.gameObject);
        oldAgeFarewell = null;
    }

    void UpdateStageExit()
    {
        var player = PlayerController.Instance;
        var camera = Camera.main;
        if (player == null || camera == null) return;
        // Wait until the entire drawn character has left the frozen camera.
        var bounds = player.GetComponent<Collider2D>().bounds;
        float left = bounds.min.x;
        foreach (var renderer in player.GetComponentsInChildren<SpriteRenderer>())
            if (renderer.enabled && renderer.gameObject.activeInHierarchy) left = Mathf.Min(left, renderer.bounds.min.x);
        if (camera.WorldToViewportPoint(new Vector3(left, player.transform.position.y, 0)).x <= 1.02f) return;
        HasPlayerExitedScreen = true;
        player.FreezeBody();
        // Once offscreen, do not expose the departed character under a translucent
        // ending panel or after a window aspect change.
        player.gameObject.SetActive(false);
        CompleteStage();
    }



    public void DefeatBoss()
    {
        if (Encounter != null)
            Encounter.Resolve();
    }

    public void RecordEncounterResolution(string text)
    {
        if (!IsPlaying || EncounterResolved || Encounter == null || !Encounter.IsResolved)
            return;
        Run.demonMask |= 1 << StageIndex;
        JourneyFlashcardCollection.Unlock("boss_" + StageIndex);
        UI.Notify(text, 5);
    }

    static int NewRouteSeed()
    {
        int seed = System.Guid.NewGuid().GetHashCode();
        return seed == 0 ? 1 : seed;
    }

    public void NextStage()
    {
        if (State == JourneyState.Transition)
        {
            JourneyAudio.Play("Stage_Transition");
            LoadStage(Run.stageIndex);
        }
    }

    public void ReturnToMenu()
    {
        if (loading != null)
            return;
        CancelOldAgeFarewell();
        CancelResumeCountdown();
        Events.ClearRuntime();
        Run = null;
        UI.ClearHeldInput();
        SetState(JourneyState.Loading);
        UI.ShowLoading();
        StartCoroutine(LoadScene("GameStart"));
    }

    void LoadStage(int stage)
    {
        if (!IsValidStage(stage) || loading != null)
            return;
        CancelOldAgeFarewell();
        CancelResumeCountdown();
        Run.stageIndex = stage;
        UI.ClearHeldInput();
        SetState(JourneyState.Loading);
        UI.ShowLoading();
        StartCoroutine(LoadScene(Settings.stages[stage].sceneName));
    }

    void CancelResumeCountdown()
    {
        if (resumeCountdown != null) StopCoroutine(resumeCountdown);
        resumeCountdown = null;
        resuming = false;
    }

    IEnumerator LoadScene(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("Campaign scene is missing from Build Settings: " + scene);
            SetState(JourneyState.Menu);
            UI.ShowMenu();
            UI.Notify("无法载入这一程，请检查场景配置。", 8);
            yield break;
        }

        loading = SceneManager.LoadSceneAsync(scene);
        loading.allowSceneActivation = false;
        float started = Time.unscaledTime;
        float duration = UI.LoadingDuration;
        while (loading.progress < 0.9f || Time.unscaledTime - started < duration)
        {
            // Fast disks still show two seconds of animation. Slow disks never activate an unfinished scene.
            float timedProgress = Mathf.Clamp01((Time.unscaledTime - started) / duration);
            UI.SetLoadingProgress(Mathf.Min(timedProgress, loading.progress >= .9f ? 1 : .99f));
            yield return null;
        }
        UI.SetLoadingProgress(1);
        // Render the completed bar before activating the destination scene.
        yield return null;
        loading.allowSceneActivation = true;
        while (!loading.isDone)
            yield return null;
        loading = null;
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused)
            return;
        SuspendIfNeeded();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused)
            SuspendIfNeeded();
    }

    void SuspendIfNeeded()
    {
        // Inspector edits and switching editor panels must not open the pause dialog.
        if (Application.isEditor)
            return;
        if (IsPlaying)
            TogglePause();
        else if (State == JourneyState.Paused && resuming)
        {
            if (resumeCountdown != null)
                StopCoroutine(resumeCountdown);
            resumeCountdown = null;
            resuming = false;
            UI.ShowPause();
        }
    }

    void OnApplicationQuit()
    {
        Time.timeScale = 1;
    }
}

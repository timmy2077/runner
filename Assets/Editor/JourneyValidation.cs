using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class JourneyValidation
{
    static IEnumerator smoke;
    static Func<bool> waiting;
    static double waitStarted;
    static string runtimeError;
    static JourneyValidation()
    {
        if (SessionState.GetBool("JourneySmoke.Active", false))
            EditorApplication.playModeStateChanged += PlayModeChanged;
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    [MenuItem("Life Journey/Validate Campaign")]
    public static void Run()
    {
        var settings = AssetDatabase.LoadAssetAtPath<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
        Check(settings != null && settings.stages.Length == 6, "The campaign must contain six configured stages.");
        Check(settings.groundSprite != null && settings.obstacleSprite != null && settings.memorySprite != null && settings.bossSprite != null && settings.projectileSprite != null, "An existing-art reference is missing.");
        Check(settings.demonSettings != null && settings.generationSettings != null && settings.generationSettings.tuning.IsValid, "Missing or invalid system settings.");
        var kinds = new System.Collections.Generic.HashSet<MindDemon>();
        foreach (var definition in settings.demonSettings.demons)
            Check(definition != null && definition.IsValid && kinds.Add(definition.demon), "Invalid or duplicate mind demon definition.");
        for (int i = 0; i < 6; i++)
        {
            var profile = settings.stages[i];
            Check((int)profile.stage == i, "Life stages are out of order.");
            string path = "Assets/Scenes/" + profile.sceneName + ".unity";
            Check(AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null, "Missing stage: " + path);
            Check(Array.Exists(EditorBuildSettings.scenes, scene => scene.enabled && scene.path == path), "Stage is disabled in Build Settings.");
            string sceneText = File.ReadAllText(path);
            Check(sceneText.Contains("afec30c5777d920448d3752fc36be1e6"), "The stage has no route generator binding.");
            Check(sceneText.Contains("5664431ba432b664faf677b98fb29a26"), "The stage has no player prefab binding.");
            Check(sceneText.Contains("m_TagString: MainCamera"), "The stage camera is not tagged MainCamera.");
            Check(profile.memories != null && profile.memories.Length == 3, "A stage needs three memories.");
            Check(profile.backgroundPrefab != null, "The stage has no existing-background reference.");
            Check(!sceneText.Contains("difficultyLevels: []") && sceneText.Contains("usePrefabChunks: 1"), "The stage lost its original prefab catalogue.");
            Check(profile.demon == MindDemon.None || settings.demonSettings.Find(profile.demon) != null, "Unconfigured stage encounter.");
            Check(!string.IsNullOrWhiteSpace(profile.introduction) && !string.IsNullOrWhiteSpace(profile.deathText), "Missing chapter narrative.");
        }

        Check(settings.stages[0].demon == MindDemon.None && settings.stages[5].demon == MindDemon.None, "First and last stage must have no Boss.");
        var routes = AssetDatabase.LoadAssetAtPath<JourneyRouteSettings>("Assets/Resources/JourneyRouteSettings.asset");
        Check(routes != null && routes.ValidateContent().Count == 0, "Invalid route/card catalogue.");
        foreach (string path in Directory.GetFiles("Assets/Script", "*.cs", SearchOption.AllDirectories))
            Check(!System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(path),
                @"\b(?:PlayerPrefs|persistentDataPath|BinaryFormatter)\b|\bFile\.(?:Write|Read)|\bJourneySave\b"),
                "Runtime storage API reintroduced: " + path);
        Debug.Log("JOURNEY VALIDATION PASSED: six scenes, stage capabilities, Boss resources, route/card catalogue and no campaign load.");
    }

    // Batch-only: -executeMethod JourneyValidation.RunSmoke -journeySmoke (omit -quit).
    public static void RunSmoke()
    {
        Check(Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-journeySmoke") >= 0, "Smoke tests require batch mode and the isolated -journeySmoke session.");
        Run();
        runtimeError = null;
        SessionState.SetBool("JourneySmoke.Active", true);
        SessionState.SetBool("JourneySmoke.Failed", false);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.playModeStateChanged += PlayModeChanged;
        EditorApplication.EnterPlaymode();
    }

    static void PlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Application.logMessageReceived += CaptureError;
            smoke = Smoke();
            EditorApplication.update += Tick;
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            SessionState.SetBool("JourneySmoke.Active", false);
            EditorApplication.Exit(SessionState.GetBool("JourneySmoke.Failed", false) ? 1 : 0);
        }
    }

    static void CaptureError(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            runtimeError = message + "\n" + stack;
    }

    static void Tick()
    {
        try
        {
            if (runtimeError != null)
                throw new Exception(runtimeError);
            if (waiting != null && !waiting())
            {
                if (EditorApplication.timeSinceStartup - waitStarted > 30)
                    throw new TimeoutException("Campaign smoke step timed out. State=" + LifeJourneySession.Instance?.State + ", stage=" + LifeJourneySession.Instance?.StageIndex + ", dialog=" + LifeJourneySession.Instance?.UI.IsShowingDialog);
                return;
            }

            waiting = null;
            if (!smoke.MoveNext())
            {
                Finish();
                return;
            }

            waiting = smoke.Current as Func<bool>;
            waitStarted = EditorApplication.timeSinceStartup;
        }
        catch (Exception error)
        {
            SessionState.SetBool("JourneySmoke.Failed", true);
            Debug.LogException(error);
            Finish();
        }
    }

    static Func<bool> Seconds(double seconds)
    {
        double until = EditorApplication.timeSinceStartup + seconds;
        return () => EditorApplication.timeSinceStartup >= until;
    }

    static void CheckAtStageStart(LifeJourneySession journey)
    {
        Check(Mathf.Abs(PlayerController.Instance.transform.position.x - journey.Course.StartX) < 0.001f
            && journey.Course.TravelledDistance == 0 && journey.Course.Progress == 0,
            "Fresh stage must spawn exactly at its configured origin with zero distance.");
        var course = journey.Course;
        var source = course.GetComponent<ChunkSpawner>();
        Check(course.transform.Find("Prefab segment -1 · " + course.PrefabNameAt(0)) == null,
            "A duplicate chunk appeared before the actual beginning.");
        Transform first = course.transform.Find("Prefab segment 0 · " + course.PrefabNameAt(0));
        Check(first != null, "The first authored chunk was not loaded.");
        float groundLeft = float.PositiveInfinity;
        foreach (var collider in first.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && collider.gameObject.layer == 9 && !collider.isTrigger)
                groundLeft = Mathf.Min(groundLeft, collider.bounds.min.x);
        Check(Mathf.Abs(groundLeft - course.ChunkBoundaryX) < 0.1f
            && Mathf.Abs(PlayerController.Instance.transform.position.x - groundLeft - source.playerStartInset) < 0.1f,
            "HUD zero is in the middle of the chunk rather than near the real terrain beginning.");
        Vector3 screen = Camera.main.WorldToViewportPoint(PlayerController.Instance.transform.position);
        Check(screen.x > 0.02f && screen.x < 0.4f, "The spawn is outside the left side of the camera view: viewport=" + screen
            + " player=" + PlayerController.Instance.transform.position + " camera=" + Camera.main.transform.position
            + " size/aspect=" + Camera.main.orthographicSize + "/" + Camera.main.aspect);
        Check(Camera.main.transform.position.x - Camera.main.orthographicSize * Camera.main.aspect
            >= course.ChunkBoundaryX - 0.01f, "The start camera still shows an earlier chunk.");
        var camera = Camera.main;
        var follow = camera.GetComponent<CameraFollow>();
        foreach (float aspect in new[] { 1f, 4f / 3f, 16f / 9f, 9f / 16f })
        {
            camera.aspect = aspect;
            follow.SnapToTarget(PlayerController.Instance.transform);
            float viewportX = camera.WorldToViewportPoint(PlayerController.Instance.transform.position).x;
            Check(viewportX > 0.02f && viewportX < 0.4f, "Start camera hides the player at aspect " + aspect);
        }
        camera.ResetAspect();
        follow.SnapToTarget(PlayerController.Instance.transform);
    }

    static IEnumerator Smoke()
    {
        yield return (Func<bool>)(() => LifeJourneySession.Instance != null && LifeJourneySession.Instance.State == JourneyState.Menu);
        var journey = LifeJourneySession.Instance;
        Check(journey.Run == null, "Menu resumed a previous life.");
        Capture("01-menu");
        Check(Mathf.Approximately(journey.UI.Volume, 0.8f), "Audio setting resumed from a previous session.");
        JourneyFlashcardCollection.Unlock("session-reset-regression");
        JourneyFlashcardCollection.ResetSession();
        Check(JourneyFlashcardCollection.Data.unlocked.Count == 0, "Collection survived session reset.");
        var debugTools = journey.GetComponent<JourneyDebugTools>();
        Check(debugTools != null, "Editor test interface is missing.");
        var testEntry = journey.transform.Find("Journey Test Interface/测试 · F8").GetComponent<UnityEngine.UI.Button>();
        Check(testEntry.gameObject.activeInHierarchy && testEntry.interactable, "Visible test button is missing.");
        ClickTestButton(testEntry);
        Check(debugTools.Visible, "Clicking the visible test button did not open the panel.");
        yield return Seconds(0.1);
        Capture("01a-test-panel");
        debugTools.Visible = false;
        journey.NewJourney();
        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.Course != null && PlayerController.Instance.Profile != null);
        Check(journey.StageIndex == 0 && journey.DurationScale == 1 && !journey.IsTestRun, "New life must start at infancy in one mode.");
        CheckPrefabCourse(journey.Course);
        Check(journey.Course.SegmentCount == 3 && journey.Course.TotalDistance > 0, "Three configured chunks must form a finite measured stage.");
        CheckAtStageStart(journey);
        Capture("02-introduction");
        journey.UI.ShowHUD();
        yield return Seconds(0.05);
        Capture("02a-actual-start-zero");
        journey.UI.ShowIntroduction(journey.Profile);
        var originalRun = journey.Run;
        journey.Run.Remember(0, 0);
        journey.Course.SeekProgress(0.4f);
        UnityEngine.UI.Button restart = null;
        foreach (var button in journey.UI.GetComponentsInChildren<UnityEngine.UI.Button>())
            if (button.name == "重新开始这一程") restart = button;
        Check(restart != null, "Stage introduction is missing Restart this stage.");
        yield return Seconds(0.05);
        ClickTestButton(restart);
        yield return (Func<bool>)(() => journey.IsPlaying && journey.Course != null && PlayerController.Instance.Profile != null);
        Check(journey.StageIndex == 0 && !journey.IsTestRun && journey.Run != originalRun
            && journey.Run.MemoryCount == 0 && journey.Course.Progress < 0.1f && !journey.UI.IsShowingDialog && Time.timeScale == 1,
            "Restart must begin playing from the stage start without reopening the introduction.");
        Check(journey.Course.TravelledDistance < 0.5f, "Restart advanced before the first playable frame.");
        float x = PlayerController.Instance.transform.position.x;
        yield return Seconds(0.4);
        Check(PlayerController.Instance.transform.position.x > x, "First stage did not move.");
        ClickTestButton(testEntry);
        Check(debugTools.Visible && journey.State == JourneyState.Paused && Time.timeScale == 0, "Opening tests did not pause gameplay.");
        yield return Seconds(0.05);
        // Button names contain slash characters; locate the direct child by exact name.
        UnityEngine.UI.Button unlock = null;
        foreach (Transform child in journey.transform.Find("Journey Test Interface/测试台/测试视口/测试内容"))
            if (child.name == "一键解锁全部技能（跳跃 / 冲刺等）") unlock = child.GetComponent<UnityEngine.UI.Button>();
        Check(unlock != null, "One-click all-skills button is missing.");
        ClickTestButton(unlock);
        var skillPlayer = PlayerController.Instance;
        Check(debugTools.AllSkillsUnlocked && skillPlayer.DebugAllSkillsUnlocked && skillPlayer.CanSprint && skillPlayer.CanDoubleJump && skillPlayer.CanSlide,
            "Unlock did not override infancy ability restrictions.");
        Check(!journey.Profile.canSprint && !journey.Profile.canDoubleJump, "Debug unlock modified the stage profile asset.");
        journey.Course.SeekProgress(0.4f);
        skillPlayer.DebugInvulnerable = true;
        debugTools.Visible = false;
        yield return (Func<bool>)(() => journey.IsPlaying && skillPlayer.IsGrounded);
        skillPlayer.SetTouchStop(true);
        yield return Seconds(0.1);
        float groundedY = skillPlayer.transform.position.y;
        skillPlayer.RequestJump();
        yield return Seconds(0.08);
        Check(skillPlayer.GetComponent<Rigidbody2D>().velocity.y > 0 && skillPlayer.transform.position.y > groundedY, "Unlocked infancy jump did not move the body.");
        yield return Seconds(0.15);
        skillPlayer.RequestJump();
        yield return Seconds(0.08);
        Check(skillPlayer.GetComponent<Rigidbody2D>().velocity.y > 5, "Unlocked second jump did not reset vertical velocity.");
        skillPlayer.SetTouchStop(false);
        skillPlayer.SetTouchSprint(true);
        yield return Seconds(0.08);
        Check(skillPlayer.CurrentSpeed >= 10 && skillPlayer.GetComponent<Rigidbody2D>().velocity.x >= 9.9f, "Unlocked infancy sprint did not move at test speed.");
        skillPlayer.ClearInput();
        debugTools.SetAllSkillsUnlocked(false);
        Check(!skillPlayer.DebugAllSkillsUnlocked && !skillPlayer.CanSprint && !skillPlayer.CanDoubleJump
            && Mathf.Approximately(skillPlayer.EffectiveJumpForce, journey.Profile.jumpForce), "Restoring stage restrictions failed.");
        debugTools.SetAllSkillsUnlocked(true);
        skillPlayer.DebugInvulnerable = false;
        journey.Course.SeekProgress(0);
        yield return (Func<bool>)(() => journey.IsPlaying);
        journey.TogglePause();
        x = PlayerController.Instance.transform.position.x;
        yield return Seconds(0.3);
        Check(Time.timeScale == 0 && Mathf.Abs(PlayerController.Instance.transform.position.x - x) < 0.01f, "Pause did not freeze movement.");
        journey.UI.HideModal();
        string[] firstStageChunks = { "Chunk01", "ChampChunk", "BoringChunk" };
        for (int slot = 0; slot < 3; slot++)
        {
            Check(journey.Course.SeekProgress((slot + 0.2f) / 3), "Could not seek to authored chunk.");
            Check(journey.Course.CurrentPrefabName == firstStageChunks[slot], "Actual current prefab did not advance through all three groups.");
            CheckPrefabCourse(journey.Course);
            yield return Seconds(0.05);
            Capture("02-chunk-" + slot + "-" + firstStageChunks[slot]);
        }
        Check(journey.Course.SeekProgress(0), "Could not return to start after chunk inspection.");
        journey.ResumeAfterEvent();
        yield return (Func<bool>)(() => journey.IsPlaying);
        journey.Remember(0);
        journey.Die();
        yield return (Func<bool>)(() => journey.State == JourneyState.Dead);
        Capture("03-rebirth-only");
        journey.NewJourney();
        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.Course != null);
        Check(journey.StageIndex == 0 && journey.Run.MemoryCount == 0 && journey.Run.deaths == 0, "Rebirth restored a checkpoint or old run.");
        JourneyFlashcardCollection.Clear();
        for (int stage = 1; stage <= 4; stage++)
        {
            debugTools.Visible = true;
            yield return Seconds(0.05);
            EnterStageThroughTestUI(stage, 0.83f);
            yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.StageIndex == stage && journey.Course != null && PlayerController.Instance.Profile != null);
            CheckAtStageStart(journey);
            journey.UI.ShowHUD();
            yield return Seconds(0.05);
            Capture("03-start-stage-" + stage);
            journey.UI.ShowIntroduction(journey.Profile);
            var player = PlayerController.Instance;
            if (stage == 1)
            {
                Check(player.DebugAllSkillsUnlocked, "All-skills toggle did not persist after changing stages.");
                debugTools.SetAllSkillsUnlocked(false);
            }
            player.DebugInvulnerable = true;
            Check(journey.IsTestRun && journey.Course.UsesPrefabChunks, "Stage test entry or authored prefab loading failed.");
            CheckPrefabCourse(journey.Course);
            journey.BeginStage();
            bool restartedSameStage = false;
            for (int node = 0; node < 2; node++)
            {
                LifeEventDefinition next = null;
                foreach (var item in journey.Events.Settings.events)
                    if ((int)item.stage == stage && (int)item.kind == node && !journey.Run.lifeEvents.HasChoice(item.eventId)) next = item;
                Check(next != null, "Stage is missing its midpoint choice or Boss-entry direction.");
                float eventProgress = node == 0 ? LifeEventSettings.ChoiceProgress : journey.Course.HasBossArena
                    ? (journey.Course.BossStartX-journey.Course.StartX)/journey.Course.TotalDistance
                    : journey.Encounter.Definition.startProgress;
                journey.Course.SeekProgress(eventProgress + 0.002f);
                Debug.Log("SMOKE decision seek stage=" + stage + " node=" + node + " x/y=" + player.transform.position + " ground=" + journey.Course.GroundTop + " progress=" + journey.Course.Progress);
                yield return (Func<bool>)(() => journey.State == JourneyState.EventChoice);
                Debug.Log("SMOKE decision opened stage=" + stage + " node=" + node);
                if (node == 1 && stage == 2) Capture("04a-route-options");
                journey.Events.Select(0);
                journey.Events.Confirm();
                Check(journey.State == JourneyState.EventResult, "Decision did not commit.");
                if (node == 1)
                {
                    Check(journey.Events.Routes.CurrentRoute != null && JourneyFlashcardCollection.Data.Contains(journey.Events.Routes.CurrentRoute.routeId), "Direction did not apply appearance/card collection.");
                    Capture("04-stage-" + stage + "-route-card");
                    if (stage == 1 && !restartedSameStage)
                    {
                        restartedSameStage = true;
                        var previousRun = journey.Run;
                        journey.Run.Remember(stage, 0);
                        journey.Run.deaths = 2;
                        debugTools.Visible = true;
                        yield return Seconds(0.05);
                        var root = journey.transform.Find("Journey Test Interface/测试台/测试视口/测试内容");
                        root.Find("起始进度").GetComponent<UnityEngine.UI.Slider>().value = 0.87f;
                        ClickTestButton(root.Find("重新开始当前时期（从关卡起点）").GetComponent<UnityEngine.UI.Button>());
                        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.Course != null && PlayerController.Instance.Profile != null);
                        Check(journey.StageIndex == stage && journey.Run != previousRun && journey.Course.Progress < 0.1f
                            && journey.Run.MemoryCount == 0 && journey.Run.deaths == 0 && journey.Run.demonMask == 0
                            && journey.Run.lifeEvents.choices.Count == 0 && journey.Events.Pending == null
                            && journey.Events.Routes.CurrentRoute == null && journey.Events.Routes.ProtectionCharges == 0,
                            "Restart current stage retained run progress, pending choices or route benefits.");
                        player = PlayerController.Instance;
                        player.DebugInvulnerable = true;
                        journey.BeginStage();
                        node = -1;
                        continue;
                    }
                }
                journey.Events.Continue();
                yield return (Func<bool>)(() => journey.IsPlaying);
            }
            var definition = journey.Settings.demonSettings.Find(journey.Profile.demon);
            journey.Course.SeekProgress(definition.startProgress + 0.001f);
            Debug.Log("SMOKE Boss seek stage=" + stage + " position=" + player.transform.position + " progress=" + journey.Course.Progress);
            yield return (Func<bool>)(() => journey.Boss != null);
            Check(float.IsPositiveInfinity(journey.Encounter.MovementLimit) && journey.Boss.MaxHealth == 0 && !journey.Boss.CanTakeHit, "Boss still uses combat gates or health.");
            journey.Boss.TakeHit(10000);
            Check(!journey.EncounterResolved, "Damage resolved a Boss challenge.");
            yield return (Func<bool>)(() => UnityEngine.Object.FindObjectOfType<JourneyProjectile>() != null);
            var projectile = UnityEngine.Object.FindObjectOfType<JourneyProjectile>();
            float shotX = projectile.transform.position.x;
            yield return Seconds(0.08);
            Check(projectile != null && projectile.transform.position.x < shotX, "Boss water did not fly left.");
            Capture("05-stage-" + stage + "-boss-active");
            journey.TogglePause();
            shotX = projectile.transform.position.x;
            yield return Seconds(0.2);
            Check(projectile != null && Mathf.Abs(projectile.transform.position.x - shotX) < 0.001f, "Paused Boss projectile kept moving.");
            Capture("05-stage-" + stage + "-boss");
            journey.ResumeAfterEvent();
            yield return (Func<bool>)(() => journey.IsPlaying);
            journey.Course.SeekProgress(definition.arenaEndProgress + 0.005f);
            yield return (Func<bool>)(() => journey.EncounterResolved);
            Check((journey.Run.demonMask & (1 << stage)) != 0, "Walking past the Boss was not recorded.");
            yield return Seconds(definition.departureSeconds + 0.2f);
            Check(UnityEngine.Object.FindObjectOfType<JourneyDemonAttack>() == null && UnityEngine.Object.FindObjectOfType<JourneyProjectile>() == null, "Boss exit left active attacks.");
            player.transform.position = new Vector3(journey.Course.FinishX + 0.1f, player.transform.position.y, 0);
            yield return (Func<bool>)(() => journey.State == JourneyState.Transition);
        }
        // Exercise actual 2D trigger collision, including changing lane while overlapping water.
        bool originalSchedule = journey.Events.Settings.scheduleByProgress;
        journey.Events.Settings.scheduleByProgress = false;
        journey.DebugEnterStage(1, 0.73f);
        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.StageIndex == 1 && journey.Course != null);
        journey.BeginStage();
        journey.Events.Routes.ResetForStage();
        var normalPlayer = PlayerController.Instance;
        // Isolate the contact regression from authored obstacles now that prefab
        // terrain is retained in the Boss area, rather than replaced by a corridor.
        foreach (var hazard in journey.Course.GetComponentsInChildren<JourneyLaneHazard>())
            hazard.Configure(hazard.LaneIndex, normalPlayer.LaneSpacing, true);
        normalPlayer.DebugInvulnerable = false;
        normalPlayer.SetTouchStop(true);
        var normalBody = normalPlayer.GetComponent<Rigidbody2D>();
        normalBody.gravityScale = 0;
        normalBody.velocity = Vector2.zero;
        var testObstacle = new GameObject("Ordinary lane collision regression");
        testObstacle.transform.position = normalPlayer.transform.position;
        var ordinaryBox = testObstacle.AddComponent<BoxCollider2D>();
        ordinaryBox.size = Vector2.one;
        var ordinary = testObstacle.AddComponent<JourneyLaneHazard>();
        ordinary.Configure(0, normalPlayer.LaneSpacing, false);
        normalPlayer.transform.position += Vector3.up * 3;
        normalPlayer.SetLane(1);
        yield return (Func<bool>)(() => !normalPlayer.IsChangingLane);
        normalPlayer.transform.position = testObstacle.transform.position;
        Physics2D.SyncTransforms();
        yield return Seconds(0.25);
        Check(journey.IsPlaying, "Ordinary obstacle hit the other lane.");
        normalPlayer.transform.position += Vector3.up * 3;
        normalPlayer.SetLane(0);
        yield return (Func<bool>)(() => !normalPlayer.IsChangingLane);
        Physics2D.SyncTransforms();
        yield return Seconds(0.25);
        Check(journey.IsPlaying, "Jumping above an ordinary obstacle still caused damage.");
        normalPlayer.transform.position = testObstacle.transform.position;
        Physics2D.SyncTransforms();
        yield return (Func<bool>)(() => journey.State == JourneyState.Dying || journey.State == JourneyState.Dead);
        Check(journey.Run.deaths == 1, "Same-lane ordinary trigger failed to hit.");
        journey.DebugEnterStage(1, 0.73f);
        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.StageIndex == 1 && journey.Course != null);
        journey.BeginStage();
        journey.Events.Routes.ResetForStage();
        var collisionPlayer = PlayerController.Instance;
        collisionPlayer.DebugInvulnerable = true;
        foreach (var hazard in journey.Course.GetComponentsInChildren<JourneyLaneHazard>())
            hazard.Configure(hazard.LaneIndex, collisionPlayer.LaneSpacing, true);
        collisionPlayer.SetProtected(false);
        yield return (Func<bool>)(() => UnityEngine.Object.FindObjectOfType<JourneyProjectile>() != null);
        var collisionShot = UnityEngine.Object.FindObjectOfType<JourneyProjectile>();
        var collisionBody = collisionPlayer.GetComponent<Rigidbody2D>();
        float gravity = collisionBody.gravityScale;
        collisionPlayer.SetTouchStop(true);
        collisionBody.gravityScale = 0;
        collisionBody.velocity = Vector2.zero;
        collisionPlayer.transform.position += Vector3.up * 30;
        collisionPlayer.SetLane(1 - collisionShot.LaneIndex);
        yield return (Func<bool>)(() => !collisionPlayer.IsChangingLane);
        collisionPlayer.DebugInvulnerable = false;
        collisionPlayer.transform.position = collisionShot.transform.position;
        Physics2D.SyncTransforms();
        yield return Seconds(0.25);
        Check(journey.IsPlaying && collisionShot != null, "Water hit a player on the other lane.");
        collisionPlayer.transform.position += Vector3.up * 30;
        collisionPlayer.SetLane(collisionShot.LaneIndex);
        yield return (Func<bool>)(() => !collisionPlayer.IsChangingLane);
        Check(collisionShot != null, "Water expired before the lane transition completed.");
        collisionPlayer.transform.position = collisionShot.transform.position;
        Physics2D.SyncTransforms();
        yield return (Func<bool>)(() => journey.State == JourneyState.Dying || journey.State == JourneyState.Dead);
        Check(journey.Run.deaths == 1, "Same-lane water trigger did not cause death.");
        collisionBody.gravityScale = gravity;
        collisionPlayer.enabled = true;
        journey.Events.Settings.scheduleByProgress = originalSchedule;
        debugTools.Visible = true;
        yield return Seconds(0.05);
        EnterStageThroughTestUI(5, 0);
        yield return (Func<bool>)(() => journey.State == JourneyState.Introduction && journey.StageIndex == 5 && journey.Course != null);
        Check(journey.Course.SegmentCount == 1 && journey.Course.TotalDistance > 0, "Single-chunk old age was extended beyond its authored catalogue.");
        CheckAtStageStart(journey);
        CheckPrefabCourse(journey.Course);
        Check(journey.Events.Routes.CurrentRoute == null && journey.Events.Routes.ProtectionCharges == 0, "Stage benefits leaked into old age.");
        PlayerController.Instance.DebugInvulnerable = true;
        journey.BeginStage();
        journey.Course.SeekProgress(0.9f);
        yield return Seconds(0.2);
        Check(journey.Boss == null && journey.Events.Pending == null, "Old age spawned a Boss or decision.");
        PlayerController.Instance.transform.position = new Vector3(journey.Course.FinishX + 0.1f, PlayerController.Instance.transform.position.y, 0);
        yield return (Func<bool>)(() => journey.State == JourneyState.Ending);
        Capture("06-ending");
        int cards = JourneyFlashcardCollection.Data.unlocked.Count;
        Check(cards == 4, "Second decisions did not unlock exactly one card each.");
        journey.ReturnToMenu();
        yield return (Func<bool>)(() => journey.State == JourneyState.Menu);
        Check(journey.Run == null && JourneyFlashcardCollection.Data.unlocked.Count == cards, "Menu retained run progress or lost collection.");
        journey.UI.HideForEvent();
        journey.Events.Routes.ShowCollection(journey.UI.ShowMenu);
        yield return Seconds(0.2);
        Capture("07-flashcard-collection");
        JourneyFlashcardCollection.Clear();
        Debug.Log("JOURNEY SMOKE PASSED: no campaign save; rebirth from infancy; all six stages; twelve decisions; four route cards; moving water; pause; four progress-based Boss exits; peaceful old age; collection retained across runs.");
    }

    static void EnterStageThroughTestUI(int destination, float progress)
    {
        var journey = LifeJourneySession.Instance;
        var tool = journey.GetComponent<JourneyDebugTools>();
        tool.Visible = true;
        var root = journey.transform.Find("Journey Test Interface/测试台/测试视口/测试内容");
        root.Find("起始进度").GetComponent<UnityEngine.UI.Slider>().value = progress;
        ClickTestButton(root.Find("六时期/" + journey.Settings.stages[destination].title).GetComponent<UnityEngine.UI.Button>());
        Check(!tool.Visible && journey.State == JourneyState.Loading, "Test panel button did not dispatch a stage jump.");
    }

    static void ClickTestButton(UnityEngine.UI.Button button)
    {
        Canvas.ForceUpdateCanvases();
        var rect = button.GetComponent<RectTransform>();
        var input = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        input.position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        input.button = UnityEngine.EventSystems.PointerEventData.InputButton.Left;
        var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(input, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button,
            "Mouse raycast cannot reach test button: " + button.name + ", active=" + button.gameObject.activeInHierarchy
            + ", first hit=" + (hits.Count > 0 ? hits[0].gameObject.name : "none"));
        UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, input, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    }

    static void CheckPrefabCourse(LifeCourseGenerator course)
    {
        var source = course.GetComponent<ChunkSpawner>();
        int expected = 0;
        foreach (var level in source.difficultyLevels)
        {
            var valid = new System.Collections.Generic.HashSet<GameObject>();
            if (level?.chunks != null) foreach (var prefab in level.chunks) if (prefab != null) valid.Add(prefab);
            expected += valid.Count * Mathf.Max(1, level != null ? level.appearanceCount : 1);
        }
        var layout = source.connectByEdges ? JourneyChunkLayout.Build(source, LifeJourneySession.Instance.Run.routeSeed) : null;
        float expectedDistance = layout != null ? layout.TotalDistance : expected * source.spawnDistance;
        Check(course.SegmentCount == expected && Mathf.Approximately(course.TotalDistance, expectedDistance), "Campaign length ignored Difficulty Levels or measured edges.");
        Check(course.PrefabNameAt(expected) == "", "Catalogue restarted after the finite endpoint.");
        foreach (Transform root in course.transform)
        {
            if (!root.gameObject.activeInHierarchy || !root.name.StartsWith("Prefab segment ")) continue;
            Check(root.Find("Ground") == null, "Authored terrain was replaced with a generated bridge.");
            bool visibleGround = false;
            foreach (var collider in root.GetComponentsInChildren<Collider2D>())
            {
                if (collider.gameObject.layer != 9 || collider.isTrigger) continue;
                Check(collider.enabled, "Authored ground collider was suppressed in a reserved segment.");
                var sprite = collider.GetComponent<SpriteRenderer>();
                if (sprite != null && sprite.sprite != null && sprite.enabled) visibleGround = true;
            }
            Check(visibleGround, "Authored ground art is no longer visible.");
        }
    }

    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var camera = Camera.main != null ? Camera.main : UnityEngine.Object.FindObjectOfType<Camera>();
        if (camera == null) return;
        string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/JourneyScreenshots"));
        Directory.CreateDirectory(directory);
        var target = new RenderTexture(1280, 720, 24);
        var previousTarget = camera.targetTexture;
        var previousCameraPosition = camera.transform.position;
        var previousActive = RenderTexture.active;
        var canvases = LifeJourneySession.Instance.GetComponentsInChildren<Canvas>(true);
        var modes = new RenderMode[canvases.Length];
        var cameras = new Camera[canvases.Length];
        var distances = new float[canvases.Length];
        var layers = new int[canvases.Length];
        var orders = new int[canvases.Length];
        try
        {
            camera.targetTexture = target;
            if (PlayerController.Instance != null)
                camera.GetComponent<CameraFollow>()?.SnapToTarget(PlayerController.Instance.transform);
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                cameras[i] = canvases[i].worldCamera;
                distances[i] = canvases[i].planeDistance;
                layers[i] = canvases[i].sortingLayerID;
                orders[i] = canvases[i].sortingOrder;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = camera;
                canvases[i].planeDistance = 1;
                canvases[i].sortingLayerID = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
                canvases[i].sortingOrder = 20000 + orders[i];
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        finally
        {
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = modes[i];
                canvases[i].worldCamera = cameras[i];
                canvases[i].planeDistance = distances[i];
                canvases[i].sortingLayerID = layers[i];
                canvases[i].sortingOrder = orders[i];
            }
            camera.targetTexture = previousTarget;
            camera.transform.position = previousCameraPosition;
            RenderTexture.active = previousActive;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CaptureError;
        EditorApplication.ExitPlaymode();
    }
}

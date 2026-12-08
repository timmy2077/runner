using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class DebugSettingsValidation
{
    const string Key = "DebugSettingsValidation";
    const string Prefab = "Assets/Resources/JourneyUI/DebugTools/ExtraDebugControls.prefab";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int step, checks;
    static double began;
    static string failure;
    static string Output => SessionState.GetString(Key + "Output", "");
    static DebugSettingsValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => {
            if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure = m + "\n" + s;
        };
    }
    public static void Run()
    {
        SessionState.SetString(Key + "Output", Environment.GetEnvironmentVariable("JOURNEY_DEBUG_SETTINGS_OUTPUT"));
        try
        {
            Check(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "AudioIntegrationQA", "Isolated project only");
            if (!File.Exists(Prefab)) AuthorMissingControls();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            var view = prefab.GetComponent<JourneyDebugExtraControls>();
            foreach (var button in new[] { view.swipeUp, view.swipeDown, view.jump, view.slide, view.resetTutorial, view.resetCooldown })
                Check(button != null && button.GetComponentInChildren<TextMeshProUGUI>().font != null, "Editable button + TMP font binding");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    // One-time asset authoring only. Existing prefabs are never regenerated.
    static void AuthorMissingControls()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Prefab));
        var root = new GameObject("ExtraDebugControls", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(JourneyDebugExtraControls));
        root.layer = 5;
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(760, 142);
        var layout = root.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8; layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        var view = root.GetComponent<JourneyDebugExtraControls>();
        var row = Row(root.transform, "SwipeTutorialRow");
        view.swipeUp = Button(row, "PreviewSwipeUpButton", "教学预览 · 向上滑");
        view.swipeDown = Button(row, "PreviewSwipeDownButton", "教学预览 · 向下滑");
        row = Row(root.transform, "ActionTutorialRow");
        view.jump = Button(row, "PreviewJumpButton", "教学预览 · 跳跃");
        view.slide = Button(row, "PreviewSlideButton", "教学预览 · 滑铲");
        row = Row(root.transform, "ResetRow");
        view.resetTutorial = Button(row, "ResetTutorialButton", "重置本轮教学解锁");
        view.resetCooldown = Button(row, "ResetSkillCooldownButton", "清除角色技能冷却");
        PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
    }
    static Transform Row(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.layer = 5; go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = 42;
        var group = go.GetComponent<HorizontalLayoutGroup>();
        group.spacing = 8; group.childControlWidth = group.childControlHeight = true;
        group.childForceExpandWidth = true; group.childForceExpandHeight = false;
        return go.transform;
    }
    static Button Button(Transform parent, string name, string text)
    {
        var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/JourneyUI/DebugTools/UnlockAllFlashcardsButton.prefab");
        var go = UnityEngine.Object.Instantiate(template, parent, false);
        go.name = name;
        go.GetComponentInChildren<TextMeshProUGUI>().text = text;
        return go.GetComponent<Button>();
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            CheckTimeout();
            if (failure != null) throw new Exception(failure);
            var session = LifeJourneySession.Instance;
            if (session == null || session.UI == null) return;
            var tools = session.GetComponent<JourneyDebugTools>();
            var settings = session.UI.GetView(JourneyScreenId.SettingsPanel).GetComponent<JourneySettingsView>();
            if (step == 0)
            {
                new GameObject("QA Audio Listener").AddComponent<AudioListener>();
                var label = settings.manualSave.GetComponentInChildren<TextMeshProUGUI>(true);
                Check(label.text == "手动存档", "Actual Settings button text unchanged");
                string text = label.text;
                var rect = settings.manualSave.GetComponent<RectTransform>(); var size = rect.sizeDelta;
                var color = settings.manualSave.GetComponent<Image>().color;
                bool initial = tools.EntryVisible;
                session.UI.ShowSettings();
                settings.manualSave.onClick.Invoke();
                Check(tools.EntryVisible != initial && !settings.infoPanel.activeSelf && session.State == JourneyState.Menu, "Settings toggles entry only, no popup or gameplay state change");
                settings.manualSave.onClick.Invoke();
                Check(tools.EntryVisible == initial && label.text == text && rect.sizeDelta == size && settings.manualSave.GetComponent<Image>().color == color, "Second click restores entry, visuals unchanged");
                tools.Visible = true;
                var extra = tools.GetComponentInChildren<JourneyDebugExtraControls>(true);
                Check(extra != null, "Actual F8 loads authored extra controls");
                int id = extra.GetInstanceID();
                extra.jump.GetComponentInChildren<TextMeshProUGUI>().fontSize = 17;
                var slider = (Slider)tools.GetType().GetField("progressSlider", Private).GetValue(tools);
                slider.value = .7f;
                tools.GetType().GetField("progress", Private).SetValue(tools, 0f);
                settings.manualSave.onClick.Invoke();
                Check(!tools.EntryVisible && !tools.Visible && session.State == JourneyState.Menu, "Hiding entry closes console safely");
                settings.manualSave.onClick.Invoke(); tools.Visible = true;
                Check(tools.GetComponentInChildren<JourneyDebugExtraControls>(true).GetInstanceID() == id && extra.jump.GetComponentInChildren<TextMeshProUGUI>().fontSize == 17, "Reopening preserves authored component instance and Inspector edits");
                Check(slider.value == 0, "Cached progress slider refreshes after stage progress reset");
                extra.jump.onClick.Invoke();
                Check(tools.Visible && session.Run == null, "Tutorial preview rejects menu, does not start a new life");
                tools.Visible = false;
                // Exercise first-time installation used by a normal mobile build.
                UnityEngine.Object.DestroyImmediate(tools.gameObject.transform.Find("Journey Test Interface").gameObject);
                UnityEngine.Object.DestroyImmediate(tools);
                settings.manualSave.onClick.Invoke();
                tools = session.GetComponent<JourneyDebugTools>();
                Check(tools != null && tools.EntryVisible && !tools.Visible, "Settings lazily creates test interface when absent");
                settings.manualSave.onClick.Invoke();
                Check(!tools.EntryVisible && session.GetComponents<JourneyDebugTools>().Length == 1, "Repeated Settings clicks reuse single debug component");
                settings.manualSave.onClick.Invoke();
                session.Events.enabled = false;
                session.Settings.showTouchControls = true;
                Set(session, "Run", new JourneyRunState { stageIndex = 2, playerName = "测试", tutorialUnlockMask = 15 });
                Set(session, "Profile", session.Settings.stages[2]); Set(session, "StageIndex", 2);
                Call(session, "SetState", JourneyState.Playing);
                var ground = new GameObject("QA Ground"); ground.layer = 9; ground.transform.position = new Vector3(0, -.5f, 0);
                ground.AddComponent<BoxCollider2D>().size = new Vector2(40, 1);
                var go = new GameObject("QA Real Player"); go.transform.position = new Vector3(0, .51f, 0);
                var p = go.AddComponent<PlayerController>(); p.DebugInvulnerable = true; p.groundLayer = 1 << 9;
                p.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
                session.UI.ShowHUD(); step = 1; return;
            }
            var player = PlayerController.Instance;
            if (player == null) return;
            player.moveSpeed = player.sprintSpeed = 0;
            if (step == 1 && player.IsGrounded)
            {
                tools.Visible = true;
                Check(session.State == JourneyState.Paused && Time.timeScale == 0, "F8 pauses active play");
                var extra = tools.GetComponentInChildren<JourneyDebugExtraControls>(true);
                tools.SetSkipControlTutorials(true);
                extra.resetTutorial.onClick.Invoke();
                Check(session.Run.tutorialUnlockMask == 0 && !tools.SkipControlTutorials && !player.CanJump && !player.CanSlide, "Reset button clears actual tutorial unlocks and bypass");
                var skill = session.UI.HUDView.GetComponentInChildren<JourneyStageSkillButtonView>(true);
                Check(skill != null, "Actual HUD has skill component");
                skill.StartCooldown(); Check(skill.RemainingCooldown == 0 && !skill.gameObject.activeSelf, "Ordinary form has no skill cooldown");
                var route = Array.Find(session.Events.Routes.Settings.routes, item => (int)item.stage == session.StageIndex);
                Check(route != null && session.Events.Routes.Apply(new LifeEventOption { routeId = route.routeId }, route.stage), "Choose actual route before testing cooldown");
                session.UI.RefreshRouteSkill();
                skill.StartCooldown(); Check(skill.RemainingCooldown > 0, "Route skill cooling before reset");
                extra.resetCooldown.onClick.Invoke();
                Check(skill.RemainingCooldown == 0 && session.State == JourneyState.Paused, "Actual reset button clears cooldown without resuming");
                var tutorial = session.UI.ControlTutorial;
                var buttons = new[] { extra.swipeUp, extra.swipeDown, extra.jump, extra.slide };
                var actions = new[] { JourneyTutorialAction.SwipeUp, JourneyTutorialAction.SwipeDown, JourneyTutorialAction.Jump, JourneyTutorialAction.Slide };
                for (int i = 0; i < buttons.Length; i++)
                {
                    tools.Visible = true; tools.SetSkipControlTutorials(true);
                    int mask = session.Run.tutorialUnlockMask;
                    buttons[i].onClick.Invoke();
                    Check(!tools.Visible && session.IsPlaying && Time.timeScale == 1 && tutorial.CurrentStep == actions[i], "Actual preview button opens matching real tutorial " + actions[i]);
                    Check(!tools.SkipControlTutorials && tutorial.black.activeSelf && session.Run.tutorialUnlockMask == mask, "Preview restores teaching lock and grants no unlock " + actions[i]);
                    tutorial.Complete(actions[i]);
                    Check(JourneyControlTutorial.IsUnlocked(actions[i]) && !tutorial.black.activeSelf, "Matching tutorial completion grants actual unlock " + actions[i]);
                }
                tools.Visible = true; tools.SetEntryVisible(false);
                Check(session.IsPlaying && !tools.Visible && !tools.EntryVisible && session.Run.tutorialUnlockMask == 15, "Hide while F8-paused resumes without erasing progress");
                session.TogglePause(); tools.SetEntryVisible(true); tools.Visible = true; tools.SetEntryVisible(false);
                Check(session.State == JourneyState.Paused && Time.timeScale == 0, "Hide preserves pre-existing pause");
                Set(session, "State", JourneyState.Loading); tools.Visible = true;
                Check(!tools.Visible, "Loading blocks console opening");
                Set(session, "State", JourneyState.EventChoice); tools.SetEntryVisible(true); tools.Visible = true;
                extra.jump.onClick.Invoke(); Check(tools.Visible && session.State == JourneyState.EventChoice, "Preview never skips a pending event");
                tools.Visible = false;
                Set(session, "State", JourneyState.Playing); Time.timeScale = 1;
                tools.Visible = true;
                Capture(tools);
                Finish(true, "PASS: " + checks + " assertions. Actual Settings listeners and text/visual preservation; repeated toggle, lazy creation, no duplicate component, close/pause safety; cached editable controls; four real HUD tutorial previews and unlock semantics; reset unlocks and skill cooldown; loading/event guards.\nAndroid hardware not exercised.\n");
            }
        }
        catch (Exception e) { Finish(false, "step=" + step + "\n" + e); }
    }
    static void Capture(JourneyDebugTools tools)
    {
        var canvas = tools.transform.Find("Journey Test Interface").GetComponent<Canvas>();
        Call(tools, "Update");
        var camera = new GameObject("QA Capture Camera").AddComponent<Camera>(); camera.transform.position = new Vector3(0, 0, -10);
        var rt = RenderTexture.GetTemporary(1280, 720, 24);
        var previous = RenderTexture.active;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        camera.targetTexture = rt; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        File.WriteAllBytes(Path.Combine(Output, "test-console.png"), tex.EncodeToPNG());
        camera.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(camera.gameObject);
    }
    static void Set(object o, string name, object value) => o.GetType().GetProperty(name).GetSetMethod(true).Invoke(o, new[] { value });
    static void Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Private).Invoke(o, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    static void CheckTimeout() { if (EditorApplication.timeSinceStartup - began > 120) throw new Exception("Integration timeout at step " + step); }
    static void Finish(bool ok, string message)
    {
        SessionState.SetBool(Key, false); Time.timeScale = 1;
        File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        if (ok) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}

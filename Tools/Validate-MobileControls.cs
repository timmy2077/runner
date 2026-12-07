using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Explicit integration validation in the existing isolated QA checkout only.
[InitializeOnLoad]
public static class MobileControlsValidation
{
    const string Key = "JourneyMobileControlsQA";
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static int step;
    static double began;
    static string failure;
    static GameObject blocker;
    static int blockerFrame;
    static string Output => SessionState.GetString(Key + ".Output", "");
    static MobileControlsValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) =>
        { if (SessionState.GetBool(Key, false) && (t == LogType.Exception || t == LogType.Error)) failure = m + "\n" + s; };
    }

    public static void Run()
    {
        try
        {
            Check(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Isolated QA only.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-mobileControlsOutput") + 1]);
            Directory.CreateDirectory(Output);
            var root = PrefabUtility.LoadPrefabContents(JourneyMobileControlsTools.PrefabPath);
            try
            {
                JourneyMobileControlsTools.AddMissing(root);
                PrefabUtility.SaveAsPrefabAsset(root, JourneyMobileControlsTools.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            ValidatePrefab();
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static void ValidatePrefab()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(JourneyMobileControlsTools.PrefabPath);
        var screen = root.GetComponent<JourneyScreenView>();
        var controls = screen.touchControls;
        Check(controls != null && controls.GetComponent<JourneyMobileControls>() != null, "Missing controls binding.");
        Check(controls.transform.parent == screen.safeArea && controls.GetComponent<Graphic>() == null, "Gesture region must not block screen UI.");
        var row = (RectTransform)controls.transform.Find("ActionButtons");
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Check(layout != null && row.anchorMin == new Vector2(1, 0) && row.pivot == new Vector2(1, 0), "Missing editable right-bottom horizontal row.");
        foreach (var action in new[] { JourneyUIAction.Jump, JourneyUIAction.Slide })
        {
            Check(screen.actions.Count(a => a.action == action) == 1, "Duplicate action.");
            var button = screen.Find(action).button;
            Check(button != null && button.transform.parent == row && screen.Find(action).hold == null, "Missing button action.");
            var image = button.GetComponent<Image>();
            Check(image.sprite != null && image.raycastTarget && button.navigation.mode == Navigation.Mode.None, "Sprite/raycast/navigation missing.");
            var import = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image.sprite));
            Check(import.maxTextureSize == 512 && !import.mipmapEnabled && import.textureCompression == TextureImporterCompression.Uncompressed, "Blurry/compressed sprite import.");
        }
        var settings = screen.Find(JourneyUIAction.Settings);
        Check(settings != null && settings.button != null, "Existing settings action lost.");
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            Check(EditorApplication.timeSinceStartup - began < 150, "Play Mode QA timed out, step " + step);
            Check(failure == null, failure);
            var session = LifeJourneySession.Instance; if (session == null) return;
            if (step == 0)
            {
                session.Settings.showTouchControls = true;
                Check(session.DebugEnterStage(2), "Cannot enter adolescence."); step = 1; return;
            }
            var player = PlayerController.Instance;
            if (step == 3 && Time.frameCount > blockerFrame)
            {
                CompleteInputValidation(session, player);
                return;
            }
            if (step == 1 && session.State == JourneyState.Introduction && player != null && session.Course != null)
            {
                session.Events.ClearRuntime(); session.Events.enabled = false; player.DebugInvulnerable = true;
                session.UI.CurrentView.GetComponent<JourneyStageIntroductionView>()?.Cancel();
                session.BeginStage(); player.SetTouchStop(true); step = 2; return;
            }
            if (step != 2 || !session.IsPlaying || player == null || !player.IsGrounded) return;
            var screen = session.UI.HUDView; var mobile = screen.touchControls.GetComponent<JourneyMobileControls>();
            // Batch Mode has no selected Game View; UGUI otherwise rejects display-0 raycasts.
            typeof(Display).GetProperty("activeEditorGameViewTarget", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetSetMethod(true)?.Invoke(null, new object[] { 0 });
            Check(mobile.isActiveAndEnabled, "Mobile controls hidden with touch setting enabled.");
            var jump = screen.Find(JourneyUIAction.Jump).button;
            var slide = screen.Find(JourneyUIAction.Slide).button;
            Check(jump.gameObject.activeInHierarchy && slide.gameObject.activeInHierarchy, "Stage ability controls hidden.");
            Canvas.ForceUpdateCanvases();
            Check(jump.transform.position.x < slide.transform.position.x && Mathf.Abs(jump.transform.position.y - slide.transform.position.y) < 1, "Buttons not horizontally aligned.");
            var row = (RectTransform)jump.transform.parent;
            var authored = row.anchoredPosition;
            row.anchoredPosition += new Vector2(-11, 7); session.UI.ShowHUD();
            Check(row.anchoredPosition == authored + new Vector2(-11, 7), "Runtime overwrote authored position."); row.anchoredPosition = authored;

            var start = new Vector2(Screen.width * .2f, Screen.height * .4f);
            var delta = new Vector2(0, Mathf.Max(80, Screen.height * .12f));
            ResetLane(player, 0);
            Gesture(mobile, "BeginGesture", 7, start); Gesture(mobile, "MoveGesture", 7, start + delta);
            Check(player.TargetLane == 1 && player.IsChangingLane, "Up swipe did not target far lane.");
            Gesture(mobile, "MoveGesture", 7, start - delta);
            Check(player.TargetLane == 1 && Field<int>(player, "queuedLane") == -1, "One finger triggered twice.");
            ResetLane(player, 1);
            Gesture(mobile, "BeginGesture", 8, start); Gesture(mobile, "MoveGesture", 8, start - delta);
            Check(player.TargetLane == 0 && player.IsChangingLane, "Down swipe did not target near lane.");
            ResetLane(player, 0);
            Gesture(mobile, "BeginGesture", 9, start); Gesture(mobile, "MoveGesture", 9, start + new Vector2(1, 2));
            Check(!player.IsChangingLane, "Tap jitter caused lane switch.");
            Gesture(mobile, "MoveGesture", 9, start + new Vector2(delta.y * 3, delta.y));
            Check(!player.IsChangingLane, "Horizontal drag caused lane switch.");
            var right = new Vector2(Screen.width * .8f, start.y);
            Gesture(mobile, "BeginGesture", 10, right); Gesture(mobile, "MoveGesture", 10, right + delta);
            Check(!player.IsChangingLane, "Right side gesture changed lane.");

            Gesture(mobile, "BeginGesture", 11, start);
            jump.onClick.Invoke();
            Check(Field<bool>(player, "touchJump"), "Jump button did not reach RequestJump."); player.ClearInput();
            Gesture(mobile, "MoveGesture", 11, start + delta);
            Check(player.TargetLane == 1, "Second finger action canceled left gesture.");
            slide.onClick.Invoke();
            Check(Mathf.Abs(Field<float>(player, "slideRequestedAt") - Time.time) < .01f, "Slide button did not reach RequestSlide.");
            player.ClearInput(); ResetLane(player, 0);

            var duration = mobile.maximumSwipeSeconds; mobile.maximumSwipeSeconds = -1;
            Gesture(mobile, "BeginGesture", 12, start); Gesture(mobile, "MoveGesture", 12, start + delta);
            Check(!player.IsChangingLane, "Expired gesture accepted."); mobile.maximumSwipeSeconds = duration;
            Gesture(mobile, "BeginGesture", 13, start);
            Call(mobile, "OnApplicationFocus", false); Gesture(mobile, "MoveGesture", 13, start + delta);
            Check(!player.IsChangingLane, "Focus loss retained gesture.");
            Gesture(mobile, "BeginGesture", 14, start);
            Call(mobile, "OnApplicationPause", true); Gesture(mobile, "MoveGesture", 14, start + delta);
            Check(!player.IsChangingLane, "App pause retained gesture.");

            // A real GraphicRaycaster hit on a left-side temporary button must suppress swipe.
            blocker = new GameObject("TemporaryGestureUIBlocker", typeof(RectTransform), typeof(Image), typeof(Button));
            blocker.transform.SetParent(screen.transform, false); var blockRect = (RectTransform)blocker.transform;
            blockRect.anchorMin = blockRect.anchorMax = new Vector2(.2f, .4f); blockRect.anchoredPosition = Vector2.zero; blockRect.sizeDelta = new Vector2(80, 80);
            // UGUI assigns raycast depth when the new graphic has actually been drawn.
            blockerFrame = Time.frameCount; step = 3;
        }
        catch (Exception e) { Finish(false, "step=" + step + "\n" + e); }
    }

    static void CompleteInputValidation(LifeJourneySession session, PlayerController player)
    {
            var screen = session.UI.HUDView; var mobile = screen.touchControls.GetComponent<JourneyMobileControls>();
            var start = new Vector2(Screen.width * .2f, Screen.height * .4f);
            var delta = new Vector2(0, Mathf.Max(80, Screen.height * .12f));
            var block = blocker; var blockRect = (RectTransform)block.transform;
            var blockPosition = RectTransformUtility.WorldToScreenPoint(null, blockRect.position);
            Gesture(mobile, "BeginGesture", 15, blockPosition); Gesture(mobile, "MoveGesture", 15, blockPosition + delta);
            if (player.IsChangingLane)
            {
                var hits = new System.Collections.Generic.List<RaycastResult>();
                var events = EventSystem.current;
                if (events != null) events.RaycastAll(new PointerEventData(events) { position = blockPosition }, hits);
                Capture(screen);
                throw new Exception("Swipe starting over UI was accepted. EventSystem=" + (events != null)
                    + " block=" + blockPosition + " screen=" + Screen.width + "x" + Screen.height
                    + " graphicDepth=" + block.GetComponent<Image>().depth + " canvas=" + block.GetComponent<Image>().canvas
                    + " cull=" + block.GetComponent<Image>().canvasRenderer.cull
                    + " relativeMouse=" + Display.RelativeMouseAt(blockPosition)
                    + " editorDisplay=" + typeof(Display).GetProperty("activeEditorGameViewTarget", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null)
                    + " hits=" + string.Join(",", hits.Select(h => h.gameObject.name + ":" + h.module.GetType().Name)));
            }
            UnityEngine.Object.DestroyImmediate(block);

            Gesture(mobile, "BeginGesture", 16, start); session.TogglePause();
            Gesture(mobile, "MoveGesture", 16, start + delta);
            Check(!player.IsChangingLane && !screen.gameObject.activeInHierarchy, "Pause retained gesture/control input.");
            session.ResumeAfterEvent(); session.UI.ShowHUD();
            Gesture(mobile, "MoveGesture", 16, start + delta);
            Check(!player.IsChangingLane, "Gesture leaked through pause/resume.");
            Capture(screen);
            session.Settings.showTouchControls = false; session.UI.ShowHUD();
            Check(Application.isMobilePlatform || !screen.touchControls.activeSelf, "Desktop touch toggle ignored.");
            Finish(true, "MOBILE CONTROLS PASSED: saved horizontal right-bottom prefab and sprites; real Jump/Slide action bindings; up=far/down=near; independent finger IDs; one action per swipe; left origin only; jitter/horizontal/timeout/UI rejection; pause, focus, app-background and resume reset; no authored layout overwrite; desktop visibility toggle.\n");
    }

    static void Capture(JourneyScreenView screen)
    {
        var camera = Camera.main; var canvas = screen.canvas;
        var mode = canvas.renderMode; var oldCamera = canvas.worldCamera; float distance = canvas.planeDistance;
        var target = RenderTexture.GetTemporary(1600, 900, 24); var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            camera.targetTexture = target; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(Output, "gamehud-mobile.png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget; RenderTexture.active = oldActive; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.Destroy(image);
            canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.planeDistance = distance;
        }
    }
    static void Gesture(JourneyMobileControls controls, string name, int id, Vector2 position) => Call(controls, name, id, position);
    static void Call(object value, string name, params object[] args) => value.GetType().GetMethod(name, Private).Invoke(value, args);
    static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, Private).GetValue(value);
    static void ResetLane(PlayerController player, int lane)
    {
        typeof(PlayerController).GetProperty("LaneIndex").GetSetMethod(true).Invoke(player, new object[] { lane });
        typeof(PlayerController).GetProperty("IsChangingLane").GetSetMethod(true).Invoke(player, new object[] { false });
        typeof(PlayerController).GetField("queuedLane", Private).SetValue(player, -1);
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Finish(bool ok, string message)
    {
        SessionState.SetBool(Key, false); Time.timeScale = 1;
        if (!string.IsNullOrEmpty(Output)) File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        if (ok) Debug.Log(message); else Debug.LogError(message); EditorApplication.Exit(ok ? 0 : 1);
    }
}

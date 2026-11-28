using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Use the isolated QA copy: real campaign cameras and UI, rendered at multiple phone ratios.
[InitializeOnLoad]
public static class JourneyMobileLayoutValidation
{
    const string Key = "JourneyMobileLayoutValidation";
    static readonly Vector2Int[] Sizes = {
        new Vector2Int(1280, 720), new Vector2Int(1560, 720), new Vector2Int(1600, 720),
        new Vector2Int(1760, 720), new Vector2Int(960, 720), new Vector2Int(1280, 720)
    };
    static readonly string[] Names = { "16-9", "19.5-9", "20-9", "22-9", "4-3", "16-9-return" };
    static readonly StringBuilder report = new StringBuilder();
    static int step, stage, sample;
    static double started;
    static string error;
    static RenderTexture target;
    static float viewHeight;
    static string Output => SessionState.GetString(Key + ".Output", "");

    static JourneyMobileLayoutValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated batch project.");
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-characterClarityOutput");
        Require(index >= 0 && index + 1 < args.Length && Path.IsPathRooted(args[index + 1]), "Missing output folder.");
        SessionState.SetString(Key + ".Output", args[index + 1]);
        Directory.CreateDirectory(Output);
        Require(PlayerSettings.defaultInterfaceOrientation == UIOrientation.AutoRotation
            && !PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown
            && PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight,
            "Build settings must support both landscape directions only.");
        Require(JourneySafeArea.Normalize(new Rect(), Vector2.zero) == new Rect(0, 0, 1, 1), "Invalid safe area must fall back to full screen.");
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (started == 0) started = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - started < 150, "Mobile layout validation timed out.");
            if (error != null) throw new Exception(error);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                Require(session.DebugEnterStage(stage), "Cannot load stage.");
                step = 1;
            }
            else if (step == 1)
            {
                if (session.State != JourneyState.Introduction || session.Course == null || PlayerController.Instance == null) return;
                session.Events.enabled = false;
                session.Settings.showTouchControls = true;
                PlayerController.Instance.DebugInvulnerable = true;
                session.BeginStage();
                session.TogglePause();
                Time.timeScale = 0;
                viewHeight = Camera.main.orthographicSize;
                sample = 0;
                session.UI.ShowHUD();
                PrepareView(session);
                step = 2;
            }
            else
            {
                VerifyView(session);
                ReleaseTarget();
                if (++sample < Sizes.Length) PrepareView(session);
                else
                {
                    report.AppendLine("PASS stage=" + stage + ": six aspect transitions at timeScale=0, immediate left clamp, stable vertical scale, safe-area HUD/dialogs/cards/test UI.");
                    if (++stage >= 6) { Finish(true, "MOBILE LAYOUT VALIDATION PASSED"); return; }
                    Require(session.DebugEnterStage(stage), "Cannot load next stage.");
                    step = 1;
                }
            }
        }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static void PrepareView(LifeJourneySession session)
    {
        var size = Sizes[sample];
        target = new RenderTexture(size.x, size.y, 24);
        Camera.main.targetTexture = target;
        foreach (var canvas in session.GetComponentsInChildren<Canvas>(true))
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1;
            // Match Overlay ordering when capturing through a RenderTexture camera.
            var layers = SortingLayer.layers;
            canvas.sortingLayerID = layers[layers.Length - 1].id;
        }
        // Reproduce a camera left of its valid range, then resize while paused.
        var position = Camera.main.transform.position;
        position.x = session.Course.ChunkBoundaryX - 2;
        Camera.main.transform.position = position;
    }

    static void VerifyView(LifeJourneySession session)
    {
        var camera = Camera.main;
        var follow = camera.GetComponent<CameraFollow>();
        follow.SendMessage("LateUpdate");
        Require(Mathf.Abs(camera.orthographicSize - viewHeight) < 0.001f, "Aspect change resized the character vertically.");
        float left = camera.transform.position.x - camera.orthographicSize * camera.aspect;
        Require(left >= session.Course.ChunkBoundaryX - 0.001f, "Camera still exposes the left background after resize while paused.");
        if (stage == 1)
            foreach (var background in session.Course.GetComponentsInChildren<JourneyBackgroundAlignment>())
                Require(camera.transform.position.y - viewHeight >= background.AuthoredBounds.min.y - 0.001f
                    && camera.transform.position.y + viewHeight <= background.AuthoredBounds.max.y + 0.001f,
                    "Camera shows blue above/below the replaced landscape.");
        var size = Sizes[sample];
        bool notchLeft = sample % 2 == 0;
        var safePixels = new Rect(notchLeft ? size.x * 0.07f : 0, size.y * 0.035f, size.x * 0.93f, size.y * 0.95f);
        foreach (var scaler in session.GetComponentsInChildren<CanvasScaler>(true))
            Require(scaler.matchWidthOrHeight == 1, "UI must keep height scaling across landscape ratios.");
        Canvas.ForceUpdateCanvases();
        var normalized = JourneySafeArea.Normalize(safePixels, size);
        foreach (var safe in session.GetComponentsInChildren<JourneySafeArea>(true))
        {
            safe.Apply(safePixels, size);
            var rect = (RectTransform)safe.transform;
            Require(Vector2.Distance(rect.anchorMin, normalized.min) < 0.0001f
                && Vector2.Distance(rect.anchorMax, normalized.max) < 0.0001f, "Safe-area anchors wrong after notch direction change.");
        }
        session.UI.SendMessage("AdaptLayout");
        session.GetComponent<JourneyDebugTools>().SendMessage("Update");
        Canvas.ForceUpdateCanvases();
        var hud = session.GetComponentInChildren<JourneyUI>().transform.Find("Journey Interface/Journey HUD/Safe area") as RectTransform;
        Require(hud != null, "HUD safe-area content is missing.");
        foreach (var button in hud.GetComponentsInChildren<Button>()) CheckInside((RectTransform)button.transform, hud);
        if (stage == 0 || stage == 1) Capture("stage-" + stage + "-" + Names[sample]);
        // Dialog dimmer stays full screen while its interactive content stays inside the notch.
        session.UI.ShowPause();
        var canvas = session.UI.transform.Find("Journey Interface") as RectTransform;
        var modal = canvas.Find("Journey Dialog") as RectTransform;
        var dialogSafe = modal.Find("Safe area") as RectTransform;
        Require(modal.anchorMin == Vector2.zero && modal.anchorMax == Vector2.one, "Dialog backdrop was shrunk to the safe area.");
        CheckInside(dialogSafe.Find("Content") as RectTransform, dialogSafe);
        if (stage == 1 && (sample == 3 || sample == 4))
        {
            ApplySafeAreas(session, safePixels, size);
            Capture("pause-" + Names[sample]);
            session.UI.HideForEvent();
            session.Events.Routes.ShowCollection(() => { });
            ApplySafeAreas(session, safePixels, size);
            var collectionPage = session.GetComponent<JourneyFlashcardPanel>().transform.Find("Flashcard Collection/Collection page") as RectTransform;
            Require(collectionPage.GetComponent<JourneySafeArea>() != null, "Collection safe area missing.");
            CheckInside(collectionPage, collectionPage.parent as RectTransform);
            Capture("collection-" + Names[sample]);
            session.GetComponent<JourneyFlashcardPanel>().Hide();
            Require(session.Events.Preview(session.Events.Settings.events[0].eventId, out string previewError), previewError);
            ApplySafeAreas(session, safePixels, size);
            var eventPage = session.GetComponent<JourneyEventPanel>().transform.Find("Life Event Interface/Event page") as RectTransform;
            Require(eventPage.GetComponent<JourneySafeArea>() != null, "Event safe area missing.");
            foreach (var button in eventPage.GetComponentsInChildren<Button>()) CheckInside((RectTransform)button.transform, eventPage);
            Capture("event-" + Names[sample]);
            session.Events.ClosePreview();
        }
        session.UI.ShowHUD();
    }

    static void ApplySafeAreas(LifeJourneySession session, Rect pixels, Vector2 size)
    {
        foreach (var safe in session.GetComponentsInChildren<JourneySafeArea>(true)) safe.Apply(pixels, size);
        Canvas.ForceUpdateCanvases();
    }

    static void CheckInside(RectTransform item, RectTransform safe)
    {
        var corners = new Vector3[4];
        item.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            var point = safe.InverseTransformPoint(corner);
            Require(point.x >= safe.rect.xMin - 1 && point.x <= safe.rect.xMax + 1
                && point.y >= safe.rect.yMin - 1 && point.y <= safe.rect.yMax + 1, item.name + " exceeds its safe area.");
        }
    }

    static void Capture(string name)
    {
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            Camera.main.Render(); RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), pixels.EncodeToPNG());
        }
        finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(pixels); }
    }

    static void ReleaseTarget()
    {
        if (Camera.main != null) Camera.main.targetTexture = null;
        if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); target = null; }
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        ReleaseTarget();
        report.AppendLine(message); File.WriteAllText(Path.Combine(Output, "validation.txt"), report.ToString());
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

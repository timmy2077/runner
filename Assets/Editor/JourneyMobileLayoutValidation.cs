using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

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
        session.GetComponent<JourneyDebugTools>().SendMessage("Update");
        Canvas.ForceUpdateCanvases();
        var hud = session.UI.HUDView.safeArea;
        Require(hud != null, "HUD safe-area content is missing.");
        foreach (var button in hud.GetComponentsInChildren<Button>()) CheckInside((RectTransform)button.transform, hud);
        if (stage == 0 || stage == 1) Capture("stage-" + stage + "-" + Names[sample]);
        // Dialog dimmer stays full screen while its interactive content stays inside the notch.
        session.UI.ShowPause();
        var dialog = session.UI.CurrentView;
        var dialogSafe = dialog.safeArea;
        Require(dialog.canvas.GetComponent<Image>() != null, "Dialog full-screen backdrop missing.");
        CheckInside(dialog.content, dialogSafe);
        if (stage == 1 && (sample == 3 || sample == 4))
        {
            ApplySafeAreas(session, safePixels, size);
            Capture("pause-" + Names[sample]);
            session.UI.HideForEvent();
            session.Events.Routes.ShowCollection(() => { });
            ApplySafeAreas(session, safePixels, size);
            var collectionPage = session.GetComponent<JourneyFlashcardPanel>().View.screen.safeArea;
            Require(collectionPage.GetComponent<JourneySafeArea>() != null, "Collection safe area missing.");
            CheckInside(collectionPage, collectionPage.parent as RectTransform);
            Capture("collection-" + Names[sample]);
            session.GetComponent<JourneyFlashcardPanel>().Hide();
            Require(session.Events.Preview(session.Events.Settings.events[0].eventId, out string previewError), previewError);
            ApplySafeAreas(session, safePixels, size);
            var eventPage = session.GetComponent<JourneyEventPanel>().View.safeArea;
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
        var eventView = session.GetComponent<JourneyEventPanel>().View;
        if (eventView != null) LayoutRebuilder.ForceRebuildLayoutImmediate(eventView.safeArea);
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

// Real UGUI render and interaction checks, independent of the gameplay-camera audit above.
[InitializeOnLoad]
public static class JourneyEventCardValidation
{
    const string Key = "JourneyEventCardValidation";
    static readonly Vector2Int[] Sizes = { new Vector2Int(1280,720), new Vector2Int(1600,720), new Vector2Int(1760,720), new Vector2Int(960,720), new Vector2Int(1280,720), new Vector2Int(1560,720), new Vector2Int(1280,720) };
    static int step, sample, eventIndex;
    static double began;
    static string error, runBefore;
    static RenderTexture target;
    static string Output => SessionState.GetString(Key + ".Output", "");

    static void CheckPrefabRoundTrip()
    {
        var settings = AssetDatabase.LoadAssetAtPath<LifeEventSettings>("Assets/Resources/LifeEventSettings.asset");
        Require(settings != null && settings.panelPrefab != null && settings.panelPrefab.HasBindings, "Event UI prefab is not connected.");
        Require(AssetDatabase.GetAssetPath(settings.panelPrefab) == JourneyEventPanelPrefabBuilder.Path, "Unexpected event UI prefab.");
        var authored = PrefabUtility.LoadPrefabContents(JourneyEventPanelPrefabBuilder.Path);
        const string copyPath = "Assets/__EventUIPrefabEditQA.prefab";
        try
        {
            var view = authored.GetComponent<JourneyEventPanelView>();
            Require(!view.useSettingsAppearance, "Prefab styling must win by default.");
            view.choices[0].title.name = "用户改名标题";
            view.choices[0].title.fontSize = 31;
            view.choices[0].artwork.color = new Color(.8f,.9f,1);
            view.choices[0].artwork.rectTransform.anchoredPosition += Vector2.right * 7;
            PrefabUtility.SaveAsPrefabAsset(authored, copyPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(authored); }
        var saved = PrefabUtility.LoadPrefabContents(copyPath);
        try
        {
            var view = saved.GetComponent<JourneyEventPanelView>();
            Require(view.HasBindings && view.choices[0].title.name == "用户改名标题" && view.choices[0].title.fontSize == 31
                && view.choices[0].artwork.color == new Color(.8f,.9f,1), "Prefab edits did not survive save/reload.");
            File.AppendAllText(Path.Combine(Output,"cases.txt"), "PREFAB: PASS Chinese editable hierarchy, serialized bindings, save/reload with renamed nodes and authored styles\n");
        }
        finally { PrefabUtility.UnloadPrefabContents(saved); AssetDatabase.DeleteAsset(copyPath); }
    }

    static void CheckAuthoredEditsSurvive(JourneyEventPanel panel)
    {
        var view = panel.View; var card = view.choices[0];
        float oldSize = card.title.fontSize; var oldColor = card.artwork.color; var oldPosition = card.artwork.rectTransform.anchoredPosition;
        string oldName = card.title.name;
        var extra = new GameObject("用户自加装饰", typeof(RectTransform)); extra.transform.SetParent(view.choicePage.transform,false);
        int children = view.GetComponentsInChildren<Transform>(true).Length;
        card.title.fontSize = 27; card.title.name = "用户改名标题";
        card.artwork.color = new Color(.8f,.9f,1); card.artwork.rectTransform.anchoredPosition = oldPosition + Vector2.right * 7;
        panel.Show(); panel.Hide(); panel.Show();
        Require(panel.View == view && view.GetComponentsInChildren<Transform>(true).Length == children
            && card.title.fontSize == 27 && card.title.name == "用户改名标题" && card.artwork.color == new Color(.8f,.9f,1)
            && card.artwork.rectTransform.anchoredPosition == oldPosition + Vector2.right * 7,
            "Opening the event rebuilt or overwrote user-authored prefab elements.");
        card.title.fontSize = oldSize; card.title.name = oldName; card.artwork.color = oldColor; card.artwork.rectTransform.anchoredPosition = oldPosition;
        UnityEngine.Object.DestroyImmediate(extra); Canvas.ForceUpdateCanvases();
        File.AppendAllText(Path.Combine(Output,"cases.txt"), "PREFAB: PASS repeated open/hide preserves positions, fonts, image tint, renamed nodes and extra decoration\n");
    }

    static JourneyEventCardValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) error = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Run in the isolated QA project.");
        var args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-characterClarityOutput");
        Require(at >= 0 && at + 1 < args.Length, "Missing output folder.");
        SessionState.SetString(Key + ".Output", args[at + 1]); Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "cases.txt"), "");
        CheckPrefabRoundTrip();
        foreach (string asset in new[] { "CardFrame", "ConfirmButton", "Crown", "HeadingFlourish", "Halftone", "Guard", "Observe", "Recovery" })
            Require(Resources.Load<Sprite>("JourneyUI/EventChoice/" + asset) != null, "Missing choice art: " + asset);
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity"); EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - began < 180, "Choice UI validation timed out.");
            if (error != null) throw new Exception(error);
            if (!Application.isPlaying) return;
            var session = LifeJourneySession.Instance; if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                Require(session.DebugEnterStage(1), "Cannot enter childhood."); step = 1; return;
            }
            if (step == 1)
            {
                if (session.State != JourneyState.Introduction || session.Course == null || PlayerController.Instance == null) return;
                session.Events.enabled = false; session.BeginStage(); session.TogglePause();
                PlayerController.Instance.DebugInvulnerable = true;
                runBefore = JsonUtility.ToJson(session.Run);
                Prepare(session); CheckAuthoredEditsSurvive(session.GetComponent<JourneyEventPanel>()); step = 2; return;
            }
            if (step == 2)
            {
                Layout(session);
                var panel = session.GetComponent<JourneyEventPanel>();
                var view = panel.View;
                var root = view.content;
                Require(root != null, "Missing redesigned choice panel.");
                var choices = view.choices;
                var confirm = view.confirm;
                Require(choices.Length == 3 && !confirm.interactable && session.Events.SelectedIndex == -1, "Choice must require an explicit selection.");
                float lastRight = float.NegativeInfinity;
                for (int i = 0; i < 3; i++)
                {
                    var card = choices[i].button.transform as RectTransform;
                    Inside(card, root);
                    Require(card.anchoredPosition.x > lastRight, "Choice cards overlap or fail to stay in three columns.");
                    lastRight = card.anchoredPosition.x + card.rect.width - 1;
                    Require(card.GetComponent<Image>().sprite.name == "CardFrame", "Reference frame missing.");
                    Require(choices[i].artwork.sprite != null, "Empty choice illustration.");
                    foreach (var text in card.GetComponentsInChildren<Text>())
                    {
                        Require(!string.IsNullOrWhiteSpace(text.text), "Empty choice text.");
                        if (text == choices[i].title || text == choices[i].answer)
                            Require(text.preferredHeight <= text.rectTransform.rect.height + 2, "Card title/answer was clipped: " + text.text);
                    }
                    var effect = choices[i].effect;
                    Require(effect.color.r < .5f && effect.richText, "Effect must use dark ink and green numeric accents.");
                    var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                    var screenPoint = RectTransformUtility.WorldToScreenPoint(Camera.main, card.TransformPoint(card.rect.center));
                    pointer.position = screenPoint;
                    var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
                    Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == card.GetComponent<Button>(),
                        "Card touch hit was blocked: " + i + " screen=" + screenPoint + " hit=" + (hits.Count > 0 ? hits[0].gameObject.name : "none") + " rect=" + card.rect);
                    UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                    Require(session.Events.SelectedIndex == i && confirm.interactable, "Touch selection failed.");
                    for (int j = 0; j < 3; j++)
                        Require(choices[j].selectedMark.activeSelf == (i == j), "Selected check mismatch.");
                }
                foreach (var button in root.GetComponentsInChildren<Button>()) Inside(button.transform as RectTransform, root);
                if (eventIndex == 0 || session.Events.Pending.snapshot.kind == LifeChoiceKind.Direction)
                    Capture(session.Events.Pending.snapshot.eventId + "-" + Sizes[sample].x + (sample == 4 ? "-notch-left" : sample == 6 ? "-notch-right" : ""));
                // Long localized text stays scrollable rather than covering the footer.
                var scroll = choices[0].scroll;
                var words = scroll.content.GetComponent<Text>();
                words.text = new string('长', 400); Canvas.ForceUpdateCanvases();
                Require(scroll.content.rect.height > scroll.viewport.rect.height && scroll.vertical, "Long descriptions must scroll.");
                scroll.verticalNormalizedPosition = 0;
                confirm.onClick.Invoke();
                Require(session.State == JourneyState.EventResult && session.Events.Pending.committed, "Confirm did not open result.");
                step = 3; return;
            }
            Layout(session);
            if (eventIndex == 0 && sample == 0) Capture("confirmed-result-1280");
            session.Events.Continue();
            Require(session.State == JourneyState.Paused && !session.Events.IsPreview && JsonUtility.ToJson(session.Run) == runBefore, "Preview changed the run or failed to return.");
            File.AppendAllText(Path.Combine(Output, "cases.txt"), session.Events.Settings.events[eventIndex].eventId + " " + Sizes[sample].x + ": PASS three columns, safe area, three selections, scroll and confirm/result/return\n");
            if (++eventIndex >= session.Events.Settings.events.Length) { eventIndex = 0; sample++; }
            if (sample >= Sizes.Length) { Finish(true, "EVENT CARDS VALIDATION PASSED"); return; }
            Prepare(session); step = 2;
        }
        catch (Exception exception) { if (target != null && Camera.main != null) Capture("failed"); Finish(false, exception.ToString()); }
    }

    static void Prepare(LifeJourneySession session)
    {
        if (target != null) { Camera.main.targetTexture = null; target.Release(); UnityEngine.Object.DestroyImmediate(target); }
        var size = Sizes[sample]; target = new RenderTexture(size.x, size.y, 24); Camera.main.targetTexture = target;
        foreach (var canvas in session.GetComponentsInChildren<Canvas>(true))
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = 1;
            var layers = SortingLayer.layers; canvas.sortingLayerID = layers[layers.Length - 1].id;
        }
        Require(session.Events.Preview(session.Events.Settings.events[eventIndex].eventId, out string previewError), previewError);
    }

    static void Layout(LifeJourneySession session)
    {
        Canvas.ForceUpdateCanvases();
        var size = Sizes[sample]; var pixels = sample == 4 ? new Rect(88, 22, size.x-112, size.y-40)
            : sample == 6 ? new Rect(24, 22, size.x-112, size.y-40) : new Rect(0,0,size.x,size.y);
        foreach (var safe in session.GetComponentsInChildren<JourneySafeArea>(true)) safe.Apply(pixels, size);
        LayoutRebuilder.ForceRebuildLayoutImmediate(session.GetComponent<JourneyEventPanel>().View.safeArea);
        Canvas.ForceUpdateCanvases();
    }

    static void Inside(RectTransform item, RectTransform safe)
    {
        var corners = new Vector3[4]; item.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            var p = safe.InverseTransformPoint(corner);
            Require(p.x >= safe.rect.xMin - 1 && p.x <= safe.rect.xMax + 1 && p.y >= safe.rect.yMin - 1 && p.y <= safe.rect.yMax + 1, item.name + " exceeds choice safe area.");
        }
    }

    static void Capture(string name)
    {
        var previous = RenderTexture.active; var pixels = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try
        {
            Canvas.ForceUpdateCanvases(); Camera.main.Render(); RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),pixels.EncodeToPNG());
        }
        finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(pixels); }
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key,false);
        if (Camera.main != null) Camera.main.targetTexture = null;
        if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
        File.WriteAllText(Path.Combine(Output,"validation.txt"),message);
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

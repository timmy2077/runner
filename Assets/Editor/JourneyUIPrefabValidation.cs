using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Real prefab serialization, campaign button flows, safe-area geometry and rendered screenshots.
[InitializeOnLoad]
public static class JourneyUIPrefabValidation
{
    const string Key = "JourneyUIPrefabValidation";
    static readonly StringBuilder report = new StringBuilder();
    static readonly Vector2Int[] Sizes = { new Vector2Int(1280,720), new Vector2Int(1600,720), new Vector2Int(1760,720), new Vector2Int(960,720) };
    static int step, capture;
    static double began, resumeBegan;
    static string failure;
    static RenderTexture target;
    static JourneyScreenView pendingView;
    static string Output => SessionState.GetString(Key + ".Output", "");

    static JourneyUIPrefabValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (!SessionState.GetBool(Key, false) || (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)) return;
            if (message.Contains("JourneyEventPanelView 存在空引用"))
                report.AppendLine("KNOWN PRE-EXISTING: authored EventChoicePanel has missing bindings; excluded from these 14 screens.");
            else failure = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Use an isolated QA project.");
        var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-characterClarityOutput");
        Require(index >= 0 && index + 1 < args.Length, "Missing output path.");
        SessionState.SetString(Key + ".Output", args[index + 1]); Directory.CreateDirectory(Output);
        try { ValidateAssets(); }
        catch (Exception exception) { Finish(false, exception.ToString()); return; }
        SessionState.SetString(Key + ".AssetReport", report.ToString());
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void ValidateAssets()
    {
        var catalog = JourneyUIPrefabs.Load(); Require(catalog != null, "UI catalog missing.");
        Require(catalog.screens.Length == Enum.GetValues(typeof(JourneyScreenId)).Length && catalog.flashcardItem != null, "Expected all screen prefabs and one list item.");
        var hashes = new Dictionary<string, byte[]>();
        foreach (JourneyScreenId id in Enum.GetValues(typeof(JourneyScreenId)))
        {
            var view = catalog.Find(id); Require(view != null, "Missing screen: " + id);
            string path = AssetDatabase.GetAssetPath(view); hashes[path] = File.ReadAllBytes(path);
            Require(PrefabUtility.IsPartOfPrefabAsset(view), id + " is not a prefab asset.");
            Require(view.canvas != null && view.safeArea != null && view.content != null, id + " root bindings incomplete.");
            Require(view.safeArea.GetComponent<JourneySafeArea>() != null ||
                (id == JourneyScreenId.FirstJourneyIntroduction && view.safeArea.GetComponent<AspectRatioFitter>() != null), id + " safe-area or cinematic frame component missing.");
            foreach (var transform in view.GetComponentsInChildren<Transform>(true))
                Require(transform.name.All(c => c < 128), id + " has a non-English node: " + transform.name);
            foreach (var text in view.GetComponentsInChildren<Text>(true)) Require(text.font != null, id + " font missing.");
            var used = new HashSet<JourneyUIAction>();
            foreach (var action in view.actions)
                Require(action != null && action.button != null && (action.caption != null || id == JourneyScreenId.GameHUD) && used.Add(action.action), id + " button binding missing or duplicated.");
            if (id != JourneyScreenId.GameHUD && id != JourneyScreenId.FlashcardCollection && id != JourneyScreenId.FirstJourneyIntroduction
                && id != JourneyScreenId.NamingPanel && id != JourneyScreenId.WelcomeLetterPanel)
                Require(view.title != null && view.body != null && (id == JourneyScreenId.StageIntroduction || view.bodyScroll != null), id + " text bindings missing.");
            if (id == JourneyScreenId.GameHUD) Require(view.progressFill.sprite != null, "Filled progress Image requires a sprite.");
            ValidateSaveReload(view);
        }
        JourneyUIPrefabBuilder.CreateMissing();
        foreach (var pair in hashes) Require(pair.Value.SequenceEqual(File.ReadAllBytes(pair.Key)), "Builder overwrote an existing authored prefab: " + pair.Key);
        AssetDatabase.DeleteAsset("Assets/UIPrefabValidationTemp");
        report.AppendLine("PASS: 14 real prefab assets, English nodes, fonts, actions, save/reload with renamed and restyled nodes; builder leaves existing assets intact.");
    }

    static void ValidateSaveReload(JourneyScreenView prefab)
    {
        const string folder = "Assets/UIPrefabValidationTemp";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "UIPrefabValidationTemp");
        string path = folder + "/" + prefab.screen + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
        try
        {
            var view = root.GetComponent<JourneyScreenView>();
            var label = view.title != null ? view.title : view.stage;
            label.name = "UserRenamedLabel"; label.fontSize = 17; label.color = Color.magenta;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var loaded = AssetDatabase.LoadAssetAtPath<JourneyScreenView>(path);
        var saved = loaded.title != null ? loaded.title : loaded.stage;
        Require(saved.name == "UserRenamedLabel" && saved.fontSize == 17 && saved.color == Color.magenta, "Edited serialized bindings or appearance lost.");
        AssetDatabase.DeleteAsset(path);
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (began == 0) { began = EditorApplication.timeSinceStartup; report.Insert(0, SessionState.GetString(Key + ".AssetReport", "")); }
            Require(EditorApplication.timeSinceStartup - began < 150, "UI checks timed out.");
            if (failure != null) throw new InvalidOperationException(failure);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                var ui = session.UI;
                Click(ui, JourneyUIAction.Settings); Require(ui.CurrentView.screen == JourneyScreenId.SettingsPanel, "Settings navigation failed.");
                ui.CurrentView.volume.value = .23f; Require(Mathf.Abs(ui.Volume - .23f) < .001f && Mathf.Abs(AudioListener.volume - .23f) < .001f, "Volume not applied.");
                Click(ui, JourneyUIAction.Back); Require(ui.CurrentView.screen == JourneyScreenId.MainMenu, "Settings return failed.");
                Click(ui, JourneyUIAction.Collection);
                var collection = session.GetComponent<JourneyFlashcardPanel>();
                Require(collection.View.gameObject.activeSelf, "Menu collection button failed.");
                collection.View.screen.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(ui.CurrentView.screen == JourneyScreenId.MainMenu, "Collection return failed.");
                Click(ui, JourneyUIAction.StartJourney); step = 1;
            }
            else if (step == 1)
            {
                if (session.State != JourneyState.Introduction || PlayerController.Instance == null || session.Course == null) return;
                session.Events.enabled = false; session.Settings.showTouchControls = true;
                PlayerController.Instance.DebugInvulnerable = true;
                session.BeginStage(); Click(session.UI, JourneyUIAction.Pause);
                Require(session.State == JourneyState.Paused, "HUD pause button failed.");
                CheckFlows(session); CheckPreservation(session);
                step = 2;
            }
            else if (step == 2)
            {
                int screenIndex = capture / Sizes.Length, sizeIndex = capture % Sizes.Length;
                var id = (JourneyScreenId)screenIndex;
                pendingView = Show(session, id);
                PrepareRender(session, Sizes[sizeIndex]);
                step = 4;
            }
            else if (step == 4)
            {
                int sizeIndex = capture % Sizes.Length;
                RenderAndCheck(session, pendingView, Sizes[sizeIndex], sizeIndex % 2 == 0);
                report.AppendLine("PASS: " + pendingView.screen + " " + Sizes[sizeIndex] + " safe-area geometry, visible buttons and rendering.");
                step = 2;
                if (++capture == Enum.GetValues(typeof(JourneyScreenId)).Length * Sizes.Length)
                {
                    ReleaseTarget(); session.UI.ShowPause(); Click(session.UI, JourneyUIAction.Resume);
                    Require(session.UI.CurrentView.screen == JourneyScreenId.ResumeCountdown, "Resume did not show countdown.");
                    resumeBegan = EditorApplication.timeSinceStartup; step = 3;
                }
            }
            else if (step == 3)
            {
                if (session.State != JourneyState.Playing) return;
                Require(EditorApplication.timeSinceStartup - resumeBegan >= 2.8, "Resume skipped the three-second delay.");
                Require(session.UI.CurrentView.screen == JourneyScreenId.GameHUD, "Countdown did not restore HUD.");
                session.TogglePause(); Finish(true, "UI PREFABS VALIDATION PASSED");
            }
        }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static void CheckFlows(LifeJourneySession session)
    {
        var ui = session.UI;
        ui.ShowPause(); Require(Mathf.Abs(ui.CurrentView.volume.value - .23f) < .001f, "Pause volume did not sync.");
        Click(ui, JourneyUIAction.Memories); Require(ui.CurrentView.screen == JourneyScreenId.MemoryPanel, "Memory navigation failed.");
        Require(!ui.CurrentView.Find(JourneyUIAction.Previous).button.gameObject.activeSelf, "First memory has previous page.");
        for (int i = 0; i < 5; i++) Click(ui, JourneyUIAction.Next);
        Require(!ui.CurrentView.Find(JourneyUIAction.Next).button.gameObject.activeSelf, "Last memory has next page.");
        Click(ui, JourneyUIAction.Back); Require(ui.CurrentView.screen == JourneyScreenId.PausePanel, "Memory back failed.");
        Click(ui, JourneyUIAction.History); Require(!ui.CurrentView.Find(JourneyUIAction.Next).button.gameObject.activeSelf, "Empty choice history is pageable.");
        session.Run.lifeEvents.choices.Add(new LifeEventChoiceRecord { eventId = "QA1", optionId = "O1", title = "QA First", prompt = "问题一", answer = "答案一", traitName = "经历一", plannedEffect = "效果一" });
        session.Run.lifeEvents.choices.Add(new LifeEventChoiceRecord { eventId = "QA2", optionId = "O2", title = "QA Second", prompt = new string('长', 1200), answer = "答案二", traitName = "经历二", plannedEffect = "效果二" });
        ui.ShowEventHistory(0, ui.ShowPause); Click(ui, JourneyUIAction.Next);
        Require(ui.CurrentView.title.text.Contains("QA Second"), "History next failed.");
        Click(ui, JourneyUIAction.Previous); Require(ui.CurrentView.title.text.Contains("QA First"), "History previous failed.");
        Click(ui, JourneyUIAction.Back); Require(ui.CurrentView.screen == JourneyScreenId.PausePanel, "History back failed.");
        ui.ShowEnding(); Click(ui, JourneyUIAction.Memories); Click(ui, JourneyUIAction.Back);
        Require(ui.CurrentView.screen == JourneyScreenId.EndingPanel, "Ending review back failed.");
        var player = PlayerController.Instance; player.SetDebugAllSkills(true);
        ui.ShowHUD(); var hud = ui.HUDView;
        foreach (var pair in new[] { new { action = JourneyUIAction.Stop, field = "touchStop" }, new { action = JourneyUIAction.Sprint, field = "touchSprint" }, new { action = JourneyUIAction.Slide, field = "touchSlide" } })
        {
            var hold = hud.Find(pair.action).hold;
            hold.OnPointerDown(new PointerEventData(EventSystem.current));
            var field = typeof(PlayerController).GetField(pair.field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Require((bool)field.GetValue(player), pair.action + " hold did not reach player.");
            ui.ShowPause(); Require(!(bool)field.GetValue(player), pair.action + " stayed held after hiding HUD.");
            ui.ShowHUD();
        }
        var panel = session.GetComponent<JourneyFlashcardPanel>();
        panel.Show(ui.ShowMenu);
        if (panel.View.book != null)
        {
            var book = panel.View.book;
            var group = book.groups.First(g => !g.boss && g.stage == LifeStage.Childhood);
            var slot = group.slots[0];
            Require(slot.locked.activeSelf && !slot.card.gameObject.activeSelf, "Locked book card state wrong.");
            JourneyFlashcardCollection.Unlock(session.Events.Routes.Settings.routes[0].routeId);
            int nodeCount = book.GetComponentsInChildren<Transform>(true).Length;
            panel.Hide(); panel.Show(ui.ShowMenu);
            Require(slot.card.gameObject.activeSelf && !slot.locked.activeSelf, "Unlocked book card state wrong.");
            panel.Hide(); panel.Show(ui.ShowMenu);
            Require(book.GetComponentsInChildren<Transform>(true).Length == nodeCount, "Book duplicated nodes on reopen.");
            panel.Hide();
        }
        else
        {
        int itemCount = panel.View.list.childCount;
        Require(itemCount == session.Events.Routes.Settings.routes.Length, "Collection entries missing.");
        var firstRoute = session.Events.Routes.Settings.routes[0];
        Require(panel.View.lockedArtwork.gameObject.activeSelf && !panel.View.artwork.gameObject.activeSelf, "Locked detail state wrong.");
        JourneyFlashcardCollection.Unlock(firstRoute.routeId); panel.Hide(); panel.Show(ui.ShowMenu);
        Require(panel.View.artwork.gameObject.activeSelf && !panel.View.lockedArtwork.gameObject.activeSelf, "Unlocked detail state wrong.");
        panel.Hide(); panel.Show(ui.ShowMenu); Require(panel.View.list.childCount == itemCount, "Collection duplicated items on reopen."); panel.Hide();
        }
        report.AppendLine("PASS: menu/settings/back, shared volume, actual campaign start/pause, six memory pages, empty and populated history, ending returns, three hold buttons release, locked/unlocked collection and item reuse.");
    }

    static void CheckPreservation(LifeJourneySession session)
    {
        foreach (JourneyScreenId id in Enum.GetValues(typeof(JourneyScreenId)))
        {
            var view = Show(session, id); var text = view.title != null ? view.title : view.stage;
            if (text == null) text = view.GetComponentInChildren<Text>(true); // Scroll-only opening has no title card.
            Require(text != null, id + " has no editable text to check.");
            var oldColor = text.color; float oldSize = text.fontSize; string oldName = text.name;
            var oldPosition = text.rectTransform.anchoredPosition;
            text.name = "UserNode"; text.fontSize = 17; text.color = Color.magenta;
            text.rectTransform.anchoredPosition = new Vector2(3, 4);
            Show(session, JourneyScreenId.LoadingPanel); Show(session, id);
            Require(text.fontSize == 17 && text.color == Color.magenta && text.name == "UserNode" && text.rectTransform.anchoredPosition == new Vector2(3, 4), id + " controller reset authored visual settings.");
            text.name = oldName; text.fontSize = oldSize; text.color = oldColor; text.rectTransform.anchoredPosition = oldPosition;
        }
        report.AppendLine("PASS: reopening all 14 screens preserves edited node names, font size, color and text position.");
    }

    static JourneyScreenView Show(LifeJourneySession session, JourneyScreenId id)
    {
        var ui = session.UI; var panel = session.GetComponent<JourneyFlashcardPanel>(); panel.Hide();
        switch (id)
        {
            case JourneyScreenId.MainMenu: ui.ShowMenu(); break;
            case JourneyScreenId.SettingsPanel: ui.ShowSettings(); break;
            case JourneyScreenId.StageIntroduction: ui.ShowIntroduction(session.Profile); break;
            case JourneyScreenId.FirstJourneyIntroduction:
                ui.ShowFirstIntroduction(null);
                ui.CurrentView.GetComponent<JourneyFirstIntroductionView>().SetBrowseProgress(.2f);
                break;
            case JourneyScreenId.GameHUD: ui.ShowHUD(); break;
            case JourneyScreenId.PausePanel: ui.ShowPause(); break;
            case JourneyScreenId.ResumeCountdown: ui.ShowResumeCountdown(); ui.SetCountdown(2); break;
            case JourneyScreenId.DeathPanel: ui.ShowDeath("人生不能倒带，但可以重活一世。"); break;
            case JourneyScreenId.StageTransition: ui.ShowTransition(session.Settings.stages[0], session.Settings.stages[1]); break;
            case JourneyScreenId.EndingPanel: ui.ShowEnding(); break;
            case JourneyScreenId.MemoryPanel: ui.ShowPause(); Click(ui, JourneyUIAction.Memories); break;
            case JourneyScreenId.ChoiceHistoryPanel: ui.ShowEventHistory(1, ui.ShowPause); break;
            case JourneyScreenId.LoadingPanel: ui.ShowLoading(); break;
            case JourneyScreenId.FlashcardCollection: ui.HideForEvent(); panel.Show(ui.ShowMenu); return panel.View.screen;
        }
        Require(ui.CurrentView != null && ui.CurrentView.screen == id, "Wrong visible screen: " + id);
        return ui.CurrentView;
    }

    static void PrepareRender(LifeJourneySession session, Vector2Int size)
    {
        ReleaseTarget(); target = new RenderTexture(size.x, size.y, 24); Camera.main.targetTexture = target;
        var testRoot = session.transform.Find("Journey Test Interface"); if (testRoot != null) testRoot.gameObject.SetActive(false);
        foreach (var canvas in session.GetComponentsInChildren<Canvas>(true))
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = Camera.main; canvas.planeDistance = 1;
            var layers = SortingLayer.layers; canvas.sortingLayerID = layers[layers.Length - 1].id;
        }
    }

    static void RenderAndCheck(LifeJourneySession session, JourneyScreenView view, Vector2Int size, bool notchLeft)
    {
        Canvas.ForceUpdateCanvases();
        var pixels = new Rect(notchLeft ? size.x * .07f : 0, size.y * .035f, size.x * .93f, size.y * .95f);
        view.safeArea.GetComponent<JourneySafeArea>().Apply(pixels, size);
        LayoutRebuilder.ForceRebuildLayoutImmediate(view.safeArea); Canvas.ForceUpdateCanvases();
        CheckInside(view.content, view.safeArea);
        foreach (var binding in view.actions)
            if (binding.button.gameObject.activeInHierarchy) { CheckInside((RectTransform)binding.button.transform, view.safeArea); Require(((RectTransform)binding.button.transform).rect.width > 25, "Button collapsed."); }
        if (view.bodyScroll != null)
        {
            Require(view.bodyScroll.viewport.rect.height > 30, "Body scroll viewport collapsed.");
            if (view.screen == JourneyScreenId.ChoiceHistoryPanel)
                Require(view.bodyScroll.content.rect.height > view.bodyScroll.viewport.rect.height, "Long history content did not grow for scrolling.");
        }
        if (view.volume != null)
        {
            var slider = (RectTransform)view.volume.transform;
            Require(view.volume.handleRect.rect.height <= slider.rect.height + 1, "Slider handle exceeds its track height.");
            var volumeLabel = view.content.Find("VolumeLabel").GetComponentInChildren<Text>();
            Require(volumeLabel.rectTransform.rect.height >= volumeLabel.preferredHeight - 1, "Volume label text is clipped.");
        }
        if (view.screen == JourneyScreenId.FlashcardCollection)
        {
            var detail = session.GetComponent<JourneyFlashcardPanel>().View;
            CheckInside((RectTransform)detail.detailContent.transform, (RectTransform)detail.detailContent.transform.parent);
        }
        var previous = RenderTexture.active; var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        try
        {
            Camera.main.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Output, view.screen + "-" + size.x + ".png"), image.EncodeToPNG());
        }
        finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(image); }
    }

    static void CheckInside(RectTransform rect, RectTransform safe)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            var p = safe.InverseTransformPoint(corner);
            Require(p.x >= safe.rect.xMin - 1 && p.x <= safe.rect.xMax + 1 && p.y >= safe.rect.yMin - 1 && p.y <= safe.rect.yMax + 1, rect.name + " exceeds safe area.");
        }
    }
    static void Click(JourneyUI ui, JourneyUIAction action) => ui.CurrentView.Find(action).button.onClick.Invoke();
    static void ReleaseTarget()
    {
        if (Camera.main != null) Camera.main.targetTexture = null;
        if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); target = null; }
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); ReleaseTarget();
        report.AppendLine(message); File.WriteAllText(Path.Combine(Output, "validation.txt"), report.ToString());
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

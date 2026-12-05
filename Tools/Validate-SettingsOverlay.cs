using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SettingsOverlayValidation
{
    const string Key = "SettingsOverlayValidation.Active";
    static int step;
    static double began;
    static string failure;
    static string Output => SessionState.GetString(Key + ".Output", "");
    static SettingsOverlayValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => {
            if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure = m + "\n" + s;
        };
    }
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new Exception("Run only in isolated QA project");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-overlayOutput") + 1]);
            Directory.CreateDirectory(Output);
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - began < 90, "Timed out at step " + step);
            Require(failure == null, failure);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            var ui = session.UI;
            var menu = ui.GetView(JourneyScreenId.MainMenu);
            var settings = ui.GetView(JourneyScreenId.SettingsPanel);
            if (step == 0 && session.State == JourneyState.Menu)
            {
                var group = menu.GetComponent<CanvasGroup>();
                Require(group != null, "Authored menu lacks input CanvasGroup");
                Require(settings.canvas.sortingOrder > menu.canvas.sortingOrder, "Settings must draw above menu");
                var image = settings.GetComponent<Image>();
                var color = image.color;
                image.color = new Color(color.r, color.g, color.b, 0);
                for (int i = 0; i < 3; i++)
                {
                    ui.ShowMenu();
                    Click(menu, JourneyUIAction.Settings);
                    Require(ui.CurrentView == settings && menu.gameObject.activeInHierarchy, "Menu was hidden behind settings");
                    Require(settings.gameObject.activeInHierarchy && image.color.a == 0, "Settings alpha overridden");
                    Require(!group.interactable && !group.blocksRaycasts, "Menu input remained enabled");
                    Require(!menu.Find(JourneyUIAction.StartJourney).button.IsInteractable(), "Keyboard could activate background menu");
                    ui.ShowSettings(); // Reopening an existing modal must retain its original return target.
                    Click(settings, JourneyUIAction.Back);
                    Require(ui.CurrentView == menu && !settings.gameObject.activeSelf && group.interactable && group.blocksRaycasts,
                        "Closing settings did not restore menu/input");
                }
                ui.ShowSettings();
                Require(!menu.Find(JourneyUIAction.Collection).button.IsInteractable(), "Background collection input active");
                step = 1; // Give newly enabled graphics a render before testing their raycast depth.
            }
            else if (step == 1)
            {
                var data = new PointerEventData(EventSystem.current) { position = new Vector2(5, 5) };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(data, hits);
                Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(settings.transform), "Transparent overlay allowed click-through");
                Render(menu, settings);
                ui.ShowLoading();
                Require(!menu.gameObject.activeSelf && menu.GetComponent<CanvasGroup>().interactable,
                    "Changing screens left backdrop alive or disabled");
                ui.ShowMenu(); ui.ShowSettings(); ui.HideForEvent();
                Require(!menu.gameObject.activeSelf && !settings.gameObject.activeSelf, "HideForEvent left backdrop alive");
                ui.ShowMenu(); ui.ShowSettings(); ui.HideModal();
                Require(!menu.gameObject.activeSelf && !settings.gameObject.activeSelf, "HideModal left backdrop alive");
                ui.ShowMenu();
                Require(session.DebugEnterStage(1), "Could not enter gameplay");
                step = 2;
            }
            else if (step == 2 && session.IsPlaying)
            {
                ui.ShowSettings();
                Require(session.State == JourneyState.Paused && Time.timeScale == 0, "In-game settings did not pause");
                Require(!menu.gameObject.activeSelf, "Main menu leaked into gameplay settings");
                Click(settings, JourneyUIAction.Back);
                Require(ui.CurrentView.screen == JourneyScreenId.ResumeCountdown, "In-game close lost resume countdown");
                step = 3;
            }
            else if (step == 3 && session.IsPlaying)
            {
                session.TogglePause();
                ui.ShowSettings();
                Require(ui.CurrentView == settings && !menu.gameObject.activeSelf, "Pause settings backdrop incorrect");
                Click(settings, JourneyUIAction.Back);
                Require(ui.CurrentView.screen == JourneyScreenId.PausePanel && session.State == JourneyState.Paused,
                    "Pause settings close did not return to pause");
                Finish(true, "SETTINGS OVERLAY VALIDATION PASSED: actual main menu stays visible behind zero-alpha settings; three open/close cycles restore input; mouse and keyboard cannot activate background menu; repeated open preserves return; alternate screen/HideForEvent/HideModal clear backdrop; gameplay still pauses and resumes with countdown, pause entry returns to pause; authored alpha/layout preserved. Preview: SettingsOverMenu.png.");
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void Click(JourneyScreenView view, JourneyUIAction action)
    {
        var button = view.Find(action)?.button;
        Require(button != null && button.IsInteractable(), "Unavailable action: " + action);
        button.onClick.Invoke();
    }
    static void Render(JourneyScreenView menu, JourneyScreenView settings)
    {
        var camera = new GameObject("OverlayQACamera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta;
        camera.orthographic = true;
        var target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
        var previous = RenderTexture.active;
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var view in new[] { menu, settings })
        {
            view.canvas.renderMode = RenderMode.ScreenSpaceCamera;
            view.canvas.worldCamera = camera; view.canvas.planeDistance = 1;
        }
        try
        {
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, "SettingsOverMenu.png"), texture.EncodeToPNG());
        }
        finally
        {
            foreach (var view in new[] { menu, settings })
            { view.canvas.renderMode = RenderMode.ScreenSpaceOverlay; view.canvas.worldCamera = null; }
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(target); UnityEngine.Object.Destroy(camera.gameObject);
        }
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        Debug.Log(message); EditorApplication.Exit(success ? 0 : 1);
    }
}

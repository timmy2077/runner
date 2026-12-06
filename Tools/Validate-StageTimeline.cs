using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Explicit isolated Play Mode regression; never edits project assets.
[InitializeOnLoad]
public static class StageTimelineValidation
{
    const string Key = "StageTimelineValidation.Active";
    static readonly string[] Items = { "奶瓶", "风车", "足球", "电脑", "公文包", "拐杖" };
    static int stage, step;
    static double began;
    static string failure;
    static string Output => SessionState.GetString(Key + ".Output", "");

    static StageTimelineValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception))
                failure = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode || !Application.dataPath.Contains("JourneyValidation"))
                throw new Exception("Use isolated QA only.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-timelineOutput") + 1]);
            Directory.CreateDirectory(Output);
            foreach (string name in new[] { "PausePanel", "StageTransition" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + name + ".prefab");
                var view = prefab.GetComponent<JourneyStageProgressView>();
                Require(view != null && view.currentStageIcon != null && view.nextStageIcon != null, name + " endpoint bindings missing.");
                Require(view.stagePortraits.Length == 6 && view.stagePortraits.All(sprite => sprite != null), name + " needs six figures.");
                Require(view.stageItems.Length == 6, name + " needs six items.");
                for (int i = 0; i < Items.Length; i++)
                    Require(view.stageItems[i] == Item(i), name + " item mapping wrong at " + i);
            }
            SessionState.SetBool(Key, true);
            EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static Sprite Item(int index) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/JourneyUI/CardDeck/" + Items[index] + ".png");

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (began == 0) began = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup - began < 240, "Stage timeline QA timed out.");
            Require(failure == null, failure);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0 && session.State == JourneyState.Menu)
            {
                Require(session.DebugEnterStage(0), "First stage entry failed.");
                step = 1;
            }
            else if (step == 1 && session.IsPlaying && session.StageIndex == stage)
            {
                session.TogglePause();
                Require(session.State == JourneyState.Paused && session.UI.CurrentView.screen == JourneyScreenId.PausePanel, "Pause did not open.");
                typeof(LifeJourneySession).GetProperty("Progress").SetValue(session, .37f);
                var view = session.UI.CurrentView.GetComponent<JourneyStageProgressView>();
                view.Refresh(session, false);
                Check(session, view, false);
                Require(view.percentage.text == "37%" && Mathf.Abs(view.progressFill.fillAmount - .37f) < .001f, "Pause progress incorrect.");
                Render(session.UI.CurrentView, "stage-" + stage + "-pause");
                session.UI.CurrentView.Find(JourneyUIAction.Resume).button.onClick.Invoke();
                step = 2;
            }
            else if (step == 2 && session.IsPlaying && session.StageIndex == stage)
            {
                session.Run.demonMask |= 1 << stage;
                var position = PlayerController.Instance.transform.position;
                position.x = session.Course.FinishX + 1;
                PlayerController.Instance.transform.position = position;
                session.CompleteStage();
                if (stage == 5)
                {
                    Require(session.State == JourneyState.Ending, "Last stage did not open ending.");
                    var pause = session.UI.GetView(JourneyScreenId.PausePanel).GetComponent<JourneyStageProgressView>();
                    pause.Refresh(session, true);
                    Require(pause.nextStage.text == "人生终点" && !pause.nextStageIcon.enabled, "Last endpoint must not repeat a stage item.");
                    // Reuse the same instance after its empty endpoint, exercising restoration too.
                    var setting = pause.stageItems;
                    pause.stageItems = null;
                    pause.Refresh(session, false);
                    Require(!pause.currentStageIcon.enabled, "Empty optional configuration must be safe.");
                    pause.stageItems = setting;
                    pause.Refresh(session, false);
                    Require(pause.currentStageIcon.enabled && pause.currentStageIcon.sprite == Item(5), "Restoring item configuration failed.");
                    Finish(true, "STAGE TIMELINE VALIDATION PASSED: six real stages; six matching figures; five real stage-clear transitions and next-stage buttons; current/next item mapping on pause and clear; pause/100% fill; ending and empty-item fallback; authored geometry and Image colors retained.");
                }
                else
                {
                    Require(session.State == JourneyState.Transition && session.UI.CurrentView.screen == JourneyScreenId.StageTransition, "Real stage clear did not open transition.");
                    Check(session, session.UI.CurrentView.GetComponent<JourneyStageProgressView>(), true);
                    Render(session.UI.CurrentView, "stage-" + stage + "-clear");
                    session.UI.CurrentView.Find(JourneyUIAction.NextStage).button.onClick.Invoke();
                    Require(session.State == JourneyState.Loading, "Next-stage button did not load.");
                    stage++;
                    step = 1;
                }
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static void Check(LifeJourneySession session, JourneyStageProgressView view, bool completed)
    {
        Require(view.player.sprite == view.stagePortraits[stage], "Figure does not match current stage " + stage);
        Require(view.currentStageIcon.enabled && view.currentStageIcon.sprite == Item(stage), "Current item wrong at " + stage);
        Require(view.currentStage.text == session.Profile.title, "Current caption wrong.");
        if (stage < 5)
        {
            Require(view.nextStageIcon.enabled && view.nextStageIcon.sprite == Item(stage + 1), "Next item wrong at " + stage);
            Require(view.nextStage.text == session.Settings.stages[stage + 1].title, "Next caption wrong.");
        }
        else Require(!view.nextStageIcon.enabled && view.nextStage.text == "人生终点", "Last-stage endpoint wrong.");
        if (completed) Require(view.percentage.text == "100%" && view.progressFill.fillAmount == 1, "Stage-clear progress wrong.");
        var images = new[] { view.player, view.currentStageIcon, view.nextStageIcon, view.progressFill };
        var poses = images.Select(image => JsonUtility.ToJson(new Pose(image.rectTransform))).ToArray();
        var colors = images.Select(image => image.color).ToArray();
        view.Refresh(session, completed);
        for (int i = 0; i < images.Length; i++)
        {
            Require(poses[i] == JsonUtility.ToJson(new Pose(images[i].rectTransform)), "Refresh changed authored geometry.");
            Require(colors[i] == images[i].color, "Refresh changed authored Image color.");
        }
        Debug.Log("STAGE TIMELINE checked " + stage + (completed ? " clear" : " pause"));
    }

    [Serializable]
    sealed class Pose
    {
        public Vector3 position, scale;
        public Quaternion rotation;
        public Vector2 size, minimum, maximum, pivot;
        public Pose(RectTransform rect)
        {
            position = rect.anchoredPosition3D; scale = rect.localScale; rotation = rect.localRotation;
            size = rect.sizeDelta; minimum = rect.anchorMin; maximum = rect.anchorMax; pivot = rect.pivot;
        }
    }

    static void Render(JourneyScreenView source, string name)
    {
        var root = UnityEngine.Object.Instantiate(source);
        root.gameObject.SetActive(true);
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
        var camera = new GameObject("TimelinePreview").AddComponent<Camera>();
        camera.orthographic = true; camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(244, 233, 205, 255);
        root.canvas.renderMode = RenderMode.ScreenSpaceCamera; root.canvas.worldCamera = camera; root.canvas.planeDistance = 1;
        var target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
        var previous = RenderTexture.active;
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous; camera.targetTexture = null; target.Release();
            UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(camera.gameObject); UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }

    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        if (!string.IsNullOrEmpty(Output)) File.WriteAllText(Path.Combine(Output, "validation.txt"), message);
        Debug.Log(message); EditorApplication.Exit(success ? 0 : 1);
    }
}

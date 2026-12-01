using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Run only in an isolated Unity project; exercises the real authored prefab.
[InitializeOnLoad]
public static class JourneyBookOpeningValidation
{
    const string Key = "JourneyBookOpeningValidation";
    static int step;
    static double since;
    static JourneyFlashcardPanel panel;
    static JourneyBookOpening player;
    static Camera camera;
    static RenderTexture target;
    static string layout;
    static bool closed;
    static string Output => SessionState.GetString(Key+".Output", "");

    static JourneyBookOpeningValidation() { EditorApplication.update += Tick; }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Use an isolated batch project.");
            string[] args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-bookOpeningOutput");
            Require(index >= 0, "Missing output.");
            SessionState.SetString(Key+".Output", args[index+1]); Directory.CreateDirectory(Output);
            var before = AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBookOpeningTools.PrefabPath);
            string hierarchy = string.Join("\n", before.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t, before.transform)));
            JourneyBookOpeningTools.Install();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JourneyBookOpeningTools.PrefabPath);
            Require(hierarchy == string.Join("\n", prefab.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t, prefab.transform))), "Installation changed authored hierarchy.");
            var configured = prefab.GetComponent<JourneyBookOpening>();
            Require(configured != null && configured.HasBindings && configured.bookContent != null, "Missing opening bindings.");
            var clip = configured.openingClip;
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Require(bindings.Length == 1 && bindings[0].type == typeof(Image) && bindings[0].path == "", "Expected editable Image sprite curve only.");
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Require(keys.Select(k => k.value).Distinct().Count() == 12, "Animation lost a frame.");
            Require(!AnimationUtility.GetAnimationClipSettings(clip).loopTime, "Opening loops.");
            Require(AnimationUtility.GetCurveBindings(clip).Length == 0, "Animation overrides visual layout.");
            byte[] authored = File.ReadAllBytes(JourneyBookOpeningTools.PrefabPath);
            JourneyBookOpeningTools.Install();
            Require(authored.SequenceEqual(File.ReadAllBytes(JourneyBookOpeningTools.PrefabPath)), "Repeated install overwrote authored settings.");
            File.WriteAllText(Path.Combine(Output, "validation.txt"), "PASS installation: authored hierarchy preserved; 12 sprites, nonlooping editable clip, no layout curves, repeated install preserves prefab.\n");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (since == 0) since = EditorApplication.timeSinceStartup;
            Require(EditorApplication.timeSinceStartup-since < 35, "Runtime opening QA timed out at step " + step);
            if (step == 0)
            {
                Time.timeScale = 0;
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                var owner = new GameObject("CollectionController"); panel = owner.AddComponent<JourneyFlashcardPanel>();
                panel.Initialize(null); panel.Show(() => closed = true);
                player = panel.View.GetComponent<JourneyBookOpening>();
                Require(player != null && player.IsOpening && !player.IsOpen, "Opening did not start from actual panel.Show.");
                Require(player.closeBook.gameObject.activeSelf && !player.openBook.activeSelf && !player.bookContent.activeSelf, "Contents visible before opening.");
                camera = new GameObject("BookQACamera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.055f, .115f, .12f);
                target = new RenderTexture(1280, 720, 24); target.Create(); camera.targetTexture = target;
                var canvas = panel.View.screen.canvas; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
                Canvas.ForceUpdateCanvases(); layout = LayoutSignature(); Capture("opening-start.png");
                step = 1; return;
            }
            if (step == 1)
            {
                var state = player.closeBookAnimator.GetCurrentAnimatorStateInfo(0);
                if (state.normalizedTime < .38f) return;
                Require(Time.timeScale == 0 && player.IsOpening, "Opening failed while gameplay time is paused.");
                Capture("opening-mid.png");
                // Interrupt then reopen: stale coroutine must not reveal the old OpenBook.
                panel.View.screen.Find(JourneyUIAction.Back).button.onClick.Invoke();
                Require(closed && !panel.View.gameObject.activeSelf && !player.IsOpening, "Closing during opening did not cancel.");
                panel.Show(() => closed = true);
                Require(player.IsOpening && !player.openBook.activeSelf && player.closeBookAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < .1f, "Reopen did not restart from frame 1.");
                step = 2; return;
            }
            if (step == 2)
            {
                if (!player.IsOpen) return;
                Require(!player.closeBook.gameObject.activeSelf && player.openBook.activeSelf && player.bookContent.activeSelf, "Final handoff failed.");
                Require(LayoutSignature() == layout, "Playback rewrote authored RectTransforms.");
                Capture("opening-complete.png");
                // Compare the rendered final animation frame against the real OpenBook.
                player.bookContent.SetActive(false); player.openBook.SetActive(false);
                player.closeBook.gameObject.SetActive(true); player.closeBookAnimator.speed = 0;
                player.closeBookAnimator.Play(player.openingState, 0, .999f); player.closeBookAnimator.Update(0);
                var finalFrame = Capture("handoff-last-frame.png");
                player.openBook.SetActive(true); player.closeBook.gameObject.SetActive(false);
                var open = Capture("handoff-open-book.png");
                double error = 0;
                for (int i = 0; i < open.Length; i++) error += Math.Abs(open[i].r-finalFrame[i].r) + Math.Abs(open[i].g-finalFrame[i].g) + Math.Abs(open[i].b-finalFrame[i].b);
                error /= open.Length*3d*255;
                File.AppendAllText(Path.Combine(Output,"validation.txt"), "Rendered handoff mean RGB difference: " + error.ToString("F6") + "\n");
                Require(error < .025, "Final frame jumps at OpenBook handoff: " + error);
                player.PlayOpening(); Require(player.IsOpening && !player.openBook.activeSelf, "Replay did not reset visibility.");
                step = 3; return;
            }
            if (step == 3)
            {
                if (!player.IsOpen) return;
                panel.Hide(); panel.Show(() => closed = true);
                Require(player.IsOpening && !player.bookContent.activeSelf, "Repeated entry skipped opening.");
                panel.Hide();
                File.AppendAllText(Path.Combine(Output,"validation.txt"), "PASS runtime: real panel entry, unscaled time, mid-animation close, reopen reset, contents withheld, final frame handoff, replay, repeated entry, RectTransforms preserved.\n");
                Finish(true, "BOOK OPENING VALIDATION PASSED");
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }

    static string LayoutSignature()
    {
        var result = new StringBuilder();
        foreach (var rect in panel.View.GetComponentsInChildren<RectTransform>(true))
            result.Append(rect.GetInstanceID()).Append(rect.anchorMin).Append(rect.anchorMax).Append(rect.pivot)
                .Append(rect.anchoredPosition).Append(rect.sizeDelta).Append(rect.localScale).Append(rect.localRotation);
        return result.ToString();
    }

    static Color32[] Capture(string file)
    {
        Canvas.ForceUpdateCanvases(); camera.Render();
        var old = RenderTexture.active; RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
        File.WriteAllBytes(Path.Combine(Output, file), image.EncodeToPNG());
        var pixels = image.GetPixels32(); UnityEngine.Object.DestroyImmediate(image); RenderTexture.active = old;
        return pixels;
    }

    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); Time.timeScale = 1;
        if (!string.IsNullOrEmpty(Output)) File.AppendAllText(Path.Combine(Output,"validation.txt"), message+"\n");
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }

    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

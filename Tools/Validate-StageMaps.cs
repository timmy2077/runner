using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class StageMapValidation
{
    const string Key = "StageMapValidation.Active";
    static readonly string[] Keys = { "Infancy", "Childhood", "Adolescence", "YoungAdult", "MiddleAge", "OldAge" };
    static int stage, step;
    static double began, ready;
    static string failure;
    static readonly StringBuilder Report = new StringBuilder();
    static string Output => SessionState.GetString(Key + ".Output", "");
    static StageMapValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => { if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) failure = m + "\n" + s; };
    }
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Use isolated QA project.");
            var args = Environment.GetCommandLineArgs();
            SessionState.SetString(Key + ".Output", args[Array.IndexOf(args, "-stageMapOutput") + 1]);
            if (args.Contains("-requireIndependentStageMaps") || Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA")
            {
                foreach (string folder in Enumerable.Range(1, 6).Select(i => "Assets/Prefabs/Level" + i))
                    Require(!AssetDatabase.IsValidFolder(folder), "Old map folder still present: " + folder);
                foreach (string scene in new[] { "Assets/Scenes/0.unity", "Assets/Scenes/1.unity" })
                    Require(!File.Exists(scene), "Legacy map scene still present: " + scene);
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/StageMaps" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Require(PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Regular, "New map still depends on a variant: " + path);
                    Require(prefab.GetComponentsInChildren<Component>(true).All(c => c != null), "Missing component in " + path);
                    Require(!AssetDatabase.GetDependencies(path, true).Any(p => Enumerable.Range(1, 6).Any(i => p.StartsWith("Assets/Prefabs/Level" + i + "/"))), "Old dependency in " + path);
                }
            }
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
            Require(EditorApplication.timeSinceStartup - began < 180, "Timed out at stage " + stage + " step " + step);
            Require(failure == null, failure);
            if (EditorApplication.timeSinceStartup < ready) return;
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0 && session.State == JourneyState.Menu)
            { Require(session.DebugEnterStage(stage), "Stage entry failed"); step = 1; }
            else if (step == 1 && session.StageIndex == stage && session.Course != null && PlayerController.Instance != null)
            {
                if (session.State == JourneyState.Introduction) session.BeginStage();
                if (!session.IsPlaying) return;
                PlayerController.Instance.DebugInvulnerable = true;
                ready = EditorApplication.timeSinceStartup + .25;
                step = 2;
            }
            else if (step == 2)
            {
                Require(session.IsPlaying, "Stage did not remain playable.");
                session.TogglePause(); session.UI.ShowHUD();
                CheckMaps(session);
                Capture(Keys[stage] + "-start");
                Require(session.Course.SeekProgress(.36f), "Could not enter the next prefab.");
                ready = EditorApplication.timeSinceStartup + .2; step = 3;
            }
            else if (step == 3)
            {
                CheckMaps(session);
                Capture(Keys[stage] + "-next-chunk");
                Report.AppendLine(Keys[stage] + ": playable startup and 36% seek; matching stage map; distance=" + session.Course.TotalDistance.ToString("F4") +
                    "; near=" + PlayerController.Instance.GetLaneHeight(0).ToString("F3") + "; far=" + PlayerController.Instance.GetLaneHeight(1).ToString("F3"));
                if (++stage < 6) { Require(session.DebugEnterStage(stage), "Next stage entry failed"); step = 1; }
                else Finish(true, "STAGE MAP RUNTIME PASSED\n" + Report);
            }
        }
        catch (Exception e) { Finish(false, e.ToString()); }
    }
    static void CheckMaps(LifeJourneySession session)
    {
        Require(session.Course.UsesPrefabChunks, "Unexpected procedural fallback.");
        var expected = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StageMaps/" + Keys[stage] + ".png");
        var backgrounds = session.Course.GetComponentsInChildren<JourneyBackgroundAlignment>();
        Require(backgrounds.Length > 0, "No active stage landscape.");
        foreach (var background in backgrounds)
            Require(background.GetComponent<SpriteRenderer>().sprite == expected, "Wrong or legacy map in generated course.");
        var ordered = backgrounds.OrderBy(b => b.AuthoredBounds.min.x).ToArray();
        for (int i = 1; i < ordered.Length; i++)
        {
            var previous = ordered[i - 1].AuthoredBounds; var current = ordered[i].AuthoredBounds;
            Require(Mathf.Abs(current.min.x - previous.max.x) < .03f, "Horizontal gap/overlap at a map tile boundary.");
            Require(Mathf.Abs(current.min.y - previous.min.y) < .01f && Mathf.Abs(current.max.y - previous.max.y) < .01f, "Map heights differ across chunks.");
        }
    }
    static void Capture(string name)
    {
        var camera = Camera.main;
        var target = new RenderTexture(1280, 720, 24);
        var previous = RenderTexture.active; var previousTarget = camera.targetTexture;
        var canvases = LifeJourneySession.Instance.GetComponentsInChildren<Canvas>(true);
        var modes = canvases.Select(c => c.renderMode).ToArray();
        var cameras = canvases.Select(c => c.worldCamera).ToArray();
        var distances = canvases.Select(c => c.planeDistance).ToArray();
        var layers = canvases.Select(c => c.sortingLayerID).ToArray();
        var orders = canvases.Select(c => c.sortingOrder).ToArray();
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.GetComponent<CameraFollow>()?.SnapToTarget(PlayerController.Instance.transform);
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera; canvases[i].worldCamera = camera; canvases[i].planeDistance = 1;
                canvases[i].sortingLayerID = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
                canvases[i].sortingOrder = 20000 + orders[i];
            }
            Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), texture.EncodeToPNG());
        }
        finally
        {
            for (int i = 0; i < canvases.Length; i++)
            { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cameras[i]; canvases[i].planeDistance = distances[i]; canvases[i].sortingLayerID = layers[i]; canvases[i].sortingOrder = orders[i]; }
            camera.targetTexture = previousTarget; RenderTexture.active = previous;
            target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(texture);
        }
    }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false); File.WriteAllText(Path.Combine(Output, "runtime-validation.txt"), message);
        Debug.Log(message); EditorApplication.Exit(success ? 0 : 1);
    }
}

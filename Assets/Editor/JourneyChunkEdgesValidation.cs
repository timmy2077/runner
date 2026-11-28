using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class JourneyChunkEdgesValidation
{
    const string Key = "JourneyChunkEdgesValidation";
    static int step, stage;
    static double started;
    static string error;
    static readonly StringBuilder report = new StringBuilder();
    static string Output => SessionState.GetString(Key + ".Output", "");

    static JourneyChunkEdgesValidation()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (message, stack, type) => {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                error = message + "\n" + stack;
        };
    }

    public static void Run()
    {
        Require(Application.isBatchMode, "Run in an isolated batch project.");
        var args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-characterClarityOutput");
        Require(output >= 0 && output + 1 < args.Length && Path.IsPathRooted(args[output + 1]), "Missing absolute output folder.");
        SessionState.SetString(Key + ".Output", args[output + 1]);
        Directory.CreateDirectory(Output);
        CheckSynthetic();
        foreach (string name in new[] { "Start", "Start 2", "Start 3", "Start 4", "Start 5", "Start 6" })
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var source = UnityEngine.Object.FindObjectOfType<ChunkSpawner>();
            Require(source != null && source.connectByEdges, "Edge connection not enabled in " + name);
            foreach (int seed in new[] { 0, 19, 3421 })
            {
                var layout = JourneyChunkLayout.Build(source, seed);
                CheckLayout(layout);
                report.AppendLine(name + " seed=" + seed + " total=" + layout.TotalDistance.ToString("F5"));
                for (int i = 0; i < layout.Count; i++)
                    report.AppendLine("  " + layout.prefabs[i].name + " width=" + layout.spans[i].Width.ToString("F5")
                        + " root=" + layout.roots[i].ToString("F5") + " edges=" + layout.edges[i].ToString("F5") + "/" + layout.edges[i + 1].ToString("F5")
                        + " basis=" + layout.spans[i].basis);
            }
        }
        SessionState.SetBool(Key, true);
        SessionState.SetString(Key + ".Report", report.ToString());
        EditorSceneManager.OpenScene("Assets/Scenes/GameStart.unity");
        EditorApplication.EnterPlaymode();
    }

    static void CheckSynthetic()
    {
        var sourceObject = new GameObject("Edge layout synthetic catalogue");
        var source = sourceObject.AddComponent<ChunkSpawner>();
        var first = new GameObject("Wide, offset root");
        var second = new GameObject("Narrow mirrored");
        var texture = new Texture2D(100, 40);
        var sprite = Sprite.Create(texture, new Rect(0, 0, 100, 40), Vector2.one * 0.5f, 10);
        try
        {
            first.transform.position = new Vector3(100, 9, 0);
            var art = new GameObject("Wide background").AddComponent<SpriteRenderer>();
            art.transform.SetParent(first.transform, false);
            art.sprite = sprite; art.transform.localPosition = Vector3.right * 3;
            art.transform.localScale = new Vector3(2, 1, 1);
            var inactive = UnityEngine.Object.Instantiate(art, first.transform);
            inactive.transform.localPosition = Vector3.right * 500;
            inactive.gameObject.SetActive(false);
            var obstacle = UnityEngine.Object.Instantiate(art, first.transform);
            obstacle.transform.localPosition = Vector3.right * 1000;
            obstacle.gameObject.AddComponent<JourneyLaneHazard>();
            var b = new GameObject("Mirrored background").AddComponent<SpriteRenderer>();
            b.transform.SetParent(second.transform, false); b.sprite = sprite;
            b.transform.localPosition = Vector3.left * 2; b.transform.localScale = new Vector3(-0.5f, 1, 1);
            source.initialSpawnPosition = new Vector2(7, 0); source.playerStartInset = 1;
            source.difficultyLevels = new[] {
                new ChunkSpawner.ChunkDifficulty { chunks = new[] { first }, appearanceCount = 2 },
                new ChunkSpawner.ChunkDifficulty { chunks = new[] { second }, appearanceCount = 1 }
            };
            var layout = JourneyChunkLayout.Build(source, 0);
            Require(layout.Count == 3 && Mathf.Abs(layout.spans[0].Width - 20) < 0.001f && Mathf.Abs(layout.spans[2].Width - 5) < 0.001f,
                "Geometry included hidden art or an obstacle, or lost scale.");
            Require(Mathf.Abs(layout.TotalDistance - 44) < 0.001f && Mathf.Abs(layout.roots[2] - 44.5f) < 0.001f,
                "Mixed widths, off-center pivots, root offsets or repetitions did not accumulate correctly.");
            CheckLayout(layout);
            source.shuffleWithinGroups = true;
            source.difficultyLevels = new[] { new ChunkSpawner.ChunkDifficulty { chunks = new[] { first, second }, appearanceCount = 2 } };
            foreach (int seed in new[] { 0, 1, 99 }) CheckLayout(JourneyChunkLayout.Build(source, seed));
            source.connectByEdges = false;
            source.spawnDistance = 36; source.chunkStartLocalX = -9;
            layout = JourneyChunkLayout.Build(source, 0);
            Require(Mathf.Abs(layout.roots[1] - layout.roots[0] - 36) < 0.001f, "Fixed-spacing compatibility changed.");
            report.AppendLine("PASS synthetic: different widths, mirrored scale, nonzero roots, hidden art, obstacle exclusion, repeats, shuffle and legacy spacing.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sourceObject); UnityEngine.Object.DestroyImmediate(first); UnityEngine.Object.DestroyImmediate(second);
            UnityEngine.Object.DestroyImmediate(sprite); UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    static void CheckLayout(JourneyChunkLayout layout)
    {
        Require(layout != null && layout.Count > 0 && layout.TotalDistance > 0, "Empty edge layout.");
        for (int i = 0; i <= layout.Count; i++)
        {
            Require(layout.spans[i].Width > 0 && Mathf.Abs(layout.roots[i] + layout.spans[i].left - layout.edges[i]) < 0.001f,
                "Left edge mismatch.");
            Require(Mathf.Abs(layout.roots[i] + layout.spans[i].right - layout.edges[i + 1]) < 0.001f, "Right edge mismatch.");
            if (i < layout.Count)
            {
                Require(layout.IndexAt((layout.edges[i] + layout.edges[i + 1]) * 0.5f) == i, "Variable width lookup failed.");
                Require(layout.IndexAt(layout.edges[i + 1]) == i + 1, "Boundary lookup selected the preceding chunk.");
            }
        }
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !Application.isPlaying) return;
        try
        {
            if (started == 0) { started = EditorApplication.timeSinceStartup; report.Append(SessionState.GetString(Key + ".Report", "")); }
            Require(EditorApplication.timeSinceStartup - started < 120, "Chunk edge validation timed out.");
            if (error != null) throw new Exception(error);
            var session = LifeJourneySession.Instance;
            if (session == null) return;
            if (step == 0)
            {
                if (session.State != JourneyState.Menu) return;
                Require(session.DebugEnterStage(stage), "Cannot enter stage."); step = 1;
            }
            else if (step == 1)
            {
                var player = PlayerController.Instance;
                if (session.State != JourneyState.Introduction || player == null || player.Profile == null || session.Course == null) return;
                session.Events.enabled = false; player.DebugInvulnerable = true; Time.timeScale = 0;
                var course = session.Course; var source = course.GetComponent<ChunkSpawner>();
                var layout = JourneyChunkLayout.Build(source, session.Run.routeSeed);
                Require(course.SegmentCount == layout.Count && Mathf.Abs(course.TotalDistance - layout.TotalDistance) < 0.001f,
                    "Runtime HUD total did not use actual edges.");
                Require(Mathf.Abs(course.StartX - layout.StartX) < 0.001f && Mathf.Abs(course.FinishX - layout.FinishX) < 0.001f,
                    "Course spawn/finish did not match edges.");
                foreach (float progress in new[] { 0f, 0.25f, 0.6f, 0.95f, 0.1f, 0.75f, 0f })
                {
                    Require(course.SeekProgress(progress), "Cannot seek " + progress);
                    Require(course.CurrentSegmentIndex == layout.IndexAt(player.transform.position.x), "Runtime current chunk ignored width.");
                    Require(Mathf.Abs(course.XAtProgress(progress) - Mathf.Lerp(layout.StartX, layout.FinishX, progress)) < 0.001f,
                        "Progress conversion did not use actual length.");
                    int active = 0;
                    foreach (Transform root in course.transform)
                    {
                        if (!root.gameObject.activeInHierarchy || !root.name.StartsWith("Prefab segment ")) continue;
                        int index = int.Parse(root.name.Split(' ')[2]);
                        var chunk = root.Find(layout.prefabs[index].name + "(Clone)");
                        Require(chunk != null, "Actual authored chunk missing from the segment.");
                        var span = JourneyChunkBounds.Measure(chunk.gameObject, source.chunkStartLocalX, source.spawnDistance);
                        Require(Mathf.Abs(chunk.position.x + span.left - layout.edges[index]) < 0.002f
                            && Mathf.Abs(chunk.position.x + span.right - layout.edges[index + 1]) < 0.002f,
                            "Actual spawned edges have a gap, stage=" + stage + " index=" + index);
                        active++;
                    }
                    Require(active > 0, "Seeking did not preload destination chunks.");
                }
                if (stage == 1) CaptureSeam(course, layout);
                report.AppendLine("PASS runtime stage=" + stage + ": all actual loaded boundaries, progress seeks forward/back, pooling, spawn and finish.");
                stage++;
                if (stage >= 6) { Finish(true, "CHUNK EDGES VALIDATION PASSED"); return; }
                Require(session.DebugEnterStage(stage), "Cannot load next stage.");
            }
        }
        catch (Exception exception) { Finish(false, exception.ToString()); }
    }

    static void CaptureSeam(LifeCourseGenerator course, JourneyChunkLayout layout)
    {
        var camera = Camera.main;
        var position = camera.transform.position;
        var targetBefore = camera.targetTexture;
        var activeBefore = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        var moved = new System.Collections.Generic.Dictionary<Transform, Vector3>();
        try
        {
            camera.transform.position = new Vector3(layout.edges[1], position.y, position.z);
            camera.targetTexture = target;
            foreach (Transform root in course.transform)
            {
                if (!root.gameObject.activeInHierarchy || !root.name.StartsWith("Prefab segment ")) continue;
                int index = int.Parse(root.name.Split(' ')[2]);
                var chunk = root.Find(layout.prefabs[index].name + "(Clone)");
                moved.Add(chunk, chunk.position);
                chunk.position = new Vector3(index * 36, chunk.position.y, chunk.position.z);
            }
            Capture("01-fixed-spacing-gap");
            foreach (var pair in moved) pair.Key.position = pair.Value;
            Capture("02-connected-edges");
        }
        finally
        {
            foreach (var pair in moved) pair.Key.position = pair.Value;
            camera.transform.position = position; camera.targetTexture = targetBefore; RenderTexture.active = activeBefore;
            target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image);
        }
        void Capture(string name)
        {
            camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(Output, name + ".png"), image.EncodeToPNG());
        }
    }
    static void Finish(bool success, string message)
    {
        SessionState.SetBool(Key, false);
        report.AppendLine(message); File.WriteAllText(Path.Combine(Output, "validation.txt"), report.ToString());
        if (success) Debug.Log(message); else Debug.LogError(message);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

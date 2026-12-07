using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit isolated import/render/logic QA; never writes the authored prefab.
public static class ChildhoodLaneShadowValidation
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static string output;

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use isolated QA only.");
            var args = Environment.GetCommandLineArgs();
            output = args[Array.IndexOf(args, "-laneShadowOutput") + 1];
            Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab");
            Require(prefab != null, "Prefab not imported.");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var control = root.GetComponent<ChunkLaneLines>();
            Require(control != null && control.line1 != null && control.line2 != null, "Primary references missing.");
            Require(control.additionalLine1.Length == 1 && control.additionalLine2.Length == 1, "Second tile references missing.");
            var map1 = root.transform.Find("StageMap01");
            var map2 = root.transform.Find("StageMap02");
            var all = new[] {control.line1, control.line2, control.additionalLine1[0], control.additionalLine2[0]};
            Require(all.Distinct().Count() == 4 && all.All(g => g != null), "Duplicate/missing shadows.");
            foreach (var g in all)
            {
                bool near = g == control.line1 || g == control.additionalLine1[0];
                var sr = g.GetComponent<SpriteRenderer>();
                Require(sr != null && sr.sprite != null, "Sprite missing: " + g.name);
                string path = AssetDatabase.GetAssetPath(sr.sprite);
                Require(path.EndsWith(near ? "ChildhoodNearLaneShadow.png" : "ChildhoodFarLaneShadow.png"), "Lane silhouette reversed.");
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                Require(Mathf.Abs(sr.sprite.pixelsPerUnit - 100) < .001f, "Wrong PPU.");
                Require(sr.sprite.texture.width == 1672 && sr.sprite.texture.height == (near ? 126 : 109), "Importer resized mask.");
                Require(!ti.mipmapEnabled && ti.textureCompression == TextureImporterCompression.Uncompressed, "Mask import filtering/compression.");
                Require(sr.sortingOrder == -99 && Mathf.Abs(sr.color.a - 50f/255f) < .0001f, "Depth/tint changed.");
                Require(sr.transform.localScale == Vector3.one, "Mask distorted.");
                Require(sr.transform.parent == (g == control.line1 || g == control.line2 ? map1 : map2), "Shadow does not follow its map tile.");
                float cx = sr.transform.parent == map1 ? 0 : 16.72f;
                Require(Mathf.Abs(sr.bounds.min.x - (cx - 8.36f)) < .0001f && Mathf.Abs(sr.bounds.max.x - (cx + 8.36f)) < .0001f, "Horizontal edge gap/overlap.");
            }
            var transforms = root.GetComponentsInChildren<Transform>(true);
            var positions = transforms.Select(t => t.localPosition).ToArray();
            var scales = transforms.Select(t => t.localScale).ToArray();
            var playerObject = new GameObject("ShadowValidationPlayer");
            var player = playerObject.AddComponent<PlayerController>();
            typeof(PlayerController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] {player});
            var laneSetter = typeof(PlayerController).GetProperty("LaneIndex").GetSetMethod(true);
            var update = typeof(ChunkLaneLines).GetMethod("LateUpdate", Hidden);
            var enable = typeof(ChunkLaneLines).GetMethod("OnEnable", Hidden);
            foreach (int lane in new[] {0, 1, 0, 1})
            {
                laneSetter.Invoke(player, new object[] {lane});
                update.Invoke(control, null);
                CheckState(control, lane);
                Capture(root, "player-" + (lane == 0 ? "near" : "far"), 0, 1672);
                if (lane == 0) Capture(root, "two-tiles", 8.36f, 3344);
            }
            // Re-enabling a pooled chunk must repair stale visibility even at the same lane.
            foreach (var g in all) g.SetActive(true);
            enable.Invoke(control, null);
            update.Invoke(control, null);
            CheckState(control, 1);
            // Later manual movement/scaling of a map must move its shadows with it.
            var local = control.additionalLine1[0].transform.localPosition;
            map2.position += new Vector3(2, 1, 0);
            map2.localScale = new Vector3(.9f, 1.1f, 1);
            Require(control.additionalLine1[0].transform.localPosition == local, "Child alignment lost.");
            map2.position -= new Vector3(2, 1, 0); map2.localScale = Vector3.one;
            for (int i = 0; i < transforms.Length; i++)
                Require(transforms[i].localPosition == positions[i] && transforms[i].localScale == scales[i], "Switching overwrote authored transforms.");
            typeof(PlayerController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] {null});
            UnityEngine.Object.DestroyImmediate(playerObject);
            UnityEngine.Object.DestroyImmediate(root);
            File.WriteAllText(Path.Combine(output, "unity-validation.txt"),
                "PASS: four imported cropped masks; 100 PPU; uncompressed, no mipmaps; exact tile bounds; parents follow maps; near/far and pooled re-enable visibility; authored transforms unchanged; rendered both lane states and tile seam.\n");
            Debug.Log("CHILDHOOD LANE SHADOWS PASSED");
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void CheckState(ChunkLaneLines control, int lane)
    {
        bool far = lane == 1;
        Require(control.line1.activeSelf == far && control.line2.activeSelf != far &&
            control.additionalLine1.All(g => g.activeSelf == far) &&
            control.additionalLine2.All(g => g.activeSelf != far), "Tiles disagree on active lane.");
    }

    static void Capture(GameObject root, string name, float x, int width)
    {
        var go = new GameObject("ShadowPreviewCamera");
        var camera = go.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 4.705f;
        camera.transform.position = new Vector3(x, 0, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta;
        var target = new RenderTexture(width, 941, 24);
        var previous = RenderTexture.active;
        var image = new Texture2D(width, 941, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, 941), 0, 0); image.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = previous; target.Release();
            UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
}

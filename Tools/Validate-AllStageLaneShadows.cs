using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AllStageLaneShadowValidation
{
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Use isolated QA only.");
            var args = Environment.GetCommandLineArgs();
            string output = args[Array.IndexOf(args, "-allLaneOutput") + 1];
            Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var paths = Directory.GetFiles("Assets/Prefabs/StageMaps", "*.prefab", SearchOption.AllDirectories).OrderBy(p => p).ToArray();
            var records = new List<string>(); int renderers = 0;
            var playerObject = new GameObject("LaneShadowValidationPlayer");
            var player = playerObject.AddComponent<PlayerController>();
            typeof(PlayerController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] {player});
            var setter = typeof(PlayerController).GetProperty("LaneIndex").GetSetMethod(true);
            var update = typeof(ChunkLaneLines).GetMethod("LateUpdate", Hidden);
            var enable = typeof(ChunkLaneLines).GetMethod("OnEnable", Hidden);
            foreach (var path in paths)
            {
                string stage = Directory.GetParent(path).Name;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var controller = root.GetComponent<ChunkLaneLines>();
                Require(controller != null && controller.line1 != null && controller.line2 != null, "Missing primary references: " + path);
                bool background = path.EndsWith("Background.prefab");
                Require(controller.additionalLine1.Length == (background ? 0 : 1) && controller.additionalLine2.Length == (background ? 0 : 1), "Incorrect tile reference count: " + path);
                var near = new[] {controller.line1}.Concat(controller.additionalLine1).ToArray();
                var far = new[] {controller.line2}.Concat(controller.additionalLine2).ToArray();
                var shadows = near.Concat(far).ToArray();
                Require(shadows.All(g => g != null) && shadows.Distinct().Count() == shadows.Length, "Duplicate/missing shadows: " + path);
                foreach (var go in shadows)
                {
                    var sr = go.GetComponent<SpriteRenderer>(); var map = go.transform.parent.GetComponent<SpriteRenderer>();
                    Require(sr != null && sr.sprite != null && map != null && map.sprite != null, "Missing parent renderer: " + path);
                    string mask = stage + (near.Contains(go) ? "Near" : "Far") + "LaneShadow";
                    Require(sr.sprite.name == mask, "Wrong period/lane mask: " + path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sr.sprite));
                    Require(sr.sprite.texture.width == 1672 && Mathf.Abs(sr.sprite.pixelsPerUnit - 100) < .0001f, "Resized Sprite/PPU: " + path);
                    Require(!importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed, "Wrong import quality: " + path);
                    Require(Mathf.Abs(sr.bounds.min.x - map.bounds.min.x) < .001f && Mathf.Abs(sr.bounds.max.x - map.bounds.max.x) < .001f, "Edge gap or overlap: " + path);
                    Require(sr.sortingLayerID == map.sortingLayerID && sr.sortingOrder == map.sortingOrder + 1, "Wrong layer: " + path);
                    Require(Mathf.Abs(sr.color.a - 50f / 255f) < .0001f && sr.color.r == 0, "Wrong tint: " + path);
                    renderers++;
                }
                var transforms = root.GetComponentsInChildren<Transform>(true);
                var position = transforms.Select(t => t.localPosition).ToArray();
                var scale = transforms.Select(t => t.localScale).ToArray();
                var sprites = shadows.Select(g => g.GetComponent<SpriteRenderer>().sprite).ToArray();
                foreach (int lane in new[] {0, 1, 0})
                {
                    setter.Invoke(player, new object[] {lane}); update.Invoke(controller, null);
                    Require(near.All(g => g.activeSelf == (lane == 1)) && far.All(g => g.activeSelf == (lane == 0)), "Switch failed: " + path);
                    if (Path.GetFileName(path) == "Chunk01.prefab" && lane < 2)
                        Capture(controller.line1.transform.parent.GetComponent<SpriteRenderer>(), Path.Combine(output, stage + "-lane-" + lane + ".png"));
                }
                foreach (var go in shadows) go.SetActive(true);
                enable.Invoke(controller, null); update.Invoke(controller, null);
                Require(near.All(g => !g.activeSelf) && far.All(g => g.activeSelf), "Pooled reset failed: " + path);
                for (int i = 0; i < transforms.Length; i++)
                    Require(position[i] == transforms[i].localPosition && scale[i] == transforms[i].localScale, "Authored transforms overwritten: " + path);
                Require(shadows.Select(g => g.GetComponent<SpriteRenderer>().sprite).SequenceEqual(sprites), "Sprite overwritten: " + path);
                records.Add("PASS " + path + ": " + shadows.Length + " shadows; correct period, tile bounds, parent, import, lane switching, pool reset, authored visuals preserved.");
                UnityEngine.Object.DestroyImmediate(root);
            }
            typeof(PlayerController).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] {null});
            UnityEngine.Object.DestroyImmediate(playerObject);
            records.Insert(0, "PASS: " + paths.Length + " existing prefabs across six periods; " + renderers + " mask renderers; 12 representative lane screenshots.");
            File.WriteAllLines(Path.Combine(output, "unity-validation.txt"), records);
            Debug.Log("ALL STAGE LANE SHADOWS PASSED"); EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static void Capture(SpriteRenderer map, string path)
    {
        var go = new GameObject("LaneMaskPreviewCamera"); var camera = go.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = map.bounds.size.y / 2;
        camera.transform.position = new Vector3(map.bounds.center.x, map.bounds.center.y, -10);
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta;
        int height = 941, width = Mathf.RoundToInt(height * map.bounds.size.x / map.bounds.size.y);
        var target = new RenderTexture(width, height, 24); var previous = RenderTexture.active;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = previous; target.Release();
            UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(go);
        }
    }
    static void Require(bool value, string message) { if (!value) throw new Exception(message); }
}

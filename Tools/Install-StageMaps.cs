using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit, one-time asset installation. Never runs on editor startup or Play.
public static class StageMapInstallation
{
    const string MapRoot = "Assets/Art/StageMaps";
    const string PrefabRoot = "Assets/Prefabs/StageMaps";
    static readonly string[] Keys = { "Infancy", "Childhood", "Adolescence", "YoungAdult", "MiddleAge", "OldAge" };
    // Pixel rows measured on the final maps, from the top. These are editable scene rays,
    // not runtime overrides; physical terrain and obstacle placement stay inherited.
    static readonly int[] NearRows = { 856, 835, 822, 853, 833, 833 };
    static readonly int[] FarRows = { 700, 700, 706, 754, 715, 700 };
    static string Output;
    static readonly StringBuilder Report = new StringBuilder();

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Use the isolated installation project.");
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-stageMapOutput");
            Require(index >= 0, "Missing output folder.");
            Output = args[index + 1];
            Directory.CreateDirectory(Output);
            var settings = AssetDatabase.LoadAssetAtPath<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
            Require(settings != null && settings.stages.Length == 6, "Six stages are required.");
            // Keep the catalogue alive across scene changes and save its references before
            // OpenScene unloads assets no longer referenced by the previous scene.
            EditorUtility.SetDirty(settings);
            Directory.CreateDirectory(PrefabRoot);
            AssetDatabase.Refresh();
            for (int stage = 0; stage < 6; stage++)
            {
                settings = AssetDatabase.LoadAssetAtPath<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
                EditorUtility.SetDirty(settings);
                InstallStage(stage, settings);
                AssetDatabase.SaveAssets();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(Output, "installation.txt"), Report.ToString(), Encoding.UTF8);
            Debug.Log("STAGE MAP INSTALLATION PASSED\n" + Report);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    static void InstallStage(int stage, LifeJourneySettings settings)
    {
        string key = Keys[stage];
        string imagePath = MapRoot + "/" + key + ".png";
        var importer = AssetImporter.GetAtPath(imagePath) as TextureImporter;
        Require(importer != null, "Missing " + imagePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.spritePivot = Vector2.one * 0.5f;
        importer.spriteBorder = Vector4.zero;
        var importerSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(importerSettings);
        importerSettings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(importerSettings);
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = false;
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
        Require(sprite != null && sprite.rect.width == 1672 && sprite.rect.height == 941, "Incorrect imported map size.");
        string folder = PrefabRoot + "/" + key;
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + settings.stages[stage].sceneName + ".unity");
        var spawner = UnityEngine.Object.FindObjectOfType<ChunkSpawner>();
        Require(spawner != null && spawner.connectByEdges, "Stage has no connected chunk catalogue.");
        var beforeLayout = JourneyChunkLayout.Build(spawner, 0);
        var rails = UnityEngine.Object.FindObjectOfType<JourneyLaneRails>();
        Require(rails != null && rails.IsConfigured, "Missing editable lane rays.");
        foreach (var entry in new[] { new { ray = rails.nearRay, row = NearRows[stage] }, new { ray = rails.farRay, row = FarRows[stage] } })
        {
            var position = entry.ray.position;
            position.y = spawner.initialSpawnPosition.y + (941f * .5f - entry.row) / 100f;
            entry.ray.position = position;
            EditorUtility.SetDirty(entry.ray);
        }
        var replacements = new Dictionary<GameObject, GameObject>();
        var standAlone = new GameObject(key + "Background");
        var standAloneRenderer = standAlone.AddComponent<SpriteRenderer>();
        standAloneRenderer.sprite = sprite;
        standAloneRenderer.sortingOrder = -100;
        standAloneRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        settings.stages[stage].backgroundPrefab = PrefabUtility.SaveAsPrefabAsset(standAlone, folder + "/" + key + "Background.prefab");
        UnityEngine.Object.DestroyImmediate(standAlone);
        foreach (var group in spawner.difficultyLevels)
        {
            if (group == null || group.chunks == null) continue;
            for (int i = 0; i < group.chunks.Length; i++)
            {
                var original = group.chunks[i];
                if (original == null) continue;
                if (!replacements.TryGetValue(original, out var replacement))
                {
                    replacement = CreateVariant(original, sprite, folder);
                    replacements.Add(original, replacement);
                }
                group.chunks[i] = replacement;
            }
        }
        EditorUtility.SetDirty(spawner);
        var afterLayout = JourneyChunkLayout.Build(spawner, 0);
        Require(beforeLayout.Count == afterLayout.Count, "Chunk count changed.");
        Require(Mathf.Abs(beforeLayout.TotalDistance - afterLayout.TotalDistance) < 0.01f, "Stage distance changed.");
        for (int i = 0; i < beforeLayout.Count; i++)
        {
            Require(Mathf.Abs(beforeLayout.spans[i].left - afterLayout.spans[i].left) < 0.01f &&
                Mathf.Abs(beforeLayout.spans[i].right - afterLayout.spans[i].right) < 0.01f, "Chunk boundary changed.");
        }
        EditorSceneManager.SaveScene(scene);
        Report.AppendLine(key + " -> " + settings.stages[stage].sceneName + ": " + replacements.Count +
            " stage-specific prefab variants, " + afterLayout.Count + " chunks, distance=" + afterLayout.TotalDistance.ToString("F4"));
        RenderStage(key, sprite, replacements.Values.First());
    }

    static GameObject CreateVariant(GameObject original, Sprite sprite, string folder)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(original);
        try
        {
            var backgrounds = JourneyChunkBounds.FindBackgrounds(instance);
            Require(backgrounds.Count > 0, "No landscape in " + original.name);
            var tiles = new List<Bounds>();
            foreach (var renderer in backgrounds.OrderByDescending(r => r.bounds.size.x * r.bounds.size.y))
            {
                var bounds = renderer.bounds;
                bool duplicate = tiles.Any(b => Mathf.Abs(b.min.x - bounds.min.x) < 0.08f && Mathf.Abs(b.max.x - bounds.max.x) < 0.08f);
                if (!duplicate) tiles.Add(bounds);
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            int number = 0;
            foreach (var bounds in tiles.OrderBy(b => b.min.x))
            {
                var art = new GameObject("StageMap" + (++number).ToString("00"));
                art.transform.SetParent(instance.transform, false);
                var renderer = art.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                renderer.sortingLayerID = 0;
                renderer.sortingOrder = -100;
                // Old slots vary slightly in width and have different Y offsets. Fit each
                // horizontal slot but use one fixed vertical scale/baseline for seamless joins.
                art.transform.localScale = new Vector3(bounds.size.x / sprite.bounds.size.x / instance.transform.lossyScale.x,
                    1f / instance.transform.lossyScale.y, 1);
                art.transform.position = new Vector3(bounds.center.x, instance.transform.position.y, instance.transform.position.z);
                Report.AppendLine("    " + art.name + " bounds=" + renderer.bounds.ToString("F3"));
                Require(Mathf.Abs(renderer.bounds.min.x - bounds.min.x) < 0.005f &&
                    Mathf.Abs(renderer.bounds.max.x - bounds.max.x) < 0.005f, "Map width changed.");
                Require(Mathf.Abs(renderer.bounds.size.y - 9.41f) < 0.001f, "Map height changed.");
            }
            string path = folder + "/" + original.name + ".prefab";
            Require(!File.Exists(path), "Refusing to overwrite existing authored prefab: " + path);
            var variant = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Require(PrefabUtility.GetPrefabAssetType(variant) == PrefabAssetType.Variant, "Prefab lost its base link.");
            var oldColliders = original.GetComponentsInChildren<Collider2D>(true);
            var newColliders = variant.GetComponentsInChildren<Collider2D>(true);
            Require(oldColliders.Length == newColliders.Length, "Collider count changed.");
            for (int i = 0; i < oldColliders.Length; i++)
                Require(oldColliders[i].enabled == newColliders[i].enabled && oldColliders[i].isTrigger == newColliders[i].isTrigger &&
                    oldColliders[i].transform.localPosition == newColliders[i].transform.localPosition, "Collider settings changed.");
            Report.AppendLine("  " + path + " : " + tiles.Count + " map tiles, common height/baseline; base=" + AssetDatabase.GetAssetPath(original));
            return variant;
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }

    static void RenderStage(string key, Sprite sprite, GameObject prefab)
    {
        var previewScene = EditorSceneManager.NewPreviewScene();
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
        var cameraObject = new GameObject("MapPreviewCamera");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, previewScene);
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        var renderers = instance.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.sprite == sprite).ToArray();
        var bounds = renderers[0].bounds;
        camera.orthographicSize = bounds.size.y * 0.5f;
        camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, -20);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.magenta;
        camera.scene = previewScene;
        var target = new RenderTexture(1672,941,24);
        camera.targetTexture = target;
        camera.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=target;
        var result = new Texture2D(1672,941,TextureFormat.RGB24,false);
        result.ReadPixels(new Rect(0,0,1672,941),0,0);result.Apply();
        File.WriteAllBytes(Path.Combine(Output,key+"-prefab.png"),result.EncodeToPNG());
        RenderTexture.active=previous;
        camera.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(result);
        UnityEngine.Object.DestroyImmediate(target);
        EditorSceneManager.ClosePreviewScene(previewScene);
    }

    static void Require(bool value,string message) { if(!value)throw new InvalidOperationException(message); }
}

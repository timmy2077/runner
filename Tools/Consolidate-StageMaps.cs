using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Explicit migration in a disposable QA checkout. Never runs on editor startup.
public static class StageMapConsolidation
{
    static readonly string[] Keys = { "Infancy", "Childhood", "Adolescence", "YoungAdult", "MiddleAge", "OldAge" };
    static readonly string[] Legacy = Enumerable.Range(1, 6).Select(i => "Assets/Prefabs/Level" + i).ToArray();
    static string output;
    static readonly List<string> changed = new List<string>();
    static readonly List<string> deleted = new List<string>();
    static readonly List<string> report = new List<string>();
    static readonly Dictionary<string, string> objectRemaps = new Dictionary<string, string>();

    [Serializable] class Manifest { public string[] changed, deleted, checks; }

    public static void Run()
    {
        try
        {
            Require(Application.isBatchMode, "Run only in isolated QA checkout.");
            Require(Directory.GetParent(Application.dataPath).Name == "StageMapCleanupQA", "Unexpected migration checkout.");
            var args = Environment.GetCommandLineArgs();
            output = args[Array.IndexOf(args, "-stageMapOutput") + 1];
            Directory.CreateDirectory(output);
            Require(Legacy.All(AssetDatabase.IsValidFolder), "Migration already applied or missing original assets.");
            var beforeLayouts = Layouts();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/StageMaps" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            int detached = 0, removedRenderers = 0;
            foreach (var path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (PrefabUtility.GetPrefabAssetType(asset) != PrefabAssetType.Variant) continue;
                var oldIds = ObjectIds(asset);
                string guid = AssetDatabase.AssetPathToGUID(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                try
                {
                    var obsolete = instance.GetComponentsInChildren<SpriteRenderer>(true).Where(IsOldBackground).ToArray();
                    var before = Snapshot(instance, new HashSet<Component>(obsolete));
                    var bounds = JourneyChunkBounds.Measure(instance, -9, 36);
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    foreach (var item in obsolete) UnityEngine.Object.DestroyImmediate(item);
                    var after = Snapshot(instance, new HashSet<Component>());
                    Compare(before, after, path + " unpack", output);
                    PrefabUtility.SaveAsPrefabAsset(instance, path, out bool success);
                    Require(success, "Save failed: " + path);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Require(PrefabUtility.GetPrefabAssetType(saved) == PrefabAssetType.Regular, "Still a variant: " + path);
                    var verification = (GameObject)PrefabUtility.InstantiatePrefab(saved);
                    try { Compare(before, Snapshot(verification, new HashSet<Component>()), path + " saved", output); }
                    finally { UnityEngine.Object.DestroyImmediate(verification); }
                    var measured = JourneyChunkBounds.Measure(saved, -9, 36);
                    Require(Mathf.Abs(bounds.left - measured.left) < .0001f && Mathf.Abs(bounds.right - measured.right) < .0001f, "Chunk bounds changed: " + path);
                    var newIds = ObjectIds(saved);
                    foreach (var pair in oldIds)
                        if (newIds.TryGetValue(pair.Key, out long newId) && pair.Value != newId)
                            objectRemaps["{fileID: " + pair.Value + ", guid: " + guid + ", type: 3}"] = "{fileID: " + newId + ", guid: " + guid + ", type: 3}";
                    changed.Add(path); detached++; removedRenderers += obsolete.Length;
                    report.Add(path + ": independent; gameplay serialized properties identical; old renderers removed=" + obsolete.Length);
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            Require(detached == 16, "Expected sixteen stage chunks, got " + detached);
            // Unity may assign new local IDs when a variant becomes a regular prefab.
            // Repair exact reference tokens while preserving the GUID and all other scene data.
            foreach (var file in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories))
            {
                if (!new[] { ".prefab", ".unity", ".asset", ".anim", ".controller" }.Contains(Path.GetExtension(file))) continue;
                if (Legacy.Any(p => file.Replace('\\', '/').StartsWith(p + "/"))) continue;
                string text = File.ReadAllText(file), patched = text;
                foreach (var pair in objectRemaps) patched = patched.Replace(pair.Key, pair.Value);
                if (patched == text) continue;
                File.WriteAllText(file, patched, new UTF8Encoding(false)); changed.Add(file.Replace('\\', '/'));
            }
            AssetDatabase.Refresh();
            foreach (string scene in new[] { "Assets/Scenes/0.unity", "Assets/Scenes/1.unity" })
            {
                Require(!EditorBuildSettings.scenes.Any(s => s.path == scene), "Legacy scene is in build: " + scene);
                Delete(scene);
            }
            // No remaining asset may depend on a legacy prefab before deletion.
            foreach (var file in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)))
            {
                if (Legacy.Any(p => file.StartsWith(p + "/"))) continue;
                foreach (var dep in AssetDatabase.GetDependencies(file, true))
                    Require(!Legacy.Any(p => dep.StartsWith(p + "/")), "Legacy dependency remains: " + file + " -> " + dep);
            }
            foreach (string folder in Legacy) Delete(folder);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            var afterLayouts = Layouts();
            Require(beforeLayouts.SequenceEqual(afterLayouts), "Scene catalogue, distances or lane rays changed.");
            report.Add("All six scene catalogues, span edges, distances and lane rays unchanged.");
            report.Add("Detached=" + detached + "; removed disabled old landscape renderers=" + removedRenderers + "; exact object-ID reference remaps=" + objectRemaps.Count);
            File.WriteAllText(Path.Combine(output, "migration.json"), JsonUtility.ToJson(new Manifest {
                changed = changed.Distinct().OrderBy(p => p).ToArray(), deleted = deleted.ToArray(), checks = report.ToArray()
            }, true));
            File.WriteAllText(Path.Combine(output, "migration.txt"), "STAGE MAP CONSOLIDATION PASSED\n" + string.Join("\n", report));
            Debug.Log("STAGE MAP CONSOLIDATION PASSED"); EditorApplication.Exit(0);
        }
        catch (Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }

    static void Delete(string path)
    {
        Require(AssetDatabase.DeleteAsset(path), "Delete failed: " + path); deleted.Add(path);
    }
    static bool IsOldBackground(SpriteRenderer r) => !r.enabled && r.sprite != null
        && !AssetDatabase.GetAssetPath(r.sprite).StartsWith("Assets/Art/StageMaps/")
        && r.sprite.bounds.size.x >= 2 && r.sprite.bounds.size.y >= 1;

    static string[] Layouts()
    {
        var results = new List<string>();
        for (int i = 0; i < Keys.Length; i++)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Start" + (i == 0 ? "" : " " + (i + 1)) + ".unity");
            var spawner = UnityEngine.Object.FindObjectOfType<ChunkSpawner>();
            var layout = JourneyChunkLayout.Build(spawner, 0);
            Require(layout != null, "No chunk layout for " + Keys[i]);
            var rails = UnityEngine.Object.FindObjectOfType<JourneyLaneRails>();
            Require(rails != null && rails.IsConfigured, "Missing lane rails.");
            var sb = new StringBuilder(Keys[i]);
            sb.Append("|" + layout.Count + "|" + layout.TotalDistance.ToString("R", CultureInfo.InvariantCulture));
            foreach (var p in layout.prefabs) sb.Append("|" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(p)));
            foreach (float edge in layout.edges) sb.Append("|" + edge.ToString("R", CultureInfo.InvariantCulture));
            sb.Append("|" + rails.nearRay.position.ToString("F6") + "|" + rails.farRay.position.ToString("F6"));
            results.Add(sb.ToString());
        }
        return results.ToArray();
    }

    static string PathOf(Transform item, Transform root)
    {
        if (item == root) return "$";
        return PathOf(item.parent, root) + "/" + item.GetSiblingIndex() + ":" + item.name;
    }
    static string LocalKey(UnityEngine.Object obj, Transform root)
    {
        var go = obj as GameObject; var c = obj as Component;
        var t = go != null ? go.transform : c != null ? c.transform : null;
        if (t == null || (t != root && !t.IsChildOf(root))) return null;
        return PathOf(t, root) + (go != null ? "/GO" : "/" + c.GetType().FullName + "#" + Array.IndexOf(c.GetComponents(c.GetType()), c));
    }
    static Dictionary<string, long> ObjectIds(GameObject root)
    {
        var result = new Dictionary<string, long>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            foreach (var obj in new UnityEngine.Object[] { t.gameObject }.Concat(t.GetComponents<Component>()))
                if (obj != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long id))
                    result[LocalKey(obj, root.transform)] = id;
        }
        return result;
    }
    static SortedDictionary<string, string> Snapshot(GameObject root, HashSet<Component> omitted)
    {
        var result = new SortedDictionary<string, string>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            result[PathOf(t, root.transform) + "/GO"] = t.name + "|" + t.gameObject.activeSelf + "|" + t.gameObject.layer + "|" + t.tag + "|" + (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject);
            foreach (var c in t.GetComponents<Component>())
            {
                Require(c != null, "Missing script: " + t.name);
                if (omitted.Contains(c)) continue;
                var so = new SerializedObject(c); var property = so.GetIterator();
                bool descend = true;
                while (property.Next(descend))
                {
                    descend = true;
                    string p = property.propertyPath;
                    if (p == "m_GameObject" || p == "m_CorrespondingSourceObject" || p.StartsWith("m_Prefab") || p == "m_RootOrder") { descend = false; continue; }
                    if (property.propertyType == SerializedPropertyType.Generic) continue;
                    string value;
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        descend = false;
                        var obj = property.objectReferenceValue;
                        value = obj == null ? "null" : LocalKey(obj, root.transform);
                        if (value == null)
                        {
                            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long id)) value = guid + ":" + id;
                            else value = obj.GetType().FullName + ":" + obj.name;
                        }
                    }
                    else
                    {
                        switch (property.propertyType)
                        {
                            case SerializedPropertyType.Integer: value = property.longValue.ToString(); break;
                            case SerializedPropertyType.Boolean: value = property.boolValue.ToString(); break;
                            case SerializedPropertyType.Float: value = property.doubleValue.ToString("R", CultureInfo.InvariantCulture); break;
                            case SerializedPropertyType.String: value = property.stringValue; break;
                            case SerializedPropertyType.Color: value = property.colorValue.ToString("F6"); break;
                            case SerializedPropertyType.Vector2: value = property.vector2Value.ToString("F6"); break;
                            case SerializedPropertyType.Vector3: value = property.vector3Value.ToString("F6"); break;
                            case SerializedPropertyType.Vector4: value = property.vector4Value.ToString("F6"); break;
                            case SerializedPropertyType.Quaternion: value = property.quaternionValue.ToString("F6"); break;
                            case SerializedPropertyType.Rect: value = property.rectValue.ToString("F6"); break;
                            case SerializedPropertyType.Bounds: value = property.boundsValue.ToString("F6"); break;
                            case SerializedPropertyType.Enum: value = property.intValue.ToString(); break;
                            case SerializedPropertyType.ArraySize: value = property.intValue.ToString(); break;
                            case SerializedPropertyType.LayerMask: value = property.intValue.ToString(); break;
                            default: throw new InvalidOperationException("Unhandled serialized property " + c.GetType() + "." + p + ":" + property.propertyType);
                        }
                    }
                    result[LocalKey(c, root.transform) + "." + p] = value;
                }
            }
        }
        return result;
    }
    static void Compare(SortedDictionary<string, string> before, SortedDictionary<string, string> after, string label, string folder)
    {
        var differences = before.Keys.Union(after.Keys).Where(k => !before.ContainsKey(k) || !after.ContainsKey(k) || before[k] != after[k]).ToArray();
        if (differences.Length == 0) return;
        File.WriteAllLines(Path.Combine(folder, "snapshot-differences.txt"), new[] { label }.Concat(differences.Select(k => k + "\n  before: " + (before.ContainsKey(k) ? before[k] : "MISSING") + "\n  after: " + (after.ContainsKey(k) ? after[k] : "MISSING"))));
        throw new InvalidOperationException("Gameplay snapshot changed: " + label + "; " + differences[0]);
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

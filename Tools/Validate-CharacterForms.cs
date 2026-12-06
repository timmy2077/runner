using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Explicit isolated build/QA. Never installed as an automatic asset import callback.
public static class CharacterFormsValidation
{
    [Serializable] class Manifest { public Definition definition; public Frame[] frames; public int count, clipCount; public string controller, originalController; }
    [Serializable] class Definition { public string id, stage, form, prefix; }
    [Serializable] class Frame { public string original, variant; public int[] canvas, alphaBounds; }
    static string output;
    public static void Run()
    {
        GameObject sample = null;
        try {
            Require(Application.isBatchMode, "Use isolated QA project");
            var args = Environment.GetCommandLineArgs(); output = args[Array.IndexOf(args, "-formsOutput") + 1];
            int totalFrames = 0, totalClips = 0, totalKeys = 0;
            foreach (string id in new[] { "middle-age-worker", "childhood-frog", "young-adult-suit" }) {
                var report = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(output, id, "installed-frames.json")));
                string root = "Assets/Sprite/角色动画/" + report.definition.stage + "/";
                Require(report.frames.Length == report.count, "Frame count mismatch " + id);
                foreach (var frame in report.frames) {
                    var original = AssetDatabase.LoadAssetAtPath<Sprite>(frame.original);
                    var variant = AssetDatabase.LoadAssetAtPath<Sprite>(frame.variant);
                    Require(original != null && variant != null, "Unresolved sprite " + frame.variant);
                    Require(original.rect == variant.rect && original.pivot == variant.pivot && original.pixelsPerUnit == variant.pixelsPerUnit,
                        "Rect/pivot/PPU changed " + frame.variant);
                    var before = (TextureImporter)AssetImporter.GetAtPath(frame.original);
                    var after = (TextureImporter)AssetImporter.GetAtPath(frame.variant);
                    Require(after.alphaIsTransparency && before.textureCompression == after.textureCompression
                        && before.mipmapEnabled == after.mipmapEnabled && before.filterMode == after.filterMode, "Import settings changed " + frame.variant);
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try {
                        Require(texture.LoadImage(File.ReadAllBytes(frame.variant)), "Cannot decode PNG");
                        Require(texture.width == frame.canvas[0] && texture.height == frame.canvas[1], "PNG size mismatch");
                        var pixels = texture.GetPixels32(); int left = texture.width, bottom = texture.height, right = -1, top = -1, antialias = 0;
                        for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++) {
                            byte alpha = pixels[y * texture.width + x].a;
                            if (alpha == 0) continue;
                            if (alpha < 255) antialias++;
                            left = Math.Min(left, x); right = Math.Max(right, x); bottom = Math.Min(bottom, y); top = Math.Max(top, y);
                        }
                        Require(left == frame.alphaBounds[0] && texture.height - 1 - top == frame.alphaBounds[1]
                            && right + 1 == frame.alphaBounds[2] && texture.height - bottom == frame.alphaBounds[3], "Visible bounds changed " + frame.variant);
                        Require(antialias > 50, "Missing smooth alpha edge " + frame.variant);
                    } finally { UnityEngine.Object.DestroyImmediate(texture); }
                }
                sample = new GameObject("FormAnimationSample", typeof(SpriteRenderer), typeof(Animator));
                sample.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                AnimationMode.StartAnimationMode();
                int clips = 0, keys = 0;
                foreach (string source in Directory.GetFiles(root + "动画片段/普通形态", "*.anim")) {
                    var original = AssetDatabase.LoadAssetAtPath<AnimationClip>(source.Replace('\\', '/'));
                    var variant = AssetDatabase.LoadAssetAtPath<AnimationClip>(root + "动画片段/" + report.definition.form + "/" + Path.GetFileName(source));
                    Require(original != null && variant != null && original.length == variant.length && original.frameRate == variant.frameRate
                        && original.isLooping == variant.isLooping, "Clip duration/rate/loop mismatch " + source);
                    var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                    var originalKeys = AnimationUtility.GetObjectReferenceCurve(original, binding);
                    var variantKeys = AnimationUtility.GetObjectReferenceCurve(variant, binding);
                    Require(originalKeys.Length == variantKeys.Length && variantKeys.Length > 0, "Key count changed " + source);
                    // Newly cloned YAML clips need Unity's native binding table populated once.
                    AnimationUtility.SetObjectReferenceCurve(variant, binding, variantKeys);
                    AnimationUtility.SetAnimationClipSettings(variant, AnimationUtility.GetAnimationClipSettings(original));
                    EditorUtility.SetDirty(variant);
                    for (int i = 0; i < variantKeys.Length; i++) {
                        Require(originalKeys[i].time == variantKeys[i].time && variantKeys[i].value is Sprite
                            && variantKeys[i].value != originalKeys[i].value && AssetDatabase.GetAssetPath(variantKeys[i].value).Contains("/" + report.definition.form + "/"), "Unbound form key " + source);
                        if (variantKeys[i].time >= variant.length) continue;
                        float next = i + 1 < variantKeys.Length ? variantKeys[i + 1].time : variant.length;
                        AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(sample, variant, (variantKeys[i].time + next) * .5f); AnimationMode.EndSampling();
                        Require(sample.GetComponent<SpriteRenderer>().sprite == variantKeys[i].value, "Wrong sampled frame " + source + ":" + i); keys++;
                    }
                    clips++;
                }
                Require(clips == report.clipCount, "Missing clips " + id); AnimationMode.StopAnimationMode();
                var normal = AssetDatabase.LoadAssetAtPath<AnimatorController>(report.originalController);
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(report.controller);
                Require(normal != null && controller != null, "Missing controller " + id);
                Require(normal.parameters.Select(p => p.name + ":" + p.type).SequenceEqual(controller.parameters.Select(p => p.name + ":" + p.type)), "Animator parameters changed");
                Require(normal.layers.Length == controller.layers.Length, "Layers changed");
                for (int layer = 0; layer < normal.layers.Length; layer++) {
                    var states = normal.layers[layer].stateMachine.states;
                    Require(states.Length == controller.layers[layer].stateMachine.states.Length, "State count changed");
                    foreach (var source in states) {
                        var state = controller.layers[layer].stateMachine.states.Single(s => s.state.name == source.state.name).state;
                        Require(source.state.transitions.Length == state.transitions.Length && source.state.timeParameter == state.timeParameter
                            && source.state.timeParameterActive == state.timeParameterActive && state.motion != null
                            && AssetDatabase.GetAssetPath(state.motion).Contains("/" + report.definition.form + "/"), "State binding changed " + state.name);
                    }
                }
                string prefabFolder = root + "预制体/" + report.definition.form;
                Directory.CreateDirectory(prefabFolder); AssetDatabase.Refresh();
                string prefabPath = prefabFolder + "/" + report.definition.prefix + "Visual.prefab";
                if (!File.Exists(prefabPath)) {
                    sample.name = report.definition.prefix + "Visual";
                    sample.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(report.frames.First(f => f.variant.Contains("/待机/")).variant);
                    sample.GetComponent<Animator>().runtimeAnimatorController = controller;
                    PrefabUtility.SaveAsPrefabAsset(sample, prefabPath);
                }
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Require(prefab != null && prefab.GetComponent<SpriteRenderer>().sprite != null && prefab.GetComponent<Animator>().runtimeAnimatorController == controller
                    && prefab.GetComponentInChildren<Rigidbody2D>() == null && prefab.GetComponentInChildren<Collider2D>() == null, "Preview prefab invalid");
                AssetDatabase.SaveAssets(); UnityEngine.Object.DestroyImmediate(sample); sample = null;
                string result = id + ": " + report.count + " transparent sprites; original visible bounds/canvas/pivot/PPU retained; " + clips + " clips; " + keys + " sampled key intervals; controller states/parameters/transitions retained; visual prefab ready.";
                File.WriteAllText(Path.Combine(output, id, "unity-validation.txt"), result); Debug.Log(result);
                totalFrames += report.count; totalClips += clips; totalKeys += keys;
            }
            string summary = "CHARACTER FORMS PASSED: three forms; " + totalFrames + " sprites, " + totalClips + " clips, " + totalKeys + " sampled key intervals; original size/pivot/PPU, transparent antialiased edges, controller bindings and three preview prefabs verified.";
            File.WriteAllText(Path.Combine(output, "unity-validation.txt"), summary); Debug.Log(summary); EditorApplication.Exit(0);
        } catch (Exception e) {
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "unity-validation.txt"), e.ToString());
            Debug.LogError(e); EditorApplication.Exit(1);
        } finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); if (sample != null) UnityEngine.Object.DestroyImmediate(sample); }
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
}

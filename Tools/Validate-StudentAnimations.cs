using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class StudentAnimationValidation
{
    const string Base = "Assets/Sprite/角色动画/少年动画/";
    [Serializable] class Report { public Frame[] frames; }
    [Serializable] class Frame { public string original, student; }
    public static void Run()
    {
        string output = "";
        GameObject sample = null;
        try {
            Require(Application.isBatchMode, "Isolated QA only");
            var args = Environment.GetCommandLineArgs(); output = args[Array.IndexOf(args, "-studentOutput") + 1];
            var report = JsonUtility.FromJson<Report>(File.ReadAllText(Path.Combine(output, "installed-frames.json")));
            Require(report.frames.Length == 57, "Wrong frame count");
            foreach (var frame in report.frames) {
                var original = AssetDatabase.LoadAssetAtPath<Sprite>(frame.original);
                var student = AssetDatabase.LoadAssetAtPath<Sprite>(frame.student);
                Require(original != null && student != null, "Missing sprite " + frame.student);
                Require(original.rect == student.rect && original.pivot == student.pivot && original.pixelsPerUnit == student.pixelsPerUnit,
                    "Scale/pivot mismatch " + frame.student);
                var a = (TextureImporter)AssetImporter.GetAtPath(frame.original);
                var b = (TextureImporter)AssetImporter.GetAtPath(frame.student);
                Require(a.textureCompression == b.textureCompression && a.mipmapEnabled == b.mipmapEnabled
                    && b.alphaIsTransparency && a.filterMode == b.filterMode, "Import mismatch " + frame.student);
            }
            sample = new GameObject("StudentAnimationSample", typeof(SpriteRenderer), typeof(Animator));
            sample.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            AnimationMode.StartAnimationMode();
            int sampled = 0, clips = 0;
            foreach (string file in Directory.GetFiles(Base + "动画片段/普通形态", "*.anim")) {
                var original = AssetDatabase.LoadAssetAtPath<AnimationClip>(file.Replace('\\', '/'));
                var student = AssetDatabase.LoadAssetAtPath<AnimationClip>(Base + "动画片段/学生形态/" + Path.GetFileName(file));
                Require(original != null && student != null && original.length == student.length
                    && original.frameRate == student.frameRate && original.isLooping == student.isLooping, "Clip timing changed " + file);
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var before = AnimationUtility.GetObjectReferenceCurve(original, binding);
                var after = AnimationUtility.GetObjectReferenceCurve(student, binding);
                Require(before.Length == after.Length, "Key count changed");
                // Populate Unity's native binding table on newly cloned YAML clips.
                // This edits only the isolated student assets; ordinary clips stay untouched.
                AnimationUtility.SetObjectReferenceCurve(student, binding, after);
                AnimationUtility.SetAnimationClipSettings(student, AnimationUtility.GetAnimationClipSettings(original));
                EditorUtility.SetDirty(student);
                for (int i = 0; i < after.Length; i++) {
                    Require(before[i].time == after[i].time && after[i].value is Sprite && after[i].value != before[i].value
                        && AssetDatabase.GetAssetPath(after[i].value).Contains("/学生形态/"), "Wrong student key " + file + ":" + i);
                    // Sample inside each key's interval. Endpoint-only keys have no display interval.
                    if (after[i].time >= student.length) continue;
                    float next = i + 1 < after.Length ? after[i + 1].time : student.length;
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(sample, student, (after[i].time + next) * .5f);
                    AnimationMode.EndSampling();
                    Require(sample.GetComponent<SpriteRenderer>().sprite == after[i].value,
                        "Sampling did not display expected pose: " + file + " key " + i + " expected " + after[i].value.name
                        + " actual " + sample.GetComponent<SpriteRenderer>().sprite?.name); sampled++;
                }
                clips++;
            }
            Require(clips == 10, "Expected ten animation clips");
            AnimationMode.StopAnimationMode();
            var normal = AssetDatabase.LoadAssetAtPath<AnimatorController>(Base + "动画控制器/普通形态/Resources/JourneyArt/BoyLocomotion.controller");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Base + "动画控制器/学生形态/BoyStudentLocomotion.controller");
            Require(normal != null && controller != null && Resources.Load<RuntimeAnimatorController>("JourneyArt/BoyLocomotion") == normal,
                "Default controller resource path broken");
            Require(normal.parameters.Select(p => p.name + ":" + p.type).SequenceEqual(controller.parameters.Select(p => p.name + ":" + p.type)), "Controller parameters changed");
            var states = normal.layers[0].stateMachine.states;
            foreach (var state in states) {
                var student = controller.layers[0].stateMachine.states.Single(s => s.state.name == state.state.name).state;
                Require(student.transitions.Length == state.state.transitions.Length && student.motion != null
                    && AssetDatabase.GetAssetPath(student.motion).Contains("/学生形态/"), "Controller transition/motion mismatch " + student.name);
            }
            foreach (string stage in new[] { "婴儿动画", "童年动画", "少年动画", "青年动画", "中年动画", "老年动画" })
                foreach (string category in Directory.GetDirectories("Assets/Sprite/角色动画/" + stage)) {
                    Require(Directory.Exists(category + "/普通形态"), "Missing normal-form category " + category);
                    Require(Directory.GetFiles(category).All(f => f.EndsWith(".meta")), "Loose assets in action folder " + category);
                }
            // Create a new visual-only preview asset once. It does not change any game/player binding.
            const string prefabFolder = Base + "预制体/学生形态";
            Directory.CreateDirectory(prefabFolder); AssetDatabase.Refresh();
            string prefabPath = prefabFolder + "/BoyStudentVisual.prefab";
            if (!File.Exists(prefabPath)) {
                sample.name = "BoyStudentVisual";
                sample.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Base + "待机/学生形态/BoyStudentIdle_01.png");
                sample.GetComponent<Animator>().runtimeAnimatorController = controller;
                PrefabUtility.SaveAsPrefabAsset(sample, prefabPath); AssetDatabase.SaveAssets();
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Require(prefab != null && prefab.GetComponent<Animator>().runtimeAnimatorController == controller
                && prefab.GetComponent<SpriteRenderer>().sprite != null, "Student preview prefab binding missing");
            string result = "STUDENT ANIMATIONS PASSED: 57 sprites retain original canvas, pivot, pixels-per-unit and import settings; 10 clips retain timing/loop flags; " + sampled
                + " sprite keys sampled; complete student controller states/transitions and original Resources load preserved; six stages use action/form folders; new visual-only prefab created.";
            File.WriteAllText(Path.Combine(output, "unity-validation.txt"), result); Debug.Log(result); EditorApplication.Exit(0);
        } catch (Exception e) {
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "unity-validation.txt"), e.ToString());
            Debug.LogError(e); EditorApplication.Exit(1);
        } finally { if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode(); if (sample != null) UnityEngine.Object.DestroyImmediate(sample); }
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
}

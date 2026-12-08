using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class RenderPortabilityValidation
{
    static readonly List<string> findings = new List<string>();
    static int renderers, materials;
    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("JOURNEY_RENDER_PORTABILITY_OUTPUT");
        try
        {
            Require(Application.isBatchMode && Directory.GetParent(Application.dataPath).Name.StartsWith("RenderPortabilityQA"), "Fresh isolated project required");
            Require(!EditorUtility.scriptCompilationFailed, "Project script compilation failed");
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UniversalRenderPipeline).Assembly);
            Require(package != null && package.version == "14.0.12", "Resolved URP must be 14.0.12");
            findings.Add("Unity=" + Application.unityVersion + "; URP=" + package.version + "; source=" + package.source);
            var pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            Require(pipeline != null, "Graphics pipeline missing");
            var serialized = new SerializedObject(pipeline);
            var rendererList = serialized.FindProperty("m_RendererDataList");
            Require(rendererList != null && rendererList.arraySize > 0, "Renderer list missing");
            Require(rendererList.GetArrayElementAtIndex(0).objectReferenceValue is Renderer2DData, "2D renderer script missing");
            foreach (var name in new[] { "Universal Render Pipeline/2D/Sprite-Lit-Default", "Universal Render Pipeline/2D/Sprite-Unlit-Default", "LifeJourney/Card Surface Highlight" })
            {
                var shader = Shader.Find(name);
                Require(shader != null && shader.isSupported, "Missing or unsupported shader: " + name);
                Require(!ShaderUtil.ShaderHasError(shader), "Shader compilation errors: " + name);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                CheckMaterial(material, path);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs", "Assets/Sprite" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root != null) CheckRenderers(root, path);
            }
            foreach (var scene in EditorBuildSettings.scenes.Where(s => s.enabled))
            {
                var opened = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
                foreach (var root in opened.GetRootGameObjects()) CheckRenderers(root, scene.path);
            }
            findings.Add("Checked renderer instances=" + renderers + "; material uses=" + materials);
            findings.Add("No missing renderer material or shader references; pipeline and 2D shader checks passed.");
            File.WriteAllText(Path.Combine(output, "validation.txt"), "PASS\n" + string.Join("\n", findings));
            Debug.Log("RENDER PORTABILITY PASS\n" + string.Join("\n", findings));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(output, "validation.txt"), "FAIL\n" + string.Join("\n", findings) + "\n" + e);
            Debug.LogError(e); EditorApplication.Exit(1);
        }
    }
    static void CheckRenderers(GameObject root, string path)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderers++;
            foreach (var material in renderer.sharedMaterials) CheckMaterial(material, path + "/" + renderer.name);
        }
    }
    static void CheckMaterial(Material material, string path)
    {
        materials++;
        Require(material != null, "Missing material at " + path);
        Require(material.shader != null && material.shader.name != "Hidden/InternalErrorShader", "Missing shader at " + path);
        Require(material.shader.isSupported && !ShaderUtil.ShaderHasError(material.shader), "Unsupported shader at " + path + ": " + material.shader.name);
    }
    static void Require(bool ok, string message) { if (!ok) throw new Exception(message); }
}

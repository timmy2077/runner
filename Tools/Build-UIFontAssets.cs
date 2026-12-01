using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Explicit, isolated asset preparation; never rebuilds authored UI prefabs.
public static class UIFontAssetPreparation
{
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode) throw new Exception("Use the isolated QA project.");
            Directory.CreateDirectory("Assets/Resources/JourneyUI/Fonts");
            AssetDatabase.Refresh();
            var report = new System.Text.StringBuilder();
            Prepare("MiSansRegularSDF", "Assets/Fronts/MISANS-NORMAL.TTF", report);
            Prepare("MiSansBoldSDF", "Assets/Fronts/MISANS-BOLD.TTF", report);
            Prepare("RobotoBoldSDF", "Assets/TextMesh Pro/Examples & Extras/Fonts/Roboto-Bold.ttf", report);
            var handwriting = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/JourneyUI/MainMenuReference/MainMenuHandwritingSDF.asset");
            Record("HandwritingSDF", handwriting, report);
            File.WriteAllText("font-manifest.tsv", report.ToString());
            Debug.Log("UI FONT ASSETS PREPARED"); EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static void Prepare(string name, string source, System.Text.StringBuilder report)
    {
        string path = "Assets/Resources/JourneyUI/Fonts/" + name + ".asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font == null)
        {
            font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(source), 72, 8,
                GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
            font.name = name; font.isMultiAtlasTexturesEnabled = true;
            string corpus = File.ReadAllText("font-corpus.txt");
            font.TryAddCharacters(corpus, out string missing);
            font.atlasTextures.ToList().ForEach(t => { t.filterMode = FilterMode.Bilinear; t.anisoLevel = 0; });
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
            EditorUtility.SetDirty(font); AssetDatabase.SaveAssets();
            Debug.Log(name + ": " + font.characterTable.Count + " glyphs; missing=" + missing.Length);
        }
        Record(name, font, report);
    }
    static void Record(string name, TMP_FontAsset font, System.Text.StringBuilder report)
    {
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(font.material, out string guid, out long id);
        report.AppendLine(name + "\t" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(font)) + "\t" + id);
    }
}

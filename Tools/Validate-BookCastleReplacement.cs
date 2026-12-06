using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Explicit isolated texture import only; never rebuilds the authored prefab.
public static class BookCastleReplacementQA
{
    [Serializable] class Item { public string path, guid; public int[] size; public float ppu, pivotX, pivotY, originalVisibleHeight; }
    [Serializable] class Plan { public Item[] items; }
    public static void Run()
    {
        try
        {
            if (!Application.isBatchMode || Directory.GetParent(Application.dataPath).Name != "StageMapCleanupQA")
                throw new Exception("Use the isolated QA project.");
            var args = Environment.GetCommandLineArgs();
            var output = args[Array.IndexOf(args, "-childhoodOutput") + 1];
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(output, "plan.json")));
            var report = new StringBuilder();
            foreach (var item in plan.items)
            {
                AssetDatabase.ImportAsset(item.path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(item.path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = item.ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 256;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(item.pivotX, item.pivotY);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                foreach (var platform in new[] { "DefaultTexturePlatform", "Standalone", "Android", "iPhone", "WebGL" })
                {
                    var p = importer.GetPlatformTextureSettings(platform);
                    p.maxTextureSize = 256;
                    p.textureCompression = TextureImporterCompression.Uncompressed;
                    if (platform != "DefaultTexturePlatform") p.overridden = false;
                    importer.SetPlatformTextureSettings(p);
                }
                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(item.path);
                if (sprite == null || AssetDatabase.AssetPathToGUID(item.path) != item.guid ||
                    sprite.texture.width != item.size[0] || sprite.texture.height != item.size[1] ||
                    Mathf.Abs(sprite.pixelsPerUnit-item.ppu) > .001f)
                    throw new Exception("Sprite import mismatch: " + item.path);
                report.AppendLine(item.path + " : " + sprite.rect.size + "; PPU=" + sprite.pixelsPerUnit + "; pivot=" + sprite.pivot);
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab");
            if (prefab.GetComponentsInChildren<Component>(true).Any(c => c == null)) throw new Exception("Missing prefab component.");
            var art = prefab.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.name == "Artwork").ToArray();
            if (art.Length != 6 || art.Any(r => r.sprite == null)) throw new Exception("Missing artwork sprite.");
            File.WriteAllText(Path.Combine(output, "validation.txt"), report + "Six existing artwork references resolved; prefab not rewritten.\n");
            Debug.Log("BOOK CASTLE IMPORT PASSED");
            ChildhoodSampleWorkshop.Preview();
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}

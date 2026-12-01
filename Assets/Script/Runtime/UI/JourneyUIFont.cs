using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Resolves legacy Font settings for initial creation/explicit appearance overrides only.
// Authored TMP components keep their Inspector font and material during normal UI use.
public static class JourneyUIFont
{
    static readonly Dictionary<string, TMP_FontAsset> Cache = new Dictionary<string, TMP_FontAsset>();
    public static TMP_FontAsset Regular => Load("MiSansRegularSDF");
    public static TMP_FontAsset Bold => Load("MiSansBoldSDF");

    public static TMP_FontAsset Resolve(Font source, bool strong = false)
    {
        if (source == null) return strong ? Bold : Regular;
        string name = source.name;
        if (name.Contains("MISANS")) return strong || name.Contains("BOLD") ? Bold : Regular;
        if (name.Contains("乐米")) return Resources.Load<TMP_FontAsset>("JourneyUI/MainMenuReference/MainMenuHandwritingSDF");
        if (name.Contains("Roboto")) return Load("RobotoBoldSDF");
        // Preserve explicitly assigned custom fonts without rebuilding or moving any UI.
        if (!Cache.TryGetValue(name, out var font))
        {
            font = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic);
            font.isMultiAtlasTexturesEnabled = true;
            Cache[name] = font;
        }
        return font;
    }

    static TMP_FontAsset Load(string name)
    {
        if (!Cache.TryGetValue(name, out var font) || font == null)
            Cache[name] = font = Resources.Load<TMP_FontAsset>("JourneyUI/Fonts/" + name);
        return font;
    }
}

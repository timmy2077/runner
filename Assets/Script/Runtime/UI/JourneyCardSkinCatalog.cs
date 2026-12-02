using System;
using System.Collections.Generic;
using UnityEngine;

// Paths keep the six themes independently loadable through Resources.
[CreateAssetMenu(menuName = "Life Journey/闪卡时期皮肤", fileName = "JourneyCardSkinCatalog")]
public sealed class JourneyCardSkinCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Skin
    {
        public LifeStage stage;
        public string displayName;
        [Tooltip("相对于 Resources 的路径，不带扩展名。")]
        public string cardBackground;
        public string stageBadge;
        public string itemIcon;
        public string itemName;
        public Color itemBackground = Color.white;
    }

    public Skin[] skins = new Skin[0];
    readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();

    public static JourneyCardSkinCatalog Load() => Resources.Load<JourneyCardSkinCatalog>("JourneyCardSkinCatalog");

    public Skin Find(LifeStage stage)
    {
        foreach (var skin in skins)
            if (skin != null && skin.stage == stage) return skin;
        return null;
    }

    public Sprite LoadSprite(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (loaded.TryGetValue(path, out var sprite) && sprite != null) return sprite;
        sprite = Resources.Load<Sprite>(path);
        if (sprite != null) loaded[path] = sprite;
        else Debug.LogWarning("闪卡素材未找到（Resources）：" + path, this);
        return sprite;
    }
}

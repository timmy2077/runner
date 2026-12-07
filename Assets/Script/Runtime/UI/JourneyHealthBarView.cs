using UnityEngine;
using UnityEngine.UI;

// Boss health only. Layout remains authored in GameHUD.
[DisallowMultipleComponent]
public sealed class JourneyHealthBarView : MonoBehaviour
{
    public Image fill;
    public Sprite redSprite;
    public Sprite orangeSprite;
    public Sprite yellowSprite;
    [Range(0, 1), Tooltip("血量不超过此比例时使用橙色。")]
    public float orangeThreshold = 0.66f;
    [Range(0, 1), Tooltip("血量不超过此比例时使用黄色。")]
    public float yellowThreshold = 0.33f;

    public void SetHealth(int current, int maximum)
    {
        float ratio = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
        if (fill == null) return;
        fill.fillAmount = ratio;
        var sprite = ratio <= yellowThreshold ? yellowSprite : ratio <= orangeThreshold ? orangeSprite : redSprite;
        if (sprite != null) fill.sprite = sprite;
    }
}

using UnityEngine;
using UnityEngine.UI;

// Boss health only. Layout remains authored in GameHUD.
[DisallowMultipleComponent]
public sealed class JourneyHealthBarView : MonoBehaviour
{
    public Image fill;
    [Tooltip("第一形态的血条；该形态扣血时只缩短，不换色。")]
    public Sprite redSprite;
    [Tooltip("第二形态的血条；进入第二形态时切换。")]
    public Sprite orangeSprite;
    [Tooltip("第三形态及后续形态的血条。")]
    public Sprite yellowSprite;

    public void SetHealth(int current, int maximum, int formIndex = 0)
    {
        float ratio = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0;
        if (fill == null) return;
        fill.fillAmount = ratio;
        var sprite = formIndex >= 2 ? yellowSprite : formIndex == 1 ? orangeSprite : redSprite;
        if (sprite != null) fill.sprite = sprite;
    }
}

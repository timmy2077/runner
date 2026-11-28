using UnityEngine;

// Attach only to UI content; the camera, Canvas and full-screen backdrops stay full bleed.
[DisallowMultipleComponent, RequireComponent(typeof(RectTransform)), DefaultExecutionOrder(-200)]
public sealed class JourneySafeArea : MonoBehaviour
{
    RectTransform rect;

    public static RectTransform Create(RectTransform parent)
    {
        var content = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(parent, false);
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        content.gameObject.AddComponent<JourneySafeArea>();
        return content;
    }

    void OnEnable() => Refresh();
    void Update() => Refresh();
    public void Refresh() => Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height));

    // Pixel rectangle uses Unity's bottom-left origin. Also supports viewport-driven hosts.
    public void Apply(Rect safePixels, Vector2 screenSize)
    {
        if (rect == null) rect = (RectTransform)transform;
        var normalized = Normalize(safePixels, screenSize);
        Vector2 min = normalized.min, max = normalized.max;
        if (rect.anchorMin == min && rect.anchorMax == max) return;
        // Keep authored padding in Canvas units, so it is added inside the safe area.
        var paddingMin = rect.offsetMin;
        var paddingMax = rect.offsetMax;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = paddingMin;
        rect.offsetMax = paddingMax;
    }

    public static Rect Normalize(Rect safePixels, Vector2 screenSize)
    {
        if (screenSize.x <= 0 || screenSize.y <= 0 || safePixels.width <= 0 || safePixels.height <= 0)
            return new Rect(0, 0, 1, 1);
        float left = Mathf.Clamp01(safePixels.xMin / screenSize.x);
        float bottom = Mathf.Clamp01(safePixels.yMin / screenSize.y);
        float right = Mathf.Clamp01(safePixels.xMax / screenSize.x);
        float top = Mathf.Clamp01(safePixels.yMax / screenSize.y);
        return right > left && top > bottom ? Rect.MinMaxRect(left, bottom, right, top) : new Rect(0, 0, 1, 1);
    }
}

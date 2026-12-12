using UnityEngine;

// Moves an authored cloud Image while the menu is visible. The prefab owns the art and layout.
[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class MainMenuCloudDrift : MonoBehaviour
{
    [Min(0f), SerializeField, Tooltip("水平飘动幅度，主菜单设计像素。")]
    float horizontalAmplitude = 24f;
    [Min(0f), SerializeField, Tooltip("轻微上下浮动幅度，主菜单设计像素。")]
    float verticalAmplitude = 2f;
    [Min(0.1f), SerializeField, Tooltip("往返一次所需秒数。")]
    float cycleSeconds = 12f;

    RectTransform rect;
    Vector2 authoredPosition;
    float elapsed;

    void Awake()
    {
        rect = (RectTransform)transform;
        authoredPosition = rect.anchoredPosition;
    }

    void OnEnable()
    {
        if (rect == null) return;
        elapsed = 0f;
        rect.anchoredPosition = authoredPosition;
    }

    void Update()
    {
        if (rect == null) return;
        float period = Mathf.Max(0.1f, cycleSeconds);
        elapsed = Mathf.Repeat(elapsed + Time.unscaledDeltaTime, period);
        float phase = elapsed * (Mathf.PI * 2f / period);
        rect.anchoredPosition = authoredPosition + new Vector2(
            horizontalAmplitude * Mathf.Sin(phase),
            verticalAmplitude * (Mathf.Cos(phase) - 1f));
    }

    void OnDisable()
    {
        if (rect != null) rect.anchoredPosition = authoredPosition;
    }
}

using UnityEngine;
using UnityEngine.UI;

// The image, size, anchors and colors are authored in BossWarningPanel.prefab.
[DisallowMultipleComponent]
public sealed class JourneyBossWarningView : MonoBehaviour
{
    public Canvas canvas;
    [Header("预警背景呼吸")]
    public Graphic warningBackground;
    [Min(0.05f), Tooltip("渐显和渐隐合计的完整周期，单位秒。1 表示半秒渐显、半秒渐隐。")]
    public float pulseCycleSeconds = 1f;
    [Range(0, 1), Tooltip("最暗时的不透明度倍数。最亮时沿用 WarningBg 的原始颜色和 Alpha。")]
    public float minimumOpacity;
    float pulseElapsed;

    void Awake()
    {
        if (warningBackground != null) return;
        var background = transform.Find("WarningBg");
        if (background != null) warningBackground = background.GetComponent<Graphic>();
    }

    void OnEnable()
    {
        pulseElapsed = 0;
        ApplyPulse();
    }

    void OnDisable()
    {
        pulseElapsed = 0;
        if (warningBackground != null) warningBackground.canvasRenderer.SetAlpha(1);
    }

    public void Show(bool value) { gameObject.SetActive(value); if(canvas!=null)canvas.enabled=value; }
    void Update()
    {
        var session = LifeJourneySession.Instance;
        bool warning = session != null && session.IsPlaying
            && session.Encounter != null && session.Encounter.State == JourneyEncounterState.Warning;
        if (canvas != null) canvas.enabled = warning;
        if (!warning) return;
        float cycle = Mathf.Max(0.05f, pulseCycleSeconds);
        pulseElapsed = Mathf.Repeat(pulseElapsed + Time.deltaTime, cycle);
        ApplyPulse();
    }

    void ApplyPulse()
    {
        if (warningBackground == null) return;
        float phase = pulseElapsed / Mathf.Max(0.05f, pulseCycleSeconds);
        float opacity = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2);
        warningBackground.canvasRenderer.SetAlpha(Mathf.Lerp(Mathf.Clamp01(minimumOpacity), 1f, opacity));
    }
}

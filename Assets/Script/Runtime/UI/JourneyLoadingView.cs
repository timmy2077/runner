using UnityEngine;
using UnityEngine.UI;

// Animates authored Images only; positions and artwork remain editable in the prefab.
[DisallowMultipleComponent]
public sealed class JourneyLoadingView : MonoBehaviour
{
    public Image[] characters = new Image[6];
    [Min(.01f)] public float stepSeconds = .2f;
    [Min(.01f)] public float displaySeconds = 2f;
    public Color idleColor = Color.white;
    public Color activeColor = new Color(185f / 255, 133f / 255, 75f / 255, 1);
    public float Elapsed => Mathf.Max(0, Time.unscaledTime - started);
    public float Duration => Mathf.Max(.01f, displaySeconds);
    float started;

    void OnEnable() => RestartAnimation();
    void Update() => ApplyElapsed(Elapsed);
    void OnDisable() => ApplyElapsed(0);

    public void RestartAnimation()
    {
        started = Time.unscaledTime;
        ApplyElapsed(0);
    }

    public void ApplyElapsed(float seconds)
    {
        int tick = Mathf.FloorToInt(Mathf.Max(0, seconds) / Mathf.Max(.01f, stepSeconds));
        int active = tick == 0 || characters.Length == 0 ? -1 : (tick - 1) % characters.Length;
        for (int i = 0; i < characters.Length; i++)
            if (characters[i] != null) characters[i].color = i == active ? activeColor : idleColor;
    }
}

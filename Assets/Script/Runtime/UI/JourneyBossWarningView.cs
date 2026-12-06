using UnityEngine;

// The image, size, anchors and colors are authored in BossWarningPanel.prefab.
[DisallowMultipleComponent]
public sealed class JourneyBossWarningView : MonoBehaviour
{
    public Canvas canvas;
    public void Show(bool value) { gameObject.SetActive(value); if(canvas!=null)canvas.enabled=value; }
    void Update()
    {
        var session = LifeJourneySession.Instance;
        if (canvas != null) canvas.enabled = session != null && session.IsPlaying
            && session.Encounter != null && session.Encounter.State == JourneyEncounterState.Warning;
    }
}

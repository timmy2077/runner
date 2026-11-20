using UnityEngine;

// Ordinary waiting gate. Boss attacks have their own single-use warning/active lifecycle.
public class JourneyHazard : MonoBehaviour
{
    [Tooltip("-1 表示共用地形；0/1 表示只威胁对应跑道。")]
    public int laneIndex = -1;
    BoxCollider2D trigger;
    SpriteRenderer visual;
    float clock;
    bool approached;
    public void Initialize(JourneyObstacle kind, float ground, int seed, bool freshWarning = false)
    {
        trigger = GetComponent<BoxCollider2D>();
        visual = GetComponentInChildren<SpriteRenderer>();
        trigger.enabled = false;
        clock = 0;
        approached = false;
    }

    void Update()
    {
        var journey = LifeJourneySession.Instance;
        var player = PlayerController.Instance;
        if (journey == null || !journey.IsPlaying || player == null)
            return;
        float distance = transform.position.x - player.transform.position.x;
        float warningDistance = Mathf.Max(6, journey.Profile.sprintSpeed * 2.5f);
        if (!approached && distance < warningDistance && distance > -1)
            approached = true;
        if (approached)
            clock += Time.deltaTime;
        float phase = clock % 8;
        bool warning = approached && phase < 2;
        bool active = approached && phase >= 2 && phase < 4;
        trigger.enabled = active;
        if (visual != null)
            visual.color = new Color(1, 1, 1, active ? 1 : warning ? 0.35f + 0.2f * Mathf.Sin(clock * 8) : 0.12f);
        if (distance > -0.5f && distance < warningDistance)
        {
            string lane = laneIndex < 0 ? "前方" : laneIndex == 0 ? "近道" : "远道";
            journey.UI.SetHazardHint(active ? lane + "封闭 · 换道或停下等待间隙" : warning ? lane + "即将封闭 · 换道或等待" : "间隙出现了 · 可以前进", 0.3f);
        }
    }

    void OnDisable()
    {
        if (trigger != null)
            trigger.enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Touch(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        Touch(other);
    }

    void Touch(Collider2D other)
    {
        if (trigger == null || !trigger.enabled || !other.CompareTag("Player")) return;
        var player = other.GetComponent<PlayerController>();
        if (player != null && (laneIndex < 0 || player.LaneIndex == laneIndex)) player.HitHazard();
    }
}

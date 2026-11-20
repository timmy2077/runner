using System.Collections.Generic;
using UnityEngine;

public enum JourneyLaneAssignment { Alternating, Seeded, Near, Far }

// Ordinary prefab hazards use a shared physics plane and lane-specific art and trigger checks.
[DisallowMultipleComponent]
public class JourneyLaneHazard : MonoBehaviour
{
    [Range(0, 1)] public int laneIndex;
    public int LaneIndex => laneIndex;
    public bool IsSuppressed { get; private set; }
    Collider2D[] hitboxes;
    bool[] originalEnabled;
    readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> visuals = new List<SpriteRenderer>();
    readonly List<bool> originalVisualEnabled = new List<bool>();
    float spacing = 1.25f;
    bool built;

    public void Initialize()
    {
        if (built) return;
        built = true;
        var boxes = new List<Collider2D>();
        foreach (var box in GetComponentsInChildren<Collider2D>(true))
        {
            // Ground and holes are shared terrain, never converted into optional lane hazards.
            if (box.gameObject.layer == 9 || box.CompareTag("Hole")) continue;
            boxes.Add(box);
            box.isTrigger = true;
            if (box.gameObject != gameObject)
            {
                var relay = box.GetComponent<JourneyLaneHazardRelay>();
                if (relay == null) relay = box.gameObject.AddComponent<JourneyLaneHazardRelay>();
                relay.owner = this;
            }
        }
        hitboxes = boxes.ToArray();
        originalEnabled = new bool[hitboxes.Length];
        for (int i = 0; i < hitboxes.Length; i++) originalEnabled[i] = hitboxes[i].enabled;
        // Snapshot first: proxy children must not be included in the source iteration.
        foreach (var source in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (source.gameObject.layer == 9 || source.CompareTag("Hole")) continue;
            var art = new GameObject("Lane hazard art");
            art.layer = source.gameObject.layer;
            art.transform.SetParent(source.transform, false);
            var visual = art.AddComponent<SpriteRenderer>();
            visual.sprite = source.sprite;
            visual.color = source.color;
            visual.sharedMaterial = source.sharedMaterial;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            visual.flipX = source.flipX;
            visual.flipY = source.flipY;
            visual.drawMode = source.drawMode;
            visual.size = source.size;
            visual.maskInteraction = source.maskInteraction;
            sources.Add(source);
            visuals.Add(visual);
            originalVisualEnabled.Add(source.enabled);
            source.enabled = false;
        }
        // Converted dynamic obstacles no longer rely on solid contact to stay on the shared floor.
        foreach (var body in GetComponentsInChildren<Rigidbody2D>(true))
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0;
            body.velocity = Vector2.zero;
        }
    }

    public void Configure(int lane, float laneSpacing, bool suppressed)
    {
        Initialize();
        laneIndex = Mathf.Clamp(lane, 0, 1);
        spacing = Mathf.Max(0, laneSpacing);
        IsSuppressed = suppressed;
        for (int i = 0; i < hitboxes.Length; i++)
            if (hitboxes[i] != null) hitboxes[i].enabled = !suppressed && originalEnabled[i];
        RefreshVisuals();
    }

    void LateUpdate() { if (built) RefreshVisuals(); }
    void RefreshVisuals()
    {
        for (int i = 0; i < sources.Count; i++)
        {
            if (sources[i] == null || visuals[i] == null) continue;
            sources[i].enabled = false;
            visuals[i].enabled = !IsSuppressed && originalVisualEnabled[i];
            visuals[i].sprite = sources[i].sprite;
            visuals[i].color = sources[i].color;
            visuals[i].flipX = sources[i].flipX;
            visuals[i].flipY = sources[i].flipY;
            visuals[i].transform.localPosition = sources[i].transform.InverseTransformVector(Vector3.up * laneIndex * spacing);
        }
    }
    void OnTriggerEnter2D(Collider2D other) { Touch(other); }
    void OnTriggerStay2D(Collider2D other) { Touch(other); }
    public void Touch(Collider2D other)
    {
        var journey = LifeJourneySession.Instance;
        if (!isActiveAndEnabled || IsSuppressed || journey == null || !journey.IsPlaying) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player != PlayerController.Instance || player.LaneIndex != laneIndex) return;
        // Check real, unshifted physics geometry. Jump height and crouching therefore remain valid.
        foreach (var box in hitboxes)
            if (box != null && box.enabled && box.gameObject.activeInHierarchy && box.Distance(other).isOverlapped)
            { player.HitHazard(); return; }
    }
    public static int ResolveLane(JourneyLaneAssignment mode, int segment, int obstacleIndex, int seed)
    {
        if (mode == JourneyLaneAssignment.Near) return 0;
        if (mode == JourneyLaneAssignment.Far) return 1;
        if (mode == JourneyLaneAssignment.Alternating) return (segment + obstacleIndex) & 1;
        unchecked
        {
            uint hash = (uint)seed ^ (uint)(segment + 1) * 0x9e3779b9u ^ (uint)(obstacleIndex + 1) * 0x85ebca6bu;
            hash ^= hash >> 16; hash *= 0x7feb352du; hash ^= hash >> 15;
            return (int)(hash & 1u);
        }
    }
}

// Child colliders report to the one owning obstacle component, even without a Rigidbody on the root.
public class JourneyLaneHazardRelay : MonoBehaviour
{
    public JourneyLaneHazard owner;
    void OnTriggerEnter2D(Collider2D other) { if (owner != null) owner.Touch(other); }
    void OnTriggerStay2D(Collider2D other) { if (owner != null) owner.Touch(other); }
}

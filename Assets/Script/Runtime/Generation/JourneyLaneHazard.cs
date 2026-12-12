using System.Collections.Generic;
using UnityEngine;

public enum JourneyLaneAssignment { Alternating, Seeded, Near, Far }
public enum JourneyObstacleLane
{
    [InspectorName("自动分配")] Automatic,
    [InspectorName("近道")] Near,
    [InspectorName("远道")] Far,
    [InspectorName("两道")] Both
}

// Obstacles share a physics plane; lanes filter both lethal triggers and solid platforms.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/障碍跑道")]
public class JourneyLaneHazard : MonoBehaviour
{
    [Tooltip("手动选择优先于 Chunk Spawner 的分配；自动分配才跟随关卡规则。")]
    public JourneyObstacleLane laneSelection;
    [Tooltip("开启：接触时触发危险判定。关闭：同道保留实体阻挡和平台支撑，接触不会致死；异道忽略碰撞。")]
    public bool killOnTouch = true;
    [HideInInspector] public int laneIndex;
    public int LaneIndex => laneIndex;
    public bool IsSuppressed { get; private set; }
    Collider2D[] hitboxes;
    bool[] originalEnabled;
    readonly List<SpriteRenderer> sources = new List<SpriteRenderer>();
    readonly List<bool> originalVisualEnabled = new List<bool>();
    int automaticLane;
    bool built;
    static readonly HashSet<JourneyLaneHazard> activeObstacles = new HashSet<JourneyLaneHazard>();

    void OnEnable()
    {
        activeObstacles.Add(this);
        if (built) RefreshPhysics(PlayerController.Instance);
    }

    void OnDisable() { activeObstacles.Remove(this); }

    public bool AffectsLane(int lane)
    {
        int selected = ResolveSelection(laneSelection, automaticLane);
        return selected < 0 || selected == lane;
    }

    public bool CanSupport(int lane) => isActiveAndEnabled && !IsSuppressed && !killOnTouch && AffectsLane(lane);
    internal bool OwnsCollider(Collider2D box) => built && System.Array.IndexOf(hitboxes, box) >= 0;

    // Called before player physics and immediately on lane changes, so solid obstacles
    // cannot push the player from a different lane, including the first contact frame.
    public static void RefreshPlayerCollisions(PlayerController player)
    {
        foreach (var obstacle in activeObstacles)
            if (obstacle != null && obstacle.built) obstacle.RefreshPhysics(player);
    }

    void RefreshPhysics(PlayerController player)
    {
        var playerBox = player != null ? player.GetComponent<CapsuleCollider2D>() : null;
        foreach (var box in hitboxes)
        {
            if (box == null) continue;
            if (!killOnTouch && box.gameObject.layer != 8) box.gameObject.layer = 8;
            if (box.isTrigger != killOnTouch) box.isTrigger = killOnTouch;
            if (playerBox == null || !playerBox.enabled || !playerBox.gameObject.activeInHierarchy
                || !box.enabled || !box.gameObject.activeInHierarchy) continue;
            var strollerTrack = box.GetComponentInParent<JourneyStrollerTrack>();
            bool ignore = player.DebugObstacleNoclip || (!killOnTouch && (!AffectsLane(player.LaneIndex)
                || (strollerTrack != null && strollerTrack.IgnoresCollisionWith(player))));
            if (Physics2D.GetIgnoreCollision(box, playerBox) != ignore) Physics2D.IgnoreCollision(box, playerBox, ignore);
        }
    }

    public void Initialize()
    {
        if (built) return;
        built = true;
        var boxes = new List<Collider2D>();
        foreach (var box in GetComponentsInChildren<Collider2D>(true))
        {
            if (box.GetComponentInParent<JourneyLaneHazard>(true) != this) continue;
            // Explicit ownership can convert this object's old Ground/Hole collider.
            // Shared terrain children are still excluded.
            if ((box.gameObject.layer == 9 || box.CompareTag("Hole"))
                && (box.gameObject != gameObject || laneSelection == JourneyObstacleLane.Automatic)) continue;
            if (box.gameObject.layer == 9) box.gameObject.layer = 8;
            boxes.Add(box);
            box.isTrigger = killOnTouch;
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
        // Keep authored artwork in place. Lane selection changes collision filtering only.
        foreach (var source in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (source.GetComponentInParent<JourneyLaneHazard>(true) != this) continue;
            if ((source.gameObject.layer == 9 || source.CompareTag("Hole"))
                && (source.gameObject != gameObject || laneSelection == JourneyObstacleLane.Automatic)) continue;
            sources.Add(source);
            originalVisualEnabled.Add(source.enabled);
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
        automaticLane = Mathf.Clamp(lane, 0, 1);
        laneIndex = ResolveSelection(laneSelection, automaticLane);
        IsSuppressed = suppressed;
        for (int i = 0; i < hitboxes.Length; i++)
            if (hitboxes[i] != null) hitboxes[i].enabled = !suppressed && originalEnabled[i];
        RefreshPhysics(PlayerController.Instance);
        RefreshVisuals();
    }

    void LateUpdate()
    {
        if (!built) return;
        laneIndex = ResolveSelection(laneSelection, automaticLane);
        RefreshPhysics(PlayerController.Instance);
        RefreshVisuals();
    }
    void RefreshVisuals()
    {
        for (int i = 0; i < sources.Count; i++)
            if (sources[i] != null) sources[i].enabled = !IsSuppressed && originalVisualEnabled[i];
    }
    void OnTriggerEnter2D(Collider2D other) { Touch(other); }
    void OnTriggerStay2D(Collider2D other) { Touch(other); }
    public void Touch(Collider2D other)
    {
        var journey = LifeJourneySession.Instance;
        if (!killOnTouch || !isActiveAndEnabled || IsSuppressed || journey == null || !journey.IsPlaying) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player != PlayerController.Instance) return;
        laneIndex = ResolveSelection(laneSelection, automaticLane);
        if (laneIndex >= 0 && player.LaneIndex != laneIndex) return;
        // Check real, unshifted physics geometry. Jump height and crouching therefore remain valid.
        foreach (var box in hitboxes)
            if (box != null && box.enabled && box.gameObject.activeInHierarchy && box.Distance(other).isOverlapped)
            { player.HitHazard(); return; }
    }
    public static int ResolveSelection(JourneyObstacleLane selection, int automaticLane)
    {
        if (selection == JourneyObstacleLane.Near) return 0;
        if (selection == JourneyObstacleLane.Far) return 1;
        if (selection == JourneyObstacleLane.Both) return -1;
        return Mathf.Clamp(automaticLane, 0, 1);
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

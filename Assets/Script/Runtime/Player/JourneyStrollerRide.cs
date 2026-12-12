using UnityEngine;

// Two authored static sprites supply the vehicle presentation; the player still owns physics and lanes.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/幼年婴儿车驾驶")]
public sealed class JourneyStrollerRide : MonoBehaviour
{
    [Tooltip("目标车速 = 当前时期移动速度 × 此倍率。")]
    [Min(1)] public float speedMultiplier = 3.2f;
    [Tooltip("每秒增加的车速；上车后逐渐加速。")]
    [Min(.1f)] public float acceleration = 2.5f;
    [Tooltip("驾驶时替换玩家碰撞体尺寸，脚底基准不变。")]
    public Vector2 colliderSize = new Vector2(1.3f, 1.1f);
    [Tooltip("驶离有效平台后先下落，再按原有受击规则结算。")]
    [Min(.1f)] public float crashDelay = .65f;
    public SpriteRenderer artwork;
    public float CurrentSpeed { get; private set; }
    public float MovementSpeed => HoldsPositionForLaneChange ? 0 : CurrentSpeed;
    public bool HoldsPositionForLaneChange => !HasCrashed && Rider != null && Track != null && Rider.IsChangingLane
        && Track.LocalX(Rider.transform.position) >= Track.turnStartX && Track.LocalX(Rider.transform.position) <= Track.turnEndX;
    public bool HasCrashed { get; private set; }
    public PlayerController Rider { get; private set; }
    public JourneyStrollerTrack Track { get; private set; }
    float crashElapsed;
    float visualElevation;
    bool impactApplied;

    public bool Begin(PlayerController player, JourneyStrollerTrack track)
    {
        if (player == null || track == null) return false;
        Track = track;
        if (!player.BeginStrollerRide(this)) { Track = null; return false; }
        Rider = player;
        CurrentSpeed = player.Profile.moveSpeed;
        transform.SetParent(player.LaneVisualRoot, false);
        transform.localPosition = new Vector3(0, player.FootLocalY, 0);
        return true;
    }

    void Update()
    {
        var session = LifeJourneySession.Instance;
        if (Rider == null || Track == null) { FinishRide(); return; }
        if (session == null || !session.IsPlaying || impactApplied) return;
        if (session.IsStageExiting || Rider.Profile.stage != LifeStage.Infancy) { FinishRide(); return; }
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, Rider.Profile.moveSpeed * speedMultiplier, acceleration * Time.deltaTime);
        if (HasCrashed)
        {
            crashElapsed += Time.deltaTime;
            if (crashElapsed < crashDelay) return;
            impactApplied = true;
            Rider.HitHazard();
            // Existing protection/debug rules may save a collision; return control to the baby then.
            if (Rider.CurrentHealth > 0) FinishRide();
            return;
        }
        float x = Track.LocalX(Rider.transform.position);
        if (x > Track.exitX || x < Track.entryX - 5) { FinishRide(); return; }
        if (x >= Track.entryX + .2f && x <= Track.exitX && !Track.SupportsLane(x, Rider.LaneIndex))
            HasCrashed = true;
    }

    public void FinishRide()
    {
        if (Rider != null) Rider.EndStrollerRide(this);
        Rider = null;
        Destroy(gameObject);
    }

    void LateUpdate()
    {
        if (Rider == null || Track == null) return;
        // In the oblique overhead view, physical height must not move the vehicle
        // onto another lane's screen baseline. Keep the last offset during a fall.
        if (!HasCrashed)
        {
            var course = LifeJourneySession.Instance != null ? LifeJourneySession.Instance.Course : null;
            float floor = course != null ? course.GroundTop : Track.transform.position.y;
            visualElevation = Rider.transform.position.y + Rider.FootLocalY - floor;
        }
        transform.localPosition = new Vector3(0, Rider.FootLocalY - visualElevation, 0);
    }

    void OnDestroy()
    {
        if (Rider != null) Rider.EndStrollerRide(this);
    }
}

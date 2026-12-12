using UnityEngine;

[DisallowMultipleComponent, AddComponentMenu("浮生六阶/空婴儿车上车点")]
public sealed class JourneyStrollerPickup : MonoBehaviour
{
    [Tooltip("仅一张载人静态图的车辆预制体。")]
    public JourneyStrollerRide ridePrefab;
    public JourneyStrollerTrack track;
    public SpriteRenderer emptyArtwork;
    [Tooltip("上车时让载人车图片沿用此空车实例的实际显示宽高；修改空车大小后无需另调载人车。仅调整图片，不改变玩家物理尺寸。")]
    public bool matchEmptyArtworkSize = true;
    [Tooltip("只允许同道、着地且没有正在换道的婴儿上车。0近道，1远道。")]
    [Range(0, 1)] public int lane;
    [Min(.1f)] public float boardingDistance = 1.1f;
    [Tooltip("地面上车时，脚底与关卡地面的最大高差；不以可移动的平台根节点高度为基准。")]
    [Min(.1f)] public float boardingHeightTolerance = .65f;
    public bool Consumed { get; private set; }

    void OnEnable()
    {
        Consumed = false;
        if (emptyArtwork != null) emptyArtwork.enabled = true;
    }

    void Update()
    {
        var session = LifeJourneySession.Instance;
        if (session == null || !session.IsPlaying || session.IsStageExiting || session.StageIndex != 0) return;
        TryBoard(PlayerController.Instance);
    }

    public bool TryBoard(PlayerController player)
    {
        if (Consumed || player == null || !player.isActiveAndEnabled || player.Profile == null
            || player.Profile.stage != LifeStage.Infancy || player.MountedStroller != null || player.IsFallingFromStrollerTrack || player.LaneIndex != lane
            || player.IsChangingLane || !player.IsGrounded || ridePrefab == null || track == null) return false;
        float foot = player.transform.TransformPoint(new Vector3(0, player.FootLocalY, 0)).y;
        if (Mathf.Abs(player.transform.position.x - transform.position.x) > boardingDistance) return false;
        // Crawling infants intentionally ignore the platform, so they board from
        // the shared ground. Mounted physics is aligned to the vehicle's deck.
        float pickupX = track.LocalX(transform.position);
        bool boardsFromGround = track.IgnoresCollisionWith(player);
        if (!boardsFromGround && pickupX >= track.entryX && pickupX <= track.exitX && player.GroundedStrollerTrack != track) return false;
        var session = LifeJourneySession.Instance;
        float boardingFloor = boardsFromGround && session != null && session.Course != null
            ? session.Course.GroundTop : track.transform.position.y;
        if (Mathf.Abs(foot - boardingFloor) > boardingHeightTolerance
            && player.GroundedStrollerTrack != track) return false;
        var ride = Instantiate(ridePrefab, player.LaneVisualRoot, false);
        if (!ride.Begin(player, track)) { Destroy(ride.gameObject); return false; }
        if (matchEmptyArtworkSize && emptyArtwork != null && ride.artwork != null)
        {
            Vector3 target = emptyArtwork.bounds.size;
            Vector3 current = ride.artwork.bounds.size;
            Vector3 scale = ride.artwork.transform.localScale;
            if (current.x > .001f && current.y > .001f)
                ride.artwork.transform.localScale = new Vector3(scale.x * target.x / current.x,
                    scale.y * target.y / current.y, scale.z);
        }
        Consumed = true;
        if (emptyArtwork != null) emptyArtwork.enabled = false;
        JourneyAudio.Play("Choice_Confirm");
        return true;
    }
}

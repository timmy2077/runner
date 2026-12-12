using UnityEngine;

// Authored world-space UI: the complete warning fades in before the attack.
[DisallowMultipleComponent]
public sealed class EnemySkillTelegraphView : MonoBehaviour
{
    [SerializeField] RectTransform footprint;
    [SerializeField] CanvasGroup visibility;
    [Min(.05f), SerializeField, Tooltip("贴地预警厚度，世界单位。圆形预警在横版地图中显示为椭圆。")]
    float groundDepth = 1.15f;
    [SerializeField, Tooltip("自动按当前两道脚底基准的间距匹配单条跑道路面厚度。关闭后使用 Ground Depth。")]
    bool fitLaneDepth = true;
    [Range(.1f, 1), SerializeField, Tooltip("跑道间距中的路面占比，排除中间草缝。当前0.85。")]
    float laneDepthRatio = .85f;

    [SerializeField, Tooltip("近道预警的位置微调，世界单位；X向右，Y向上。只改显示，不移动伤害判定。")]
    Vector2 nearLaneOffset = new Vector2(0, .08f);
    [SerializeField, Tooltip("远道预警的位置微调，世界单位；X向右，Y向上。只改显示，不移动伤害判定。")]
    Vector2 farLaneOffset = new Vector2(0, .08f);
    [Min(.1f), SerializeField, Tooltip("自动计算范围的宽度倍率，1=实际范围。只改显示，不改变碰撞体；调小可能漏报危险。")]
    float widthScale = 1;
    [Min(0), SerializeField, Tooltip("在自动范围基础上增加的总宽度，世界单位，两端各增加一半。")]
    float extraWidth;

    public Vector2 GroundOffset(int lane) => lane == 0 ? nearLaneOffset : farLaneOffset;
    public bool IsCommitted { get; private set; }
    Canvas sortingCanvas;
    int authoredSortingOrder;

    void Awake()
    {
        sortingCanvas = GetComponent<Canvas>();
        if (sortingCanvas != null) authoredSortingOrder = sortingCanvas.sortingOrder;
    }

    // Only depth changes; the authored footprint, color and fade stay intact.
    public void RefreshLaneSorting(int lane)
    {
        if (sortingCanvas != null)
            sortingCanvas.sortingOrder = JourneyDemonAttack.LaneSortingOrder(lane, authoredSortingOrder, -2);
    }

    public void ConfigureFootprint(float worldWidth)
    {
        if (footprint == null) return;
        var player = PlayerController.Instance;
        float depth = fitLaneDepth && player != null ? Mathf.Abs(player.LaneSpacing) * laneDepthRatio : groundDepth;
        // Adapt the rectangle, not the artwork scale: arrows and sliced borders
        // retain their proportions at every corridor length and screen aspect.
        const float uiScale = .01f;
        transform.localScale = Vector3.one * uiScale;
        footprint.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(.1f, worldWidth * widthScale + extraWidth) / uiScale);
        footprint.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(.05f, depth) / uiScale);
    }

    public void SetWarning(float opacity, bool committed)
    {
        IsCommitted = committed;
        if (visibility != null) visibility.alpha = committed ? 1 : Mathf.Clamp01(opacity);
    }

    void OnDisable() { SetWarning(0, false); }
}

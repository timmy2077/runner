using UnityEngine;

// The opening stays behind the actor; the rim and fabric hide the actor inside.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/通道前后遮挡")]
public sealed class JourneyPassageLayers : MonoBehaviour
{
    public JourneyLaneHazard laneHazard;
    public SpriteRenderer foreground;
    [Tooltip("同道时位于角色前方；在 SpriteRenderer 的 Sorting Layer 内排序。")]
    public int occupiedSortingOrder = 5;
    [Tooltip("异道时退回背景，避免遮挡另一条跑道的角色。")]
    public int otherLaneSortingOrder = -14;

    void OnEnable() { RefreshSorting(); }
    void LateUpdate() { RefreshSorting(); }

    public void RefreshSorting()
    {
        if (foreground == null) return;
        var player = PlayerController.Instance;
        bool sameLane = player == null || laneHazard == null || laneHazard.AffectsLane(player.LaneIndex);
        foreground.sortingOrder = sameLane ? occupiedSortingOrder : otherLaneSortingOrder;
    }
}

using UnityEngine;

// Geometry is authored in the prefab. These bounds define where each lane has a deck.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/婴儿车高台路线")]
public sealed class JourneyStrollerTrack : MonoBehaviour
{
    [Header("路线边界（相对本节点，须与子节点碰撞体一致）")]
    public float entryX;
    [Tooltip("从这里开始允许切到远道；此前必须留在近道。")]
    public float turnStartX = 17.2f;
    [Tooltip("经过这里后必须已切到远道。")]
    public float turnEndX = 18.8f;
    [Tooltip("下坡终点；继续行驶后恢复婴儿爬行。")]
    public float exitX = 35.2f;
    [Min(.1f)] public float deckHeight = 1.5f;
    public float LocalX(Vector3 worldPosition) => transform.InverseTransformPoint(worldPosition).x;
    public bool SupportsLane(float x, int lane) => x < turnStartX ? lane == 0 : x <= turnEndX || lane == 1;

    // Only the mounted vehicle uses this platform's physical support. An infant
    // crawling underneath must neither collide with it nor treat it as ground.
    public bool IgnoresCollisionWith(PlayerController player) => player != null && player.Profile != null
        && player.Profile.stage == LifeStage.Infancy && player.MountedStroller == null;

    void Awake()
    {
        foreach (var hazard in GetComponentsInChildren<JourneyLaneHazard>()) hazard.Initialize();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.9f, .65f, .25f);
        Vector3 left = transform.TransformPoint(new Vector3(turnStartX, deckHeight, 0));
        Vector3 right = transform.TransformPoint(new Vector3(turnEndX, deckHeight, 0));
        Gizmos.DrawLine(left, right);
        Gizmos.DrawLine(left, left + Vector3.up * 2);
        Gizmos.DrawLine(right, right + Vector3.up * 2);
    }
}

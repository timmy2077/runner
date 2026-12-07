using UnityEngine;

// 压暗角色另一条跑道：远道时显示 Line1（近道阴影），近道时显示 Line2（远道阴影）。
public class ChunkLaneLines : MonoBehaviour
{
    [Tooltip("远道时显示的近道阴影（Line1）；保留原换道对应关系。")]
    public GameObject line1;
    [Tooltip("近道时显示的远道阴影（Line2）；保留原换道对应关系。")]
    public GameObject line2;

    [Tooltip("其他地图块中，与 Line1 同步显示的阴影。仅控制显隐，不修改外观或位置。")]
    public GameObject[] additionalLine1 = new GameObject[0];
    [Tooltip("其他地图块中，与 Line2 同步显示的阴影。仅控制显隐，不修改外观或位置。")]
    public GameObject[] additionalLine2 = new GameObject[0];

    int appliedLane = -1;

    void OnEnable()
    {
        // 片段对象池再次启用时，按玩家当前跑道重新同步全部地图块。
        appliedLane = -1;
    }

    void Awake()
    {
        // 引用丢失时按子物体名称找回，方便在 Inspector 里重新指定。
        if (line1 == null || line2 == null)
        {
            foreach (var child in GetComponentsInChildren<Transform>(true))
            {
                if (line1 == null && child.name == "Line1") line1 = child.gameObject;
                else if (line2 == null && child.name == "Line2") line2 = child.gameObject;
            }
        }
    }

    void LateUpdate()
    {
        var player = PlayerController.Instance;
        if (player == null || line1 == null || line2 == null) return;

        int lane = player.LaneIndex;
        if (lane == appliedLane) return;
        appliedLane = lane;

        bool far = lane == 1;
        line1.SetActive(far);
        line2.SetActive(!far);
        SetAdditionalActive(additionalLine1, far);
        SetAdditionalActive(additionalLine2, !far);
    }

    static void SetAdditionalActive(GameObject[] copies, bool active)
    {
        if (copies == null) return;
        foreach (var copy in copies)
            if (copy != null) copy.SetActive(active);
    }
}

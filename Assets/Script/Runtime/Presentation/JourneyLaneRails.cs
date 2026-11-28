using UnityEngine;

// Scene-owned horizontal rays. Their world Y positions are the two visual foot baselines.
[ExecuteAlways, DisallowMultipleComponent]
public class JourneyLaneRails : MonoBehaviour
{
    public static JourneyLaneRails Instance { get; private set; }
    [Tooltip("拖动此对象的 Y 位置，调整近道脚底高度。")]
    public Transform nearRay;
    [Tooltip("拖动此对象的 Y 位置，调整远道脚底高度。")]
    public Transform farRay;
    [Min(1)] public float rayLength = 36;
    public bool showInGame = true;

    public bool IsConfigured => nearRay != null && farRay != null;
    public float Height(int lane) => (lane == 0 ? nearRay : farRay).position.y;
    public Ray RayForLane(int lane)
    {
        var origin = lane == 0 ? nearRay : farRay;
        return new Ray(origin.position, Vector3.right);
    }

    void OnEnable() { Instance = this; }
    void OnDisable() { if (Instance == this) Instance = null; }

    void OnDrawGizmos()
    {
        DrawRay(nearRay, new Color(1f, 0.75f, 0.2f));
        DrawRay(farRay, new Color(0.2f, 0.85f, 1f));
    }

    void DrawRay(Transform origin, Color color)
    {
        if (origin == null) return;
        Gizmos.color = color;
        Gizmos.DrawRay(origin.position, Vector3.right * rayLength);
        float size = 0.1f;
        Gizmos.DrawSphere(origin.position, size);
        var tip = origin.position + Vector3.right * rayLength;
        Gizmos.DrawLine(tip, tip + new Vector3(-0.5f, 0.2f, 0));
        Gizmos.DrawLine(tip, tip + new Vector3(-0.5f, -0.2f, 0));
    }
}

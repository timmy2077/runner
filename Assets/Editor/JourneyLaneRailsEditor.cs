using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyLaneRails))]
public class JourneyLaneRailsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("展开 Hierarchy 的“跑道射线”，选择“近道射线”或“远道射线”，拖动绿色 Y 轴。角色脚底、障碍外观和预告同步跟随。跳跃和地形起伏继续叠加在射线基线上。", MessageType.Info);
        DrawDefaultInspector();
        var rails = (JourneyLaneRails)target;
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("选择近道射线") && rails.nearRay != null) Selection.activeTransform = rails.nearRay;
            if (GUILayout.Button("选择远道射线") && rails.farRay != null) Selection.activeTransform = rails.farRay;
        }
        EditorGUILayout.HelpBox("停止 Play 后调整并保存场景可永久保留；Play 中拖动可实时预览，退出后会恢复。Scene 视图请开启 Gizmos。", MessageType.None);
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawLabels(JourneyLaneRails rails, GizmoType type)
    {
        if (rails.nearRay != null) Handles.Label(rails.nearRay.position + Vector3.up * 0.12f, "近道射线 · 拖动 Y");
        if (rails.farRay != null) Handles.Label(rails.farRay.position + Vector3.up * 0.12f, "远道射线 · 拖动 Y");
    }

    void OnSceneGUI()
    {
        var rails = (JourneyLaneRails)target;
        Move(rails.nearRay, new Color(1, 0.75f, 0.2f));
        Move(rails.farRay, new Color(0.2f, 0.85f, 1));
    }

    static void Move(Transform origin, Color color)
    {
        if (origin == null) return;
        Handles.color = color;
        EditorGUI.BeginChangeCheck();
        var position = Handles.Slider(origin.position, Vector3.up, HandleUtility.GetHandleSize(origin.position) * 0.7f, Handles.ArrowHandleCap, 0.05f);
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(origin, "调整跑道射线高度");
        origin.position = position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(origin);
        EditorUtility.SetDirty(origin);
    }

    [MenuItem("浮生六阶/选择跑道射线")]
    public static void SelectRays()
    {
        var rails = Object.FindObjectOfType<JourneyLaneRails>();
        if (rails != null) { Selection.activeGameObject = rails.gameObject; SceneView.FrameLastActiveSceneView(); }
        else Debug.LogWarning("请先打开 Start 或 Start 2～Start 6 时期场景。");
    }
}

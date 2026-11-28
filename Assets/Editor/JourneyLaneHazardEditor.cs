using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyLaneHazard)), CanEditMultipleObjects]
public class JourneyLaneHazardEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("laneSelection"), new GUIContent("所属跑道"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("killOnTouch"), new GUIContent("碰到即死亡", "开启时接触触发危险判定；关闭时同道保留实体阻挡和站立支撑，异道忽略碰撞。"));
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("近道 / 远道：只影响该道。两道：两边都生效。所属跑道只控制判定，图片保持预制体中的位置，不跟随射线偏移，也不复制第二份。自动分配使用 Chunk Spawner 的规则；手动选择在片段复用后仍生效。", MessageType.Info);
        EditorGUILayout.HelpBox("碰到即死亡：开 = 致命触发器（仍受测试免伤和守护保护）；关 = 不致死的实体台阶 / 平台，可站立和跳起，异道不阻挡。这个开关不影响掉出场景或其他危险物造成的死亡。", MessageType.Info);
        EditorGUILayout.HelpBox("组件只挂具体障碍或平台，不挂整个 Chunk 或基础地面。已有 Ground 层本体会在运行时转换；Ground / Hole 子物体仍作为共用地形排除。", MessageType.None);
        if (Application.isPlaying && targets.Length == 1)
        {
            var hazard = (JourneyLaneHazard)target;
            EditorGUILayout.LabelField("当前生效跑道", hazard.LaneIndex < 0 ? "两道" : hazard.LaneIndex == 0 ? "近道" : "远道");
            Repaint();
        }
        EditorGUILayout.HelpBox("停止 Play 后修改并保存预制体。新物件可通过添加组件 → 浮生六阶 → 障碍跑道接入，再选择近道、远道或两道。", MessageType.None);
    }
}

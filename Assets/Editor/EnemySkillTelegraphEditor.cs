using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemySkillTelegraphView))]
public sealed class EnemySkillTelegraphEditor : Editor
{
    float previewOpacity;
    bool committed;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("位置请调 Near/Far Lane Offset（世界单位），铺满跑道开启 Fit Lane Depth，Lane Depth Ratio 调路面占比；关闭后厚度调 Ground Depth，长度调 Width Scale/Extra Width；直接拖根节点的位置和缩放会被自动定位覆盖。颜色与图案编辑子节点 Image。水弹蓄力显现后，等攻击动画到发射点才射出。", MessageType.Info);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            EditorGUI.BeginChangeCheck();
            previewOpacity = EditorGUILayout.Slider("预警显现程度", previewOpacity, 0, 1);
            committed = EditorGUILayout.Toggle("技能已生效", committed);
            if (EditorGUI.EndChangeCheck())
            {
                var view = (EnemySkillTelegraphView)target;
                view.SetWarning(previewOpacity, committed);
                SceneView.RepaintAll();
            }
        }
    }
}

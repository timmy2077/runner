using UnityEditor;
using UnityEditor.UI;

[CustomEditor(typeof(EnemySkillArrowStrip))]
public sealed class EnemySkillArrowStripEditor : ImageEditor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();
        serializedObject.Update();
        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("arrowSpacing"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("arrowHeight"));
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("箭头等比重复绘制，不会随跑道长度拉伸。Spacing/Height使用世界单位；颜色、图片、材质仍由这个Image编辑。", MessageType.Info);
    }
}

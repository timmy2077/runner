using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BossActor))]
public sealed class BossActorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var actor = (BossActor)target;
        if (actor.Definition != null && !actor.Definition.Validate(out string error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
        EditorGUILayout.HelpBox("所有 Boss 共用此预制体。更换 Definition 配置各形态血量与动画；关卡中请在 JourneyDemonSettings 的 Boss 字段指定配置。", MessageType.Info);
        if (!Application.isPlaying) return;
        EditorGUILayout.LabelField("当前形态", (actor.FormIndex + 1) + " / " + actor.FormCount);
        EditorGUILayout.LabelField("血量", actor.Health + " / " + actor.MaxHealth);
        EditorGUILayout.LabelField("状态", actor.IsDefeated ? "已击败" : actor.IsTransforming ? "变身中" : "正常");
        if (GUILayout.Button("测试受伤 10 点"))
        {
            var journey = actor.GetComponent<JourneyBossController>();
            if (journey != null && journey.Definition != null) journey.TakeHit(10); else actor.TakeDamage(10);
        }
        if (GUILayout.Button("播放攻击动画（仅外观）")) actor.PlayAttack();
    }
}

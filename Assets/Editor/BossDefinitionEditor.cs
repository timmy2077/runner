using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Only translates Inspector labels; serialized field names and asset values stay intact.
[CustomEditor(typeof(BossDefinition)), CanEditMultipleObjects]
public sealed class BossDefinitionEditor : Editor
{
    static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        { "trainTransformationSpeed", "列车变形速度倍率" },
        { "roundTrips", "完整来回次数" },
        { "passes", "移动段数" },
        { "movementSpeed", "移动速度（世界单位/秒）" },
        { "travelSeconds", "旧单段用时（速度为0时使用）" },
        { "tornado", "龙卷技能" },
        { "role", "龙卷技能类型" },
        { "summonSprite", "小龙卷图片" },
        { "secondarySummonSprite", "中龙卷图片" },
        { "secondarySummonAnimation", "中龙卷循环动画" },
        { "visualScale", "小龙卷外观倍率" },
        { "secondaryVisualScale", "中龙卷外观倍率" },
        { "groundOffsetY", "龙卷与预警上下偏移" },
        { "secondaryWidth", "中龙卷伤害宽度" },
        { "secondaryHeight", "中龙卷显示高度" },
        { "sweepDelay", "护盾后双龙卷延迟（秒）" },
        { "areaSkillSprite", "范围技能图片" },
        { "paperRainLaneInterval", "试卷阵法两道间隔（秒）" },
        { "areaSkillAnimation", "范围技能循环动画" },
        { "m_Script", "脚本" },
        { "title", "名称" },
        { "defeatFlyoutSeconds", "死亡击飞时间（秒）" },
        { "defeatFlyoutRise", "死亡击飞抬升量" },
        { "forms", "形态列表" },
        { "maxHealth", "最大血量" },
        { "sprite", "主体图片" },
        { "hudPortrait", "血条头像" },
        { "hudPortraitOffset", "血条头像位置偏移" },
        { "hudPortraitScale", "血条头像大小倍率" },
        { "visualHeight", "战斗显示高度" },
        { "positionOffset", "战斗位置偏移" },
        { "flipX", "左右镜像" },
        { "transformationSeconds", "形态切换时间（秒）" },
        { "warningSeconds", "技能预警时间（秒）" },
        { "attackSeconds", "攻击动作时间（秒）" },
        { "recoverySeconds", "攻击后休息时间（秒）" },
        { "projectileReleaseNormalized", "子弹发射动作进度" },
        { "laneDash", "跑道突袭／列车移动" },
        { "paperSpray", "试卷喷射" },
        { "paperRain", "启用召唤试卷阵法" },
        { "paperRainSeconds", "试卷阵法持续时间（秒）" },
        { "rainPaperScale", "召唤试卷大小倍率" },
        { "summonAnimation", "召唤吼叫动画" },
        { "sprayAnimationScale", "喷射动作大小校准" },
        { "summonAnimationScale", "召唤动作大小校准" },
        { "trainCharge", "启用列车突袭" },
        { "trainWarningSeconds", "列车预警时间（秒）" },
        { "signSummon", "路牌召唤" },
        { "animations", "动画片段" },
        { "warningMultiplier", "突袭预警时间倍率" },
        { "rushSeconds", "向左突袭时间（秒）" },
        { "hiddenSeconds", "屏外停留时间（秒）" },
        { "returnSeconds", "回程时间（秒）" },
        { "edgePadding", "屏外额外距离" },
        { "groundClearance", "离跑道高度" },
        { "hitboxWidth", "伤害范围宽度" },
        { "hitboxHeight", "伤害范围高度" },
        { "windupEndNormalized", "前摇结束动作进度" },
        { "rushEndNormalized", "突袭结束动作进度" },
        { "returnStartNormalized", "回程起始动作进度" },
        { "enabled", "启用" },
        { "projectilePrefab", "喷射试卷预制体" },
        { "count", "喷射试卷总张数" },
        { "turnTwice", "分三段并转向两次" },
        { "turnWarningSeconds", "转道预警时间（秒）" },
        { "intervalSeconds", "单张喷射间隔（秒）" },
        { "burstPauseSeconds", "三段喷射间停顿（秒）" },
        { "speed", "试卷飞行速度" },
        { "mouthAnchor", "喷口相对位置" },
        { "mouthOffset", "喷口位置偏移" },
        { "laneHeight", "试卷离地高度" },
        { "nearLaneArtworkOffsetY", "近道图片高度偏移" },
        { "settleDistance", "落入跑道过渡距离" },
        { "laneIntervalSeconds", "两道召唤间隔（秒）" },
        { "riseSeconds", "从地面长出时间（秒）" },
        { "activeSeconds", "路牌持续时间（秒）" },
        { "width", "路牌宽度" },
        { "height", "路牌高度" },
        { "targetOffsetX", "召唤点左右偏移" },
        { "idle", "待机" },
        { "appear", "入场" },
        { "telegraph", "预警动作" },
        { "attack", "攻击" },
        { "recover", "攻击后恢复" },
        { "hurt", "受伤" },
        { "transform", "形态切换" },
        { "death", "死亡" },
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            string label;
            if (property.propertyType == SerializedPropertyType.ArraySize) label = "形态数量";
            else if (property.name.StartsWith("data["))
            {
                var title = property.FindPropertyRelative("title");
                label = title != null && !string.IsNullOrEmpty(title.stringValue)
                    ? title.stringValue : "形态";
            }
            else if (!Labels.TryGetValue(property.name, out label)) label = property.displayName;
            if (property.name == "sprite" && property.propertyPath.Contains("signSummon")) label = "召唤路牌图片";
            if (property.name == "count" && property.propertyPath.Contains("signSummon")) label = "每轮路牌总数";
            if (property.propertyPath.Contains("tornado"))
            {
                if (property.name == "summonAnimation") label = "小龙卷循环动画";
                if (property.name == "width") label = "小龙卷伤害宽度";
                if (property.name == "height") label = "小龙卷显示与伤害高度";
                if (property.name == "activeSeconds") label = "护盾持续时间（秒）";
            }
            using (new EditorGUI.IndentLevelScope(property.depth))
            using (new EditorGUI.DisabledScope(property.name == "m_Script"))
            {
                EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), false);
            }
            // Let Unity draw native ranges, object pickers, vector fields and array sizes.
            // Traverse only expanded serialized groups so nested skill labels are translated too.
            enterChildren = property.isExpanded && property.hasVisibleChildren
                && property.propertyType == SerializedPropertyType.Generic;
        }
        serializedObject.ApplyModifiedProperties();
    }
}

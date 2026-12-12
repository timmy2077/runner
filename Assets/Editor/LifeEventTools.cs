using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LifeEventTools
{
    public const string SettingsPath = "Assets/Resources/LifeEventSettings.asset";
    public const string PrefabPath = "Assets/Prefabs/Events/LifeEventTrigger.prefab";

    [MenuItem("Life Journey/人生事件/打开事件配置")]
    [MenuItem("浮生六阶/抉择/配置出现时机")]
    public static void OpenSettings()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<LifeEventSettings>(SettingsPath);
        if (Selection.activeObject == null) Debug.LogError("缺少 " + SettingsPath);
    }

    [MenuItem("GameObject/Life Journey/人生事件点", false, 10)]
    public static void CreatePoint(MenuCommand command)
    {
        var root = new GameObject("Life Event Point");
        Undo.RegisterCreatedObjectUndo(root, "创建人生事件点");
        GameObjectUtility.SetParentAndAlign(root, command.context as GameObject);
        var point = root.AddComponent<LifeEventTrigger>();
        var campaign = LifeJourneySettings.Load();
        int stage = campaign != null ? campaign.FindStage(root.scene.name) : 0;
        point.eventId = new[] { "I01", "C01", "T01", "Y01", "M01", "O01" }[Mathf.Clamp(stage, 0, 5)];
        if (SceneView.lastActiveSceneView != null && command.context == null)
        {
            var position = SceneView.lastActiveSceneView.pivot;
            position.z = 0;
            root.transform.position = position;
        }
        Selection.activeGameObject = root;
    }

    [MenuItem("Life Journey/人生事件/验证事件库和当前场景")]
    public static void ValidateCurrent()
    {
        var settings = LifeEventSettings.Load();
        var errors = settings != null ? settings.ValidateContent() : new List<string> { "缺少事件库。" };
        var campaign = LifeJourneySettings.Load();
        int stage = campaign != null ? campaign.FindStage(SceneManager.GetActiveScene().name) : -1;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int count = 0;
        foreach (var point in UnityEngine.Object.FindObjectsOfType<LifeEventTrigger>(true))
        {
            if (point.gameObject.scene != SceneManager.GetActiveScene()) continue;
            count++;
            var item = settings != null ? settings.Find(point.eventId) : null;
            if (item == null) errors.Add(point.name + "：找不到唯一事件 ID " + point.eventId);
            else if (stage >= 0 && (int)item.stage != stage) errors.Add(point.name + "：事件所属阶段与当前场景不匹配。");
            if (!seen.Add(point.eventId)) Debug.LogWarning("同场景存在相同事件 ID，只会完成一次：" + point.eventId, point);
            if (!point.Area.isTrigger || !point.Area.enabled) errors.Add(point.name + "：BoxCollider2D 需要启用并勾选 Is Trigger。");
            if (point.transform.lossyScale.x <= 0 || point.transform.lossyScale.y <= 0) errors.Add(point.name + "：请使用正数缩放。");
        }
        foreach (var error in errors) Debug.LogError("人生事件校验：" + error);
        if (errors.Count == 0) Debug.Log("人生事件校验通过：事件 " + settings.events.Length + " 个，当前场景触发器 " + count + " 个（自动进度模式不依赖场景触发器数量）。");
    }

}

[CustomEditor(typeof(LifeEventTrigger))]
public class LifeEventTriggerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var point = (LifeEventTrigger)target;
        var settings = LifeEventSettings.Load();
        var id = serializedObject.FindProperty("eventId");
        if (settings != null && settings.events != null)
        {
            var labels = new List<string> { "自定义 ID / 当前值：" + id.stringValue };
            foreach (var item in settings.events) labels.Add(item != null ? LifeEventSettingsEditor.StageName(item.stage) + " / " + LifeEventSettingsEditor.ChoiceName(item.kind) + " / " + item.eventId : "空事件");
            int selected = EditorGUILayout.Popup("从事件库选择", 0, labels.ToArray());
            if (selected > 0 && settings.events[selected - 1] != null) id.stringValue = settings.events[selected - 1].eventId;
        }
        EditorGUILayout.PropertyField(id, new GUIContent("事件 ID"));
        DrawPropertiesExcluding(serializedObject, "m_Script", "eventId");
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("事件设为场景触发区，或关闭事件库自动触发后，进入本范围立即弹出，不再受50%或Boss入口限制。同一ID每轮人生只完成一次。", MessageType.Info);
        var definition = settings != null ? settings.Find(point.eventId) : null;
        string error = null;
        if (definition == null || !definition.IsValid(out error))
            EditorGUILayout.HelpBox(error ?? "找不到唯一事件 ID，请检查事件库。", MessageType.Error);
        else
        {
            EditorGUILayout.LabelField(definition.title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(definition.prompt, EditorStyles.wordWrappedLabel);
            foreach (var option in definition.options)
                EditorGUILayout.LabelField(option.answer + " → " + option.traitName + "：" + option.plannedEffect, EditorStyles.wordWrappedLabel);
            var campaign = LifeJourneySettings.Load();
            int stage = campaign != null ? campaign.FindStage(point.gameObject.scene.name) : -1;
            if (stage >= 0 && stage != (int)definition.stage)
                EditorGUILayout.HelpBox("该事件所属阶段与场景不匹配，真实触发会拒绝。预览允许跨阶段。", MessageType.Warning);
        }
        if (GUILayout.Button("打开事件配置")) LifeEventTools.OpenSettings();
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("预览此事件（不影响人生与图鉴）"))
            {
                string previewError = "旅程尚未初始化。";
                if (LifeJourneySession.Instance == null || !LifeJourneySession.Instance.Events.Preview(point.eventId, out previewError))
                    Debug.LogWarning(previewError, point);
            }
            if (GUILayout.Button("移动玩家进入此点（真实触发）") && PlayerController.Instance != null)
            {
                var player = PlayerController.Instance;
                player.transform.position = point.Area.bounds.center;
                player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
                Physics2D.SyncTransforms();
            }
        }
        if (Application.isPlaying && LifeJourneySession.Instance != null)
            EditorGUILayout.LabelField("运行状态", LifeJourneySession.Instance.Events.LastStatus, EditorStyles.wordWrappedLabel);
    }

    void OnSceneGUI()
    {
        var point = (LifeEventTrigger)target;
        var definition = LifeEventSettings.Load()?.Find(point.eventId);
        Handles.Label(point.transform.position + Vector3.up * 2.5f, definition != null
            ? LifeEventSettingsEditor.StageName(definition.stage) + " · " + LifeEventSettingsEditor.ChoiceName(definition.kind) + " · " + point.eventId
            : point.eventId + " · 未配置的抉择");
    }
}

[CustomEditor(typeof(LifeEventSettings))]
public class LifeEventSettingsEditor : Editor
{
    int stageFilter;
    bool advanced;
    static readonly string[] StageNames = { "幼年期", "童年期", "少年期", "青年期", "中年期", "老年期" };
    static readonly string[] ChoiceNames = { "第一次抉择：本期增益", "第二次抉择：人生走向", "已停用：第三次事件" };
    static readonly string[] BenefitNames = { "无", "守护次数", "提前预警", "恢复保护" };
    public static string StageName(LifeStage stage) => (int)stage >= 0 && (int)stage < StageNames.Length ? StageNames[(int)stage] : "未知时期";
    public static string ChoiceName(LifeChoiceKind kind) => (int)kind >= 0 && (int)kind < ChoiceNames.Length ? ChoiceNames[(int)kind] : "未知抉择";

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.HelpBox("童年到中年每期两次抉择；展开对应事件可分别设置出现时机。支持普通路程百分比、起点距离、Boss入口、场景触发区。幼年与老年没有正式抉择。", MessageType.Info);
        var automatic = serializedObject.FindProperty("scheduleByProgress");
        Field(automatic, "自动触发正式节点", "开启按每项出现时机执行；关闭后全部由场景 LifeEventTrigger 触发。");
        EditorGUILayout.HelpBox(automatic.boolValue
            ? "每项独立配置。默认：第一次普通路程50%，第二次Boss入口。百分比不包含Boss片段。"
            : "场景触发：移动 LifeEventTrigger 决定出现位置，没有50%或Boss入口限制。", MessageType.None);
        stageFilter = GUILayout.SelectionGrid(stageFilter, new[] { "全部时期", "童年期", "少年期", "青年期", "中年期" }, 3);
        var events = serializedObject.FindProperty("events");
        EditorGUILayout.LabelField("事件总数", events.arraySize.ToString());
        for (int stage = 0; stage < StageNames.Length; stage++)
        {
            if (stageFilter > 0 && stageFilter != stage) continue;
            int found = 0;
            for (int i = 0; i < events.arraySize; i++)
                if (events.GetArrayElementAtIndex(i).FindPropertyRelative("stage").intValue == stage) found++;
            if (found == 0 && (stage == 0 || stage == 5)) continue;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(StageNames[stage] + " · " + found + " 次抉择", EditorStyles.boldLabel);
            if (found == 0) EditorGUILayout.HelpBox("尚未配置该时期的抉择。", MessageType.Warning);
            for (int i = 0; i < events.arraySize; i++)
            {
                var item = events.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("stage").intValue == stage) DrawEvent(item, automatic.boolValue);
            }
        }
        // Keep malformed stage values editable instead of silently hiding them from the list.
        for (int i = 0; i < events.arraySize; i++)
        {
            var item = events.GetArrayElementAtIndex(i);
            int stage = item.FindPropertyRelative("stage").intValue;
            if (stage < 0 || stage >= StageNames.Length) DrawEvent(item, automatic.boolValue);
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("界面与调试", EditorStyles.boldLabel);
        Field(serializedObject.FindProperty("keyboardShortcuts"), "启用键盘快捷键");
        Field(serializedObject.FindProperty("verboseLogging"), "输出触发日志");
        Field(serializedObject.FindProperty("cardFontSize"), "卡牌字号");
        Field(serializedObject.FindProperty("backdropOpacity"), "背景遮罩透明度");
        Field(serializedObject.FindProperty("fontOverride"), "界面字体（可留空）");
        advanced = EditorGUILayout.Foldout(advanced, "高级：事件数组结构（新增 / 调整顺序）", true);
        if (advanced) Field(events, "原始事件数组", "保留新增和调整数组的功能。日常改配置请使用上方中文分组；改结构后请验证事件库。");
        serializedObject.ApplyModifiedProperties();
        using (new EditorGUI.DisabledScope(Application.isPlaying))
            if (GUILayout.Button("保存抉择配置")) AssetDatabase.SaveAssetIfDirty(target);
        if (Application.isPlaying) EditorGUILayout.HelpBox("播放中的修改仅用于调试；长期配置请退出播放后修改并保存。", MessageType.Info);
        if (GUILayout.Button("验证事件库"))
        {
            var errors = ((LifeEventSettings)target).ValidateContent();
            foreach (var error in errors) Debug.LogError(error, target);
            if (errors.Count == 0) Debug.Log("事件库校验通过。", target);
        }
    }

    static void DrawEvent(SerializedProperty item, bool automatic)
    {
        var stage = item.FindPropertyRelative("stage");
        var kind = item.FindPropertyRelative("kind");
        var id = item.FindPropertyRelative("eventId");
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        string summary = StageName((LifeStage)stage.intValue) + " · " + ChoiceName((LifeChoiceKind)kind.intValue)
            + " [" + id.stringValue + "] · " + TimingLabel(item);
        item.isExpanded = EditorGUILayout.Foldout(item.isExpanded, new GUIContent(summary, item.FindPropertyRelative("title").stringValue), true);
        if (item.isExpanded)
        {
            EditorGUI.indentLevel++;
            stage.intValue = EditorGUILayout.IntPopup("所属时期", stage.intValue, StageNames, new[] { 0, 1, 2, 3, 4, 5 });
            kind.intValue = EditorGUILayout.IntPopup("事件用途", kind.intValue, new[] { ChoiceNames[0], ChoiceNames[1] }, new[] { 0, 1 });
            Field(id, "事件 ID（关联用）", "用于触发器和选择记录。不要仅为改显示名称而改 ID。");
            var timing = item.FindPropertyRelative("timing");
            timing.intValue = EditorGUILayout.IntPopup("出现时机", timing.intValue,
                new[] { "沿用默认时机", "普通路程百分比", "从起点前进的距离", "进入Boss片段", "进入场景触发区" }, new[] { 0, 1, 2, 3, 4 });
            int effective = timing.intValue == 0 ? (kind.intValue == 0 ? 1 : 3) : timing.intValue;
            if (effective == 1)
            {
                var progress = item.FindPropertyRelative("triggerProgress");
                progress.floatValue = EditorGUILayout.Slider("普通路程百分比（%）", progress.floatValue * 100, 0, 100) / 100;
            }
            if (effective == 2) Field(item.FindPropertyRelative("triggerDistance"), "前进距离（世界单位）");
            if (!automatic || effective == 4) EditorGUILayout.HelpBox("需在对应关卡放置 LifeEventTrigger，并关联本事件ID。进入范围即触发。", MessageType.Info);
            if (effective == 2) EditorGUILayout.HelpBox("距离过大、超出可到达路程时不会触发；请结合 Chunk Spawner 的路程配置。", MessageType.None);
            Field(item.FindPropertyRelative("title"), "抉择标题");
            Field(item.FindPropertyRelative("prompt"), "问题正文");
            var options = item.FindPropertyRelative("options");
            EditorGUILayout.LabelField("三个可选答案", EditorStyles.boldLabel);
            for (int i = 0; i < options.arraySize; i++)
            {
                var option = options.GetArrayElementAtIndex(i);
                option.isExpanded = EditorGUILayout.Foldout(option.isExpanded, "选项 " + (i + 1) + " · " + option.FindPropertyRelative("answer").stringValue, true);
                if (!option.isExpanded) continue;
                EditorGUI.indentLevel++;
                Field(option.FindPropertyRelative("optionId"), "选项 ID（关联用）");
                Field(option.FindPropertyRelative("answer"), "答案文案");
                Field(option.FindPropertyRelative("traitName"), "卡牌名称 / 特质");
                Field(option.FindPropertyRelative("plannedEffect"), "实际效果说明");
                Field(option.FindPropertyRelative("resultText"), "选择后反馈");
                Field(option.FindPropertyRelative("narrativeFlag"), "叙事标记");
                if (kind.intValue == (int)LifeChoiceKind.Direction)
                    Field(option.FindPropertyRelative("routeId"), "走向 ID（角色 / 闪卡）", "对应 JourneyRouteSettings 中的 Route Id。");
                else
                {
                    var benefit = option.FindPropertyRelative("benefit");
                    benefit.intValue = EditorGUILayout.IntPopup("增益类型", benefit.intValue, BenefitNames, new[] { 0, 1, 2, 3 });
                    Field(option.FindPropertyRelative("benefitAmount"), "增益数值");
                }
                EditorGUI.indentLevel--;
            }
            if (options.arraySize != 3) EditorGUILayout.HelpBox("每次抉择需要恰好三个选项，请验证事件库。", MessageType.Error);
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.EndVertical();
    }

    static string TimingLabel(SerializedProperty item)
    {
        int timing = item.FindPropertyRelative("timing").intValue;
        if (timing == 0) timing = item.FindPropertyRelative("kind").intValue == 0 ? 1 : 3;
        if (timing == 1) return "普通路程 " + (item.FindPropertyRelative("triggerProgress").floatValue * 100).ToString("0.#") + "%";
        if (timing == 2) return "前进 " + item.FindPropertyRelative("triggerDistance").floatValue.ToString("0.##") + " 单位";
        return timing == 3 ? "Boss入口" : "场景触发区";
    }

    static void Field(SerializedProperty property, string label, string tooltip = null)
        => EditorGUILayout.PropertyField(property, new GUIContent(label, tooltip), true);
}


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

    [MenuItem("Life Journey/人生事件/在当前场景添加三处示例点")]
    public static void AddRecommendedPoints()
    {
        if (Application.isPlaying) { Debug.LogWarning("请退出播放后再布置场景点。"); return; }
        var campaign = LifeJourneySettings.Load();
        int stage = campaign != null ? campaign.FindStage(SceneManager.GetActiveScene().name) : -1;
        var player = UnityEngine.Object.FindObjectOfType<PlayerController>();
        if (stage < 0 || player == null) { Debug.LogWarning("请打开包含玩家的六个正式关卡之一。"); return; }
        if (stage == 0 || stage == 5) { Debug.Log("幼年与老年不安排人生抉择。"); return; }
        if (UnityEngine.Object.FindObjectsOfType<LifeEventTrigger>(true).Length > 0)
        { Debug.LogWarning("场景已有事件点，不重复添加。可手动使用 GameObject 菜单新增。"); return; }
        var root = new GameObject("Life Event Points");
        Undo.RegisterCreatedObjectUndo(root, "添加三处人生事件点");
        var profile = campaign.stages[stage];
        float length = JourneyRoutePlan.SegmentLength(profile);
        int count = JourneyRoutePlan.SegmentCount(profile, 1f);
        float origin = player.transform.position.x - 2;
        string prefix = new[] { "I", "C", "T", "Y", "M", "O" }[stage];
        float[] referencePositions = { 0.12f, 0.32f, 0.78f };
        for (int i = 0; i < 3; i++)
        {
            var child = new GameObject(prefix + "0" + (i + 1) + " Event Point");
            child.transform.SetParent(root.transform, false);
            child.transform.position = new Vector3(origin + length * Mathf.Max(1, Mathf.FloorToInt(count * referencePositions[i])) + 2,
                player.transform.position.y + 0.5f, 0);
            var point = child.AddComponent<LifeEventTrigger>();
            point.eventId = prefix + "0" + (i + 1);
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("已创建三个可自由移动的示例触发器。自动进度模式下以配置的 Trigger Progress 为准；手动触发模式请将点放到安全地面。请保存场景。", root);
    }

    // Invoked only in the isolated QA project, or explicitly from a command line.
    public static void InstallExamplesAndPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Events")) AssetDatabase.CreateFolder("Assets/Prefabs", "Events");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            var root = new GameObject("Life Event Point");
            root.AddComponent<LifeEventTrigger>();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
        }
        var campaign = LifeJourneySettings.Load();
        foreach (var profile in campaign.stages)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + profile.sceneName + ".unity");
            AddRecommendedPoints();
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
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
        EditorGUILayout.HelpBox("移动 Transform 设置抽卡位置；修改 BoxCollider2D 的 Size / Offset 设置范围。每个事件 ID 每轮人生只确认一次。默认按阶段进度自动触发；关闭 Schedule By Progress 后使用场景触发器。第一抉择为阶段增益，第二为角色走向与闪卡，第三为心魔帮助。", MessageType.Info);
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
    static readonly string[] ChoiceNames = { "第1次：阶段增益", "第2次：走向与闪卡", "第3次：Boss帮助" };
    static readonly string[] BenefitNames = { "无", "守护次数", "提前预警", "恢复保护" };
    public static string StageName(LifeStage stage) => (int)stage >= 0 && (int)stage < StageNames.Length ? StageNames[(int)stage] : "未知时期";
    public static string ChoiceName(LifeChoiceKind kind) => (int)kind >= 0 && (int)kind < ChoiceNames.Length ? ChoiceNames[(int)kind] : "未知抉择";

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.HelpBox("按中文时期分组，每期三次：阶段增益 → 走向与闪卡 → Boss帮助。展开对应抉择可改位置、文案与三个选项。幼年和老年没有正式抉择。", MessageType.Info);
        var automatic = serializedObject.FindProperty("scheduleByProgress");
        Field(automatic, "按关卡进度触发", "Schedule By Progress：开启按百分比；关闭后各时期都使用场景 LifeEventTrigger。导航标签不会修改事件 ID。");
        EditorGUILayout.HelpBox(automatic.boolValue
            ? "触发位置填百分比，例如 50 = 走到本时期总距离的一半。达到进度后等待角色落地。"
            : "当前使用场景触发器：移动 LifeEventTrigger 并配置事件 ID。下面的进度百分比暂不参与触发。", MessageType.None);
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
        Field(serializedObject.FindProperty("resumeCountdownSeconds"), "继续前行倒计时（秒）");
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
        if (GUILayout.Button("打开调试面板")) LifeEventDebugWindow.Open();
    }

    static void DrawEvent(SerializedProperty item, bool automatic)
    {
        var stage = item.FindPropertyRelative("stage");
        var kind = item.FindPropertyRelative("kind");
        var progress = item.FindPropertyRelative("triggerProgress");
        var id = item.FindPropertyRelative("eventId");
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        string summary = StageName((LifeStage)stage.intValue) + " · " + ChoiceName((LifeChoiceKind)kind.intValue)
            + " [" + id.stringValue + "] · " + (progress.floatValue * 100).ToString("0.#") + "%";
        item.isExpanded = EditorGUILayout.Foldout(item.isExpanded, new GUIContent(summary, item.FindPropertyRelative("title").stringValue), true);
        if (item.isExpanded)
        {
            EditorGUI.indentLevel++;
            stage.intValue = EditorGUILayout.IntPopup("所属时期", stage.intValue, StageNames, new[] { 0, 1, 2, 3, 4, 5 });
            kind.intValue = EditorGUILayout.IntPopup("抉择次序与用途", kind.intValue, ChoiceNames, new[] { 0, 1, 2 });
            Field(id, "事件 ID（关联用）", "用于触发器和选择记录。不要仅为改显示名称而改 ID。");
            using (new EditorGUI.DisabledScope(!automatic))
            {
                EditorGUI.BeginChangeCheck();
                float percent = EditorGUILayout.Slider(new GUIContent("出现进度（%）", "直接填写百分数：35 表示 35%，存储为 Trigger Progress = 0.35。"), progress.floatValue * 100, 5, 90);
                if (EditorGUI.EndChangeCheck()) progress.floatValue = percent / 100;
            }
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

    static void Field(SerializedProperty property, string label, string tooltip = null)
        => EditorGUILayout.PropertyField(property, new GUIContent(label, tooltip), true);
}

public class LifeEventDebugWindow : EditorWindow
{
    string eventId = "Y02";
    Vector2 scroll;
    [MenuItem("Life Journey/人生事件/调试面板")]
    public static void Open() { GetWindow<LifeEventDebugWindow>("人生事件调试"); }

    void OnInspectorUpdate() { Repaint(); }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("预览可跨阶段、反复选卡，不改玩家选择记录。真实触发请使用场景里的触发器。", MessageType.Info);
        var settings = LifeEventSettings.Load();
        if (settings?.events != null)
        {
            var labels = new List<string> { "选择抉择（当前：" + eventId + "）" };
            foreach (var item in settings.events)
                labels.Add(item != null ? LifeEventSettingsEditor.StageName(item.stage) + " · "
                    + LifeEventSettingsEditor.ChoiceName(item.kind) + " [" + item.eventId + "]" : "空事件");
            int selected = EditorGUILayout.Popup("按时期选择", 0, labels.ToArray());
            if (selected > 0 && settings.events[selected - 1] != null) eventId = settings.events[selected - 1].eventId;
        }
        eventId = EditorGUILayout.TextField("事件 ID（关联用）", eventId);
        var journey = LifeJourneySession.Instance;
        using (new EditorGUI.DisabledScope(!Application.isPlaying || journey == null))
        {
            if (GUILayout.Button("打开三卡预览"))
            {
                string error;
                if (!journey.Events.Preview(eventId, out error)) Debug.LogWarning(error);
            }
            if (GUILayout.Button("关闭预览")) journey.Events.ClosePreview();
        }
        if (GUILayout.Button("打开配置资产")) LifeEventTools.OpenSettings();
        if (journey == null) return;
        EditorGUILayout.LabelField("流程状态", journey.State.ToString());
        EditorGUILayout.LabelField("最近操作", journey.Events.LastStatus, EditorStyles.wordWrappedLabel);
        var data = journey.Run?.lifeEvents;
        EditorGUILayout.LabelField("待选事件", data?.pending?.snapshot?.eventId ?? "无");
        EditorGUILayout.LabelField("已记录选择", (data?.choices?.Count ?? 0).ToString());
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (data?.choices != null)
            foreach (var item in data.choices) EditorGUILayout.LabelField(item.eventId + " / " + item.optionId + " / " + item.answer, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public enum LifeChoiceKind { StageBenefit, Direction, DemonBenefit }
public enum LifeBenefit { None, Protection, EarlierWarning, RecoveryGrace }

[Serializable]
public class LifeEventOption
{
    [Tooltip("稳定选项 ID；发布后不要改名。")]
    public string optionId;
    public string answer;
    public string traitName;
    [TextArea(2, 6), Tooltip("选择后实际应用的效果说明，不改变年龄能力上限。")]
    public string plannedEffect;
    [TextArea(2, 5)] public string resultText;
    public string narrativeFlag;
    [Tooltip("人生走向选项关联 JourneyRouteSettings 中的稳定 ID。")]
    public string routeId;
    public LifeBenefit benefit;
    [Min(0)] public float benefitAmount = 1;
}

[Serializable]
public class LifeEventDefinition
{
    public string eventId;
    public LifeStage stage;
    public LifeChoiceKind kind;
    // Kept for existing serialized assets; current milestones are fixed by kind.
    [HideInInspector] public float triggerProgress = 0.5f;
    public string title;
    [TextArea(2, 6)] public string prompt;
    public LifeEventOption[] options = new LifeEventOption[3];

    public bool IsValid(out string error)
    {
        if (string.IsNullOrWhiteSpace(eventId) || eventId != eventId.Trim() || (int)stage < 0 || (int)stage > 5
            || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(prompt))
        { error = "事件 ID、阶段、标题或正文无效。"; return false; }
        if (options == null || options.Length != 3)
        { error = eventId + " 必须恰好包含三个选项。"; return false; }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in options)
            if (option == null || string.IsNullOrWhiteSpace(option.optionId) || option.optionId != option.optionId.Trim()
                || !ids.Add(option.optionId) || string.IsNullOrWhiteSpace(option.answer)
                || string.IsNullOrWhiteSpace(option.traitName) || string.IsNullOrWhiteSpace(option.plannedEffect))
            { error = eventId + " 的选项 ID 重复或卡牌内容缺失。"; return false; }
        error = null;
        return true;
    }
}

[CreateAssetMenu(menuName = "Life Journey/人生事件配置", fileName = "LifeEventSettings")]
public class LifeEventSettings : ScriptableObject
{
    [Header("全部事件：ID 区分大小写，发布后保持稳定")]
    public LifeEventDefinition[] events = new LifeEventDefinition[0];
    public const float ChoiceProgress = 0.5f;
    [Tooltip("开启：总进度50%触发一次抉择，进入Boss片段立即触发走向，不等待落地。关闭仅供手动触发调试。")]
    public bool scheduleByProgress = true;
    [Header("UI 预制体（双击资源可编辑界面）")]
    public JourneyEventPanelView panelPrefab;
    [Header("界面与调试参数")]
    public bool keyboardShortcuts = true;
    [Tooltip("只控制日志，不改变触发规则。")]
    public bool verboseLogging;
    [Tooltip("仅在 UI 预制体启用 Use Settings Appearance 时应用；默认直接编辑预制体的 Text。")]
    [Range(18, 34)] public int cardFontSize = 24;
    [Tooltip("仅在 UI 预制体启用 Use Settings Appearance 时应用；默认直接编辑根节点 Image 的透明度。")]
    [Range(0, 1)] public float backdropOpacity = 0.86f;
    [Tooltip("仅在 UI 预制体启用 Use Settings Appearance 时应用；留空保留预制体字体。")]
    public Font fontOverride;

    public static LifeEventSettings Load() => Resources.Load<LifeEventSettings>("LifeEventSettings");

    public static bool IsDue(LifeEventDefinition item, float progress, bool enteredBossArena)
        => item != null && (item.kind == LifeChoiceKind.StageBenefit ? progress >= ChoiceProgress
            : item.kind == LifeChoiceKind.Direction && enteredBossArena);

    // Shared by automatic play and validation. Serialized legacy progress values
    // and deprecated third events cannot move or add a milestone.
    public static LifeEventDefinition NextScheduled(LifeEventDefinition[] events, int stage,
        LifeEventState history, float progress, bool enteredBossArena)
    {
        if (stage < 1 || stage > 4 || history == null || history.pending != null) return null;
        LifeEventDefinition direction = null;
        foreach (var item in events ?? new LifeEventDefinition[0])
        {
            if (item == null || (int)item.stage != stage || history.HasChoice(item.eventId)
                || !IsDue(item, progress, enteredBossArena)) continue;
            if (item.kind == LifeChoiceKind.StageBenefit) return item;
            direction = item;
        }
        return direction;
    }

    public LifeEventDefinition Find(string id)
    {
        LifeEventDefinition found = null;
        if (events == null) return null;
        foreach (var item in events)
            if (item != null && string.Equals(item.eventId, id, StringComparison.Ordinal))
            {
                // Ambiguous IDs must never silently select the first item.
                if (found != null) return null;
                found = item;
            }
        return found;
    }

    public List<string> ValidateContent()
    {
        var errors = new List<string>();
        var eventIds = new HashSet<string>(StringComparer.Ordinal);
        var optionIds = new HashSet<string>(StringComparer.Ordinal);
        if (events == null || events.Length == 0) errors.Add("事件库为空。");
        foreach (var item in events ?? new LifeEventDefinition[0])
        {
            string error;
            if (item == null) { errors.Add("事件库存在空元素。"); continue; }
            if (!item.IsValid(out error)) errors.Add(error);
            if (!eventIds.Add(item.eventId ?? "")) errors.Add("事件 ID 重复：" + item.eventId);
            foreach (var option in item.options ?? new LifeEventOption[0])
                if (option != null && !optionIds.Add(option.optionId ?? ""))
                    errors.Add("全局选项 ID 重复：" + option.optionId);
            if ((int)item.stage < 1 || (int)item.stage > 4) errors.Add("幼年和老年不安排抉择：" + item.eventId);
            if (item.kind != LifeChoiceKind.StageBenefit && item.kind != LifeChoiceKind.Direction)
                errors.Add("每期只保留一次抉择和一次走向，已停用第三次事件：" + item.eventId);
            foreach (var option in item.options ?? new LifeEventOption[0])
            {
                if (option == null) continue;
                if (item.kind == LifeChoiceKind.Direction && string.IsNullOrWhiteSpace(option.routeId)) errors.Add("走向选项缺少走向 ID：" + option.optionId);
                if (item.kind != LifeChoiceKind.Direction && !string.IsNullOrWhiteSpace(option.routeId)) errors.Add("只有走向事件可以解锁走向：" + option.optionId);
                if (item.kind != LifeChoiceKind.Direction && option.benefit == LifeBenefit.None) errors.Add("增益选项尚未配置效果：" + option.optionId);
            }
        }
        for (int stage = 1; stage <= 4; stage++)
            for (int kind = 0; kind < 2; kind++)
            {
                int count = 0;
                foreach (var item in events ?? new LifeEventDefinition[0])
                    if (item != null && (int)item.stage == stage && (int)item.kind == kind) count++;
                if (count != 1) errors.Add("时期 " + stage + " 的抉择职责 " + kind + " 必须恰好配置一次。");
            }
        return errors;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public enum LifeChoiceKind { StageBenefit, Direction, DemonBenefit }
public enum LifeEventTiming { Default, OrdinaryProgress, Distance, BossEntry, SceneTrigger }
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
    [Tooltip("默认沿用原流程；也可按路程比例、距离、Boss入口或场景触发区自由配置。")]
    public LifeEventTiming timing;
    [Range(0, 1)] public float triggerProgress = 0.5f;
    [Min(0), Tooltip("从本期起点向前的世界单位距离，不是 Transform 的世界 X 坐标。")]
    public float triggerDistance;
    public LifeEventTiming EffectiveTiming => timing != LifeEventTiming.Default ? timing
        : kind == LifeChoiceKind.Direction ? LifeEventTiming.BossEntry : LifeEventTiming.OrdinaryProgress;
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
    [Tooltip("开启：按每个事件的出现时机触发；场景触发区模式仍等待进入范围。关闭：全部改由场景触发区触发。")]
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

    public static bool IsDue(LifeEventDefinition item, float ordinaryRunProgress, bool enteredBossArena, float travelledDistance = 0)
    {
        if (item == null || (item.kind != LifeChoiceKind.StageBenefit && item.kind != LifeChoiceKind.Direction)) return false;
        switch (item.EffectiveTiming)
        {
            case LifeEventTiming.OrdinaryProgress: return ordinaryRunProgress >= Mathf.Clamp01(item.triggerProgress);
            case LifeEventTiming.Distance: return travelledDistance >= Mathf.Max(0, item.triggerDistance);
            case LifeEventTiming.BossEntry: return enteredBossArena;
            default: return false;
        }
    }

    public static LifeEventDefinition NextScheduled(LifeEventDefinition[] events, int stage,
        LifeEventState history, float ordinaryRunProgress, bool enteredBossArena, float travelledDistance = 0)
    {
        if (stage < 1 || stage > 4 || history == null || history.pending != null) return null;
        LifeEventDefinition direction = null;
        foreach (var item in events ?? new LifeEventDefinition[0])
        {
            if (item == null || (int)item.stage != stage || history.HasChoice(item.eventId)
                || !IsDue(item, ordinaryRunProgress, enteredBossArena, travelledDistance)) continue;
            if (item.kind == LifeChoiceKind.StageBenefit) return item;
            direction = item;
        }
        return direction;
    }

    public static float ReservedProgress(LifeEventDefinition item, float ordinaryDistance, float totalDistance, float bossProgress)
    {
        if (item == null) return -1;
        switch (item.EffectiveTiming)
        {
            case LifeEventTiming.OrdinaryProgress: return ordinaryDistance / Mathf.Max(.01f, totalDistance) * Mathf.Clamp01(item.triggerProgress);
            case LifeEventTiming.Distance: return item.triggerDistance / Mathf.Max(.01f, totalDistance);
            case LifeEventTiming.BossEntry: return bossProgress;
            default: return -1;
        }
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
            if (!Enum.IsDefined(typeof(LifeEventTiming), item.timing) || float.IsNaN(item.triggerProgress)
                || float.IsInfinity(item.triggerProgress) || item.triggerProgress < 0 || item.triggerProgress > 1
                || float.IsNaN(item.triggerDistance) || float.IsInfinity(item.triggerDistance) || item.triggerDistance < 0)
                errors.Add("出现时机数值无效：" + item.eventId);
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

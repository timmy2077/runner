using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(500)]
public class LifeEventDirector : MonoBehaviour
{
    public LifeEventSettings Settings { get; private set; }
    public JourneyRouteRuntime Routes { get; private set; }
    public LifeEventPending Pending => preview ?? journey.Run?.lifeEvents?.pending;
    public bool IsPreview => preview != null;
    public int SelectedIndex => Pending != null ? Pending.selectedIndex : -1;
    public string LastStatus { get; private set; } = "等待进入事件触发器";

    LifeJourneySession journey;
    JourneyEventPanel panel;
    LifeEventPending preview;
    JourneyState previewReturnState;
    readonly List<LifeEventTrigger> requests = new List<LifeEventTrigger>();
    readonly HashSet<int> warned = new HashSet<int>();
    bool focused = true;

    void Awake()
    {
        journey = GetComponent<LifeJourneySession>();
        Settings = LifeEventSettings.Load();
        Routes = gameObject.AddComponent<JourneyRouteRuntime>();
        panel = gameObject.AddComponent<JourneyEventPanel>();
        panel.Initialize(this, journey);
    }

    public void Request(LifeEventTrigger trigger)
    {
        if (!requests.Contains(trigger)) requests.Add(trigger);
    }

    void LateUpdate()
    {
        requests.RemoveAll(item => item == null || !item.isActiveAndEnabled || !item.HasPlayerInside
            || item.gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        if (!journey.IsPlaying || journey.Run == null || Pending != null) return;
        if (journey.StageIndex < 1 || journey.StageIndex > 4) return;
        if (Settings != null && Settings.scheduleByProgress)
        {
            LifeEventDefinition next = null;
            foreach (var item in Settings.events)
                if (item != null && (int)item.stage == journey.StageIndex && !journey.Run.lifeEvents.HasChoice(item.eventId)
                    && (next == null || item.triggerProgress < next.triggerProgress)) next = item;
            string error;
            if (next != null && journey.Progress >= next.triggerProgress && next.IsValid(out error)
                && PlayerController.Instance != null && PlayerController.Instance.IsGrounded)
                Trigger(next, "安全路段");
            return;
        }
        foreach (var trigger in requests)
        {
            if (journey.Run.lifeEvents.HasChoice(trigger.eventId)) continue;
            var item = Settings != null ? Settings.Find(trigger.eventId) : null;
            string error = null;
            if (item == null || !item.IsValid(out error) || (int)item.stage != journey.StageIndex || !trigger.Area.enabled)
            {
                if (warned.Add(trigger.GetInstanceID()))
                    Debug.LogWarning("人生事件点 " + trigger.name + " 无法触发：" + (error ?? "事件 ID 不存在/重复、阶段不匹配或碰撞器未启用。"), trigger);
                continue;
            }
            if (trigger.requireGrounded && (PlayerController.Instance == null || !PlayerController.Instance.IsGrounded)) continue;
            Trigger(item, trigger.name);
            break;
        }
    }

    void Trigger(LifeEventDefinition item, string source)
    {
        journey.Run.lifeEvents.pending = Snapshot(item);
        OpenPending();
        LastStatus = "已触发 " + item.eventId + " · " + source;
        if (Settings.verboseLogging) Debug.Log(LastStatus);
    }

    LifeEventPending Snapshot(LifeEventDefinition item)
    {
        var player = PlayerController.Instance;
        var position = player != null ? player.transform.position : Vector3.zero;
        var body = player != null ? player.GetComponent<Rigidbody2D>() : null;
        var velocity = body != null ? body.velocity : Vector2.zero;
        return new LifeEventPending
        {
            snapshot = JsonUtility.FromJson<LifeEventDefinition>(JsonUtility.ToJson(item)),
            stageIndex = (int)item.stage, selectedIndex = -1,
            x = position.x, y = position.y, z = position.z, velocityX = velocity.x, velocityY = velocity.y
        };
    }

    void OpenPending()
    {
        JourneyAudio.Play(Pending.committed ? "Choice_Result" : "Choice_Open");
        journey.SetEventState(Pending.committed ? JourneyState.EventResult : JourneyState.EventChoice);
        panel.Show();
    }

    public void Select(int index)
    {
        if (!focused || journey.State != JourneyState.EventChoice || Pending == null || Pending.committed || index < 0 || index > 2) return;
        Pending.selectedIndex = index;
        JourneyAudio.Play("Choice_Select");
        panel.RefreshSelection();
    }

    public void Confirm()
    {
        if (!focused || journey.State != JourneyState.EventChoice || Pending == null || SelectedIndex < 0) return;
        if (IsPreview) Pending.committed = true;
        else
        {
            var option = Pending.snapshot.options[SelectedIndex];
            if (!string.IsNullOrWhiteSpace(option.routeId))
            {
                var route = Routes.Settings != null ? Routes.Settings.Find(option.routeId) : null;
                if (route == null || route.stage != Pending.snapshot.stage)
                {
                    journey.UI.Notify("这个走向尚未正确配置，请检查走向 ID。", 5);
                    return;
                }
            }
            if (!journey.Run.lifeEvents.Commit(SelectedIndex)) return;
            Routes.Apply(option, Pending.snapshot.stage);
        }
        journey.SetEventState(JourneyState.EventResult);
        JourneyAudio.Play("Choice_Confirm");
        panel.Show();
        LastStatus = "已选择 " + Pending.snapshot.options[SelectedIndex].optionId + (IsPreview ? "（预览，不改变人生与图鉴）" : "（本期效果已应用）");
        if (Settings != null && Settings.verboseLogging) Debug.Log(LastStatus);
    }

    public void Continue()
    {
        if (!focused || journey.State != JourneyState.EventResult || Pending == null) return;
        JourneyAudio.Play("UI_Close");
        if (IsPreview) { ClosePreview(); return; }
        journey.Run.lifeEvents.pending = null;
        panel.Hide();
        Routes.GrantRecoveryGrace();
        journey.ResumeAfterEvent(Settings != null ? Settings.resumeCountdownSeconds : 3);
    }

    public void ReturnToMenu()
    {
        if (!focused) return;
        if (IsPreview) { ClosePreview(); return; }
        panel.Hide();
        journey.ReturnToMenu();
    }

    // Used only by editor tooling; does not create choices, consume nodes or persist a pending event.
    public bool Preview(string eventId, out string error)
    {
        error = null;
        if (!journey.IsStageScene || (journey.State != JourneyState.Playing && journey.State != JourneyState.Paused))
        { error = "请先进入关卡并关闭开场界面；仅能在跑酷或暂停状态预览。"; return false; }
        var item = Settings != null ? Settings.Find(eventId) : null;
        if (item == null) { error = "找不到唯一事件 ID：" + eventId; return false; }
        if (!item.IsValid(out error)) return false;
        if (journey.Run?.lifeEvents?.pending != null) { error = "请先完成真实的待选事件。"; return false; }
        previewReturnState = journey.State;
        preview = Snapshot(item);
        OpenPending();
        return true;
    }

    public void ClosePreview()
    {
        if (!IsPreview) return;
        preview = null;
        panel.Hide();
        if (previewReturnState == JourneyState.Paused) journey.PauseAfterEventPreview();
        else journey.ResumeAfterEvent(Settings != null ? Settings.resumeCountdownSeconds : 3);
    }

    public void ClearRuntime()
    {
        preview = null;
        requests.Clear();
        warned.Clear();
        panel.Hide();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        // Batch-mode validation has no foreground window; interactive input still requires focus.
        focused = hasFocus || Application.isBatchMode;
    }
}

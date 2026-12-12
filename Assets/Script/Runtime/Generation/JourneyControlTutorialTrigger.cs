using UnityEngine;

// Authored course marker: moving its Transform edits the teaching position.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/操作教学触发点")]
public sealed class JourneyControlTutorialTrigger : MonoBehaviour
{
    public JourneyTutorialAction action = JourneyTutorialAction.SwipeUp;
    [Tooltip("需先学会的操作；第二个换道教学先等待上滑完成。")]
    public JourneyTutorialAction prerequisite;
    [Tooltip("玩家到达触发点时暂停世界，正确换道／跳跃／滑铲输入后继续；对应动作真正执行才完成教学。")]
    public bool pauseForLaneInput = true;
    [Tooltip("越过触发点太远时不补弹，避免测试传送后出现过期教学。")]
    [Min(.1f)] public float maximumOvershoot = 1;

    void Update()
    {
        var session = LifeJourneySession.Instance;
        var player = PlayerController.Instance;
        if (session == null || !session.IsPlaying || session.IsStageExiting || player == null
            || JourneyControlTutorial.DebugBypassActive || JourneyControlTutorial.IsUnlocked(action)
            || (prerequisite != JourneyTutorialAction.None && !JourneyControlTutorial.IsUnlocked(prerequisite))
            || player.IsChangingLane || session.UI == null) return;
        float distance = player.transform.position.x - transform.position.x;
        if (distance < 0 || distance > maximumOvershoot) return;
        var tutorial = session.UI.ControlTutorial;
        if (tutorial != null && tutorial.CurrentStep == JourneyTutorialAction.None)
            tutorial.Begin(action, pauseForLaneInput);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.95f, .65f, .1f);
        Gizmos.DrawLine(transform.position + Vector3.down * 2, transform.position + Vector3.up * 2);
        Gizmos.DrawWireSphere(transform.position, .2f);
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Binds authored HUD objects only. Trigger timing is supplied by the level later.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/操作教学")]
public sealed class JourneyControlTutorialView : MonoBehaviour
{
    public GameObject black;
    public GameObject up;
    public GameObject down;
    public GameObject point;
    public TextMeshProUGUI descriptionLeft;
    public TextMeshProUGUI descriptionRight;
    public Button jumpButton;
    public Button slideButton;
    public UnityEvent onStepCompleted = new UnityEvent();

    JourneyRunState owner;
    JourneyTutorialAction currentStep;
    public JourneyTutorialAction CurrentStep => owner == Run ? currentStep : JourneyTutorialAction.None;
    static LifeJourneySession Session => LifeJourneySession.Instance;
    static JourneyRunState Run => Session != null ? Session.Run : null;

    void OnEnable() { RefreshPresentation(); }
    void Update() { RefreshPresentation(); }

    [ContextMenu("教学预览/向上滑（运行时）")]
    public void ShowSwipeUp() => Begin(JourneyTutorialAction.SwipeUp);
    [ContextMenu("教学预览/向下滑（运行时）")]
    public void ShowSwipeDown() => Begin(JourneyTutorialAction.SwipeDown);
    [ContextMenu("教学预览/跳跃（运行时）")]
    public void ShowJump() => Begin(JourneyTutorialAction.Jump);
    [ContextMenu("教学预览/滑铲（运行时）")]
    public void ShowSlide() => Begin(JourneyTutorialAction.Slide);

    public bool Begin(JourneyTutorialAction action)
    {
        if (JourneyControlTutorial.DebugBypassActive || JourneyControlTutorial.Bit(action) == 0 || Run == null || Session == null
            || !Session.IsPlaying || !gameObject.activeInHierarchy
            || Session.UI == null || Session.UI.IsShowingDialog) return false;
        var player = PlayerController.Instance;
        if (player == null || (action == JourneyTutorialAction.Jump && player.EffectiveJumpForce <= 0)
            || (action == JourneyTutorialAction.Slide && !player.HasSlideAbility)) return false;
        owner = Run;
        currentStep = action;
        player.ClearInput();
        RefreshPresentation();
        return true;
    }

    // Only a performed matching action completes a lesson; merely opening it never unlocks.
    public void Complete(JourneyTutorialAction action)
    {
        if (action == JourneyTutorialAction.None || action != CurrentStep || Run == null) return;
        Run.tutorialUnlockMask |= JourneyControlTutorial.Bit(action);
        currentStep = JourneyTutorialAction.None;
        RefreshPresentation();
        onStepCompleted.Invoke();
    }

    public void CancelTutorial()
    {
        currentStep = JourneyTutorialAction.None;
        RefreshPresentation();
    }

    public void RefreshPresentation()
    {
        if (owner != Run) { owner = Run; currentStep = JourneyTutorialAction.None; }
        var step = CurrentStep;
        bool teaching = step != JourneyTutorialAction.None;
        Visible(black, teaching);
        Visible(up, step == JourneyTutorialAction.SwipeUp);
        Visible(down, step == JourneyTutorialAction.SwipeDown);
        bool right = step == JourneyTutorialAction.Jump || step == JourneyTutorialAction.Slide;
        Visible(point, right);
        Visible(descriptionLeft != null ? descriptionLeft.gameObject : null, teaching && !right);
        Visible(descriptionRight != null ? descriptionRight.gameObject : null, right);
        if (teaching && !right && descriptionLeft != null)
            descriptionLeft.text = step == JourneyTutorialAction.SwipeUp ? "向上滑" : "向下滑";
        if (right && descriptionRight != null)
            descriptionRight.text = step == JourneyTutorialAction.Jump ? "跳跃" : "滑铲";

        var player = PlayerController.Instance;
        bool hasJump = player != null && player.EffectiveJumpForce > 0;
        bool hasSlide = player != null && player.HasSlideAbility;
        // Completed slide returns to both stage-supported buttons; locked ones stay disabled.
        ButtonState(jumpButton, hasJump && (!right || step == JourneyTutorialAction.Jump),
            JourneyControlTutorial.Allows(JourneyTutorialAction.Jump));
        ButtonState(slideButton, hasSlide && (!right || step == JourneyTutorialAction.Slide),
            JourneyControlTutorial.Allows(JourneyTutorialAction.Slide));
    }

    static void ButtonState(Button button, bool visible, bool allowed)
    {
        if (button == null) return;
        Visible(button.gameObject, visible);
        button.interactable = allowed;
    }
    static void Visible(GameObject target, bool value)
    { if (target != null && target.activeSelf != value) target.SetActive(value); }
}

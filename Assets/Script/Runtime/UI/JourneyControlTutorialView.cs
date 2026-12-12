using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Binds authored HUD objects only; level markers supply trigger timing.
[DisallowMultipleComponent, AddComponentMenu("浮生六阶/操作教学")]
public sealed class JourneyControlTutorialView : MonoBehaviour
{
    public GameObject black;
    public GameObject up;
    public GameObject down;
    public GameObject point;
    [Tooltip("跳跃专用箭头，在 JumpButton 子节点编辑位置与朝向；为空时兼容原共享箭头。")]
    public GameObject jumpPoint;
    public TextMeshProUGUI descriptionLeft;
    public TextMeshProUGUI descriptionRight;
    public Button jumpButton;
    public Button slideButton;
    public GameObject skillPoint;
    public TextMeshProUGUI skillDescription;
    [Tooltip("技能教学时将按钮及其指示文字显示在黑色遮罩上方；排序在预制体Canvas上编辑。")]
    public Canvas skillHighlightCanvas;
    public Canvas jumpHighlightCanvas;
    public Canvas slideHighlightCanvas;
    public UnityEvent onStepCompleted = new UnityEvent();

    JourneyRunState owner;
    JourneyTutorialAction currentStep;
    bool waitingForLaneInput;
    bool waitingForSkillInput;
    bool waitingForButtonInput;
    public JourneyTutorialAction CurrentStep => owner == Run ? currentStep : JourneyTutorialAction.None;
    public bool IsWaitingForLaneInput => waitingForLaneInput && CurrentStep != JourneyTutorialAction.None && isActiveAndEnabled;
    public bool IsWaitingForSkillInput => waitingForSkillInput && CurrentStep == JourneyTutorialAction.Skill && isActiveAndEnabled;
    public bool IsWaitingForButtonInput => waitingForButtonInput && CurrentStep != JourneyTutorialAction.None && isActiveAndEnabled;
    public bool IsWaitingForInput => IsWaitingForLaneInput || IsWaitingForSkillInput || IsWaitingForButtonInput;
    static LifeJourneySession Session => LifeJourneySession.Instance;
    static JourneyRunState Run => Session != null ? Session.Run : null;

    void OnEnable() { RefreshPresentation(); }
    void Update() { RefreshPresentation(); }
    void OnDisable()
    {
        if (waitingForLaneInput || waitingForSkillInput || waitingForButtonInput) RestoreWorldTime();
        if (skillHighlightCanvas != null) skillHighlightCanvas.overrideSorting = false;
        if (jumpHighlightCanvas != null) jumpHighlightCanvas.overrideSorting = false;
        if (slideHighlightCanvas != null) slideHighlightCanvas.overrideSorting = false;
    }

    [ContextMenu("教学预览/向上滑（运行时）")]
    public void ShowSwipeUp() => Begin(JourneyTutorialAction.SwipeUp);
    [ContextMenu("教学预览/向下滑（运行时）")]
    public void ShowSwipeDown() => Begin(JourneyTutorialAction.SwipeDown);
    [ContextMenu("教学预览/跳跃（运行时）")]
    public void ShowJump() => Begin(JourneyTutorialAction.Jump);
    [ContextMenu("教学预览/滑铲（运行时）")]
    public void ShowSlide() => Begin(JourneyTutorialAction.Slide);
    [ContextMenu("教学预览/技能（运行时）")]
    public void ShowSkill() => Begin(JourneyTutorialAction.Skill, true);

    public bool Begin(JourneyTutorialAction action, bool pauseForLaneInput = false)
    {
        if (JourneyControlTutorial.DebugBypassActive || JourneyControlTutorial.Bit(action) == 0 || Run == null || Session == null
            || CurrentStep != JourneyTutorialAction.None
            || !Session.IsPlaying || !gameObject.activeInHierarchy
            || Session.UI == null || Session.UI.IsShowingDialog) return false;
        var player = PlayerController.Instance;
        if (pauseForLaneInput && (action == JourneyTutorialAction.Jump || action == JourneyTutorialAction.Slide)
            && (player == null || !player.IsGrounded || player.IsChangingLane || player.IsSlideActionActive)) return false;
        if (player == null || (action == JourneyTutorialAction.Jump && player.EffectiveJumpForce <= 0)
            || (action == JourneyTutorialAction.Slide && !player.HasSlideAbility)
            || (action == JourneyTutorialAction.Skill && (Session.Profile.stage != LifeStage.Childhood
                || !player.CanAttackBoss || GetComponentInChildren<JourneyStageSkillButtonView>(true)?.HasSelectedRoute != true))) return false;
        owner = Run;
        currentStep = action;
        waitingForLaneInput = pauseForLaneInput && (action == JourneyTutorialAction.SwipeUp || action == JourneyTutorialAction.SwipeDown);
        waitingForSkillInput = pauseForLaneInput && action == JourneyTutorialAction.Skill;
        waitingForButtonInput = pauseForLaneInput && (action == JourneyTutorialAction.Jump || action == JourneyTutorialAction.Slide);
        player.ClearInput();
        RefreshPresentation();
        return true;
    }

    // Only accepted lane input resumes physics; a wrong swipe leaves the world paused.
    public void AcceptLaneInput(JourneyTutorialAction action)
    {
        if (!IsWaitingForLaneInput || action != CurrentStep) return;
        waitingForLaneInput = false;
        RestoreWorldTime();
    }

    public void AcceptButtonInput(JourneyTutorialAction action)
    {
        if (!IsWaitingForButtonInput || action != CurrentStep) return;
        waitingForButtonInput = false;
        RestoreWorldTime();
    }

    void RestoreWorldTime()
    {
        if (Session != null && Session.IsPlaying) Time.timeScale = 1;
    }

    // Only a performed matching action completes a lesson; merely opening it never unlocks.
    public void Complete(JourneyTutorialAction action)
    {
        if (action == JourneyTutorialAction.None || action != CurrentStep || Run == null) return;
        Run.tutorialUnlockMask |= JourneyControlTutorial.Bit(action);
        if (waitingForLaneInput || waitingForSkillInput || waitingForButtonInput) RestoreWorldTime();
        waitingForLaneInput = false;
        waitingForSkillInput = false;
        waitingForButtonInput = false;
        currentStep = JourneyTutorialAction.None;
        RefreshPresentation();
        onStepCompleted.Invoke();
    }

    public void CancelTutorial()
    {
        if (waitingForLaneInput || waitingForSkillInput || waitingForButtonInput) RestoreWorldTime();
        waitingForLaneInput = false;
        waitingForSkillInput = false;
        waitingForButtonInput = false;
        currentStep = JourneyTutorialAction.None;
        RefreshPresentation();
    }

    public void RefreshPresentation()
    {
        if (owner != Run)
        {
            if (waitingForLaneInput || waitingForSkillInput || waitingForButtonInput) RestoreWorldTime();
            waitingForLaneInput = false;
            waitingForSkillInput = false;
            waitingForButtonInput = false;
            owner = Run; currentStep = JourneyTutorialAction.None;
        }
        if (IsWaitingForInput && Session != null && Session.IsPlaying) Time.timeScale = 0;
        var step = CurrentStep;
        bool teaching = step != JourneyTutorialAction.None;
        Visible(black, teaching);
        Visible(up, step == JourneyTutorialAction.SwipeUp);
        Visible(down, step == JourneyTutorialAction.SwipeDown);
        bool right = step == JourneyTutorialAction.Jump || step == JourneyTutorialAction.Slide;
        bool skill = step == JourneyTutorialAction.Skill;
        if (skillHighlightCanvas != null && skillHighlightCanvas.overrideSorting != skill)
            skillHighlightCanvas.overrideSorting = skill;
        SetHighlight(jumpHighlightCanvas, step == JourneyTutorialAction.Jump);
        SetHighlight(slideHighlightCanvas, step == JourneyTutorialAction.Slide);
        bool separateJumpPointer = step == JourneyTutorialAction.Jump && jumpPoint != null;
        Visible(point, right && !separateJumpPointer);
        Visible(jumpPoint, separateJumpPointer);
        Visible(skillPoint, skill);
        Visible(skillDescription != null ? skillDescription.gameObject : null, skill);
        Visible(descriptionLeft != null ? descriptionLeft.gameObject : null, teaching && !right && !skill);
        Visible(descriptionRight != null ? descriptionRight.gameObject : null, right);
        if (teaching && !right && !skill && descriptionLeft != null)
            descriptionLeft.text = step == JourneyTutorialAction.SwipeUp ? "向上滑" : "向下滑";
        if (right && descriptionRight != null)
            descriptionRight.text = step == JourneyTutorialAction.Jump ? "跳跃" : "滑铲";

        var player = PlayerController.Instance;
        bool hasJump = player != null && player.EffectiveJumpForce > 0;
        bool hasSlide = player != null && player.HasSlideAbility;
        // Completed slide returns to both stage-supported buttons; locked ones stay disabled.
        ButtonState(jumpButton, hasJump,
            JourneyControlTutorial.Allows(JourneyTutorialAction.Jump));
        ButtonState(slideButton, hasSlide,
            JourneyControlTutorial.Allows(JourneyTutorialAction.Slide));
    }

    static void SetHighlight(Canvas canvas, bool active)
    { if (canvas != null && canvas.overrideSorting != active) canvas.overrideSorting = active; }

    static void ButtonState(Button button, bool visible, bool allowed)
    {
        if (button == null) return;
        Visible(button.gameObject, visible);
        button.interactable = allowed;
    }
    static void Visible(GameObject target, bool value)
    { if (target != null && target.activeSelf != value) target.SetActive(value); }
}

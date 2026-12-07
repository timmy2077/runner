using UnityEngine;
using UnityEngine.UI;

// Visuals and layout belong to ExtraDebugControls.prefab, listeners are bound once.
[DisallowMultipleComponent]
public sealed class JourneyDebugExtraControls : MonoBehaviour
{
    public Button swipeUp, swipeDown, jump, slide, resetTutorial, resetCooldown;
    JourneyDebugTools owner;

    public void Initialize(JourneyDebugTools tools)
    {
        if (owner != null) return;
        owner = tools;
        swipeUp.onClick.AddListener(() => owner.PreviewTutorial(JourneyTutorialAction.SwipeUp));
        swipeDown.onClick.AddListener(() => owner.PreviewTutorial(JourneyTutorialAction.SwipeDown));
        jump.onClick.AddListener(() => owner.PreviewTutorial(JourneyTutorialAction.Jump));
        slide.onClick.AddListener(() => owner.PreviewTutorial(JourneyTutorialAction.Slide));
        resetTutorial.onClick.AddListener(owner.ResetTutorialUnlocks);
        resetCooldown.onClick.AddListener(owner.ResetSkillCooldown);
    }
}

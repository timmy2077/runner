using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Playback uses a serialized AnimationClip; runtime only inserts the name and starts the Animator.
[DisallowMultipleComponent]
public sealed class JourneyWelcomeLetterView : MonoBehaviour
{
    public Animator animator;
    public AnimationClip openingClip;
    public string openingState = "EnvelopeOpening";
    public TextMeshProUGUI recipient, message, signature;
    [TextArea] public string messageTemplate = "欢迎“{name}”降世……\n\n从今天起，这世间多了一个独一无二的你。\n愿你勇敢奔跑，也能安心停下。\n愿每一次相遇，都成为值得珍藏的回忆。\n\n你的故事，就从这一刻开始。";
    public string sender = "xxx";
    public Button continueButton;
    public CanvasGroup continueGroup;
    public bool IsPresenting { get; private set; }
    public bool IsReady { get; private set; }
    Action completed;
    int readyFrame;

    void Awake() => continueButton.onClick.AddListener(ContinueJourney);
    public void Present(string playerName, Action callback)
    {
        completed = callback; IsPresenting = true; IsReady = false;
        recipient.text = "TO：" + playerName;
        message.text = messageTemplate.Replace("{name}", playerName);
        signature.text = "——from." + sender;
        continueButton.interactable = false;
        if (continueGroup != null) { continueGroup.alpha = 0; continueGroup.blocksRaycasts = false; }
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.Play(openingState, 0, 0); animator.Update(0);
    }

    void Update()
    {
        if (!IsPresenting) return;
        if (!IsReady && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1)
        {
            IsReady = true; readyFrame = Time.frameCount; continueButton.interactable = true;
            if (continueGroup != null) { continueGroup.alpha = 1; continueGroup.blocksRaycasts = true; }
        }
        if (IsReady && Time.frameCount > readyFrame && Input.GetKeyDown(KeyCode.Return)) ContinueJourney();
    }

    public void ContinueJourney()
    {
        if (!IsPresenting || !IsReady) return;
        IsPresenting = false; var callback = completed; completed = null; callback?.Invoke();
    }
    void OnDisable() { IsPresenting = IsReady = false; completed = null; }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Hold the authored closed pose, then resume the existing clip when the seal is clicked.
[DisallowMultipleComponent]
public sealed class JourneyWelcomeLetterView : MonoBehaviour
{
    public Animator animator;
    public AnimationClip openingClip;
    public string openingState = "EnvelopeOpening";
    public TextMeshProUGUI recipient, message, signature;
    [TextArea] public string messageTemplate = "欢迎“{name}”降世……\n\n从今天起，这世间多了一个独一无二的你。\n愿你勇敢奔跑，也能安心停下。\n愿每一次相遇，都成为值得珍藏的回忆。\n\n你的故事，就从这一刻开始。";
    public Button continueButton;
    public CanvasGroup continueGroup;
    [Header("Click seal to open")]
    public Button giftSealButton;
    [Min(0)] public float closedPoseTime = .1f;
    [Header("Arrival and sealed idle (editable AnimationClips)")]
    public RectTransform presentationRoot;
    public AnimationClip arrivalClip, sealedIdleClip, openedPoseClip;
    [Header("Departure after continue (real seconds)")]
    [Min(.1f)] public float exitSeconds = 1f;
    [Min(0)] public float exitRisePixels = 900f;
    [Range(0, 1)] public float buttonFadePortion = .4f;
    public bool IsEntering { get; private set; }
    public bool IsPresenting { get; private set; }
    public bool IsReady { get; private set; }
    public bool IsWaitingForSeal { get; private set; }
    public bool IsExiting { get; private set; }
    [Tooltip("开场信支持回车继续；包含输入框的信封应关闭。")]
    public bool useContinueShortcut = true;
    public event Action Opened;
    Action completed;
    int readyFrame;
    float presentedAt;
    float exitElapsed;
    Vector2 exitStartPosition;
    Vector2 presentationRestPosition;

    void Awake()
    {
        if (presentationRoot != null) presentationRestPosition = presentationRoot.anchoredPosition;
        continueButton.onClick.AddListener(ContinueJourney);
        if(giftSealButton!=null)giftSealButton.onClick.AddListener(OpenEnvelope);
    }
    public void Present(string playerName, Action callback)
    {
        IsExiting = false;
        exitElapsed = 0;
        if (presentationRoot != null) presentationRoot.anchoredPosition = presentationRestPosition;
        completed = callback; IsPresenting = true; IsReady = false;
        recipient.text = "TO：" + playerName;
        message.text = messageTemplate.Replace("{name}", playerName);
        // Signature is authored directly on its TMP component, not runtime data.
        continueButton.interactable = false;
        if (continueGroup != null) { continueGroup.alpha = 0; continueGroup.blocksRaycasts = false; }
        IsWaitingForSeal=giftSealButton!=null;
        IsEntering = presentationRoot != null && arrivalClip != null;
        presentedAt = Time.unscaledTime;
        JourneyAudio.Play("Envelope_Arrive", this);
        if(giftSealButton!=null)giftSealButton.interactable=!IsEntering;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.speed=IsWaitingForSeal?0:1;
        float position=IsWaitingForSeal && openingClip!=null?Mathf.Clamp(closedPoseTime,0,Mathf.Max(0,openingClip.length-.001f))/Mathf.Max(.001f,openingClip.length):0;
        animator.Play(openingState, 0, position); animator.Update(0);
        SamplePresentation(IsEntering ? arrivalClip : sealedIdleClip, 0);
    }

    public void OpenEnvelope()
    {
        if(!IsPresenting || !IsWaitingForSeal || IsEntering)return;
        IsWaitingForSeal=false;
        JourneyAudio.Play("GiftSeal_Break");
        JourneyAudio.Play("Envelope_Open", this);
        SamplePresentation(openedPoseClip, 0);
        if(giftSealButton!=null)giftSealButton.interactable=false;
        animator.speed=1;
    }

    void Update()
    {
        if (IsExiting)
        {
            exitElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(exitElapsed / Mathf.Max(.01f, exitSeconds));
            if (continueGroup != null)
            {
                continueGroup.alpha = 1 - Mathf.Clamp01(t / Mathf.Max(.01f, buttonFadePortion));
                if (continueGroup.alpha <= .01f) continueGroup.blocksRaycasts = false;
            }
            if (presentationRoot != null)
            {
                float riseT = Mathf.Clamp01((t - buttonFadePortion) / Mathf.Max(.01f, 1 - buttonFadePortion));
                presentationRoot.anchoredPosition = exitStartPosition + Vector2.up * exitRisePixels * Mathf.SmoothStep(0, 1, riseT);
            }
            if (t >= 1)
            {
                var callback = completed;
                completed = null;
                IsPresenting = false;
                IsReady = false;
                IsExiting = false;
                callback?.Invoke();
            }
            return;
        }
        if (IsPresenting && IsWaitingForSeal)
        {
            float elapsed = Time.unscaledTime - presentedAt;
            if (IsEntering && elapsed >= arrivalClip.length)
            {
                IsEntering = false;
                JourneyAudio.Play("Envelope_Land");
                if (giftSealButton != null) giftSealButton.interactable = true;
            }
            SamplePresentation(IsEntering ? arrivalClip : sealedIdleClip,
                IsEntering ? elapsed : Mathf.Repeat(Mathf.Max(0, elapsed - (arrivalClip != null ? arrivalClip.length : 0)),
                    sealedIdleClip != null ? Mathf.Max(.001f, sealedIdleClip.length) : 1));
        }
        if (!IsPresenting || IsWaitingForSeal) return;
        if (!IsReady && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1)
        {
            IsReady = true; readyFrame = Time.frameCount; continueButton.interactable = true;
            JourneyAudio.Play("Letter_Pull");
            if (continueGroup != null) { continueGroup.alpha = 1; continueGroup.blocksRaycasts = true; }
            Opened?.Invoke();
        }
        if (useContinueShortcut && IsReady && Time.frameCount > readyFrame && Input.GetKeyDown(KeyCode.Return)) ContinueJourney();
    }

    public void ContinueJourney()
    {
        if (!IsPresenting || !IsReady || IsExiting) return;
        IsExiting = true;
        exitElapsed = 0;
        exitStartPosition = presentationRoot != null ? presentationRoot.anchoredPosition : Vector2.zero;
        if (continueButton != null) continueButton.interactable = false;
        if (giftSealButton != null) giftSealButton.interactable = false;
    }
    void SamplePresentation(AnimationClip clip, float seconds)
    {
        if (presentationRoot != null && clip != null) clip.SampleAnimation(presentationRoot.gameObject, seconds);
    }
    void OnDisable()
    {
        if (presentationRoot != null) presentationRoot.anchoredPosition = presentationRestPosition;
        IsPresenting = IsReady = IsWaitingForSeal = IsEntering = IsExiting = false;
        completed = null;
        if (animator != null) animator.speed = 1;
        if (continueGroup != null) continueGroup.alpha = 0;
    }
}

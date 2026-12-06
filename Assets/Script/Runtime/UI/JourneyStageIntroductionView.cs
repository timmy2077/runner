using System;
using UnityEngine;

// Plays the authored entrance animation on the stage introduction panel and hands
// control back after an editable real-time hold. Visuals stay in the prefab.
[DisallowMultipleComponent]
public sealed class JourneyStageIntroductionView : MonoBehaviour
{
    [Header("Entrance animation (authored in prefab)")]
    public Animator animator;
    public string entranceState = "StageIntroduction";
    public AnimationClip entranceClip;
    public RectTransform presentationRoot;

    [Header("Text pop-in")]
    public bool popText = true;
    [Min(.01f)] public float popSeconds = .5f;
    public AnimationCurve popScaleCurve = new AnimationCurve(
        new Keyframe(0, 0), new Keyframe(.7f, 1.12f), new Keyframe(1, 1));
    public RectTransform titleTransform, bodyTransform;

    [Header("Timing (real seconds, includes pop-in)")]
    [Tooltip("阶段介绍从出现到开始闯关的总时长（真实秒）。调大这个数可以让界面停留更久。")]
    [Min(0)] public float displaySeconds = 3.5f;
    public bool useUnscaledTime = true;

    public bool IsPresenting { get; private set; }
    public float Elapsed { get; private set; }
    Action completed;
    bool samplingClip;
    Vector3 titleBaseScale, bodyBaseScale;
    bool hasTitleBase, hasBodyBase;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        var screen = GetComponent<JourneyScreenView>();
        if (screen != null)
        {
            if (titleTransform == null && screen.title != null) titleTransform = screen.title.rectTransform;
            if (bodyTransform == null && screen.body != null) bodyTransform = screen.body.rectTransform;
        }
    }

    public void Present(Action onCompleted)
    {
        completed = onCompleted;
        IsPresenting = true;
        Elapsed = 0;
        samplingClip = false;
        hasTitleBase = titleTransform != null;
        hasBodyBase = bodyTransform != null;
        if (hasTitleBase) titleBaseScale = titleTransform.localScale;
        if (hasBodyBase) bodyBaseScale = bodyTransform.localScale;
        if (popText) ApplyPop(0);

        var controller = animator != null ? animator.runtimeAnimatorController : null;
        if (controller != null && controller.animationClips != null && controller.animationClips.Length > 0)
        {
            animator.updateMode = useUnscaledTime ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
            animator.speed = 1;
            string state = entranceState;
            if (string.IsNullOrEmpty(state) || !animator.HasState(0, Animator.StringToHash(state)))
                state = controller.animationClips[0].name;
            animator.Play(state, 0, 0);
            animator.Update(0);
        }
        else if (entranceClip != null && presentationRoot != null)
        {
            samplingClip = true;
            entranceClip.SampleAnimation(presentationRoot.gameObject, 0);
        }
    }

    void ApplyPop(float t)
    {
        float scale = popScaleCurve != null ? popScaleCurve.Evaluate(Mathf.Clamp01(t)) : 1;
        if (hasTitleBase) titleTransform.localScale = titleBaseScale * scale;
        if (hasBodyBase) bodyTransform.localScale = bodyBaseScale * scale;
    }

    void RestorePop()
    {
        if (hasTitleBase) titleTransform.localScale = titleBaseScale;
        if (hasBodyBase) bodyTransform.localScale = bodyBaseScale;
    }

    void Update()
    {
        if (!IsPresenting) return;
        Elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        if (popText) ApplyPop(Elapsed / Mathf.Max(.01f, popSeconds));
        if (samplingClip)
            entranceClip.SampleAnimation(presentationRoot.gameObject, Mathf.Min(Elapsed, Mathf.Max(0, entranceClip.length)));
        if (Elapsed >= displaySeconds) Complete();
    }

    void Complete()
    {
        if (!IsPresenting) return;
        RestorePop();
        IsPresenting = false;
        var callback = completed;
        completed = null;
        callback?.Invoke();
    }

    public void Cancel()
    {
        RestorePop();
        IsPresenting = false;
        completed = null;
        samplingClip = false;
    }

    void OnDisable() { Cancel(); }
}

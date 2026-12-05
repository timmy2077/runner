using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Plays authored Image.sprite keys. RectTransforms and artwork remain prefab-owned.
[DisallowMultipleComponent]
public sealed class JourneyBookOpening : MonoBehaviour
{
    [Header("书本节点")]
    public Image closeBook;
    public GameObject openBook;
    public GameObject bookContent;
    public Animator closeBookAnimator;

    [Header("开书播放")]
    public AnimationClip openingClip;
    public string openingState = "BookOpening";
    public bool playOnEnable = true;
    [Min(.01f)] public float playbackSpeed = 1;

    Coroutine playback;
    public bool IsOpening { get; private set; }
    public bool IsOpen { get; private set; }
    public bool HasBindings => closeBook != null && openBook != null
        && closeBookAnimator != null && closeBookAnimator.runtimeAnimatorController != null
        && openingClip != null;

    void OnEnable()
    {
        if (Application.isPlaying && playOnEnable) PlayOpening();
    }

    void OnDisable()
    {
        CancelPlayback();
        IsOpen = false;
    }

    [ContextMenu("运行中重新播放开书")]
    public void PlayOpening()
    {
        if (!Application.isPlaying || !isActiveAndEnabled) return;
        CancelPlayback();
        IsOpen = false;
        if (!HasBindings)
        {
            Debug.LogWarning("开书动画绑定不完整，直接显示展开书本。", this);
            ShowOpenBook();
            return;
        }
        openBook.SetActive(false);
        if (bookContent != null) bookContent.SetActive(false);
        closeBook.gameObject.SetActive(true);
        closeBookAnimator.enabled = true;
        // Menu and pause screens also play when gameplay time is stopped.
        closeBookAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        closeBookAnimator.speed = Mathf.Max(.01f, playbackSpeed);
        int state = Animator.StringToHash(openingState);
        if (!closeBookAnimator.HasState(0, state))
        {
            Debug.LogWarning("开书 Animator 未找到状态：" + openingState, this);
            ShowOpenBook();
            return;
        }
        IsOpening = true;
        JourneyAudio.Play("Book_Open", this);
        closeBookAnimator.Play(state, 0, 0);
        closeBookAnimator.Update(0);
        playback = StartCoroutine(WaitForOpening());
    }

    IEnumerator WaitForOpening()
    {
        // Allow the final sprite to render before handing over to OpenBook.
        yield return null;
        while (closeBookAnimator != null && closeBookAnimator.isActiveAndEnabled
            && closeBookAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1)
            yield return null;
        playback = null;
        ShowOpenBook();
    }

    void ShowOpenBook()
    {
        IsOpening = false;
        IsOpen = true;
        if (openBook != null) openBook.SetActive(true);
        if (bookContent != null) bookContent.SetActive(true);
        if (closeBook != null) closeBook.gameObject.SetActive(false);
    }

    void CancelPlayback()
    {
        JourneyAudio.Stop("Book_Open", this);
        if (playback != null) StopCoroutine(playback);
        playback = null;
        IsOpening = false;
    }
}

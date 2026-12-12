using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Authored animation sequence. A native horizontal ScrollRect scrubs its playhead.
[DisallowMultipleComponent]
public sealed class JourneyFirstIntroductionView : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    [Serializable]
    public sealed class Reveal
    {
        public CanvasGroup group;
        [Min(0)] public float appearAt;
        [Min(.01f)] public float fadeIn = 1.1f;
        [Min(0)] public float disappearAt;
        [Min(.01f)] public float fadeOut = .9f;
    }

    [Header("Session")]
    public bool playOnEveryNewLife;
    public bool autoPlayOnOpen = true;
    [Header("Original animation (real seconds)")]
    [Min(1)] public float duration = 15;
    public RectTransform scrollTrack;
    public RectTransform scrollStart;
    public RectTransform scrollEnd;
    public AnimationCurve scrollProgress = AnimationCurve.EaseInOut(2, 0, 13, 1);
    public CanvasGroup whiteVeil;
    public AnimationCurve whiteOpacity = new AnimationCurve(new Keyframe(0,1),new Keyframe(2.2f,0),new Keyframe(12.5f,0),new Keyframe(14,.96f));
    public Reveal[] reveals = new Reveal[0];
    public CanvasGroup endCard;
    [Min(0)] public float endCardAt = 13;
    [Min(.01f)] public float endCardFade = 1.2f;
    [Tooltip("Continue to the naming screen at the former title-card cue.")]
    public bool continueAtEndCard;
    [Min(0)] public float enterAt = 15;
    public CanvasGroup enterGroup;
    [Header("Horizontal playback controls")]
    public ScrollRect horizontalScroll;
    public CanvasGroup playbackControls;
    public Button previousButton;
    public Button nextButton;
    public Button playbackButton;
    public TMPro.TextMeshProUGUI playbackCaption;
    public Button skipButton;
    public Button enterButton;
    [Min(.1f)] public float seekSeconds = 2;
    public bool keyboardNavigation = true;
    [Min(.1f)] public float controlsHoldSeconds = 2.5f;
    [Min(0)] public float resumeAfterDragSeconds = 1;
    public bool alwaysShowNavigation;
    [HideInInspector] public bool animationConfigured;
    [HideInInspector] public bool goldenNavigationConfigured;

    public bool IsPresenting { get; private set; }
    public bool IsAutoPlaying { get; private set; }
    public float Elapsed { get; private set; }
    public float Duration => Mathf.Max(1,duration);
    public float BrowseProgress => Elapsed / Duration;
    public bool CanEnter => IsPresenting && Elapsed >= Mathf.Min(enterAt,Duration);
    Action completed;
    bool syncing, userPaused, resumeOnClick;
    float resumeAt = float.PositiveInfinity;
    float controlsUntil;

    void Awake()
    {
        if(skipButton!=null)skipButton.onClick.AddListener(Skip);
        if(enterButton!=null)enterButton.onClick.AddListener(ContinueJourney);
        if(previousButton!=null)previousButton.onClick.AddListener(Previous);
        if(nextButton!=null)nextButton.onClick.AddListener(Next);
        if(playbackButton!=null)playbackButton.onClick.AddListener(TogglePlayback);
        if(horizontalScroll!=null)horizontalScroll.onValueChanged.AddListener(OnTimelineDragged);
    }

    public void Play(Action onCompleted)
    {
        resumeAt = float.PositiveInfinity;
        completed=onCompleted;IsPresenting=true;IsAutoPlaying=autoPlayOnOpen;
        userPaused=false;controlsUntil=0;
        Canvas.ForceUpdateCanvases();
        ApplyTime(0,true);RefreshControlsVisibility();
    }

    void Update()
    {
        if(!IsPresenting)return;
        if (Time.unscaledTime >= resumeAt)
            ResumePlayback();
        if(IsAutoPlaying)
        {
            ApplyTime(Elapsed+Time.unscaledDeltaTime,true);
            if(!IsPresenting)return;
            if(Elapsed>=Duration)IsAutoPlaying=false;
        }
        if(keyboardNavigation)
        {
            if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A))Previous();
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D))Next();
            if(Input.GetKeyDown(KeyCode.Space))TogglePlayback();
        }
        RefreshControlsVisibility();
    }

    public void OnPointerDown(PointerEventData data)
    {
        if(data.button!=PointerEventData.InputButton.Left || !IsPresenting)return;
        resumeOnClick=!IsAutoPlaying;PausePlayback();
    }

    internal void BeginTimelineDrag()
    {
        resumeOnClick = false;
        PausePlayback();
    }

    internal void EndTimelineDrag()
    {
        if (!IsPresenting) return;
        horizontalScroll.StopMovement();
        resumeAt = Time.unscaledTime + Mathf.Max(0, resumeAfterDragSeconds);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if(data.button==PointerEventData.InputButton.Left && resumeOnClick)ResumePlayback();
    }

    void OnTimelineDragged(Vector2 ignored)
    {
        if(syncing || !IsPresenting || horizontalScroll==null)return;
        float progress=Mathf.Clamp01(horizontalScroll.horizontalNormalizedPosition);
        // ScrollRect notifies in LateUpdate as well as during user input.
        if(Mathf.Abs(progress-BrowseProgress)<.00005f)return;
        IsAutoPlaying=false;userPaused=true;ShowControls();
        ApplyTime(progress*Duration,false);
    }

    public void SetBrowseProgress(float progress)
    {
        resumeAt = float.PositiveInfinity;
        IsAutoPlaying=false;userPaused=true;ShowControls();
        ApplyTime(Mathf.Clamp01(progress)*Duration,true);
    }

    // Deterministic sampling for authoring/QA; hides controls to match the original movie.
    public void Sample(float seconds)
    {
        resumeAt = float.PositiveInfinity;
        IsAutoPlaying=false;userPaused=false;controlsUntil=0;
        ApplyTime(seconds,true);RefreshControlsVisibility();
    }

    void ApplyTime(float seconds,bool syncScroll)
    {
        Elapsed=Mathf.Clamp(seconds,0,Duration);
        if(syncScroll && horizontalScroll!=null)
        {
            syncing=true;
            try
            {
                horizontalScroll.StopMovement();
                horizontalScroll.horizontalNormalizedPosition=BrowseProgress;
            }
            finally{syncing=false;}
        }
        if(scrollTrack!=null && scrollStart!=null && scrollEnd!=null)
        {
            var parent=scrollTrack.parent;
            scrollTrack.localPosition=Vector3.LerpUnclamped(parent.InverseTransformPoint(scrollStart.position),
                parent.InverseTransformPoint(scrollEnd.position),Mathf.Clamp01(scrollProgress.Evaluate(Elapsed)));
        }
        if(whiteVeil!=null)whiteVeil.alpha=Mathf.Clamp01(whiteOpacity.Evaluate(Elapsed));
        foreach(var reveal in reveals)
            if(reveal!=null && reveal.group!=null)
                reveal.group.alpha=Fade(Elapsed,reveal.appearAt,reveal.fadeIn)*(1-Fade(Elapsed,reveal.disappearAt,reveal.fadeOut));
        if(endCard!=null)endCard.alpha=Fade(Elapsed,endCardAt,endCardFade);
        bool ready=Elapsed>=Mathf.Min(enterAt,Duration);
        if(enterGroup!=null)
        {
            enterGroup.alpha=ready?1:0;enterGroup.interactable=enterGroup.blocksRaycasts=ready;
        }
        if(enterButton!=null)enterButton.interactable=CanEnter;
        if(skipButton!=null)skipButton.gameObject.SetActive(!ready);
        if(previousButton!=null)previousButton.interactable=Elapsed>.01f;
        if(nextButton!=null)nextButton.interactable=Elapsed<Duration-.01f;
        if(continueAtEndCard && IsPresenting && Elapsed>=Mathf.Min(endCardAt,Duration))Complete();
    }

    static float Fade(float now,float at,float seconds)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((now-at)/Mathf.Max(.01f,seconds)));
    public void Previous()=>SetBrowseProgress((Elapsed-seekSeconds)/Duration);
    public void Next()=>SetBrowseProgress((Elapsed+seekSeconds)/Duration);
    public void PausePlayback()
    {
        if(!IsPresenting)return;
        resumeAt = float.PositiveInfinity;
        IsAutoPlaying=false;userPaused=true;
        if(horizontalScroll!=null)horizontalScroll.StopMovement();
        ShowControls();RefreshControlsVisibility();
    }
    public void ResumePlayback()
    {
        if(!IsPresenting)return;
        resumeAt = float.PositiveInfinity;
        if(Elapsed>=Duration)ApplyTime(0,true);
        IsAutoPlaying=true;userPaused=false;ShowControls();RefreshControlsVisibility();
    }
    public void TogglePlayback(){if(IsAutoPlaying)PausePlayback();else ResumePlayback();}
    void ShowControls()=>controlsUntil=Time.unscaledTime+controlsHoldSeconds;
    void RefreshControlsVisibility()
    {
        if(playbackControls!=null)
        {
            playbackControls.alpha=alwaysShowNavigation?(CanEnter?0:1):(userPaused?1:Mathf.Clamp01((controlsUntil-Time.unscaledTime)/.35f));
            playbackControls.blocksRaycasts=playbackControls.interactable=playbackControls.alpha>.05f;
        }
        if(playbackCaption!=null)playbackCaption.text=IsAutoPlaying?"暂停":"播放";
    }

    public void Skip(){if(IsPresenting)Complete();}
    public void ContinueJourney(){if(CanEnter)Complete();}
    void Complete()
    {
        if(!IsPresenting)return;
        IsPresenting=IsAutoPlaying=false;var callback=completed;completed=null;callback?.Invoke();
    }
    void OnDisable()
    {
        resumeAt = float.PositiveInfinity;
        IsPresenting=IsAutoPlaying=false;completed=null;userPaused=false;
        if(horizontalScroll!=null)horizontalScroll.StopMovement();
    }
}


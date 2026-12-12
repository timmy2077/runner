using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Retired EndingPanel / ChoiceHistoryPanel / FlashcardCollection values stay reserved
// so deleting their prefabs cannot renumber surviving serialized screen bindings.
public enum JourneyScreenId
{
    MainMenu, SettingsPanel, StageIntroduction, GameHUD, PausePanel, ResumeCountdown,
    DeathPanel, StageTransition, EndingPanel, ChoiceHistoryPanel = 10, LoadingPanel,
    FlashcardCollection, FirstJourneyIntroduction, NamingPanel, WelcomeLetterPanel
}

public enum JourneyUIAction
{
    StartJourney, Collection, Settings, Quit, Back, RestartStage, ReturnToMenu, Pause, Resume,
    History = 10, NextStage, Previous, Next, Stop, Jump, Sprint, Slide, SwitchLane,
    About, ToggleSound, CloseAbout
}

// Layout and appearance are authored in the prefab. Controllers only bind actions and data.
[DisallowMultipleComponent]
public sealed class JourneyScreenView : MonoBehaviour
{
    [Serializable]
    public sealed class ActionBinding
    {
        public JourneyUIAction action;
        public Button button;
        public Text caption;
        public JourneyHoldButton hold;
    }

    public JourneyScreenId screen;
    [Tooltip("场景内仅供编辑预览的界面，运行时自动隐藏；正式界面由 JourneyUI 加载。")]
    public bool scenePreviewOnly;
    public Canvas canvas;
    public RectTransform safeArea;
    public RectTransform content;
    public Text title;
    public Text body;
    public ScrollRect bodyScroll;
    public ActionBinding[] actions = new ActionBinding[0];
    public Slider volume;
    public Text countdown;
    [Header("HUD data bindings")]
    public Text stage;
    public Text progress;
    public Image progressFill;
    public Text notification;
    public Text hazard;
    public Text demon;
    public Image fearShade;
    public GameObject touchControls;

    [Header("Main menu optional bindings")]
    public Image soundIcon;
    public Sprite soundOnSprite;
    public Sprite soundOffSprite;
    public GameObject aboutPanel;

    void Awake()
    {
        if (scenePreviewOnly && Application.IsPlaying(gameObject)) gameObject.SetActive(false);
    }

    public ActionBinding Find(JourneyUIAction action) => Array.Find(actions, item => item != null && item.action == action);
}

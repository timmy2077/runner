using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Serialized prefab bindings. Layout and styling belong to the prefab, not the controller.
[DisallowMultipleComponent]
public sealed class JourneyEventPanelView : MonoBehaviour
{
    [Serializable]
    public sealed class Choice
    {
        public Button button;
        public Text title;
        public Image artwork;
        public Sprite defaultArtwork;
        public Text answer;
        public Text effect;
        public ScrollRect scroll;
        public Outline selectedOutline;
        public GameObject selectedMark;
    }

    [Header("画布与安全区（布局在子节点编辑）")]
    public Canvas canvas;
    public Image backdrop;
    public RectTransform safeArea;
    public RectTransform content;
    [Header("三选一页面")]
    public GameObject choicePage;
    public Text eventTitle;
    public Text prompt;
    public Choice[] choices = new Choice[3];
    public Text selection;
    public Button confirm;
    public Text confirmCaption;
    public Button leave;
    public Text leaveCaption;
    public Text keyboardHint;
    [Header("确认结果页面")]
    public GameObject resultPage;
    public Text resultTitle;
    public Text resultPrompt;
    public Image resultArtwork;
    public Text resultText;
    public ScrollRect resultScroll;
    public Button continueButton;
    public Text continueCaption;
    public Button resultLeave;
    public Text resultLeaveCaption;
    [Header("内容显示选项")]
    public Color numberColor = new Color(.157f, .482f, .169f);
    [Tooltip("走向卡片使用 JourneyRouteSettings 的角色图；关闭后始终使用各卡片 Image 的默认配图。")]
    public bool useRouteArtwork = true;
    [Tooltip("默认关闭：字体、字号、底色在预制体中直接编辑。开启后沿用 LifeEventSettings 的全局字体、效果字号和暗幕透明度。")]
    public bool useSettingsAppearance;
    [Header("时期卡框（仅顶部配色不同）")]
    public Sprite childhoodFrame, adolescenceFrame, youngAdultFrame, middleAgeFrame;
    [Header("抉择图标与选中反馈")]
    public Sprite protectionIcon, observationIcon, recoveryIcon;
    [Min(1)] public float selectedScale = 1.05f;
    public Color childhoodSelection = new Color32(212, 181, 54, 255);
    public Color adolescenceSelection = new Color32(50, 100, 160, 255);
    public Color youngAdultSelection = new Color32(64, 96, 64, 255);
    public Color middleAgeSelection = new Color32(120, 64, 40, 255);

    public Sprite IconForBenefit(LifeBenefit benefit)
    {
        switch (benefit)
        {
            case LifeBenefit.Protection: return protectionIcon;
            case LifeBenefit.EarlierWarning: return observationIcon;
            case LifeBenefit.RecoveryGrace: return recoveryIcon;
            default: return null;
        }
    }

    public Color SelectionColor(LifeStage stage)
    {
        switch (stage)
        {
            case LifeStage.Childhood: return childhoodSelection;
            case LifeStage.Adolescence: return adolescenceSelection;
            case LifeStage.YoungAdult: return youngAdultSelection;
            case LifeStage.MiddleAge: return middleAgeSelection;
            default: return numberColor;
        }
    }

    public Sprite FrameForStage(LifeStage stage)
    {
        switch(stage)
        {
            case LifeStage.Childhood: return childhoodFrame;
            case LifeStage.Adolescence: return adolescenceFrame;
            case LifeStage.YoungAdult: return youngAdultFrame;
            case LifeStage.MiddleAge: return middleAgeFrame;
            default: return null;
        }
    }

    public bool HasBindings => canvas != null && backdrop != null && safeArea != null && content != null
        && choicePage != null && prompt != null && choices != null && choices.Length == 3
        && Array.TrueForAll(choices, c => c != null && c.button != null && c.title != null && c.artwork != null
            && c.effect != null && c.selectedOutline != null)
        && selection != null && confirm != null;

    public bool HasResultPage => resultPage != null && resultTitle != null && resultPrompt != null
        && resultArtwork != null && resultText != null && resultScroll != null && continueButton != null;
}

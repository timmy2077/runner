using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Stage data and click event only. The button's editable artwork/layout lives in GameHUD.prefab.
[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class JourneyStageSkillButtonView : MonoBehaviour
{
    public Image icon;
    [Header("时期代表物（幼年、童年、少年、青年、中年、老年）")]
    public Sprite[] stageIcons = new Sprite[6];
    [Tooltip("在 Inspector 绑定实际技能效果；不默认复用跳跃或滑铲操作。")]
    public UnityEvent onSkillClicked = new UnityEvent();
    [Header("冷却（秒）")]
    [Min(0)] public float cooldownSeconds = 5f;
    public Image cooldownFill;
    public TextMeshProUGUI cooldownText;
    public float RemainingCooldown => remainingCooldown;
    Button button;
    int appliedStage = -1;
    JourneyRunState owner;
    float remainingCooldown;
    float activeCooldown;

    void OnEnable()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(UseSkill);
        Refresh();
    }

    void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(UseSkill);
    }

    void Update()
    {
        var session = LifeJourneySession.Instance;
        if (session != null && session.IsPlaying && !session.IsStageExiting
            && session.UI != null && !session.UI.IsShowingDialog)
            remainingCooldown = Mathf.Max(0, remainingCooldown - Time.deltaTime);
        Refresh();
    }

    public void Refresh()
    {
        var session = LifeJourneySession.Instance;
        if (session == null) return; // Keep the authored preview while editing the prefab.
        int stage = session.StageIndex;
        if (owner != session.Run || stage != appliedStage)
        {
            owner = session.Run;
            appliedStage = stage;
            ResetCooldown();
            if (icon != null && stageIcons != null && stage >= 0 && stage < stageIcons.Length && stageIcons[stage] != null)
                icon.sprite = stageIcons[stage];
        }
        if (button != null) button.interactable = remainingCooldown <= 0 && CanUse(session);
        bool cooling = remainingCooldown > 0;
        if (cooldownFill != null)
        {
            cooldownFill.gameObject.SetActive(cooling);
            cooldownFill.fillAmount = activeCooldown > 0 ? Mathf.Clamp01(remainingCooldown / activeCooldown) : 0;
        }
        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(cooling);
            if (cooling) cooldownText.text = Mathf.CeilToInt(remainingCooldown).ToString();
        }
    }

    bool CanUse(LifeJourneySession session)
    {
        if (session == null || !session.IsPlaying || session.IsStageExiting || session.UI == null || session.UI.IsShowingDialog)
            return false;
        var tutorial = GetComponentInParent<JourneyControlTutorialView>();
        return tutorial == null || tutorial.CurrentStep == JourneyTutorialAction.None;
    }

    public void UseSkill()
    {
        if (remainingCooldown > 0 || !CanUse(LifeJourneySession.Instance)) return;
        StartCooldown();
        onSkillClicked.Invoke();
    }

    public void StartCooldown()
    {
        activeCooldown = Mathf.Max(0, cooldownSeconds);
        remainingCooldown = activeCooldown;
        Refresh();
    }

    public void ResetCooldown()
    {
        remainingCooldown = 0;
    }
}

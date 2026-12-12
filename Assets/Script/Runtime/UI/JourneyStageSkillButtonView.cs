using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Route skill damages the active Boss; editable artwork/layout lives in GameHUD.prefab.
[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class JourneyStageSkillButtonView : MonoBehaviour
{
    public Image icon;
    [Tooltip("成功命中Boss并进入冷却后触发的额外反馈；默认伤害由玩家攻击逻辑处理，无需重复绑定扣血。")]
    public UnityEvent onSkillClicked = new UnityEvent();
    [Header("冷却（秒）")]
    [Min(0)] public float cooldownSeconds = 5f;
    public Image cooldownFill;
    public TextMeshProUGUI cooldownText;
    public float RemainingCooldown => remainingCooldown;
    public bool HasSelectedRoute => SelectedRoute(LifeJourneySession.Instance) != null;
    Button button;
    int appliedStage = -1;
    JourneyRunState owner;
    JourneyRouteDefinition appliedRoute;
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
        TryBeginSkillTutorial(session);
        if (session != null && session.IsPlaying && !session.IsStageExiting
            && session.UI != null && !session.UI.IsShowingDialog)
            remainingCooldown = Mathf.Max(0, remainingCooldown - Time.deltaTime);
        Refresh();
    }

    public void Refresh()
    {
        var session = LifeJourneySession.Instance;
        if (session == null) return; // Keep the authored preview while editing the prefab.
        if (button == null) button = GetComponent<Button>();
        int stage = session.StageIndex;
        var route = SelectedRoute(session);
        if (owner != session.Run || stage != appliedStage || route != appliedRoute)
        {
            owner = session.Run;
            appliedStage = stage;
            appliedRoute = route;
            ResetCooldown();
        }
        var weapon = route != null && route.collectionCard != null ? route.collectionCard.itemIcon : null;
        if (icon != null)
        {
            icon.sprite = weapon != null && weapon.enabled ? weapon.sprite : null;
            icon.enabled = icon.sprite != null;
        }
        // JourneyUI refreshes this component even while its authored node is inactive.
        // A collected card does not constitute a selected route.
        bool visible = route != null && session.UI != null && session.UI.IsBossControlMode;
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        button.interactable = remainingCooldown <= 0 && CanUse(session);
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
        if (!isActiveAndEnabled || SelectedRoute(session) == null) return false;
        var player = PlayerController.Instance;
        if (player == null || !player.CanAttackBoss) return false;
        var tutorial = GetComponentInParent<JourneyControlTutorialView>();
        if (tutorial != null && tutorial.CurrentStep != JourneyTutorialAction.None
            && tutorial.CurrentStep != JourneyTutorialAction.Skill) return false;
        return session.Profile.stage != LifeStage.Childhood || JourneyControlTutorial.Allows(JourneyTutorialAction.Skill);
    }

    void TryBeginSkillTutorial(LifeJourneySession session)
    {
        if (session == null || session.Profile.stage != LifeStage.Childhood || !session.IsPlaying || session.IsStageExiting
            || session.UI == null || session.UI.IsShowingDialog || remainingCooldown > 0 || SelectedRoute(session) == null
            || JourneyControlTutorial.DebugBypassActive || JourneyControlTutorial.IsUnlocked(JourneyTutorialAction.Skill)) return;
        var player = PlayerController.Instance;
        if (player != null && player.CanAttackBoss)
            session.UI.ControlTutorial?.Begin(JourneyTutorialAction.Skill, true);
    }

    public void UseSkill()
    {
        Refresh();
        if (remainingCooldown > 0 || !CanUse(LifeJourneySession.Instance)) return;
        if (!PlayerController.Instance.TryAttackBoss()) return;
        JourneyControlTutorial.ReportPerformed(JourneyTutorialAction.Skill);
        StartCooldown();
        onSkillClicked.Invoke();
    }

    public void StartCooldown()
    {
        Refresh();
        if (SelectedRoute(LifeJourneySession.Instance) == null) return;
        activeCooldown = Mathf.Max(0, cooldownSeconds);
        remainingCooldown = activeCooldown;
        Refresh();
    }

    public void ResetCooldown()
    {
        remainingCooldown = 0;
    }

    static JourneyRouteDefinition SelectedRoute(LifeJourneySession session)
    {
        if (session == null || session.Run == null || !session.IsStageScene) return null;
        var route = session.Events != null && session.Events.Routes != null ? session.Events.Routes.CurrentRoute : null;
        return route != null && (int)route.stage == session.StageIndex ? route : null;
    }
}

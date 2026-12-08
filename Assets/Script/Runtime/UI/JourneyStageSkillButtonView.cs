using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Route data and click event only. The editable artwork/layout lives in GameHUD.prefab.
[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class JourneyStageSkillButtonView : MonoBehaviour
{
    public Image icon;
    [Tooltip("在 Inspector 绑定实际技能效果；不默认复用跳跃或滑铲操作。")]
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
        // A collected card or F8 skill unlock does not constitute a selected route.
        if (gameObject.activeSelf != (route != null)) gameObject.SetActive(route != null);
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
        var tutorial = GetComponentInParent<JourneyControlTutorialView>();
        return tutorial == null || tutorial.CurrentStep == JourneyTutorialAction.None;
    }

    public void UseSkill()
    {
        Refresh();
        if (remainingCooldown > 0 || !CanUse(LifeJourneySession.Instance)) return;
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

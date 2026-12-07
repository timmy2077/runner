using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Only changes live data and the route marker; all layout/art is authored in GameHUD.prefab.
[DisallowMultipleComponent]
public sealed class JourneyLevelHUDView : MonoBehaviour
{
    [System.Serializable]
    public sealed class RouteTheme
    {
        public Color background;
        public Color scenery;
    }
    public TextMeshProUGUI remainingProgress, playerName, playerStatus, bossName, bossStatus;
    public Image playerPortrait, bossPortrait, routePortrait, playerProgress, bossProgress;
    public JourneyHealthBarView bossHealthBar;
    public RectTransform routeMarker, routeStart, routeEnd;
    public Image[] routeNodes;
    public Sprite[] stagePortraits = new Sprite[6];
    public Sprite[] playerCardPortraits = new Sprite[6];
    public Sprite[] bossPortraits = new Sprite[6];
    public Sprite fallbackBoss;
    [Tooltip("可编辑的 Boss 血量框；仅在实际 Boss 已生成且配置血量时显示。")]
    public GameObject bossCard;
    public TextMeshProUGUI playerLevel, bossLevel, playerResource, bossResource;
    public Color reachedColor = new Color32(242,181,92,255), pendingColor = new Color32(255,244,212,255);
    [Header("路线时期配色（深色底／浅色城市）")]
    public Image routeBackground, routeScenery;
    public RouteTheme[] routeThemes = new RouteTheme[6];
    int appliedRouteStage = -1;

    // Stage data only. Preserve authored geometry and allow Inspector edits between stage changes.
    void ApplyRouteStage(int stage)
    {
        if(appliedRouteStage==stage)return;
        appliedRouteStage=stage;
        if(routePortrait!=null && stagePortraits!=null && stage<stagePortraits.Length && stagePortraits[stage]!=null)
            routePortrait.sprite=stagePortraits[stage];
        if(routeThemes==null || stage>=routeThemes.Length || routeThemes[stage]==null)return;
        var theme=routeThemes[stage];
        if(routeBackground!=null)routeBackground.color=theme.background;
        if(routeScenery!=null)routeScenery.color=theme.scenery;
    }

    public void Refresh(LifeJourneySession session)
    {
        if (session == null || session.Profile == null) return;
        int stage = Mathf.Clamp(session.StageIndex,0,5);
        ApplyRouteStage(stage);
        float progress = Mathf.Clamp01(session.Progress);
        if(remainingProgress!=null)remainingProgress.text = "剩余进度 " + Mathf.CeilToInt((1-progress)*100) + "%";
        if(playerName!=null)playerName.text = string.IsNullOrWhiteSpace(session.Run?.playerName) ? session.Profile.title : session.Run.playerName;
        var player = PlayerController.Instance;
        int health = player!=null ? player.CurrentHealth : 0;
        int maximum = player!=null ? player.MaxHealth : 1;
        if(playerStatus!=null)playerStatus.text = health + "/" + maximum;
        if(playerProgress!=null)playerProgress.fillAmount = maximum>0 ? (float)health/maximum : 0;
        if(playerResource!=null)playerResource.text=player!=null ? player.energy.ToString() : "0";
        if(playerLevel!=null)playerLevel.text="lv."+(stage+1);
        if(stage<stagePortraits.Length && stagePortraits[stage]!=null) {
            if(playerPortrait!=null)playerPortrait.sprite = stage<playerCardPortraits.Length && playerCardPortraits[stage]!=null ? playerCardPortraits[stage] : stagePortraits[stage];
        }
        if(routeMarker!=null && routeStart!=null && routeEnd!=null)
        {
            // Endpoints define horizontal progress, not the portrait's authored height.
            var target = Vector3.Lerp(routeStart.position,routeEnd.position,progress);
            if (routeMarker.parent != null) target = routeMarker.parent.InverseTransformPoint(target);
            var position = routeMarker.localPosition;
            position.x = target.x;
            routeMarker.localPosition = position;
        }
        for(int i=0;routeNodes!=null && i<routeNodes.Length;i++)
            if(routeNodes[i]!=null)routeNodes[i].color = progress >= (float)i/Mathf.Max(1,routeNodes.Length-1) ? reachedColor : pendingColor;

        var definition = session.Settings.demonSettings.Find(session.Profile.demon);
        var actor = session.Boss != null ? session.Boss.Actor : null;
        bool hasBossHealth = actor != null && actor.IsConfigured;
        if(bossCard!=null && bossCard.activeSelf!=hasBossHealth)bossCard.SetActive(hasBossHealth);
        Sprite portrait = actor?.CurrentForm?.sprite;
        if(portrait==null)portrait = stage<bossPortraits.Length ? bossPortraits[stage] : null;
        if(portrait==null)portrait=definition?.boss?.forms != null && definition.boss.forms.Length>0 ? definition.boss.forms[0].sprite : null;
        if(bossPortrait!=null)bossPortrait.sprite = portrait ?? definition?.sprite ?? fallbackBoss;
        if(bossName!=null)bossName.text = definition?.title ?? "本关无心魔";
        if(bossLevel!=null)bossLevel.text=definition!=null ? "lv."+(actor!=null ? actor.FormIndex+1 : 1) : "—";
        if(bossResource!=null)bossResource.text=actor!=null && actor.IsConfigured ? actor.Health.ToString() : "—";
        if(actor!=null && actor.IsConfigured) {
            if(bossStatus!=null)bossStatus.text = actor.Health + "/" + actor.MaxHealth;
            if(bossHealthBar!=null)bossHealthBar.SetHealth(actor.Health, actor.MaxHealth);
            else if(bossProgress!=null)bossProgress.fillAmount = actor.MaxHealth>0 ? (float)actor.Health/actor.MaxHealth : 0;
        } else {
            bool present = session.Encounter != null && session.Encounter.IsPresent;
            if(bossStatus!=null)bossStatus.text = definition==null ? "安心向前" : session.EncounterResolved ? "已通过" : present ? "遭遇中" : "尚未登场";
            if(bossHealthBar!=null)bossHealthBar.SetHealth(0, 1);
            else if(bossProgress!=null)bossProgress.fillAmount = definition!=null && (session.EncounterResolved || present) ? 1 : 0;
        }
    }
}

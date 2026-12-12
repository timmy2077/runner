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
    [Tooltip("Boss 预警路程分界。位置、尺寸和高度在预制体编辑，运行时保留摆放。")]
    public Image routeBossIcon;
    public Image[] routeNodes;
    public Sprite[] stagePortraits = new Sprite[6];
    public Sprite[] playerCardPortraits = new Sprite[6];
    public Sprite[] bossPortraits = new Sprite[6];
    [Tooltip("少年期 Boss 专用朝左龙头头像，与战斗中的完整龙身图片分开编辑。提示：HUD头像节点不应镜像。 ")]
    public Sprite paperDragonHeadPortrait;
    [Tooltip("青年期 Boss 专用白边路牌头部头像，不随战斗形态替换为全身图。 ")]
    public Sprite signGiantHeadPortrait;
    [Tooltip("青年期暴走形态专用头像；为空时沿用普通路牌头像。 ")]
    public Sprite signGiantRageHeadPortrait;
    public Sprite fallbackBoss;
    Vector2 appliedBossPortraitOffset;
    float appliedBossPortraitScale = 1;
    [Tooltip("可编辑的 Boss 血量框；仅在实际 Boss 已生成且配置血量时显示。")]
    public GameObject bossCard;
    public TextMeshProUGUI playerLevel, bossLevel, playerResource, bossResource;
    public Color reachedColor = new Color32(242,181,92,255), pendingColor = new Color32(255,244,212,255);
    [Header("路线时期配色（深色底／浅色城市）")]
    public Image routeBackground, routeScenery;
    public RouteTheme[] routeThemes = new RouteTheme[6];
    int appliedRouteStage = -1;
    LifeCourseGenerator distanceCourse;
    float exitRunDistance;

    float RouteDistanceProgress(LifeJourneySession session)
    {
        var course = session.Course;
        if (course == null) { if(routeBossIcon!=null)routeBossIcon.enabled=false; return 0; }
        if (session.Profile.stage == LifeStage.OldAge)
        {
            if (routeBossIcon != null) routeBossIcon.enabled = false;
            return session.OldAgeRouteProgress;
        }
        if (distanceCourse != course)
        {
            distanceCourse = course;
            exitRunDistance = session.ScreenExitRunDistance;
        }
        // Camera setup may follow the first HUD refresh; wait for a real distance.
        if (exitRunDistance <= 0) exitRunDistance = session.ScreenExitRunDistance;
        if (session.IsStageExiting) exitRunDistance = session.StageExitDistance;
        bool hasBoss = session.Encounter != null && session.Encounter.Definition != null;
        // The approach ends when the Boss warning starts, before the actor reveal.
        float approach = hasBoss ? course.OrdinaryRunDistance : course.TotalDistance;
        approach = Mathf.Max(.01f, approach);
        if (routeBossIcon != null)
            routeBossIcon.enabled = hasBoss;
        if (session.HasPlayerExitedScreen) return 1;
        float bossPosition = hasBoss && routeBossIcon != null && routeStart != null && routeEnd != null
            ? Mathf.Clamp(Mathf.InverseLerp(routeStart.position.x, routeEnd.position.x,
                routeBossIcon.rectTransform.position.x), .01f, .99f) : .925f;
        float travelled = Mathf.Min(course.TravelledDistance, approach);
        float exitProgress = session.IsStageExiting && PlayerController.Instance != null
            ? Mathf.Clamp01((PlayerController.Instance.transform.position.x-session.StageExitStartX) / Mathf.Max(.01f, exitRunDistance)) : 0;
        if (hasBoss)
            return session.IsStageExiting ? Mathf.Lerp(bossPosition, 1, exitProgress)
                : Mathf.Clamp01(travelled / approach) * bossPosition;
        // Peaceful stages already have an authored finish (including any extended
        // platform descent). Do not append a camera-distance estimate from spawn:
        // it is an exit presentation, not another section of this course.
        return Mathf.Clamp01(travelled / approach);
    }

    void SetRoutePosition(RectTransform marker, float progress)
    {
        if(marker==null || routeStart==null || routeEnd==null)return;
        var target = Vector3.Lerp(routeStart.position,routeEnd.position,progress);
        if(marker.parent!=null)target=marker.parent.InverseTransformPoint(target);
        var position=marker.localPosition;position.x=target.x;marker.localPosition=position;
    }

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
        float progress = RouteDistanceProgress(session);
        if(remainingProgress!=null)remainingProgress.text = "剩余路程 " + Mathf.CeilToInt(Mathf.Max(0, (1-progress)*100 - .0001f)) + "%";
        if(playerName!=null)playerName.text = string.IsNullOrWhiteSpace(session.Run?.playerName) ? session.Profile.title : session.Run.playerName;
        var player = PlayerController.Instance;
        int health = player!=null ? player.CurrentHealth : 0;
        int maximum = player!=null ? player.MaxHealth : 1;
        if(playerStatus!=null)playerStatus.text = health + "/" + maximum;
        if(playerProgress!=null)playerProgress.fillAmount = maximum>0 ? (float)health/maximum : 0;
        if(playerResource!=null)playerResource.text=(session.Events != null && session.Events.Routes != null ? session.Events.Routes.ProtectionCharges : 0).ToString();
        if(playerLevel!=null)playerLevel.text="lv."+(stage+1);
        if(stage<stagePortraits.Length && stagePortraits[stage]!=null) {
            if(playerPortrait!=null)playerPortrait.sprite = stage<playerCardPortraits.Length && playerCardPortraits[stage]!=null ? playerCardPortraits[stage] : stagePortraits[stage];
        }
        SetRoutePosition(routeMarker,progress);
        for(int i=0;routeNodes!=null && i<routeNodes.Length;i++)
            if(routeNodes[i]!=null)routeNodes[i].color = progress >= (float)i/Mathf.Max(1,routeNodes.Length-1) ? reachedColor : pendingColor;

        var definition = session.Settings.demonSettings.Find(session.Profile.demon);
        var actor = session.Boss != null ? session.Boss.Actor : null;
        bool hasBossHealth = actor != null && actor.IsConfigured;
        if(bossCard!=null && bossCard.activeSelf!=hasBossHealth)bossCard.SetActive(hasBossHealth);
        Sprite portrait = actor?.CurrentForm?.hudPortrait;
        bool hasFormPortrait = portrait != null;
        if(portrait==null)portrait = actor?.CurrentForm?.sprite;
        if(portrait==null)portrait = stage<bossPortraits.Length ? bossPortraits[stage] : null;
        if(portrait==null)portrait=definition?.boss?.forms != null && definition.boss.forms.Length>0 ? definition.boss.forms[0].sprite : null;
        if (!hasFormPortrait && stage == 2 && actor != null && actor.FormIndex > 0 && paperDragonHeadPortrait != null) portrait = paperDragonHeadPortrait;
        if (!hasFormPortrait && stage == 3)
        {
            if (actor != null && actor.FormIndex > 0 && signGiantRageHeadPortrait != null)
                portrait = signGiantRageHeadPortrait;
            else if (signGiantHeadPortrait != null) portrait = signGiantHeadPortrait;
        }
        if(bossPortrait!=null)
        {
            bossPortrait.sprite = portrait ?? definition?.sprite ?? fallbackBoss;
            float scale = actor != null && actor.CurrentForm != null
                ? Mathf.Max(.1f, actor.CurrentForm.hudPortraitScale) : 1;
            if (!Mathf.Approximately(scale, appliedBossPortraitScale))
            {
                bossPortrait.rectTransform.localScale *= scale / appliedBossPortraitScale;
                appliedBossPortraitScale = scale;
            }
            Vector2 offset = actor != null && actor.CurrentForm != null ? actor.CurrentForm.hudPortraitOffset : Vector2.zero;
            if (offset != appliedBossPortraitOffset)
            {
                bossPortrait.rectTransform.anchoredPosition += offset - appliedBossPortraitOffset;
                appliedBossPortraitOffset = offset;
            }
        }
        if(bossName!=null)bossName.text = definition?.title ?? "本关无心魔";
        if(bossLevel!=null)bossLevel.text=definition!=null ? "lv."+(actor!=null ? actor.FormIndex+1 : 1) : "—";
        if(bossResource!=null)bossResource.text=actor!=null && actor.IsConfigured ? actor.Health.ToString() : "—";
        if(actor!=null && actor.IsConfigured) {
            if(bossStatus!=null)bossStatus.text = actor.Health + "/" + actor.MaxHealth;
            if(bossHealthBar!=null)bossHealthBar.SetHealth(actor.Health, actor.MaxHealth, actor.FormIndex);
            else if(bossProgress!=null)bossProgress.fillAmount = actor.MaxHealth>0 ? (float)actor.Health/actor.MaxHealth : 0;
        } else {
            bool present = session.Encounter != null && session.Encounter.IsPresent;
            if(bossStatus!=null)bossStatus.text = definition==null ? "安心向前" : session.EncounterResolved ? "已通过" : present ? "遭遇中" : "尚未登场";
            if(bossHealthBar!=null)bossHealthBar.SetHealth(0, 1);
            else if(bossProgress!=null)bossProgress.fillAmount = definition!=null && (session.EncounterResolved || present) ? 1 : 0;
        }
    }
}

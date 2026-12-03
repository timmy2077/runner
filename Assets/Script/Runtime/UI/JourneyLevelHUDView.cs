using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Only changes live data and the route marker; all layout/art is authored in GameHUD.prefab.
[DisallowMultipleComponent]
public sealed class JourneyLevelHUDView : MonoBehaviour
{
    public TextMeshProUGUI remainingProgress, playerName, playerStatus, bossName, bossStatus;
    public Image playerPortrait, bossPortrait, routePortrait, playerProgress, bossProgress;
    public RectTransform routeMarker, routeStart, routeEnd;
    public Image[] routeNodes;
    public Sprite[] stagePortraits = new Sprite[6];
    public Sprite[] playerCardPortraits = new Sprite[6];
    public Sprite[] bossPortraits = new Sprite[6];
    public Sprite fallbackBoss;
    public TextMeshProUGUI playerLevel, bossLevel, playerResource, bossResource;
    public Color reachedColor = new Color32(242,181,92,255), pendingColor = new Color32(255,244,212,255);

    public void Refresh(LifeJourneySession session)
    {
        if (session == null || session.Profile == null) return;
        int stage = Mathf.Clamp(session.StageIndex,0,5);
        float progress = Mathf.Clamp01(session.Progress);
        remainingProgress.text = "剩余进度 " + Mathf.CeilToInt((1-progress)*100) + "%";
        playerName.text = string.IsNullOrWhiteSpace(session.Run?.playerName) ? session.Profile.title : session.Run.playerName;
        var player = PlayerController.Instance;
        int health = player!=null ? player.CurrentHealth : 0;
        int maximum = player!=null ? player.MaxHealth : 1;
        playerStatus.text = health + "/" + maximum;
        playerProgress.fillAmount = maximum>0 ? (float)health/maximum : 0;
        if(playerResource!=null)playerResource.text=player!=null ? player.energy.ToString() : "0";
        if(playerLevel!=null)playerLevel.text="lv."+(stage+1);
        if(stage<stagePortraits.Length && stagePortraits[stage]!=null) {
            routePortrait.sprite = stagePortraits[stage];
            playerPortrait.sprite = stage<playerCardPortraits.Length && playerCardPortraits[stage]!=null ? playerCardPortraits[stage] : stagePortraits[stage];
        }
        if(routeMarker!=null && routeStart!=null && routeEnd!=null)
            routeMarker.position = Vector3.Lerp(routeStart.position,routeEnd.position,progress);
        for(int i=0;i<routeNodes.Length;i++)
            if(routeNodes[i]!=null)routeNodes[i].color = progress >= (float)i/Mathf.Max(1,routeNodes.Length-1) ? reachedColor : pendingColor;

        var definition = session.Settings.demonSettings.Find(session.Profile.demon);
        var actor = session.Boss != null ? session.Boss.Actor : null;
        Sprite portrait = stage<bossPortraits.Length ? bossPortraits[stage] : null;
        if(portrait==null && actor?.CurrentForm?.sprite!=null)portrait=actor.CurrentForm.sprite;
        if(portrait==null)portrait=definition?.boss?.forms != null && definition.boss.forms.Length>0 ? definition.boss.forms[0].sprite : null;
        bossPortrait.sprite = portrait ?? definition?.sprite ?? fallbackBoss;
        bossName.text = definition?.title ?? "本关无心魔";
        if(bossLevel!=null)bossLevel.text=definition!=null ? "lv."+(actor!=null ? actor.FormIndex+1 : 1) : "—";
        if(bossResource!=null)bossResource.text=actor!=null && actor.IsConfigured ? actor.Health.ToString() : "—";
        if(actor!=null && actor.IsConfigured) {
            bossStatus.text = actor.Health + "/" + actor.MaxHealth;
            bossProgress.fillAmount = actor.MaxHealth>0 ? (float)actor.Health/actor.MaxHealth : 0;
        } else {
            bool present = session.Encounter != null && session.Encounter.IsPresent;
            bossStatus.text = definition==null ? "安心向前" : session.EncounterResolved ? "已通过" : present ? "遭遇中" : "尚未登场";
            bossProgress.fillAmount = definition!=null && (session.EncounterResolved || present) ? 1 : 0;
        }
    }
}

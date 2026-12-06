using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Data fields for the authored pause and stage-clear timeline; no runtime layout changes.
[DisallowMultipleComponent]
public sealed class JourneyStageProgressView : MonoBehaviour
{
    public TextMeshProUGUI stageLabel, percentage, currentStage, nextStage;
    public Image progressFill, player;
    public Sprite[] stagePortraits = new Sprite[6];
    [Header("时期代表物（幼年、童年、少年、青年、中年、老年）")]
    public Image currentStageIcon, nextStageIcon;
    public Sprite[] stageItems = new Sprite[6];

    public void Refresh(LifeJourneySession journey, bool completed)
    {
        if (journey == null || journey.Profile == null || journey.Settings == null || journey.Settings.stages == null) return;
        int stage = journey.StageIndex;
        int following = stage + 1;
        bool hasNext = following < journey.Settings.stages.Length && journey.Settings.stages[following] != null;
        string nextTitle = hasNext ? journey.Settings.stages[following].title : "人生终点";
        float value = completed ? 1 : Mathf.Clamp01(journey.Progress);
        if (stageLabel != null) stageLabel.text = completed ? journey.Profile.title + " → " + nextTitle : "当前处于" + journey.Profile.title;
        if (percentage != null) percentage.text = Mathf.FloorToInt(value * 100) + "%";
        if (currentStage != null) currentStage.text = journey.Profile.title;
        if (nextStage != null) nextStage.text = nextTitle;
        if (progressFill != null) progressFill.fillAmount = value;
        if (player != null && stagePortraits != null && stage >= 0 && stage < stagePortraits.Length && stagePortraits[stage] != null)
            player.sprite = stagePortraits[stage];
        SetItem(currentStageIcon, stage);
        SetItem(nextStageIcon, hasNext ? following : -1);
    }

    void SetItem(Image target, int stage)
    {
        if (target == null) return;
        var sprite = stageItems != null && stage >= 0 && stage < stageItems.Length ? stageItems[stage] : null;
        target.sprite = sprite;
        target.enabled = sprite != null;
    }
}

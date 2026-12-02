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
    public void Refresh(LifeJourneySession journey, bool completed)
    {
        float value = completed ? 1 : journey.Progress;
        if (stageLabel != null) stageLabel.text = completed ? journey.Profile.title + " → " + journey.Settings.stages[journey.StageIndex + 1].title : "当前处于" + journey.Profile.title;
        if (percentage != null) percentage.text = Mathf.FloorToInt(value * 100) + "%";
        if (currentStage != null) currentStage.text = journey.Profile.title;
        if (nextStage != null) nextStage.text = journey.StageIndex + 1 < journey.Settings.stages.Length ? journey.Settings.stages[journey.StageIndex + 1].title : "人生终点";
        if (progressFill != null) progressFill.fillAmount = value;
        if (player != null && journey.StageIndex < stagePortraits.Length && stagePortraits[journey.StageIndex] != null)
            player.sprite = stagePortraits[journey.StageIndex];
    }
}

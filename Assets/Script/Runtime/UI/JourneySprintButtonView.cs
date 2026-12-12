using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Reads the player's existing cooldown; appearance and layout live in GameHUD.
[DisallowMultipleComponent]
public sealed class JourneySprintButtonView : MonoBehaviour
{
    public Image cooldownFill;
    public TextMeshProUGUI cooldownText;

    void OnEnable() => Refresh();
    void Update() => Refresh();

    public void Refresh()
    {
        var player = PlayerController.Instance;
        float remaining = player != null ? player.SprintCooldownRemaining : 0;
        float duration = player != null && player.Profile != null
            ? Mathf.Max(0, player.Profile.sprintCooldownSeconds) : 0;
        bool cooling = remaining > 0;
        if (cooldownFill != null)
        {
            cooldownFill.gameObject.SetActive(cooling);
            cooldownFill.fillAmount = duration > 0 ? Mathf.Clamp01(remaining / duration) : 0;
        }
        if (cooldownText != null)
        {
            cooldownText.gameObject.SetActive(cooling);
            if (cooling) cooldownText.text = Mathf.CeilToInt(remaining).ToString();
        }
    }
}

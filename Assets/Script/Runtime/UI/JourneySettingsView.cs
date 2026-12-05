using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public sealed class JourneySettingsView : MonoBehaviour
{
    public Slider musicVolume, effectsVolume;
    public Button chinese, english, contact, manual, clearSave, manualSave, exitGame;
    public GameObject infoPanel;
    public TextMeshProUGUI infoTitle, infoText;
    public ScrollRect infoScroll;
    public Button closeInfo;
    [TextArea] public string contactText = "联系方式尚未配置。";
    [TextArea] public string manualText = "角色自动前进；↑ / W 进入远道，↓ / S 回近道，Tab 换道。\n空格跳跃，Shift 冲刺，C 滑铲，Z 停下，Esc 暂停。\n可用能力随年龄变化。\n点击事件卡片选择，再按确定；确认后点击继续。\n本游戏不存档，人生与图鉴只在本次运行有效，退出后重置。";
    JourneyUI owner;

    public void Initialize(JourneyUI ui)
    {
        owner = ui;
        if (musicVolume != null) musicVolume.onValueChanged.AddListener(owner.SetMusicVolume);
        if (effectsVolume != null) effectsVolume.onValueChanged.AddListener(owner.SetEffectsVolume);
        Bind(chinese, () => ShowInfo("界面语言", "当前使用中文。"));
        Bind(english, () => ShowInfo("界面语言", "英文内容尚未配置，当前使用中文。"));
        Bind(contact, () => ShowInfo("联系我们", contactText));
        Bind(manual, () => ShowInfo("游戏手册", manualText));
        Bind(clearSave, () => ShowInfo("清空存档", "当前版本不创建存档，无需清除。退出游戏后，本次人生和图鉴会自动重置。"));
        Bind(manualSave, () => ShowInfo("手动存档", "当前版本不支持存档或续玩。请在本次运行中完成这一程人生。"));
        Bind(exitGame, () => {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
        Bind(closeInfo, () => { JourneyAudio.Play("UI_Close"); infoPanel.SetActive(false); });
        Refresh();
    }

    void OnEnable() { if (owner != null) Refresh(); }
    public void Refresh()
    {
        if (musicVolume != null) musicVolume.SetValueWithoutNotify(owner.MusicVolume);
        if (effectsVolume != null) effectsVolume.SetValueWithoutNotify(owner.EffectsVolume);
        if (infoPanel != null) infoPanel.SetActive(false);
    }

    public void ShowInfo(string title, string text)
    {
        if (infoPanel == null) return;
        JourneyAudio.Play("UI_Open");
        infoTitle.text = title; infoText.text = text; infoPanel.SetActive(true);
        if (infoScroll != null) { infoScroll.StopMovement(); infoScroll.verticalNormalizedPosition = 1; }
    }
    static void Bind(Button button, UnityEngine.Events.UnityAction callback) { if (button != null) button.onClick.AddListener(callback); }
}

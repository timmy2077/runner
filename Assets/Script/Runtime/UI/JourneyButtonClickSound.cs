using UnityEngine;
using UnityEngine.UI;

// Authored on UI buttons. Uses Button's accepted click/submit event, including keyboard/gamepad.
[DefaultExecutionOrder(-500), DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class JourneyButtonClickSound : MonoBehaviour
{
    [Tooltip("按钮反馈使用的音效 Key；Clip 和音量在 JourneyAudioSettings 中编辑。")]
    public string soundKey = "UI_Click";
    Button button;

    void OnEnable()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(Play);
    }

    void Play() => JourneyAudio.Play(soundKey, this);

    void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(Play);
    }
}

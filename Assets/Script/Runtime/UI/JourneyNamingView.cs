using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The authored TMP input and controls remain editable. Names live only in the current run.
[DisallowMultipleComponent]
public sealed class JourneyNamingView : MonoBehaviour
{
    public TMP_InputField nameInput;
    public TextMeshProUGUI characterCount, validation;
    public Button confirmButton;
    [Range(1, 6)] public int maxCharacters = 6;
    [Header("Opening white veil (unscaled seconds)")]
    public CanvasGroup entranceVeil;
    public AnimationCurve entranceOpacity = AnimationCurve.EaseInOut(0, 1, 1.2f, 0);
    [Min(.01f)] public float entranceSeconds = 1.2f;
    public bool IsEntering { get; private set; }
    public bool IsPresenting { get; private set; }
    Action<string> confirmed;
    bool changing;
    int lastCompositionFrame = -1000;
    float entranceElapsed;

    void Awake()
    {
        nameInput.onValueChanged.AddListener(OnChanged);
        nameInput.onEndEdit.AddListener(OnChanged);
        confirmButton.onClick.AddListener(Confirm);
    }

    public void Present(Action<string> callback)
    {
        confirmed = callback; IsPresenting = true; lastCompositionFrame = -1000;
        nameInput.SetTextWithoutNotify(""); Refresh();
        entranceElapsed = 0; IsEntering = entranceVeil != null;
        if (IsEntering) { SampleEntrance(0); nameInput.interactable = false; confirmButton.interactable = false; }
        else FocusInput();
    }

    public void SampleEntrance(float seconds)
    {
        if (entranceVeil == null) return;
        entranceVeil.alpha = Mathf.Clamp01(entranceOpacity.Evaluate(seconds));
        entranceVeil.blocksRaycasts = seconds < entranceSeconds;
    }
    void FocusInput() { nameInput.interactable = true; nameInput.Select(); nameInput.ActivateInputField(); }

    void OnChanged(string value)
    {
        if (changing) return;
        if (!string.IsNullOrEmpty(Input.compositionString)) { lastCompositionFrame = Time.frameCount; return; }
        changing = true;
        string limited = Limit(value, Mathf.Clamp(maxCharacters, 1, 6));
        if (limited != value) nameInput.SetTextWithoutNotify(limited);
        changing = false; Refresh();
    }

    public static string Limit(string value, int maximum)
    {
        var clean = new StringBuilder();
        foreach (char c in value ?? "")
            if (!char.IsControl(c) && c != '<' && c != '>') clean.Append(c);
        string text = clean.ToString().Trim();
        var starts = StringInfo.ParseCombiningCharacters(text);
        return starts.Length > maximum ? text.Substring(0, starts[maximum]) : text;
    }

    void Refresh()
    {
        string value = Limit(nameInput.text, Mathf.Clamp(maxCharacters, 1, 6));
        int count = StringInfo.ParseCombiningCharacters(value).Length;
        if (characterCount != null) characterCount.text = count + " / " + Mathf.Clamp(maxCharacters, 1, 6);
        confirmButton.interactable = count > 0 && !IsEntering;
        if (validation != null) validation.text = count > 0 ? "这个名字，将陪你走过这一生。" : "请输入你的名字（最多六个字）";
    }

    public void Confirm()
    {
        if (!IsPresenting || IsEntering || !string.IsNullOrEmpty(Input.compositionString) || Time.frameCount <= lastCompositionFrame + 1) return;
        string value = Limit(nameInput.text, Mathf.Clamp(maxCharacters, 1, 6));
        if (string.IsNullOrWhiteSpace(value)) { Refresh(); return; }
        nameInput.SetTextWithoutNotify(value);
        IsPresenting = false; var callback = confirmed; confirmed = null; callback?.Invoke(value);
    }

    void Update()
    {
        if (IsPresenting && IsEntering) {
            entranceElapsed += Time.unscaledDeltaTime; SampleEntrance(entranceElapsed);
            if (entranceElapsed >= entranceSeconds) { IsEntering = false; Refresh(); FocusInput(); }
            return;
        }
        if (!string.IsNullOrEmpty(Input.compositionString)) { lastCompositionFrame = Time.frameCount; return; }
        if (IsPresenting && string.IsNullOrEmpty(Input.compositionString)
            && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Confirm();
    }
    void OnDisable() { IsPresenting = IsEntering = false; confirmed = null; if (entranceVeil != null) { entranceVeil.alpha = 0; entranceVeil.blocksRaycasts = false; } }
}

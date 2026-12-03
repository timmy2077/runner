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
    public bool IsPresenting { get; private set; }
    Action<string> confirmed;
    bool changing;
    int lastCompositionFrame = -1000;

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
        nameInput.Select(); nameInput.ActivateInputField();
    }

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
        confirmButton.interactable = count > 0;
        if (validation != null) validation.text = count > 0 ? "这个名字，将陪你走过这一生。" : "请输入你的名字（最多六个字）";
    }

    public void Confirm()
    {
        if (!IsPresenting || !string.IsNullOrEmpty(Input.compositionString) || Time.frameCount <= lastCompositionFrame + 1) return;
        string value = Limit(nameInput.text, Mathf.Clamp(maxCharacters, 1, 6));
        if (string.IsNullOrWhiteSpace(value)) { Refresh(); return; }
        nameInput.SetTextWithoutNotify(value);
        IsPresenting = false; var callback = confirmed; confirmed = null; callback?.Invoke(value);
    }

    void Update()
    {
        if (!string.IsNullOrEmpty(Input.compositionString)) { lastCompositionFrame = Time.frameCount; return; }
        if (IsPresenting && string.IsNullOrEmpty(Input.compositionString)
            && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Confirm();
    }
    void OnDisable() { IsPresenting = false; confirmed = null; }
}

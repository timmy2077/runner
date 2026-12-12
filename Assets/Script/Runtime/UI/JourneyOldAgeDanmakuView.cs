using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Authored canvas, template and input panel; only the moving text instances are pooled.
public sealed class JourneyOldAgeDanmakuView : MonoBehaviour
{
    public RectTransform danmakuArea;
    public TextMeshProUGUI textTemplate;
    public GameObject inputPanel;
    public Image inputBackdrop;
    public TMP_InputField messageInput;
    public TextMeshProUGUI validation;
    public Button confirmButton;
    public JourneyWelcomeLetterView reflectionLetter;
    sealed class Line
    {
        public TextMeshProUGUI text;
        public float speed, x, y, row, width, startX;
    }
    readonly List<Line> moving = new List<Line>();
    readonly Stack<TextMeshProUGUI> pool = new Stack<TextMeshProUGUI>();
    Action<string> onConfirm;
    int maximum = 40, compositionFrame = -100;
    int completedLines;
    public int ActiveCount => moving.Count;
    public float Width => danmakuArea.rect.width;
    public float PlayedLineCount
    {
        get
        {
            float count = completedLines;
            foreach (var line in moving)
                count += Mathf.Clamp01((line.startX - line.x) / Mathf.Max(1, line.startX + line.width + 20));
            return count;
        }
    }

    void Awake()
    {
        textTemplate.gameObject.SetActive(false);
        HideInput();
        confirmButton.onClick.AddListener(Confirm);
        messageInput.onValueChanged.AddListener(_ => RefreshInput());
        messageInput.richText = false;
    }

    public float Measure(string content) => textTemplate.GetPreferredValues(content).x + 10;

    public float Emit(string content, float row, float speed, Color color)
    {
        var label = pool.Count > 0 ? pool.Pop() : Instantiate(textTemplate, danmakuArea);
        label.name = "DanmakuLine";
        label.richText = false;
        label.text = content;
        label.color = color;
        float width = label.GetPreferredValues(content).x + 10;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        var line = new Line { text = label, speed = Mathf.Max(50, speed), x = Width + 20, startX = Width + 20,
            row = Mathf.Clamp01(row),
            y = Mathf.Lerp(50, Mathf.Max(50, danmakuArea.rect.height - 50), Mathf.Clamp01(row)), width = width };
        label.rectTransform.anchoredPosition = new Vector2(line.x, line.y);
        label.gameObject.SetActive(true);
        moving.Add(line);
        return (width + Mathf.Max(0, Width) + 40) / line.speed;
    }

    public void Advance(float seconds)
    {
        for (int i = moving.Count - 1; i >= 0; i--)
        {
            var line = moving[i];
            line.x -= line.speed * seconds;
            line.y = Mathf.Lerp(50, Mathf.Max(50, danmakuArea.rect.height - 50), line.row);
            line.text.rectTransform.anchoredPosition = new Vector2(line.x, line.y);
            if (line.x + line.width >= -20) continue;
            line.text.gameObject.SetActive(false);
            pool.Push(line.text);
            moving.RemoveAt(i);
            completedLines++;
        }
    }

    public void ClearLines()
    {
        foreach (var line in moving) { line.text.gameObject.SetActive(false); pool.Push(line.text); }
        moving.Clear();
    }

    public void ShowInput(int maxCharacters, Action<string> callback)
    {
        maximum = Mathf.Clamp(maxCharacters, 1, 120);
        onConfirm = callback;
        inputBackdrop.enabled = true;
        messageInput.SetTextWithoutNotify("");
        compositionFrame = -100;
        RefreshInput();
        if (reflectionLetter != null)
        {
            reflectionLetter.Opened += RevealInput;
            reflectionLetter.gameObject.SetActive(true);
            reflectionLetter.Present("", null);
        }
        else RevealInput();
    }

    void RevealInput()
    {
        if (onConfirm == null) return;
        inputPanel.SetActive(true);
        messageInput.Select();
        messageInput.ActivateInputField();
    }

    public void HideInput()
    {
        onConfirm = null;
        if (reflectionLetter != null)
        {
            reflectionLetter.Opened -= RevealInput;
            reflectionLetter.gameObject.SetActive(false);
        }
        if (inputPanel != null) inputPanel.SetActive(false);
        if (inputBackdrop != null) inputBackdrop.enabled = false;
    }

    void Update()
    {
        if (onConfirm == null) return;
        if (!string.IsNullOrEmpty(Input.compositionString)) compositionFrame = Time.frameCount;
        if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            && string.IsNullOrEmpty(Input.compositionString) && Time.frameCount > compositionFrame + 1) Confirm();
    }

    void RefreshInput()
    {
        string value = JourneyNamingView.Limit(messageInput.text, maximum);
        confirmButton.interactable = !string.IsNullOrWhiteSpace(value);
        if (validation != null) validation.text = string.IsNullOrWhiteSpace(value)
            ? "写一句想对自己说的话吧" : "这句话，会陪你走完这一程。";
    }

    void Confirm()
    {
        if (onConfirm == null || !string.IsNullOrEmpty(Input.compositionString) || Time.frameCount <= compositionFrame + 1) return;
        string value = JourneyNamingView.Limit(messageInput.text, maximum);
        if (string.IsNullOrWhiteSpace(value)) return;
        messageInput.DeactivateInputField();
        var callback = onConfirm;
        HideInput();
        callback(value);
    }
}

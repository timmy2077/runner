using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Owns event data and interaction; hierarchy, layout and appearance live in the prefab.
public class JourneyEventPanel : MonoBehaviour
{
    LifeEventDirector director;
    LifeJourneySession journey;
    int openedFrame;
    bool enterReleased;
    string authoredLeave, authoredContinue, authoredResultLeave, authoredKeyboardHint, authoredSelection;
    public JourneyEventPanelView View { get; private set; }

    public void Initialize(LifeEventDirector owner, LifeJourneySession session)
    {
        director = owner; journey = session;
        var prefab = director.Settings != null ? director.Settings.panelPrefab : null;
        if (prefab == null)
        {
            Debug.LogError("LifeEventSettings 未配置三选一 UI 预制体，请绑定 Assets/Prefabs/UI/EventChoicePanel.prefab。", this);
            return;
        }
        View = Instantiate(prefab, transform, false); View.name = prefab.name;
        if (!View.HasBindings)
        {
            Debug.LogError("三选一界面的 JourneyEventPanelView 存在空引用，请检查绑定。", View);
            Hide(); return;
        }
        authoredLeave = View.leaveCaption.text;
        authoredContinue = View.continueCaption.text;
        authoredResultLeave = View.resultLeaveCaption.text;
        authoredKeyboardHint = View.keyboardHint.text;
        authoredSelection = View.selection.text;
        for (int i = 0; i < View.choices.Length; i++)
        {
            int index = i;
            View.choices[i].button.onClick.AddListener(() => director.Select(index));
            View.choices[i].defaultArtwork = View.choices[i].artwork.sprite;
        }
        View.confirm.onClick.AddListener(director.Confirm);
        View.leave.onClick.AddListener(director.ReturnToMenu);
        View.continueButton.onClick.AddListener(director.Continue);
        View.resultLeave.onClick.AddListener(director.ReturnToMenu);
        ApplyOptionalAppearance(); Hide();
    }

    void ApplyOptionalAppearance()
    {
        if (!View.useSettingsAppearance || director.Settings == null) return;
        var settings = director.Settings;
        if (settings.fontOverride != null)
            foreach (var text in View.GetComponentsInChildren<Text>(true)) text.font = JourneyUIFont.Resolve(settings.fontOverride);
        foreach (var card in View.choices) card.effect.fontSize = settings.cardFontSize;
        var shade = View.backdrop.color; shade.a = settings.backdropOpacity; View.backdrop.color = shade;
    }

    public void Show()
    {
        if (director.Pending == null || View == null || !View.HasBindings) return;
        if (EventSystem.current == null)
            new GameObject("Journey EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EventSystem.current.SetSelectedGameObject(null); journey.UI.ClearHeldInput();
        openedFrame = Time.frameCount;
        enterReleased = !Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter);
        View.gameObject.SetActive(true);
        var pending = director.Pending; var item = pending.snapshot;
        string title = journey.Settings.stages[(int)item.stage].title + " · " + item.title + (director.IsPreview ? "  [预览]" : "");
        View.choicePage.SetActive(!pending.committed); View.resultPage.SetActive(pending.committed);
        if (!pending.committed)
        {
            View.eventTitle.text = title; View.prompt.text = item.prompt;
            for (int i = 0; i < 3; i++)
            {
                var card = View.choices[i]; var option = item.options[i];
                card.title.text = option.traitName; card.answer.text = option.answer; card.effect.text = HighlightNumbers(option.plannedEffect);
                var route = View.useRouteArtwork && !string.IsNullOrWhiteSpace(option.routeId) && director.Routes.Settings != null
                    ? director.Routes.Settings.Find(option.routeId) : null;
                card.artwork.sprite = route != null ? (route.characterSprite != null ? route.characterSprite : route.cardSprite) : card.defaultArtwork;
                card.scroll.StopMovement(); card.scroll.verticalNormalizedPosition = 1;
            }
            View.leaveCaption.text = director.IsPreview ? "关闭预览" : authoredLeave;
            View.keyboardHint.text = Application.isMobilePlatform || (director.Settings != null && !director.Settings.keyboardShortcuts)
                ? "轻触卡片选择" : authoredKeyboardHint;
            RefreshSelection();
        }
        else
        {
            View.resultTitle.text = title; View.resultPrompt.text = item.prompt;
            var option = item.options[pending.selectedIndex];
            var route = !string.IsNullOrWhiteSpace(option.routeId) && director.Routes.Settings != null ? director.Routes.Settings.Find(option.routeId) : null;
            View.resultArtwork.gameObject.SetActive(route != null);
            if (route != null) View.resultArtwork.sprite = route.cardSprite != null ? route.cardSprite : route.characterSprite;
            View.resultText.text = "你选择了：" + option.answer + "\n\n"
                + (string.IsNullOrWhiteSpace(option.resultText) ? "你记下了这一次选择。" : option.resultText)
                + "\n\n经历：" + option.traitName + "\n" + option.plannedEffect
                + "\n\n" + (director.IsPreview ? "预览不改变角色、图鉴或本次人生。" : route != null
                    ? (director.Routes.LastCardWasNew ? "新闪卡已加入图鉴：" : "再次遇见这张闪卡：") + route.cardTitle + "\n" + route.cardQuote
                        + (route.usesPreviewArt ? "\n方向角色目前使用样例立绘。" : "")
                    : "本期增益已生效，成长后自然放下。");
            View.continueCaption.text = director.IsPreview ? "结束预览 · Enter" : authoredContinue;
            View.resultLeaveCaption.text = director.IsPreview ? "关闭预览" : authoredResultLeave;
            View.resultScroll.StopMovement(); View.resultScroll.verticalNormalizedPosition = 1;
        }
        EventSystem.current.SetSelectedGameObject(null);
    }

    string HighlightNumbers(string caption)
    {
        string escaped = (caption ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        string color = ColorUtility.ToHtmlStringRGB(View.numberColor);
        return Regex.Replace(escaped, @"[+\-]?\d+(?:\.\d+)?%?", m => "<color=#" + color + ">" + m.Value + "</color>");
    }

    public void RefreshSelection()
    {
        if (director.Pending == null || director.Pending.committed || View == null) return;
        for (int i = 0; i < 3; i++)
        {
            bool selected = director.SelectedIndex == i;
            View.choices[i].selectedOutline.enabled = selected; View.choices[i].selectedMark.SetActive(selected);
        }
        View.confirm.interactable = director.SelectedIndex >= 0;
        View.selection.text = director.SelectedIndex < 0 ? authoredSelection : "已选：" + director.Pending.snapshot.options[director.SelectedIndex].answer;
    }

    void Update()
    {
        if (View == null || !View.gameObject.activeSelf || director.Pending == null) return;
        if (Time.frameCount <= openedFrame || (director.Settings != null && !director.Settings.keyboardShortcuts)) return;
        if (!Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter)) enterReleased = true;
        if (journey.State == JourneyState.EventChoice)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) director.Select(0);
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) director.Select(1);
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) director.Select(2);
        }
        if (enterReleased && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            enterReleased = false;
            if (journey.State == JourneyState.EventChoice) director.Confirm();
            else if (journey.State == JourneyState.EventResult) director.Continue();
        }
    }

    public void Hide() { if (View != null) View.gameObject.SetActive(false); }
}

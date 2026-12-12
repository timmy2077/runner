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
    string authoredConfirm;
    Image[] cardFrames;
    Sprite[] authoredFrames;
    Vector3[] authoredScales;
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
        authoredLeave = View.leaveCaption != null ? View.leaveCaption.text : "退出";
        authoredContinue = View.continueCaption != null ? View.continueCaption.text : "继续";
        authoredResultLeave = View.resultLeaveCaption != null ? View.resultLeaveCaption.text : "退出";
        authoredKeyboardHint = View.keyboardHint != null ? View.keyboardHint.text : "1 / 2 / 3 选择，Enter 确认";
        authoredConfirm = View.confirmCaption != null ? View.confirmCaption.text : "确定选择";
        authoredSelection = View.selection.text;
        cardFrames = new Image[View.choices.Length];
        authoredFrames = new Sprite[View.choices.Length];
        authoredScales = new Vector3[View.choices.Length];
        for (int i = 0; i < View.choices.Length; i++)
        {
            int index = i;
            View.choices[i].button.onClick.AddListener(() => director.Select(index));
            View.choices[i].defaultArtwork = View.choices[i].artwork.sprite;
            cardFrames[i] = View.choices[i].button.targetGraphic as Image;
            if (cardFrames[i] != null) authoredFrames[i] = cardFrames[i].sprite;
            authoredScales[i] = View.choices[i].button.transform.localScale;
        }
        View.confirm.onClick.AddListener(() => { if (director.Pending != null && director.Pending.committed) director.Continue(); else director.Confirm(); });
        if (View.leave != null) View.leave.onClick.AddListener(director.ReturnToMenu);
        if (View.continueButton != null) View.continueButton.onClick.AddListener(director.Continue);
        if (View.resultLeave != null) View.resultLeave.onClick.AddListener(director.ReturnToMenu);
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
        var stageFrame = View.FrameForStage(item.stage);
        for (int i = 0; i < cardFrames.Length; i++)
            if (cardFrames[i] != null) cardFrames[i].sprite = stageFrame != null ? stageFrame : authoredFrames[i];
        string title = journey.Settings.stages[(int)item.stage].title + " · " + item.title + (director.IsPreview ? "  [预览]" : "");
        View.choicePage.SetActive(!pending.committed || !View.HasResultPage);
        if (View.resultPage != null) View.resultPage.SetActive(pending.committed && View.HasResultPage);
        if (View.confirmCaption != null) View.confirmCaption.text = pending.committed ? "继续" : authoredConfirm;
        foreach (var choice in View.choices) choice.button.interactable = !pending.committed;
        if (!pending.committed)
        {
            if (View.eventTitle != null) View.eventTitle.text = title;
            View.prompt.text = item.prompt;
            for (int i = 0; i < 3; i++)
            {
                var card = View.choices[i]; var option = item.options[i];
                bool routeChoice = !string.IsNullOrWhiteSpace(option.routeId);
                card.title.text = option.traitName;
                if (card.answer != null) card.answer.text = routeChoice ? "" : option.answer;
                card.effect.text = (card.answer == null && !routeChoice ? option.answer + "\n" : "") + HighlightNumbers(option.plannedEffect);
                var route = View.useRouteArtwork && !string.IsNullOrWhiteSpace(option.routeId) && director.Routes.Settings != null
                    ? director.Routes.Settings.Find(option.routeId) : null;
                card.artwork.sprite = route != null ? (route.CollectionPortrait != null ? route.CollectionPortrait : route.cardSprite)
                    : View.IconForBenefit(option.benefit) ?? card.defaultArtwork;
                if (card.scroll != null) { card.scroll.StopMovement(); card.scroll.verticalNormalizedPosition = 1; }
            }
            if (View.leaveCaption != null) View.leaveCaption.text = director.IsPreview ? "关闭预览" : authoredLeave;
            if (View.keyboardHint != null) View.keyboardHint.text = Application.isMobilePlatform || (director.Settings != null && !director.Settings.keyboardShortcuts)
                ? "轻触卡片选择" : authoredKeyboardHint;
            RefreshSelection();
        }
        else if (View.HasResultPage)
        {
            View.resultTitle.text = title; View.resultPrompt.text = item.prompt;
            var option = item.options[pending.selectedIndex];
            var route = !string.IsNullOrWhiteSpace(option.routeId) && director.Routes.Settings != null ? director.Routes.Settings.Find(option.routeId) : null;
            View.resultArtwork.gameObject.SetActive(route != null);
            if (route != null) View.resultArtwork.sprite = route.CollectionPortrait != null ? route.CollectionPortrait : route.cardSprite;
            View.resultText.text = "你选择了：" + option.answer + "\n\n"
                + (string.IsNullOrWhiteSpace(option.resultText) ? "你记下了这一次选择。" : option.resultText)
                + "\n\n经历：" + option.traitName + "\n" + option.plannedEffect
                + "\n\n" + (director.IsPreview ? "预览不改变角色、图鉴或本次人生。" : route != null
                    ? (director.Routes.LastCardWasNew ? "新闪卡已加入图鉴：" : "再次遇见这张闪卡：") + route.CollectionTitle + "\n" + route.CollectionQuote
                        + (route.usesPreviewArt ? "\n方向角色目前使用样例立绘。" : "")
                    : "本期增益已生效，成长后自然放下。");
            if (View.continueCaption != null) View.continueCaption.text = director.IsPreview ? "结束预览 · Enter" : authoredContinue;
            if (View.resultLeaveCaption != null) View.resultLeaveCaption.text = director.IsPreview ? "关闭预览" : authoredResultLeave;
            View.resultScroll.StopMovement(); View.resultScroll.verticalNormalizedPosition = 1;
        }
        else
        {
            var option = item.options[pending.selectedIndex];
            View.selection.text = "已选择：" + option.answer + (director.IsPreview ? "（预览）" : " · 本期效果已生效");
            View.confirm.interactable = true;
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
            View.choices[i].selectedOutline.enabled = selected;
            View.choices[i].selectedOutline.effectColor = View.SelectionColor(director.Pending.snapshot.stage);
            View.choices[i].button.transform.localScale = authoredScales[i] * (selected ? View.selectedScale : 1);
            if (View.choices[i].selectedMark != null) View.choices[i].selectedMark.SetActive(selected);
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

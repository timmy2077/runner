using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Reuses the authored book, with a legacy list-prefab fallback.
public class JourneyFlashcardPanel : MonoBehaviour
{
    public JourneyFlashcardView View { get; private set; }
    JourneyRouteRuntime routes;
    JourneyFlashcardItemView itemPrefab;
    readonly List<JourneyFlashcardItemView> items = new List<JourneyFlashcardItemView>();
    readonly List<JourneyRouteDefinition> entries = new List<JourneyRouteDefinition>();
    Action onClose;
    JourneyRouteDefinition selected;
    int bookTab, bookPage;
    readonly Dictionary<JourneyCollectionBookView.Slot, BookEntry> bookEntries = new Dictionary<JourneyCollectionBookView.Slot, BookEntry>();

    sealed class BookEntry
    {
        public string title, description, hint, quote;
        public LifeStage stage;
        public Sprite portrait;
        public JourneyCollectionCardView artwork;
        public Color tint = Color.white;
        public bool unlocked;
        public bool isBaseForm;
    }

    public void Initialize(JourneyRouteRuntime owner)
    {
        routes = owner;
        var assets = JourneyUIPrefabs.Load();
        var prefab = assets != null ? assets.Find(JourneyScreenId.FlashcardCollection) : null;
        if (prefab == null)
            throw new InvalidOperationException("Configure FlashcardCollection in JourneyUIPrefabs.asset.");
        var screen = Instantiate(prefab, transform, false);
        screen.name = prefab.name;
        View = screen.GetComponent<JourneyFlashcardView>();
        if (View == null) throw new InvalidOperationException("The collection prefab requires JourneyFlashcardView.");
        itemPrefab = assets.flashcardItem;
        screen.Find(JourneyUIAction.Back).button.onClick.AddListener(Close);
        if (View.book != null)
        {
            var book = View.book;
            // An authored book can be previewed while its card pages are being edited.
            // Keep the opening and close button usable without recreating missing pages.
            if (!book.HasBindings)
            {
                Debug.LogWarning("图鉴卡页绑定尚未完成；保留当前布局，可播放开书并关闭界面。", book);
                Hide();
                return;
            }
            book.characterTab.onClick.AddListener(() => SelectBookTab(0));
            book.bossTab.onClick.AddListener(() => SelectBookTab(1));
            book.previous.onClick.AddListener(() => TurnBookPage(-1));
            book.next.onClick.AddListener(() => TurnBookPage(1));
            book.detailBack.onClick.AddListener(ShowBookIndex);
            foreach (var group in book.groups)
                foreach (var slot in group.slots)
                {
                    var captured = slot;
                    slot.button.onClick.AddListener(() => ShowBookDetail(captured));
                }
        }
        else if (itemPrefab == null) throw new InvalidOperationException("The legacy collection requires FlashcardListItem.");
        Hide();
    }

    public void Show(Action close)
    {
        onClose = close;
        View.gameObject.SetActive(true);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        if (View.book != null)
        {
            if (!View.book.HasBindings) return;
            SelectBookTab(0);
            return;
        }
        entries.Clear();
        foreach (var route in routes.Settings != null && routes.Settings.routes != null ? routes.Settings.routes : new JourneyRouteDefinition[0])
            if (route != null) entries.Add(route);
        int count = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (i >= items.Count)
            {
                var item = Instantiate(itemPrefab, View.list, false);
                item.name = "FlashcardItem" + (i + 1).ToString("00");
                int index = i;
                item.button.onClick.AddListener(() => ShowDetail(entries[index]));
                items.Add(item);
            }
            bool unlocked = JourneyFlashcardCollection.Data.Contains(entries[i].routeId);
            if (unlocked) count++;
            items[i].gameObject.SetActive(true);
            items[i].caption.text = unlocked ? StageTitle(entries[i].stage) + "  ·  " + entries[i].CollectionTitle : StageTitle(entries[i].stage) + "  ·  尚未遇见";
            items[i].lockedBadge.SetActive(!unlocked);
        }
        for (int i = entries.Count; i < items.Count; i++) items[i].gameObject.SetActive(false);
        View.collectionCount.text = "已收集 " + count + " / " + entries.Count + "  ·  童年到中年进入 Boss 关卡时选择走向获得";
        if (selected == null || !entries.Contains(selected)) selected = entries.Count > 0 ? entries[0] : null;
        ShowDetail(selected);
    }

    public bool IsShowing => View != null && View.gameObject.activeInHierarchy;

    public void RefreshCollection()
    {
        if (!IsShowing) return;
        if (View.book != null)
        {
            if (!View.book.HasBindings) return;
            PopulateBook();
            ShowBookIndex();
        }
        else Show(onClose);
    }

    void ShowDetail(JourneyRouteDefinition route)
    {
        selected = route;
        for (int i = 0; i < entries.Count; i++) items[i].selectedMark.SetActive(entries[i] == selected);
        View.detailContent.SetActive(route != null);
        View.emptyState.SetActive(route == null);
        if (route == null) return;
        bool unlocked = JourneyFlashcardCollection.Data.Contains(route.routeId);
        View.detailTitle.text = unlocked ? route.CollectionTitle : "尚未遇见的自己";
        Sprite art = route.collectionCard != null ? route.CollectionPortrait : route.cardSprite != null ? route.cardSprite : route.characterSprite;
        View.artwork.sprite = art;
        View.lockedArtwork.sprite = routes.Settings != null && routes.Settings.lockedSilhouette != null ? routes.Settings.lockedSilhouette : art;
        View.artwork.gameObject.SetActive(unlocked && View.artwork.sprite != null);
        View.lockedArtwork.gameObject.SetActive(!unlocked && View.lockedArtwork.sprite != null);
        View.description.text = unlocked ? route.description + "\n" + route.CollectionQuote : "进入这一时期的 Boss 关卡时选择走向，遇见另一种可能。";
        View.descriptionScroll.StopMovement();
        View.descriptionScroll.verticalNormalizedPosition = 1;
    }

    void Update()
    {
        if (View == null || !View.gameObject.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (View.book != null && View.book.cardPreview3D != null && View.book.cardPreview3D.IsOpen)
            {
                ShowBookIndex();
                return;
            }
            if (View.book != null && View.book.HasBindings && View.book.detail.activeSelf) ShowBookIndex();
            else Close();
        }
        if (View.book != null && View.book.HasBindings && !View.book.detail.activeSelf
            && (View.book.cardPreview3D == null || !View.book.cardPreview3D.IsOpen)
            && (View.book.opening == null || View.book.opening.IsOpen))
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) TurnBookPage(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) TurnBookPage(1);
        }
    }

    void PopulateBook()
    {
        bookEntries.Clear();
        var campaign = LifeJourneySession.Instance.Settings;
        foreach (var group in View.book.groups)
        {
            LifeStage groupStage = View.book.characterStagePages && !group.boss ? (LifeStage)bookPage : group.stage;
            if (group.stageTitle != null) group.stageTitle.text = BookStageTitle(groupStage);
            var data = new List<BookEntry>();
            if (group.boss)
            {
                var profile = campaign.stages[(int)groupStage];
                var demon = campaign.demonSettings != null ? campaign.demonSettings.Find(profile.demon) : null;
                foreach (var slot in group.slots)
                {
                    var card = Array.Find(View.book.bossCards ?? new JourneyCollectionBookView.BossCard[0],
                        item => item != null && item.stage == groupStage && item.formIndex == slot.bossFormIndex);
                    if (demon == null) continue;
                    var artwork = card != null ? card.artwork : null;
                    var form = demon.boss != null && demon.boss.forms != null && slot.bossFormIndex < demon.boss.forms.Length
                        ? demon.boss.forms[slot.bossFormIndex] : null;
                    data.Add(new BookEntry {
                        title = artwork != null && artwork.cardTitle != null ? artwork.cardTitle.text : form != null ? form.title : demon.title,
                        stage = groupStage, portrait = form != null ? form.sprite : demon.sprite, artwork = artwork,
                        description = card != null ? card.description : demon.introduction,
                        quote = artwork != null && artwork.quote != null ? artwork.quote.text : demon.introduction,
                        hint = "战胜" + demon.title + "后，收录它的所有形态。",
                        unlocked = JourneyFlashcardCollection.Data.Contains("boss_" + (int)groupStage) });
                }
            }
            else
            {
                foreach (var baseCard in View.book.baseCards ?? new JourneyCollectionBookView.BaseCard[0])
                    if (baseCard != null && baseCard.stage == groupStage)
                        data.Add(new BookEntry { title = baseCard.title, stage = groupStage, portrait = baseCard.portrait, isBaseForm = true,
                            description = baseCard.description, quote = baseCard.description, hint = "走进" + BookStageTitle(groupStage) + "，收录这一时期的自己。",
                            unlocked = JourneyFlashcardCollection.Data.Contains("stage_" + (int)groupStage) });
                foreach (var route in routes.Settings.routes ?? new JourneyRouteDefinition[0])
                    if (route != null && route.stage == groupStage)
                        data.Add(new BookEntry { title = route.CollectionTitle, stage = route.stage, portrait = route.CollectionPortrait,
                            artwork = route.collectionCard,
                            description = route.description + "\n\n" + route.CollectionQuote, quote = route.CollectionQuote,
                            hint = "进入" + BookStageTitle(groupStage) + " Boss 关卡时选择“" + route.title + "”走向后收录。",
                            unlocked = JourneyFlashcardCollection.Data.Contains(route.routeId) });
            }
            for (int i = 0; i < group.slots.Length; i++)
            {
                var slot = group.slots[i];
                slot.button.gameObject.SetActive(i < data.Count);
                if (i >= data.Count) continue;
                var entry = data[i]; bookEntries.Add(slot, entry);
                slot.button.interactable = entry.unlocked;
                if (slot.unlockedContent != null) slot.unlockedContent.SetActive(entry.unlocked);
                else if (slot.card.gameObject != slot.button.gameObject) slot.card.gameObject.SetActive(entry.unlocked);
                slot.locked.SetActive(!entry.unlocked);
                slot.lockedCaption.text = "尚未收录";
                if (slot.collectionLabel != null) slot.collectionLabel.text = (group.boss ? (int)groupStage : i + 1).ToString("00") + " · " + (entry.unlocked ? entry.title : "待收录");
                if (slot.collectionStatus != null) slot.collectionStatus.text = entry.unlocked ? "已收录 · 点击翻看" : "尚未收录";
                if (slot.lockedHint != null) slot.lockedHint.text = entry.hint;
                SetBookCard(slot.card, entry);
            }
            if (data.Count > group.slots.Length)
                Debug.LogWarning("书本图鉴卡位不足，请在 CollectionBook.prefab 中增加 " + group.stage + " 的 Slots。", View);
        }
    }

    void SelectBookTab(int tab)
    {
        bookTab = tab; bookPage = 0; PopulateBook(); ShowBookIndex();
    }

    void TurnBookPage(int direction)
    {
        JourneyAudio.Play("Book_Page_" + UnityEngine.Random.Range(1, 4).ToString("00"));
        bookPage = Mathf.Clamp(bookPage + direction, 0, BookPageCount - 1);
        PopulateBook();
        ShowBookIndex();
    }

    int BookPageCount => bookTab == 0 && View.book.characterStagePages ? 6 :
        (bookTab == 0 ? View.book.characterSpreads.Length : View.book.bossSpreads.Length);

    void ShowBookIndex()
    {
        var book = View.book;
        if (book.cardPreview3D != null) book.cardPreview3D.Hide();
        book.detail.SetActive(false); book.navigation.SetActive(true);
        book.characterTabSelected.SetActive(bookTab == 0); book.bossTabSelected.SetActive(bookTab == 1);
        if (book.characterIcon != null) book.characterIcon.sprite = bookTab == 0 ? book.characterSelectedSprite : book.characterUnselectedSprite;
        if (book.bossIcon != null) book.bossIcon.sprite = bookTab == 1 ? book.bossSelectedSprite : book.bossUnselectedSprite;
        for (int i = 0; i < book.characterSpreads.Length; i++) book.characterSpreads[i].SetActive(bookTab == 0 && (book.characterStagePages ? i == 0 : i == bookPage));
        for (int i = 0; i < book.bossSpreads.Length; i++) book.bossSpreads[i].SetActive(bookTab == 1 && i == bookPage);
        int pageCount = BookPageCount;
        book.pageNumber.text = (bookPage + 1) + " / " + pageCount;
        book.previous.interactable = bookPage > 0; book.next.interactable = bookPage < pageCount - 1;
        int total = 0, count = 0;
        foreach (var group in book.groups)
            if (group.boss == (bookTab == 1) && (group.boss ? group.page == bookPage : book.characterStagePages || (int)group.stage == bookPage))
                foreach (var slot in group.slots)
                    if (bookEntries.TryGetValue(slot, out var entry)) { total++; if (entry.unlocked) count++; }
        if (book.collectionCount != null)
        {
            book.collectionCount.gameObject.SetActive(bookTab == 0 || book.showBossCollectionCount);
            book.collectionCount.text = string.Format(string.IsNullOrEmpty(book.collectionCountFormat)
                ? "{0}   本页已收录 {2} / {3}" : book.collectionCountFormat,
                bookTab == 0 ? "人物图鉴" : "Boss 图鉴", bookPage + 1, count, total);
        }
    }

    void ShowBookDetail(JourneyCollectionBookView.Slot slot)
    {
        if (!bookEntries.TryGetValue(slot, out var entry) || !entry.unlocked) return;
        var book = View.book;
        if (book.cardPreview3D != null)
        {
            book.detail.SetActive(false);
            book.navigation.SetActive(false);
            book.cardPreview3D.Show(slot.card, entry.unlocked,
                entry.unlocked ? entry.title : "尚未收录的" + (bookTab == 0 ? "人物" : "Boss"),
                BookStageTitle(entry.stage) + "\n\n" + entry.description,
                BookStageTitle(entry.stage) + "\n\n" + entry.hint, ShowBookIndex);
            return;
        }
        foreach (var spread in book.characterSpreads) spread.SetActive(false);
        foreach (var spread in book.bossSpreads) spread.SetActive(false);
        book.navigation.SetActive(false); book.detail.SetActive(true);
        book.detailCard.gameObject.SetActive(entry.unlocked); book.detailLocked.SetActive(!entry.unlocked);
        SetBookCard(book.detailCard, entry);
        book.detailTitle.text = entry.unlocked ? entry.title : "尚未收录的" + (bookTab == 0 ? "人物" : "Boss");
        book.detailDescription.text = BookStageTitle(entry.stage) + "\n\n" + (entry.unlocked ? entry.description : entry.hint);
        book.detailScroll.StopMovement(); book.detailScroll.verticalNormalizedPosition = 1;
    }

    static void SetBookCard(JourneyCollectionCardView view, BookEntry entry)
    {
        if (entry.artwork != null)
        {
            view.CopyArtworkFrom(entry.artwork);
            return;
        }
        view.ApplyStage(entry.stage);
        if (entry.isBaseForm)
        {
            // Ordinary forms have no weapon; keep the separate stage badge intact.
            view.applySkinOnEnable = false;
            if (view.itemIcon != null) { view.itemIcon.sprite = null; view.itemIcon.enabled = false; }
            if (view.itemName != null) view.itemName.text = "无";
            view.SetWithoutWeapon(true);
        }
        if (view.cardTitle != null) view.cardTitle.text = entry.title;
        if (view.stage != null) view.stage.text = BookStageTitle(entry.stage);
        view.portrait.sprite = entry.portrait; view.portrait.color = entry.tint;
        view.portrait.gameObject.SetActive(entry.portrait != null);
        // The full text remains in the scrollable detail; the card carries a short excerpt.
        string quote = entry.quote ?? "";
        if (view.quote != null) view.quote.text = quote.Length > 18 ? quote.Substring(0,18) + "…" : quote;
    }

    public static string BookStageTitle(LifeStage stage)
    {
        if (stage == LifeStage.Infancy) return "婴儿期";
        if (stage == LifeStage.OldAge) return "老年期";
        return StageTitle(stage) + "期";
    }

    void Close() { JourneyAudio.Play("Book_Close"); Hide(); onClose?.Invoke(); }
    public void Hide()
    {
        if (View == null) return;
        if (View.book != null && View.book.cardPreview3D != null) View.book.cardPreview3D.Hide();
        View.gameObject.SetActive(false);
    }
    public static string StageTitle(LifeStage stage)
    {
        switch (stage)
        {
            case LifeStage.Childhood: return "童年";
            case LifeStage.Adolescence: return "少年";
            case LifeStage.YoungAdult: return "青年";
            case LifeStage.MiddleAge: return "中年";
            default: return "人生";
        }
    }
}

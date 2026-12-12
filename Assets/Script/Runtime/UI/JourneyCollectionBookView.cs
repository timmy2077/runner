using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// All positions, artwork and type styling are serialized in CollectionBook.prefab.
[DisallowMultipleComponent]
public sealed class JourneyCollectionBookView : MonoBehaviour
{
    [Serializable]
    public sealed class Slot
    {
        [Min(0)] public int bossFormIndex;
        public Button button;
        public JourneyCollectionCardView card;
        public GameObject unlockedContent;
        public GameObject locked;
        public Text lockedCaption;
        public Text collectionLabel;
        public Text collectionStatus;
        public Text lockedHint;
    }

    [Serializable]
    public sealed class Group
    {
        public LifeStage stage;
        public bool boss;
        [Min(0), Tooltip("Boss 页签中的页码，从 0 开始。人物页沿用时期翻页。")] public int page;
        public Text stageTitle;
        public Slot[] slots;
    }

    [Serializable]
    public sealed class BaseCard
    {
        public LifeStage stage;
        public string title;
        [TextArea] public string description;
        public Sprite portrait;
    }

    [Serializable]
    public sealed class BossCard
    {
        public LifeStage stage;
        [Min(0)] public int formIndex;
        public JourneyCollectionCardView artwork;
        [TextArea] public string description;
    }

    public BossCard[] bossCards;
    public JourneyScreenView screen;
    public JourneyBookOpening opening;
    public Button characterTab;
    public Button bossTab;
    public GameObject characterTabSelected;
    public GameObject bossTabSelected;
    public Image characterIcon, bossIcon;
    public Sprite characterSelectedSprite, characterUnselectedSprite, bossSelectedSprite, bossUnselectedSprite;
    [Tooltip("现有单页的四个卡位按六个时期翻页复用，不重建层级。")]
    public bool characterStagePages;
    public GameObject[] characterSpreads;
    public GameObject[] bossSpreads;
    public Group[] groups;
    public BaseCard[] baseCards;
    public Button previous;
    public Button next;
    public Text pageNumber;
    public Text collectionCount;
    [Tooltip("Boss 页签是否显示页首收录统计；人物页签保留统计。")] public bool showBossCollectionCount = true;
    [Tooltip("收录统计格式：{0} 为图鉴类型，{1} 为章节，{2} 为已收录数量，{3} 为本章总数。")]
    public string collectionCountFormat = "{0}   本页已收录 {2} / {3}";
    public GameObject navigation;
    public GameObject detail;
    public Button detailBack;
    public JourneyCollectionCardView detailCard;
    public GameObject detailLocked;
    public Text detailTitle;
    public Text detailDescription;
    public ScrollRect detailScroll;

    [Header("立体卡片展示")]
    [Tooltip("点击卡位时优先使用这个已制作的展示预制体；未绑定时保留原来的详情页。")]
    public JourneyCardPreview3DView cardPreview3D;


    public bool HasBindings => screen != null && characterTab != null && bossTab != null
        && characterTabSelected != null && bossTabSelected != null
        && characterSpreads != null && characterSpreads.Length > 0 && Array.TrueForAll(characterSpreads, s => s != null)
        && bossSpreads != null && bossSpreads.Length > 0 && Array.TrueForAll(bossSpreads, s => s != null) && groups != null
        && Array.TrueForAll(groups, g => g != null && g.slots != null && Array.TrueForAll(g.slots,
            s => s != null && s.button != null && s.card != null && s.locked != null && s.lockedCaption != null))
        && previous != null && next != null && pageNumber != null
        && navigation != null && detail != null && detailBack != null && detailCard != null
        && detailLocked != null && detailTitle != null && detailDescription != null && detailScroll != null;
}

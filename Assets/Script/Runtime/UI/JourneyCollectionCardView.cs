using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

// Editable card layers shared by the book thumbnails and the enlarged card.
[DisallowMultipleComponent]
public sealed class JourneyCollectionCardView : MonoBehaviour
{
    public Image portrait;
    public Image portraitFrame;
    public Image portraitGlow;
    public Text cardTitle;
    public Text stage;
    public Text quote;

    [Header("时期素材：运行时按 Resources 路径加载")]
    public JourneyCardSkinCatalog skinCatalog;
    public LifeStage previewStage = LifeStage.Adolescence;
    public bool applySkinOnEnable = true;
    public Image cardBackground;
    public Image brand;
    public Image stageBadge;
    public Image stageIcon;
    public Image itemBackground;
    public Image itemIcon;
    public Text itemName;
    [Header("专武区域：Boss 卡片关闭，人物卡片保留")]
    public GameObject itemCaption;
    public bool showWeaponArea = true;
    [Tooltip("Boss 卡使用紫色卡面反光；人物卡保留原有彩虹反光。")]
    public bool bossCard;

    [Header("无专武：独立的居中文字，布局和字号直接编辑子节点")]
    public GameObject noWeaponContent;
    public Text noWeaponName;
    public bool IsWithoutWeapon { get; private set; }
    Color portraitFrameBaseColor;
    bool hasPortraitFrameBaseColor;

    void RememberPortraitFrameColor()
    {
        if (portraitFrame == null || hasPortraitFrameBaseColor) return;
        portraitFrameBaseColor = portraitFrame.color;
        hasPortraitFrameBaseColor = true;
    }

    void OnEnable()
    {
        if (Application.isPlaying && applySkinOnEnable) ApplyStage(previewStage);
        SetWeaponAreaVisible(showWeaponArea);
    }

    // Data and sprites only. Authored RectTransforms and type styling stay intact.
    public void ApplyStage(LifeStage value)
    {
        bossCard = false;
        RememberPortraitFrameColor();
        if (portraitFrame != null) portraitFrame.color = portraitFrameBaseColor;
        if (portraitGlow != null) portraitGlow.gameObject.SetActive(false);
        SetWeaponAreaVisible(true);
        SetWithoutWeapon(false);
        previewStage = value;
        var catalog = skinCatalog != null ? skinCatalog : JourneyCardSkinCatalog.Load();
        if (catalog == null) return;
        var skin = catalog.Find(value);
        if (skin == null) return;
        SetSprite(cardBackground, catalog.LoadSprite(skin.cardBackground));
        var lettering = catalog.LoadSprite(skin.cardBrand);
        if (lettering != null) SetSprite(brand, lettering);
        SetSprite(stageBadge, catalog.LoadSprite(skin.stageBadge));
        var icon = catalog.LoadSprite(skin.itemIcon);
        SetSprite(stageIcon, icon);
        SetSprite(itemIcon, icon);
        if (itemBackground != null) itemBackground.color = skin.itemBackground;
        if (stage != null) stage.text = skin.displayName;
        if (itemName != null) itemName.text = skin.itemName;
    }

    static void SetSprite(Image target, Sprite sprite)
    {
        if (target == null) return;
        target.sprite = sprite;
        target.enabled = sprite != null;
    }

    // Copy authored content only; the book slot keeps its own layout and TMP styling.
    public void CopyArtworkFrom(JourneyCollectionCardView source)
    {
        if (source == null) return;
        RememberPortraitFrameColor();
        applySkinOnEnable = false;
        skinCatalog = source.skinCatalog;
        previewStage = source.previewStage;
        bossCard = source.bossCard;
        CopyImage(source.cardBackground, cardBackground);
        CopyImage(source.brand, brand);
        CopyImage(source.stageBadge, stageBadge);
        CopyImage(source.stageIcon, stageIcon);
        CopyImage(source.itemBackground, itemBackground);
        CopyImage(source.itemIcon, itemIcon);
        CopyImage(source.portrait, portrait);
        CopyImage(source.portraitFrame, portraitFrame);
        CopyImage(source.portraitGlow, portraitGlow);
        if (portraitGlow != null)
            portraitGlow.gameObject.SetActive(source.portraitGlow != null && source.portraitGlow.gameObject.activeSelf);
        if (portrait != null && source.portrait != null)
            portrait.gameObject.SetActive(source.portrait.gameObject.activeSelf);
        CopyText(source.cardTitle, cardTitle);
        CopyText(source.stage, stage);
        CopyText(source.quote, quote);
        CopyText(source.itemName, itemName);
        if (source.noWeaponName != null) CopyText(source.noWeaponName, noWeaponName);
        SetWithoutWeapon(source.IsWithoutWeapon);
        SetWeaponAreaVisible(source.showWeaponArea);
    }

    // Toggle existing authored nodes; never rebuild or reposition the card.
    public void SetWeaponAreaVisible(bool value)
    {
        showWeaponArea = value;
        if (itemBackground != null) itemBackground.gameObject.SetActive(value);
        if (itemCaption != null) itemCaption.SetActive(value);
    }

    // Switch authored presentations only. No runtime layout or font overrides.
    public void SetWithoutWeapon(bool value)
    {
        IsWithoutWeapon = value;
        if (noWeaponContent == null) return;
        if (itemIcon != null) itemIcon.gameObject.SetActive(!value);
        if (itemName != null) itemName.gameObject.SetActive(!value);
        noWeaponContent.SetActive(value);
    }

    static void CopyImage(Image source, Image target)
    {
        if (source == null || target == null) return;
        target.sprite = source.sprite;
        target.color = source.color;
        target.enabled = source.enabled;
    }

    static void CopyText(Text source, Text target)
    {
        if (target != null) target.text = source != null ? source.text : "";
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class JourneyRouteDefinition
{
    public string routeId;
    public LifeStage stage;
    public string title;
    [TextArea] public string description;
    public string cardTitle;
    [TextArea] public string cardQuote;
    public Sprite cardSprite;
    [Tooltip("正式图鉴使用的可编辑角色卡预制体。只提供收藏卡面，不改变跑道中的角色外观。")]
    public JourneyCollectionCardView collectionCard;
    public Sprite characterSprite;
    public RuntimeAnimatorController characterAnimator;
    [Min(0), Tooltip("统一画布动作的参考身高（未乘显示缩放）。0沿用玩家默认值；512px／PPU150、站立高396px的动作填2.64，避免滑铲／跳跃帧被逐帧撑高。")]
    public float characterReferenceHeight;
    [Tooltip("仅含视觉的预制体。不要放控制器、刚体或碰撞器。为空则使用角色图片。")]
    public GameObject characterVisualPrefab;
    [Tooltip("原型期间复用少年样例立绘。替换为正式方向角色后关闭。")]
    public bool usesPreviewArt;
    public Color accent = new Color(0.3f, 0.55f, 0.8f, 1);

    public string CollectionTitle => collectionCard != null && collectionCard.cardTitle != null
        ? collectionCard.cardTitle.text : cardTitle;
    public string CollectionQuote => collectionCard != null && collectionCard.quote != null
        ? collectionCard.quote.text : cardQuote;
    public Sprite CollectionPortrait => collectionCard != null && collectionCard.portrait != null
        ? collectionCard.portrait.sprite : characterSprite;
}

[CreateAssetMenu(menuName = "Life Journey/人生走向与闪卡", fileName = "JourneyRouteSettings")]
public class JourneyRouteSettings : ScriptableObject
{
    public Sprite lockedSilhouette;
    public JourneyRouteDefinition[] routes = new JourneyRouteDefinition[0];
    public static JourneyRouteSettings Load() => Resources.Load<JourneyRouteSettings>("JourneyRouteSettings");

    public JourneyRouteDefinition Find(string id)
    {
        JourneyRouteDefinition found = null;
        foreach (var item in routes ?? new JourneyRouteDefinition[0])
            if (item != null && item.routeId == id)
            {
                if (found != null) return null;
                found = item;
            }
        return found;
    }

    public List<string> ValidateContent()
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in routes ?? new JourneyRouteDefinition[0])
        {
            if (item == null) { errors.Add("走向列表包含空元素。"); continue; }
            if (string.IsNullOrWhiteSpace(item.routeId) || !ids.Add(item.routeId)) errors.Add("走向 ID 为空或重复：" + item.routeId);
            if ((int)item.stage < 1 || (int)item.stage > 4) errors.Add("走向只允许童年到中年：" + item.routeId);
            if (string.IsNullOrWhiteSpace(item.title) || string.IsNullOrWhiteSpace(item.cardTitle)) errors.Add("走向或闪卡名称缺失：" + item.routeId);
            if (item.characterSprite == null && item.characterVisualPrefab == null) errors.Add("走向未配置角色视觉：" + item.routeId);
            if (item.collectionCard != null && item.collectionCard.previewStage != item.stage)
                errors.Add("图鉴卡面时期与走向不一致：" + item.routeId);
        }
        return errors;
    }
}

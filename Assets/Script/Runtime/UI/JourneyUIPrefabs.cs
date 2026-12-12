using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Life Journey/UI Prefabs", fileName = "JourneyUIPrefabs")]
public sealed class JourneyUIPrefabs : ScriptableObject
{
    public JourneyScreenView[] screens = new JourneyScreenView[0];
    public JourneyFlashcardItemView flashcardItem;
    public JourneyBossWarningView bossWarning;
    [Tooltip("卡片展示实例丢失 Rig 引用时使用；指向正式 CardPreview3DRig 预制体。")]
    public JourneyCardPreview3DRig cardPreviewRig;

    public static JourneyUIPrefabs Load() => Resources.Load<JourneyUIPrefabs>("JourneyUIPrefabs");
    public JourneyScreenView Find(JourneyScreenId screen) => Array.Find(screens, item => item != null && item.screen == screen);
}

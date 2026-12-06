using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Life Journey/UI Prefabs", fileName = "JourneyUIPrefabs")]
public sealed class JourneyUIPrefabs : ScriptableObject
{
    public JourneyScreenView[] screens = new JourneyScreenView[0];
    public JourneyFlashcardItemView flashcardItem;
    public JourneyBossWarningView bossWarning;

    public static JourneyUIPrefabs Load() => Resources.Load<JourneyUIPrefabs>("JourneyUIPrefabs");
    public JourneyScreenView Find(JourneyScreenId screen) => Array.Find(screens, item => item != null && item.screen == screen);
}

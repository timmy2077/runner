using System;
using System.Collections.Generic;
using UnityEngine;

public enum JourneyMusicContext
{
    MainMenu = 0, Infancy = 1, Childhood = 2, Adolescence = 3, YoungAdult = 4,
    MiddleAge = 5, OldAge = 6, Collection = 7, Ending = 8, Boss = 9
}

[CreateAssetMenu(menuName = "浮生六阶/音乐配置", fileName = "JourneyMusicSettings")]
public sealed class JourneyMusicSettings : ScriptableObject
{
    [Serializable]
    public sealed class Track
    {
        public JourneyMusicContext context;
        public string label;
        public AudioClip clip;
        public bool enabled = true;
        [Range(0, 1)] public float volume = .7f;
        public bool loop = true;
    }

    [Header("背景音乐（与设置中的音乐音量相乘）")]
    public bool musicEnabled = true;
    [Tooltip("加载页展示期间停止背景音乐；场景激活后按目标场景重新选曲。")]
    public bool muteDuringLoading = true;
    [Range(0, 1)] public float masterVolume = .65f;
    [Min(.05f)] public float crossfadeSeconds = 1.4f;
    [Header("自动降低音乐，让提示与音效更清楚")]
    [Range(0, 1)] public float pauseMultiplier = .55f;
    [Range(0, 1)] public float bossMultiplier = .7f;
    [Range(0, 1)] public float deathMultiplier = .18f;
    [Header("主界面／图鉴／Boss独立音乐与六时期音乐；结局无音乐")]
    public List<Track> tracks = new List<Track>();

    public Track Find(JourneyMusicContext context) => tracks.Find(t => t != null && t.context == context);
    public static JourneyMusicSettings Load() => Resources.Load<JourneyMusicSettings>("JourneyMusicSettings");
}

using System;
using System.Collections.Generic;
using UnityEngine;

// Authored clip references and mixing values. No paths or generated UI at runtime.
[CreateAssetMenu(menuName = "浮生六阶/音效配置", fileName = "JourneyAudioSettings")]
public sealed class JourneyAudioSettings : ScriptableObject
{
    public enum Domain { Interface, Gameplay, Ambience }

    [Serializable]
    public sealed class Sound
    {
        public string key;
        public string label;
        public AudioClip clip;
        public bool enabled = true;
        public Domain domain;
        [Range(0, 1)] public float volume = .5f;
        [Range(.5f, 2)] public float pitch = 1;
        [Min(0)] public float minimumInterval = .08f;
        [Range(1, 8)] public int maximumVoices = 2;
        public bool loop;
    }

    [Serializable]
    public sealed class StageSound
    {
        public LifeStage stage;
        public string label;
        public string footstepPrefix;
        [Range(1, 4)] public int footstepVariants = 4;
        [Min(.15f)] public float stepDistance = 1.1f;
        public string ambienceKey;
    }

    [Header("总设置（与设置界面中的音效音量相乘）")]
    public bool effectsEnabled = true;
    [Range(0, 1)] public float masterVolume = .8f;
    [Range(4, 32)] public int voiceCount = 20;
    public bool footstepsEnabled = true;
    [Tooltip("程序合成的环境草案，默认关闭；按需试听后启用。")]
    public bool ambienceEnabled;
    [Header("六时期脚步与环境")]
    public List<StageSound> stages = new List<StageSound>();
    [Header("完整音效表（英文 Key 与事件绑定，请保持唯一）")]
    public List<Sound> sounds = new List<Sound>();

    public Sound Find(string key) => sounds.Find(s => s != null && s.key == key);
    public StageSound FindStage(LifeStage stage) => stages.Find(s => s != null && s.stage == stage);
    public static JourneyAudioSettings Load() => Resources.Load<JourneyAudioSettings>("JourneyAudioSettings");
}

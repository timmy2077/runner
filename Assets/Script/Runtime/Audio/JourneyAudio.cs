using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// One persistent pool. Gameplay voices pause with gameplay; menu/letter voices use real time.
[DisallowMultipleComponent]
public sealed class JourneyAudio : MonoBehaviour
{
    sealed class Voice
    {
        public AudioSource source;
        public JourneyAudioSettings.Sound sound;
        public Object owner;
        public bool busy, paused;
        public float started;
    }

    public static JourneyAudio Instance { get; private set; }
    public JourneyAudioSettings Settings { get; private set; }
    public string LastPlayedKey { get; private set; }
    public int PlayingVoiceCount => voices.FindAll(v => v.busy && !v.paused && v.source.isPlaying).Count;
    public int PausedVoiceCount => voices.FindAll(v => v.busy && v.paused).Count;
    public int VoiceSourceCount => voices.Count;
    readonly List<Voice> voices = new List<Voice>();
    readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
    LifeJourneySession journey;
    int ambienceStage = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        journey = GetComponent<LifeJourneySession>();
        Settings = JourneyAudioSettings.Load();
        if (Settings == null) { Debug.LogError("缺少 Assets/Audio/Resources/JourneyAudioSettings.asset", this); return; }
        for (int i = 0; i < Mathf.Clamp(Settings.voiceCount, 4, 32); i++)
        {
            var root = new GameObject("AudioVoice" + (i + 1).ToString("00"));
            root.transform.SetParent(transform, false);
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            voices.Add(new Voice { source = source });
        }
        SceneManager.sceneLoaded += SceneLoaded;
    }

    public static bool Play(string key, Object owner = null) => Instance != null && Instance.PlaySound(key, owner);
    public static void Stop(string key, Object owner = null) { if (Instance != null) Instance.StopSound(key, owner); }

    public bool PlaySound(string key, Object owner = null)
    {
        if (Settings == null || !Settings.effectsEnabled) return false;
        var sound = Settings.Find(key);
        if (sound == null || !sound.enabled || sound.clip == null) return false;
        if (sound.domain != JourneyAudioSettings.Domain.Interface && (journey == null || !journey.IsPlaying)) return false;
        if (sound.domain == JourneyAudioSettings.Domain.Ambience && !Settings.ambienceEnabled) return false;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(key, out var last) && now - last < sound.minimumInterval) return false;
        Voice available = null, oldest = null;
        int count = 0;
        foreach (var voice in voices)
        {
            Reap(voice);
            if (!voice.busy) { if (available == null) available = voice; continue; }
            if (voice.sound.key == key) count++;
            if (voice.sound.domain == JourneyAudioSettings.Domain.Gameplay && !voice.paused && !voice.sound.loop
                && (oldest == null || voice.started < oldest.started)) oldest = voice;
        }
        if (count >= Mathf.Max(1, sound.maximumVoices)) return false;
        // Interface feedback may replace a gameplay voice under a busy barrage.
        if (available == null && sound.domain == JourneyAudioSettings.Domain.Interface) available = oldest;
        if (available == null) return false;
        available.source.Stop();
        available.sound = sound; available.owner = owner;
        available.busy = true; available.paused = false; available.started = now;
        available.source.clip = sound.clip;
        available.source.loop = sound.loop;
        available.source.pitch = sound.pitch;
        available.source.volume = Volume(sound);
        available.source.Play();
        lastPlayed[key] = now;
        LastPlayedKey = key;
        return true;
    }

    public void StopSound(string key, Object owner = null)
    {
        foreach (var voice in voices)
            if (voice.busy && voice.sound.key == key && (owner == null || ReferenceEquals(voice.owner, owner))) Release(voice);
    }

    public void StopAll()
    {
        foreach (var voice in voices) Release(voice);
        lastPlayed.Clear();
        ambienceStage = -1;
    }

    // Gameplay is stopped on scene changes; interface tails may finish over a loading screen.
    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        foreach (var voice in voices)
            if (voice.busy && voice.sound.domain != JourneyAudioSettings.Domain.Interface) Release(voice);
        lastPlayed.Clear();
        ambienceStage = -1;
    }

    float Volume(JourneyAudioSettings.Sound sound) => Mathf.Clamp01(sound.volume) * Settings.masterVolume
        * (journey != null && journey.UI != null ? journey.UI.EffectsVolume : 1);

    public void RefreshVolumes()
    {
        if (Settings == null) return;
        foreach (var voice in voices) if (voice.busy) voice.source.volume = Volume(voice.sound);
    }

    void Update()
    {
        if (Settings == null) return;
        bool playing = journey != null && journey.IsPlaying;
        bool discard = journey == null || !journey.IsStageScene || journey.State == JourneyState.Loading
            || journey.State == JourneyState.Dying || journey.State == JourneyState.Dead
            || journey.State == JourneyState.Transition || journey.State == JourneyState.Ending;
        bool hasAmbience = false;
        foreach (var voice in voices)
        {
            Reap(voice);
            if (!voice.busy) continue;
            var sound = voice.sound;
            if (!Settings.effectsEnabled || !sound.enabled || (sound.domain != JourneyAudioSettings.Domain.Interface && discard)
                || (sound.domain == JourneyAudioSettings.Domain.Ambience && !Settings.ambienceEnabled))
            { Release(voice); continue; }
            if (sound.domain == JourneyAudioSettings.Domain.Ambience) hasAmbience = true;
            if (sound.domain != JourneyAudioSettings.Domain.Interface)
            {
                if (!playing && !voice.paused) { voice.source.Pause(); voice.paused = true; }
                else if (playing && voice.paused) { voice.source.UnPause(); voice.paused = false; }
            }
            voice.source.volume = Volume(sound);
        }
        if (!hasAmbience) ambienceStage = -1;
        if (playing && Settings.effectsEnabled && Settings.ambienceEnabled && ambienceStage != journey.StageIndex)
        {
            var stage = Settings.FindStage(journey.Profile.stage);
            if (stage != null && PlaySound(stage.ambienceKey)) ambienceStage = journey.StageIndex;
        }
    }

    static void Reap(Voice voice)
    {
        if (voice.busy && !voice.paused && !voice.source.isPlaying) Release(voice);
    }
    static void Release(Voice voice)
    {
        voice.source.Stop(); voice.source.clip = null;
        voice.busy = voice.paused = false; voice.sound = null; voice.owner = null;
    }
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        if (Instance == this) Instance = null;
    }
}

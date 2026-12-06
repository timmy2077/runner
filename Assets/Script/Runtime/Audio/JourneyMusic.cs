using UnityEngine;

// Two persistent 2D sources crossfade using real time, including during paused menus.
[DisallowMultipleComponent]
public sealed class JourneyMusic : MonoBehaviour
{
    public static JourneyMusic Instance { get; private set; }
    public JourneyMusicSettings Settings { get; private set; }
    public JourneyMusicContext CurrentContext { get; private set; }
    public AudioClip CurrentClip => active >= 0 ? sources[active].clip : null;
    public int SourceCount => sources.Length;
    public bool IsCrossfading => weights[0] > .001f && weights[1] > .001f;
    readonly AudioSource[] sources = new AudioSource[2];
    readonly float[] weights = new float[2];
    readonly JourneyMusicSettings.Track[] entries = new JourneyMusicSettings.Track[2];
    LifeJourneySession journey;
    int active = -1;
    bool hasContext;
    float duck = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        journey = GetComponentInParent<LifeJourneySession>();
        Settings = JourneyMusicSettings.Load();
        if (Settings == null) { Debug.LogError("缺少 Assets/Audio/Resources/JourneyMusicSettings.asset", this); return; }
        for (int i = 0; i < sources.Length; i++)
        {
            var root = new GameObject("MusicSource" + (i + 1).ToString("00"));
            root.transform.SetParent(transform, false);
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.dopplerLevel = 0;
            source.priority = 64;
            source.volume = 0;
            sources[i] = source;
        }
    }

    // EncounterActive also checks IsPlaying; use the encounter itself so pause/choices
    // and the death fade retain the Boss cue instead of briefly switching to stage music.
    bool BossPresent => journey.IsStageScene && journey.Encounter != null && journey.Encounter.IsPresent
        && (journey.State == JourneyState.Playing || journey.State == JourneyState.Paused
            || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult
            || journey.State == JourneyState.Dying || journey.State == JourneyState.Dead);

    JourneyMusicContext ResolveContext()
    {
        if (journey.Events != null && journey.Events.Routes != null && journey.Events.Routes.IsCollectionOpen)
            return JourneyMusicContext.Collection;
        if (journey.State == JourneyState.Ending) return JourneyMusicContext.Ending;
        var boss = Settings.Find(JourneyMusicContext.Boss);
        if (BossPresent && boss != null && boss.enabled && boss.clip != null)
            return JourneyMusicContext.Boss;
        if (journey.IsStageScene && journey.Profile != null)
            return (JourneyMusicContext)((int)journey.Profile.stage + 1);
        return JourneyMusicContext.MainMenu;
    }

    void Update()
    {
        if (journey == null || Settings == null) return;
        if (!Settings.musicEnabled) { StopMusic(); return; }
        // Loading screen is silent; destination cue starts once the scene is activated.
        if (Settings.muteDuringLoading && journey.State == JourneyState.Loading) { StopMusic(); return; }
        var context = ResolveContext();
        var track = Settings.Find(context);
        var wanted = track != null && track.enabled ? track.clip : null;
        if (!hasContext || context != CurrentContext || wanted != CurrentClip)
            Switch(context, track);

        float rate = Time.unscaledDeltaTime / Mathf.Max(.05f, Settings.crossfadeSeconds);
        for (int i = 0; i < sources.Length; i++)
        {
            weights[i] = Mathf.MoveTowards(weights[i], i == active ? 1 : 0, rate);
            if (i != active && weights[i] <= 0 && sources[i].clip != null)
            { sources[i].Stop(); sources[i].clip = null; entries[i] = null; }
            if (entries[i] != null) sources[i].loop = entries[i].loop;
        }
        float target = journey.State == JourneyState.Dying || journey.State == JourneyState.Dead ? Settings.deathMultiplier
            : journey.State == JourneyState.Paused || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult ? Settings.pauseMultiplier
            : BossPresent ? Settings.bossMultiplier : 1;
        duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * 1.5f);
        RefreshVolumes();
    }

    void Switch(JourneyMusicContext context, JourneyMusicSettings.Track track)
    {
        CurrentContext = context; hasContext = true;
        var clip = track != null && track.enabled ? track.clip : null;
        if (clip == null) { active = -1; return; }
        // Returning quickly to a still-fading cue reverses the fade without restarting it.
        for (int i = 0; i < sources.Length; i++)
            if (sources[i].clip == clip && sources[i].isPlaying)
            { active = i; entries[i] = track; return; }
        int next = active < 0 ? 0 : 1 - active;
        if (weights[0] > .001f && weights[1] > .001f) next = weights[0] <= weights[1] ? 0 : 1;
        sources[next].Stop(); sources[next].clip = clip;
        sources[next].loop = track.loop; sources[next].volume = 0;
        weights[next] = 0; entries[next] = track; active = next;
        sources[next].Play();
    }

    public void RefreshVolumes()
    {
        if (Settings == null) return;
        float slider = journey != null && journey.UI != null ? journey.UI.MusicVolume : 1;
        for (int i = 0; i < sources.Length; i++)
            if (sources[i] != null) sources[i].volume = Settings.musicEnabled && entries[i] != null && entries[i].enabled
                ? Mathf.Clamp01(entries[i].volume) * Settings.masterVolume * slider * weights[i] * duck : 0;
    }

    public void StopMusic()
    {
        active = -1; hasContext = false; duck = 1;
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null) { sources[i].Stop(); sources[i].clip = null; }
            weights[i] = 0; entries[i] = null;
        }
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
}

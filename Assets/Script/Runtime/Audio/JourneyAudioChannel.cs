using UnityEngine;

// Explicit channel is editable; Auto treats looping sources as music and one-shots as effects.
[RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
public sealed class JourneyAudioChannel : MonoBehaviour
{
    public enum Channel { Auto, Music, Effects }
    public Channel channel;
    AudioSource[] sources;
    float[] originalVolumes;
    void Awake() { sources = GetComponents<AudioSource>(); originalVolumes = new float[sources.Length]; for (int i = 0; i < sources.Length; i++) originalVolumes[i] = sources[i].volume; Apply(); }
    void OnEnable() { if (sources != null) Apply(); }
    public void Apply()
    {
        var ui = LifeJourneySession.Instance != null ? LifeJourneySession.Instance.UI : null;
        if (sources == null || ui == null) return;
        for (int i = 0; i < sources.Length; i++)
        {
            var source = sources[i];
            bool music = channel == Channel.Music || (channel == Channel.Auto && source.loop);
            source.volume = originalVolumes[i] * (music ? ui.MusicVolume : ui.EffectsVolume);
        }
    }
    public static void RefreshSources()
    {
        foreach (var source in Object.FindObjectsOfType<AudioSource>(true))
        {
            // The pooled service applies its own per-clip levels and the effects slider once.
            if (source.GetComponentInParent<JourneyAudio>() != null) continue;
            var binding = source.GetComponent<JourneyAudioChannel>();
            if (binding == null) binding = source.gameObject.AddComponent<JourneyAudioChannel>();
            binding.Apply();
        }
        JourneyAudio.Instance?.RefreshVolumes();
        JourneyMusic.Instance?.RefreshVolumes();
    }
}

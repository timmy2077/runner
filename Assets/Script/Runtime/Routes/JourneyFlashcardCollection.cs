using System;
using System.Collections.Generic;
using UnityEngine;

// Session memory only, cleared whenever the application or Play Mode starts.
public class JourneyFlashcardData
{
    public List<string> unlocked = new List<string>();
    public bool Unlock(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || unlocked.Contains(id)) return false;
        unlocked.Add(id);
        return true;
    }
    public bool Contains(string id) => unlocked.Contains(id);
}

public static class JourneyFlashcardCollection
{
    static string Key => Array.IndexOf(Environment.GetCommandLineArgs(), "-journeySmoke") >= 0
        ? "smoke" : LifeJourneySession.Instance != null && LifeJourneySession.Instance.IsTestRun
        ? "test" : "normal";
    static readonly Dictionary<string, JourneyFlashcardData> caches = new Dictionary<string, JourneyFlashcardData>();
    public static JourneyFlashcardData Data
    {
        get
        {
            JourneyFlashcardData cache;
            if (caches.TryGetValue(Key, out cache)) return cache;
            cache = new JourneyFlashcardData();
            caches[Key] = cache;
            return cache;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSession() { caches.Clear(); }
    public static bool Unlock(string id) => Data.Unlock(id);
    // Test collections are kept separate from normal play, but this explicit preview
    // action fills both so entering a stage from F8 does not hide the unlocked cards.
    public static int UnlockAllConfiguredForTesting(LifeJourneySettings campaign, JourneyRouteSettings routes)
    {
        if (!JourneyDebugTools.Available) return 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (campaign != null && campaign.stages != null)
            for (int i = 0; i < campaign.stages.Length; i++)
            {
                var stage = campaign.stages[i];
                if (stage == null) continue;
                ids.Add("stage_" + i);
                if (campaign.demonSettings != null && campaign.demonSettings.Find(stage.demon) != null)
                    ids.Add("boss_" + i);
            }
        foreach (var route in routes != null && routes.routes != null ? routes.routes : new JourneyRouteDefinition[0])
            if (route != null && !string.IsNullOrWhiteSpace(route.routeId)) ids.Add(route.routeId);
        int added = 0;
        string current = Key;
        foreach (string key in new HashSet<string> { current, "normal", "test" })
        {
            if (!caches.TryGetValue(key, out var data)) caches[key] = data = new JourneyFlashcardData();
            foreach (string id in ids)
                if (data.Unlock(id) && key == current) added++;
        }
        return added;
    }
    public static void Clear()
    {
        caches[Key] = new JourneyFlashcardData();
    }
}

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
    public static void Clear()
    {
        caches[Key] = new JourneyFlashcardData();
    }
}

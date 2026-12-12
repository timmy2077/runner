using System.Collections.Generic;
using UnityEngine;

// Current-life ending sequence. It never writes a save or replaces an authored UI layout.
[DefaultExecutionOrder(250)]
public sealed class JourneyOldAgeDanmaku : MonoBehaviour
{
    enum Phase { Waiting, Memories, Wishes, Input, LastWords, Finished }
    Phase phase;
    LifeJourneySession session;
    JourneyRunState owner;
    JourneyOldAgeDanmakuSettings settings;
    JourneyOldAgeDanmakuView view;
    float elapsed, nextPair, nextWish;
    float resolvedMemorySpeed;
    float[] rowReady, rowSpeeds;
    int memoryIndex, wishIndex;
    readonly List<string> shuffledWishes = new List<string>();
    sealed class Pending { public float at, row; public string text; }
    readonly List<Pending> pending = new List<Pending>();
    public bool ControlsEnding => settings != null && session != null && session.Profile != null
        && session.Profile.stage == LifeStage.OldAge && phase != Phase.Finished;
    public float BeforeFarewellProgress => 1 - (settings != null ? Mathf.Clamp(settings.farewellRoutePortion, .01f, .25f) : .05f);
    public float RouteProgress
    {
        get
        {
            if (phase == Phase.Finished) return BeforeFarewellProgress;
            if (settings == null || view == null) return 0;
            int total = 1; // The player's final line is part of the route too.
            if (settings.memories != null)
                foreach (var memory in settings.memories) if (memory != null) total += 2;
            if (settings.wishes != null && System.Array.Exists(settings.wishes, text => !string.IsNullOrWhiteSpace(text)))
                total += Mathf.Clamp(settings.crowdCount, 0, 500);
            return BeforeFarewellProgress * Mathf.Clamp01(view.PlayedLineCount / total);
        }
    }

    void Awake() { session = GetComponent<LifeJourneySession>(); settings = JourneyOldAgeDanmakuSettings.Load(); }

    void ResetSequence()
    {
        if (view != null) Destroy(view.gameObject);
        view = null;
        pending.Clear();
        owner = session.Run;
        phase = Phase.Waiting;
        elapsed = nextPair = nextWish = 0;
        memoryIndex = wishIndex = 0;
    }

    public void ResetForStage() => ResetSequence();

    void Update() => Advance(Time.deltaTime);

    // Uses the same game-time clock as running; also supports isolated sequence validation.
    public void Advance(float seconds)
    {
        if (owner != session.Run || session.Profile == null || session.Profile.stage != LifeStage.OldAge)
        {
            if (view != null || owner != session.Run) ResetSequence();
            return;
        }
        if (settings == null || !session.IsPlaying || session.UI.IsShowingDialog || session.Course == null) return;
        if (view == null)
        {
            var prefab = Resources.Load<JourneyOldAgeDanmakuView>("JourneyUI/OldAge/OldAgeDanmakuPanel");
            if (prefab == null) { Debug.LogError("缺少老年期弹幕预制体。", this); enabled = false; return; }
            view = Instantiate(prefab, transform);
            Canvas.ForceUpdateCanvases();
        }
        if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
        elapsed += seconds;
        view.Advance(seconds);
        if (phase == Phase.Waiting && elapsed >= Mathf.Max(0, settings.startDelay))
        {
            resolvedMemorySpeed = Mathf.Max(50, settings.memorySpeed);
            if (settings.memories != null)
                foreach (var memory in settings.memories)
                {
                    if (memory == null) continue;
                    float width = Mathf.Max(view.Measure(Resolve(memory.firstLine, memory)), view.Measure(Resolve(memory.secondLine, memory)));
                    resolvedMemorySpeed = Mathf.Max(resolvedMemorySpeed, (width + settings.horizontalGap)
                        / Mathf.Max(.1f, settings.pairInterval - settings.lineDelay));
                }
            resolvedMemorySpeed *= Mathf.Clamp(settings.speedMultiplier, .1f, 2);
            phase = Phase.Memories; nextPair = elapsed;
        }
        if (phase == Phase.Memories) UpdateMemories();
        else if (phase == Phase.Wishes) UpdateWishes();
        else if (phase == Phase.LastWords && view.ActiveCount == 0)
        {
            phase = Phase.Finished;
            session.FinishOldAgeReflection();
            Destroy(view.gameObject);
            view = null;
        }
    }

    void UpdateMemories()
    {
        int count = settings.memories != null ? settings.memories.Length : 0;
        if (memoryIndex < count && elapsed >= nextPair)
        {
            var memory = settings.memories[memoryIndex++];
            nextPair = elapsed + Mathf.Max(.3f, settings.pairInterval);
            if (memory != null)
            {
                bool upperFirst = Random.value < .5f;
                pending.Add(new Pending { at = elapsed + (upperFirst ? 0 : settings.lineDelay), row = .66f, text = Resolve(memory.firstLine, memory) });
                pending.Add(new Pending { at = elapsed + (upperFirst ? settings.lineDelay : 0), row = .28f, text = Resolve(memory.secondLine, memory) });
                float width = Mathf.Max(view.Measure(Resolve(memory.firstLine, memory)), view.Measure(Resolve(memory.secondLine, memory)));
                nextPair = Mathf.Max(nextPair, elapsed + settings.lineDelay + (width + settings.horizontalGap) / resolvedMemorySpeed);
            }
        }
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (pending[i].at > elapsed) continue;
            var line = pending[i];
            // Each row must clear its own text width before the next pair enters.
            view.Emit(line.text, line.row, resolvedMemorySpeed, Color.white);
            pending.RemoveAt(i);
        }
        if (memoryIndex >= count && pending.Count == 0 && view.ActiveCount == 0) BeginWishes();
    }

    string Resolve(string text, JourneyLifeMemory memory)
    {
        string trait = memory.fallbackTrait;
        string routeTitle = "自己的道路";
        if (owner.lifeEvents != null && owner.lifeEvents.choices != null)
            foreach (var choice in owner.lifeEvents.choices)
                if (choice != null && choice.stageIndex == (int)memory.stage)
                {
                    if (!string.IsNullOrWhiteSpace(choice.traitName)) trait = choice.traitName;
                    if (!string.IsNullOrWhiteSpace(choice.routeId))
                    {
                        var route = JourneyRouteSettings.Load()?.Find(choice.routeId);
                        if (route != null) routeTitle = route.title;
                    }
                }
        return (text ?? "").Replace("{name}", string.IsNullOrWhiteSpace(owner.playerName) ? "你" : owner.playerName)
            .Replace("{trait}", trait ?? "勇气").Replace("{route}", routeTitle).Replace("{boss}", memory.opponent ?? "困难");
    }

    void BeginWishes()
    {
        phase = Phase.Wishes;
        shuffledWishes.Clear();
        if (settings.wishes != null)
            foreach (var wish in settings.wishes) if (!string.IsNullOrWhiteSpace(wish)) shuffledWishes.Add(wish);
        for (int i = shuffledWishes.Count - 1; i > 0; i--)
        { int j = Random.Range(0, i + 1); string value = shuffledWishes[i]; shuffledWishes[i] = shuffledWishes[j]; shuffledWishes[j] = value; }
        rowReady = new float[Mathf.Clamp(settings.crowdRows, 2, 12)];
        rowSpeeds = new float[rowReady.Length];
        for (int i = 0; i < rowSpeeds.Length; i++)
            rowSpeeds[i] = Random.Range(Mathf.Max(50, settings.crowdSpeed.x), Mathf.Max(50, settings.crowdSpeed.y))
                * Mathf.Clamp(settings.speedMultiplier, .1f, 2);
        nextWish = elapsed;
    }

    void UpdateWishes()
    {
        int total = shuffledWishes.Count > 0 ? Mathf.Clamp(settings.crowdCount, 0, 500) : 0;
        if (wishIndex < total && elapsed >= nextWish && view.ActiveCount < Mathf.Clamp(settings.maxConcurrent, 1, 80))
        {
            int row = -1, start = Random.Range(0, rowReady.Length);
            for (int i = 0; i < rowReady.Length; i++)
            { int candidate = (start + i) % rowReady.Length; if (rowReady[candidate] <= elapsed) { row = candidate; break; } }
            if (row >= 0)
            {
                string text = shuffledWishes[wishIndex++ % shuffledWishes.Count];
                view.Emit(text, row / (float)(rowReady.Length - 1), rowSpeeds[row], Color.white);
                rowReady[row] = elapsed + (view.Measure(text) + settings.horizontalGap) / rowSpeeds[row];
                nextWish = elapsed + Mathf.Max(.03f, settings.crowdInterval);
            }
        }
        if (wishIndex >= total && view.ActiveCount == 0)
        {
            phase = Phase.Input;
            session.BeginOldAgeReflectionInput();
            view.ClearLines();
            view.ShowInput(settings.maxInputCharacters, Confirm);
        }
    }

    void Confirm(string text)
    {
        if (phase != Phase.Input || session.Run != owner) return;
        owner.lastWords = text;
        view.ClearLines();
        phase = Phase.LastWords;
        session.ResumeOldAgeReflection();
        view.Emit(text, .5f, Mathf.Max(50, settings.finalSpeed) * Mathf.Clamp(settings.speedMultiplier, .1f, 2), settings.finalColor);
    }
}

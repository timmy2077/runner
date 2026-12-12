using System;

// Current run only. No codec, file path, load or write API exists.
public class JourneyRunState
{
    public int stageIndex;
    public string playerName = "";
    public int completedStages;
    public int demonMask;
    public int routeSeed;
    public int deaths;
    // Four basic controls and the childhood route skill. No disk save.
    public int tutorialUnlockMask;
    public float elapsedSeconds;
    public bool finished;
    public string lastWords = "";
    // Runtime choices only. This object is discarded on rebirth or return to menu.
    public LifeEventState lifeEvents = new LifeEventState();
    public bool IsValid => stageIndex >= 0 && stageIndex < 6 && deaths >= 0 && !float.IsNaN(elapsedSeconds) && !float.IsInfinity(elapsedSeconds) && elapsedSeconds >= 0 && completedStages >= 0 && completedStages <= 63 && demonMask >= 0 && demonMask <= 63 && (!finished || (stageIndex == 5 && completedStages == 63))
        && tutorialUnlockMask >= 0 && tutorialUnlockMask <= 31
        && (lifeEvents == null || (lifeEvents.IsValid && (lifeEvents.pending == null || (!finished && lifeEvents.pending.stageIndex == stageIndex))));

}

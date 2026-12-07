using System;

// Current run only. No codec, file path, load or write API exists.
public class JourneyRunState
{
    public int stageIndex;
    public string playerName = "";
    public int completedStages;
    public int memoryMask;
    public int demonMask;
    public int routeSeed;
    public int deaths;
    // Four basic controls are taught separately. New life starts locked; no disk save.
    public int tutorialUnlockMask;
    public float elapsedSeconds;
    public bool finished;
    // Runtime choices only. This object is discarded on rebirth or return to menu.
    public LifeEventState lifeEvents = new LifeEventState();
    public bool IsValid => stageIndex >= 0 && stageIndex < 6 && deaths >= 0 && !float.IsNaN(elapsedSeconds) && !float.IsInfinity(elapsedSeconds) && elapsedSeconds >= 0 && completedStages >= 0 && completedStages <= 63 && demonMask >= 0 && demonMask <= 63 && memoryMask >= 0 && memoryMask < (1 << 18) && (!finished || (stageIndex == 5 && completedStages == 63))
        && tutorialUnlockMask >= 0 && tutorialUnlockMask <= 15
        && (lifeEvents == null || (lifeEvents.IsValid && (lifeEvents.pending == null || (!finished && lifeEvents.pending.stageIndex == stageIndex))));

    public bool HasMemory(int stage, int slot) => (memoryMask & (1 << (stage * 3 + slot))) != 0;
    public bool Remember(int stage, int slot)
    {
        if (stage < 0 || stage > 5 || slot < 0 || slot > 2 || HasMemory(stage, slot))
            return false;
        memoryMask |= 1 << (stage * 3 + slot);
        return true;
    }

    public int MemoryCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < 18; i++)
                if ((memoryMask & (1 << i)) != 0)
                    count++;
            return count;
        }
    }
}


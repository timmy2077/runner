using System;

public enum BossLaneDashPhase { Rush, Hidden, Return, Complete }

public struct BossLaneDashSample
{
    public BossLaneDashPhase phase;
    public float rushProgress, returnProgress;
}

// Pure timing and path math: never sweep the teleport or return segment for damage.
public static class BossLaneDashTimeline
{
    public static BossLaneDashSample Sample(float elapsed, float rush, float hidden, float returning)
    {
        rush = Math.Max(.05f, rush);
        hidden = Math.Max(0, hidden);
        returning = Math.Max(.05f, returning);
        return new BossLaneDashSample
        {
            phase = elapsed < rush ? BossLaneDashPhase.Rush
                : elapsed < rush + hidden ? BossLaneDashPhase.Hidden
                : elapsed < rush + hidden + returning ? BossLaneDashPhase.Return : BossLaneDashPhase.Complete,
            rushProgress = Clamp01(elapsed / rush),
            returnProgress = Clamp01((elapsed - rush - hidden) / returning)
        };
    }

    public static float CenterX(BossLaneDashSample sample, float startX, float leftOutside, float rightOutside, float homeX)
    {
        if (sample.phase == BossLaneDashPhase.Rush)
            return startX + (leftOutside - startX) * sample.rushProgress;
        if (sample.phase == BossLaneDashPhase.Hidden) return leftOutside;
        float t = sample.returnProgress;
        float eased = 1 - (1 - t) * (1 - t) * (1 - t);
        return rightOutside + (homeX - rightOutside) * eased;
    }

    static float Clamp01(float value) => Math.Max(0, Math.Min(1, value));
}

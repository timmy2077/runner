using System;

public static class BossLaneDashTests
{
    static int assertions;
    static void Check(bool value, string message) { assertions++; if (!value) throw new Exception(message); }
    static bool Close(float a, float b) => Math.Abs(a - b) < .0001f;
    public static int Main()
    {
        const float rush = .22f, gap = .08f, back = .35f;
        var first = BossLaneDashTimeline.Sample(0, rush, gap, back);
        Check(first.phase == BossLaneDashPhase.Rush && Close(first.rushProgress, 0), "Rush starts at windup position.");
        Check(Close(BossLaneDashTimeline.CenterX(first, 6, -12, 12, 5), 6), "No jump at rush start.");
        float previous = 6;
        for (int i = 0; i < 22; i++)
        {
            var frame = BossLaneDashTimeline.Sample(i * .01f, rush, gap, back);
            float x = BossLaneDashTimeline.CenterX(frame, 6, -12, 12, 5);
            Check(x <= previous && frame.phase == BossLaneDashPhase.Rush, "Outbound must keep moving left.");
            previous = x;
        }
        var hidden = BossLaneDashTimeline.Sample(.25f, rush, gap, back);
        Check(hidden.phase == BossLaneDashPhase.Hidden && Close(hidden.rushProgress, 1), "Disappear only after crossing left edge.");
        Check(Close(BossLaneDashTimeline.CenterX(hidden, 6, -12, 12, 5), -12), "Gap stays outside left edge.");
        var reenter = BossLaneDashTimeline.Sample(rush + gap, rush, gap, back);
        Check(reenter.phase == BossLaneDashPhase.Return, "Return follows the hidden interval.");
        Check(Close(BossLaneDashTimeline.CenterX(reenter, 6, -12, 12, 5), 12), "Reappear outside RIGHT edge.");
        previous = 12;
        for (int i = 0; i < 35; i++)
        {
            var frame = BossLaneDashTimeline.Sample(rush + gap + i * .01f, rush, gap, back);
            float x = BossLaneDashTimeline.CenterX(frame, 6, -12, 12, 5);
            Check(x <= previous && x >= 5, "Return must ease to original position without overshoot.");
            previous = x;
        }
        var skipped = BossLaneDashTimeline.Sample(5, rush, gap, back);
        Check(skipped.phase == BossLaneDashPhase.Complete && Close(skipped.rushProgress, 1), "Skipped frames still expose full outbound sweep.");
        Check(Close(BossLaneDashTimeline.CenterX(skipped, 6, -12, 12, 5), 5), "Completion returns exactly home.");
        var zero = BossLaneDashTimeline.Sample(0, 0, 0, 0);
        Check(!float.IsNaN(zero.rushProgress) && !float.IsNaN(zero.returnProgress), "Invalid zero durations must not produce NaN.");
        Console.WriteLine(assertions + " lane dash timeline assertions passed.");
        return 0;
    }
}

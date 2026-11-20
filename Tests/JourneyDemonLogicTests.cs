using System;

// Pure logic checks: all attacks have a visible response route, no infancy/old-age challenge,
// and stationary, walking and sprinting players never force an out-of-range lane.
public static class JourneyDemonLogicTests
{
    public static int Run()
    {
        int assertions = 0;
        foreach (MindDemon demon in Enum.GetValues(typeof(MindDemon)))
            foreach (float speed in new[] { 0.1f, 2.5f, 5.0f, 8.0f })
                foreach (int lane in new[] { 0, 1 })
                    for (int sequence = 0; sequence < 12; sequence++)
                    {
                        var strikes = JourneyDemonPatterns.Build(demon, sequence, 100, speed, 2.4f, lane);
                        bool challenge = demon != MindDemon.None && demon != MindDemon.Death;
                        Check(challenge ? strikes.Length == 1 : strikes.Length == 0, "Boss challenge must leave one lane open.", ref assertions);
                        foreach (var strike in strikes)
                        {
                            Check(strike.lane == lane && strike.lane >= 0 && strike.lane < 2, "Attack targeted the wrong lane.", ref assertions);
                            Check(strike.x > 100 && strike.width > 0 && strike.height > 0, "Attack has invalid warning geometry.", ref assertions);
                            if (strike.projectile) Check(strike.projectileSpeed > 0 && strike.height <= 0.5f, "Water projectile cannot be cleared with a normal jump.", ref assertions);
                            if (strike.kind == JourneyObstacle.Step) Check(strike.height <= 0.35f, "Shadow stretch exceeds the single-jump response.", ref assertions);
                        }
                    }
        var clamped = JourneyDemonPatterns.Build(MindDemon.Fear, 0, 0, 3, 2, -4);
        Check(clamped[0].lane == 0, "Invalid lane should be clamped into the two-lane course.", ref assertions);
        Check(!new JourneyDemonDefinition { demon = MindDemon.Death, title = "死亡" }.IsValid, "Old age incorrectly accepts a Boss definition.", ref assertions);
        Check(!new JourneyDemonDefinition { demon = MindDemon.Fear, title = "恐惧", arenaEndProgress = 0.5f, startProgress = 0.7f }.IsValid, "Inverted challenge bounds should fail validation.", ref assertions);
        return assertions;
    }
    static void Check(bool condition, string message, ref int assertions)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
}

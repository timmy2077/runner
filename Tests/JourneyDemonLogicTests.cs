using System;

// Water fires once per lane in a random order; other attacks leave a lane open. No infancy/old-age challenge,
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
                        bool water = demon == MindDemon.Fear && sequence % 2 == 0;
                        Check(strikes.Length == (water ? 2 : challenge ? 1 : 0), "Water must cover both lanes; other attacks use one lane.", ref assertions);
                        if (water)
                        {
                            Check(strikes[0].lane != strikes[1].lane, "Water volley is missing a lane.", ref assertions);
                            Check(strikes[0].projectileOrder == 0 && strikes[1].projectileOrder == 1, "Water must retain its chosen warning/firing order.", ref assertions);
                            Check(strikes[0].x == strikes[1].x && strikes[0].projectileSpeed == strikes[1].projectileSpeed,
                                "Two-lane shots must launch from the same position at the same speed.", ref assertions);
                        }
                        foreach (var strike in strikes)
                        {
                            Check(strike.lane >= 0 && strike.lane < 2 && (water || strike.lane == lane), "Attack targeted the wrong lane.", ref assertions);
                            Check(strike.x > 100 && strike.width > 0 && strike.height > 0, "Attack has invalid warning geometry.", ref assertions);
                            if (strike.projectile) Check(strike.projectileSpeed > 0 && strike.height <= 0.5f, "Water projectile cannot be cleared with a normal jump.", ref assertions);
                            if (!strike.projectile && strike.height < 1) Check(strike.height <= 0.35f, "Shadow stretch exceeds the single-jump response.", ref assertions);
                        }
                    }
        var clamped = JourneyDemonPatterns.Build(MindDemon.Fear, 1, 0, 3, 2, -4);
        Check(clamped[0].lane == 0, "Invalid lane should be clamped into the two-lane course.", ref assertions);
        Check(!new JourneyDemonDefinition { demon = MindDemon.Death, title = "死亡" }.IsValid, "Old age incorrectly accepts a Boss definition.", ref assertions);
        Check(!new JourneyDemonDefinition { demon = MindDemon.Fear, title = "恐惧", arenaEndProgress = 0.5f, startProgress = 0.7f }.IsValid, "Inverted challenge bounds should fail validation.", ref assertions);
        Check(!new JourneyDemonDefinition { demon = MindDemon.Fear, title = "恐惧", projectileIntervalSeconds = 0 }.IsValid, "Zero projectile interval must fail validation.", ref assertions);
        for (int lane = 0; lane < 2; lane++)
            for (int sequence = 0; sequence < 8; sequence++)
            {
                var plan = JourneyDemonPatterns.Build(MindDemon.Anxiety, sequence, 10, 3.8f, 2, lane, true);
                Check(plan.Length == 1 && plan[0].lane == lane, "Paper spray must lock exactly one selected lane.", ref assertions);
                Check(plan[0].paperSpray == (sequence % 2 == 0), "Paper spray must alternate with the existing shadow attack.", ref assertions);
                Check(plan[0].projectile == plan[0].paperSpray && !plan[0].laneDash,
                    "Paper spray incorrectly selected a shadow collider or Boss rush.", ref assertions);
            }
        Check(!new BossPaperSpraySettings { enabled = true }.IsValid, "Enabled paper spray must require its editable projectile prefab.", ref assertions);
        Check(new BossPaperSpraySettings().IsValid, "Disabled paper spray must preserve existing Boss configurations.", ref assertions);
        foreach (int count in new[] {3,4,5,28,60,90,180,600,601})
            for (int first = 0; first < 2; first++)
            {
                var spray = new BossPaperSpraySettings { count = count, turnTwice = true, intervalSeconds = .06f };
                int turns = 0, previous = spray.LaneForShot(0, first);
                Check(previous == first, "Turning spray lost its randomized first lane.", ref assertions);
                for (int i = 1; i < count; i++)
                {
                    int lane = spray.LaneForShot(i, first);
                    if (lane != previous) turns++;
                    previous = lane;
                }
                Check(turns == 2 && previous == first, "Count changed the fixed A-B-A turn count.", ref assertions);
                Check(spray.EmissionCount == count && Math.Abs(spray.Duration - (count-1)*.06f) < .001f,
                    "Count was capped or did not extend spray duration.", ref assertions);
                for (int segment = 1; segment <= 2; segment++)
                {
                    int boundary = spray.FirstShotOfSegment(segment);
                    Check(spray.SegmentForShot(boundary-1) == segment-1 && spray.SegmentForShot(boundary) == segment,
                        "Turn boundary skips a segment when count is not divisible by three.", ref assertions);
                }
            }
        var firstLanes = new System.Collections.Generic.HashSet<int>();
        for (int seed = 0; seed < 32; seed++)
        {
            UnityEngine.Random.InitState(seed);
            firstLanes.Add(JourneyDemonPatterns.Build(MindDemon.Anxiety, 0, 10, 3.8f, 2, 0, true, true)[0].lane);
        }
        Check(firstLanes.Count == 2, "Large dragon does not randomly choose both possible first lanes.", ref assertions);
        return assertions;
    }
    static void Check(bool condition, string message, ref int assertions)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
}

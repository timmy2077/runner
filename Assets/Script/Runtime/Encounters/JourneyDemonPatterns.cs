using UnityEngine;

public struct JourneyDemonStrike
{
    public float x, width, travel, height, projectileSpeed;
    public int lane, projectileOrder;
    public bool projectile, laneDash, paperSpray;
}

// Each water volley randomly picks its first lane; other attacks target one lane.
public static class JourneyDemonPatterns
{
    public static JourneyDemonStrike[] Build(MindDemon demon, int sequence, float playerX, float speed, float warningSeconds, int targetLane, bool enablePaperSpray = false, bool turnPaperSprayTwice = false)
    {
        if (demon == MindDemon.None || demon == MindDemon.Death) return new JourneyDemonStrike[0];
        if (enablePaperSpray && sequence % 2 == 0)
            return new[] { new JourneyDemonStrike {
                x = playerX + Mathf.Max(2, speed * (warningSeconds + .35f)),
                lane = turnPaperSprayTwice ? Random.Range(0, 2) : Mathf.Clamp(targetLane, 0, 1), width = 1, height = 1.35f,
                projectile = true, paperSpray = true, projectileSpeed = 8
            } };
        bool water = demon == MindDemon.Fear && sequence % 2 == 0;
        bool dash = demon == MindDemon.Fear && !water;
        bool low = !dash && sequence % 4 == 3;
        var strike = new JourneyDemonStrike
        {
            x = playerX + Mathf.Max(2, speed * (warningSeconds + 0.35f)),
            width = dash ? 1.4f : water ? 1.1f : low ? 1.4f : 1.1f,
            height = water ? 0.5f : low ? 0.35f : 2.6f,
            lane = Mathf.Clamp(targetLane, 0, 1),
            projectile = water,
            laneDash = dash,
            projectileSpeed = water ? 7f : demon == MindDemon.Anxiety ? 8 : demon == MindDemon.Pressure ? 5.5f : 6.5f
        };
        if (!water) return new[] { strike };
        strike.lane = Random.Range(0, 2);
        var secondStrike = strike;
        secondStrike.lane = 1 - strike.lane;
        secondStrike.projectileOrder = 1;
        return new[] { strike, secondStrike };
    }
    // Source compatibility for older extensions. There is no health-based second phase.
    public static JourneyDemonStrike[] Build(MindDemon demon, int sequence, bool secondPhase, float playerX, float speed, float movementLimit)
        => Build(demon, sequence, playerX, speed, 2, sequence % 2);
}

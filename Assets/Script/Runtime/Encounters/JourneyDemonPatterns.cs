using UnityEngine;

public struct JourneyDemonStrike
{
    public JourneyObstacle kind;
    public float x, width, travel, height, projectileSpeed;
    public int lane;
    public bool projectile;
}

// One strike at a time, on exactly one lane. The other lane always remains open.
public static class JourneyDemonPatterns
{
    public static JourneyDemonStrike[] Build(MindDemon demon, int sequence, float playerX, float speed, float warningSeconds, int targetLane)
    {
        if (demon == MindDemon.None || demon == MindDemon.Death) return new JourneyDemonStrike[0];
        bool water = demon == MindDemon.Fear && sequence % 2 == 0;
        bool low = sequence % 4 == 3;
        return new[]
        {
            new JourneyDemonStrike
            {
                kind = low ? JourneyObstacle.Step : JourneyObstacle.Gate,
                x = playerX + Mathf.Max(2, speed * (warningSeconds + 0.35f)),
                width = water ? 1.1f : low ? 1.4f : 1.1f,
                height = water ? 0.5f : low ? 0.35f : 2.6f,
                lane = Mathf.Clamp(targetLane, 0, 1),
                projectile = water,
                projectileSpeed = demon == MindDemon.Anxiety ? 8 : demon == MindDemon.Pressure ? 5.5f : 6.5f
            }
        };
    }
    // Source compatibility for older extensions. There is no health-based second phase.
    public static JourneyDemonStrike[] Build(MindDemon demon, int sequence, bool secondPhase, float playerX, float speed, float movementLimit)
        => Build(demon, sequence, playerX, speed, 2, sequence % 2);
}

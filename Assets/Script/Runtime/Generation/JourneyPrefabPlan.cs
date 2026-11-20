using System;

// Resolve against the entire catalogue. A one-item final group must not trap the rest of a stage.
public static class JourneyPrefabPlan
{
    // One finite campaign pass; guards and preload slots do not contribute distance.
    public static int SegmentCount(int[] groupSizes, int[] repeats)
    {
        if (groupSizes == null || repeats == null || groupSizes.Length != repeats.Length) return 0;
        long total = 0;
        for (int i = 0; i < groupSizes.Length; i++)
        {
            if (groupSizes[i] <= 0) continue;
            total += (long)groupSizes[i] * Math.Max(1, repeats[i]);
            if (total >= int.MaxValue) return int.MaxValue;
        }
        return (int)total;
    }

    public static bool Resolve(int index, int[] groupSizes, int[] repeats, out int group, out int item)
        => Resolve(index, groupSizes, repeats, false, 0, out group, out item);

    public static bool Resolve(int index, int[] groupSizes, int[] repeats, bool shuffleWithinGroups, int seed, out int group, out int item)
    {
        group = item = -1;
        if (index < 0 || groupSizes == null || repeats == null || groupSizes.Length != repeats.Length) return false;
        long total = 0;
        for (int i = 0; i < groupSizes.Length; i++)
        {
            if (groupSizes[i] <= 0) continue;
            long span = (long)groupSizes[i] * Math.Max(1, repeats[i]);
            total = total > long.MaxValue - span ? long.MaxValue : total + span;
        }
        if (total <= 0) return false;
        long cycle = index / total;
        long remaining = index % total;
        for (int i = 0; i < groupSizes.Length; i++)
        {
            if (groupSizes[i] <= 0) continue;
            int repeat = Math.Max(1, repeats[i]);
            long span = (long)groupSizes[i] * repeat;
            if (remaining < span)
            {
                group = i;
                item = (int)(remaining / repeat);
                if (shuffleWithinGroups && groupSizes[i] > 1)
                {
                    // A rotation and a coprime stride visit every item exactly once per cycle.
                    // No global Random state and no load-order dependent mutable shuffle bag.
                    uint random = Mix(unchecked((uint)seed) ^ unchecked((uint)(cycle + 1) * 0x9e3779b9u) ^ unchecked((uint)i * 0x85ebca6bu));
                    int offset = (int)(random % (uint)groupSizes[i]);
                    int stride = 1 + (int)(Mix(random) % (uint)(groupSizes[i] - 1));
                    while (GreatestCommonDivisor(stride, groupSizes[i]) != 1) stride = stride == groupSizes[i] - 1 ? 1 : stride + 1;
                    item = (int)(((long)item * stride + offset) % groupSizes[i]);
                }
                return true;
            }
            remaining -= span;
        }
        return false;
    }

    static int GreatestCommonDivisor(int a, int b)
    {
        while (b != 0) { int next = a % b; a = b; b = next; }
        return a;
    }

    static uint Mix(uint value)
    {
        unchecked
        {
            value ^= value >> 16; value *= 0x7feb352du;
            value ^= value >> 15; value *= 0x846ca68bu;
            return value ^ (value >> 16);
        }
    }
}

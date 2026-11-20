using System;
using System.Collections.Generic;

public static class JourneyPrefabLogicTests
{
    public static int Run()
    {
        int assertions = 0;
        Action<bool, string> check = (condition, message) =>
        {
            assertions++;
            if (!condition) throw new Exception("Prefab order: " + message);
        };
        int group, item;
        int[] groups = { 2, 1, 2 };
        int[] repeats = { 2, 3, 1 };
        check(JourneyPrefabPlan.SegmentCount(groups, repeats) == 9, "repeat-weighted finite length incorrect");
        check(JourneyPrefabPlan.SegmentCount(new[] { 1, 1, 1 }, new[] { 1, 1, 1 }) * 36 == 108, "three 36m chunks must total 108m");
        check(JourneyPrefabPlan.SegmentCount(new[] { 1 }, new[] { 1 }) == 1, "single chunk was padded to three");
        check(JourneyPrefabPlan.SegmentCount(new[] { 0, 2, -1 }, new[] { 99, 0, 1 }) == 2, "empty groups or repeat clamp changed distance");
        check(JourneyPrefabPlan.SegmentCount(null, repeats) == 0, "null length catalogue accepted");
        check(JourneyPrefabPlan.SegmentCount(groups, new[] { 1 }) == 0, "mismatched length catalogue accepted");
        check(JourneyPrefabPlan.SegmentCount(new[] { int.MaxValue, 1 }, new[] { int.MaxValue, 1 }) == int.MaxValue, "length count overflowed");
        int[] expectedGroups = { 0, 0, 0, 0, 1, 1, 1, 2, 2, 0, 0 };
        int[] expectedItems = { 0, 0, 1, 1, 0, 0, 0, 0, 1, 0, 0 };
        for (int i = 0; i < expectedGroups.Length; i++)
        {
            check(JourneyPrefabPlan.Resolve(i, groups, repeats, out group, out item), "legal catalogue did not resolve");
            check(group == expectedGroups[i] && item == expectedItems[i], "full-catalogue cycle / repeat count changed at " + i);
        }
        check(!JourneyPrefabPlan.Resolve(-1, groups, repeats, out group, out item), "negative index accepted");
        check(!JourneyPrefabPlan.Resolve(0, null, repeats, out group, out item), "null catalogue accepted");
        check(!JourneyPrefabPlan.Resolve(0, new[] { 0, 0 }, new[] { 1, 1 }, out group, out item), "empty catalogue accepted");
        check(!JourneyPrefabPlan.Resolve(0, new[] { 1 }, new[] { 1, 2 }, out group, out item), "mismatched configuration accepted");
        check(JourneyPrefabPlan.Resolve(8, new[] { 0, 1, 0 }, new[] { 1, 0, 1 }, out group, out item)
            && group == 1 && item == 0, "empty trailing groups or zero repeats broke full loop");
        check(JourneyPrefabPlan.Resolve(int.MaxValue, new[] { int.MaxValue, 1 }, new[] { int.MaxValue, 1 }, out group, out item)
            && group == 0 && item == 1, "large authored counts overflowed");
        for (int i = 0; i < 1000; i++)
            check(JourneyPrefabPlan.Resolve(i, new[] { 1, 1, 1 }, new[] { 1, 1, 1 }, out group, out item)
                && group == i % 3 && item == 0, "single final BoringChunk trapped the stage at slot " + i);
        for (int size = 2; size < 23; size++)
            for (int seed = 0; seed < 10; seed++)
            {
                var seen = new HashSet<int>();
                for (int i = 0; i < size; i++)
                {
                    check(JourneyPrefabPlan.Resolve(i, new[] { size }, new[] { 1 }, true, seed, out group, out item), "shuffle failed");
                    check(group == 0 && item >= 0 && item < size && seen.Add(item), "shuffle skipped or duplicated a prefab");
                    int againGroup, againItem;
                    JourneyPrefabPlan.Resolve(size - 1 - i, new[] { size }, new[] { 1 }, true, seed, out againGroup, out againItem);
                    JourneyPrefabPlan.Resolve(i, new[] { size }, new[] { 1 }, true, seed, out againGroup, out againItem);
                    check(group == againGroup && item == againItem, "load order changed deterministic selection");
                }
            }
        for (int i = 0; i < 30; i += 2)
        {
            JourneyPrefabPlan.Resolve(i, new[] { 5 }, new[] { 2 }, true, 123, out group, out item);
            int repeatedGroup, repeatedItem;
            JourneyPrefabPlan.Resolve(i + 1, new[] { 5 }, new[] { 2 }, true, 123, out repeatedGroup, out repeatedItem);
            check(group == repeatedGroup && item == repeatedItem, "shuffle ignored authored appearance count");
        }
        return assertions;
    }
}

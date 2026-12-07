using System.Collections.Generic;
using UnityEngine;

// A deterministic layout shared by runtime, inspector preview and progress seeking.
public sealed class JourneyChunkLayout
{
    public readonly GameObject[] prefabs;
    public readonly int[] groups;
    public readonly JourneyChunkSpan[] spans;
    public readonly float[] roots, edges;
    public int Count => prefabs.Length - 1; // Last entry is the exit guard, outside the scored course.
    public float StartX { get; private set; }
    public float FinishX => edges[Count];
    public float TotalDistance => FinishX - StartX;
    public float MaxWidth { get; private set; }

    JourneyChunkLayout(int count)
    {
        prefabs = new GameObject[count + 1]; groups = new int[count + 1];
        spans = new JourneyChunkSpan[count + 1]; roots = new float[count + 1]; edges = new float[count + 2];
    }

    public static JourneyChunkLayout Build(ChunkSpawner source, int seed)
    {
        if (source == null || source.difficultyLevels == null) return null;
        var catalogue = new List<GameObject[]>();
        var sizes = new List<int>(); var repeats = new List<int>();
        foreach (var level in source.difficultyLevels)
        {
            var valid = new List<GameObject>();
            if (level?.chunks != null)
                foreach (var prefab in level.chunks) if (source.IsOrdinaryChunk(prefab) && !valid.Contains(prefab)) valid.Add(prefab);
            catalogue.Add(valid.ToArray()); sizes.Add(valid.Count); repeats.Add(level != null ? Mathf.Max(1, level.appearanceCount) : 1);
        }
        var sizeArray = sizes.ToArray(); var repeatArray = repeats.ToArray();
        int count = JourneyPrefabPlan.SegmentCount(sizeArray, repeatArray);
        if (count == 0) return null;
        var layout = new JourneyChunkLayout(count);
        var measured = new Dictionary<GameObject, JourneyChunkSpan>();
        for (int i = 0; i <= count; i++)
        {
            JourneyPrefabPlan.Resolve(Mathf.Min(i, count - 1), sizeArray, repeatArray, source.shuffleWithinGroups, seed, out int group, out int item);
            var prefab = catalogue[group][item];
            if (!measured.TryGetValue(prefab, out var span))
            {
                span = source.connectByEdges ? JourneyChunkBounds.Measure(prefab, source.chunkStartLocalX, source.spawnDistance)
                    : new JourneyChunkSpan(source.chunkStartLocalX, source.chunkStartLocalX + source.spawnDistance, "固定间距");
                measured.Add(prefab, span);
            }
            layout.prefabs[i] = prefab; layout.groups[i] = group; layout.spans[i] = span;
            layout.roots[i] = i == 0 ? source.initialSpawnPosition.x : layout.edges[i] - span.left;
            layout.edges[i] = layout.roots[i] + span.left;
            layout.edges[i + 1] = layout.roots[i] + span.right;
            layout.MaxWidth = Mathf.Max(layout.MaxWidth, span.Width);
        }
        float inset = Mathf.Clamp(source.playerStartInset, 0, Mathf.Max(0, layout.spans[0].Width - 0.1f));
        layout.StartX = layout.edges[0] + inset;
        return layout;
    }

    public int IndexAt(float x)
    {
        if (x < edges[0]) return -1;
        if (x >= edges[Count]) return Count;
        int low = 0, high = Count;
        while (low + 1 < high) { int mid = (low + high) / 2; if (x < edges[mid]) high = mid; else low = mid; }
        return low;
    }
}

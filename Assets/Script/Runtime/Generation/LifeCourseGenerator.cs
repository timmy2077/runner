using System.Collections.Generic;
using UnityEngine;

public class LifeCourseGenerator : MonoBehaviour
{
    public float GroundTop { get; private set; }
    public float Progress => player == null ? 0 : Mathf.Min(HasBossArena && !journey.EncounterResolved ? .99f : 1,
        Mathf.Clamp01((player.transform.position.x - origin) / Mathf.Max(0.01f, TotalDistance)));
    public int ActiveSegmentCount => segments.Count;
    public int SegmentCount => count;
    public float Length => length;
    float OrdinaryDistance => authoredOrdinaryDistance > 0 ? authoredOrdinaryDistance
        : edgeLayout != null ? edgeLayout.TotalDistance : count * length;
    public float TotalDistance => OrdinaryDistance + (HasBossArena ? bossSpan.Width : 0);
    public bool HasBossArena => UsesPrefabChunks && prefabSource.bossChunk != null && profile.HasCombatEncounter;
    public bool IsInBossArena => HasBossArena && player != null && player.transform.position.x >= BossStartX;
    public float BossStartX => origin + OrdinaryDistance;
    // Choice progress excludes the Boss arena; HUD Progress still covers the whole course.
    public float OrdinaryRunDistance => HasBossArena ? OrdinaryDistance : TotalDistance *
        (profile != null && profile.HasCombatEncounter && journey.Encounter?.Definition != null
            ? Mathf.Clamp01(journey.Encounter.Definition.startProgress) : 1);
    public float OrdinaryRunProgress => player == null ? 0 : Mathf.Clamp01(
        (player.transform.position.x - origin) / Mathf.Max(.01f, OrdinaryRunDistance));
    public float BossWarningSeconds => prefabSource != null ? Mathf.Max(.1f, prefabSource.bossWarningSeconds) : 2;
    public float BossRevealProgress => prefabSource != null ? Mathf.Clamp01(prefabSource.bossRevealProgress) : 0;
    public float BossRevealX => BossStartX + bossSpan.Width * BossRevealProgress;
    public bool IsAtBossRevealPoint => IsInBossArena && player.transform.position.x >= BossRevealX;
    public bool BossRevealInsideScreen => prefabSource != null && prefabSource.bossRevealInsideScreen;
    public float TravelledDistance => player == null ? 0 : Mathf.Clamp(player.transform.position.x - origin, 0, TotalDistance);
    public float FinishX => origin + TotalDistance;
    public float StartX => origin;
    public float ChunkBoundaryX => edgeLayout != null ? edgeLayout.edges[0] : UsesPrefabChunks
        ? prefabSource.initialSpawnPosition.x + prefabSource.chunkStartLocalX : origin;

    public float XAtProgress(float progress) => origin + TotalDistance * progress;
    public float SegmentLeftX(int index) => HasBossArena && index >= count ? BossStartX + (index-count)*bossSpan.Width
        : LoopOldAge && index >= count ? SegmentLeftX(index % count) + (index / count) * OldAgeLoopWidth
        : edgeLayout != null ? edgeLayout.edges[Mathf.Clamp(index, 0, count)]
        : ChunkBoundaryX + index * length;
    public float ProgressInSegment(int index, float fraction = 0.1f)
    {
        if (HasBossArena && index >= count)
            return Mathf.Clamp((BossStartX+bossSpan.Width*Mathf.Clamp01(fraction)-origin)/TotalDistance, 0, .995f);
        index = Mathf.Clamp(index, 0, count - 1);
        float left = SegmentLeftX(index);
        float right = edgeLayout != null ? edgeLayout.edges[index + 1] : left + length;
        return Mathf.Clamp01((Mathf.Lerp(left, right, fraction) - origin) / TotalDistance);
    }
    public bool UsesPrefabChunks => prefabSource != null;
    public int CurrentSegmentIndex => player == null || length <= 0 ? 0 : SegmentIndexAt(player.transform.position.x);
    bool LoopOldAge => profile != null && profile.stage == LifeStage.OldAge && count > 0;
    float OldAgeLoopWidth => edgeLayout != null ? edgeLayout.edges[count] - edgeLayout.edges[0] : count * length;
    int SegmentIndexAt(float x) => HasBossArena && x >= BossStartX ? count + Mathf.FloorToInt((x-BossStartX)/bossSpan.Width)
        : LoopOldAge && x >= ChunkBoundaryX + OldAgeLoopWidth
            ? Mathf.FloorToInt((x - ChunkBoundaryX) / OldAgeLoopWidth) * count
                + (edgeLayout != null ? edgeLayout.IndexAt(ChunkBoundaryX + Mathf.Repeat(x - ChunkBoundaryX, OldAgeLoopWidth))
                    : Mathf.FloorToInt(Mathf.Repeat(x - ChunkBoundaryX, OldAgeLoopWidth) / length))
        : edgeLayout != null ? edgeLayout.IndexAt(x) : Mathf.FloorToInt((x - ChunkBoundaryX) / length);
    public int LastSpawnedGroup { get; private set; } = -1;
    public string LastSpawnedPrefab { get; private set; } = "";
    public string CurrentPrefabName => PrefabNameAt(CurrentSegmentIndex);
    public string PrefabNameAt(int index)
    {
        if (!UsesPrefabChunks || index < 0) return "";
        if (HasBossArena && index >= count) return prefabSource.bossChunk.name;
        if (index >= count) return "";
        if (edgeLayout != null) return edgeLayout.prefabs[index].name;
        return JourneyPrefabPlan.Resolve(index, groupSizes, groupRepeats, prefabSource.shuffleWithinGroups,
            journey.Run.routeSeed, out int group, out int item) ? prefabGroups[group][item].name : "";
    }
    public int PooledChunkCount
    {
        get { int total = 0; foreach (var pool in prefabPool.Values) total += pool.Count; return total; }
    }

    readonly Dictionary<int, GameObject> segments = new Dictionary<int, GameObject>();
    readonly List<int> retired = new List<int>();
    LifeJourneySession journey;
    PlayerController player;
    LifeStageProfile profile;
    float origin, length;
    float authoredOrdinaryDistance;
    int count, nextIndex;
    ChunkSpawner prefabSource;
    GameObject[][] prefabGroups;
    int[] groupSizes, groupRepeats;
    readonly Dictionary<GameObject, Stack<GameObject>> prefabPool = new Dictionary<GameObject, Stack<GameObject>>();
    readonly Dictionary<GameObject, GameObject> prefabOrigins = new Dictionary<GameObject, GameObject>();
    Transform prefabStorage;
    JourneyChunkLayout edgeLayout;
    JourneyChunkSpan bossSpan;
    public void Initialize(ChunkSpawner source)
    {
        journey = LifeJourneySession.Instance;
        player = PlayerController.Instance;
        if (journey == null || !journey.IsStageScene || player == null)
        {
            enabled = false;
            return;
        }

        profile = journey.Profile;
        prefabSource = source;
        if (prefabSource == null || !PrepareCatalogue())
        {
            Debug.LogError("关卡预制体目录无效，已停止加载。请检查 Chunk Spawner 的目录与拼接长度。", this);
            enabled = false;
            return;
        }
        length = prefabSource.spawnDistance;
        count = JourneyPrefabPlan.SegmentCount(groupSizes, groupRepeats);
        edgeLayout = UsesPrefabChunks && prefabSource.connectByEdges ? JourneyChunkLayout.Build(prefabSource, journey.Run.routeSeed) : null;
        if (edgeLayout != null) length = edgeLayout.MaxWidth;
        origin = edgeLayout != null ? edgeLayout.StartX : UsesPrefabChunks
            ? prefabSource.initialSpawnPosition.x + prefabSource.chunkStartLocalX + prefabSource.playerStartInset
            : player.transform.position.x;
        if (UsesPrefabChunks && prefabSource.overrideFinishPoint)
        {
            float lastRoot = edgeLayout != null ? edgeLayout.roots[count - 1]
                : prefabSource.initialSpawnPosition.x + (count - 1) * length;
            authoredOrdinaryDistance = Mathf.Max(.1f, lastRoot + prefabSource.finishLocalX - origin);
        }
        if (HasBossArena)
            bossSpan = JourneyChunkBounds.Measure(prefabSource.bossChunk, prefabSource.chunkStartLocalX, prefabSource.spawnDistance);
        GroundTop = player.GetComponent<Collider2D>().bounds.min.y - 0.05f;
        player.transform.position = new Vector3(origin, player.transform.position.y, player.transform.position.z);
        nextIndex = Mathf.Max(0, SegmentIndexAt(player.transform.position.x) - 2);
        GenerateAhead();
        if (UsesPrefabChunks) PlacePlayerOnPrefabGround(true);
        journey.RegisterCourse(this);
        if (Camera.main != null)
        {
            if (UsesPrefabChunks)
                JourneyBackgroundAlignment.FrameCamera(Camera.main, GetComponentsInChildren<JourneyBackgroundAlignment>());
            var follow = Camera.main.GetComponent<CameraFollow>();
            if (follow != null)
            {
                if (UsesPrefabChunks)
                {
                    follow.SetCourseStart(ChunkBoundaryX);
                    if (!HasBossArena && profile.stage == LifeStage.Infancy)
                        follow.SetCourseEnd(SegmentLeftX(count));
                }
                follow.SnapToTarget(player.transform);
            }
            var background = profile.backgroundPrefab;
            var parallax = background != null ? background.GetComponentInChildren<JourneyStageParallax>() : null;
            if (parallax != null)
                Instantiate(parallax, transform).Initialize(Camera.main, ChunkBoundaryX, prefabSource.initialSpawnPosition.y);
        }
    }

    void Update()
    {
        if (journey == null || !journey.IsPlaying || player == null)
            return;
        GenerateAhead();
        int current = CurrentSegmentIndex;
        int keepBehind = UsesPrefabChunks ? Mathf.Clamp(prefabSource.keepBehindChunks, 1, 6) : 2;
        retired.Clear();
        foreach (var segment in segments)
            if (segment.Key < current - keepBehind)
            {
                ReleasePrefabSegment(segment.Value);
                retired.Add(segment.Key);
            }

        foreach (int index in retired)
            segments.Remove(index);
    }



    public bool SeekProgress(float progress)
    {
        if ((!JourneyDebugTools.Available) || player == null || journey == null || length <= 0
            || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult
            || journey.Events?.Pending != null || float.IsNaN(progress) || float.IsInfinity(progress)) return false;
        foreach (var segment in segments.Values)
        {
            ReleasePrefabSegment(segment);
        }
        segments.Clear();
        float x = XAtProgress(Mathf.Clamp(progress, 0, 0.995f));
        player.ClearInput();
        player.transform.position = new Vector3(x, GroundTop + 1, player.transform.position.z);
        player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        nextIndex = Mathf.Max(0, SegmentIndexAt(x) - 2);
        GenerateAhead();
        PlacePlayerOnPrefabGround(progress <= 0);
        Physics2D.SyncTransforms();
        journey.Encounter?.SynchronizeProgressForTesting();
        if (Camera.main != null) Camera.main.GetComponent<CameraFollow>()?.SnapToTarget(player.transform);
        return true;
    }

    void GenerateAhead()
    {
        int current = SegmentIndexAt(player.transform.position.x);
        nextIndex = Mathf.Max(nextIndex, current - 2);
        float viewWidth = Camera.main != null ? Camera.main.orthographicSize * Camera.main.aspect : 12;
        float travelBuffer = Mathf.Max(profile.moveSpeed, profile.canSprint ? profile.sprintSpeed : profile.moveSpeed) * 2;
        float ahead = player.transform.position.x + (UsesPrefabChunks ? Mathf.Max(viewWidth + length + travelBuffer, prefabSource.spawnOffset) : viewWidth + length * 2);
        if (UsesPrefabChunks) ahead = Mathf.Max(ahead, edgeLayout != null
            ? edgeLayout.edges[Mathf.Min(count + 1, Mathf.Clamp(prefabSource.initialChunkCount, 1, 12))]
            : origin + Mathf.Clamp(prefabSource.initialChunkCount, 1, 12) * length);
        bool generated = false;
        while ((HasBossArena || LoopOldAge || nextIndex <= count) && SegmentLeftX(nextIndex) < ahead)
        {
            if (!segments.ContainsKey(nextIndex))
            {
                Generate(nextIndex);
                generated = true;
            }
            nextIndex++;
        }

        if (generated) Physics2D.SyncTransforms();
    }

    void Generate(int index) => GeneratePrefabSegment(index);


    bool PrepareCatalogue()
    {
        if (prefabSource.spawnDistance <= 0 || float.IsNaN(prefabSource.spawnDistance) || float.IsInfinity(prefabSource.spawnDistance) || prefabSource.difficultyLevels == null)
        { Debug.LogError("Chunk Spawner 需要有效的 Spawn Distance 和预制体列表。", prefabSource); return false; }
        var levels = prefabSource.difficultyLevels;
        prefabGroups = new GameObject[levels.Length][];
        groupSizes = new int[levels.Length];
        groupRepeats = new int[levels.Length];
        int total = 0;
        for (int i = 0; i < levels.Length; i++)
        {
            var valid = new List<GameObject>();
            if (levels[i]?.chunks != null)
                foreach (var prefab in levels[i].chunks)
                    if (prefabSource.IsOrdinaryChunk(prefab) && !valid.Contains(prefab)) valid.Add(prefab);
            prefabGroups[i] = valid.ToArray();
            groupSizes[i] = valid.Count;
            groupRepeats[i] = levels[i] != null ? Mathf.Max(1, levels[i].appearanceCount) : 1;
            total += valid.Count;
        }
        if (total == 0) { Debug.LogError("Chunk Spawner 列表为空。请在 Difficulty Levels → Chunks 中配置原始关卡预制体。", prefabSource); return false; }
        prefabStorage = new GameObject("Inactive prefab chunks").transform;
        prefabStorage.SetParent(transform, false);
        prefabStorage.gameObject.SetActive(false);
        return true;
    }

    void GeneratePrefabSegment(int index)
    {
        // No copied chunk before the first authored piece. The final guard supports the exit only.
        if (index < 0) return;
        if (!HasBossArena && index >= count && profile.stage == LifeStage.Infancy)
        {
            // Only a hidden support collider is needed beyond the final authored
            // background. Never instantiate another Chunk01 with its scenery/art.
            var exitGround = new GameObject("StageExitGround");
            exitGround.transform.SetParent(transform, false);
            exitGround.layer = 9;
            float start = SegmentLeftX(count);
            float halfView = Camera.main != null ? Camera.main.orthographicSize * Camera.main.aspect : 12;
            float width = Mathf.Max(1, FinishX - start) + halfView * 2 + 10;
            exitGround.transform.position = new Vector3(start + width * .5f, GroundTop - .4f, 0);
            exitGround.AddComponent<BoxCollider2D>().size = new Vector2(width + .005f, .8f);
            segments.Add(index, exitGround);
            return;
        }
        int group, item;
        int layoutIndex = LoopOldAge ? index % count : index;
        if (!JourneyPrefabPlan.Resolve(Mathf.Clamp(layoutIndex, 0, count - 1), groupSizes, groupRepeats,
            prefabSource.shuffleWithinGroups, journey.Run.routeSeed, out group, out item)) return;
        bool bossSegment = HasBossArena && index >= count;
        var prefab = bossSegment ? prefabSource.bossChunk : edgeLayout != null ? edgeLayout.prefabs[layoutIndex] : prefabGroups[group][item];
        LastSpawnedGroup = group;
        LastSpawnedPrefab = prefab.name;
        if (!prefabPool.TryGetValue(prefab, out var pool))
        { pool = new Stack<GameObject>(); prefabPool.Add(prefab, pool); }
        GameObject chunk = null;
        while (pool.Count > 0 && chunk == null) chunk = pool.Pop();
        if (chunk == null)
        {
            // Instantiate under an inactive parent so legacy Start callbacks cannot run
            // before isolation. Source prefab assets and their authored geometry are untouched.
            chunk = Instantiate(prefab, prefabStorage);
            chunk.SetActive(false);
            foreach (var hazard in chunk.GetComponentsInChildren<JourneyLaneHazard>(true)) hazard.Initialize();
            if (prefabSource.convertObstaclesToLanes) InstallLaneHazards(chunk);
            prefabOrigins.Add(chunk, prefab);
        }
        var root = new GameObject("Prefab segment " + index + " · " + prefab.name);
        root.transform.SetParent(transform, false);
        segments.Add(index, root);
        chunk.transform.SetParent(root.transform, false);
        chunk.transform.position = new Vector3(bossSegment ? SegmentLeftX(index)-bossSpan.left
            : edgeLayout != null ? edgeLayout.roots[layoutIndex] + (LoopOldAge ? (index / count) * OldAgeLoopWidth : 0)
                : prefabSource.initialSpawnPosition.x + index * length,
            prefabSource.initialSpawnPosition.y, prefab.transform.position.z);
        // Keep authored terrain, gaps and art. Whole-chunk safety replacement used to
        // erase every short course and make three distinct prefabs look like one bridge.
        int hazardIndex = 0;
        foreach (var hazard in chunk.GetComponentsInChildren<JourneyLaneHazard>(true))
            hazard.Configure(JourneyLaneHazard.ResolveLane(prefabSource.laneAssignment, index, hazardIndex++, journey.Run.routeSeed), player.LaneSpacing, false);
        chunk.SetActive(true);
        AlignExistingBackgrounds(chunk);
    }

    static void InstallLaneHazards(GameObject chunk)
    {
        foreach (var item in chunk.GetComponentsInChildren<Transform>(true))
        {
            if (!item.CompareTag("Obstacle") || item.gameObject.layer == 9 || item.GetComponentInParent<JourneyLaneHazard>(true) != null) continue;
            bool hasHazard = false;
            foreach (var box in item.GetComponentsInChildren<Collider2D>(true))
                if (box.gameObject.layer != 9 && !box.CompareTag("Hole")) { hasHazard = true; break; }
            if (!hasHazard) continue;
            item.gameObject.AddComponent<JourneyLaneHazard>().Initialize();
        }
    }



    void AlignExistingBackgrounds(GameObject chunk)
    {
        // A restored authored chunk may use another age's landscape. Match the actual
        // existing art against all configured landscape roots, not just the stage override.
        var landscapeSprites = new HashSet<Sprite>();
        var actualBackgrounds = new HashSet<SpriteRenderer>(JourneyChunkBounds.FindBackgrounds(chunk));
        foreach (var stage in journey.Settings.stages)
        {
            if (stage.backgroundPrefab == null) continue;
            var reference = stage.backgroundPrefab.transform.root.GetComponent<SpriteRenderer>();
            if (reference != null && reference.sprite != null) landscapeSprites.Add(reference.sprite);
        }
        foreach (var renderer in chunk.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if ((!landscapeSprites.Contains(renderer.sprite) && !actualBackgrounds.Contains(renderer))
                || renderer.GetComponentInChildren<Collider2D>(true) != null) continue;
            var alignment = renderer.GetComponent<JourneyBackgroundAlignment>();
            if (alignment == null) alignment = renderer.gameObject.AddComponent<JourneyBackgroundAlignment>();
            alignment.Initialize(renderer);
        }
    }

    void ReleasePrefabSegment(GameObject segment)
    {
        foreach (Transform child in segment.transform)
            if (prefabOrigins.TryGetValue(child.gameObject, out var original))
            {
                var instance = child.gameObject;
                instance.SetActive(false);
                instance.transform.SetParent(prefabStorage, false);
                prefabPool[original].Push(instance);
                break;
            }
        segment.SetActive(false);
        Destroy(segment);
    }

    void PlacePlayerOnPrefabGround(bool preserveX)
    {
        var capsule = player.GetComponent<Collider2D>();
        float feetOffset = player.transform.position.y - capsule.bounds.min.y;
        var start = player.transform.position;
        // A fresh stage must stay at its configured origin; only test teleports may seek nearby ground.
        for (int i = 0; i < (preserveX ? 1 : 16); i++)
        {
            float x = start.x + i * 0.5f;
            RaycastHit2D hit = default;
            foreach (var candidate in Physics2D.RaycastAll(new Vector2(x, start.y + 20), Vector2.down, 100, 1 << 9))
                if (candidate.collider != null && !candidate.collider.isTrigger && candidate.normal.y >= 0.5f)
                { hit = candidate; break; }
            if (hit.collider == null) continue;
            GroundTop = hit.point.y;
            player.transform.position = new Vector3(x, hit.point.y + feetOffset + 0.05f, start.z);
            player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
            Physics2D.SyncTransforms();
            return;
        }
        Debug.LogWarning("预制体出生位置附近没有找到 Ground 层地面，请检查预制体地面和 Initial Spawn Position。", prefabSource);
    }


}

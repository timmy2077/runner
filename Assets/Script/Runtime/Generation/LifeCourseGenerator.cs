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
    float OrdinaryDistance => edgeLayout != null ? edgeLayout.TotalDistance : count * length;
    public float TotalDistance => OrdinaryDistance + (HasBossArena ? bossSpan.Width : 0);
    public bool HasBossArena => UsesPrefabChunks && prefabSource.bossChunk != null && profile.HasCombatEncounter;
    public bool IsInBossArena => HasBossArena && player != null && player.transform.position.x >= BossStartX;
    public float BossStartX => origin + OrdinaryDistance;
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
    public JourneyObstacleSpawner Obstacles { get; private set; }
    public bool UsesPrefabChunks => prefabSource != null;
    public int CurrentSegmentIndex => player == null || length <= 0 ? 0 : SegmentIndexAt(player.transform.position.x);
    int SegmentIndexAt(float x) => HasBossArena && x >= BossStartX ? count + Mathf.FloorToInt((x-BossStartX)/bossSpan.Width)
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
    Sprite ground, obstacle, memory;
    float origin, length, gravity;
    int count, nextIndex;
    LifeEventTrigger[] eventPoints;
    ChunkSpawner prefabSource;
    GameObject[][] prefabGroups;
    int[] groupSizes, groupRepeats;
    readonly Dictionary<GameObject, Stack<GameObject>> prefabPool = new Dictionary<GameObject, Stack<GameObject>>();
    readonly Dictionary<GameObject, GameObject> prefabOrigins = new Dictionary<GameObject, GameObject>();
    Transform prefabStorage;
    JourneyChunkLayout edgeLayout;
    JourneyChunkSpan bossSpan;
    public void Initialize(ChunkSpawner source = null)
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
        if (prefabSource != null && !PrepareCatalogue())
        {
            Debug.LogWarning("预制体目录无效，临时使用程序地形。请在 Chunk Spawner 检查目录与拼接长度。", prefabSource);
            prefabSource = null;
        }
        eventPoints = FindObjectsOfType<LifeEventTrigger>();
        length = UsesPrefabChunks ? prefabSource.spawnDistance : JourneyRoutePlan.SegmentLength(profile);
        count = UsesPrefabChunks ? JourneyPrefabPlan.SegmentCount(groupSizes, groupRepeats)
            : JourneyRoutePlan.SegmentCount(profile, journey.DurationScale);
        edgeLayout = UsesPrefabChunks && prefabSource.connectByEdges ? JourneyChunkLayout.Build(prefabSource, journey.Run.routeSeed) : null;
        if (edgeLayout != null) length = edgeLayout.MaxWidth;
        origin = edgeLayout != null ? edgeLayout.StartX : UsesPrefabChunks
            ? prefabSource.initialSpawnPosition.x + prefabSource.chunkStartLocalX + prefabSource.playerStartInset
            : player.transform.position.x;
        if (HasBossArena)
            bossSpan = JourneyChunkBounds.Measure(prefabSource.bossChunk, prefabSource.chunkStartLocalX, prefabSource.spawnDistance);
        GroundTop = player.GetComponent<Collider2D>().bounds.min.y - 0.05f;
        gravity = player.Gravity;
        ground = profile.groundSprite != null ? profile.groundSprite : journey.Settings.groundSprite;
        obstacle = profile.obstacleSprite != null ? profile.obstacleSprite : journey.Settings.obstacleSprite;
        memory = journey.Settings.memorySprite;
        Obstacles = gameObject.AddComponent<JourneyObstacleSpawner>();
        player.transform.position = new Vector3(origin, player.transform.position.y, player.transform.position.z);
        nextIndex = Mathf.Max(UsesPrefabChunks ? 0 : -1, SegmentIndexAt(player.transform.position.x) - 2);
        GenerateAhead();
        if (UsesPrefabChunks) PlacePlayerOnPrefabGround(true);
        journey.RegisterCourse(this);
        // Authored chunks already include their landscape. Adding another scrolling
        // landscape here creates a second horizon underneath the real ground.
        if (!UsesPrefabChunks && profile.backgroundPrefab != null)
        {
            var backgroundRoot = new GameObject("Existing stage background");
            var background = backgroundRoot.AddComponent<InfiniteBackground>();
            background.backgroundPrefab = profile.backgroundPrefab;
            background.moveSpeed = profile.moveSpeed * 0.15f;
        }

        if (Camera.main != null)
        {
            if (UsesPrefabChunks)
                JourneyBackgroundAlignment.FrameCamera(Camera.main, GetComponentsInChildren<JourneyBackgroundAlignment>());
            var follow = Camera.main.GetComponent<CameraFollow>();
            if (follow != null)
            {
                if (UsesPrefabChunks)
                    follow.SetCourseStart(ChunkBoundaryX);
                follow.SnapToTarget(player.transform);
            }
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
                if (UsesPrefabChunks) ReleasePrefabSegment(segment.Value);
                else { Obstacles.ReleaseSegment(segment.Value.transform); segment.Value.SetActive(false); Destroy(segment.Value); }
                retired.Add(segment.Key);
            }

        foreach (int index in retired)
            segments.Remove(index);
    }

    // Testing entry point: generate the destination before physics resumes, including backwards seeks.
    public bool SeekProgress(float progress)
    {
        if ((!JourneyDebugTools.Available) || player == null || journey == null || length <= 0
            || journey.State == JourneyState.EventChoice || journey.State == JourneyState.EventResult
            || journey.Events?.Pending != null || float.IsNaN(progress) || float.IsInfinity(progress)) return false;
        foreach (var segment in segments.Values)
        {
            if (UsesPrefabChunks) ReleasePrefabSegment(segment);
            else { Obstacles.ReleaseSegment(segment.transform); segment.SetActive(false); Destroy(segment); }
        }
        segments.Clear();
        float x = XAtProgress(Mathf.Clamp(progress, 0, 0.995f));
        player.ClearInput();
        player.transform.position = new Vector3(x, GroundTop + 1, player.transform.position.z);
        player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        nextIndex = Mathf.Max(UsesPrefabChunks ? 0 : -1, SegmentIndexAt(x) - 2);
        GenerateAhead();
        if (UsesPrefabChunks) PlacePlayerOnPrefabGround(progress <= 0);
        else
        {
            Physics2D.SyncTransforms();
            var capsule = player.GetComponent<Collider2D>();
            float feet = player.transform.position.y - capsule.bounds.min.y;
            player.transform.position = new Vector3(x, GroundTop + feet + 0.05f, player.transform.position.z);
        }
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
        while ((HasBossArena || nextIndex <= count) && SegmentLeftX(nextIndex) < ahead)
        {
            if (!segments.ContainsKey(nextIndex)) Generate(nextIndex);
            nextIndex++;
        }

        Physics2D.SyncTransforms();
    }

    void Generate(int index)
    {
        if (UsesPrefabChunks) { GeneratePrefabSegment(index); return; }
        var root = new GameObject("Journey segment " + index);
        root.transform.SetParent(transform);
        segments.Add(index, root);
        float start = origin + index * length;
        var definition = journey.Encounter != null ? journey.Encounter.Definition : null;
        var plan = JourneyRoutePlan.Build(profile, index, count, journey.Settings.checkpointEverySegments, gravity, journey.Run.routeSeed, journey.Settings.generationSettings.tuning, definition != null ? definition.startProgress : 0.45f, definition != null ? definition.arenaEndProgress : 0.7f);
        if (IsReservedSegment(index)) plan.obstacle = JourneyObstacle.None;
        foreach (var point in eventPoints)
        {
            if (point == null || !point.isActiveAndEnabled || !point.reserveFlatGround) continue;
            var bounds = point.Area.bounds;
            if (bounds.max.x + point.safePadding >= start && bounds.min.x - point.safePadding <= start + length)
            { plan.obstacle = JourneyObstacle.None; break; }
        }
        float center = start + length * plan.centerFraction;
        Sprite obstacleArt = journey.Settings.generationSettings.SpriteFor(plan.obstacle, obstacle);
        if (plan.obstacle == JourneyObstacle.Gap)
        {
            float gapStart = center - plan.gapWidth * 0.5f;
            Floor(root.transform, start, gapStart - start);
            Floor(root.transform, gapStart + plan.gapWidth, start + length - gapStart - plan.gapWidth);
        }
        else
            Floor(root.transform, start, length);
        switch (plan.obstacle)
        {
            case JourneyObstacle.Step:
                Obstacles.Rent(plan.obstacle, root.transform, new Vector2(center, GroundTop + plan.obstacleHeight * 0.5f), new Vector2(Mathf.Max(0.45f, profile.moveSpeed * 0.12f), plan.obstacleHeight), obstacleArt, GroundTop, index);
                break;
            case JourneyObstacle.Ceiling:
                Obstacles.Rent(plan.obstacle, root.transform, new Vector2(center, GroundTop + 1.2f), new Vector2(Mathf.Max(1, profile.moveSpeed * 0.4f), 1.1f), obstacleArt, GroundTop, index);
                break;
            case JourneyObstacle.Gate:
                Obstacles.Rent(plan.obstacle, root.transform, new Vector2(center, GroundTop + 1.3f), new Vector2(0.7f, 2.6f), obstacleArt, GroundTop, index);
                break;
        }

        if (plan.memorySlot >= 0 && !journey.Run.HasMemory(journey.StageIndex, plan.memorySlot))
        {
            var token = new GameObject("Memory " + plan.memorySlot);
            token.transform.SetParent(root.transform);
            token.transform.position = new Vector3(start + length * 0.5f, GroundTop + 0.55f, 0);
            var sprite = token.AddComponent<SpriteRenderer>();
            sprite.sprite = memory;
            sprite.sortingOrder = 8;
            if (memory != null)
                token.transform.localScale = Vector3.one * (0.5f / Mathf.Max(memory.bounds.size.x, 0.01f));
            var trigger = token.AddComponent<CircleCollider2D>();
            trigger.radius = memory != null ? memory.bounds.size.x * 0.6f : 0.35f;
            trigger.isTrigger = true;
            token.AddComponent<JourneyMemory>().slot = plan.memorySlot;
        }
    }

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
        int group, item;
        if (!JourneyPrefabPlan.Resolve(Mathf.Clamp(index, 0, count - 1), groupSizes, groupRepeats,
            prefabSource.shuffleWithinGroups, journey.Run.routeSeed, out group, out item)) return;
        bool bossSegment = HasBossArena && index >= count;
        var prefab = bossSegment ? prefabSource.bossChunk : edgeLayout != null ? edgeLayout.prefabs[index] : prefabGroups[group][item];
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
            JourneyLegacyIsolation.ApplyRoot(chunk);
            foreach (var hazard in chunk.GetComponentsInChildren<JourneyLaneHazard>(true)) hazard.Initialize();
            if (prefabSource.convertObstaclesToLanes) InstallLaneHazards(chunk);
            prefabOrigins.Add(chunk, prefab);
        }
        var root = new GameObject("Prefab segment " + index + " · " + prefab.name);
        root.transform.SetParent(transform, false);
        segments.Add(index, root);
        chunk.transform.SetParent(root.transform, false);
        chunk.transform.position = new Vector3(bossSegment ? SegmentLeftX(index)-bossSpan.left
            : edgeLayout != null ? edgeLayout.roots[index] : prefabSource.initialSpawnPosition.x + index * length,
            prefabSource.initialSpawnPosition.y, prefab.transform.position.z);
        // Keep authored terrain, gaps and art. Whole-chunk safety replacement used to
        // erase every short course and make three distinct prefabs look like one bridge.
        int hazardIndex = 0;
        foreach (var hazard in chunk.GetComponentsInChildren<JourneyLaneHazard>(true))
            hazard.Configure(JourneyLaneHazard.ResolveLane(prefabSource.laneAssignment, index, hazardIndex++, journey.Run.routeSeed), player.LaneSpacing, false);
        chunk.SetActive(true);
        AlignExistingBackgrounds(chunk);
        foreach (var coin in chunk.GetComponentsInChildren<Coin>(true)) coin.gameObject.SetActive(true);
        Physics2D.SyncTransforms();
        // Memories remain part of the new journey, placed on actual authored ground.
        for (int slot = 0; !bossSegment && slot < 3; slot++)
            if (index == Mathf.FloorToInt(count * (0.2f + slot * 0.3f)) && !journey.Run.HasMemory(journey.StageIndex, slot))
            {
                float x = edgeLayout != null ? (edgeLayout.edges[index] + edgeLayout.edges[index + 1]) * 0.5f
                    : origin + index * length + length * 0.5f;
                var hit = Physics2D.Raycast(new Vector2(x, GroundTop + 5), Vector2.down, 30, 1 << 9);
                if (hit.collider != null)
                {
                    var token = new GameObject("Memory " + slot);
                    token.transform.SetParent(root.transform);
                    token.transform.position = new Vector3(x, hit.point.y + 0.55f, 0);
                    var art = token.AddComponent<SpriteRenderer>();
                    art.sprite = memory;
                    art.sortingOrder = 8;
                    if (memory != null) token.transform.localScale = Vector3.one * (0.5f / Mathf.Max(memory.bounds.size.x, 0.01f));
                    var trigger = token.AddComponent<CircleCollider2D>();
                    trigger.radius = memory != null ? memory.bounds.size.x * 0.6f : 0.35f;
                    trigger.isTrigger = true;
                    token.AddComponent<JourneyMemory>().slot = slot;
                }
            }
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

    bool IsReservedSegment(int index)
    {
        if (index < 2 || index >= count - 2) return true;
        if (!profile.HasCombatEncounter) return false;
        var eventSettings = journey.Events != null ? journey.Events.Settings : null;
        if (eventSettings != null && eventSettings.scheduleByProgress && eventSettings.events != null)
            foreach (var point in eventSettings.events)
                if (point != null && point.stage == profile.stage
                    && (point.kind == LifeChoiceKind.StageBenefit || point.kind == LifeChoiceKind.Direction)
                    && Mathf.Abs(index - Mathf.FloorToInt(count * (point.kind == LifeChoiceKind.StageBenefit
                        ? LifeEventSettings.ChoiceProgress : journey.Encounter?.Definition != null ? journey.Encounter.Definition.startProgress : .72f))) <= 1)
                    return true;
        if (eventPoints != null)
            foreach (var point in eventPoints)
            {
                if (point == null || !point.isActiveAndEnabled || !point.reserveFlatGround) continue;
                float startX = origin + index * length;
                var bounds = point.Area.bounds;
                if (bounds.max.x + point.safePadding >= startX && bounds.min.x - point.safePadding <= startX + length) return true;
            }
        var definition = journey.Encounter != null ? journey.Encounter.Definition : null;
        float start = definition != null ? definition.startProgress : 0.72f;
        float end = definition != null ? definition.arenaEndProgress : 0.94f;
        return index >= Mathf.FloorToInt(count * start) - 1 && index <= Mathf.CeilToInt(count * end);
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

    void Floor(Transform parent, float start, float width)
    {
        if (width < 0.01f)
            return;
        // Tile the existing floor sprite rather than stretching an entire level prefab.
        var floor = new GameObject("Ground");
        floor.layer = 9;
        floor.transform.SetParent(parent);
        floor.transform.position = new Vector3(start + width * 0.5f, GroundTop - 0.4f, 0);
        var collider = floor.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(width + 0.005f, 0.8f);
        if (ground == null)
            return;
        float tileWidth = Mathf.Max(0.5f, ground.bounds.size.x);
        int tiles = Mathf.CeilToInt(width / tileWidth);
        for (int i = 0; i < tiles; i++)
        {
            float w = Mathf.Min(tileWidth, width - i * tileWidth);
            var tile = new GameObject("Floor tile");
            tile.transform.SetParent(floor.transform);
            tile.transform.localPosition = new Vector3(-width * 0.5f + i * tileWidth + w * 0.5f, 0, 0);
            tile.transform.localScale = new Vector3(w / ground.bounds.size.x, 0.8f / ground.bounds.size.y, 1);
            var renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = ground;
            renderer.sortingOrder = 1;
        }
    }
}

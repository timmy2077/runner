using UnityEngine;

// Scene-owned prefab catalogue. The campaign uses the same authored chunks as the original project.
public class ChunkSpawner : MonoBehaviour
{
    [System.Serializable]
    public class ChunkDifficulty
    {
        public GameObject[] chunks;
        public int appearanceCount = 1;
    }

    [Header("关卡片段预设（按全部分组走完一次）")]
    public ChunkDifficulty[] difficultyLevels;
    [Tooltip("在每组内按本次人生种子洗牌；每个预制体仍会出现指定次数。关闭时按列表顺序。")]
    public bool shuffleWithinGroups;
    [Header("普通障碍的双跑道判定")]
    [Tooltip("将预制体里标记为 Obstacle 的独立物件转为按跑道判定的触发器；地面和坑保持两道共用。")]
    public bool convertObstaclesToLanes = true;
    public JourneyLaneAssignment laneAssignment = JourneyLaneAssignment.Alternating;
    [Header("片段拼接与流式加载")]
    [Tooltip("自动测量背景左右边缘，让上一块右边接下一块左边；不同宽度与根节点偏移均可。关闭才按 Spawn Distance 固定间距摆放。")]
    public bool connectByEdges = true;
    [Min(1)]
    [Tooltip("关闭按边缘拼接时的固定间距；开启时仅在没有可测量背景、地面或图片时作为备用长度。")]
    public float spawnDistance = 18;
    [Min(0)]
    [Tooltip("前方最少预加载距离；运行时还会按相机宽度和移动速度自动补足。")]
    public float spawnOffset = 5;
    [Range(1, 12)]
    public int initialChunkCount = 3;
    [Tooltip("第一块 Chunk 根节点的世界坐标。根节点不一定在地形左端，不能直接作为角色出生点。")]
    public Vector2 initialSpawnPosition;
    [Header("实际关卡开头（相对 Chunk 根节点）")]
    [Tooltip("关闭按边缘拼接时的左端；开启时仅用于无法测量边缘的备用配置。")]
    public float chunkStartLocalX = -9;
    [Min(0.5f)]
    [Tooltip("角色在第一块地形左端内侧的出生距离，默认 1.5 米。此出生位置记作 HUD 0 米；不从根节点或上次位置开始。")]
    public float playerStartInset = 1.5f;
    [Range(1, 6)]
    [Tooltip("保留玩家身后的片段数量，超出后回收到对象池。")]
    public int keepBehindChunks = 2;
    [Header("关卡来源")]
    [Tooltip("启用：使用上方原始 Chunk 预制体；关闭：使用程序生成地形。")]
    public bool usePrefabChunks = true;
    [Header("Boss 专属循环关卡")]
    [Tooltip("普通片段走完后进入此片段，触发心魔预警；击败 Boss 前无限拼接同一预制体。幼年与老年留空。不要放进上方普通目录。")]
    public GameObject bossChunk;
    [Min(.1f), Tooltip("进入 BossChunk 后预警图片显示的游戏秒数，暂停时不计时。")]
    public float bossWarningSeconds = 2;
    [Range(0, 1), Tooltip("在第一块 BossChunk 内走到这个比例后显示 Boss。0 为片段入口，0.25 为四分之一处。预警仍在进入片段时播放。")]
    public float bossRevealProgress;
    [Tooltip("开启：到出现位置时直接在屏幕内显示 Boss。关闭：从屏幕右侧外滑入，仍受 Arrival Seconds 影响。")]
    public bool bossRevealInsideScreen;

    // A dedicated arena reference must never extend the ordinary course a second time.
    public bool IsOrdinaryChunk(GameObject prefab) => prefab != null && prefab != bossChunk;
    void Start()
    {
        var session = LifeJourneySession.Instance;
        if (session != null && session.IsStageScene)
        {
            var course = GetComponent<LifeCourseGenerator>();
            if (course == null)
                course = gameObject.AddComponent<LifeCourseGenerator>();
            course.Initialize(usePrefabChunks ? this : null);
        }
        else
        {
            var legacy = gameObject.AddComponent<LegacyChunkStreamer>();
            legacy.Initialize(this);
        }

        enabled = false;
    }

    void OnValidate()
    {
        spawnDistance = Mathf.Max(1, spawnDistance);
        spawnOffset = Mathf.Max(0, spawnOffset);
        playerStartInset = connectByEdges ? Mathf.Max(0.5f, playerStartInset)
            : Mathf.Clamp(playerStartInset, 0.5f, Mathf.Max(0.5f, spawnDistance - 0.5f));
        initialChunkCount = Mathf.Clamp(initialChunkCount, 1, 12);
        keepBehindChunks = Mathf.Clamp(keepBehindChunks, 1, 6);
        if (difficultyLevels != null)
            foreach (var level in difficultyLevels)
                if (level != null) level.appearanceCount = Mathf.Max(1, level.appearanceCount);
    }
}

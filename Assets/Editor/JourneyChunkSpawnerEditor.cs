using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChunkSpawner))]
public class JourneyChunkSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var source = (ChunkSpawner)target;
        EditorGUILayout.HelpBox("本时期按 Difficulty Levels 全部分组走完一次。总距离由有效片段数、Appearance Count 和 Spawn Distance 决定；预加载和首尾保护段不计入距离。", MessageType.Info);
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("根节点 ≠ 地形开头。玩家出生 X = Initial Spawn Position.x + Chunk Start Local X + Player Start Inset。现有资源为 0 - 9 + 1.5 = -7.5，这里才是 HUD 的 0 米。关卡开头前不再复制整块片段。", MessageType.Info);
        EditorGUILayout.LabelField("地形开头 X", (source.initialSpawnPosition.x + source.chunkStartLocalX).ToString("0.###"));
        EditorGUILayout.LabelField("玩家出生 X（0 米）", (source.initialSpawnPosition.x + source.chunkStartLocalX + source.playerStartInset).ToString("0.###"));
        var sizes = new List<int>();
        var repeats = new List<int>();
        var groups = new List<List<GameObject>>();
        int unique = 0;
        var catalogue = new HashSet<GameObject>();
        bool missing = false, duplicate = false;
        if (source.difficultyLevels != null)
            foreach (var level in source.difficultyLevels)
            {
                var found = new HashSet<GameObject>();
                var ordered = new List<GameObject>();
                if (level?.chunks != null)
                    foreach (var prefab in level.chunks)
                    {
                        if (prefab == null) { missing = true; continue; }
                        if (!found.Add(prefab)) duplicate = true;
                        else ordered.Add(prefab);
                    }
                sizes.Add(found.Count);
                groups.Add(ordered);
                repeats.Add(level != null ? Mathf.Max(1, level.appearanceCount) : 1);
                catalogue.UnionWith(found);
                unique += found.Count;
            }
        if (missing) EditorGUILayout.HelpBox("目录存在空引用，运行时会跳过；请补齐或删除空槽位。", MessageType.Warning);
        if (duplicate) EditorGUILayout.HelpBox("同组重复引用会合并。请用 Appearance Count 配置连续重复次数。", MessageType.Warning);
        if (unique == 0 && source.usePrefabChunks) EditorGUILayout.HelpBox("没有有效预制体，运行时将临时使用程序地形。", MessageType.Error);
        if (catalogue.Count == 1) EditorGUILayout.HelpBox("目录只有一个不同的预制体。增加不同片段后才能获得地形变化。", MessageType.Warning);
        if (source.spawnDistance <= 0 || float.IsNaN(source.spawnDistance) || float.IsInfinity(source.spawnDistance))
            EditorGUILayout.HelpBox("Spawn Distance 必须是正数，且与每个预制体的 X 轴起终点距离相同。", MessageType.Error);
        var course = source.GetComponent<LifeCourseGenerator>();
        var journey = LifeJourneySession.Instance;
        int seed = journey != null && journey.Run != null ? journey.Run.routeSeed : 0;
        int begin = Application.isPlaying && course != null ? Mathf.Max(0, course.CurrentSegmentIndex) : 0;
        int total = JourneyPrefabPlan.SegmentCount(sizes.ToArray(), repeats.ToArray());
        if (unique > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("本时期配置", total + " 段 × " + source.spawnDistance + " = " + (total * source.spawnDistance) + " 米");
            EditorGUILayout.LabelField("生成顺序预览（从 0 开始，最多 12 段）", EditorStyles.boldLabel);
            var lines = new List<string>();
            for (int i = begin; i < total && i - begin < 12; i++)
                if (JourneyPrefabPlan.Resolve(i, sizes.ToArray(), repeats.ToArray(), source.shuffleWithinGroups, seed, out int group, out int item))
                    lines.Add(i + " → 组 " + group + " · " + groups[group][item].name);
            if ((long)begin + 12 >= total) lines.Add("→ 本时期终点");
            EditorGUILayout.HelpBox(string.Join("\n", lines), MessageType.None);
        }
        if (Application.isPlaying && course != null)
        {
            EditorGUILayout.LabelField("当前位置", course.CurrentSegmentIndex + " / " + course.SegmentCount);
            EditorGUILayout.LabelField("脚下片段", course.CurrentPrefabName);
            EditorGUILayout.LabelField("已走 / 总距离", course.TravelledDistance.ToString("0.#") + " / " + course.TotalDistance.ToString("0.#") + " 米");
            EditorGUILayout.LabelField("最近预加载（不代表脚下）", "组 " + course.LastSpawnedGroup + " · " + course.LastSpawnedPrefab);
            EditorGUILayout.LabelField("活跃 / 池内", course.ActiveSegmentCount + " / " + course.PooledChunkCount);
            using (new EditorGUI.DisabledScope(journey == null || (journey.State != JourneyState.Playing && journey.State != JourneyState.Paused)))
            {
                if (GUILayout.Button("测试：下一片段（先生成再传送）"))
                    course.SeekProgress((course.CurrentSegmentIndex + 1.1f) / Mathf.Max(1, course.SegmentCount));
                if (GUILayout.Button("测试：回到本关起点")) course.SeekProgress(0);
            }
            Repaint();
        }
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("拼接要求：根节点缩放为 1，所有片段用相同 X 轴长度，地面归 Ground 层。Obstacle 独立物件按跑道判定；地面和坑双道共用。预制体地形完整保留；抉择等待落地触发，Boss 区请自行布置可通行地形。Appearance Count 控制每个片段连续重复次数并计入总距离。编辑配置后重新进入播放生效。", MessageType.Info);
        if (!source.convertObstaclesToLanes) EditorGUILayout.HelpBox("已关闭普通障碍按跑道转换；原预制体实体Obstacle会两道共用。开启后才能通过换道避开这些物件。", MessageType.Warning);
        var settings = AssetDatabase.LoadAssetAtPath<LifeJourneySettings>("Assets/Resources/LifeJourneySettings.asset");
        if (settings == null) return;
        if (GUILayout.Button("阶段与能力配置")) Selection.activeObject = settings;
        if (GUILayout.Button("心魔与出招配置")) Selection.activeObject = settings.demonSettings;
        if (GUILayout.Button("程序地形与障碍权重配置")) Selection.activeObject = settings.generationSettings;
    }

    void OnSceneGUI()
    {
        var source = (ChunkSpawner)target;
        if (!source.usePrefabChunks) return;
        float left = source.initialSpawnPosition.x + source.chunkStartLocalX;
        float spawn = left + source.playerStartInset;
        float y = source.initialSpawnPosition.y;
        Handles.color = Color.cyan;
        Handles.DrawLine(new Vector3(left, y - 6, 0), new Vector3(left, y + 6, 0));
        Handles.Label(new Vector3(left, y + 6, 0), "第一块地形左端");
        Handles.color = Color.green;
        Handles.DrawLine(new Vector3(spawn, y - 6, 0), new Vector3(spawn, y + 4, 0));
        Handles.Label(new Vector3(spawn, y + 4, 0), "玩家出生 · 0 米（Y 自动落地）");
    }
}

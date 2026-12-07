using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ChunkSpawner))]
public class JourneyChunkSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var source = (ChunkSpawner)target;
        EditorGUILayout.HelpBox("本时期按目录走完一次。开启按边缘拼接后，上一块右边自动接下一块左边，宽度可以不同，总米数按实际拼接长度计算。", MessageType.Info);
        EditorGUILayout.HelpBox("Boss Chunk 单独配置：普通目录结束后触发预警并无限循环该片段。Boss Reveal Progress 控制片段内出现位置（0.25=四分之一处）；Boss Reveal Inside Screen 开启后直接在屏内显现。BossChunk 不要同时放进普通目录。", MessageType.Info);
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("connectByEdges"), new GUIContent("按边缘自动拼接"));
        DrawPropertiesExcluding(serializedObject, "m_Script", "connectByEdges", "spawnDistance", "chunkStartLocalX");
        using (new EditorGUI.DisabledScope(source.connectByEdges))
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnDistance"), new GUIContent("固定 / 备用长度"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("chunkStartLocalX"), new GUIContent("固定 / 备用左端 X"));
        }
        serializedObject.ApplyModifiedProperties();
        var course = source.GetComponent<LifeCourseGenerator>();
        var journey = LifeJourneySession.Instance;
        int seed = journey != null && journey.Run != null ? journey.Run.routeSeed : 0;
        var layout = source.connectByEdges ? JourneyChunkLayout.Build(source, seed) : null;
        float left = layout != null ? layout.edges[0] : source.initialSpawnPosition.x + source.chunkStartLocalX;
        float start = layout != null ? layout.StartX : left + source.playerStartInset;
        EditorGUILayout.HelpBox("出生点 = 第一块实际左边缘 + Player Start Inset，记作 HUD 的 0 米。Initial Spawn Position 仍控制第一块根位置；关卡开头前不复制片段。", MessageType.Info);
        EditorGUILayout.LabelField("关卡左边缘 X", left.ToString("0.###"));
        EditorGUILayout.LabelField("玩家出生 X（0 米）", start.ToString("0.###"));
        var sizes = new List<int>();
        var repeats = new List<int>();
        var groups = new List<List<GameObject>>();
        int unique = 0;
        var catalogue = new HashSet<GameObject>();
        bool missing = false, duplicate = false, arenaInOrdinary = false;
        if (source.difficultyLevels != null)
            foreach (var level in source.difficultyLevels)
            {
                var found = new HashSet<GameObject>();
                var ordered = new List<GameObject>();
                if (level?.chunks != null)
                    foreach (var prefab in level.chunks)
                    {
                        if (prefab == null) { missing = true; continue; }
                        if (!source.IsOrdinaryChunk(prefab)) { arenaInOrdinary = true; continue; }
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
        if (arenaInOrdinary) EditorGUILayout.HelpBox("BossChunk 已单独配置，普通列表中的同一引用会被跳过，避免先跑完整块才开始预警。请删除普通列表里重复的 BossChunk。", MessageType.Warning);
        if (duplicate) EditorGUILayout.HelpBox("同组重复引用会合并。请用 Appearance Count 配置连续重复次数。", MessageType.Warning);
        if (unique == 0 && source.usePrefabChunks) EditorGUILayout.HelpBox("没有有效预制体，运行时将临时使用程序地形。", MessageType.Error);
        if (catalogue.Count == 1) EditorGUILayout.HelpBox("目录只有一个不同的预制体。增加不同片段后才能获得地形变化。", MessageType.Warning);
        if (source.spawnDistance <= 0 || float.IsNaN(source.spawnDistance) || float.IsInfinity(source.spawnDistance))
            EditorGUILayout.HelpBox("固定 / 备用长度必须是有效正数。自动拼接模式不要求它与预制体宽度相同。", MessageType.Error);
        int begin = Application.isPlaying && course != null ? Mathf.Max(0, course.CurrentSegmentIndex) : 0;
        int total = JourneyPrefabPlan.SegmentCount(sizes.ToArray(), repeats.ToArray());
        if (unique > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("本时期配置", layout != null ? total + " 段 · 实际可跑 " + layout.TotalDistance.ToString("0.###") + " 米"
                : total + " 段 × " + source.spawnDistance + " = " + (total * source.spawnDistance) + " 米");
            EditorGUILayout.LabelField("生成顺序预览（从 0 开始，最多 12 段）", EditorStyles.boldLabel);
            var lines = new List<string>();
            for (int i = begin; i < total && i - begin < 12; i++)
                if (JourneyPrefabPlan.Resolve(i, sizes.ToArray(), repeats.ToArray(), source.shuffleWithinGroups, seed, out int group, out int item))
                    lines.Add(i + " → 组 " + group + " · " + groups[group][item].name + (layout != null
                        ? " · 宽 " + layout.spans[i].Width.ToString("0.###") + " · X " + layout.edges[i].ToString("0.###")
                        + "～" + layout.edges[i + 1].ToString("0.###") + "（" + layout.spans[i].basis + "）" : ""));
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
                    course.SeekProgress(course.ProgressInSegment(course.CurrentSegmentIndex + 1));
                if (GUILayout.Button("测试：回到本关起点")) course.SeekProgress(0);
            }
            Repaint();
        }
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("边缘优先取可见的大背景图片，排除障碍和小装饰；没有背景时取 Ground 地面，再取普通图片，最后才用备用长度。自动只调整整块 X，不缩放图片、不改变 Y，也不填补预制体内部空隙或缺失地面。图片本身的透明留白需要裁掉。Appearance Count 和组内洗牌仍生效，改完重新进入播放。", MessageType.Info);
        if (layout != null)
            for (int i = 0; i < layout.Count; i++)
                if (layout.spans[i].basis == "备用长度") { EditorGUILayout.HelpBox(layout.prefabs[i].name + " 没有可测量的边缘，正在使用备用长度。", MessageType.Warning); break; }
        EditorGUILayout.HelpBox("单个障碍可添加“浮生六阶/障碍跑道”，在“所属跑道”选择近道、远道或两道。手动选择优先；Lane Assignment 只控制自动分配的物件。", MessageType.Info);
        if (!source.convertObstaclesToLanes) EditorGUILayout.HelpBox("已关闭自动接入；未挂 JourneyLaneHazard 的实体 Obstacle 仍会两道共用，已手动挂好的障碍跑道组件继续生效。", MessageType.Warning);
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
        var journey = LifeJourneySession.Instance;
        var layout = source.connectByEdges ? JourneyChunkLayout.Build(source, journey != null && journey.Run != null ? journey.Run.routeSeed : 0) : null;
        float left = layout != null ? layout.edges[0] : source.initialSpawnPosition.x + source.chunkStartLocalX;
        float spawn = layout != null ? layout.StartX : left + source.playerStartInset;
        float y = source.initialSpawnPosition.y;
        Handles.color = Color.cyan;
        Handles.DrawLine(new Vector3(left, y - 6, 0), new Vector3(left, y + 6, 0));
        Handles.Label(new Vector3(left, y + 6, 0), "第一块实际左边缘");
        Handles.color = Color.green;
        Handles.DrawLine(new Vector3(spawn, y - 6, 0), new Vector3(spawn, y + 4, 0));
        Handles.Label(new Vector3(spawn, y + 4, 0), "玩家出生 · 0 米（Y 自动落地）");
    }
}

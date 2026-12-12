> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# 路程条与 Boss 标记

Boss 图标固定在 GameHUD 预制体内编辑的位置，当前位于路线约 92.5% 处，靠近终点旗帜。整个路线按两个阶段显示：

1. 起点到 Boss 图标：从开局到 Boss 预警开始的实际路程，线性映射到这段长度。进入 Boss 区域开始预警时，小人抵达图标；不等到 Boss 实体正式露面才算到达。
2. Boss 图标到终点：击败后的出屏路程。预警、Boss 入场和战斗期间，小人停留在图标；击败后按实际出屏比例走到旗帜，完全跑出屏幕后显示剩余 0%。

“剩余路程”是上述分段映射后的剩余比例，不再用短测试关卡的总米数反推 Boss 图标的位置。Boss 标记默认在 92.5%，因此抵达预警点时显示剩余约 8%。战斗时长和战斗期间世界滚动距离不消耗最后一段。

没有 Boss 的时期隐藏 Boss 图标，直接按实际关卡起点到终点的距离显示，不再额外加开局估算的出屏距离；到达实际终点即显示剩余0%，后续离场动画保持0%。新时期重置为剩余 100%。不改实际 Boss 出现时机、抉择、伤害或通关条件。

## Unity 编辑入口

打开 `Assets/Prefabs/UI/GameHUD.prefab`，找到 `LevelRoute/BossRouteMarker`：直接调整 RectTransform 的 X 就能改变路程分界位置，运行时不会覆盖。当前 Anchored Position X=292.4；图标尺寸 32×32、Y=34.5。`RouteStart` 与 `RouteEnd` 定义路线两端，保持现有旗帜布局。

Image 可编辑颜色和 Source Image，四个 Boss 共用图鉴 Boss 书签 Tab 的 `CollectionBook/BossIconSelected.png`（棕色通用 Boss 徽章）。`JourneyLevelHUDView.routeBossIcon` 绑定该 Image，运行时只切换是否显示，不移动 Boss 标记，也不覆盖图片与尺寸。

## 脚本与验证

- `JourneyLevelHUDView.cs`：读取预制体中的 Boss 分界，按开局至预警、击败至出屏两段映射玩家小人；与 Session.Progress 分离。
- `LifeCourseGenerator.OrdinaryRunDistance`：开局至 Boss 预警开始的距离；Boss 区域使用 BossStartX，普通关卡使用 Boss 起始进度。
- `LifeJourneySession.cs`：记录击败时的 StageExitStartX、StageExitDistance，供出屏阶段使用。
- `Tools/Prepare-RouteBossMarker.py`：首次给 HUD 添加标记，已有准备记录或节点时拒绝覆盖。
- `Tools/Validate-RouteBossMarker.cs`／`Test-RouteBossMarker.ps1`：隔离 Unity 验证书堆碰撞对齐、预警前路程映射、预警／战斗停留、击败后前进、出屏归零与无 Boss 时期重置。

2026-12-08 修订已通过隔离 Unity 实际流程验证。报告和三张截图：`outputs/childhood-collider-route-fix/`。旧的 `outputs/route-boss-marker/` 是前一版按总米数映射的历史记录。

2026-12-08 图标修订：直接引用图鉴书签已有 Sprite，四个 Boss 统一使用；不按时期替换怪物头像。已检查 HUD 引用与图鉴选中图标 GUID 一致，运行时代码不覆盖该 Sprite。


## 2026-12-08 无Boss终点剩余路程修正

幼年期旧算法将本期总距离再加上开局时估算的ScreenExitRunDistance，导致抵达末端仍显示三成左右剩余。现仅无Boss关卡使用 `min(TravelledDistance, TotalDistance) / TotalDistance`；幼年配置的Finish Local X（当前50，含高台下坡）继续作为实际终点，离场动画不再新增计分路程。Boss关卡仍按预警点／战后出屏两段映射；未修改场景、摄像机、平台或通关条件。

专项工具：`Tools/Validate-PeacefulRoute.cs`、`Tools/Test-PeacefulRoute.ps1`，隔离验证幼年／老年0%、25%、75%、99.5%和终点0%剩余，以及Boss标记映射。记录在`outputs/peaceful-route-progress`。

## 图标遮挡顺序（2026-12-09）

GameHUD.prefab → SafeArea / LevelRoute中，BossRouteMarker放在PlayerMarker之前，角色图标后绘制，重叠时显示在Boss图标上层。仅修改预制体兄弟顺序，运行代码不重排位置和层级；图标位置、尺寸与路程计算保留。

## 2026-12-12 老年期墓碑终点

老年期使用回顾／祝愿／最后一句的真实播放完成比例，向右走到墓碑预留最后5%。HUD路程与会话进度共用该结果，超过可循环地图的原始终点不会归零。角色走到停靠点且墓碑完全显现后才达到100%完成，随后按现有过场渐黑。占比由 `JourneyOldAgeDanmakuSettings.farewellRoutePortion` 配置。幼年与Boss关卡沿用各自现有的距离计算。

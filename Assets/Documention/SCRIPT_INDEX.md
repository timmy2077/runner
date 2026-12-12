# 当前脚本索引（更新至2026-12-12）

青年火车站与中年街道主题障碍物复用 JourneyLaneHazard、JourneyPassageLayers 和 JourneyScreenEdgeRunner。源预制体及跑道配置见《青年中年主题障碍物使用说明》。

Start 4／Start 5 的普通目录已配置各自的 Chunk01、ChampChunk、BoringChunk，每段通过关联实例摆放 4 件主题障碍。LifeCourseGenerator 沿现有目录加载，手动修改实例的位置和 Visual 会直接生效。具体坐标见《青年中年主题障碍物使用说明》。

以实际保留脚本为准。旧生成／验证／迁移工具和已移除玩法不再列为可用入口。历史索引保存在 `outputs/cleanup-2026-12-09/SCRIPT_INDEX-before-cleanup.md`。

本轮说明见 [资源清理与动画目录说明](当前资源清理与动画目录说明.md)。TMP目录及其示例完整保留，不纳入这次删除。

## 主菜单 · 三段天空与白云飘动

[MainMenuSkyTimeOfDay.cs](../Script/Runtime/UI/MainMenuSkyTimeOfDay.cs) 控制清晨、正午、橙金色黄昏图层的 Alpha、手机倾斜、背景拖动和云层视差。Progress 为 0／0.5／1 时分别对应三个时段；各时段的独立太阳 Image 随所属图层过渡，东边日出与西边日落显示半轮太阳，正午太阳位于上方。标准 Image、CanvasGroup 与参数在正式 MainMenu 预制体编辑。参见 [主菜单三段天空与倾斜交互](主菜单三段天空与倾斜交互.md)。

2026-12-11 更新：横屏支持上下及左右双轴倾斜，完整切换角度 22°，防抖区 2°。`ProcessDeviceGravity` 在打开菜单或屏幕方向改变后用 0.5 秒校准持握姿势，`ProgressFromRelativeGravity` 采用相对姿势中倾斜幅度较大的一轴。`ApplySky` 使用 Noon Half Width 控制正午的完整显示区间，默认 Progress 0.35～0.65。运行时打开或重开菜单立即显示正午，编辑模式可通过 Progress 预览。

[MainMenuCloudDrift.cs](../Script/Runtime/UI/MainMenuCloudDrift.cs) 驱动各天空层 `CloudParallax` 下的 `CloudHigh`、`CloudMid` 与 `CloudBank` 缓慢漂移。动画参数、图片和位置均在 Inspector 调整。参见 [主菜单白云飘动说明](主菜单白云飘动说明.md)。

## Audio · 音乐、音效与脚步

| 脚本 |
| --- |
| [JourneyAudio.cs](../Script/Runtime/Audio/JourneyAudio.cs) |
| [JourneyAudioChannel.cs](../Script/Runtime/Audio/JourneyAudioChannel.cs) |
| [JourneyAudioSettings.cs](../Script/Runtime/Audio/JourneyAudioSettings.cs) |
| [JourneyMusic.cs](../Script/Runtime/Audio/JourneyMusic.cs) |
| [JourneyMusicSettings.cs](../Script/Runtime/Audio/JourneyMusicSettings.cs) |
| [JourneyPlayerFoley.cs](../Script/Runtime/Audio/JourneyPlayerFoley.cs) |

## Combat · 当前Boss血量、形态、弹体与突进

| 脚本 |
| --- |
| [BossActor.cs](../Script/Runtime/Combat/BossActor.cs) |
| [BossDefinition.cs](../Script/Runtime/Combat/BossDefinition.cs) |
| [BossHealthState.cs](../Script/Runtime/Combat/BossHealthState.cs) |
| [BossLaneDashTimeline.cs](../Script/Runtime/Combat/BossLaneDashTimeline.cs) |
| [JourneyProjectile.cs](../Script/Runtime/Combat/JourneyProjectile.cs) |
| [JourneyPaperProjectile.cs](../Script/Runtime/Combat/JourneyPaperProjectile.cs) — 小试卷龙的可编辑试卷弹体，跑道过滤、帧间扫掠、暂停与出屏回收。 |

2026-12-10：`BossDefinition.BossPaperSpraySettings` 提供各形态连喷参数与弹体预制体引用；`JourneyDemonPatterns` 为开启的形态交替选择单道试卷连喷；`JourneyBossController` 传递配置和统一阶段时钟，`JourneyDemonAttack` 处理预警、连续发射、攻击结束后的尾弹与取消清理。正式接入少年第一形态，见 [小试卷龙单道试卷连喷](小试卷龙单道试卷连喷.md)。

同日大龙转向技能：`BossPaperSpraySettings.turnTwice` 开启随机首道的 A→B→A，按总 Count 的三个连续分段固定转向两次。`EmissionCount`、`SegmentForShot`、`FirstShotOfSegment`、`LaneForShot` 提供统一计数规则；取消原60张上限。`JourneyDemonAttack` 根据每张序号发射并给下一道预警，`JourneyPaperProjectile` 调用 `TouchProjectile` 使用自身跑道判定。`JourneyBossController` 只拉长大龙张嘴段，自动延长总攻击时间；小龙仍单道。见 [大试卷龙两次转向连喷](大试卷龙两次转向连喷.md)。

同日位置调整：`BossFormDefinition.positionOffset` 为各形态独立的世界坐标 X/Y 偏移，由 `JourneyBossController.Animate` 叠加到整体定位；缺省为零，既有 Boss 位置不受影响。试卷长龙整体 `Vertical Offset=3`，大小龙抬至画面中部，按当前动画可见右边缘定位。大龙大小在 `AdolescenceBoss → Forms → Element 1 → Visual Height` 编辑，独立位置在同处 `Position Offset` 编辑，详见上述说明。

F8测试工具已恢复，操作与验证记录见 [F8测试工具使用说明](F8测试工具使用说明.md)。

## Core · 六期主流程和本轮状态

| 脚本 |
| --- |
| [JourneyDebugTools.cs](../Script/Runtime/Core/JourneyDebugTools.cs) — 编辑器右上角入口常驻；打包后设置按钮只切换入口显隐，点击入口才打开测试台，跨场景保持；幼年与童年直接测试默认保留教学。 |
| [JourneyRunState.cs](../Script/Runtime/Core/JourneyRunState.cs) — 当次人生五位教学解锁记录，含童年技能。 |
| [LifeJourneySession.cs](../Script/Runtime/Core/LifeJourneySession.cs) — 暂停菜单恢复时保留换道／技能教学的等待暂停。 |
| [LifeJourneySettings.cs](../Script/Runtime/Core/LifeJourneySettings.cs) |
| [LifeStage.cs](../Script/Runtime/Core/LifeStage.cs) |

## Encounters · 当前Boss出招与关卡遭遇

| 脚本 |
| --- |
| [JourneyBossController.cs](../Script/Runtime/Encounters/JourneyBossController.cs) — Boss 阶段时钟及 TryTakeHit 实际命中结果。 |
| [JourneyBossLaneDash.cs](../Script/Runtime/Encounters/JourneyBossLaneDash.cs) |
| [JourneyDemonAttack.cs](../Script/Runtime/Encounters/JourneyDemonAttack.cs) — 童年水弹及预警共用本轮随机跑道顺序，间隔 1 秒，发射清除本道预警，暂停和取消统一处理。 |
| [JourneyDemonHitbox.cs](../Script/Runtime/Encounters/JourneyDemonHitbox.cs) |
| [JourneyDemonPatterns.cs](../Script/Runtime/Encounters/JourneyDemonPatterns.cs) — 每轮水弹随机选择先手道，再生成另一道及顺序号，速度为 7；其他招式保持单道。 |
| [JourneyDemonSettings.cs](../Script/Runtime/Encounters/JourneyDemonSettings.cs) — 两道水弹间隔 Projectile Interval Seconds，当前 1 秒。 |
| [JourneyEncounterDirector.cs](../Script/Runtime/Encounters/JourneyEncounterDirector.cs) |

## Events · 抉择与场景触发

| 脚本 |
| --- |
| [LifeEventDirector.cs](../Script/Runtime/Events/LifeEventDirector.cs) — 选卡后一次继续即提交、应用并返回，预览保持原暂停状态。 |
| [LifeEventSettings.cs](../Script/Runtime/Events/LifeEventSettings.cs) |
| [LifeEventState.cs](../Script/Runtime/Events/LifeEventState.cs) |
| [LifeEventTrigger.cs](../Script/Runtime/Events/LifeEventTrigger.cs) |

## Generation · 预制体目录、拼接、流式加载、障碍与婴儿车平台

| 脚本 |
| --- |
| [ChunkSpawner.cs](../Script/Runtime/Generation/ChunkSpawner.cs) |
| [JourneyChunkBounds.cs](../Script/Runtime/Generation/JourneyChunkBounds.cs) |
| [JourneyChunkLayout.cs](../Script/Runtime/Generation/JourneyChunkLayout.cs) |
| [JourneyControlTutorialTrigger.cs](../Script/Runtime/Generation/JourneyControlTutorialTrigger.cs) — 关卡可编辑教学触发点，支持换道及童年书堆跳跃／球门滑铲前暂停提示；童年 SlideTutorialTrigger 当前本地 X=5.65，向左微调 0.2 提前提示。 |
| [JourneyLaneHazard.cs](../Script/Runtime/Generation/JourneyLaneHazard.cs) |
| [JourneyPrefabPlan.cs](../Script/Runtime/Generation/JourneyPrefabPlan.cs) |
| [JourneyStrollerPickup.cs](../Script/Runtime/Generation/JourneyStrollerPickup.cs) |
| [JourneyStrollerTrack.cs](../Script/Runtime/Generation/JourneyStrollerTrack.cs) |
| [LifeCourseGenerator.cs](../Script/Runtime/Generation/LifeCourseGenerator.cs) |

## Player · 角色运动、碰撞与婴儿车操控

| 脚本 |
| --- |
| [JourneyStrollerRide.cs](../Script/Runtime/Player/JourneyStrollerRide.cs) |
| [PlayerController.cs](../Script/Runtime/Player/PlayerController.cs) — CanAttackBoss／TryAttackBoss 共用实际扣血与攻击间隔，技能教学期间禁止 X 代替按钮。 |

2026-12-10：`JourneyRouteDefinition.characterReferenceHeight` 为统一画布走向动画提供独立素材基准；`JourneyRouteRuntime.ApplyAppearance` 传递给 `PlayerController.SetRouteAppearance`。精神小伙设置2.64，避免待机／跑步大小跳变及低姿动作逐帧拉高；其他走向缺省0沿用原行为。精神小伙已绑定60帧、10片段的可编辑控制器，见 [精神小伙全套动画使用指引](精神小伙全套动画使用指引.md)。

同日跑步素材修订：仅原位替换精神小伙12张跑步PNG，改为均匀平整色块，清除内部白点／杂纹，保持原Sprite GUID、跑步片段和控制器绑定。本轮无运行脚本变更，预览及备份位于 `outputs/rebel-run-flat-2026-12-10`。

## Presentation · 美术表现、相机、跑道与预告

| 脚本 |
| --- |
| [BossPresentation.cs](../Script/Runtime/Presentation/BossPresentation.cs) |
| [CameraFollow.cs](../Script/Runtime/Presentation/CameraFollow.cs) |
| [ChunkLaneLines.cs](../Script/Runtime/Presentation/ChunkLaneLines.cs) |
| [EnemySkillArrowStrip.cs](../Script/Runtime/Presentation/EnemySkillArrowStrip.cs) |
| [EnemySkillTelegraphView.cs](../Script/Runtime/Presentation/EnemySkillTelegraphView.cs) |
| [GhostPounceAnimation.cs](../Script/Runtime/Presentation/GhostPounceAnimation.cs) |
| [JourneyBackgroundAlignment.cs](../Script/Runtime/Presentation/JourneyBackgroundAlignment.cs) |
| [JourneyStageParallax.cs](../Script/Runtime/Presentation/JourneyStageParallax.cs) · 跟随镜头平铺童年到老年的远景，滚动比例在各时期背景预制体中可编辑 |

中年期的 `MiddleAgeBackground.prefab / DistantLandscape` 滚动石栅栏后的楼群、山脊、落日和天空。栅栏、路灯、树、公交站和道路随地图片段移动。中年 BossChunk 通过同向地图和近景贴图的左右边缘拼接。

童年、少年、青年和老年的 `DistantLandscape` 等比滚动，屋顶和树冠轮廓、设施开口及近景拼接均由各自 Sprite 的透明区域定义。

手机端帧率目标由 `LifeJourneySession.Awake` 设置为 60 FPS。`LifeCourseGenerator.GenerateAhead` 在一批片段加载完成后统一同步物理变换。
| [JourneyLaneRails.cs](../Script/Runtime/Presentation/JourneyLaneRails.cs) — 提供近远道脚底高度与 Scene 编辑辅助射线，游戏运行画面不绘制参考线。 |
| [JourneyPassageLayers.cs](../Script/Runtime/Presentation/JourneyPassageLayers.cs) |
| [JourneyPresentation.cs](../Script/Runtime/Presentation/JourneyPresentation.cs) |
| [JourneyScreenEdgeRunner.cs](../Script/Runtime/Presentation/JourneyScreenEdgeRunner.cs) |

## Routes · 走向、阶段效果与闪卡

| 脚本 |
| --- |
| [JourneyFlashcardCollection.cs](../Script/Runtime/Routes/JourneyFlashcardCollection.cs) |
| [JourneyFlashcardPanel.cs](../Script/Runtime/Routes/JourneyFlashcardPanel.cs) — 按时期与形态索引填充 Boss 卡，统计当前页；沿用战胜该 Boss 收录全部形态。 |
| [JourneyRouteRuntime.cs](../Script/Runtime/Routes/JourneyRouteRuntime.cs) |
| [JourneyRouteSettings.cs](../Script/Runtime/Routes/JourneyRouteSettings.cs) |

## UI · 当前可编辑UI数据与交互

| 脚本 |
| --- |
| [JourneyBookOpening.cs](../Script/Runtime/UI/JourneyBookOpening.cs) |
| [JourneyBossWarningView.cs](../Script/Runtime/UI/JourneyBossWarningView.cs) |
| [JourneyButtonClickSound.cs](../Script/Runtime/UI/JourneyButtonClickSound.cs) |
| [JourneyCardPreview3DInput.cs](../Script/Runtime/UI/JourneyCardPreview3DInput.cs) |
| [JourneyCardPreview3DRig.cs](../Script/Runtime/UI/JourneyCardPreview3DRig.cs) — 控制卡片预览、旋转、平移和缩放；Boss 卡使用强度 0.52 的紫色角度幻光，人物卡保留彩虹反光，切卡时恢复各自效果与专武区。 |
| [JourneyCardPreview3DView.cs](../Script/Runtime/UI/JourneyCardPreview3DView.cs) — 3D 卡片打开与交互；Rig 引用缺失时从 UI 资源配置恢复，两处都缺失则返回书本页。 |
| [JourneyCardSkinCatalog.cs](../Script/Runtime/UI/JourneyCardSkinCatalog.cs) |
| [JourneyCollectionBookView.cs](../Script/Runtime/UI/JourneyCollectionBookView.cs) — 可编辑 Boss Cards、Boss 分页 Page 与 Boss Form Index；八张形态卡分两页，描述包含实际技能和躲避方法。 |
| [JourneyCollectionCardView.cs](../Script/Runtime/UI/JourneyCollectionCardView.cs) — 复制卡面文案、图片、内框主题、Boss Card 标记及专武区可见状态；Boss 关闭立绘紫边并改用卡面紫色幻光，人物卡恢复原主题；Boss 图鉴图片主体高度为 400/512 像素，介绍字号由 CardSlot 的 Quote 预制体继承（现为 8，Y=-71.5）。 |
| [JourneyControlTutorial.cs](../Script/Runtime/UI/JourneyControlTutorial.cs) — 基本动作及 Skill 教学；童年跳跃／滑铲都完成前禁止换道，完成后直接允许双向换道，无需幼年换道完成记录。 |
| [JourneyDebugExtraControls.cs](../Script/Runtime/UI/JourneyDebugExtraControls.cs) |
| [JourneyControlTutorialView.cs](../Script/Runtime/UI/JourneyControlTutorialView.cs) — 绑定教学节点，支持障碍前暂停等待跳跃／滑铲输入及童年技能教学。 |
| [JourneyEventPanel.cs](../Script/Runtime/UI/JourneyEventPanel.cs) — 走向保留标题／人物图，描述仅显示武器与技能，普通增益保留回答。 |
| [JourneyEventPanelView.cs](../Script/Runtime/UI/JourneyEventPanelView.cs) |
| [JourneyFirstIntroductionDragInput.cs](../Script/Runtime/UI/JourneyFirstIntroductionDragInput.cs) — 接收开场长卷的拖拽起止事件。 |
| [JourneyFirstIntroductionView.cs](../Script/Runtime/UI/JourneyFirstIntroductionView.cs) — 控制开场长卷播放、进度与拖拽后延迟续播。 |
| [JourneyFlashcardItemView.cs](../Script/Runtime/UI/JourneyFlashcardItemView.cs) |
| [JourneyFlashcardView.cs](../Script/Runtime/UI/JourneyFlashcardView.cs) |
| [JourneyHealthBarView.cs](../Script/Runtime/UI/JourneyHealthBarView.cs) |
| [JourneyHoldButton.cs](../Script/Runtime/UI/JourneyHoldButton.cs) — 冲刺按住／释放／移出；禁用按钮拒绝输入，节点禁用、失焦或切后台清除按住状态。 |
| [JourneyLevelHUDView.cs](../Script/Runtime/UI/JourneyLevelHUDView.cs) |
| [JourneyBossCardSafeLayout.cs](../Script/Runtime/UI/JourneyBossCardSafeLayout.cs) · 优先按预制体定义的同排高度放置 Boss 血量卡，空间不足时向下避让 |
| [JourneyLoadingView.cs](../Script/Runtime/UI/JourneyLoadingView.cs) |
| [JourneyMobileControls.cs](../Script/Runtime/UI/JourneyMobileControls.cs) |
| [JourneyNamingView.cs](../Script/Runtime/UI/JourneyNamingView.cs) |
| [JourneyPlayerShieldView.cs](../Script/Runtime/UI/JourneyPlayerShieldView.cs) |
| [JourneySafeArea.cs](../Script/Runtime/UI/JourneySafeArea.cs) · 居中界面可镜像横向避让。GameHUD 的角色血量框、右上角控件和底部按钮直接使用设备各侧的实际安全边界 |
| [JourneyScreenView.cs](../Script/Runtime/UI/JourneyScreenView.cs) — 可编辑按钮动作绑定，主菜单与关卡齿轮均使用 Settings；Scene Preview Only 在运行时隐藏场景内的编辑预览界面。 |
| [JourneySettingsView.cs](../Script/Runtime/UI/JourneySettingsView.cs) — 绑定音量、信息及实际设置预制体的 DebugToolsButton，调用 ToggleEntryFromSettings，仅切换右上角入口。 |
| [JourneyStageIntroductionView.cs](../Script/Runtime/UI/JourneyStageIntroductionView.cs) |
| [JourneyStageProgressView.cs](../Script/Runtime/UI/JourneyStageProgressView.cs) |
| [JourneyStageSkillButtonView.cs](../Script/Runtime/UI/JourneyStageSkillButtonView.cs) — 走向技能按钮仅在 Boss 区域确认走向后显示，与少年冲刺按钮共用位置；实际命中 Boss 才冷却，童年首次技能自动开启教学。 |
| [JourneyUI.cs](../Script/Runtime/UI/JourneyUI.cs) — 绑定预制体动作与设置返回；按 Boss 关卡入口切换冲刺／技能按钮；时期介绍直接显示六时期精简正文与能力变化提示；HUD 读取时期配置，童年无冲刺、少年开放冲刺、青年起无冲刺、中年起无滑铲、老年小幅单跳。 |
| [JourneyUIFont.cs](../Script/Runtime/UI/JourneyUIFont.cs) |
| [JourneyUIPrefabs.cs](../Script/Runtime/UI/JourneyUIPrefabs.cs) — 正式界面与 Card Preview Rig 资源引用；为丢失 Rig 引用的展示实例提供恢复入口。 |
| [JourneyWelcomeLetterView.cs](../Script/Runtime/UI/JourneyWelcomeLetterView.cs) — 不受暂停影响的信封入场／待拆晃动采样；三段 SampleAnimation Clip 使用 Legacy 格式保证发布程序生效，原拆信动画仍由 Animator 播放；关闭和再次打开时复位离场位移，支持死亡重生后重复读信。 |

## 当前编辑器入口

保留Inspector、属性编辑、当前动画制作和资源选择入口；没有自动重建UI或关卡的旧安装器。

| 脚本 |
| --- |
| [BatchRenameTool.cs](../Editor/BatchRenameTool.cs) |
| [BatchTextureSetting.cs](../Editor/BatchTextureSetting.cs) |
| [BossActorEditor.cs](../Editor/BossActorEditor.cs) |
| [EnemySkillArrowStripEditor.cs](../Editor/EnemySkillArrowStripEditor.cs) |
| [EnemySkillTelegraphEditor.cs](../Editor/EnemySkillTelegraphEditor.cs) |
| [GhostPounceWorkshop.cs](../Editor/GhostPounceWorkshop.cs) |
| [JourneyAudioSettingsEditor.cs](../Editor/JourneyAudioSettingsEditor.cs) |
| [JourneyChunkSpawnerEditor.cs](../Editor/JourneyChunkSpawnerEditor.cs) |
| [JourneyCollectionCardViewEditor.cs](../Editor/JourneyCollectionCardViewEditor.cs) |
| [JourneyLaneHazardEditor.cs](../Editor/JourneyLaneHazardEditor.cs) |
| [JourneyLaneRailsEditor.cs](../Editor/JourneyLaneRailsEditor.cs) |
| [JourneyMusicSettingsEditor.cs](../Editor/JourneyMusicSettingsEditor.cs) |
| [JourneyRouteTools.cs](../Editor/JourneyRouteTools.cs) |
| [JourneyStrollerPickupEditor.cs](../Editor/JourneyStrollerPickupEditor.cs) |
| [LifeEventTools.cs](../Editor/LifeEventTools.cs) |
| [TransformNudgeEditor.cs](../Editor/TransformNudgeEditor.cs) |

## 验证记录

本轮验证脚本仅在 `outputs/cleanup-2026-12-09` 留档，注入隔离副本执行，不编入正式游戏。旧 `Tools` 安装器目录已删除。当前Boss、Boss突进、预制体计划、抉择逻辑测试源码仍保存在 `Tests`。

## 童年期障碍物预制体（2026-12-09）

配置入口见[童年期障碍物预制体使用说明](童年期障碍物预制体使用说明.md)。Chunk01中8件普通对象已提取为实际关联的预制体；本次无新增脚本。Book_Near继续使用JourneyLaneHazard配置碰撞所属跑道，RunningCat继续使用JourneyScreenEdgeRunner控制屏幕边缘起跑与循环帧，其他图片道具保留原组件配置。

童年期障碍补齐：PlacedProps中8个源预制体使用JourneyLaneHazard执行同道触发伤害；7个原纯图片对象新增可编辑Hitbox子节点，书本沿用根碰撞体。近远道为手工绑定，图片及小猫JourneyScreenEdgeRunner动画保持原样。配置尺寸见《童年期障碍物预制体使用说明》。无新增脚本。

## 删除旧UI后的入口清理（2026-12-09）

JourneyUI跳过已停用的EndingPanel、ChoiceHistoryPanel及旧列表图鉴，移除抉择历史页调用；结局沿用StageIntroduction。JourneyScreenView保留旧枚举数值避免现有资产错位。JourneyUIPrefabs.asset去除3个已删除界面/列表项的悬空引用。详情见《UI功能接入与加载动画》。无新建预制体或运行脚本。


## 少年期17种障碍切图与滑铲预制体（2026-12-09）

资源入口见[少年期17种障碍切图与滑铲预制体](少年期17种障碍切图与滑铲预制体.md)。5跳跃、4滑铲、3平台、3移动、2坑洞共17种；4滑铲提供8个近／远道预制体，复用JourneyLaneHazard和JourneyPassageLayers。未新增运行脚本。首次切图隔离验证器位于 `outputs/adolescence-17-2026-12-09/AdolescenceAssetsValidation.cs`。

## 少年期关卡障碍摆放（2026-12-09）

配置入口见[少年期障碍摆放与关卡配置](少年期障碍摆放与关卡配置.md)。17种障碍关联源Prefab摆入Chunk01、ChampChunk、BoringChunk；新增13个非滑铲源Prefab，8个源滑铲按实际少年胶囊校准。JourneyLaneHazard负责跑道碰撞与坑洞异道支撑，JourneyPassageLayers负责滑铲遮挡，JourneyScreenEdgeRunner负责3个移动物件。无新运行脚本；制作与实跑工具位于 `outputs/adolescence-layout-2026-12-09/`，不自动重建资产。实际角色零伤亡完成约101.32米普通路段至Boss入口，未测试完整Boss战。

2026-12-10 穿透修正：`Adolescence/Chunk01` 中课桌通道和远道跨栏把缩放转移到 Visual，根节点回到共享物理地面 Y=-4.81、Scale=1；保持画面位置，恢复站立碰撞和滑铲净空。见《少年期障碍摆放与关卡配置》末尾记录。

后续调整：新增OpenManhole_Near近道源Prefab，Chunk01现有下水道口关联切换至该版本；JourneyLaneHazard危险跑道为近道，SafeLaneSupport支撑远道，无脚本改动。当前手调布局与调整记录见同一配置文档。

田径跨栏比例调整：两张前后层Sprite延长支撑杆，AthleticsHurdle_Near／Far的图片子节点同步缩小至70%；地图实例和碰撞配置保持原样，无运行脚本变更。备份与视觉对比见 `outputs/hurdle-proportions-2026-12-09/`。

后续远道／速度配置：Chunk01中FarLane下的跨栏已关联AthleticsHurdle_Far，复用JourneyLaneHazard及JourneyPassageLayers的远道筛选与排序；LifeJourneySettings.asset少年moveSpeed=3.8、sprintSpeed=6.5，PlayerController沿用原有Profile读取逻辑，无脚本变更。详情与验证见《少年期障碍摆放与关卡配置》。

2026-12-10 冲刺冷却：LifeStageProfile 增加可编辑 `sprintCooldownSeconds`，少年配置为 3 秒。PlayerController 在冲刺松开、停步或被打断时启动冷却；键盘及触屏共用判定，冷却结束后需要重新按下。JourneyUI 令冲刺按钮在冷却期间不可交互并显示预制体已有的禁用态。详见《配置与测试手册》。

## 六时期角色尺寸调整（2026-12-09）

PlayerController继续通过Route Artwork Height控制默认／走向外观的显示尺寸，复用既有动作参考高度和脚底锚点，无脚本改动。源Prefab当前为婴儿1.50、童年2.10、少年2.65、青年2.90、中年2.80、老年2.70，青年最高、衰老后依次略矮；同步美术子节点比例，保留玩家根节点与胶囊碰撞。编辑入口、当前尺寸及验证记录见[五阶段专属动画与预制体说明](五阶段专属动画与预制体说明.md)。最新两阶段调整记录在 `outputs/character-size-aging-2026-12-09/`，前次手动调整脚本仅在 `outputs/character-size-elder-max-2026-12-09/` 留档，不自动重建资产。

## 童年／少年跳跃配置（2026-12-09）

`PlayerController`继续从`LifeJourneySettings.asset → Stages`读取`jumpForce`；2026-12-10按用户要求，少年起跳力度从8降为7，童年仍为7。用于降低少年期跳过滑铲栅栏的单跳高度；本次仅核对配置和读取关系，尚未实跑确认无法跳过。没有修改脚本、二段跳、重力或动画。后续在该配置资产Inspector调整，详见《配置与测试手册》。

F8全技能测试功能已删除：PlayerController不再保留能力覆盖状态或起跳／冲刺力度下限，童年7、少年7直接读取时期配置。

## 删除一键开启所有技能（2026-12-09）

- `JourneyDebugTools.cs`：删除全技能按钮、状态、跨角色同步及设置接口；教学预览仅提示切换到有对应能力的时期。
- `PlayerController.cs`：删除全技能覆盖、幼年解除爬行的调试分支以及跳跃／冲刺／二段跳力度下限。Effective参数直接返回时期赋值；F8其他测试入口保留。


## 童年低跳障碍适配（2026-12-10）

本轮无运行脚本变更。PlayerController 仍直接读取童年 jumpForce=7；书堆正式 Book_Near 预制体根危险框高从 1.25 改为 0.65、Offset Y 改为 0.325。JourneyControlTutorialTrigger 使用既有 Transform 触发逻辑，Chunk01 的 JumpTutorialTrigger 本地 X 从 -0.55 改为 -0.2；滑铲提示保持 X=5.65。真实起点三次跳书／滑铲教学及不跳撞书死亡检查通过；说明与编辑入口见《操作教学与功能解锁说明》，验证产物位于 outputs/childhood-jump-2026-12-10。


2026-12-10 Boss 图鉴八张形态卡、情绪文案、独立图鉴立绘与验证见[Boss图鉴形态卡使用指引](Boss图鉴形态卡使用指引.md)。

- JourneyCardPreview3DRig.cs：通过 PortraitRainbow.shader 为人物白边添加随卡片角度变化的彩虹光，Inspector 强度默认 0.5，保留透明度与 UI 遮罩。

- JourneyDemonSettings.cs / JourneyDemonAttack.cs / JourneyPaperProjectile.cs：新增可编辑技能显示Y偏移与阴影宽度倍率；少年期仅近道偏移0.35、远道保持原位，宽度2倍，预警和显示同步，物理维持共享地面。

- JourneyPaperProjectile.cs / BossDefinition.cs：试卷近道显示偏移独立配置 nearLaneArtworkOffsetY，不再复用阴影偏移；远道保持原位。JourneyLevelHUDView.cs：少年期优先使用独立 paperDragonHeadPortrait，避免全身立绘作为头像。


JourneyLevelHUDView.cs：少年期与青年期分别优先使用 paperDragonHeadPortrait、signGiantHeadPortrait；实际 GameHUD 绑定透明白边头像，独立于 Boss 战斗立绘。

## 精神小伙跑步手部修复（2026-12-11）

仅局部修复少年精神小伙（小混混）跑步第3、4、9、10、11帧手掌灰色污染，无脚本或参数变更；原跑步.anim继续使用原GUID绑定。素材入口及预览见《精神小伙全套动画使用指引》。

## Boss专用头像替换

JourneyLevelHUDView增加signGiantRageHeadPortrait，按青年Boss Actor.FormIndex切换普通／暴走头像；少年paperDragonHeadPortrait与青年signGiantHeadPortrait使用本次用户提供图片。GameHUD预制体新增字段已绑定；布局仍由RectTransform编辑。配置见《Boss血量框编辑说明》。

## 青蛙掏枪跑射素材

新增青蛙跑射5帧及独立跑射.anim（10fps、0.5秒），无新增脚本；尚未接入技能事件。素材规格与编辑入口见《青蛙跑射动画使用指引》。

## 西装跑步举手放下素材

新增5帧透明图片及独立跑步举手.anim（10fps、0.5秒、非循环），无新增运行脚本；尚未绑定技能或Animator状态。原跑步动作保留，配置入口见《西装跑步举手动画使用指引》。

2026-12-11：BossDefinition 的 Paper Rain / Paper Rain Seconds 配置小龙范围试卷雨；JourneyBossController 按独立1秒窗口驱动，JourneyDemonAttack 复用试卷素材显示48张垂直落纸，伤害与显示同步、保留预警和跑道过滤。预警速度由形态 Warning Seconds 控制。

## 工人跑步投掷放下素材

新增5帧透明图片及独立跑步投掷.anim（10fps、0.5秒、非循环），无新增运行脚本；尚未绑定技能或Animator状态。原跑步动作保留，配置入口见《工人跑步投掷动画使用指引》。

## 精神小伙跑步投掷放下素材

新增5帧透明图片及独立跑步投掷.anim（10fps、0.5秒、非循环），无新增运行脚本；尚未绑定技能或Animator状态。原跑步动作保留，配置入口见《精神小伙跑步投掷动画使用指引》。

## 左下角冲刺与冷却显示

`JourneySprintButtonView.cs`挂在GameHUD的TouchControls/SprintButton，读取PlayerController的现有冲刺冷却并更新可编辑CooldownFill和CooldownText。JourneyUI保持少年Boss战冲刺按钮可见。位置在预制体RectTransform修改，冷却时长在LifeJourneySettings少年阶段修改；详见《GameHUD移动端操作说明》。

2026-12-11：PlayerSkillSettings.cs / JourneyPlayerSkill.cs 接入青蛙水弹、精神小伙棒球棍、工人扳手、西装男雨伞，按抬手帧释放并在飞行命中后扣血。PlayerController统一技能入口；BossActor / BossPresentation增加命中闪烁。详见《四时期角色技能动画与飞行命中》。

## Boss形态头像

BossDefinition.cs的BossFormDefinition新增hudPortrait，JourneyLevelHUDView.cs优先读取当前形态头像；四个Campaign Boss配置的8个形态全部绑定。结算变形期间沿用旧形态，正式进入下一形态时自动切换。使用说明见《Boss血量框编辑说明》，截图见outputs/boss-form-portraits。

Boss头像纠正：ChildhoodBoss.Forms[0].hudPortrait绑定HeadGhostLeft；少年小龙继续绑定原GUID的HeadSmallPaperDragon，内容改为用户提供的正确头部。无脚本逻辑改动。

MiddleAgeBoss第三形态hudPortrait使用HeadLargeWhirlwind（用户image-0 (73).png），替换误用的旋风技能图；无运行脚本修改。

BossFormDefinition新增hudPortraitOffset；JourneyLevelHUDView按偏移差值调整头像。童年黑影怪与少年小试卷龙配置Y=20，其余形态为0。

BossFormDefinition新增hudPortraitScale（默认1），JourneyLevelHUDView按比例差更新头像尺寸。黑影怪设0.92，其他形态保持默认。

## 开挂伤害测试

JourneyDebugTools新增DamageCheatEnabled及辅助栏DamageCheatButton；PlayerController.TryAttackBoss读取开关，开启使用20点，关闭恢复damage字段（默认1），传给JourneyPlayerSkill或Boss回退伤害接口。详见《F8测试工具使用说明》。

## 无敌穿透调试

JourneyDebugTools增加InvincibleNoclipEnabled和开关，角色更换后重新应用。PlayerController.SetDebugObstacleNoclip只排除Obstacle层并恢复原设置；HitHazard免伤，CanStandUp／IsSupportingGround忽略被穿透障碍。JourneyLaneHazard.RefreshPhysics按角色穿透状态忽略碰撞，关闭后恢复原近远道判定。配置见《F8测试工具使用说明》。


## 大龙技能拆分与巨人列车／路牌（2026-12-11）

- `BossDefinition.cs`：Paper Spray新增Burst Pause Seconds、ShotTime统一时钟；形态新增Summon Animation、两种动作尺寸校准、Rain Paper Scale、Train Charge／Train Warning Seconds、Sign Summon配置及校验。
- `BossPresentation.cs`：按本次技能选择Attack／Telegraph片段及等比尺寸校准；结束恢复待机尺寸。
- `JourneyBossController.cs`：喷射／试卷阵法动作分离；巨人列车长预警与两道路牌交替，复用JourneyBossLaneDash左出右回，按末道持续时间结束召唤。
- `JourneyDemonAttack.cs`：连喷转段停顿与下一道预警共用ShotTime；试卷雨可配置大小；两道路牌延迟长出，图片与触发范围随长出进度同步。
- `SignGiantTrainCharge.anim`：现有列车序列加等比1.1／1.2／1.3三帧，两个巨人形态已绑定。

编辑位置及当前参数见《大龙与路牌巨人技能配置》。本轮只编译和静态检查，未试玩。

2026-12-11尺寸纠正：ExamPaperProjectile喷射试卷的Artwork Scale恢复0.3、碰撞框恢复0.36×0.48；仅召唤阵法的Rain Paper Scale保持2。无脚本改动。

2026-12-11喷射配置：AdolescenceBoss第二形态Paper Spray / Burst Pause Seconds调整为0.5秒；单张间隔仍为0.06秒。无脚本改动。


## Boss死亡击飞退场（2026-12-11）

- `BossDefinition.cs`：顶层Defeat Flyout Seconds／Defeat Flyout Rise及配置校验，四个Campaign资产显式设0.65秒／0.6单位。
- `BossActor.cs`／`BossPresentation.cs`：最终死亡冻结当前姿势、动画缩放，不继续死亡动画的缩小或渐隐。
- `JourneyBossController.cs`：最终死亡专用右侧击飞，从被击败的位置开始，按当前可见包围框计算完全出屏终点；不再走战斗中的位置锚定、缩小与透明度衰减。中间形态切换保留。

编辑入口见《大龙与路牌巨人技能配置》末尾。编译通过，未试玩。


## 路牌巨人双技能与列车换道回程（2026-12-11）

JourneyBossController改用nextGiantAttackIsTrain单独交替路牌召唤／列车，从路牌开始，列车首发道随机；状态文案显示路牌技能。JourneyBossLaneDash增加仅列车启用的回程分支：从另一道左侧驶向右侧原X，镜像车头，回程同样扫掠命中；取消或结束恢复原朝向。JourneyDemonAttack.SetDashLane同步回程逻辑跑道、预警位置和伤害判定，换道时重置单段命中记录。黑影怪原突袭不变。运行脚本编译通过，未关卡试玩。

2026-12-11：JourneyDemonAttack.CreatePaperRain将召唤试卷数量从48减为32；UpdatePaperRain按实际数量均分下落相位，不影响Paper Spray配置及预警时间。


## Boss配置中文Inspector（2026-12-11）

`Assets/Editor/BossDefinitionEditor.cs`：BossDefinition专用Inspector，将顶层、形态、跑道突袭、试卷喷射、路牌召唤及动画片段标签显示为中文；仍使用SerializedProperty编辑，保留Undo和多选，不改序列化字段名及现有资产值。默认Inspector下展开形态和技能分组即可配置。中文对照见《大龙与路牌巨人技能配置》。编辑器脚本独立编译通过。


2026-12-11：JourneyControlTutorialView增加skillHighlightCanvas引用，仅技能教学时提升SkillButton绘制顺序，退出教学关闭独立排序。GameHUD绑定可编辑Canvas及GraphicRaycaster，使技能按钮和子节点指示文字显示在遮罩上方且仍可点击。见《操作教学与功能解锁说明》。


## 路牌技能素材与可见落点修复

JourneyBossController.PrepareAttack根据Player.CurrentSpeed和预警时间预测路牌落点，第二道加上延迟1秒的行进距离，修复召唤落在角色身后。BossDefinition新增trainTransformationSpeed，中文Inspector显示“列车变形速度倍率”；青年Boss两形态配置1.6，基础预警除以倍率同步变形。SignGiantTrainCharge末三帧X=1.1／1.2／1.3，Y=0.966667／0.933333／0.9，Z=1。新路牌保留GUID移至Assets/Art/Combat/SignGiant/路牌.png并绑定两形态。编译检查通过，未试玩。


## 中年Boss第三形态待机替换

## 中年Boss龙卷技能

`BossDefinition.cs` 新增 `BossTornadoSettings`，支持小龙卷连续跨屏、中龙卷双道召唤、大龙卷前方挡风与双道小龙卷交替。`JourneyTornadoAttack.cs` 负责长预警、跑道移动、返回路径和扫掠命中，`JourneyBossController.cs` 负责按形态生成与取消技能。配置见《中年Boss龙卷技能配置》。

BossDefinition新增areaSkillSprite／areaSkillAnimation；BossDefinitionEditor显示“范围技能图片／范围技能循环动画”。JourneyDemonAttack使用独立技能素材并按共享攻击时钟采样帧动画，暂停冻结。MiddleAgeBoss第三形态绑定新6帧待机，旧素材及GUID移到技能目录并作为范围攻击播放。详见《中年Boss第三形态待机与技能》。


中年Boss第三形态切图补修：清理6帧封闭黑底孔洞，保留面部深色细节，无脚本变更；见《中年Boss第三形态待机与技能》。


## 地图循环与五时期远景核对（2026-12-11）

无运行脚本修改。JourneyStageParallax控制独立远景循环，LifeCourseGenerator初始化；五时期背景预制体均绑定且scrollRate=0.42。修复StageMaps分层贴图边缘，保持GUID及1672×941尺寸；幼年室内保持原图。见《关卡地图循环与视差检查》，预览及备份位于outputs/stage-map-seam-check。


童年前景消失修复：无脚本改动。ChildhoodBackground、Chunk01、BossChunk共6处失效背景Sprite引用更正为实际ChildhoodForeground素材GUID；保留0.42视差与原布局。见《关卡地图循环与视差检查》。


老年期恢复单张地图：OldAgeBackground和Chunk01背景引用OldAge.png，移除背景模板的DistantLandscape视差节点；无脚本改动，其他时期视差保持。见《关卡地图循环与视差检查》最后一节。

童年前景循环边界补修：无脚本改动，ChildhoodForeground和Childhood整图循环平移，将接缝移开树冠及滑梯，保留完整主体。详见地图循环检查文档。

童年场景局部素材更新：树左移20像素、滑梯与秋千后方补连续草丛，无脚本或配置逻辑变化。

童年树素材纠正：左树替换为右树同造型同尺寸副本，无脚本改动。


少年近景拼接方向修复：BossChunk/StageMap02关闭SpriteRenderer.Flip X；统一9处近景方向，无脚本修改。见《关卡地图循环与视差检查》。

闪卡图鉴退出按钮素材调整：Assets/Resources/JourneyUI/CollectionBook/ExitBackButton.png右侧燕尾双角改为居中单尖角，保留512×400尺寸、返回箭头和原meta引用，无脚本修改。预览及原图备份：outputs/collection-exit-single-point。

老年地图云层接缝修复：仅更新OldAge.png天空局部，未启用视差，无脚本改动。

老年地图局部清理：移除悬空绿色树叶残片，无脚本变更。

老年地图远山补修：连接山脊和山体缺口，单纯贴图修改，无脚本变化。


## 老年期人生回顾与祝愿弹幕

- `JourneyOldAgeDanmakuSettings.cs`：可编辑的回顾模板、两行时序、祝愿条数／密度／速度／文案池、最后一句颜色和输入字数。
- `JourneyOldAgeDanmaku.cs`：五期回顾→祝愿池→暂停输入→单独播放最后一句→向右走并变为墓碑→2秒渐黑→结束；读取本次抉择品质和走向，不写存档；场景重载及运行重开清空。
- `JourneyOldAgeDanmakuView.cs`：预制体绑定、TMP弹幕池和滚动、输入法保护、空白校验与确认；不重建输入界面布局。
- `LifeJourneySession.cs`：建立弹幕管理器、重开重置、阻止老年期按原路程自动结算，输入暂停与无倒计时恢复、最后一句结束后启动墓碑离场，待2秒渐黑完成后进入结局。
- `LifeStage.cs`：末尾追加ReflectionInput状态，保留已有状态编号；`JourneyRunState.lastWords`仅存本次运行；`JourneyUI.IsShowingDialog`识别输入状态。
- `LifeCourseGenerator.cs`：老年期按原背景块跨度循环生成，保持回收；其他时期有限关卡规则保留。老年Chunk01移除旧障碍地形，保留完整OldAge背景与WalkwayGround。

正式配置：Assets/Resources/JourneyOldAgeDanmakuSettings.asset；实际UI：Assets/Resources/JourneyUI/OldAge/OldAgeDanmakuPanel.prefab。见《老年期回顾弹幕使用指引》。编译、隔离Unity序列及静态引用检查，未正式关卡试玩。


## Boss图鉴按时期归组（2026-12-12）

无运行脚本改动。CollectionBook.prefab的BossSpreads由2页改为4页，Groups按时期合并为童年1张、少年2张、青年2张、中年3张；JourneyFlashcardPanel沿用既有分页、解锁和统计逻辑。保留全部卡及3D详情绑定。见《Boss图鉴形态卡使用指引》。


2026-12-12：JourneyControlTutorialView新增跳跃／滑铲高亮Canvas引用，教学时保留两按钮槽位；GameHUD的提示与箭头按按钮安全区域居中，独立显示在遮罩之上。BossDefinition新增paperRainLaneInterval、中文Inspector对照；JourneyBossController给大龙随机先手生成双道阵法并延长整体攻击时长，JourneyDemonAttack按道延迟统一预警／落纸／伤害。对应说明见操作教学文档及大龙配置文档。

## 2026-12-12 待更改事项

- `PlayerController.BeginStageExitRun` 清理跳跃和动作状态，恢复胜利退场的跑步动画。
- `JourneyEventPanel` 与 `JourneyEventPanelView` 负责三类增益图标、时期选中描边和 1.05 倍选择反馈，静态布局保存在 EventChoicePanel。
- `BossSignSummonSettings.count` 与 `BossLaneDashSettings.roundTrips` 分别控制一轮路牌数量和列车来回次数。
- `JourneyBossLaneDash` 处理多次列车去回与每段跑道伤害。`JourneyBossController` 编排召唤、预警、护盾及双龙卷。
- `JourneyTornadoAttack` 处理世界速度、屏外换道、共享物理地面判定、独立护盾动画和生命周期清理。`JourneyPlayerSkill` 使用 `DamageTargetBounds` 将玩家技能指向护盾或 Boss。
- `JourneyDemonDefinition.playerViewportX` 与 `CameraFollow` 控制青年战斗取景，`verticalSway` 控制 Boss 上下浮动。
- `JourneyOldAgeDanmakuSettings.speedMultiplier` 统一缩放回顾、祝愿和最后一句速度，回顾发射间隔按实际速度避免重叠。
- `JourneyWelcomeLetterView.Opened` 通知拆封完成。`JourneyOldAgeDanmakuView` 在动画信纸内开启输入，确认后恢复最后一句流程。

配置与操作说明见《中年Boss龙卷技能配置》《大龙与路牌巨人技能配置》《横屏三选一卡片界面说明》《老年期回顾弹幕使用指引》。

## 2026-12-12 本轮验证

Unity 2022.3.62f3 的项目内验证副本通过 63 项运行检查，包含实际青年和中年 Boss 入场、暴走四路牌、列车第二个来回、退场动画、龙卷速度与换道、真实跳跃伤害、护盾承伤与满 10 秒消失、拆信输入及实际结局回调。结尾回归将验证副本的祝愿条数设为 4 以加速流程，正式配置为 60 条。另通过现有血量 49 项与突袭时间轴 66 项逻辑断言。

正式预制体、脚本和资源与最终验证副本逐项核对。报告及画面保存在项目内 `Logs/ChangeRequestQA/`，该目录属于本地验证缓存。

2026-12-12 弹幕文案补充。`JourneyOldAgeDanmakuSettings.asset` 的祝愿文案池加入用户提供的13条短句，共73条，按配置每轮随机播放60条。文案编辑入口见《老年期回顾弹幕使用指引》。

## 老年期墓碑离场（2026-12-12）

- `JourneyOldAgeFarewell.cs`：实际过场预制体的行为；固定相机、按可见右边界行走、人物与墓碑交叉淡变、停留及2秒黑幕，再调用结束。使用非缩放时间；取消/销毁清理墓碑与透明度。
- `LifeJourneySession.cs`：`FinishOldAgeReflection` 启动 Farewell，`CompleteOldAgeFarewell` 在全黑后设置完成标记及显示原有结局；重开/菜单/场景加载统一取消过场。
- `PlayerController.cs`：`BeginFarewellWalk` / `StopFarewellWalk` / `EndFarewellWalk` 在冻结世界时保留跑步动画和贴地显示，临时关闭物理模拟并在清理时恢复。
- `LifeStage.cs`：末尾追加 `Farewell`，不改变已有状态编号。
- 可编辑资产：`Assets/Resources/JourneyUI/OldAge/OldAgeFarewell.prefab`、`Assets/Prefabs/Obstacles/OldAge/Tombstone.prefab`、`Assets/Art/Obstacles/OldAge/Tombstone.png`。详见《老年期回顾弹幕使用指引》。

本次墓碑离场在 Unity 2022.3.62f3 隔离项目中通过35项运行检查：实际老年场景、最后一句离屏触发、四种宽高比（16:9／2169:1080／20:9／4:3）、向右行走动画、人物与墓碑淡变、下移0.25的跑道落点、2秒渐黑、全黑后结局及重开清理。正式资产与验证副本逐项一致。运行报告和过场截图位于 `outputs/oldage-farewell/`；未做手机真机试玩。

## 取消二段跳（2026-12-12）

- `PlayerController.cs`：移除空中追加起跳的速度重置分支；键盘空格与移动端跳跃按钮共用单跳逻辑。保留离地宽容和落地输入缓冲，落地后可再次正常跳跃；`CanDoubleJump` 兼容入口恒为 false。
- `LifeStage.cs`：操作提示不再显示二段跳；旧二段跳配置字段仅用于兼容旧序列化数据，已隐藏且不参与行为。
- `LifeJourneySession.cs`：不再根据旧二段跳开关触发能力解锁音效。
- `LifeJourneySettings.asset` 六个时期的旧二段跳开关及力度全部清零，角色预制体旧力度同步清零。各时期单跳力度保持原值；幼年仍不能跳跃。操作说明和配置手册已同步，历史验证记录中的二段跳不代表当前能力。

2026-12-12取消二段跳验证：运行脚本编译通过；Unity 2022.3.62f3隔离正式场景通过49项检查，覆盖六期配置及操作文案，童年／少年／青年正常单跳、空中连续按跳跃不追加速度或重播蹬地、落地后重新起跳，以及旧配置被误开也不恢复二段跳。正式脚本、配置和角色预制体与验证副本一致；报告位于 `outputs/single-jump/runtime-report.txt`。未做手机真机试玩。

## Boss 图鉴童年与少年合页（2026-12-12）

- `CollectionBook.prefab`：童年黑影怪移入少年同一跨页，左1右2；Boss目录从四页缩为三页，童年/少年共用 Page=0，青年Page=1，中年Page=2。顶部说明文字在预制体中关闭，保留八张原卡、时期标签和详情绑定。
- `JourneyCollectionBookView.cs`：`showBossCollectionCount` 是可编辑的Boss页收录统计显示开关，正式资产关闭。
- `JourneyFlashcardPanel.cs`：按页签及该开关显示统计，人物页统计仍可用；继续从预制体读取分组，不在运行时重排。
- 编辑说明见《Boss图鉴形态卡使用指引》；修改前备份、布局记录及Unity画面位于 `outputs/boss-book-combined/`。本项取代前面的“Boss图鉴按时期归组”四页布局。

Unity 2022.3.62f3隔离预览已完成：已逐张查看2169:1080下的三个Boss跨页、首页未收录状态和切回人物页的画面；顶部说明不再出现，三卡未重叠或越过书页，页码为1/3至3/3，人物统计保留。八张Boss的按钮及卡片引用与修改前一致。正式资产与预览副本完全一致；未做手机真机试玩。报告和画面位于 `outputs/boss-book-combined/`。

2026-12-12 跳跃教学箭头定位修正。`JourneyControlTutorialView.jumpPoint` 控制正式 HUD 的跳跃专用箭头显隐，该箭头随 JumpButton 的预制体层级定位。滑铲继续使用原 point。编辑入口见《操作教学与功能解锁说明》。

2026-12-12 测试免伤受击反馈。`PlayerController.HitHazard` 在 DebugInvulnerable 分支触发既有受击闪烁，连续接触时保持闪烁进度，生命与护盾保留。参数继续由角色组件编辑，详见《F8测试工具使用说明》。

## 2026-12-12 龙卷动画与老年墓碑进度

- `BossTornadoSettings` 提供两类移动龙卷的循环动画、独立外观倍率和龙卷／预警共用的上下偏移。`JourneyBossController` 将参数传入真实技能对象。
- `JourneyTornadoAttack` 播放移动和护盾动画，并将移动技能的每帧可见底部对齐跑道，动画受暂停时钟控制。
- `JourneyOldAgeDanmakuView.PlayedLineCount` 累计已离屏文字和当前文字的移动比例。`JourneyOldAgeDanmaku.RouteProgress` 按实际配置条数计算进度。
- `JourneyOldAgeFarewell.RouteProgress` 提供向右行走完成比例。`LifeJourneySession.OldAgeRouteProgress` 将它映射到最后预留路程，`JourneyLevelHUDView` 与会话进度共用该结果。
- `JourneyUI.ShowFarewellHUD` 在墓碑行走期间保留路程并隐藏操作按钮。

编辑方法见《中年Boss龙卷技能配置》《老年期回顾弹幕使用指引》《路程条与Boss标记说明》。

本轮 Unity 2022.3.62f3 验证通过59项检查，覆盖动画实际换帧、每帧落地对齐、近远道预警下移、外观2倍／0.8倍、暂停和清理，以及老年期超出旧地图终点仍保留进度、最后一句、墓碑行走、0%时机和重开。结尾测试将验证副本祝愿条数临时设为4，正式资产保留60条。报告和截图位于 `Logs/TornadoAnimationAlignmentQA/`。
中龙卷本体和大旋风召唤的中龙卷共用 `中旋风/待机/idle.anim`。运行入口分别为 `BossPresentation` 和 `JourneyBossController.SpawnMovingTornadoes`，后者由 `JourneyTornadoAttack` 采样中龙卷循环动画。接入通过 `MiddleAgeBoss.asset` 的素材引用完成，编辑方式见《中年Boss龙卷技能配置》。

2026-12-12 完整项目远端备份与跨电脑交付。所有已保存源资产和meta统一提交，完整压缩包另内置24个Unity包依赖。打开方式、Unity版本与检查范围见《项目完整备份与跨电脑打开》。

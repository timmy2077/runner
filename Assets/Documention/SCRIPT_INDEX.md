# 浮生六阶脚本功能与配置索引

本索引解释所有现存自有 Unity 脚本的职责、挂载与配置入口。日常联调先读 [配置与测试手册](配置与测试手册.md)，再用 Unity 菜单“浮生六阶/配置与测试台”修改资源并进入指定时期。

正式人生不存档、不续玩、不分标准/短篇；死亡或重生从幼年开始。所有存档读写均已移除，闪卡和音量只在本次应用会话有效，重启或停止 Play 清空。Health、Combat 等兼容类不表示正式玩法启用攻击。

## 入口与资源关系

| 需要修改 | 入口 |
| --- | --- |
| 每时期速度、动作、时长、文案 | Assets/Resources/LifeJourneySettings.asset 的 Stages |
| 幽灵造型、水弹、入退场及预告时间 | Assets/Resources/JourneyDemonSettings.asset |
| 三次抉择、选项、增益与触发进度 | Assets/Resources/LifeEventSettings.asset |
| 走向角色、闪卡卡面和描述 | Assets/Resources/JourneyRouteSettings.asset |
| 普通预制体片段池与拼接长度 | 六阶段场景中的 ChunkSpawner |
| 单个障碍所属跑道 | 预制体具体障碍的 Journey Lane Hazard → 所属跑道：近道 / 远道 / 两道 / 自动分配；碰到即死亡：开 / 关 |
| 两条跑道的脚底高度、间距 | 六阶段场景中的 跑道射线 → 近道射线 / 远道射线，调整各自 Position Y；菜单“浮生六阶/选择跑道射线”可定位 |
| 程序地形备用模式权重 | Assets/Resources/JourneyGenerationSettings.asset |

## 当前主线运行脚本

标注“自动创建”的组件不用手动挂载；同一个职责只保留一份实例。以下按代码目录列出。

### 人生流程与测试

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyDebugTools.cs](../Script/Runtime/Core/JourneyDebugTools.cs) | 右上角“测试 · F8”按钮与六时期直达面板，可设置进度、传送、全技能解锁、测试免伤、预览抉择、进入 Boss 区、检测重生。打开时暂停跑酷，关闭后恢复。 | Editor 或 Development Build 自动挂在 Life Journey；正式非开发构建不启用。主菜单/跑酷/抉择/死亡均可点击常驻入口；点击时期或重新开始当前时期均从该关起点重开，清空本轮进度；滑块只用于当前关卡传送。加载后点“重新开始这一程”。全技能开关解除跳跃/二段跳/冲刺/滑铲限制，跨时期保留，可恢复原限制。测试收藏与正式收藏分离。 |
| [LifeJourneySession.cs](../Script/Runtime/Core/LifeJourneySession.cs) | 唯一人生状态机，管理主菜单、开场、跑酷、暂停、抉择、死亡、重生、阶段转场和结局；新人生从第0阶段开始。 | 启动时自动创建常驻 Life Journey 对象，不要再手挂第二份。NewJourney 开新人生；RestartCurrentStage 从当前时期起点重开并清空本轮进度，等地形与玩家初始化后自动开始跑酷，不再停在介绍页；DebugEnterStage 仅用于测试；Run 属性只是当前人生内存数据；不提供存档、续玩或检查点恢复接口。 |
| [LifeJourneySettings.cs](../Script/Runtime/Core/LifeJourneySettings.cs) | 六阶段总配置；按场景名定位阶段并加载 Boss、程序地形和公共图片引用。 | Assets/Resources/LifeJourneySettings.asset；六个 Stages 按幼年→老年排列。sceneName 必须在 Build Settings。旧 attackCooldown/checkpoint/short 字段仅兼容，不提供模式或续档。 |
| [LifeStage.cs](../Script/Runtime/Core/LifeStage.cs) | 声明六个时期、人生流程状态、心魔类型及 LifeStageProfile；Controls 根据当期能力生成操作文字。 | 数据声明，无需挂载。阶段速度、跳跃、冲刺、二段跳、下蹲、时长、场景名和文案在 LifeJourneySettings.asset 的 Stages 配置。 |

### 角色

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [PlayerController.cs](../Script/Runtime/Player/PlayerController.cs) | 持续移动、停止、换道、单跳/二段跳、冲刺/滑铲、落地检测（含同道非致命平台）、危险判定、走向外观替换、测试免伤及全技能解锁。 | 挂在玩家根节点，需 Rigidbody2D+CapsuleCollider2D、Player 标签、Ground 层掩码；阶段能力由总配置覆盖。Lane Change Seconds 默认 0.6 秒，动作中点提交跑道判定；Slide Duration 默认 0.72 秒，点按滑铲、半高碰撞体和低顶起身保护。跑道高度由场景 JourneyLaneRails 的两条射线控制，旧 laneSpacing 仅供没有射线的场景兼容；Route Artwork Height 控制显示高度；六时期预制体按婴儿 1.50、童年 2.40、少年 3.15、青年 3.60、中年 3.53、老年 3.15 配置（脚本新组件默认值仍为 2.4），脚底对齐，物理判定不随外观缩放。带 Animator 或视觉预制体的外观沿用自身动画缩放。测试台通过 SetDebugAllSkills 启用能力覆盖，CanJump/CanSprint/CanDoubleJump/CanSlide 与 Effective 数值供输入、物理和 HUD 共用，不改写阶段配置。 |

### 主界面与抉择界面

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyEventPanel.cs](../Script/Runtime/UI/JourneyEventPanel.cs) | 三选一抉择与结果面板；展示走向角色闪卡、选中状态、确认与继续；支持键鼠/触控。 | LifeEventDirector 自动添加；字体、字号、背景透明度和键盘快捷键由 LifeEventSettings.asset 配置。预览不提交。 |
| [JourneyHoldButton.cs](../Script/Runtime/UI/JourneyHoldButton.cs) | 将触摸/鼠标按下、抬起、移出按钮转为持续按住状态；关闭对象时清理按住输入。 | 运行时UI按钮自动添加，onHeld 由 JourneyUI 绑定；无需在Inspector另挂回调。 |
| [JourneySafeArea.cs](../Script/Runtime/UI/JourneySafeArea.cs) | 读取屏幕安全区，刷新 UI 内容锚点并保留内边距，避开刘海/挖孔/手势区；支持左右横屏切换。 | HUD、对话内容、抉择页、图鉴页和测试台自动接入；Create 创建安全区内容容器，也可挂在 Canvas 下的拉伸内容 RectTransform；不要挂在相机、Canvas 根或全屏底色上，也不要重复嵌套。见横屏手机适配说明。 |
| [JourneyUI.cs](../Script/Runtime/UI/JourneyUI.cs) | 生成主菜单、HUD、能力提示、暂停、倒计时、死亡、过渡、结局、设置与收藏入口。 | 由会话自动添加；中文字体运行时选择；时期介绍界面统一提供“重新开始这一程”，点击后从当前时期起点直接开始。主菜单只有开始人生与收藏等入口，无标准/短篇选择或继续人生；参数与文案主要来自阶段配置。 |

### 人生抉择

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [LifeEventDirector.cs](../Script/Runtime/Events/LifeEventDirector.cs) | 按进度或实体触发器打开抉择，确认后记录本轮选择并应用走向/增益，继续时倒计时与保护；支持纯预览。 | 会话自动添加；Schedule By Progress 默认开启。幼年、老年不触发正式抉择；事件期间暂停游戏推进。不要用旧 Answer 问答替代。 |
| [LifeEventState.cs](../Script/Runtime/Events/LifeEventState.cs) | 声明本轮选择记录、待选快照和防重复提交数据；Commit 将一个待选事件写入本轮历史。 | 纯内存数据，不挂载、不跨局读档。重生/返回主菜单后由会话清空当前人生记录。 |
| [LifeEventSettings.cs](../Script/Runtime/Events/LifeEventSettings.cs) | 声明三类抉择、增益类型、事件与三个选项；校验ID唯一性及内容。 | Assets/Resources/LifeEventSettings.asset：四个时期各3个事件；kind 依次 StageBenefit/Direction/DemonBenefit，triggerProgress 默认.15/.35/.58；options 必须3项。走向填 routeId，增益填 benefit/benefitAmount。 |
| [LifeEventTrigger.cs](../Script/Runtime/Events/LifeEventTrigger.cs) | 可选实体事件范围：追踪玩家进入/离开，向Director提出请求，并显示范围Gizmo。 | 手动触发模式时挂在安全区域，BoxCollider2D 勾 Is Trigger；eventId 选事件库ID，requireGrounded 控制落地要求，reserveFlatGround+safePadding 仅在程序地形模式预留平地。自动模式无需重新布点。 |

### 走向与闪卡

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyFlashcardCollection.cs](../Script/Runtime/Routes/JourneyFlashcardCollection.cs) | 本次应用会话内记录走向闪卡 ID，去重；正式、测试、烟测分别用内存集合。 | 静态工具无需挂载。Clear 清当前集合，ResetSession 清所有集合；每次启动/进入 Play 自动清空，不使用 PlayerPrefs 或文件。 |
| [JourneyFlashcardPanel.cs](../Script/Runtime/Routes/JourneyFlashcardPanel.cs) | 生成闪卡图鉴：按时期展示已解锁卡面与说明；未解锁显示统一占位轮廓，支持滚动查看。 | JourneyRouteRuntime 自动添加，卡片内容由 JourneyRouteSettings 读取；主菜单与结局入口调用 ShowCollection。增加走向条目即可扩充图鉴。 |
| [JourneyRouteRuntime.cs](../Script/Runtime/Routes/JourneyRouteRuntime.cs) | 应用第二抉择角色替换与卡片解锁；管理本阶段保护次数、预警加时、恢复保护；阶段切换重置临时增益。 | 会话自动添加。CurrentRoute 只在当前阶段有效；ProtectionCharges、WarningBonusSeconds、RecoveryGraceSeconds 为运行状态，配置值来源于事件选项。增益不会恢复年龄已失去的动作。 |
| [JourneyRouteSettings.cs](../Script/Runtime/Routes/JourneyRouteSettings.cs) | 定义走向ID、适用时期、标题描述、闪卡图片、角色图片/动画/纯视觉预制体与主题色，并校验重复ID。 | Assets/Resources/JourneyRouteSettings.asset；routeId 与第二抉择 option.routeId 一致。cardSprite 是整张卡面；characterSprite 是透明角色；样例复用时usesPreviewArt为true，正式替换后关闭；lockedSilhouette配置统一未解锁轮廓；characterVisualPrefab 只能有视觉，不能含刚体、碰撞器或玩家脚本。 |

### Boss遭遇

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyBossController.cs](../Script/Runtime/Encounters/JourneyBossController.cs) | 幽灵探头、靠近、悬浮、出招与缩小淡出；通关让路，不受伤、不需要玩家射击。 | 遭遇控制器自动创建 SpriteRenderer+此组件；外观高度/颜色/入退场秒数读Boss配置。旧 Health/TakeHit 接口仅兼容，不产生血条或击杀。 |
| [JourneyDemonAttack.cs](../Script/Runtime/Encounters/JourneyDemonAttack.cs) | 一次危险的预告→生效→清理生命周期；地面标记和叹号先出现，再生成阴影或移动水弹。 | Boss 自动创建；读取对应 JourneyDemonDefinition 与 JourneyDemonStrike。按 LaneIndex 过滤实际判定，预告/图片按远近道偏移。 |
| [JourneyDemonHitbox.cs](../Script/Runtime/Encounters/JourneyDemonHitbox.cs) | 将阴影障碍触发器 Enter/Stay 转交当前攻击拥有者，统一处理状态、跑道与危险判定。 | JourneyDemonAttack 自动添加；不单独配置，不要挂在普通地面。攻击退场后碰撞器失效。 |
| [JourneyDemonPatterns.cs](../Script/Runtime/Encounters/JourneyDemonPatterns.cs) | 纯规则生成单次攻击计划：目标跑道、位置、宽高、低障碍或水弹及速度；保证一轮只威胁单道。 | 纯代码，不挂载。调整出招组合改 Build 规则；数值必须适配当期剩余能力，不能要求青年冲刺或中年二段跳。 |
| [JourneyDemonSettings.cs](../Script/Runtime/Encounters/JourneyDemonSettings.cs) | 声明 Boss 生命周期和每个心魔的预告、持续、恢复、入退场、图片与文案。 | Assets/Resources/JourneyDemonSettings.asset；四个条目 Fear/Anxiety/Confusion/Pressure，默认.72入场/.94退场。sprite 暂共用幽灵，projectileSprite 配水弹；warningSeconds≥1，visualHeight 控显示尺寸。幼年/老年无Boss。 |
| [JourneyEncounterDirector.cs](../Script/Runtime/Encounters/JourneyEncounterDirector.cs) | 按路程进入 Boss 遭遇、驱动入场/活动/退场与通过结算；清理攻击；不再挡住玩家前进。 | 会话为当前关卡自动创建 Journey Encounters 并初始化。阶段 demon 关联同类型配置；MovementLimit 不再限制移动。SynchronizeProgressForTesting 供安全进度传送重置遭遇。 |

### Boss水弹

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyProjectile.cs](../Script/Runtime/Combat/JourneyProjectile.cs) | Boss 喷出的移动水弹；运动、寿命、跑道筛选和命中清理，已不再是玩家武器。 | JourneyDemonAttack 自动创建 Kinematic Rigidbody2D+Trigger；图片读Boss projectileSprite。与物理地面共用高度，仅视觉偏移跑道，判定先检查LaneIndex。 |

### 关卡生成

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [ChunkSpawner.cs](../Script/Runtime/Generation/ChunkSpawner.cs) | 场景持有片段目录与加载参数；正式时期启动 LifeCourseGenerator，目录全组走完一次，可组内洗牌；默认按实际背景边缘自动拼接。 | 六阶段场景原 ChunkSpawner 对象：difficultyLevels/chunks、appearanceCount建议1；connectByEdges显示“按边缘自动拼接”，允许不同宽度；spawnDistance/chunkStartLocalX仅作固定模式或测量失败备用。spawnOffset预载距离，initialChunkCount≥1，initialSpawnPosition为首块根坐标；playerStartInset为实际左端内侧出生距离；Scene显示出生标线；keepBehindChunks保留后段，shuffleWithinGroups可选；convertObstaclesToLanes与laneAssignment配置普通障碍跑道。 |
| [JourneyChunkBounds.cs](../Script/Runtime/Generation/JourneyChunkBounds.cs) | 测量预制体相对根节点的实际左右边缘；优先主要背景，再取 Ground 碰撞、图片与备用值。 | 由布局与Inspector调用，无需挂载；支持镜像和缩放，忽略障碍、隐藏图片与小装饰；按 Sprite 矩形测量，不裁透明像素，不调整上下高度或块内间距。 |
| [JourneyChunkLayout.cs](../Script/Runtime/Generation/JourneyChunkLayout.cs) | 运行与编辑器共用的确定性目录布局，按各段实际宽度累计边界、根坐标、出生、终点和总距离；支持不同宽度、重复及洗牌。 | 生成器初始化时构建，修改预制体或目录后需重新运行；IndexAt按实际边界查所在片段，末尾保护段不计入总长；无需挂载。 |
| [JourneyGenerationSettings.cs](../Script/Runtime/Generation/JourneyGenerationSettings.cs) | 程序地形的密度、障碍权重、阶段掩码、出现进度、恢复距离与图片。 | Assets/Resources/JourneyGenerationSettings.asset；tuning.rules 仅普通障碍。主要用于关闭usePrefabChunks后的备用模式，不能代替场景中的预制体目录。 |
| [JourneyHazard.cs](../Script/Runtime/Generation/JourneyHazard.cs) | 普通等待门的预告、危险窗口与安全间隙，持续触发危险判定；按laneIndex筛选跑道。 | 程序Gate自动添加；laneIndex=-1两道、0近道、1远道。普通目录中独立Obstacle由JourneyLaneHazard转换；Ground/Hole地形继续两道共用。 |
| [JourneyLaneHazard.cs](../Script/Runtime/Generation/JourneyLaneHazard.cs) | 普通预制体与程序障碍的双跑道判定：killOnTouch 开启使用致命 Trigger，关闭使用同道实体支撑与阻挡；异道忽略实体碰撞。保留原始图片与摆放位置，不再生成跑道偏移代理；含子碰撞 relay 和跑道分配规则。 | 具体障碍可手动添加“浮生六阶/障碍跑道”，laneSelection 选择近道、远道、两道或自动分配；手动选择优先于生成器，片段复用不覆盖。两道模式只改变两道判定，图片不复制、不偏移。显式选择可转换本体旧 Ground/Hole 碰撞，Ground/Hole 子物体仍排除；两道共用基础地面不要挂此组件。生成器也可自动给非 Ground 的 Obstacle 添加组件，自动分配跟随 ChunkSpawner.laneAssignment。killOnTouch 默认开启，Inspector 显示“碰到即死亡”，手动开关不受生成器覆盖。Level2/Chunk01 五个凸起物为近道、死亡关闭，Dead 两道、死亡开启，Square 保留实体地面。程序 Step/Ceiling 沿用自动分配。 |
| [JourneyLaneHazardEditor.cs](../Editor/JourneyLaneHazardEditor.cs) | 单个或多选物件的中文“所属跑道”下拉框、“碰到即死亡”开关与配置说明。 | Editor 专用；停止 Play 后在具体障碍上修改并保存预制体，运行时显示当前生效跑道。 |
| [JourneyObstacleLaneValidation.cs](../Editor/JourneyObstacleLaneValidation.cs) | 在隔离工程验证真实 Chunk01 的跑道配置、致命触发、关闭死亡开关后的站立与跳跃、异道无阻挡和复用保留。 | outputs/character-clarity/run-qa.ps1 -ObstacleLanes；报告在 outputs/obstacle-lanes。 |
| [JourneyObstacleSpawner.cs](../Script/Runtime/Generation/JourneyObstacleSpawner.cs) | 普通程序障碍专用对象池，按种类租出/归还，统计已建与已用数量；Boss不入此池。 | LifeCourseGenerator 自动添加；Rent/ReleaseSegment 管理生命周期，普通玩家无需手挂。 |
| [JourneyObstacleView.cs](../Script/Runtime/Generation/JourneyObstacleView.cs) | 为池中普通障碍设置碰撞、图片、尺寸、位置和Gate预告；复用时恢复状态。 | JourneyObstacleSpawner 自动创建。Step/Ceiling由JourneyLaneHazard按单道Trigger判定；Gate由JourneyHazard按跑道预警与判定；Gap保持双道共用沟坑。 |
| [JourneyPrefabPlan.cs](../Script/Runtime/Generation/JourneyPrefabPlan.cs) | 纯选片规则：SegmentCount计算一次完整目录的总段数；Resolve按appearanceCount访问每组各项，支持确定性洗牌和旧模式循环。正式时期只走一次目录。 | 不挂载。输入片段索引、组大小、次数和本轮种子；不依赖全局Random或对象池加载先后。修复旧版永久重复最后一组的问题。 |
| [JourneyRoutePlan.cs](../Script/Runtime/Generation/JourneyRoutePlan.cs) | 程序地形备用模式的确定性路段规划；决定低台阶、沟、等待门和低顶，限制在阶段可用能力内。 | 不挂载。配置来自JourneyGenerationSettings与阶段Profile；保留开头/结尾、回忆、恢复路段和Boss区域的平地。它不决定玩家人生走向。 |
| [LifeCourseGenerator.cs](../Script/Runtime/Generation/LifeCourseGenerator.cs) | 流式搭建与回收片段、对象池、按实际边缘布局计算距离/进度/终点、回忆点；保留预制体原始地形与美术，支持测试传送。 | ChunkSpawner 自动添加。默认使用预制体并按左右边缘自动衔接；关闭connectByEdges恢复固定间距，关闭usePrefabChunks用程序地形。出生以实际左端内侧为0米，不生成前置复制块；不补预制体缺失的地面碰撞。SeekProgress 只在Editor/开发构建开放、待选事件中拒绝；先重建目的地再落地并重置Boss。 |

### 回忆及旧片段收集物

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [Coin.cs](../Script/Runtime/Collectibles/Coin.cs) | 旧片段装饰性收集物；接触Player后隐藏，池复用时重新启用，没有货币/装备成长。 | 保留原预制体上的Trigger配置；若不需要可删片段中的Coin对象；新闪卡走向不使用金币。 |
| [JourneyMemory.cs](../Script/Runtime/Collectibles/JourneyMemory.cs) | 收集当前阶段的回忆光点，按slot记录本次人生并显示阶段回忆文字。 | 生成器自动挂在回忆Trigger；slot 0..2对应阶段memories数组。回忆不构成人生续档。 |
| [SpeedUp.cs](../Script/Runtime/Collectibles/SpeedUp.cs) | 旧演示临时加速道具；正式人生阶段Start时自动禁用，防止越过年龄能力边界。 | 仅兼容旧资源，不给新关卡添加。旧参数speedBoost/Duration/prop不影响正式人生能力。 |

### 镜头与表现

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [CameraFollow.cs](../Script/Runtime/Presentation/CameraFollow.cs) | LateUpdate 平滑跟随玩家X，固定Y/Z；视野比例变化时立即重新对齐，每帧强制左边界，暂停也生效；支持传送后立即对齐。 | 挂主相机，target由生成器对准玩家；smoothing调正常跟随速度，offset.x调前方视野，minPosition.x调最左位置；SetCourseStart设置实际背景左端，按窗口比例重算边界，防止左侧露蓝及窄窗口角色出画。 |
| [InfiniteBackground.cs](../Script/Runtime/Presentation/InfiniteBackground.cs) | 重复生成并滚动背景，补齐横向视野并回收离屏背景。 | 程序地形备用模式自动创建，backgroundPrefab来自阶段配置；普通预制体模式已有景观，不额外生成第二套地平线。 |
| [JourneyBackgroundAlignment.cs](../Script/Runtime/Presentation/JourneyBackgroundAlignment.cs) | 记录现有景观边界并将正交相机裁入原画范围，保留原场景图片布局。 | 生成器在识别出的既有背景SpriteRenderer上自动添加；相机orthographicSize只能缩小到图片范围内。 |
| [JourneyLaneRails.cs](../Script/Runtime/Presentation/JourneyLaneRails.cs) | 两条向右的水平射线，分别指定近道、远道的脚底基线，Scene 中显示彩色射线和方向。 | 六阶段场景的“跑道射线”根物体；nearRay / farRay 引用下面两个子物体。拖动子物体 Y 独立调整角色与Boss预告高度，普通障碍图片位置不变。showInGame 控制运行参考线；rayLength 仅控制 Scene 显示长度。 |
| [JourneyLaneGuide.cs](../Script/Runtime/Presentation/JourneyLaneGuide.cs) | 在镜头范围内画两条轻量地面参考线，并突出当前跑道，帮助看清前后道视觉位置。 | 关卡生成器初始化后自动挂在LifeCourseGenerator对象；高度读取PlayerController.GetLaneHeight，跟随场景射线，不添加第二套物理地面。 |
| [JourneyLaneRailsEditor.cs](../Editor/JourneyLaneRailsEditor.cs) | 射线使用说明、近远道选择按钮、Scene 垂直拖动手柄和快捷菜单。 | Editor 专用；菜单“浮生六阶/选择跑道射线”选中当前场景的根物体。停止 Play 后调整并保存场景可永久保留。 |
| [JourneyPresentation.cs](../Script/Runtime/Presentation/JourneyPresentation.cs) | 死亡时逐渐降低饱和度和音量，管理运行时URP后处理并在销毁时恢复原相机设置。 | 会话自动加到主相机，需URP相机支持；deathFadeSeconds在总配置调整。主音量读取runner.journey.volume设置。 |

### 声音

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [CollisionSound.cs](../Script/Runtime/Audio/CollisionSound.cs) | 障碍碰到Player时播放指定索引的音效。 | 按需挂带实体Collider2D的物体，soundIndex对应SoundManager.sounds；不是Boss预告系统。 |
| [SoundManager.cs](../Script/Runtime/Audio/SoundManager.cs) | 常驻音效播放器；支持按名称或列表索引播放AudioClip及调整音量。 | 原SoundManager预制体，需AudioSource；sounds列表配置唯一name与clip，volume调音量。保留一份单例。 |

### 仅内存的人生数据

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyRunState.cs](../Script/Runtime/Core/JourneyRunState.cs) | 当前人生阶段、回忆、抉择、心魔结果和计时的临时状态。 | 不挂载，无序列化存档、Load/Write/Persist 或检查点字段；NewJourney/RestartCurrentStage/DebugEnterStage 都创建全新状态，回菜单后丢弃。 |

## 旧资源兼容脚本

以下文件保留原 GUID，避免原场景与预制体出现 Missing Script。除 JourneyLegacyIsolation 仍主动隔离旧流程外，它们不应作为新玩法组件继续添加。旧 UI 由主线隐藏；旧 Boss、能量、伤害和结尾入口在正式流程隔离。

| 脚本 | 原用途 | 当前处理与旧配置 |
| --- | --- | --- |
| [FloatInScreenArea2D.cs](../Script/Legacy/Collectibles/FloatInScreenArea2D.cs) | 旧漂浮拾取物：跟随玩家FloatPoint，碰到NPC替换图片。 | Legacy兼容，不给新玩法添加；旧字段floatSpeedX/Y、floatRange、followSpeed、newSprite仅旧预制体使用。 |
| [Boss.cs](../Script/Legacy/Combat/Boss.cs) | 旧Boss跟随玩家并定时生成障碍的原型。 | Legacy兼容；正式关卡和克隆片段被JourneyLegacyIsolation停用。不要再挂到新Boss或Chunks。 |
| [Bossapper.cs](../Script/Legacy/Combat/Bossapper.cs) | 旧触发器进入时激活子Boss并关闭自身。 | Legacy兼容；正式流程停用，不要放到新Boss入场路径。 |
| [BossHealth.cs](../Script/Legacy/Combat/BossHealth.cs) | 旧Boss血量、受击闪烁与掉落物逻辑。 | Legacy兼容，正式流程停用。新Boss没有血量/掉落/击杀，不配置health或spawnPrefab。 |
| [EnergyCollector.cs](../Script/Legacy/Combat/EnergyCollector.cs) | 旧能量收集满后生成攻击物。 | Legacy兼容，正式流程停用；maxEnergy/prefabToSpawn/spawnPosition只服务旧演示，不添加新关卡。 |
| [ForwardMovement.cs](../Script/Legacy/Combat/ForwardMovement.cs) | 旧障碍按固定方向移动，到时销毁。 | Legacy兼容；如原资源仍引用会保留，moveSpeed/moveDirection/destroyTime为旧配置，新Boss水弹改用JourneyProjectile。 |
| [ObjectDamage.cs](../Script/Legacy/Combat/ObjectDamage.cs) | 旧玩家攻击体命中Enemy后扣BossHealth并隐藏。 | Legacy兼容，正式流程停用；不用于新Boss机制。 |
| [AnswerSO.cs](../Script/Legacy/Data/AnswerSO.cs) | 旧四选一答题题干、KeySO答案与正确标记。 | Legacy数据，旧Answer1/2资源引用保留；新三抉择使用LifeEventSettings，不再新增AnswerSO。 |
| [GameManager.cs](../Script/Legacy/Flow/GameManager.cs) | 旧关卡计时与通关面板。 | Legacy兼容，正式会话隔离该组件；timeText/gameVictoryPanel不驱动当前阶段结束。 |
| [GameOver.cs](../Script/Legacy/Flow/GameOver.cs) | 旧通关触发器；正式阶段转交会话CompleteStage，非正式演示转交旧GameManager。 | Legacy桥接，不给新片段添加终点触发器；当前主线按进度与Boss通过条件收束。 |
| [JourneyLegacyIsolation.cs](../Script/Legacy/Flow/JourneyLegacyIsolation.cs) | 主动隔离旧Boss、血量/能量/伤害、旧计时和旧结尾/相机触发器，避免两套逻辑同时运行。 | 虽然位于Legacy目录，但当前主线仍主动调用Apply/ApplyRoot；静态工具不用挂载，不要移除。 |
| [LoadingScene.cs](../Script/Legacy/Flow/LoadingScene.cs) | 旧场景加载页进度条和最短显示时长，附LoadingSceneData目标场景索引。 | Legacy兼容；loadingSlider/loadingText/minDisplayTime仅原Loading场景使用，正式会话直接异步加载时期场景。 |
| [StartGame.cs](../Script/Legacy/Flow/StartGame.cs) | 旧开始/退出按钮桥接。正式项目检测到会话后走新人生入口；旧演示仍能走场景索引。 | Legacy兼容，不配置新的开始菜单；原startButton/exitButton与场景索引保留给旧资源。 |
| [TheEnd.cs](../Script/Legacy/Flow/TheEnd.cs) | 旧终点触发器，进入后尝试结束/跳转后续关卡。 | Legacy兼容，正式流程停用；不要给新Chunks添加。 |
| [BarrierStart.cs](../Script/Legacy/Level/BarrierStart.cs) | 旧落物触发器：开始时清刚体速度，玩家进入后开启rbs重力。 | Legacy兼容，仅原预制体配置rbs；不要与新Boss预告攻击重叠。 |
| [Customsclearance.cs](../Script/Legacy/Level/Customsclearance.cs) | 旧过关时取消相机跟随。 | Legacy兼容，正式流程停用；新流程相机始终由CameraFollow和会话掌控。 |
| [DetachChild.cs](../Script/Legacy/Level/DetachChild.cs) | 旧触发器将指定子物体脱离父节点后销毁自身。 | Legacy兼容，正式流程停用；objectToDetach仅原资源使用，避免破坏新片段对象池。 |
| [Hole.cs](../Script/Legacy/Level/Hole.cs) | 只保留旧revivePoint序列化引用，实际跌落判定交给玩家。 | Legacy兼容，无复活/检查点功能；新设计死亡后重活一世。 |
| [LegacyChunkStreamer.cs](../Script/Legacy/Level/LegacyChunkStreamer.cs) | 非正式演示场景的旧随机分块加载器，过滤嵌入Boss预制体。 | 仅ChunkSpawner在不属于六个人生场景时才创建；正式主线用LifeCourseGenerator。不要再手挂第二个生成器。 |
| [MoveBarrier.cs](../Script/Legacy/Level/MoveBarrier.cs) | 旧障碍向左移动并在destroyTime后销毁。 | Legacy兼容；仅原资源保留moveSpeed/destroyTime，不用于新Boss。 |
| [Movebleobstacles.cs](../Script/Legacy/Level/Movebleobstacles.cs) | 旧玩家触发后向左运动一段时间的障碍。 | Legacy兼容；原moveSpeed/moveDuration保留，新增关卡优先统一普通障碍或Boss攻击。 |
| [ResetObstaclePosition.cs](../Script/Legacy/Level/ResetObstaclePosition.cs) | 旧对象启用/关闭时恢复指定位置与旋转，支持池中障碍复位。 | Legacy兼容；useInitialPosition选择记录初始位姿，否则用targetPosition/targetRotation。只保留原资源挂载。 |
| [Answer.cs](../Script/Legacy/UI/Answer.cs) | 旧随机题目、四个答案按钮和答对/答错面板。 | Legacy兼容，原AnswerSO/文本/面板引用保留；新人生三次抉择不使用此组件。 |
| [GameOverUI.cs](../Script/Legacy/UI/GameOverUI.cs) | 旧失败菜单和重启/退出按钮桥接。正式人生重启转交重活一世。 | Legacy兼容，旧Canvas隐藏；新死亡界面由JourneyUI生成，不再提供原地续档。 |
| [HealthBar.cs](../Script/Legacy/UI/HealthBar.cs) | 旧Boss血条和延迟条UI。 | Legacy兼容，正式关卡关闭，不给新Boss添加；BossHealthCurrent/Max不决定挑战完成。 |
| [PuaseUI.cs](../Script/Legacy/UI/PuaseUI.cs) | 旧暂停与倒计时界面桥接；保留原拼写类名以维持序列化绑定。 | Legacy兼容，正式关卡停用；新暂停由会话+JourneyUI控制，不给新Canvas添加。 |

## 编辑器脚本

Transform 方向微移使用方法见 [Transform微移工具使用指引](Transform微移工具使用指引.md)。

少年默认角色已接入按物理状态切换的跳跃动画。配置和测试见 [少年跳跃帧素材使用指引](少年跳跃帧素材使用指引.md)。

| 脚本 | 具体作用 | 打开方式与配置 |
| --- | --- | --- |
| [BatchRenameTool.cs](../Editor/BatchRenameTool.cs) | 按前缀与序号批量重命名Project中选中的资源，保留Unity资源GUID。 | 菜单 工具/批量重命名工具；设置资源前缀、起始数字后执行。编辑器窗口，不挂载。 |
| [TransformNudgeEditor.cs](../Editor/TransformNudgeEditor.cs) | 保留原生 Transform / Rect Transform Inspector，默认显示上下左右微移按钮；可输入任意正数步长，默认 0.5，按方向对齐到下一个刻度；支持多选、撤销和 Prefab 覆盖。 | 选中物体自动显示，无需挂载。“移动步长”输入距离，“方向微移”开关控制显示；普通物体使用本地 Position，UI 使用 Anchored Position。 |
| [BoyJumpValidation.cs](../Editor/BoyJumpValidation.cs) | 验证默认少年跳跃的 8 帧资源、状态机、统一比例和脚底轴心；隔离运行测试覆盖暂停、二段跳、落地打断、换道、待机/跑步恢复与重开。 | 菜单 浮生六阶/角色/验证少年跳跃资源；运行测试使用隔离副本的 RunPlaytest，带 -boyJumpOutput 参数。无需挂载。 |
| [BoyActionsValidation.cs](../Editor/BoyActionsValidation.cs) | 少年换道/滑铲的资源及实际运行验证：36 帧、换道中点判定、暂停、输入排队、滑铲碰撞体、低顶起身保护、跳跃打断和重开。 | 菜单“浮生六阶/角色/验证少年换道与滑铲资源”检查资源；隔离工程用 BoyActionsValidation.Run 做运行测试。 |
| [JourneyStageAnimationValidation.cs](../Editor/JourneyStageAnimationValidation.cs) | 验证五个新阶段的专属预制体与场景绑定、239 张图片、37 个动画片段、尺寸轴心、爬行/跑步/行走、换道、已有跳跃/滑铲、暂停、走向隔离与重开。 | 菜单“浮生六阶/角色/验证五阶段专属动画”检查资源；隔离运行使用 outputs/character-clarity/run-qa.ps1 -StageAnimations。无需挂载。 |
| [BatchTextureSetting.cs](../Editor/BatchTextureSetting.cs) | 批量设置选中贴图的Mipmap和压缩导入参数并重新导入。 | 菜单 工具/批量贴图参数设置；先选贴图，再选Mipmap/压缩。2D UI图通常关闭Mipmap；该工具不切换Sprite模式。 |
| [JourneyChunkSpawnerEditor.cs](../Editor/JourneyChunkSpawnerEditor.cs) | ChunkSpawner专用Inspector：自动拼接开关、实际边缘/宽度/测量依据、目录检查、12段顺序预览、实时组与池统计、下一段/起点测试。 | 选中场景ChunkSpawner自动显示；自动模式禁用固定长度与固定左端编辑；播放中先完成抉择再跳段。参数保存应在非播放模式完成。 |
| [JourneyChunkEdgesValidation.cs](../Editor/JourneyChunkEdgesValidation.cs) | 自动拼接专项检查，覆盖六时期实际边缘、变宽片段、镜像、偏移根节点、隐藏/障碍排除、重复/洗牌、前后传送、对象池、出生与终点，并保存接缝对比图。 | 执行outputs/character-clarity/run-qa.ps1 -ChunkEdges，在独立Unity副本运行；输出outputs/chunk-edges，成功标记CHUNK EDGES VALIDATION PASSED；不挂载。 |
| [JourneyMobileLayoutValidation.cs](../Editor/JourneyMobileLayoutValidation.cs) | 手机适配专项检查：六时期多比例相机、暂停时左边界、固定垂直视野、模拟左右刘海/手势区与 UI 内容布局；输出渲染图。 | 执行outputs/character-clarity/run-qa.ps1 -MobileLayout，在隔离Unity副本运行；输出outputs/mobile-layout，成功标记MOBILE LAYOUT VALIDATION PASSED；模拟安全区不代替真机验证，不挂载。 |
| [JourneyCharacterClarityValidation.cs](../Editor/JourneyCharacterClarityValidation.cs) | 角色图片清晰度专项检查，比较大图与小图的导入、显示高度、脚底位置、换道及渲染结果。 | outputs/character-clarity/run-qa.ps1，或加-Compact验证256像素版；在隔离Unity副本运行，结果保存于outputs/character-clarity；不挂载。 |
| [JourneyLaneRailsValidation.cs](../Editor/JourneyLaneRailsValidation.cs) | 验证射线独立改变角色、Boss攻击与水弹的高度；普通障碍保持原位，同时保持物理落脚与碰撞配置。 | outputs/character-clarity/run-qa.ps1 -LaneRays；报告及截图在outputs/lane-rays，使用隔离Unity副本；不挂载。 |
| [JourneyPrefabValidation.cs](../Editor/JourneyPrefabValidation.cs) | 原预制体烟测名称的兼容入口，现在转发统一新人生烟测。 | 不挂载；旧 -executeMethod JourneyPrefabValidation.RunSmoke 调用仍有效，推荐使用统一Run-JourneySmoke脚本。 |
| [JourneyRouteTools.cs](../Editor/JourneyRouteTools.cs) | 走向资源Inspector与校验入口，播放中打开图鉴；安全清空隔离测试收藏。 | 菜单 Life Journey/走向与闪卡。清空测试图鉴只在测试人生可用；新增正式角色和卡面后关闭usesPreviewArt，lockedSilhouette配置统一未解锁轮廓。 |
| [JourneySystemsMigration.cs](../Editor/JourneySystemsMigration.cs) | 从六场景现有预制体同步阶段美术引用，保留片段目录；校验脚本GUID与关卡绑定。 | 菜单 Life Journey/Sync Stage Art References (Preserve Chunks) 与 Audit Script And Scene Bindings；仅退出运行并保存场景后执行。会写配置/场景，不是常规启动必需。 |
| [JourneyValidation.cs](../Editor/JourneyValidation.cs) | 当前版本内容校验与隔离Unity完整流程烟测：主线、抉择/角色/图鉴、Boss、重生和片段回收。 | 菜单 Life Journey/Validate Campaign；自动烟测由 Tools/Run-JourneySmoke.ps1 在隔离副本调用RunSmoke，正式收藏不会被覆盖。 |
| [JourneyViewDiagnostics.cs](../Editor/JourneyViewDiagnostics.cs) | 记录当前画面的相机/物体边界等诊断数据并截图。 | 菜单 Life Journey/诊断/记录当前游戏画面；输出到Logs中诊断文件与截图，不改关卡。 |
| [JourneyWorkbench.cs](../Editor/JourneyWorkbench.cs) | 集中配置与测试窗口，可选择时期从起点启动，内嵌五种配置资源Inspector并保存。 | 菜单 浮生六阶/配置与测试台；修改资源须退出播放，点击保存配置资源。可打开主测试手册。 |
| [LifeEventTools.cs](../Editor/LifeEventTools.cs) | 事件库中文分组和时期筛选、中文抉择次序/用途/百分比、选项与增益配置；触发器中文下拉框和Scene标注、预览/验证工具、创建实体点。 | 菜单 Life Journey/人生事件 及 GameObject/Life Journey/人生事件点；“出现进度（%）”直接填35表示35%，点击保存抉择配置。高级折叠保留原始数组编辑。默认自动进度模式无需场景点；手动模式只在童年到中年使用C/T/Y/M01..03。 |
| [LifeEventValidation.cs](../Editor/LifeEventValidation.cs) | 校验12抉择、36选项、走向ID引用及角色图片配置；旧RunSmoke入口转发统一主线烟测。 | 菜单 Life Journey/人生事件/验证抉择走向与闪卡；不挂载。完整流程使用JourneyValidation/Run-JourneySmoke.ps1。 |

## 已移除的装备系统

Runtime/Items 下 Inventory、InventoryManager、Loot、ItemSO、LootSO、BuffSo 六个脚本及对应装备数据、物品槽预制体已移除，不再配置背包、装备、掉落或攻击成长。旧引用已清理；Tools/Audit-ProjectScripts.ps1 仅对这六个明确删除的脚本 GUID 放行，其他原脚本丢失仍报错，并检查是否有残留序列化引用。

## 索引维护与验收

当前索引逐项覆盖 103 个自有 C# 文件（Assets/Script 与 Assets/Editor）。Unity 包、TextMesh Pro 示例和其他第三方资源不计入此表。

新增、重命名或删除脚本时同步更新该表，再运行 Tools/Audit-ProjectScripts.ps1。审计只检查元数据、GUID、装备残留引用和索引覆盖率，不会用文件列表覆盖这份人工说明。测试命令与交接记录格式见主测试手册。

## 通用 Boss 与动画工具补充

| 脚本 | 作用 | 配置 |
| --- | --- | --- |
| [BossActor.cs](../Script/Runtime/Combat/BossActor.cs) | 通用 Boss 形态、受伤与变身状态，驱动展示和回调。 | 通用 Boss 预制体，指定 BossDefinition 和 BossPresentation；不涉及存档。 |
| [BossDefinition.cs](../Script/Runtime/Combat/BossDefinition.cs) | 每形态血量、尺寸、动作与预告/攻击/恢复时长的配置资源。 | Create → Life Journey → Boss Definition；forms 顺序决定变身顺序。 |
| [BossHealthState.cs](../Script/Runtime/Combat/BossHealthState.cs) | 纯内存血量和形态规则，伤害不溢出至下一形态。 | BossActor 自动创建，不挂载，不持久化。 |
| [BossPresentation.cs](../Script/Runtime/Presentation/BossPresentation.cs) | 只控制 Boss 视觉与动画，不移动玩法根节点。 | appearance/visual/animator 引用由预制体配置，动作来自各形态。 |
| [GhostPounceAnimation.cs](../Script/Runtime/Presentation/GhostPounceAnimation.cs) | 黑影怪扑袭动作播放。 | 对应怪物视觉组件指定 Animator，PlayAttack 触发。 |
| [BossPrefabTools.cs](../Editor/BossPrefabTools.cs) | 生成/选择通用 Boss 预制体和示例，验证形态切换，提供 BossActor Inspector。 | 菜单 浮生六阶 → Boss；仅编辑器工具。 |
| [BossRuntimeValidation.cs](../Editor/BossRuntimeValidation.cs) | 验证通用 Boss 运行时形态和动作。 | 批处理 Run 入口，仅编辑器使用。 |
| [GhostPounceWorkshop.cs](../Editor/GhostPounceWorkshop.cs) | 黑影怪扑袭动画制作与配置窗口。 | 菜单 浮生六阶 → 黑影怪扑袭动画。 |

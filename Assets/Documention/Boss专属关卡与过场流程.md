> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 专属关卡与过场流程

## 实际关卡流程

童年、少年、青年、中年按普通目录跑完后，进入对应 `BossChunk.prefab`，显示「心魔来袭！」预警 2 秒。童年在第一块 BossChunk 的四分之一处直接在屏幕内显示心魔；少年、青年、中年保留预警后从右侧屏幕外滑入。Boss 一直在屏幕右侧活动，背景仍随跑步向后移动；进入另一块循环片段不会再次预警或重置 Boss 血量。

战斗期间只循环本时期的 BossChunk。暂停会冻结预警、入场、攻击、血量操作与跑步；恢复后继续。Boss 未败时进度最多显示 99%，不能靠跑过距离直接通关。片段继续使用对象池，跑得再久也不会无限累积活跃对象。

键盘 **X** 攻击，每次按键造成当前角色 `damage` 点伤害（至少 1）；默认冷却为 `LifeJourneySettings → Attack Cooldown` 的 0.65 秒。入场、暂停、变身和死亡阶段不接受攻击。现有 `TryAttack()` 和 `SetTouchAttack()` 接口也可供按钮调用；本次没有重新加入用户删除的 HUD 操作按钮。

每个形态血量归零进入下一形态，只有最后一形态归零才算胜利。胜利会清除危险物、停止镜头跟随，因此画面中的跑道停止移动；角色解除按住停下等输入，自动向右跑，完整离开当前屏幕后才打开实际 `StageTransition.prefab`。角色退场期间不再因碰撞／坑洞死亡。过场默认显示 4 秒，再自动加载下一时期；原下一关按钮也可提前继续。

幼年与老年不配置 Boss，走完正常关卡后同样停住镜头并跑出屏幕。老年完成后进入 Ending 状态，播放现有 `StageIntroduction.prefab` 的出场动画，标题为 **你成功走过这一生**，描述为：

> 从懵懂出发，走过童年的恐惧、少年的迷茫、青年的岔路与中年的风雨。
> 你曾跑得很快，也曾走得很慢，却始终没有停下。
> 如今抵达岁月的尽头，那些勇敢与温柔，都已成为这一生的光。

此时不再切到下一关；按 Esc 返回主菜单。标题和描述在 `Assets/Resources/LifeJourneySettings.asset` 的 Ending Title／Ending Text 编辑，不改写普通时期介绍文案。

## 童年心魔大小、朝向、位置与出现时机（2026-12-07）

原图朝右，而玩家在心魔左边，因此看起来背对玩家；现在镜像整个 Appearance（包括扑袭动作），使心魔朝左。童年高度从 2.2 改成 4.4，即原来的两倍（初版三倍过大，已按反馈缩小）；其他时期维持原尺寸与朝向。

| 想调什么 | Unity 中的位置 | 当前值与调法 |
| --- | --- | --- |
| 大小 | `Assets/Resources/Boss/Campaign/ChildhoodBoss.asset` → Forms → Element 0 → Visual Height | `4.4`，数值越大显示越大，保持比例 |
| 朝向 | 同一形态 → Flip X | 勾选，向左面对玩家；整个动画挂点同时镜像 |
| 启用靠右定位 | `Assets/Resources/JourneyDemonSettings.asset` → Demons → Element 0 → Anchor To Right Edge | 勾选。开启后不使用 Viewport Min X／Max X／Horizontal Sway 横向摆动 |
| 距离屏幕右边 | 同一心魔条目 → Right Edge Inset | `0.05`，表示角色可见右边缘距屏幕右侧为屏幕宽度的 **5%**。减小更靠右，增大更靠左；不是 5 个像素或 5 个世界单位 |
| 上下位置 | 同一心魔条目 → Vertical Offset | `0.5`，当前上移半个世界单位；正数上移，负数下移；单位为世界单位，基准是近道高度加半个角色高度，仍有轻微悬浮 |
| 在哪出现 | 打开 `Assets/Scenes/Start 2.unity` → Hierarchy 选 `Chunk Spawner` → Boss Reveal Progress | `0.25`，第一块 BossChunk 的四分之一处；`0` 是入口，`0.1` 是十分之一处，越小越早 |
| 直接看到／从屏外滑入 | 同一个 Chunk Spawner → Boss Reveal Inside Screen | 勾选，到出现位置直接在屏内显示 |
| 入口预警时长 | 同一个 Chunk Spawner → Boss Warning Seconds | `2` 秒。预警结束且到达出现位置后才显示；若以后把出现点调得很早，预警还未结束会继续等待 |
| 入场保护／动作时间 | JourneyDemonSettings 中童年条目 → Arrival Seconds | `0.5` 秒；童年直接在屏内可见，不必再等待原来的 2.6 秒滑入，但短暂入场阶段仍不能受伤 |

显示高度以 BossDefinition 的 **Forms → Visual Height** 为准，覆盖 JourneyDemonSettings 的同名回退高度；此次童年两处均为 4.4。不要只改通用预制体根节点 Transform，运行时大小与位置由上述配置驱动。建议停止播放后修改、再运行检查；运行中临时改 ScriptableObject 时，注意是否需要保留这些改动。

靠右定位按当前 Sprite 紧致网格的世界边缘测量，排除透明画布留白，支持动画局部位移、缩放与镜像；尺寸规范化使用初始帧主体高度，避免每帧重新归一造成大小跳动。原始动画／PNG 不裁切、不重建。

**为什么以前进入 BossChunk 还要跑很久：** Start 2 将同一个 BossChunk 同时放进普通 Difficulty Levels 和专用 Boss Chunk。先跑完普通列表里的整块，才到真正的 Boss 区域、开始预警与滑入。现已移除童年普通列表中这份重复项，保留原来的 Chunk01；运行时目录、按边缘布局和 Inspector 预览也会排除与专用 Boss Chunk 相同的普通引用，防止误配再次延迟。不用把 BossChunk 放两遍。

有专属 Boss Chunk 时，旧的 JourneyDemonSettings → Start Progress（如 0.72）不控制入场位置；应使用本节的 Boss Reveal Progress。进入之后会持续循环专属 BossChunk，四分之一阈值只按**第一块**计算。

## Inspector 配置入口

- 打开 `Start 2～Start 5`，选择 `Chunk Spawner`，在 **Boss Chunk** 配置专属预制体，在 **Boss Warning Seconds** 改预警时长。BossChunk 从普通 Difficulty Levels 列表移出，避免随机提前出现。
- 四个实际资产分别为 `Assets/Prefabs/StageMaps/Childhood、Adolescence、YoungAdult、MiddleAge/BossChunk.prefab`。童年使用用户已有预制体，仅补入缺失地面；另外三个为新建的独立预制体，使用各自时期背景。布局、背景、地面都可直接编辑。
- Boss 预制体统一使用 `Assets/Resources/Boss/UniversalBoss.prefab`；四份形态配置在 `Assets/Resources/Boss/Campaign/`，由 `JourneyDemonSettings.asset` 的各时期 Boss 字段引用。
- 每个形态可编辑血量、Sprite、显示高度、变身时间、预告／攻击／恢复时间和动画。默认血量为童年 12，少年 10／14，青年 12／16，中年 8／10／12。
- 未开启 Anchor To Right Edge 时，`JourneyDemonSettings` 的 Viewport Min X／Viewport Max X 默认 0.73／0.88，控制 Boss 根节点在屏幕右侧的活动范围；Horizontal Sway 控制横向摆动速度。童年现已改用上表的可见右边缘定位。
- 预警资产为 `Assets/Prefabs/UI/BossWarningPanel.prefab`，`WarningArtwork` 使用已确认的透明「心魔来袭！」图片，尺寸、位置可在 RectTransform 编辑，由 `JourneyUIPrefabs.asset → Boss Warning` 引用。运行时只控制显示，不生成或重排图片。
- `StageTransition.prefab` 新增现有 `JourneyStageIntroductionView` 播放控制器，Display Seconds 默认 4，可在 Inspector 调整；不覆盖原布局。老年结局沿用 StageIntroduction 自己的出场设置。
- F8 测试面板的「进入 Boss 区域」已改为按专属片段入口跳转，不再使用旧的固定 72% 进度。

## 已接入资源与缺项

| 时期／Boss | 外观与形态 | 已绑定动画 |
| --- | --- | --- |
| 童年：黑影怪 | `Assets/Sprite/Boss动画/童年期/黑影怪/`，待机／扑袭 | 原 idle 与 GhostPounce；正式战斗使用 `Assets/Animations/Boss/Campaign/GhostPounceCombat.anim`，原动画内容不改。 |
| 少年：试卷长龙 | `Boss动画/少年期/试卷龙/`，小龙 → 大龙 | 各形态的待机／哈气攻击；大龙另有仰天长笑预告。 |
| 青年：路牌巨人 | `Boss动画/青年期/路牌巨人/`，普通形态 → 暴走形态 | 各形态待机；攻击使用共用攻击／列车。 |
| 中年：时间旋风 | `Boss动画/中年期/时间旋风/`，小旋风 → 中旋风 → 大旋风 | 三个形态均有待机旋转循环。 |

中旋风本体使用用户选定并补边的 15 帧旋转动画。大旋风召唤的中旋风也使用这套帧图。血条头像使用原静态图 `Assets/Art/Boss/MediumWhirlwind.png`。

动画与游戏判定分开：已找到的技能动画绑定在 Boss 本体。童年黑影怪每轮喷水独立随机选择近道或远道先发射，间隔 1 秒向另一道发射，每道只发一颗；突袭仍锁定单道、另一道开放。水弹只给黑影怪，其他时期的危险外观采用当前形态 Sprite，不继续显示同一只黑影。两道发射间隔在 `JourneyDemonSettings → 童年 → Projectile Interval Seconds` 编辑，暂停不计时。

2026-12-09调整：两道预警按本轮随机选择的顺序出现，第二道晚 1 秒开始；同一轮预警和发射共用 `projectileOrder`，不会各自重新随机。每道的预警提前量相同，发射后清除本道预警。暂停冻结预警和发射的时钟，取消攻击清除所有预警及子弹。`JourneyDemonPatterns` 中童年水弹速度从 6.5 微调为 7 世界单位／秒，约提高 7.7%；其他技能速度保持既有配置。初次固定顺序验证与截图位于 `outputs/choices-warning-2026-12-09/`，随机顺序验证位于 `outputs/random-volley-2026-12-09/`。

本次隔离 Unity 实测：预警起始间隔 0.991 秒、发射间隔 1.001 秒，近／远道预警提前量分别为 2.308／2.318 秒；已验证预警期间暂停不推进、实际子弹速度为 7、发射清除本道预警、取消清除全部子弹及预警。以上均为游戏时钟秒数，允许一帧采样误差。

随机顺序追加验证通过：固定相同攻击序号和玩家跑道，在不同随机种子下均可产生两种先手。实际 Boss 近道先手时，预警／发射间隔为 0.984／1.001 秒；远道先手时为 0.998／1.002 秒。两种顺序均验证暂停冻结、两道各一颗、预警与发射顺序一致、取消清理，报告为 `outputs/random-volley-2026-12-09/validation.txt`。

技能按钮已接入实际 Boss 扣血，成功命中才启动冷却。童年首次攻击前自动进入原操作教学系统，暂停场景并提示点击技能按钮，实际扣血后继续。详见《GameHUD技能按钮与冷却说明》和《操作教学与功能解锁说明》。

## 验证与备份

执行 `Tools/Test-BossArena.ps1` 在 `Logs/JourneyValidation/StageMapCleanupQA` 隔离副本配置和验证，不操作当前编辑器。实际测试四关入口预警、右侧入场／活动范围、X 伤害／冷却／暂停、长距离专属循环、对象数量、多形态与变身免伤、最后形态胜利、镜头停止、完整跑出屏幕、自动 StageTransition 切关、老年结局及返回菜单清理。截图和报告在 `outputs/boss-arena/`。

`Tools/Apply-BossArena.py` 在验证通过、源资产哈希未变化时安装指定资产；场景只移植 ChunkSpawner 组件配置，HUD 只移植 BossPortraits 引用，其他用户编辑保留。处理前原件存放 `outputs/boss-arena/Before/`，安装清单为 `applied.json`。

`Configure-BossArena.cs` 仅用于此次显式配置，已有 Boss 配置／预警预制体不重建。日常直接编辑正式资产。旧 `JourneyValidation`／`Validate-StageTimeline` 等测试中的“跑过进度自动击败、直接 CompleteStage”假设已被本流程替代，Boss 与过场回归以本专项测试为准。


## 童年显示专项验证

`Tools/Test-ChildhoodBossPresentation.ps1` 在 StageMapCleanupQA 隔离副本执行 `Tools/Validate-ChildhoodBossPresentation.cs`。初版三倍方案已通过：普通列表误放重复 BossChunk 不增加距离、入口预警及暂停、四分之一前不可见／之后立即可见、三倍主体高度及镜像、16:9／19.5:9／20:9 的 5% 右边距、运行中调节横向边距和纵向偏移、X 伤害／冷却／暂停、击败后的定镜退场及真实过场；少年／青年／中年原有屏外入场和活动范围回归通过。截图与报告在 `outputs/childhood-boss-presentation/`。

`Tools/Configure-ChildhoodBossPresentation.py` 是此次显式配置工具，仅修改童年形态、心魔条目和 Start 2 的对应配置，已运行后拒绝再次覆盖；日常直接改 Inspector。原件备份为同一输出目录的 `Before/`，变更清单为 `configuration.json`。

## 2026-12-12 胜利退场动画恢复

BeginStageExitRun 清理跳跃、换道和滑铲状态，取消尚未完成的玩家施法，恢复角色控制器的 Run 状态后向右跑出画面。西装与工人等带完整动作控制器的形态不会因最后一次攻击或换道残留而停在单帧。

2026-12-12 当前正式资产的专项运行验证已通过。验证范围与报告位置见《SCRIPT_INDEX.md》的本轮验证记录。

# Boss 专属关卡与过场流程

## 实际关卡流程

童年、少年、青年、中年按普通目录跑完后，进入对应 `BossChunk.prefab`：显示「心魔来袭！」预警 2 秒，再让 Boss 从屏幕右侧外进入。Boss 的根节点一直在屏幕右侧活动，背景仍随跑步向后移动；进入另一块循环片段不会再次预警或重置 Boss 血量。

战斗期间只循环本时期的 BossChunk。暂停会冻结预警、入场、攻击、血量操作与跑步；恢复后继续。Boss 未败时进度最多显示 99%，不能靠跑过距离直接通关。片段继续使用对象池，跑得再久也不会无限累积活跃对象。

键盘 **X** 攻击，每次按键造成当前角色 `damage` 点伤害（至少 1）；默认冷却为 `LifeJourneySettings → Attack Cooldown` 的 0.65 秒。入场、暂停、变身和死亡阶段不接受攻击。现有 `TryAttack()` 和 `SetTouchAttack()` 接口也可供按钮调用；本次没有重新加入用户删除的 HUD 操作按钮。

每个形态血量归零进入下一形态，只有最后一形态归零才算胜利。胜利会清除危险物、停止镜头跟随，因此画面中的跑道停止移动；角色解除按住停下等输入，自动向右跑，完整离开当前屏幕后才打开实际 `StageTransition.prefab`。角色退场期间不再因碰撞／坑洞死亡。过场默认显示 4 秒，再自动加载下一时期；原下一关按钮也可提前继续。

幼年与老年不配置 Boss，走完正常关卡后同样停住镜头并跑出屏幕。老年完成后进入 Ending 状态，播放现有 `StageIntroduction.prefab` 的出场动画，标题为 **你成功走过这一生**，描述为：

> 从懵懂出发，走过童年的恐惧、少年的迷茫、青年的岔路与中年的风雨。
> 你曾跑得很快，也曾走得很慢，却始终没有停下。
> 如今抵达岁月的尽头，那些勇敢与温柔，都已成为这一生的光。

此时不再切到下一关；按 Esc 返回主菜单。标题和描述在 `Assets/Resources/LifeJourneySettings.asset` 的 Ending Title／Ending Text 编辑，不改写普通时期介绍文案。

## Inspector 配置入口

- 打开 `Start 2～Start 5`，选择 `Chunk Spawner`，在 **Boss Chunk** 配置专属预制体，在 **Boss Warning Seconds** 改预警时长。BossChunk 从普通 Difficulty Levels 列表移出，避免随机提前出现。
- 四个实际资产分别为 `Assets/Prefabs/StageMaps/Childhood、Adolescence、YoungAdult、MiddleAge/BossChunk.prefab`。童年使用用户已有预制体，仅补入缺失地面；另外三个为新建的独立预制体，使用各自时期背景。布局、背景、地面都可直接编辑。
- Boss 预制体统一使用 `Assets/Resources/Boss/UniversalBoss.prefab`；四份形态配置在 `Assets/Resources/Boss/Campaign/`，由 `JourneyDemonSettings.asset` 的各时期 Boss 字段引用。
- 每个形态可编辑血量、Sprite、显示高度、变身时间、预告／攻击／恢复时间和动画。默认血量为童年 12，少年 10／14，青年 12／16，中年 8／10／12。
- `JourneyDemonSettings` 的 Viewport Min X／Viewport Max X 默认 0.73／0.88，控制 Boss 在屏幕右侧的活动范围；Horizontal Sway 控制横向摆动速度。入场／离场时长沿用各时期配置。
- 预警资产为 `Assets/Prefabs/UI/BossWarningPanel.prefab`，`WarningArtwork` 使用已确认的透明「心魔来袭！」图片，尺寸、位置可在 RectTransform 编辑，由 `JourneyUIPrefabs.asset → Boss Warning` 引用。运行时只控制显示，不生成或重排图片。
- `StageTransition.prefab` 新增现有 `JourneyStageIntroductionView` 播放控制器，Display Seconds 默认 4，可在 Inspector 调整；不覆盖原布局。老年结局沿用 StageIntroduction 自己的出场设置。
- F8 测试面板的「进入 Boss 区域」已改为按专属片段入口跳转，不再使用旧的固定 72% 进度。

## 已接入资源与缺项

| 时期／Boss | 外观与形态 | 已绑定动画 |
| --- | --- | --- |
| 童年：黑影怪 | `Assets/Sprite/童年期Boss/`，单形态 | idle；Pounce/GhostPounce 扑袭。通用 Animator 位于 Visual，因此另存了绑定重定向版 `Assets/Animation/Boss/Campaign/GhostPounceCombat.anim`，原动画不改。 |
| 少年：试卷长龙 | `少年期Boss动画` 小龙 → `少年期Boss动画2` 大龙 | 两套 idle；`小龙哈气_帧图片/attack.anim`、`大龙哈气_帧图片/atack1.anim`；大龙预告使用 `大龙仰天长笑_帧图片/attack.anim`。 |
| 青年：路牌巨人 | `青年期Boss 1` 正常 → `青年期Boss_暴走1` 暴走 | 各自 idle，攻击使用 `青年期boss1_列车/car.anim`。 |
| 中年：时间旋风 | `龙卷风_帧图片` 小旋风 → `中龙.png` 中旋风 → `大龙卷风` 大旋风 | 小／大旋风使用各自 idle 旋转循环；中旋风当前是静态图。 |

中旋风来源：用户指定的 `C:/Users/chensiman/Downloads/浮生游戏素材/切图/中龙.png`，导入为 `Assets/Art/Boss/MediumWhirlwind.png`（512×413）。**尚未找到中旋风的独立待机／技能序列动画，也未找到小／大旋风额外的独立攻击片段**；当前保留三种真实外观，小／大形态复用旋转循环，中形态使用静态图和通用轻微浮动。未找到的受伤／变身／死亡专用片段仍使用既有通用停帧与离场表现，不伪造资源。

动画与游戏判定分开：已找到的技能动画绑定在 Boss 本体；攻击判定沿用现有“先预告、后单跑道危险、另一跑道开放”的机制。水弹只给黑影怪，其他时期的危险外观采用当前形态 Sprite，不继续显示同一只黑影。新增更复杂的技能轨迹或独立特效需在对应攻击逻辑继续配置。

## 验证与备份

执行 `Tools/Test-BossArena.ps1` 在 `Logs/JourneyValidation/StageMapCleanupQA` 隔离副本配置和验证，不操作当前编辑器。实际测试四关入口预警、右侧入场／活动范围、X 伤害／冷却／暂停、长距离专属循环、对象数量、多形态与变身免伤、最后形态胜利、镜头停止、完整跑出屏幕、自动 StageTransition 切关、老年结局及返回菜单清理。截图和报告在 `outputs/boss-arena/`。

`Tools/Apply-BossArena.py` 在验证通过、源资产哈希未变化时安装指定资产；场景只移植 ChunkSpawner 组件配置，HUD 只移植 BossPortraits 引用，其他用户编辑保留。处理前原件存放 `outputs/boss-arena/Before/`，安装清单为 `applied.json`。

`Configure-BossArena.cs` 仅用于此次显式配置，已有 Boss 配置／预警预制体不重建。日常直接编辑正式资产。旧 `JourneyValidation`／`Validate-StageTimeline` 等测试中的“跑过进度自动击败、直接 CompleteStage”假设已被本流程替代，Boss 与过场回归以本专项测试为准。

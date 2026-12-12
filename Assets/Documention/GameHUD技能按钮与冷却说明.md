> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# GameHUD 技能按钮与冷却

## 当前显示规则（2026-12-09）

少年普通跑酷在技能位置显示 `SprintButton`，按住冲刺、松开恢复；其他时期不显示冲刺按钮。玩家进入 Boss 关卡边界（或心魔预警／入场／战斗状态）后隐藏冲刺；此时已确认当前时期走向才显示 `SkillButton`，图标使用走向卡配置的专武。仅选中卡片但未确认、F8 预览或解锁收藏卡不会开启技能按钮。提前在普通路段确认走向也不会提前替换冲刺按钮。

`JourneyUI.IsBossControlMode` 不依赖是否处于 Playing，暂停和恢复不会错误显示冲刺；进入 Boss 区域时隐藏冲刺节点会清除触屏按住状态。切换时期清除走向，重新按当前时期能力显示。幼年和老年没有走向，技能保持隐藏。

## 编辑位置

打开 `Assets/Prefabs/UI/GameHUD.prefab`：

`GameHUD / TouchControls / ActionButtons`

- `SprintButton`／`SkillButton`：位于跳跃左侧的互斥按钮，底框均为 116×116；冲刺的 Icon 为新生成的小人加速度线。
- `JumpButton / Icon`：原跳跃小人，RectTransform 为 80×80。
- `SlideButton / Icon`：原滑铲小人，RectTransform 为 80×80。

跳跃与滑铲小人是从原有按钮图片拆出的透明图，不重新绘制。底框与点击区域仍为 116×116。Icon 的 Preserve Aspect 保持人物比例，因此滑铲人物的实际高度会小于 80；80×80 是图片显示框。

`ActionButtons` 使用 Horizontal Layout Group，Child Alignment 为 Middle Right。按钮间距在 Spacing 修改（目前 30），组宽为 408（最多三个可见按钮，116×3＋30×2）；冲刺／技能按钮替换或隐藏时，跳跃与滑铲靠右排列，位置不会随之左右跳动。原组宽 402 比三个按钮总宽少 6，会导致显隐时偏移，现已补齐。

## 走向专武配置

技能图标不再读取普通角色的六时期默认道具，而是读取 `JourneyRouteSettings.asset → Routes → 对应走向 → Collection Card → Item Icon` 的 Sprite。卡片与按钮共用同一张专武图；卡片未配置图片或禁用了该 Image 时，按钮不会回退成奶瓶等默认道具。

| 时期 | 走向卡专武 |
| --- | --- |
| 童年 | 青蛙水枪、纸飞机、玩具拳套 |
| 少年 | 接力棒、课本、棒球棍 |
| 青年 | 长柄雨伞、外卖保温箱、可乐瓶 |
| 中年 | 扳手、酒瓶、钓鱼竿 |

实际卡片在 `Assets/Prefabs/UI/CharacterFlashcards`，图片在 `Assets/Resources/JourneyUI/CardDeck/CharacterCards/*Weapon.png`。修改对应卡片的 Item Icon 即可更换技能图标；`SkillButton/Icon` 的 RectTransform 决定技能图标大小。运行时只更新图片、显隐和交互，不覆盖尺寸、颜色或字体。

`GameHUD.prefab` 中 SkillButton 默认不激活，Icon 不预置图片。要手动看布局，可在预制体编辑模式暂时激活 SkillButton 并给 Icon 指定图片；正式运行时仍按走向条件显示，图标取自卡片。`JourneyUI.RefreshRouteSkill()` 负责刷新包含未激活节点的技能组件，确保选择走向后能重新显示。

## 冷却设置

- `Cooldown Seconds`：冷却秒数，默认 5，可输入其他非负数，0 表示无冷却。
- `CooldownFill`：标准 Image，Type 为 Filled，Fill Method 为 Radial360，从顶部开始顺时针；暗色圆形扇面从满逐渐消失。
- `CooldownText`：TMP SDF 剩余秒数，向上取整，直接在预制体中修改字体、字号和颜色。
- 冷却期间禁用技能点击；结束后恢复并隐藏遮罩与数字。
- 暂停／离开 HUD 时不继续计时；同一时期同一走向重新打开 HUD 保留剩余时间。新一世、切换时期、清除或更换走向时清空冷却，重复应用同一走向不重置。
- 跳跃与滑铲保持原有操作事件，不受技能冷却影响。

技能按钮现已直接调用 `PlayerController.TryAttackBoss()` 扣除 Boss 血量，使用玩家当前 Damage（至少 1）。只有当前 Boss 可受伤且玩家攻击间隔结束时才能成功；未进入 Boss 战、入场保护、变身、退场、暂停和对话期间均不可空耗冷却。成功命中后进入默认 5 秒冷却，再调用 `On Skill Clicked` 作为额外反馈接口，无需在 Inspector 重复绑定扣血。原来正式 HUD 的该事件为空，导致只出现冷却、Boss 不掉血，现已修正。

也可由外部调用 `StartCooldown()` 或 `ResetCooldown()`；后者下一帧更新显示。普通形态即使直接调用 UseSkill／StartCooldown 也不能使用技能或进入冷却；F8 的重置冷却会提示先确认走向。

按钮沿用 `JourneyButtonClickSound` 的 UI_Click 开关声。整个 TouchControls 的显示仍由 JourneyUI 原有设置控制；其他操作教学期间技能不可点击，技能教学期间仅允许当前技能操作。

## 童年技能教学（2026-12-09）

在童年确认走向、Boss 入场保护结束且第一次可以攻击时，自动进入现有操作教学系统的 `Skill` 步骤。世界暂停，显示原有 black 遮罩，以及 `SkillButton/SkillTutorialPointer`、`SkillButton/SkillTutorialDescription`，提示“点击技能／攻击 Boss”。成功点击并实际扣血后才完成教学、恢复时间并启动冷却；X 键及错误操作不能代替按钮完成教学。

两个新增节点直接保存在 GameHUD 预制体中，箭头沿用现有教学图片与颜色，文字使用原有 TMP SDF 字库。位置、尺寸、字号与文案可直接在 Inspector 编辑，运行时只控制显隐。记录使用当次人生 `tutorialUnlockMask` 的第 5 位；同一人生重试不会重复，重新开始人生会重置。F8“跳过教学”继续生效，不写入真实完成记录。

## 安装与验证

`Tools/Configure-StageSkillButton.py` 仅供首次显式安装，备份 HUD 后添加资产与节点，发现 SkillButton 已存在会拒绝重建；不在打开界面或导入资产时运行。

`Tools/Test-StageSkillButton.ps1` 在关闭的 AudioIntegrationQA 副本验证实际 HUD 与运行时行为，不覆盖用户正在编辑的工程。当前走向规则的结果、截图与修改前 HUD 备份位于 `outputs/route-skill-button`；原按钮安装记录保留在 `outputs/stage-skill-button`。未进行 Android 真机触摸验证。

## 本次验证结果

2026-12-09 技能接入与童年教学：隔离 Unity 使用正式 Start 2 场景、GameHUD、Player 与 UniversalBoss，已验证实际按钮使黑影怪 HP 10→9、血条 90%、重复点击不追加伤害、冷却结束后可再次攻击，以及三种童年走向都能扣血。自动技能教学显示、世界暂停、X／错误操作拦截、暂停菜单返回继续等待、点击命中后解锁并恢复时间均通过。水弹验证为近道先发、约 1.00 游戏秒后远道再发，每道一颗；暂停冻结、恢复期继续飞行、取消／击败清理均通过。另有 1756 项攻击模式／形态血量／突袭逻辑断言通过。

报告位于 `outputs/boss-skill-volley-2026-12-09/runtime-status.txt` 和 `logic-status.txt`；教学画面为同目录 `skill-tutorial.png`。此为隔离 Unity 运行验证，未进行 Android 真机触摸验证。

隔离 Unity 运行验证已通过 101 项断言，覆盖六普通形态隐藏、12 个走向专武、F8／收藏不触发、未激活节点重新显示、缺图无默认回退、走向切换重置、同走向保留冷却、Radial360／倒计时、暂停／结束恢复与跳跃滑铲位置稳定，结果见 `outputs/route-skill-button/validation.txt`，并输出四张横屏截图。测试空场景未创建跑道角色，普通形态截图中的跳跃／滑铲会被原操作教学组件隐藏；技能显隐断言独立验证，位置稳定测试显式开启两个动作按钮。

`Tools/Sync-StageSkillButtonToOpenQA.py` 是之前首次安装时使用的迁移工具，不是当前运行的更新入口。正式工程以 `Assets/Prefabs/UI/GameHUD.prefab` 为编辑入口。


## 小人图标外框清理

已移除 JumpIcon.png 和 SlideIcon.png 中拆图残留的细圆线；两个 Icon 的 PNG 仅含透明背景小人。底框仍由父节点 Button 的 ActionButtonBase 图片显示，Icon 的 RectTransform 仍为 80×80。同步修正首次安装工具的轮廓提取，原有按钮事件与冷却设置不变。

## 2026-12-12 操作按钮透明度

JumpButton、SlideButton、SkillButton 和 SprintButton 的禁用状态保留正常状态的背景透明度。禁用时通过颜色明暗与冷却遮罩反馈，避免技能暂时不可命中时底框突然变淡、跳跃后又恢复。背景 Image 透明度与 Button 各状态颜色均可在 GameHUD 预制体编辑。

2026-12-12 当前正式资产的专项运行验证已通过。验证范围与报告位置见《SCRIPT_INDEX.md》的本轮验证记录。

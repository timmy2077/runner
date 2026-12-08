# GameHUD 技能按钮与冷却

## 当前显示规则（2026-12-08）

六个时期的普通形态都不显示技能按钮。只有在三选一走向卡中确认了当前时期的走向，回到 HUD 后才显示 `SkillButton`，图标使用该走向卡配置的专武。仅选中卡片但未确认、F8 预览走向、解锁收藏卡或“一键解锁全部技能”都不会开启这个按钮。

切换时期会清除走向并隐藏按钮；下一时期仍需确认该时期走向。幼年和老年目前没有配置走向，因此保持隐藏。

## 编辑位置

打开 `Assets/Prefabs/UI/GameHUD.prefab`：

`GameHUD / TouchControls / ActionButtons`

- `SkillButton`：技能按钮，位于跳跃左侧，底框 116×116。
- `JumpButton / Icon`：原跳跃小人，RectTransform 为 80×80。
- `SlideButton / Icon`：原滑铲小人，RectTransform 为 80×80。

跳跃与滑铲小人是从原有按钮图片拆出的透明图，不重新绘制。底框与点击区域仍为 116×116。Icon 的 Preserve Aspect 保持人物比例，因此滑铲人物的实际高度会小于 80；80×80 是图片显示框。

`ActionButtons` 使用 Horizontal Layout Group，Child Alignment 为 Middle Right。按钮间距在 Spacing 修改（目前 30），组宽为 408（116×3＋30×2）；技能按钮出现／隐藏时，跳跃与滑铲靠右排列，位置不会随之左右跳动。原组宽 402 比三个按钮总宽少 6，会导致显隐时偏移，现已补齐。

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

`On Skill Clicked` 为 Inspector 技能事件接口，可拖入对象绑定实际技能方法。目前提供按钮、切图、点击反馈与冷却；未默认绑定跳跃、滑铲或攻击效果。点击成功时先进入冷却，再调用事件。也可由外部调用 `StartCooldown()` 或 `ResetCooldown()`；后者下一帧更新显示。普通形态即使直接调用 UseSkill／StartCooldown 也不能使用技能或进入冷却；F8 的重置冷却会提示先确认走向。

按钮沿用 `JourneyButtonClickSound` 的 UI_Click 开关声。整个 TouchControls 的显示仍由 JourneyUI 原有设置控制；操作教学期间技能暂时不可点击。

## 安装与验证

`Tools/Configure-StageSkillButton.py` 仅供首次显式安装，备份 HUD 后添加资产与节点，发现 SkillButton 已存在会拒绝重建；不在打开界面或导入资产时运行。

`Tools/Test-StageSkillButton.ps1` 在关闭的 AudioIntegrationQA 副本验证实际 HUD 与运行时行为，不覆盖用户正在编辑的工程。当前走向规则的结果、截图与修改前 HUD 备份位于 `outputs/route-skill-button`；原按钮安装记录保留在 `outputs/stage-skill-button`。未进行 Android 真机触摸验证。

## 本次验证结果

当前专项验证覆盖六普通形态隐藏、12 个走向专武、F8／收藏不触发、未激活节点重新显示、缺图无默认回退、走向切换重置、同走向保留冷却、Radial360／倒计时、暂停／结束恢复与跳跃滑铲位置稳定，结果见 `outputs/route-skill-button/validation.txt`。

`Tools/Sync-StageSkillButtonToOpenQA.py` 是之前首次安装时使用的迁移工具，不是当前运行的更新入口。正式工程以 `Assets/Prefabs/UI/GameHUD.prefab` 为编辑入口。


## 小人图标外框清理

已移除 JumpIcon.png 和 SlideIcon.png 中拆图残留的细圆线；两个 Icon 的 PNG 仅含透明背景小人。底框仍由父节点 Button 的 ActionButtonBase 图片显示，Icon 的 RectTransform 仍为 80×80。同步修正首次安装工具的轮廓提取，原有按钮事件与冷却设置不变。

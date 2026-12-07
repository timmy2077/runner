# GameHUD 技能按钮与冷却

## 编辑位置

打开 `Assets/Prefabs/UI/GameHUD.prefab`：

`GameHUD / TouchControls / ActionButtons`

- `SkillButton`：技能按钮，位于跳跃左侧，底框 116×116。
- `JumpButton / Icon`：原跳跃小人，RectTransform 为 80×80。
- `SlideButton / Icon`：原滑铲小人，RectTransform 为 80×80。

跳跃与滑铲小人是从原有按钮图片拆出的透明图，不重新绘制。底框与点击区域仍为 116×116。Icon 的 Preserve Aspect 保持人物比例，因此滑铲人物的实际高度会小于 80；80×80 是图片显示框。

`ActionButtons` 使用 Horizontal Layout Group。按钮间距在 Spacing 修改（目前 30），三个按钮的组宽为 402；本次增加宽度并向左加技能按钮，保持原跳跃／滑铲排布位置。

## 六时期道具

技能图标直接引用项目原有 `Assets/Resources/JourneyUI/CardDeck` 图片，保留原配色，不使用此次先前生成的新道具图片。

| 时期 | 现有图片 |
| --- | --- |
| 幼年 | 奶瓶.png |
| 童年 | 风车.png |
| 少年 | 足球.png |
| 青年 | 电脑.png |
| 中年 | 公文包.png |
| 老年 | 拐杖.png |

在 `SkillButton` 的 `JourneyStageSkillButtonView` 中修改 Stage Icons 对应图片；编辑 `Icon` 的 RectTransform 可调整大小。运行时代码仅在时期变化／新一世时切换图片，不重排节点或覆盖尺寸、颜色。

## 冷却设置

- `Cooldown Seconds`：冷却秒数，默认 5，可输入其他非负数，0 表示无冷却。
- `CooldownFill`：标准 Image，Type 为 Filled，Fill Method 为 Radial360，从顶部开始顺时针；暗色圆形扇面从满逐渐消失。
- `CooldownText`：TMP SDF 剩余秒数，向上取整，直接在预制体中修改字体、字号和颜色。
- 冷却期间禁用技能点击；结束后恢复并隐藏遮罩与数字。
- 暂停／离开 HUD 时不继续计时；同一时期重新打开 HUD 保留剩余时间，新一世／切换时期清空冷却。
- 跳跃与滑铲保持原有操作事件，不受技能冷却影响。

`On Skill Clicked` 为 Inspector 技能事件接口，可拖入对象绑定实际技能方法。目前提供按钮、切图、点击反馈与冷却；未默认绑定跳跃、滑铲或攻击效果。点击成功时先进入冷却，再调用事件。也可由外部调用 `StartCooldown()` 或 `ResetCooldown()`；后者下一帧更新显示。

按钮沿用 `JourneyButtonClickSound` 的 UI_Click 开关声。整个 TouchControls 的显示仍由 JourneyUI 原有设置控制；操作教学期间技能暂时不可点击。

## 安装与验证

`Tools/Configure-StageSkillButton.py` 仅供首次显式安装，备份 HUD 后添加资产与节点，发现 SkillButton 已存在会拒绝重建；不在打开界面或导入资产时运行。

`Tools/Test-StageSkillButton.ps1` 在关闭的 AudioIntegrationQA 副本验证实际 HUD 与运行时行为，不覆盖用户正在编辑的工程。结果、截图与安装前备份位于 `outputs/stage-skill-button`。未进行 Android 真机触摸验证。

## 本次验证结果

隔离 Unity 导入与运行验证通过，涵盖六时期原道具引用、两个 80×80 Icon、Radial360、倒计时与冷却结束恢复、重复点击拒绝、暂停冻结、时期重置、重新启用和保留 Inspector 尺寸；输出三种横屏尺寸及冷却状态截图。节点父子引用已逐项核对。

`Tools/Sync-StageSkillButtonToOpenQA.py` 已将本次节点与新资产单独合入当前 `Logs/JourneyValidation/StageMapCleanupQA`，保留该 HUD 的其他用户编辑，并在输出目录备份原 HUD；再次运行会拒绝覆盖。正式工程仍以 `Assets/Prefabs/UI/GameHUD.prefab` 为编辑入口。


## 小人图标外框清理

已移除 JumpIcon.png 和 SlideIcon.png 中拆图残留的细圆线；两个 Icon 的 PNG 仅含透明背景小人。底框仍由父节点 Button 的 ActionButtonBase 图片显示，Icon 的 RectTransform 仍为 80×80。同步修正首次安装工具的轮廓提取，原有按钮事件与冷却设置不变。

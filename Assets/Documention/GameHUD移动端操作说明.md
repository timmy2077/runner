> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# GameHUD 移动端操作

更新：2026-12-07。

四项基础操作现需分别完成教学才能使用，详见 [操作教学与功能解锁说明](操作教学与功能解锁说明.md)。本页布局参数是首次制作基准，后续以用户手调预制体为准，不重复执行生成工具。

## 按钮与编辑入口

实际游戏预制体：`Assets/Prefabs/UI/GameHUD.prefab`。

冲刺按钮独立位于 `TouchControls/ButtonSafeArea/SprintButton`（左下角），技能、跳跃和滑铲位于 `TouchControls/ButtonSafeArea/ActionButtons`（右下角）。少年打Boss时冲刺与技能可同时显示。

- `ActionButtons` 右下角位置为 `(-12, 12)`，距设备可用右边和底边各 12 个 Canvas 单位。容器尺寸为 `408×116`，间距 `30`，采用 Middle Right 对齐。按钮底框为 `116×116`，图标显示框为 `80×80`。
- 少年普通跑酷显示冲刺按钮：按住加速，松开或手指移出恢复正常速度。沿用时期配置的普通速度 `3.8`、冲刺速度 `6.5`，不额外提高数值。其他时期无冲刺按钮。
- 少年普通跑酷和Boss战均显示左下角冲刺；确认本时期走向并进入Boss区域后，右下角额外显示专武技能。未选择走向时只显示冲刺；离场期间隐藏冲刺。
- 按住时进入 Boss、打开暂停／弹窗、节点禁用、应用失焦或切后台，均清除触屏冲刺按住状态；恢复后需要重新按住。禁用的按钮不接受按下输入。
- `JourneyScreenView.actions → Sprint` 绑定 `SprintButton` 的 Button 和 JourneyHoldButton；Jump／Slide 原有点击绑定保留。
- 图片位于 `Assets/Resources/JourneyUI/MobileControls`：共用 `ActionButtonBase.png`，三种动作分别使用 `SprintIcon.png`、`JumpIcon.png`、`SlideIcon.png`。冲刺小人参考原跳跃／滑铲图片，用 `gpt-image-2.5-sunburst` 生成后清理透明边缘，并统一为原有米白色 `#FFF5E4`。底框沿用暖赭金纯色与白色外沿，无反光、渐变或高光。
- 真机移动端自动显示整个操作区；电脑显示由 `LifeJourneySettings.asset → Show Touch Controls` 决定。可用动作继续按时期与教学规则显示。

## 幼年期按钮规则（2026-12-08）

幼年正式阶段配置为 Jump Force=0、Can Slide=false，跳跃和滑铲按钮均隐藏，对应输入也被能力判断拒绝。跳过教学不改变此限制；F8全技能测试已删除，不再提供开发覆盖。童年起按各期能力与教学进度显示。保留预制体按钮，避免影响其他时期。

## 左半屏换道

在屏幕左半边的空白游戏区域起手，向上滑切远道（索引 1），向下滑切近道（索引 0）。按触摸起点判断区域，不要求手指一直留在左半屏；右半屏起手不触发换道。

`JourneyMobileControls` 挂在 `TouchControls`，参数可在 Inspector 调整：

| 参数 | 默认值 | 含义 |
| --- | --- | --- |
| Left Screen Fraction | 0.5 | 屏幕左侧允许起手的宽度比例 |
| Swipe Height Fraction | 0.045 | 最短竖直滑距占屏幕高度比例 |
| Minimum Swipe Pixels | 32 | 最短像素滑距；与比例阈值取较大者 |
| Vertical Dominance | 1.3 | 竖直位移须超过水平位移的倍数 |
| Maximum Swipe Seconds | 0.75 | 超过该时长不识别为一次划动 |
| Simulate Mouse In Editor | 开启 | 编辑器启用触屏按钮后，可用鼠标左键在左半屏拖动验证 |

手势按 fingerId 独立跟踪，左手划道时右手可以同时点动作按钮；每根手指一次落下最多切道一次。点按抖动、水平拖动、从 UI 按钮上起手、取消触摸不会切道。切换中／滑铲中的换道沿用玩家现有排队规则。

暂停、弹窗、退出阶段、后台、失去焦点或控件禁用时，停止读取手势并清空旧手势；恢复后必须重新起手。画面没有额外手势遮罩。

## 键盘与验证

保留全部现有键盘输入：Space 单次跳跃、C 滑铲、W／↑ 远道、S／↓ 近道、Tab 换道，以及 Z 停步、Shift 冲刺、X 攻击。未修改 PlayerController 的键盘分支或项目输入系统设置。

少年期冲刺新增 3 秒冷却：按住 Shift 或触屏冲刺按钮时持续冲刺；松开、停步或中断后开始冷却。冷却期间冲刺按钮显示禁用态、圆形遮罩和数字倒计时，键盘 Shift 也无法绕过；冷却结束后重新按下才会再次冲刺。数值在 `LifeJourneySettings.asset` 少年阶段的 `sprintCooldownSeconds` 修改。

`Tools/Validate-MobileControls.cs` 在隔离的 `Logs/JourneyValidation/StageMapCleanupQA` 进行 Unity 集成验证，覆盖实际 HUD 绑定、按钮动作、换道方向、多指状态、一次划动只触发一次、起手区域、抖动与横划过滤、UI 遮挡、暂停／后台重置及不覆盖手调布局。截图和结果在 `outputs/runner-mobile-controls/`。触摸样本通过同一手势处理函数验证；真机触感可按上表参数微调。

首次缺失资产安装工具为 `JourneyMobileControlsTools.cs`，菜单 `Tools > Journey > Mobile Controls > Add Missing HUD Controls`。只允许首次添加缺失分支与绑定，发现已有 TouchControls 就停止，不重建既有 UI。日常调整直接修改预制体，不重复运行生成工具。

## 冲刺与 Boss 共用位置验证（2026-12-09）

隔离 Unity 已验证正式预制体导入、实际触屏按住 6.5／松开 3.8、移出与后台清理、暂停恢复、Boss 入口互斥切换、跳跃／滑铲位置保持，以及切换后技能真实扣血与冷却。另跑过其他五时期，冲刺与旧技能均正确隐藏。1280×720 截图和报告在 `outputs/sprint-boss-slot-2026-12-09`；未进行手机真机验证。

## 冲刺左下角与倒计时

- 实际预制体为 GameHUD → TouchControls → ButtonSafeArea → SprintButton。锚点在左下，中心位置为 (70,70)，尺寸为 116×116，外框距可用左边与底边各 12 个 Canvas 单位。可通过 RectTransform 的 Pos X／Y 编辑。
- `CooldownFill`、`CooldownText`复用技能按钮的标准Image圆形填充遮罩和TMP字库样式。新增`JourneySprintButtonView`仅同步玩家现有SprintCooldownRemaining，数字向上取整为3、2、1，结束后遮罩和数字隐藏；不会创建节点或重排位置。
- 少年Boss战保留冲刺按钮和按住输入。暂停、教学期间及冷却期间仍遵守原有交互限制；Boss战的角色移动边界仍有效。
- 冷却时长沿用`LifeJourneySettings → Stages → 少年 → Sprint Cooldown Seconds`（当前3秒），松开或中断冲刺后开始，未新增持续时间或另一套计时器。
- 已完成脚本编译及预制体引用检查，未启动游戏运行测试。上方“共用位置验证”是旧布局的历史记录，不代表现在的布局。

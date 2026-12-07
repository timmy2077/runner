# GameHUD 移动端操作

更新：2026-12-07。

四项基础操作现需分别完成教学才能使用，详见 [操作教学与功能解锁说明](操作教学与功能解锁说明.md)。本页布局参数是首次制作基准，后续以用户手调预制体为准，不重复执行生成工具。

## 按钮与编辑入口

实际游戏预制体：`Assets/Prefabs/UI/GameHUD.prefab`。

新增层级：`SafeArea/TouchControls/ActionButtons/JumpButton`、`SlideButton`。右下角水平排列，左为跳跃、右为滑铲；暖赭金纯色底、米白人物剪影、白色外沿，无反光和光晕。

- `TouchControls` 铺满现有安全区，不添加全屏 Image，不阻挡其他按钮。
- `ActionButtons` 右下锚定，默认位置 `(-24, 28)`、尺寸 `256 × 116`；每个按钮 `116 × 116`，`HorizontalLayoutGroup` 间距 `24`。可直接在 Inspector 修改位置、尺寸、间距、图片和按下颜色；运行时不重排或覆盖这些参数。
- 图片在 `Assets/Resources/JourneyUI/MobileControls/JumpButton.png`、`SlideButton.png`，透明 PNG，512 × 512，无压缩、无 mipmap。
- `JourneyScreenView.actions` 中 Jump / Slide 分别绑定两个标准 Button，点击调用 `PlayerController.RequestJump()` / `RequestSlide()`，沿用现有跳跃、二段跳、滑铲时长、碰撞体与阶段能力规则。不是持续按住滑铲。
- 真机移动端自动显示；本次已在 `Assets/Resources/LifeJourneySettings.asset` 开启 `Show Touch Controls`，便于直接在编辑器／电脑测试；需要电脑隐藏时取消勾选即可。原有阶段能力显隐继续生效，当前时期不具备的动作按钮隐藏。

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

保留全部现有键盘输入：Space 跳跃／二段跳、C 滑铲、W／↑ 远道、S／↓ 近道、Tab 换道，以及 Z 停步、Shift 冲刺、X 攻击。未修改 PlayerController 的键盘分支或项目输入系统设置。

`Tools/Validate-MobileControls.cs` 在隔离的 `Logs/JourneyValidation/StageMapCleanupQA` 进行 Unity 集成验证，覆盖实际 HUD 绑定、按钮动作、换道方向、多指状态、一次划动只触发一次、起手区域、抖动与横划过滤、UI 遮挡、暂停／后台重置及不覆盖手调布局。截图和结果在 `outputs/runner-mobile-controls/`。触摸样本通过同一手势处理函数验证；真机触感可按上表参数微调。

首次缺失资产安装工具为 `JourneyMobileControlsTools.cs`，菜单 `Tools > Journey > Mobile Controls > Add Missing HUD Controls`。只允许首次添加缺失分支与绑定，发现已有 TouchControls 就停止，不重建既有 UI。日常调整直接修改预制体，不重复运行生成工具。

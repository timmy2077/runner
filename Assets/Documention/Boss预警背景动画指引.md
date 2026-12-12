> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 预警背景呼吸动画

实际预制体：`Assets/Prefabs/UI/BossWarningPanel.prefab`。

预警开始后，只有 **WarningBg** 渐显渐隐：**0.5 秒渐显、0.5 秒渐隐，一秒完整来回一次**，使用平滑余弦过渡。WarningArtwork 保持原显示。暂停时预警隐藏、动画停住；预警结束停止，下次预警从最暗状态开始。

在根节点 `JourneyBossWarningView` 调整：

| 字段 | 用途 |
| --- | --- |
| Warning Background | 要动画的 Graphic，已绑定 WarningBg 的 Image |
| Pulse Cycle Seconds | 完整来回周期，默认 1 秒；填 2 则慢一倍 |
| Minimum Opacity | 最暗时透明度相对原图 Alpha 的倍数，默认 0；填 0.2 表示最低保留原透明度的 20% |

最亮时使用 **WarningBg → Image → Color 的 Alpha**。要让危险红色更明显，直接提高该 Alpha；脚本不会把它强制改成不透明。位置、缩放、图片、RGB 和最大 Alpha 都沿用预制体中的设置。

运行时仅通过 CanvasRenderer 调整不透明度倍数，不改 Image Color，不重建界面。退出显示时恢复倍数，避免下一次预警继承残留透明度。预制体新增三项动画绑定与参数，其余序列化内容保留。

`JourneyBossWarningView.cs`：实际预警显隐及背景呼吸逻辑。

`Tools/Test-BossWarningPulse.cs`：仅在隔离 Unity 验证真实童年期 Boss 预警、半秒亮／一秒暗、原颜色和提示图片保留、暂停、结束与再次显示。报告及透明度采样在 `outputs/boss-warning-pulse`。

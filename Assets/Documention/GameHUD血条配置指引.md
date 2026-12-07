# Boss 血条配置

本次三色血条只作用于 Boss，角色血条已恢复原图片和颜色。

打开 `Assets/Prefabs/UI/GameHUD.prefab`，在 Boss 的 `ProgressTrack` 上调整 `JourneyHealthBarView`：

| Inspector 字段 | 默认用途 |
| --- | --- |
| Fill | Boss 的 ProgressFill，保持引用 |
| Red Sprite | 红色 BossHealthRed，血量大于 66% |
| Orange Sprite | 橙色 BossHealthOrange，血量大于 33%、不超过 66% |
| Yellow Sprite | 黄色 BossHealthYellow，血量不超过 33% |
| Orange Threshold／Yellow Threshold | 默认 0.66／0.33，可调整切换阈值 |

三张独立 PNG 放在 `Assets/Resources/JourneyUI/LevelHUD/`，文件名为 `BossHealthRed.png`、`BossHealthOrange.png`、`BossHealthYellow.png`。每张 2048×128，纯色哑光矩形，Unity 导入不压缩、最大尺寸 2048。圆角由下方与底框内沿一致的遮罩决定，填充图片不再自带拉伸后不匹配的胶囊圆角。

Boss 的 ProgressFill 使用 Image 水平 Filled，取消 Preserve Aspect，Image Color 保持白色，避免图片混色。RectTransform 保留现有四周内缩 2 个 UI 单位（Size Delta 为 -4、-4，现有右上 Pivot 对应位置 -2、-2）。新增层级为 `ProgressTrack/BossHealthMask/ProgressFill`；`BossHealthMask` 的标准 Image + Mask 按 `BossHealthInnerMask.png` 裁切，Show Mask Graphic 关闭，保持原边框可见。遮罩图片从现有底框内槽提取，复用底框的九宫格边界、Image Type 和 Pixels Per Unit Multiplier；两端弧度与底框内沿对应。需要调整长度时在预制体修改 RectTransform，运行代码不会重排尺寸。

零血时填充归零，露出原框内槽；不再新增灰色空槽。血量文本、框图及角色布局保留。

脚本：`JourneyHealthBarView.cs` 只负责 Boss 三色切图切换与血量比例；`JourneyLevelHUDView.cs` 提供真实 Boss 血量，角色沿用原有逻辑。

工具：`Tools/Prepare-BossLongHealthBars.py` 生成三张长条并定向撤回上一轮角色改动；`Tools/Test-BossLongHealthBars.cs` 与 `.ps1` 在隔离 Unity 验证三态、零血、角色恢复和真实 Boss 扣血；`Tools/Install-BossLongHealthBars.py` 校验源哈希后安装。

备份、预览与验证记录：`outputs/boss-long-health-bars/`。上一轮白底红橙灰方案已被本方案替代，旧测试工具不用于当前版本。

圆角修订的备份与实际 Unity 渲染在 `outputs/boss-health-corners/`。当前维护入口为 `Tools/Prepare-BossHealthCorners.py`（显式首次迁移）、`Tools/Test-BossHealthCorners.cs`／`.ps1`（两份实际 HUD 的轮廓与满血／半血／低血／零血检查）、`Tools/Install-BossHealthCorners.py`（源哈希验证后安装）。不要重新运行旧血条生成工具覆盖此层级。

> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 血条配置

本次三色血条只作用于 Boss，角色血条已恢复原图片和颜色。

2026-12-09：血条颜色改为对应当前形态，不再按剩余血量的66%／33%阈值切换。同一形态从满血打到零血都保持自身颜色，只缩短填充；变身完成后才切换下一种颜色，并显示新形态的满血与最大血量。

| 正式 Boss | 形态与血条颜色 |
| --- | --- |
| 黑影怪 | 单形态，全程红色 |
| 试卷长龙 | 小试卷龙红色 → 大试卷龙橙色 |
| 路牌巨人 | 第一形态红色 → 暴走形态橙色 |
| 时间旋风 | 小旋风红色 → 中旋风橙色 → 大旋风黄色 |

打开 `Assets/Prefabs/UI/GameHUD.prefab`，在 Boss 的 `ProgressTrack` 上调整 `JourneyHealthBarView`：

| Inspector 字段 | 默认用途 |
| --- | --- |
| Fill | Boss 的 ProgressFill，保持引用 |
| Red Sprite | 红色 BossHealthRed，第一形态使用 |
| Orange Sprite | 橙色 BossHealthOrange，第二形态使用 |
| Yellow Sprite | 黄色 BossHealthYellow，第三形态使用；以后配置第四及更多形态时沿用黄色 |

三张独立 PNG 放在 `Assets/Resources/JourneyUI/LevelHUD/`，文件名为 `BossHealthRed.png`、`BossHealthOrange.png`、`BossHealthYellow.png`。每张 2048×128，纯色哑光矩形，Unity 导入不压缩、最大尺寸 2048。圆角由下方与底框内沿一致的遮罩决定，填充图片不再自带拉伸后不匹配的胶囊圆角。

Boss 的 ProgressFill 使用 Image 水平 Filled，取消 Preserve Aspect，Image Color 保持白色，避免图片混色。RectTransform 保留现有四周内缩 2 个 UI 单位（Size Delta 为 -4、-4，现有右上 Pivot 对应位置 -2、-2）。新增层级为 `ProgressTrack/BossHealthMask/ProgressFill`；`BossHealthMask` 的标准 Image + Mask 按 `BossHealthInnerMask.png` 裁切，Show Mask Graphic 关闭，保持原边框可见。遮罩图片从现有底框内槽提取，复用底框的九宫格边界、Image Type 和 Pixels Per Unit Multiplier；两端弧度与底框内沿对应。需要调整长度时在预制体修改 RectTransform，运行代码不会重排尺寸。

零血时填充归零，露出原框内槽；不再新增灰色空槽。血量文本、框图及角色布局保留。

脚本：`JourneyHealthBarView.SetHealth(current, maximum, formIndex)` 按当前形态选择切图，按该形态真实血量计算填充比例。`JourneyLevelHUDView.Refresh` 同时传入 `BossActor.Health/MaxHealth/FormIndex`；未登场时清空血条并恢复第一形态默认色。颜色无需另设Boss名称特例，实际形态顺序来自 `Assets/Resources/Boss/Campaign` 中的 `BossDefinition.forms`。移除旧 Orange Threshold／Yellow Threshold 字段，避免误以为低血仍会换色。

当前验证：`Tools/Test-BossFormHealthBars.ps1` 与 `Tools/Validate-BossFormHealthBars.cs` 在隔离Unity进入四个真实Boss关卡，逐点扣完全部八种形态的血量，检查满血、残血、零血、变身等待与新形态回满、当前最大血量与颜色，以及玩家血条保持独立。报告与每形态残血截图在 `outputs/boss-form-health-bars`。

首次制作历史工具：`Tools/Prepare-BossLongHealthBars.py` 生成三张长条；`Tools/Install-BossLongHealthBars.py` 校验源哈希后安装。`Test-BossLongHealthBars` 已同步按形态断言，但原迁移脚本会使用历史Prepared预制体；日常回归使用上面的新专项，不重复迁移或覆盖用户编辑的HUD。

备份、预览与验证记录：`outputs/boss-long-health-bars/`。上一轮白底红橙灰方案已被本方案替代，旧测试工具不用于当前版本。

圆角修订的备份与实际 Unity 渲染在 `outputs/boss-health-corners/`。当前维护入口为 `Tools/Prepare-BossHealthCorners.py`（显式首次迁移）、`Tools/Test-BossHealthCorners.cs`／`.ps1`（两份实际 HUD 的轮廓与满血／半血／低血／零血检查）、`Tools/Install-BossHealthCorners.py`（源哈希验证后安装）。不要重新运行旧血条生成工具覆盖此层级。

> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 血条圆角

原填充图是胶囊形，直接拉伸后弧度与底框不同。本次保留原底框、布局、血量数据及扣血方向，改用底框内沿轮廓裁切 Boss 的填充区域。

在实际 `Assets/Prefabs/UI/GameHUD.prefab` 中，层级调整为：

```text
ProgressTrack
  BossHealthMask
    ProgressFill
  原有血量文字节点
```

`BossHealthMask` 使用标准 Image 和 Mask，Show Mask Graphic 关闭，不拦截点击。新图 `BossHealthInnerMask.png` 从原 `ReferenceMeterTrack.png` 的内槽准确提取，Sprite Border 与底框相同。遮罩节点的 Image Type／Pixels Per Unit Multiplier 沿用对应工程底框的设置，覆盖整个底框，不在运行时重建或排版。

主项目的红、橙、黄三张 Boss 填充图改为同色矩形，保留原尺寸、GUID 与颜色；它们的最终圆角由遮罩决定。满血贴合底框内沿，扣血仍由原 Image Filled 水平裁切，零血只露出底框。角色血条和其他共用图片不修改。

`StageMapCleanupQA` 仍使用它现有的 Simple 底框、内缩、绿色与扣血方向，只给 Boss 配置独立的 `BossHealthLegacySolid.png` 和同轮廓遮罩；不强行套用主项目的三色玩法分支，不修改它的运行脚本。该 HUD 原有的 CR-CR-LF 异常换行同时规范化，修复重新导入时选错根对象的问题；其序列化字段保持原值。

## 编辑

整体长宽继续编辑原 ProgressTrack；填充的 RectTransform 保留原值。若更换底框形状或修改底框的九宫格／Pixels Per Unit Multiplier，需要同步更新 BossHealthMask 的轮廓和对应映射。日常改尺寸不需要代码或生成工具。

## 工具与验证

- `Tools/Prepare-BossHealthCorners.py`：首次显式准备候选、提取内沿、备份两份 HUD，已有准备记录时拒绝覆盖。
- `Tools/Test-BossHealthCorners.cs`、`.ps1`：在关闭的 AudioIntegrationQA 读取两份实际预制体，检查遮罩、原 RectTransform／扣血方向、角色图片不变，逐像素比对三色满血轮廓，渲染半血和低血，检查零血无残留。
- `Tools/Install-BossHealthCorners.py`：检查验证报告、源 HUD 与图片哈希后，定向安装候选并记录清单，拒绝重复安装。

备份、报告、放大预览：`outputs/boss-health-corners/`。本次是视觉资产与预制体修订，不改运行时玩法脚本。

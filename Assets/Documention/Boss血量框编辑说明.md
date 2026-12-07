# Boss 血量框编辑说明

## 编辑入口

打开 `Assets/Prefabs/UI/GameHUD.prefab`，展开：

```text
GameHUD
└─ SafeArea
   └─ LevelHUDArtwork
      └─ BossCard
         ├─ CardPlate
         ├─ Inner
         ├─ Portrait
         ├─ NameTag
         │  └─ Name
         └─ ProgressTrack
            ├─ ProgressFill
            └─ HealthText
```

BossCard 参照现有 PlayerCard 的哑光米白底、白色圆角边框、赭色名称条与绿色血条，左右对调布局，头像位于右边、名称和血条位于左边，文字保持正常方向。它是实际游戏 HUD 的独立节点，可直接编辑，不由代码在打开界面时重建。

## Inspector 调整

| 要改的内容 | 修改位置 |
| --- | --- |
| 整体位置 | BossCard → RectTransform → Pos X / Pos Y；锚点为右上角，当前 X = -20、Y = -132，位于设置按钮下方，X 越负越往左、Y 越负越往下 |
| 整体尺寸 | BossCard 的 RectTransform；当前沿用玩家框的 266 × 147.53847 Canvas 单位 |
| 头像大小和位置 | Portrait → RectTransform；Image 保持比例，当前水平镜像童年心魔图片 |
| 名称条 | NameTag → RectTransform / Image；宽度保留当前玩家框的标准布局组件，Name 可改实际 TMP 字库、字号范围与颜色 |
| 底板、边框颜色 | Inner / CardPlate → Image；均使用现有哑光圆角资产 |
| 血条尺寸和颜色 | ProgressTrack / ProgressFill → RectTransform / Image；Fill 使用 Horizontal、Origin 为 Right，满血向左铺满 |
| 血量数字样式 | ProgressTrack → HealthText → TextMeshProUGUI；使用已有 SDF 字库，数字居中显示，无重复模拟粗体 |

调整位置和尺寸时，代码只更新数据，不覆盖 RectTransform、字体、颜色或图片尺寸。Prefab 模式保留示例头像和 12/12，方便直接看效果；正式运行时名称、头像和血量由当前 Boss 数据替换。

不要把整个 BossCard 的 Scale X 改成负数，否则文字也会反向。当前镜像通过各节点 RectTransform 的锚点、位置与 Pivot 完成，文字节点保持正向。

## 运行行为

- 实际 Boss 生成并配置战斗血量后显示；预警期间、普通片段和无 Boss 的幼年／老年隐藏。
- `HealthText` 显示当前形态的“当前血量/最大血量”，`ProgressFill` 按实际比例缩短，例如童年 12/12 → 11/12。
- Boss 血量归零时先显示 0，Boss 对象消失后隐藏；不会保留上一时期的血量。
- 进入下一形态后更新最大血量、满血状态与形态头像。名称使用当前心魔标题。
- Boss 没有玩家的护盾资源，因此未增加一个虚构的护盾数值。
- 血量框跟随原有 SafeArea，在横屏手机安全区内定位；不会阻挡设置按钮或战斗触摸。

## 代码、验证和备份

`Assets/Script/Runtime/UI/JourneyLevelHUDView.cs` 的 Boss Card 字段绑定整体节点，Boss Name / Status / Portrait / Progress 绑定各数据组件。原有玩家卡、路线进度和设置按钮的编辑保持。

`Tools/Build-BossHealthHUD.cs` 仅在显式调用的 StageMapCleanupQA 隔离工程中首次添加节点、保存预制体并验证实际关卡；发现已有 BossCard 时拒绝重复制作。它不放入正式 Assets/Editor，不在 Unity 导入时自动执行。

`Tools/Test-BossHealthHUD.ps1` 准备隔离副本并记录源预制体哈希。验证覆盖 Boss 出现前隐藏、实际满血／扣血／空血、暂停、少年第二形态血量与头像、幼年无 Boss 隐藏、手动位置不被刷新覆盖，以及 16:9、19.5:9、20:9 与横屏左右安全区。

`Tools/Apply-BossHealthHUD.py` 仅在验证通过且正式 HUD 未被其他编辑修改时，安装新增 BossCard 分支和数据绑定；保留原有 HUD 其他组件的原始内容。安装后拒绝再次运行，日常直接编辑正式预制体。

报告与实际游戏截图在 `outputs/boss-health-hud/`；原件为 `GameHUD-before.prefab`，安装清单为 `applied.json`。

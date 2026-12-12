> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 血量框编辑说明

## 编辑入口

打开 `Assets/Prefabs/UI/GameHUD.prefab`，展开：

```text
GameHUD
└─ EdgeSafeArea
   └─ RightHUD
      └─ BossCardSafePosition
         └─ BossCard
            ├─ CardPlate
            ├─ Inner
            ├─ Portrait
            ├─ NameTag
            │  └─ Name
            └─ ProgressTrack
               ├─ BossHealthMask
               │  └─ ProgressFill
               └─ HealthText
```

BossCard 参照现有 PlayerCard 的哑光米白底、白色圆角边框、赭色名称条与绿色血条，左右对调布局，头像位于右边、名称和血条位于左边，文字保持正常方向。它是实际游戏 HUD 的独立节点，可直接编辑，不由代码在打开界面时重建。

## Inspector 调整

| 要改的内容 | 修改位置 |
| --- | --- |
| 整体位置 | RightHUD → RectTransform 控制设置按钮与血量卡的共同贴边位置。BossCard → RectTransform 的 X = -98.2、Y = 0，可单独调整血量卡相对设置按钮的距离。横屏空间不足时，父节点负责向下避让 |
| 避让间距 | BossCardSafePosition → Journey Boss Card Safe Layout → Spacing，默认 6 Canvas 单位 |
| 整体尺寸 | BossCard 的 RectTransform；当前沿用玩家框的 266 × 147.53847 Canvas 单位 |
| 同排高度 | BossCardSafePosition 的 Pos Y 为 -17.5，与左侧 PlayerCard 的底板对齐 |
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
- 2026-12-09起血条按形态使用红、橙、黄：第一形态红、第二形态橙、第三形态黄。单形态黑影怪即使残血也只用红条；试卷长龙只用红、橙；三形态旋风才使用全部三色。变身等待时保持旧形态空条，变身完成才切色并回满，不再按低血阈值换色。图片仍在ProgressTrack的JourneyHealthBarView中编辑，详见[GameHUD血条配置指引](GameHUD血条配置指引.md)。
- Boss 没有玩家的护盾资源，因此未增加一个虚构的护盾数值。
- 血量框跟随原有 SafeArea，在横屏手机安全区内定位；不会阻挡设置按钮或战斗触摸。

## 代码、验证和备份

`Assets/Script/Runtime/UI/JourneyLevelHUDView.cs` 的 Boss Card 字段绑定整体节点，Boss Name / Status / Portrait / Progress 绑定各数据组件。原有玩家卡、路线进度和设置按钮的编辑保持。

`Tools/Build-BossHealthHUD.cs` 仅在显式调用的 StageMapCleanupQA 隔离工程中首次添加节点、保存预制体并验证实际关卡；发现已有 BossCard 时拒绝重复制作。它不放入正式 Assets/Editor，不在 Unity 导入时自动执行。

`Tools/Test-BossHealthHUD.ps1` 准备隔离副本并记录源预制体哈希。验证覆盖 Boss 出现前隐藏、实际满血／扣血／空血、暂停、少年第二形态血量与头像、幼年无 Boss 隐藏、手动位置不被刷新覆盖，以及 16:9、19.5:9、20:9 与横屏左右安全区。

`Tools/Apply-BossHealthHUD.py` 仅在验证通过且正式 HUD 未被其他编辑修改时，安装新增 BossCard 分支和数据绑定；保留原有 HUD 其他组件的原始内容。安装后拒绝再次运行，日常直接编辑正式预制体。

报告与实际游戏截图在 `outputs/boss-health-hud/`；原件为 `GameHUD-before.prefab`，安装清单为 `applied.json`。

## 用户提供Boss头像替换

LevelHUD/HeadSignGiant.png使用“巨人头.png”，HeadPaperDragon.png使用“大龙头.png”；原位替换保留meta与GUID。新增HeadSignGiantRage.png使用“暴走头.png”，GameHUD根组件JourneyLevelHUDView的Sign Giant Rage Head Portrait已绑定，青年Boss进入第二形态时切换，普通形态使用Sign Giant Head Portrait。少年继续使用Paper Dragon Head Portrait。图片去除游离透明杂点、裁掉多余留白后等比居中，HUD位置／大小／朝向沿用预制体。

用户第四张截图是现有黑影怪头像位置参考，童年黑影怪及战斗全身动画素材保持原样。后续可在上述三个Sprite字段更换头像。结果与替换前备份位于outputs/boss-head-update。

## 各形态头像自动切换

BossDefinition每个Forms元素新增Hud Portrait，可单独指定血量框头像，不改战斗全身图。当前8个形态均已配置：黑影怪；小试卷龙、大试卷龙；普通路牌巨人、暴走路牌巨人；小、中、大旋风。JourneyLevelHUDView优先读取当前形态的Hud Portrait，形态完成转换后与血量一同切换，转换等待时保持旧头像。旧HUD头像字段仅作未配置时的兼容回退。

少年第一形态使用从当前小龙原图裁出的HeadSmallPaperDragon专用头像，第二形态使用用户提供的大龙头；青年两形态使用用户提供的巨人头与暴走头。中年使用各形态当前已有图片。后续可在Assets/Resources/Boss/Campaign下对应Boss配置的Forms/Hud Portrait更换。实际预制体独立Unity渲染截图在outputs/boss-form-portraits/screenshots，未进行关卡试玩。

头像修正：童年使用独立HeadGhostLeft朝左头像，不镜像整个HUD、不修改战斗图；小试卷龙HeadSmallPaperDragon原位替换为用户提供的image-0 (71).png，保留其meta/GUID。此前全身裁切版本已替换。

大旋风头像纠正：第三形态Hud Portrait改为用户提供image-0 (73).png制作的HeadLargeWhirlwind，带眼睛的Boss本体；不再使用无眼睛的旋风技能帧。这里只更换血量框图片。

统一对齐后，黑影怪与小试卷龙的 Hud Portrait Offset Y 均为 0。各形态头像共用 135 × 135 的 RectTransform，比原框小 10%。仍可在对应 Boss 的 Forms 中编辑 Hud Portrait Offset 和 Hud Portrait Scale。

黑影怪血量框头像缩小到原尺寸92%，保留Y=20偏移。Forms/Hud Portrait Scale可编辑，1为原尺寸；其他Boss默认1，不改变战斗本体尺寸。

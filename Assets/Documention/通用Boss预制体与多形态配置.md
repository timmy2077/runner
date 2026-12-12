> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# 通用 Boss 预制体与多形态配置

所有 Boss 共用 **UniversalBoss.prefab**。每个 Boss 使用独立的 **BossDefinition 配置资源**，配置中的 `forms` 数组决定形态数量：1 个元素为单形态，2 个为双形态，3 个为三形态。不同 Boss 不需要复制脚本或制作新的 Animator Controller。

## 文件入口

| 内容 | 项目路径 |
| --- | --- |
| 通用预制体 | `Assets/Resources/Boss/UniversalBoss.prefab` |
| 公用动画控制器 | `Assets/Animations/Boss/UniversalBoss.controller` |
| 单形态示例 | `Assets/Resources/Boss/Examples/OneFormBoss.asset` |
| 双形态示例 | `Assets/Resources/Boss/Examples/TwoFormBoss.asset` |
| 三形态示例 | `Assets/Resources/Boss/Examples/ThreeFormBoss.asset` |
| Boss 配置定义 | `Assets/Script/Runtime/Combat/BossDefinition.cs` |
| 血量与变身控制 | `Assets/Script/Runtime/Combat/BossActor.cs` |
| 动画与外观控制 | `Assets/Script/Runtime/Presentation/BossPresentation.cs` |

Unity 菜单 **浮生六阶 → Boss → 选择通用Boss预制体** 可定位预制体。**生成通用预制体与示例** 可补建缺少的资源；再次执行不会覆盖已有预制体、控制器和示例配置。

## 预制体结构

```text
UniversalBoss
├─ JourneyBossController   现有关卡的攻击流程、跑道和移动
├─ BossActor               当前形态、血量、变身与击败事件
├─ BossPresentation        动画替换、统一尺寸、暂停
└─ Appearance              外观尺寸和整体淡入淡出
   └─ Visual
      ├─ SpriteRenderer    显示当前形态
      └─ Animator          所有 Boss 共用同一个控制器
```

根节点的位置交给游戏逻辑；动画放在 `Visual` 上，统一尺寸由 `Appearance` 处理。不要在动画里驱动游戏根节点、相机或碰撞判定。

## 为一个 Boss 创建配置

1. 在 Project 中右键，选择 **Create → Life Journey → Boss Definition**。也可以复制一个示例 `.asset`，改成自己的名字。
2. 设置 `Title`，展开 `Forms`，将数组大小设为所需的 1、2 或 3。
3. 为每个形态分别填写下表中的字段。
4. 选择使用方式：直接把预制体拖进独立测试场景并设置 `BossActor.Definition`；或按后文的方法接入正式关卡。

| 字段 | 含义 |
| --- | --- |
| Title | 此形态的名称 |
| Max Health | 此形态独立的最大血量，必须大于 0 |
| Sprite | 此形态的初始图片，建议始终填写 |
| Visual Height | 在游戏中的显示高度，保持图片比例；覆盖 JourneyDemonSettings 的同名回退高度 |
| Flip X | 水平镜像整个外观挂点，连同局部动作一起翻转；童年心魔已勾选，向左面对玩家 |
| Transformation Seconds | 此形态耗尽血量后，切换到下一形态前的等待时间；使用当前形态的 Transform 动画 |
| Warning Seconds | 出招前预警时间，至少 1 秒 |
| Attack Seconds | 攻击有效阶段时长 |
| Recovery Seconds | 两次攻击之间的收招时间 |
| Animations | 当前形态自己的各类动画片段 |

例如，三形态可以设置成：

| 形态 | 独立血量 | 外观与动画 |
| --- | --- | --- |
| 第一形态 | 100 | 第一套 Sprite、Idle、Attack 等 |
| 第二形态 | 180 | 第二套 Sprite、Idle、Attack 等 |
| 第三形态 | 260 | 第三套 Sprite、Idle、Attack 等 |

示例资源使用项目现有的童年期、少年期两组角色素材来演示外观和待机动画切换，**不代表最终 Boss 美术或形态设计**。目前示例只配置已有的待机动画；攻击、受伤、变身、死亡片段需要后续提供。

## 每个形态的动画

| 槽位 | 用途 | 建议循环 |
| --- | --- | --- |
| Idle | 待机 | 是 |
| Appear | 出场 | 否 |
| Telegraph | 攻击前摇、蓄力 | 按动作需要 |
| Attack | 攻击 | 否 |
| Recover | 收招 | 按动作需要 |
| Hurt | 普通受伤反馈 | 否 |
| Transform | 当前形态耗尽血量后的变身过程 | 否 |
| Death | 最后形态的死亡动画 | 否 |

直接将 `.anim` 拖到配置中的槽位。程序为每个 Boss 实例创建独立的 Animator Override Controller，不会修改公用控制器或其他 Boss 的配置。

**逐帧动画制作要求：**

- 动画直接绑定 `Visual` 自身的 `SpriteRenderer.Sprite`，动画曲线中的路径应为空。
- 帧图统一画布尺寸、像素密度、锚点和朝向，避免切帧时抖动。
- 旧 `GhostPounce.anim` 的绑定路径为 `Visual`，原本配合根节点上的 Animator 使用，不能直接拖到这里。需要复制并重绑为当前对象；它也是单图缩放位移动画，并非手绘逐帧攻击素材。
- 缺少 Appear、Telegraph、Attack、Recover、Hurt 时，会使用 Idle 作为显示回退；缺少 Transform 或 Death 时，保持切换时的图片，不自动制造新动作。
- 正式攻击的动画播放时长与当前形态的 Attack Seconds 对齐。非循环片段会调整播放速度；循环片段按原速度循环。战斗判定仍由关卡攻击系统控制，图片播放本身不造成伤害。
- Transform 播放旧形态的动画，等待 Transformation Seconds 后才切换新形态。需要跨形态变身画面时，将完整的变身序列放在旧形态的 Transform 中。
- 普通受伤片段播完后恢复当前战斗阶段的动画。反复受伤可能重新播放 Hurt；只有变身阶段具有自动伤害保护。

## 血量和切换规则

```text
第一形态满血
  → 受到伤害
  → 血量归零
  → 播放第一形态的 Transform，期间无敌
  → 第二形态满血 + 第二套动画
  → ……
  → 最后形态血量归零
  → 播放 Death，触发一次 Defeated
```

- 每个形态都有独立血条，不把各形态血量加成一条。
- 超出当前形态剩余血量的伤害会丢弃，不会穿透扣到下一形态。
- 变身期间和最终死亡后，重复伤害会被忽略。
- 暂停时，动画和变身计时一起停止。
- 重新调用 `Initialize` 会恢复第一形态满血，适合重新开战或对象池复用。
- 两个同时生成的 Boss 不共享运行时血量、当前形态或动画覆盖对象。

## 接入现有关卡

打开 `Assets/Resources/JourneyDemonSettings.asset`，找到对应 Boss 条目，在新增的 **Boss** 字段拖入刚创建的 `BossDefinition`。

关卡生成器会统一实例化 `Resources/Boss/UniversalBoss.prefab`，再读取这个 Boss 的形态配置。每个 Boss 条目保留自己的遭遇进度、介绍、退场时长及攻击类型；各形态可以分别调整预警、攻击和恢复时长。

**Boss 字段的两种行为：**

| Boss 字段 | 遭遇结束条件 |
| --- | --- |
| 留空 | 保持原来的跑图挑战，跑过 Arena End Progress 后离场，没有可受伤血量 |
| 配置 BossDefinition | 启用形态与血量，最后形态被击败才结束遭遇，不能仅通过跑过进度跳过 |

正式关卡目前已绑定四个时期的 Campaign Boss 配置，并使用 X 攻击与击败后的退场流程。童年的大小、朝向、右边距与出现进度配置见[Boss专属关卡与过场流程](Boss专属关卡与过场流程.md)。

当前攻击类型仍由 `JourneyDemonPatterns` 生成；本次支持按形态调整攻击节奏和外观，没有新增各形态的专属招式 AI。

2026-12-09：童年喷水已改为近道先发、1 秒后远道再发，每道一颗；间隔在 `JourneyDemonSettings → Projectile Interval Seconds` 编辑，第一颗仍遵循形态的 `Projectile Release Normalized`。走向技能按钮直接接入 `TryAttackBoss`，童年首用技能加入操作教学，命中才扣血并启动冷却。

## 受伤与玩家攻击接入

正式关卡中，使用已有的统一受伤入口，它会检查游戏状态、出场和退场保护：

```csharp
LifeJourneySession.Instance.Boss.TakeHit(damage);
```

独立场景中的通用 Boss，可以直接调用：

```csharp
BossActor boss = bossObject.GetComponent<BossActor>();
boss.Initialize(myBossDefinition);
bool accepted = boss.TakeDamage(20);
```

预制体提供血量、变身和动画，不会自动给玩家增加武器，也没有自动扣血的接触判定。需要由玩家攻击命中逻辑调用上述入口；攻击碰撞盒的大小、持续时间和命中去重属于武器逻辑。不要让一个持续接触的攻击在无敌结束后反复伤害多个形态，命中去重应按每次攻击或弹体处理。

正式游戏中，Boss 的攻击仍由 `JourneyBossController` 与 `JourneyDemonAttack` 控制。变身和死亡会清理当前危险物；新形态先进入恢复阶段，再重新预警出招。

在独立场景中，`BossActor.PlayAttack()` 只播放攻击动画，不会自动启动关卡攻击 AI。

## 血条、音效和特效接入

`BossActor` 提供：

| 属性或事件 | 用途 |
| --- | --- |
| Health / MaxHealth | 当前形态血量和最大值 |
| FormIndex / FormCount | 当前形态下标（从 0 开始）和总数量 |
| IsTransforming / IsDefeated | 变身与最终死亡状态 |
| HealthChanged | 受伤、初始化或新形态满血时刷新血条 |
| FormChanged | 初始化和切换完成后更新形态名称、UI、特效 |
| Defeated | 最后一个形态死亡时触发一次 |

Inspector 中另有 `On Form Changed`、`On Damaged`、`On Defeated` 三个 UnityEvent，可拖入音效或特效回调。

```csharp
void Bind(BossActor boss)
{
    boss.HealthChanged += RefreshHealth;
    RefreshHealth(boss); // 订阅发生在初始化之后时，主动刷新一次
}

void RefreshHealth(BossActor boss)
{
    healthSlider.maxValue = boss.MaxHealth;
    healthSlider.value = boss.Health;
    formLabel.text = $"形态 {boss.FormIndex + 1}/{boss.FormCount}";
}

// UI 销毁、换绑或回收时，执行 boss.HealthChanged -= RefreshHealth。
```

## 专属关卡的实际接入（2026-12-06）

四关已分别配置真实形态：黑影怪 1、试卷长龙 2、路牌巨人 2、旋风 3。配置位于 `Assets/Resources/Boss/Campaign/`，由 JourneyDemonSettings 引用；X 攻击、BossChunk 无限循环、最后形态胜利退场与自动过场已经接通。中旋风采用用户提供的静态图，尚缺独立动画。完整说明与新专项回归入口见 [Boss专属关卡与过场流程](Boss专属关卡与过场流程.md)。旧“通过终点进度自动解决心魔”的测试假设不再适用于已配置 BossDefinition 的关卡。

## 配置验证与测试

1. 执行 Unity 菜单 **浮生六阶 → Boss → 验证形态切换**，自动验证单、双、三形态的血量、动画覆盖、变身无敌、暂停、重置和根节点隔离。
2. 运行场景，在生成的 `UniversalBoss` 对象上查看 `BossActor` Inspector，可看到当前形态、血量、状态，并点击“测试受伤 10 点”。正式关卡中的按钮也遵守出场、暂停和退场保护。
3. `Tests/BossHealthStateTests.cs` 提供纯逻辑回归测试，包括大伤害溢出、重复伤害、非法血量和不能跳过形态等情况。
4. `Tools/Validate-Journey.ps1` 检查项目脚本编译和现有旅程逻辑。
5. `BossRuntimeValidation.Run` 是隔离批处理工程专用的运行验证入口（`-batchmode -executeMethod BossRuntimeValidation.Run`，不加 `-quit`），实际进入关卡验证公用预制体生成、暂停保护、三形态切换和最终结算；请勿在正在编辑的工作工程中启动另一份 Unity 执行此入口。

本次验证结果：纯血量测试 49 项断言通过；项目现有旅程逻辑 77,976 项断言通过；Unity 单／双／三形态资源验证和实际关卡三形态结算验证均通过。

使用同一个 BossDefinition 的多个实例会读同一份配置资源，但维护各自的运行状态。运行时不要修改配置资源中的 forms 数组或动画引用；需要换 Boss 时重新调用 Initialize。

> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# Boss 动画目录使用指引

Boss 逐帧素材统一放在 `Assets/Sprite/Boss动画/`，按时期、Boss、形态和动作分类。每个动作目录保留原 PNG、AnimationClip 和旧 AnimatorController，文件名不改；图片、动画与 metadata 字节不改，GUID 保持不变。

| 时期 | Boss | 动作分类 |
| --- | --- | --- |
| 童年期 | 黑影怪 | 待机、扑袭 |
| 少年期 | 试卷龙 | 小龙／大龙的待机、哈气攻击；大龙另有仰天长笑预告 |
| 青年期 | 路牌巨人 | 普通形态／暴走形态的待机；共用攻击／列车 |
| 中年期 | 时间旋风 | 小旋风／大旋风的待机旋转 |

## 在 Unity 中编辑

1. Project 进入 `Assets/Sprite/Boss动画`，展开相应时期、形态和动作。
2. `.png` 是帧图，`.anim` 是动画片段；在 Animation 窗口打开片段可直接调帧顺序与时间。
3. 正式关卡使用 `Assets/Resources/Boss/Campaign` 中的 BossDefinition，修改对应 Forms → Animations 插槽即可换动作。无需重新生成 Boss 预制体。
4. 通用控制器仍在 `Assets/Animations/Boss/UniversalBoss.controller`。动作目录保留的旧控制器用于原资源预览，不替换正式公用控制器。
5. 黑影怪扑袭的原片段仍保留原绑定路径；正式战斗用的重绑定版本仍在 `Assets/Animations/Boss/Campaign/GhostPounceCombat.anim`，不要互换。
6. 中旋风循环位于 `中年期/时间旋风/中旋风/待机/idle.anim`。中旋风本体和大旋风技能召唤的中旋风共用该片段。原静态图 `Assets/Art/Boss/MediumWhirlwind.png` 用作中旋风血条头像。

## 旧目录对照

旧目录均原位于 `Assets/Sprite/`；新目录均相对于 `Assets/Sprite/Boss动画/`。

| 原目录 | 新目录 |
| --- | --- |
| `童年期Boss/Pounce` | `童年期/黑影怪/扑袭` |
| `童年期Boss` | `童年期/黑影怪/待机` |
| `少年期Boss动画` | `少年期/试卷龙/小龙/待机` |
| `小龙哈气_帧图片` | `少年期/试卷龙/小龙/哈气攻击` |
| `少年期Boss动画2` | `少年期/试卷龙/大龙/待机` |
| `大龙哈气_帧图片` | `少年期/试卷龙/大龙/哈气攻击` |
| `大龙仰天长笑_帧图片` | `少年期/试卷龙/大龙/仰天长笑预告` |
| `青年期Boss 1` | `青年期/路牌巨人/普通形态/待机` |
| `青年期Boss_暴走1` | `青年期/路牌巨人/暴走形态/待机` |
| `青年期boss1_列车` | `青年期/路牌巨人/共用攻击/列车` |
| `龙卷风_帧图片` | `中年期/时间旋风/小旋风/待机` |
| `大龙卷风` | `中年期/时间旋风/大旋风/待机` |

本次是目录整理，不重建预制体、不改变 Boss 血量、攻击、动画内容或关卡配置。编辑器黑影怪工具、示例 Boss 创建工具及 BossArena 配置工具的硬编码路径已同步更新。

`Tools/Organize-BossAnimations.py` 默认只预览，显式 `--apply` 才迁移；已整理后拒绝重复覆盖。哈希清单与迁移报告在 `outputs/boss-animation-organization`。日常直接在 Unity 编辑资产，不重复运行迁移工具。

验收通过：314 个文件及 metadata 的 SHA-256 与迁移前一致；隔离 Unity 成功导入 151 个资产，检查 13 个动画片段、12 个控制器、147 个非空帧引用和 7 份 Boss 配置，全部原 GUID 在新路径正确解析。报告为同目录的 `unity-validation.txt`。

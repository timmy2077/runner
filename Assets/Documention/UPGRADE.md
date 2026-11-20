# 浮生六阶当前版本

打开 `Assets/Scenes/GameStart.unity` 运行。正式人生从幼年开始，无旅程模式选择、续档与检查点重试。全部存档已取消，闪卡收藏和音量也只在本次运行内有效，重启清空，旧存档不读取。

- Unity 菜单：**浮生六阶 → 配置与测试台**，运行时 **F8**。
- [配置与测试手册](配置与测试手册.md)：时期、Boss、Chunk、素材交接、测试步骤。
- [逐脚本功能与配置位置](SCRIPT_INDEX.md)。
- [走向与闪卡配置](走向与闪卡配置.md)：12 方向插槽及样例美术范围。

六关场景配合 Chunk 预制体流式加载，全部目录走完一次，总距离由 Chunk Spawner 的有效片段数、Appearance Count 和 Spawn Distance 决定，HUD 显示米数；预制体地形完整保留。独立普通障碍与 Boss 按跑道判定。四期暂用幽灵并喷射水弹，跑过挑战区后退场，无血条/击杀。装备与旧物品数据已移除。

验证命令：`Tools/Validate-Journey.ps1`、`Tools/Audit-ProjectScripts.ps1`、`Tools/Run-JourneySmoke.ps1 -RenderScreenshots`。结果在 `Logs/JourneyValidation`。

旧文档中的攻击心魔、死亡同行、检查点恢复、标准/短篇及只记录不生效的事件属于历史版本，以当前手册为准。

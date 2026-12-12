> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# 跨电脑 URP 依赖与粉色材质

## 已发现的问题

仓库的 `Packages/manifest.json` 和 `Packages/packages-lock.json` 将 URP 声明为 `14.2.0-t1`，但本机解析后的 URP、Core RP、Shader Graph 实际为 `14.0.12`。本机 Unity 2022.3.62f1 的包目录与编辑器包清单也使用 `14.0.12`。对官方包源的 `14.2.0-t1` 查询返回 HTTP 404。

这导致已有包缓存的机器能工作，而其他电脑首次导入时可能无法还原同一套渲染包。Sprite-Lit-Default／Sprite-Unlit-Default 默认材质位于 URP 包，包未解析或 Shader 编译失败时会连带出现 Material Missing、脚本类型缺失和粉色渲染。用户已确认另一台机器使用 `2022.3.62f1c1`（中国版），本机为 `2022.3.62f1`；中国版的实际导入与包兼容性仍需要该设备复验，不能只凭版本号断定所有错误原因。

错误版本号在旧提交中已经存在；上次提交没有修改这两份包声明。`f330102` 到 `b478d08` 的材质文件变动只有 WarningShadow 材质及其 meta 的等内容移动，并未批量删除材质。旧版在另一台电脑能打开，仍需要结合该电脑实际编辑器版本和最前面的错误判断；不能把所有错误都当成同一个原因。

## 本次修复

将两份包配置里的 URP 版本统一为 `14.0.12`，保留 Core RP／Shader Graph 配套版本和现有 2D Renderer、Render Pipeline Asset、材质 GUID。Unity 的 universal-config 仍按编辑器内置包清单解析，不将其版本强行改成与 URP 相同的数字。

不上传 `Library`、不手动将所有材质换成其他 Shader，也不批量升级／转换材质。材质引用审计在当前源码及已解析包中未发现 Renderer 的材质 GUID 悬空；无缓存验证另行记录。

## 另一台电脑恢复步骤

1. 保存并关闭 Unity，更新到包含本修复的提交。
2. 优先使用项目 `ProjectSettings/ProjectVersion.txt` 对应的 **Unity 2022.3.62f1** 打开项目；另一台已安装的 `2022.3.62f1c1` 可先尝试修复后的包配置，若仍失败需保留最前面的报错再核查，不强行升级或转换材质。不要直接用 Unity 6 另存升级。
3. 等待 Package Manager 完成依赖解析与导入。检查 Universal RP 为 `14.0.12`，Core RP 和 Shader Graph 也为 `14.0.12`。
4. 如果项目曾在缺包状态导入且仍保留旧错误，关闭 Unity，将该项目的 `Library` 目录重命名为 `Library.before-urp-fix`，再重新打开；不要删除或改动 Assets／Packages／ProjectSettings。
5. 若 Package Manager 下载失败，先解决包源网络访问；若仍有编译错误，提供 Console 最前面的错误原文及 Unity 版本，先处理第一处错误，后续数百条可能是连锁报错。

Graphics Settings 应继续引用 `Assets/Settings/UniversalRP.asset`，其中 Renderer Data List 引用 `Assets/Settings/Renderer2D.asset`。不需要手工重新给每个角色、障碍物拖材质。

## 验证方式

`Tools/Test-RenderPortability.ps1` 从 Git HEAD 的 Assets／Packages／ProjectSettings 创建新的 `RenderPortabilityQA`，仅替换本次修复的包声明，不复制项目 Library 或 PackageCache；与其他任务正在编辑的角色卡资源隔离。仍使用本机已安装的 Unity 与系统共享包缓存，因此不能等同于另一台设备或完全离线系统。

`Tools/Validate-RenderPortability.cs` 检查已解析 URP 版本、项目编译、2D Renderer、Sprite Shader、项目材质、预制体及 Build Settings 中场景的 Renderer 材质引用。报告与导入日志位于 `outputs/render-portability/`。只有报告 PASS 才表示这些检查通过；手机和另一台电脑需要实际重新导入确认。

2026-12-08 本机 Unity 2022.3.62f1 的新工程验证已 PASS：URP 解析为 14.0.12，项目编译通过，检查 398 个 Renderer、458 处材质使用，未发现材质／Shader 引用丢失。初次导入中的验证辅助脚本发生 PackageInfo 类型歧义，显式限定命名空间后继续完成检查；项目运行脚本未发生同类错误。未安装或测试 2022.3.62f1c1，也未验证另一台电脑的网络、共享缓存或设备渲染。

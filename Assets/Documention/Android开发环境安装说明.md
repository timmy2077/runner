# Android 开发环境安装说明

更新日期：2026-12-07。

## 当前安装位置

按用户最终要求，组件使用 Unity 默认位置，不使用 E 盘外部工具路径，也没有建立目录链接。

编辑器：`C:\Program Files\Unity 2022.3.62f1\Editor\Unity.exe`。

以下相对目录均位于 `C:\Program Files\Unity 2022.3.62f1\Editor\Data\PlaybackEngines\AndroidPlayer`：

| 组件 | 目录 | 版本 |
| --- | --- | --- |
| Android Build Support | 当前目录 | 2022.3.62f1，修订 4af31df58517 |
| OpenJDK | `OpenJDK` | 11.0.14.1+1 |
| Android NDK | `NDK` | r23b / 23.1.7779620 |
| Android SDK | `SDK` | Platforms 33、34、35 |
| SDK Build Tools | `SDK\build-tools\34.0.0` | 34.0.0 |
| SDK Platform Tools | `SDK\platform-tools` | 32.0.0 |
| SDK Command-line Tools | `SDK\cmdline-tools\6.0` | Unity 官方组件清单指定的包 |
| Gradle | `Tools\gradle` | 7.5.1 |

安装包取自 Unity 该版本官方发布清单以及 Google 官方 Android 仓库。Android Build Support 通过官方 MD5 和 Unity 发布者签名校验；带官方摘要的命令行工具通过 SHA384 校验，所有工具 ZIP 均通过完整解压测试。SDK 许可证已完成配置。

## Unity 中的配置

打开 `Edit > Preferences > External Tools`，Android 下的 JDK、SDK、NDK、Gradle 均使用 `Installed with Unity (recommended)`。路径应指向上表中的 C 盘内置目录。

这些选项属于当前 Windows 用户的 Unity 编辑器首选项，不是项目资源；其他电脑需要自行安装对应版本。其他 Unity 版本选择内置工具时使用各自的编辑器目录，本次没有修改 2022.3.62f3 的安装文件。

## 已完成验证

- 独立 Unity 测试工程中 `BuildPipeline.IsBuildTargetSupported(Android)` 返回 `True`。
- Unity API 读取 SDK、NDK、JDK、Gradle 路径，均为上述默认 C 盘目录。
- Java、ADB、Gradle 实际运行成功，NDK 版本文件符合 r23b。
- SDK Manager 正确列出 Build Tools 34.0.0、Platform Tools 32.0.0 和 Android 33/34/35；许可证检查成功。

本次没有切换正式项目平台、修改场景或执行 APK 打包。后续在 `File > Build Settings` 选择 Android，再点击 `Switch Platform`；首次切换可能需要重新导入资源。首次打包仍可能需要联网下载 Gradle/Maven 依赖。

本地验证报告位于 `outputs/android-install-validation.txt`、`outputs/android-sdk-packages.txt`、`outputs/android-gradle-version.txt`。这些是本机验证产物，不作为运行时资产。

## 移动端操作

游戏触控操作配置见 [GameHUD移动端操作说明](GameHUD移动端操作说明.md)，横屏与安全区配置见 [横屏手机适配说明](横屏手机适配说明.md)。编辑器支持安装完成不等于游戏已完成真机测试，APK 构建及设备检查需另行进行。

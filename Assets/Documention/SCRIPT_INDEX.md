# 浮生六阶脚本功能与配置索引

## 2026-12-08 跨电脑 URP 依赖恢复

仓库 URP 声明为 `14.2.0-t1`，实际缓存与 Unity 2022.3.62f1 使用 `14.0.12`，跨电脑缺包时会连带材质／Shader 缺失。现统一 manifest 和 lock 中的 URP 版本为 `14.0.12`，保留材质 GUID、2D Renderer 与现有视觉配置。另一台编辑器为中国版 `2022.3.62f1c1`，需要该机实际重新导入确认。说明及恢复步骤见 [跨电脑URP依赖与粉色材质排查](跨电脑URP依赖与粉色材质排查.md)。

| 工具／配置 | 用途 |
| --- | --- |
| `Packages/manifest.json`、`packages-lock.json` | 统一 URP 包声明为实际使用的 14.0.12，避免依赖旧项目缓存。 |
| `Tools/Prepare-RenderPortability.py` | 仅从 Git HEAD 导出源码，加本次包修复，使用长路径安全解压，拒绝覆盖已有验证工程。 |
| `Tools/Test-RenderPortability.ps1` | 启动不复制项目 Library／PackageCache 的新导入验证；参数 PythonPath 指定 Python 3。 |
| `Tools/Validate-RenderPortability.cs` | 检查编译、URP 版本、2D Renderer、Sprite Shader、材质及预制体／构建场景的 Renderer 引用，报告在 outputs/render-portability。 |

## 2026-12-07 滑铲障碍前后分层

将用户的乒乓球桌、足球训练门顶层／底层切图接到现有 4 个 Near／Far 预制体。复用 `JourneyPassageLayers.cs`，Background 在角色后方，Foreground 同道遮挡、异道退后；保留原碰撞和预制体 GUID。`Tools/Align-SlideObstacleLayers.py` 只做配准，`Configure-SlideObstacleLayers.py` 备份后显式迁移并同步活动 QA；`Test-SlideObstacleLayers.ps1`／`Validate-SlideObstacleLayers.cs` 在隔离工程验证遮挡与净空。编辑入口、文件位置和检查边界见 [滑铲障碍前后分层说明](滑铲障碍前后分层说明.md)。

## 2026-12-07 少年期校园坑洞与移动物件补充

井口修订：去掉井盖、补完整洞口，保留原图片路径、662×223 画布与 GUID；两份工程及图片包同步。显式修订脚本与历史备份在 `outputs/adolescence-campus-supplement/no-lid/`，修订哈希见 `revision.json`；已安装后禁止重新执行初版切图，以免覆盖后续编辑。

`Tools/Prepare-AdolescenceCampusSupplement.py` 为同一少年期任务追加 4 个校园坑洞和 4 个车辆／移动物件的透明 Sprite，显式准备提示词、检查切图、制作总览／ZIP，再定向安装至正式及活动 QA 工程。只增加缺失文件，已有目标或安装记录时拒绝覆盖；不添加移动逻辑或坑洞碰撞。清单与用途见 [少年期坑洞与移动物件补充说明](少年期坑洞与移动物件补充说明.md)。

## 2026-12-07 少年期障碍素材 20 种

新增 `Assets/Art/Obstacles/Adolescence/` 的 20 张独立透明 Sprite：12 个普通障碍、4 个滑铲障碍、4 个平台，并同步新素材到活动 StageMapCleanupQA。`Tools/Prepare-AdolescenceObstacleSet.py` 显式准备提示词、切图、检查透明边界与尺寸、首次安装和生成总览／ZIP；拒绝覆盖已有目录，不在编辑器或游戏运行时自动执行。使用清单及导入设置见 [少年期障碍素材20种说明](少年期障碍素材20种说明.md)。

## 2026-12-07 操作教学与功能解锁

F8 调试补充：`JourneyDebugTools.cs` 增加“跳过教学／恢复教学限制”开关；`JourneyControlTutorial.DebugBypassActive` 仅在编辑器或 Development Build 放行测试输入，直接选关默认放行。跳过时关闭并阻止教学，不修改真实解锁记录；普通新游戏仍保留教学限制。专项集成检查包含实际 F8 按钮及恢复限制路径。

2026-12-07 素材清理补充：`Tools/Sync-ObstacleDeletions.py` 按用户 QA 删除清单显式清理正式工程的 51 张旧图片、两份工程中 22 个无引用的失效预制体，以及童年 Chunk01 中三个失效障碍子树；先备份，核对路径与引用，保留新隧道分层图片，不自动运行。清单、哈希与恢复步骤见 [障碍素材删除同步记录](障碍素材删除同步记录.md)。

| 脚本／工具 | 用途 |
| --- | --- |
| `JourneyControlTutorial.cs` | 四项基础操作、当次人生解锁查询和统一输入许可。 |
| `JourneyControlTutorialView.cs` | 绑定用户 GameHUD 教学节点，控制遮罩、箭头、描述和按钮显隐；提供手动触发、取消、完成事件，不重建布局。 |
| `JourneyRunState.cs`、`LifeJourneySession.cs` | 记录当次人生解锁，本关重试保留，新人生重置。 |
| `PlayerController.cs`、`JourneyUI.cs` | 统一限制按钮／键盘／手势入口，实际执行动作时完成教学；公开手动触发接口。 |
| `Tools/Configure-ControlTutorial.py` | 显式迁移用户 TouchControls 子树和箭头，保留其他 HUD 和点击音，绑定两份预制体。 |
| `Tools/Validate-ControlTutorial.cs`、`Tools/Test-ControlTutorial.ps1` | 隔离真实玩家物理、HUD 按钮与手势集成检查，不覆盖用户活动工程。 |

配置与后续触发接口见 [操作教学与功能解锁说明](操作教学与功能解锁说明.md)。

## 2026-12-07 GameHUD 移动端操作

实际 HUD 新增右下角水平排列的 JumpButton／SlideButton，使用暖赭金哑光、白色外沿的透明图片；左半屏上滑远道、下滑近道，保留键盘。配置与真机／编辑器测试入口见 [GameHUD移动端操作说明](GameHUD移动端操作说明.md)。

| 脚本／资产 | 用途 |
| --- | --- |
| `JourneyMobileControls.cs` | 非遮挡式左屏手势，按 fingerId 跟踪多指、滑距／方向／时长过滤、每次起手一次换道、UI 命中排除，暂停／后台／焦点丢失重置。只调用现有 SetLane，不修改可编辑布局。 |
| `JourneyUI.cs` | 为标准 Button 的 Slide action 补接 RequestSlide；Jump 复用已有 RequestJump。显示条件沿用移动端／Show Touch Controls 与时期能力。 |
| `JourneyMobileControlsTools.cs` | 显式首次补建 HUD 缺失分支及 Jump／Slide 绑定；已有控件时停止，支持在当前 GameHUD Prefab Stage 添加并保留用户编辑。 |
| `Resources/JourneyUI/MobileControls/` | 两张 512 × 512 透明按钮 Sprite，无 mipmap、无压缩。 |
| `Tools/Validate-MobileControls.cs` | 隔离 Unity 验证实际 HUD、按钮、手势、UI 排除、暂停恢复和可编辑位置保留；输出 `outputs/runner-mobile-controls/`。 |
| `Tools/Install-MobileControls.py` | 验证通过后核对正式 HUD 源哈希，只合入新分支与两个动作引用；保留其他原有序列化块。已有安装标记时拒绝重跑。 |

## 2026-12-07 六时期全部地图阴影

复用现有 `ChunkLaneLines.cs`，无需新增运行时脚本。六时期全部 25 个实际地图／备用背景均配置各自近／远道阴影，新增 10 张裁透明边的 Sprite、更新原本缺少阴影的 24 个预制体。原童年 Chunk01 和全部地图原图保留；配置方式、各时期边界与 Inspector 调整入口见 [六时期地图配置指引](六时期地图配置指引.md)。

| 工具 | 用途 |
| --- | --- |
| `Tools/Extend-StageLaneShadows.py` | 按各时期实际地面制作近／远道透明遮罩，默认只生成预览和清单；显式 `--install` 添加缺失 Sprite、阴影子节点、切换组件和引用。逐块校验无关序列化内容及 meta 保留；现有控制器跳过，已安装时拒绝重跑覆盖。依赖 Pillow、NumPy，不发起生图请求。 |
| `Tools/Validate-AllStageLaneShadows.cs` | 仅在隔离 StageMapCleanupQA 验证 25 个预制体的实际导入、对应时期／跑道、父子关系、地图边界、换道与池复用、不改手调外观，输出 12 张代表状态渲染。结果与备份在 `outputs/all-stage-lane-shadows/`。 |

## 2026-12-07 童年跑道轮廓阴影

本次补查确认 Unity 中打开的未保存 `Chunk01*` 仍保留旧矩形。已先保存并备份用户修改，再定点合并八个阴影相关块；其余 87 个原块保留。编辑副本同步记录在 `outputs/childhood-lane-contours/prefab-stage-sync/`，没有新增正式运行时代码；外部修改后需检查实际打开的预制体层级是否已重载。

`ChunkLaneLines.cs` 为第二块地图增加 `additionalLine1`／`additionalLine2` 可编辑引用数组，同步原有两条阴影显隐；`OnEnable` 重置跑道缓存，保证片段复用后重新同步。不修改运行时外观或布局。童年 Chunk01 的四张阴影分别挂在两张 StageMap 下，以裁过空白的透明 Sprite 贴合泥土边缘；具体层级、颜色与编辑方式见 [六时期地图配置指引](六时期地图配置指引.md)。

| 工具 | 功能 |
| --- | --- |
| `Tools/Prepare-ChildhoodLaneShadows.py` | 从当前童年地图提取连续泥土轮廓，避开草叶与花朵，输出近／远道透明贴图及预览；显式 `--install` 核对源哈希后首次安装并定点修改四个阴影的层级／引用。保留其他资产与原组件身份，已有结果时停止；依赖 Pillow、NumPy，无生图请求。 |
| `Tools/Validate-ChildhoodLaneShadows.cs` | 在隔离 StageMapCleanupQA 验证实际 Unity 导入尺寸／PPU、父子关系、无间隙无重叠的地图边界、换道和复用显隐逻辑，渲染两种状态与拼接。不生成或覆盖正式资产。输出在 `outputs/childhood-lane-contours/`。 |

## 2026-12-07 跑道阴影直角贴边与草地质感（历史，阴影已改用上述轮廓贴图）

`Childhood/Chunk01.prefab` 的 Line1／Line2 换为独立 `LaneShadowRect.png`，去掉设置按钮底图带来的圆角和透明留边。中心 X=8.36、宽度=33.44，精确贴齐两块背景的左右边界；保持实际厚度、Y、颜色及 `ChunkLaneLines.cs` 换道逻辑。配置、备份与静态验证见 [六时期地图配置指引](六时期地图配置指引.md)及 `outputs/chunk-lane-lines-square/`。未新增运行时脚本。

`Tools/Match-ChildhoodGrass.py` 将现有 OldAge.png 的柔和草地笔触合成到 Childhood.png 三条草带，保持其他景物、透明度、尺寸、meta 和 GUID。默认输出预览与备份，显式 `--apply` 核对源哈希后安装，拒绝覆盖已安装结果或后续改动；依赖 Pillow、NumPy，不发起生图请求。输出在 `outputs/childhood-oldage-grass/`。

## 2026-12-07 跑道阴影线越界修正（历史）

`Childhood/Chunk01.prefab` 的 Line1／Line2 已仅修改中心 X 与 X 缩放，横向边界限制在两块 StageMap 总宽之内，不再遮盖相邻片段。`ChunkLaneLines.cs` 换道切换逻辑未改，无新增脚本；数值检查与原件备份在 `outputs/chunk-lane-lines-bounds/`，具体配置见 [六时期地图配置指引](六时期地图配置指引.md)。

## 2026-12-07 童年上方草地补细节（历史，已换用上面的老年草地质感）

`Tools/Detail-ChildhoodUpperGrass.py` 从既有中间草缝提取笔触、草叶色块和小花，翻转并羽化合成到上方草地边缘，使草尖伸入跑道。仅输出到 `outputs/childhood-upper-grass/`，保留原图备份；核对尺寸、修改范围、左右循环边缘像素与哈希，不自动覆盖正式资源。依赖 Pillow、NumPy。本次成品已原位替换 Childhood.png，meta 和引用保留，无新增 Unity 脚本；说明见 [六时期地图配置指引](六时期地图配置指引.md)。

## 2026-12-06 Boss 专属循环与胜利退场

实际配置和资源缺项见 [Boss专属关卡与过场流程](Boss专属关卡与过场流程.md)。四关分别绑定黑影怪、大小试卷龙、正常／暴走路牌巨人、小中大旋风，X 攻击扣血，最后形态击败后才通关。

| 脚本／工具 | 功能与配置 |
| --- | --- |
| [JourneyBossWarningView.cs](../Script/Runtime/UI/JourneyBossWarningView.cs) | 新增预警控制器；显示已有 BossWarningPanel，暂停／非游戏状态隐藏 Canvas，不生成布局或覆盖图片属性。JourneyUIPrefabs 增加 Boss Warning 资产引用。 |
| `ChunkSpawner.cs` / `JourneyChunkSpawnerEditor.cs` | 增加独立 Boss Chunk 与 Boss Warning Seconds；从普通目录分离终区，Inspector 说明配置方式。 |
| `LifeCourseGenerator.cs` | 在普通终点后按专属片段实际边缘无限拼接并回收；Boss 存活期间进度最多 99%，支持专属片段名称与调试跳转，不重建源预制体。 |
| `JourneyEncounterDirector.cs` / `JourneyBossController.cs` / `JourneyDemonSettings.cs` | 进入 BossChunk 才预警，计时后屏幕右侧外入场、右侧视口范围摆动；BossDefinition 绑定分形态血量与动作，最终死亡清理攻击并触发退场。旧无 BossDefinition 的普通跑图挑战保留兼容。 |
| `BossPresentation.cs` | 使用 Sprite 紧密网格边界补偿透明留白，使各 Boss 的显示高度和中心一致；原动画、玩法根节点保持独立。 |
| `PlayerController.cs` / `LifeStage.cs` | 恢复 X／TryAttack 伤害接口与冷却；入场、暂停、变身保护；胜利自动退场，临时禁用重力与实体阻挡，按原速度跑出右侧。Controls 文案加入 X。 |
| `CameraFollow.cs` / `LifeJourneySession.cs` | 胜利时锁镜头、等待完整人物离屏再 CompleteStage；普通时期进入自动过场，老年完成进入 Ending；调试回跳恢复镜头和角色物理状态。 |
| `JourneyUI.cs` / `JourneyUIPrefabs.cs` / `LifeJourneySettings.cs` | 绑定可编辑预警、StageTransition 自动继续；老年复用 StageIntroduction 播放结局，Ending Title／Text 在配置资产编辑。 |
| `JourneyDemonPatterns.cs` / `JourneyDemonAttack.cs` | 保留单跑道危险预告；仅黑影怪喷水，其他时期危险外观采用当前 Boss 形态。 |
| `JourneyDebugTools.cs` | “进入 Boss 区域”依据专属 BossChunk 起点传送。 |
| `Tools/Configure-BossArena.cs` | 仅显式隔离配置四关形态／动画、三份缺失 BossChunk、现有童年 BossChunk 缺失地面、预警预制体、过场控制器及引用；现有战斗定义和预警不重建。 |
| `Tools/Validate-BossArena.cs` / `Tools/Test-BossArena.ps1` | 隔离 Unity Play Mode 验证四关预警、入场、循环、X／暂停／变身、多形态胜利、离屏门槛、自动切关和老年结局实际文字显示；输出 outputs/boss-arena。 |
| `Tools/Apply-BossArena.py` | 检查验证标记、源哈希、GUID，备份并安装指定资产；场景只改 ChunkSpawner，HUD 只改 BossPortraits；不覆盖其他手动编辑。 |

中旋风采用用户提供中龙.png 的静态图，尚缺独立序列；小／大旋风攻击复用旋转循环。原始素材与动画均保留。

## 2026-12-06 童年九种障碍图片

`Tools/Prepare-ChildhoodObstacleSet.py` 将用户选择 gpt-image-2.5-flare 生成的九宫格按实际尺寸拆为书包、课桌、跳绳、足球、秋千、低单杠、水洼、小猫和树根九张独立透明 Sprite，裁边、清理 Alpha 并新增独立导入设置；已有同名资产则停止，不覆盖现有关卡和预制体。原图、提示词、处理记录、预览和 ZIP 位于 outputs/childhood-obstacle-set。使用说明见 [童年障碍九件套素材说明](童年障碍九件套素材说明.md)。


## 2026-12-06 中年工人、童年青蛙与青年西装动画

在 `Assets/Sprite/角色动画` 对应时期的各动作下新增“工人形态”“青蛙形态”“西装形态”，分别 48／54／58 张透明 PNG，9／10／10 个动画片段及各自独立控制器。复用普通形态的可见外框、画布、脚底、PPU、Pivot、关键帧时间、状态与参数；工人沿用中年原有动作种类，无滑铲。新增纯视觉预览预制体；原 Player、走向与普通形态绑定保持用户配置。

新增 `CharacterFormDefinitions.json`、`Prepare-CharacterForms.py`、`Generate-CharacterForms.ps1`、`Build-CharacterForms.py`、`Test-CharacterForms.ps1`／`Validate-CharacterForms.cs`、`Install-ValidatedCharacterForms.py`；复用 `Image-PngMime.mjs`。作用及配置见 [角色换装动画使用指引](角色换装动画使用指引.md)。Unity 验收通过：160 张 PNG 导入与透明抗锯齿、29 段动画的 189 个区间采样、控制器和预制体引用；安装后 390 个原资产／meta 哈希一致。生成原图、GIF、尺寸／GUID 对照、原文件基线和验收记录在 `outputs/character-forms`，工具均显式运行，不自动覆盖已有资产。

## 2026-12-06 少年学生形态与角色动画目录

六时期 `Assets/Sprite/角色动画` 按“动作／普通形态”分类，保留所有原文件与 meta 的内容及 GUID；少年新增各动作的“学生形态”，共 57 张透明帧、10 个 AnimationClip 与 `BoyStudentLocomotion.controller`，匹配每张原帧的画布、角色外框、PPU 与 Pivot，沿用原时序与参数。纯视觉预览预制体为 `少年动画/预制体/学生形态/BoyStudentVisual.prefab`。普通游戏绑定保留，学生形态可独立配置。

目录变动同步 `BoyActionsValidation`、`BoyJumpValidation`、`JourneyCharacterClarityValidation`、`JourneyCollectionBookBuilder` 与 `Build-EventChoiceArt.py` 中的显式路径；默认 `Resources/JourneyArt/BoyLocomotion` 入口保持可用。一次性整理、生成、抠图对齐与隔离验证工具分别为 `Organize-CharacterForms.py`、`Generate-StudentAnimations.ps1`、`Image-PngMime.mjs`、`Build-StudentAnimations.py`、`Test-StudentAnimations.ps1`／`Validate-StudentAnimations.cs`。Unity 验收通过：57 张帧导入、65 个关键帧区间采样及控制器／默认 Resources 加载，安装后再次核对 10 段时序与 686 个原文件哈希。使用说明见 [学生形态动画与目录使用指引](学生形态动画与目录使用指引.md)，GIF、尺寸对照和检查记录在 `outputs/student-form-animation`。

## 2026-12-06 抉择结束取消倒计时

`LifeJourneySession.ResumeAfterEvent()` 清除旧倒计时和按住输入，立即进入 Playing 并显示 HUD，不触发倒计时界面与音效；普通暂停的 `Resume()` 仍保留三秒倒计时。`LifeEventDirector.Continue/ClosePreview` 调用无参数入口，正式抉择保留选择记录、走向效果及恢复保护；暂停中预览结束仍返回暂停。`LifeEventSettings`、配置资产和 `LifeEventTools` 移除过时的 `resumeCountdownSeconds` 字段；`JourneyDebugTools`、`JourneyValidation`、`BossRuntimeValidation` 同步接口。无需修改 UI 预制体。

`Tools/Test-EventResume.ps1` / `Validate-EventResume.cs` 在隔离 Unity Play Mode 中覆盖四时期的 12 个正式事件、真实卡片与确认／继续按钮、立即恢复与保护、两种预览返回以及普通暂停倒计时。报告：`outputs/event-resume/validation.txt`。用法见 [横屏三选一卡片界面说明](横屏三选一卡片界面说明.md)。

## 2026-12-06 仅保留当前六时期地图

`Assets/Prefabs/StageMaps/` 的 16 个关卡片段已从变体转为独立预制体，保留原 GUID、组件序列化参数、地形／障碍碰撞、片段边界、难度目录、关卡总距离与两条跑道高度；清除 42 个已关闭的旧背景 SpriteRenderer。删除 `Assets/Prefabs/Level1～Level6` 与不在构建列表中的旧测试场景 `Assets/Scenes/0.unity`、`1.unity`，六个正式 Start 场景继续使用当前新地图。

新增 `Tools/Consolidate-StageMaps.cs/.ps1`：显式在隔离工程解除继承并逐字段比对组件、目录及距离，修正必要的对象引用后删除旧资产，再执行六时期开局与 36% 片段接缝验证。`Tools/Apply-StageMapCleanup.py` 仅在验证通过且主项目源文件与基线一致时安装指定文件，先把所有删除／覆盖项备份到 `outputs/stage-map-cleanup/Before/`，重复应用拒绝覆盖。`Tools/Validate-StageMaps.cs` 新增独立预制体／无旧目录／无缺失脚本验证；`Assets/Editor/JourneyObstacleLaneValidation.cs` 改用当前童年期 Chunk01。日常编辑入口见 [六时期地图配置指引](六时期地图配置指引.md)。历史首次安装脚本依赖已删除的旧资源，不再作为日常入口。

## 2026-12-06 心魔预警素材

新增 `Assets/Resources/JourneyUI/BossWarning/BossWarning.png` 及独立 meta：透明底单行“心魔来袭！”预警图，可直接绑定 UI Image；1577×447、Single Sprite、Full Rect、无压缩、保留 Alpha、关闭 Mip Maps。只导入素材，未新增／修改脚本或接入 Boss 预警触发。设置详见 [UI预制体编辑说明](UI预制体编辑说明.md)。

## 2026-12-06 加载页静音

加载页（LoadingPanel，切关／重开／返回菜单的约 2 秒展示期）不再播放背景音乐。`JourneyMusicSettings` 新增可编辑 `Mute During Loading`（默认开，已写入 `Assets/Audio/Resources/JourneyMusicSettings.asset`）；`JourneyMusic.Update` 在该开关开启且 `State == Loading` 时调用 `StopMusic()` 并提前返回，移除原“冻结上一首曲子”逻辑，场景激活后由 `ResolveContext()` 按目标场景选曲并交叉淡入。`StopMusic()` 同时把 `duck` 复位为 1，避免下一首曲子继承上一段的压低音量。`JourneyMusicSettingsEditor` 的 Inspector 说明同步；配置用法见 [音乐配置与使用指引](音乐配置与使用指引.md)。

## 2026-12-06 欢迎信退场、文字弹出与显示时长可调

承接上一节：点“开启这一生”后不再立刻跳界面。`JourneyWelcomeLetterView` 新增 `Exit Seconds`（默认 1）、`Exit Rise Pixels`（900）、`Button Fade Portion`（0.4），`ContinueJourney` 改为进入退场状态：按钮先淡出、信封用 SmoothStep 上移出屏，真实时间 1 秒结束才回调；退场期间忽略重复点击，禁用按钮射线。`JourneyUI.ShowIntroduction` 的正文删掉 `profile.Controls`（图二里那行操作说明是代码拼接的计算属性，预制体里没有；暂停页与开局 HUD 提示保留）。`JourneyStageIntroductionView` 新增 `Pop Text` / `Pop Seconds`（0.5）/`Pop Scale Curve`（0→1.12→1）对标题和正文做弹出；字段名 `Delay Seconds` 改为 `Display Seconds`（默认 3.5，含入场动画），可直接在 Inspector 调整图二停留时长，脚本不覆盖用户配置。`IsStageIntroductionPresenting` 继续防止会话提前闯关。未改动用户正在编辑的预制体。详见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。

## 2026-12-06 阶段介绍入场动画后再闯关

降世流程改为：取名 → 欢迎信 → 点“开启这一生” → StageIntroduction 播放入场动画 → 真实时间 2 秒 → `BeginStage()`。`LifeJourneySession.BeginBirthSequence` 的欢迎信回调改为 `BeginBirthIntroduction`，先 `UI.ShowIntroduction(Profile, BeginStage)`；Update 的“无开始按钮自动进入”加 `!UI.IsStageIntroductionPresenting` 守卫，避免抢跑。新增 `JourneyStageIntroductionView`（独立 GUID `bb08677ae6434510b63831eebfbdfc4f`）：可编辑的 Animator 状态／Clip 采样入场动画和 `Delay Seconds`（默认 2），`JourneyUI.ShowIntroduction` 增加可选完成回调并在组件缺失时首次补挂，绝不重建或覆盖预制体视觉。`JourneyUI.IsStageIntroductionPresenting` 供会话读取演出状态。文档见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。未改动用户正在编辑的 `StageIntroduction.prefab`。

## 2026-12-05 关卡终点小旗红色旗面

连接处修订：去除三角旗左侧独立白色描边，旗面直接接入旗杆；旗杆整体宽度约 12 像素、高约 132 像素，较原版细短。保持透明画布和原引用，备份及预览见 `outputs/finish-flag-joint-fix/`。

后续形状改为向右的红色三角旗，白色外沿约 5 像素；保留原旗杆像素、96×160 透明画布、GUID 和 GameHUD 引用。预览、备份及检查在 `outputs/finish-flag-triangle/`。

`Assets/Resources/JourneyUI/LevelHUD/FinishFlag.png` 旗面由棕金色改为纯色红 `#D95045`，保留抗锯齿、白色描边、旗杆、96×160 画布和透明度。实际 `GameHUD.prefab` 引用及原 GUID 不变，预览与原图备份在 `outputs/finish-flag-red/`；直接编辑 PNG 即可调整颜色，无新增运行时脚本。

## 2026-12-05 主界面设置图标白色外沿

后续配色：齿轮米色由 `#FFF6D9` 加深为 `#F0DDB7`；白色外沿、棕色圆心、透明度与尺寸保留，备份和预览见 `outputs/settings-icon-deeper-beige/`。

实际绑定的 `Assets/Resources/JourneyUI/MainMenuReference/SettingsIcon.png` 添加 6 像素纯白等宽外沿，256×256 透明画布、原米色齿轮与棕色圆心、GUID 和 MainMenu 预制体引用保留。`Tools/Outline-SettingsIcon.py` 用圆形轮廓扩展与抗锯齿添加外沿，已有输出时拒绝覆盖后续手工修改；备份、透明成品与预览在 `outputs/settings-icon-white-outline/`。日常直接编辑该 PNG，运行时不重绘、不覆盖图片。已检查原不透明像素、尺寸、透明边界与预制体绑定。

## 2026-12-05 Boss专属音乐

新增《心魔·迎面而来》：D 小调、104 BPM、约 74 秒循环，低音钢琴／大提琴／弦乐与克制鼓点。实际音频为 `Assets/Audio/JourneyMusic/09_BossEncounter.ogg`，`JourneyMusicSettings.asset` 追加 Boss 槽，Volume=0.34，默认输出约 0.124，为 Boss 提示留出空间。共九首，原八首／GUID／六时期轻声音量保留，结局继续静音。

`JourneyMusicContext` 明确原编号并追加 Boss=9，避免改变结局=8 等序列化数据。`JourneyMusic.BossPresent` 使用真实遭遇状态，入场切换战斗曲，暂停／抉择／死亡淡出保留曲目，结束恢复时期音乐；Boss 槽未配置或禁用时回退时期曲。`JourneyMusicSettingsEditor` 同步 Inspector 说明。`Build-JourneyMusic.py` 新增 `compose_boss` 及首次配置的独立 context 映射；`Add-BossMusic.py` 显式安装、备份、解码验证与第四版打包，重复运行拒绝覆盖。`Validate-JourneyAudio.cs` 扩展入场、低音量、暂停恢复、禁用槽回退及结束后无残留 Boss 曲检查；输出在 `outputs/boss-music05/` 与 `outputs/audio-integration/music-validation.txt`。使用见 [音乐配置与使用指引](音乐配置与使用指引.md)。

## 2026-12-05 关卡音乐轻声配置

八首音乐均已在 `Assets/Audio/JourneyMusic/`，`JourneyMusicSettings.asset` 绑定主界面、六时期、独立图鉴曲，结局关闭。六时期 Volume 设为 0.32／0.34／0.34／0.33／0.32／0.325，约为上一版的一半（-6 dB）；Master Volume=0.65、游戏音乐滑条默认 0.8，普通关卡实际音乐源约为 0.166～0.177，Boss 再乘 0.7。配置直接在 Inspector 编辑，脚本不强制覆盖。

本次只更新配置、制作源默认音量及说明：`Build-JourneyMusic.py` 六时期首次安装默认值同步较低音量，现有配置不会被生成工具自动重建；`JourneyMusic.cs` 沿用原有音量相乘与场景切换逻辑。音频与 GUID 保留，第三版包同步元数据及指引。引用与音量检查在 `outputs/music-levels04/verification.json`；使用见 [音乐配置与使用指引](音乐配置与使用指引.md)。

## 2026-12-05 主界面连奏与独立图鉴音乐

主界面《纸鸢与晨光》保留旋律，延长短音并以流动分解和弦替代断奏；新增图鉴《纸页间的微光》，独立降 B 大调四拍子、柔和电钢琴／颤音琴／轻弦乐。共八首，图鉴真实开关自动切换并恢复原场景音乐，结局继续静音。原六时期、97 音效与已有活动音乐 GUID 保留。

`Tools/Build-JourneyMusic.py` 的 `compose_menu`／`compose_collection` 生成两首独立配乐，`connect_phrases` 衔接旋律并合并弦乐共同音，避免同音释放切断。`Tools/Smooth-JourneyMusic.py` 是本次显式备份与替换工具，已有修订目录拒绝重复覆盖；输出 MIDI、母带、OGG、解码／断音统计、试听及第三版包。`JourneyMusicSettings` 与编辑器说明同步八首，`Validate-JourneyAudio.cs` 检查真实图鉴播放独立曲／关闭恢复、全部时期及结局静音。详见 [音乐配置与使用指引](音乐配置与使用指引.md)，检查在 `outputs/music-smooth03/`。

## 2026-12-05 主界面独立音乐与图鉴／结局无音乐（第二版历史）

主界面换成独立 F 大调三拍子《纸鸢与晨光》，六时期音频与全部活动曲目 GUID 保留。`JourneyMusicSettings.asset` 仅启用七首，图鉴／结局槽关闭并清空 Clip；`JourneyMusic.cs` 沿用已有淡出到静音逻辑，关闭图鉴后恢复菜单或时期音乐，书本等音效继续工作。`JourneyMusicSettingsEditor.cs` 与配置字段说明同步七首口径。

`Tools/Build-JourneyMusic.py` 新增 `compose_menu` 独立编曲，首次安装默认七首与两个静音槽；`Tools/Revise-JourneyMusic.py` 为本次显式迁移，备份旧资产、保留六时期与 GUID、归档旧图鉴／结局音频并更新试听与第二版包，重复运行拒绝覆盖。`Validate-JourneyAudio.cs` 已验证真实图鉴静音／关闭恢复、六时期、结局淡出，以及原 97 项音效。检查见 `outputs/music-revision02/` 与 `outputs/audio-integration/music-validation.txt`；编辑入口见 [音乐配置与使用指引](音乐配置与使用指引.md)。

## 2026-12-05 九场景音乐（第一版历史）

新增 `JourneyMusicSettings.cs`（九场景可编辑曲目表）、`JourneyMusic.cs`（两个固定音乐源、实时淡入淡出和场景判断）、`JourneyMusicSettingsEditor.cs`（配置与试听菜单）。`LifeJourneySession` 创建唯一音乐子节点；`JourneyFlashcardPanel.IsShowing`／`JourneyRouteRuntime.IsCollectionOpen` 提供图鉴状态；`JourneyAudioChannel` 同步刷新音乐滑条；`JourneyAudio.VoiceSourceCount` 将音效池与音乐源分开计数。

九首同源主旋律的无人声器乐放在 `Assets/Audio/JourneyMusic/`，实际配置为 `Assets/Audio/Resources/JourneyMusicSettings.asset`；菜单、六时期、图鉴循环，结局自然结束。音乐独立受音乐滑条控制，暂停／抉择、Boss、死亡可降低音量。`MusicSource~` 保留九个乐器分轨 MIDI、音符 JSON、WAV 母带；`MusicPreview~` 含完整试听，`Delivery~` 含音乐包。

`Tools/Build-JourneyMusic.py` 显式编曲／SoundFont 渲染和首次安装，已有成品拒绝覆盖；使用 GeneralUser GS 音色并附原许可。扩展 `Validate-JourneyAudio.cs`，在原音效验证基础上检查九个双声道引用、真实开合图鉴过渡、滑条隔离、全部六时期、暂停及结局不循环。详见 [音乐配置与使用指引](音乐配置与使用指引.md)。

## 2026-12-05 Audio完整包与运行时接入

最新 97 WAV 保留在独立 `Assets/Audio/JourneySFX/`，全部原 GUID 保留。增加 `Assets/Audio/Resources/JourneyAudioSettings.asset`，Inspector 编辑单项素材、音量、开关、间隔、并发及六时期脚步。`Preview~` 包含中文试听页，`Delivery~` 保留第五版素材 ZIP，Unity 忽略试听／备份。两秒 Boss 蓄力不循环、不改速，环境草案默认关闭。

新增 `JourneyAudioSettings.cs`（配置结构）、`JourneyAudio.cs`（唯一音源池、音量／暂停／清理）、`JourneyPlayerFoley.cs`（脚步／落地／冲刺）、`JourneyAudioSettingsEditor.cs`（菜单、搜索和 Inspector）。`LifeJourneySession` 创建服务；角色、Boss／水弹、抉择／走向、UI、欢迎信、图鉴书本和 3D 卡片在原有事件入口触发；`JourneyAudioChannel` 避免对新池重复乘音量。未改 UI 外观／布局，未加存档。

`Tools/Configure-JourneyAudio.py` 显式首次安装并保留已存在配置；`Tools/Test-JourneyAudio.ps1`／`Validate-JourneyAudio.cs` 在隔离工程验证真实事件、暂停、音量、切关。入口、脚本作用与测试步骤见 [音效接入与配置](音效接入与配置.md)。早期版本“仅素材、未绑定”均为历史记录。

## 2026-12-05 蓄力音效精确裁剪

仅将 Attack_Warning.wav 截取为上一版连续长蓄力的前两秒，88200 个采样逐字节匹配，不重新合成或调整音量；更新项目、试听、串听和第五版包，保留全部 GUID 和其他 96 个音频，无新增或修改运行时脚本。备份与验证在 `outputs/game-sfx-charge-trim05/`，详见 [音效素材使用指引](音效素材使用指引.md)。


## 2026-12-05 Boss连续长蓄力音效

`Tools/Revise-BossSFX.py --continuous-charge` 显式将 Attack_Warning 改成 5 秒连续渐强上扬声，无脉冲／节拍／中途停顿；保留原 GUID、其他 96 个音频和游戏战斗配置。同步清单、试听、串听与第四版下载包，逐 50 毫秒检查连续性，原音与验证在 `outputs/game-sfx-charge-revision04/`。使用与预警时长说明见 [音效素材使用指引](音效素材使用指引.md)。


## 2026-12-05 Boss蓄力预警与击败悲鸣

`Tools/Revise-BossSFX.py` 显式替换 Attack_Warning 为 2 秒渐强上扬蓄力声、Ghost_Defeat 为约 1.965 秒下沉消散的原创合成悲鸣；同步项目、清单、试听页、串听及第三版素材包，保留另外 95 个 WAV 与全部 meta／GUID，不绑定游戏事件。原素材和技术验证见 `outputs/game-sfx-boss-revision03/`，编辑与接入说明见 [音效素材使用指引](音效素材使用指引.md)。


## 2026-12-05 图鉴纸质卡套




标题描述位置同步：以用户最新 `ChildhoodSleevePage` 为样板，四卡页和 Boss 页的右标题位置统一为 **(243,230)**，右侧描述统一为 **(246,192)**，各页文案与字体保留。用户同时调整的共享收录统计位置 **(-236.4,198)** 和深棕色 **#664B31** 原样保留；该统计节点本身供所有页复用。幼儿／老年的独立叙述页保留其排版。`Tools/Sync-CollectionPageHeadings.py` 仅显式同步这两个位置字段，共修改其他页面 8 个 RectTransform，不重排卡位、不恢复已删除文字；备份和变更清单在 `outputs/collection-page-heading-sync/`。

卡位下移与删字同步：`Tools/Sync-CollectionSlotLayout.py` 读取用户 `ChildhoodSleevePage/Card03` 的实际修改，将 22 个卡位 Y=-50、问号 `(0,18)`、卡内状态 `(0,-42)` 同步，保留各自 X；删除卡下 CollectionStatus／卡内 UnlockHint 并清空绑定，保留卡内 LockedCaption。同步将所有旧 TMP 问号换成现有 PNG Image，不在运行时重排或补字。`Validate-CardPreview3D.cs` 支持用户删除的可选文字；`Sync-CollectionBookStyle.cs` 跳过已删除提示，不补建节点。备份与记录见 `outputs/collection-slot-layout-sync/`。

未收录问号图片：22 个 `UnknownMarker` 使用标准 Image 和 `CollectionBook/UnknownQuestion.png`，保留比例与原暖金色。`Tools/Prepare-CollectionQuestionImage.py` 仅清理生成 PNG 的透明边缘、杂点并缩至 192×256；`Tools/Sync-CollectionLockedState.cs` 的显式迁移使用图片，不创建字库；`Validate-CardPreview3D.cs -collectionLockedStateSynced` 检查 Image 及图片比例。专用问号字体和对应制作脚本已删除。生成原图及预览在 `outputs/collection-question-image/`。

后续小图标／卡套尺寸修订：`Tools/Optimize-CardItemIcons.py` 将六时期独立道具图标 1024→256，更新 Max Size 并保留 GUID／透明边缘；默认仅导出，`--install` 显式安装并备份。共用图标供卡位和 3D 使用，详见 [CardSlot 卡组配置与使用指引](CardSlot卡组配置与使用指引.md)。`Tools/Sync-SleeveSize.py` 按用户童年 Card01 的 Sleeve 样板，把全部 22 个绑定卡位的卡套统一为 160×236.3，仅编辑 Size Delta；备份在 `outputs/collection-sleeve-size-sync/`。`Test-CardPreview3D.ps1 -BookLayoutOnly` 提供图鉴／3D 交互与实际渲染检查，普通模式仍保留完整 Shader 像素检查。

用户样式同步修订：`Tools/Sync-CollectionBookStyle.cs` 读取当前幼儿期手写字体／字号、同步其他时期，并统一真实卡位外层 Scale=1.2；幼儿与老年采用其他时期相同基础尺寸。保留用户统计位置及删除项，将童年复制样例绑定为真实第二卡位，原第二卡位关闭保留。配套 `Style-CollectionSleeves.ps1 -SyncCurrentStyle` 在隔离工程运行，输出 `outputs/collection-style-sync/`，不会自动安装候选。`Validate-CardPreview3D.cs` 可用 `-collectionBookStyleSynced` 检查统一尺寸、字体与绑定，并继续实际图鉴／3D 回归。

`JourneyCollectionBookView.collectionCountFormat` 是 Inspector 可编辑统计格式；`JourneyFlashcardPanel.ShowBookIndex` 仅填充图鉴类型、当前章节和实际收录数量，保留用户编辑的 TMP 样式／RectTransform。详见 [书本图鉴预制体说明](书本图鉴预制体说明.md)。

样式同步通过 `-collectionBookLayoutOnly` 验证图鉴布局、数据绑定与 3D 交互，跳过无关的三角度彩虹逐像素比较；普通完整模式保留原严格检查。本次没有更改 3D 渲染资源。

后续角贴修订：`SleeveCorner.png` 去除白色／深色描边，保留原透明轮廓，改为 `#E5CEA6` 单一纯色；共用图片替换自动同步所有角贴，无新增脚本或运行时布局逻辑。

`JourneyCollectionBookView.Slot` 新增可选 `collectionLabel`、`collectionStatus`、`lockedHint` TMP 引用；`JourneyFlashcardPanel.PopulateBook` 更新编号、收录状态与条件，`ShowBookIndex` 按实际当前时期统计。实际 `CollectionBook.prefab` 使用六个独立时期页（人物卡位 1/4/4/4/4/1）与四个 Boss 卡位；纸套、角贴和章节说明均为可编辑标准 UI。旧排版保留为关闭的 Legacy 节点。

`Tools/Style-CollectionSleeves.cs` 为显式一次性迁移，已有卡套页拒绝覆盖；配套 `.ps1` 仅在隔离工程制作并验证，输出候选预制体，不自动写回主工程。`Tools/Validate-CardPreview3D.cs` 按当前可见时期选择测试卡，补充 18 人物／4 Boss 卡位与锁定卡面整体隐藏检查，输出六时期和 Boss 图鉴截图。编辑入口与节点见 [书本图鉴预制体说明](书本图鉴预制体说明.md)。

## 2026-12-05 八项音效修订

`Tools/Revise-JourneySFX.py` 显式重做 Death、Jump（咻声）、Skill_Unlock、Attack_Warning、Ghost_Defeat、UI_Back、UI_Open、UI_Close；先核对并备份原文件，再同步 WAV、来源清单、试听页与串听。保留另外 89 个音频及全部 `.meta`／GUID，不修改或绑定游戏运行时逻辑；已有修订目录时拒绝覆盖。总试听页提供八项过滤，新增八项集中试听页；最新完整素材包为第二版。详见 [音效素材使用指引](音效素材使用指引.md)。


## 2026-12-05 音效素材第一版

新增 `Assets/Audio/JourneySFX/` 共 97 个 WAV，分类为脚步、角色、Boss／水弹、抉择／闪卡、界面、纸张／书本、时期提示与可选环境草案；64 个 CC0 源素材整理／处理，33 个原创程序合成候选，来源和许可随附。仅安装素材，不修改播放脚本、不绑定事件。`Tools/Build-JourneySFX.py` 显式选材、声音处理与合成、导出 WAV／Unity meta／中文 CSV／浏览器试听页／ZIP，验证音频可解码、格式、峰值与资产一致性；已有成品时拒绝覆盖。试听与接入建议见 [音效素材使用指引](音效素材使用指引.md)。


## 2026-12-05 六时期卡背

六时期卡背：`JourneyCardSkinCatalog.Skin` 新增 cardBack／cardBackLettering；`JourneyCardPreview3DRig` 绑定现有 BackArtwork 与新增透明 BackLettering Image，SetCard 按时期同步背景和原图抠字，缺失数据回退原蓝背并清除独立文字，保持布局。五张无字背景由用户选择的 gpt-image-2.5-sunburst 生成，文字从原图确定性提取，少年期原蓝背及 GUID 保留。制作与编辑见 [六时期卡背配置与制作说明](六时期卡背配置与制作说明.md)。

| 新增／扩展工具 | 用途 |
| --- | --- |
| [Prepare-StageCardBacks.py](../../Tools/Prepare-StageCardBacks.py) | 提取原图白色书法字，将已有无字生成图适配原尺寸并输出合成预览；显式 --install 安装五张背景和共用透明标题，哈希保护后续手工修改、保留现有 meta，不访问图片服务。 |
| [Validate-CardPreview3D.cs](../../Tools/Validate-CardPreview3D.cs) | 扩展六时期背面路径、分层标题、原图分辨率、模型复用与缺失数据回退检查，输出 StageBack01～06 实际翻面截图。沿用 Test-CardPreview3D.ps1 隔离运行，不安装覆盖手工资产。 |

## 2026-12-05 设置透明叠加与按钮功能

设置退出游戏接入：`JourneySettingsView.Initialize` 为已绑定的 ExitGameButton 注册真实退出回调，编辑器直接停止 Play，正式构建调用 Application.Quit；去掉旧编辑器说明弹窗。无预制体排版或节点变更，UnityEditor 引用受 UNITY_EDITOR 条件编译保护。

设置反馈弹窗圆角：实际 SettingsPanel 的 SettingsInfoPanel 背景 Image 绑定现有 SettingsMatte/Panel 九宫格 Sprite，Sliced、Pixels Per Unit Multiplier=2，沿用米色与暖赭金纯色。语言、联系、手册与存档提示由同一 JourneySettingsView.ShowInfo 显示，修改共用底板即可统一；无新增或修改脚本。配置与实际渲染见 [UI预制体编辑说明](UI预制体编辑说明.md) 的设置按钮共用弹窗圆角条目。

`JourneyUI.Open` 支持保留主菜单背景；ShowSettings 从主菜单进入时保持菜单可见，使用实际 MainMenu 根节点的标准 CanvasGroup 暂停背景交互。ReleaseSettingsBackdrop 在打开其他界面／HideModal／HideForEvent 时恢复原交互值并清理背景；设置的 Image Alpha 和布局不被代码覆盖。`Tools/Test-SettingsOverlay.ps1` / `Validate-SettingsOverlay.cs` 在隔离 Unity 验证透明显示、防鼠标／键盘误触、重复开关、页面清理及游戏内暂停／恢复，已通过，输出 `outputs/settings-overlay`。配置见 [UI预制体编辑说明](UI预制体编辑说明.md)。

SettingsPanel 根 Canvas 的 Sort Order 为 2001，MainMenu 为 2000，固定设置在菜单前方；直接修改预制体配置，无运行时排序覆盖。

## 2026-12-05 关于我们正文配置

实际 MainMenu 的 AboutPanel/Paper/Description 改为人生跑酷主题、六时期、跳跃／下滑／冲刺、关键抉择、心魔和闪卡收集介绍，84 字（含标点），与原文长度一致。仅修改预制体 TMP 的 Text，不新增或修改脚本；JourneyUI 继续负责原有开关回调。编辑位置见 [UI预制体编辑说明](UI预制体编辑说明.md) 的关于我们正文条目。

## 2026-12-04 六时期循环地图替换

幼年期地图后续补充：`Infancy.png` 加入底部米色地毯边，并将地板缝上移 19 像素至可见木地板正中，上下各 138 像素；保持原 GUID 和全部脚本。编辑方法与输出位置见 [六时期地图配置指引](六时期地图配置指引.md)。

六张修复图导入 `Assets/Art/StageMaps`，六场景的 Chunk Spawner 绑定各时期独立的 Chunk 变体；六个 `LifeJourneySettings.stages[].backgroundPrefab` 绑定独立备用背景。变体保留原地形碰撞、障碍和水平边界，新增可编辑 `StageMap01/02`，统一显示高度和垂直基准；场景 `JourneyLaneRails` 的近远道 Y 已对齐新图。无新增或修改运行时代码。

- `Tools/Install-StageMaps.cs/.ps1`：首次迁移，在隔离 Unity 工程导入图片、建立背景和 Chunk 变体并检查原距离／碰撞体；已存在变体时拒绝覆盖。
- `Tools/Apply-StageMaps.py`：将审核后的资产写回主工程，仅替换关卡目录、备用背景引用与两个跑道高度，保留配置备份，不覆盖既有地图资产。
- `Tools/Test-StageMaps.ps1` / `Validate-StageMaps.cs`：从主工程同步到隔离工程，真实进入六时期并检查对应地图、起点／36% 片段拼接，输出截图，不回写项目。

配置见 [六时期地图配置指引](六时期地图配置指引.md)。

## 2026-12-04 四时期抉择卡片顶部配色

`JourneyEventPanelView` 新增 Childhood / Adolescence / Young Adult / Middle Age Frame 四个 Sprite 引用和 `FrameForStage` 查询，实际 EventChoicePanel 已绑定现有四张时期卡框。`JourneyEventPanel.Initialize` 缓存原 Sprite，`Show` 按事件时期切换现有 Button Image 的 Sprite；空配置和其他时期回退原卡框，不覆盖字体、颜色组件或布局。四张素材仅顶部 RGB 按黄／蓝／绿／棕变化，底部与当前通用卡框逐像素一致，Alpha 与 meta/GUID 保留。`Tools/Test-EventStageColors.ps1` / `Validate-EventStageColors.cs` 验证实际四时期全部事件、三卡同步、确认／继续及样式保留。配置详见 [横屏三选一卡片界面说明](横屏三选一卡片界面说明.md)。

## 2026-12-04 顶部路线小人开局上移修复

幼年／少年路线配色定稿：实际 GameHUD 的 Route Themes[0] 更新为 #C7808D／#EDB9C1，Route Themes[2] 更新为 #6F9DBB／#B4D3E5；`Configure-RouteStageThemes.py` 首次迁移默认值同步。复用现有按时期切换的 `JourneyLevelHUDView`，仅修改四个主题颜色，不改运行时代码、图片、布局或其他时期。编辑方式见 [UI预制体编辑说明](UI预制体编辑说明.md)，本次备份与核对记录在 `outputs/route-pink-blue-apply/`。

童年路线黄色定稿：GameHUD 的 Route Themes[1]、RouteFill 与 Skyline 编辑预览采用用户确认的 #D9B15B／#F1D48A 两层纯色；Configure-RouteStageThemes.py 的首次迁移配色同步。其余时期主题和运行时代码保留，备份与记录在 `outputs/route-stage-color-apply/`。

路线六时期主题与终点旗：`JourneyLevelHUDView` 新增 RouteTheme／Route Background／Route Scenery，六组深浅纯色只在时期改变时应用；Route Portrait 绑定 `StageSilhouette`，Stage Portraits 使用六张统一基线的既有角色剪影，Image Color 固定米色 #FFF2D1（可在预制体调整）。`GameHUD` 新增 `RoutePlate/RouteFill` 和 `RouteEnd/FinishFlag` 两个标准 Image，保留已有布局与横向进度规则。`Tools/Prepare-RouteStageArt.py` 首次准备缺失遮罩／人物／旗子；`Configure-RouteStageThemes.py` 为显式一次迁移，已有配置时不覆盖；`Validate-RouteStageThemes.cs` 隔离验证六时期实际启动、配色／人物、进度端点与多画幅。中文编辑说明见 UI 预制体编辑说明顶部，输出在 `outputs/route-stage-themes/`。

`JourneyLevelHUDView.Refresh` 将端点的世界位置转换到小人父节点坐标后，只更新 X，保留实际 GameHUD 中 PlayerMarker 的 Y、Z，避免开局时用 RouteStart 的高度覆盖 Inspector 排版。无需改预制体。`Tools/Validate-LevelHUD.cs` 的进度断言同步检查横移与高度保留；`Tools/Test-RouteMarker.ps1` / `Validate-RouteMarker.cs` 在隔离工程验证实际开局、进度前后跳转、修改高度／深度后刷新及三种画幅，不安装或重写 UI 资产。配置见 [UI预制体编辑说明](UI预制体编辑说明.md)。

## 2026-12-04 三选一卡片仅改配色

撤销纸片样式迁移及其工具，`JourneyEventPanelPrefabBuilder`、StatCard 与 EventChoicePanel 恢复修改前版本；无新增运行时代码。本次仅替换 `EventChoice/CardFrame.png` 的 RGB 配色，保持透明度、形状、尺寸、GUID 与原 Image 引用，布局、字体、配图和交互保留原样。核对记录见 `outputs/event-card-colors/verification.json`，配置说明见 [横屏三选一卡片界面说明](横屏三选一卡片界面说明.md)。

## 2026-12-04 信封底部重复白边修正

`Tools/Build-BirthLetterArt.py --repair-front-bottom` 显式去掉 EnvelopeFront 的底部内缩横向白边，让 EnvelopeBack 提供唯一底部外沿；备份原图，保留尺寸与 meta/GUID，默认生成器不覆盖已有图片。`JourneyBirthSequenceTools.RepairSealedPaper` 给 LetterMotion 补 CanvasGroup 和缺失的 Alpha 曲线，封口时隐藏信纸白边，0.34～0.4 秒抽出时显现，不改原位移、旋转等关键帧或已存在的 Alpha 曲线。`Tools/Test-BirthSequence.ps1 -EnvelopeSeam` / `Validate-BirthSequence.cs` 比较原关键帧、渲染拆信五个关键时刻并继续验证实际入场、轻晃与点击拆信流程；安装模式只写回 WelcomeLetterPanel 与 EnvelopeOpening。

## 2026-12-04 欢迎信甩入与待拆晃动

`JourneyWelcomeLetterView` 新增 Presentation Root、Arrival Clip、Sealed Idle Clip、Opened Pose Clip：确认名字后采样可编辑 Clip，从左下角甩入并回弹；入场期间禁止拆信，落稳显示“拆开看看吧~”，未拆信循环轻晃，点击封印后隐藏提示、停止晃动并续播原拆信动画。使用真实时间，新人生重放入场；不生成或重排 UI。`JourneyBirthSequenceTools.EnableLetterArrival` 为显式补缺工具，仅新增缺失 Clip、OpenHint（MiSansRegularSDF）与引用，不改原 EnvelopeOpening。`Tools/Validate-BirthSequence.cs` / `Test-BirthSequence.ps1 -LetterArrival` 验证入场防误触、暂停时运动、真实点击、新人生重置并渲染关键帧。详见 [取名系统与降世欢迎信使用指引](取名系统与降世欢迎信使用指引.md)。

## 2026-12-04 图鉴卡片点击与 3D 展示入口

CollectionBook 补回缺失的 CardPreview3D 嵌套实例与 `JourneyCollectionBookView.cardPreview3D` 引用；由 `JourneyFlashcardPanel.Initialize` 绑定卡位点击，`ShowBookDetail` 打开展示，关闭后恢复原页码与页签。`JourneyCardPreview3DTools.CreateMissingAndBind` 只补缺失实例，不重建已有图鉴或卡面排版。`Tools/Validate-CardPreview3D.cs` 验证未收录卡位不打开任何详情／3D，仅已收录人物与 Boss 进入预览，覆盖真实射线点击，并等待标准 GridLayoutGroup 完成布局后记录变换基准。详见 [3D卡片展示配置与使用指引](3D卡片展示配置与使用指引.md)。

## 2026-12-04 主菜单关于弹窗关闭修复

MainMenu 根节点 JourneyScreenView 的 Actions / CloseAbout 恢复绑定实际 CloseAboutButton。按钮本身存在，空引用会导致右上角叉号显示但无关闭响应；JourneyUI 初始化时读取该引用挂接回调。布局和吊牌动画保留。Tools/Add-MenuWind.cs 的实际菜单回归增加连续三次射线点击打开／关闭弹窗验证。

## 2026-12-03 关卡 UI（玩家与 Boss 双卡）

实际接入 `GameHUD.prefab`：顶部节点路线、剩余进度纸签、右上暖赭金白边设置、左下玩家／Boss 双卡。纯色哑光、白色外沿，项目原有六时期角色与本关 Boss 立绘；根节点新增数据视图，旧控件停用但保留引用。详见 [UI预制体编辑说明](UI预制体编辑说明.md) 的关卡 UI 条目。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyLevelHUDView.cs](../Script/Runtime/UI/JourneyLevelHUDView.cs) | 挂实际 GameHUD；顶部剩余百分比／节点／标记；玩家名、真实当前／最大血量、能量、独立六时期大头像；Boss 名称／形态立绘／真实血量或遭遇状态；旧等级签数据引用保留但节点停用；不生成控件或覆盖排版。 |
| [JourneyLevelHUDTools.cs](../Editor/JourneyLevelHUDTools.cs) | 打开实际关卡预制体菜单；AuthorMissing 仅首次创建或显式隔离迁移，已有组件时不覆盖；布置标准 UI、两张可编辑卡、图标设置按钮，并保留停用旧控件及事件引用。 |
| [JourneyUI.cs](../Script/Runtime/UI/JourneyUI.cs) | 刷新新 HUD 数据；设置从游戏进入时暂停，关闭后倒计时恢复；从主菜单／暂停进入分别返回原页面；不重建视觉。 |
| [Build-LevelHUDArt.py](../../Tools/Build-LevelHUDArt.py) | 只创建缺失的纯色路线底板、剪影、卡片、纸签、进度条、白边暖赭金双齿轮 Sprite，保留已有图片和 GUID。 |
| [Build-LevelHUDCardArt.py](../../Tools/Build-LevelHUDCardArt.py) | 首次绘制名称签、能量角标、单色护盾和宽血条，裁切项目六时期头像；保留旧异形底、棋盘格、圆签素材但当前不使用，底板改用标准 Image 圆角矩形；额外创建 RoundedCardOuter／RoundedCardInner 九宫格白色遮罩；已有资产不覆盖。 |
| [Prepare-HeadOnlyAvatars.py](../../Tools/Prepare-HeadOnlyAvatars.py) | 显式将六时期 Head 图片清除脖子／衣领、补齐下颌、生成纯白外沿并输出 150×150 透明 PNG；幼年下颌完整修掉旧脖子凸台。默认仅预览，--install 检查原始备份或上次安装哈希后原位替换，保留 Sprite meta／GUID。备份、安装哈希、合图及校验在 outputs/head-avatar-update。 |
| [Resize-ProvidedHeadAvatars.py](../../Tools/Resize-ProvidedHeadAvatars.py) | 当前五张用户提供原画的 150×150 导出工具。清理游离杂点、裁透明留白、等比缩放并保留白边；HeadChildhood 不变。默认预览，--install 校验备份后原位替换其余五张，保留 meta／GUID；结果在 outputs/provided-heads-150x150。 |
| [Validate-LevelHUD.cs](../../Tools/Validate-LevelHUD.cs) | 隔离 Unity 制作并验证 GameHUD 资源目录、重复创建保护、六时期×四画幅、进度边界／标记、设置暂停及返回；检查源哈希后仅安装实际 HUD。 |

`JourneyUIPrefabBuilder` 仅在 GameHUD 缺失时采用新关卡 UI；`JourneyUIPrefabValidation` 接受 HUD 无文字图标按钮，其他按钮仍校验文字绑定。

卡框参考图迭代：JourneyLevelHUDTools.RestyleReferenceCards 仅显式离线调整两张卡为标准 Image 圆角矩形白边米色底；RoundCardCorners 为底板两层与名称底签设置九宫格圆角 Sprite，保留位置／尺寸；UseShieldResourceIcons 仅替换两张卡的角标护盾 Sprite，不改数值逻辑，头像叠于左上角；不改顶部路线／设置。PlayerController 新增只读 CurrentHealth／MaxHealth，显示已有一次致命受击与可选保护规则（1/1 或 2/2→1/2→0/2），保持原伤害逻辑；卡片血条不再显示关卡进度。Validate-LevelHUD 使用实际 HitHazard 验证保护、半血、死亡归零，并确认血量与关卡百分比相互独立。

## 2026-12-03 时期介绍简化样式

`StageIntroduction.prefab` 仅保留一个纯色全屏 Image 背景、SafeArea/Title 与 SafeArea/Description 两个可编辑 TMP。米白底 #FFF9E6、暖赭金标题 #B9854B、深棕正文 #5C4129；使用真实 MiSansBoldSDF 与 MiSansRegularSDF，移除正文的自动高度控制及失效按钮绑定，补齐 content 引用。标准 CanvasScaler 的 Expand 处理不同画幅；运行时仍由 JourneyUI.ShowIntroduction 填充六时期标题、介绍和能力说明，不覆盖字体／颜色／排版。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyUIPrefabBuilder.cs](../Editor/JourneyUIPrefabBuilder.cs) | BuildSimpleStageIntroduction 仅供缺失预制体首次创建或显式离线样式迁移；已有预制体不会因打开界面、导入或运行自动重建。 |
| [Restyle-StageIntroduction.cs](../../Tools/Restyle-StageIntroduction.cs) | 隔离工程中迁移现有时期介绍，保留 title/body 引用；实际调用 ShowIntroduction，渲染六时期×四画幅并检查文字、边界、颜色／字号保留；源哈希一致后仅安装此预制体。 |
| [JourneyUIPrefabValidation.cs](../Editor/JourneyUIPrefabValidation.cs) | 时期介绍允许绑定无 ScrollRect 的标准 TMP 描述，其他滚动界面保留原校验要求。 |

## 2026-12-03 取名系统与降世欢迎信

实际新增 `NamingPanel.prefab` 和 `WelcomeLetterPanel.prefab`；保留前段卷轴式长卷介绍；在原片尾“浮生六阶”标题开始时自动转入米白底取名页，取消旧片尾标题与进入按钮，取名后展开欢迎信进入幼年期。操作与素材入口见 [取名系统与降世欢迎信使用指引](取名系统与降世欢迎信使用指引.md)。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyNamingView.cs](../Script/Runtime/UI/JourneyNamingView.cs) | 挂 NamingPanel 根节点；标准 TMP_InputField，六个文字元素限制、组词期保护、空白校验、长度计数、确认回调和重开复位；EntranceVeil／EntranceOpacity 使用原片尾标题的 1.2 秒 SmoothStep 淡入效果（遮罩反向），真实时间淡出期间锁定确认并于完成后聚焦；不重排控件。 |
| [JourneyWelcomeLetterView.cs](../Script/Runtime/UI/JourneyWelcomeLetterView.cs) | 挂 WelcomeLetterPanel 根节点；填入玩家名与正文，署名保留 Signature TMP 的原文（当前“——from.浮生六阶”），已移除 Sender 字段及覆盖署名的逻辑；先停在 Closed Pose Time（默认 0.1 秒，第 6 帧）的合拢姿态，点击 Gift Seal Button 后从当前帧续播已有动画；等待时禁止继续，重复点击不重播，新人生恢复封口等待。Unscaled Time 支持暂停时播放，不重建 UI。 |
| [JourneyBirthSequenceTools.cs](../Editor/JourneyBirthSequenceTools.cs) | 显式首次创建缺失的取名／欢迎信预制体、分层动画与控制器并接入目录；取名页采用暂停面板同款短标题签、圆形徽章及哑光描边样式；翻盖铰链留出与背板的重叠以消除透明留边接缝；提供打开预制体菜单；已有资产不重建。 |
| [Build-BirthLetterArt.py](../../Tools/Build-BirthLetterArt.py) | 首次创建暖赭金信封、米色信纸、白色外沿和徽章五张透明图层，保留已有图片与 GUID；显式 --repair-front-fold 仅将下封片折线限制在 V 形开口以下，备份旧图并保留 Sprite meta，默认不覆盖已有素材。 |
| [Test-BirthSequence.ps1](../../Tools/Test-BirthSequence.ps1) / [Validate-BirthSequence.cs](../../Tools/Validate-BirthSequence.cs) | 隔离 Unity 生成、实际流程测试、文字限制测试、四画幅和动画帧渲染；安装前核对哈希并备份。 |
| [Validate-WelcomeSignature.cs](../../Tools/Validate-WelcomeSignature.cs) | 隔离工程署名专项回归：在 Play Mode 实例化真实 WelcomeLetterPanel，暂停时首次打开保留“——from.浮生六阶”；修改测试实例的 TMP 署名后再次 Present 仍保留自定义文字，收件人与正文继续填入新玩家名。不改源预制体。 |
| [Restyle-NamingPanel.cs](../../Tools/Restyle-NamingPanel.cs) | 显式隔离迁移取名页样式，保留原交互引用；渲染四画幅空白／六字状态并运行开场→取名→欢迎信→游戏回归；不会随主项目导入或运行自动改写预制体。 |

`JourneyRunState.playerName` 仅本次人生有效；`LifeJourneySession` 在保留的卷轴播放至原片尾标题时间点后进入取名，随后读信并开始游戏，后续新人生仍取名，同人生重开时期保留名字，开发跳关不强制取名。`JourneyUI` 打开两个实际预制体并转交数据／回调；`JourneyUIPrefabBuilder` 的首次创建分支使用专用工具，`JourneyUIPrefabValidation` 允许这两个输入／动画界面使用各自字段而非旧版正文 ScrollRect。

## 2026-12-03 首次开局原动画与横向进度控制

实际资产 `Assets/Prefabs/UI/FirstJourneyIntroduction.prefab` 保留原版时间轴上的白场、三段旁白淡入淡出与长卷横移。2026-12-04 仅替换片尾：在原标题出现时刻（13 秒）自动打开取名页，取代旧标题与进入按钮。右下角为三个金色圆角连续右箭头（#B9854B），1 秒顺序出现／消失循环，比原来慢一倍，Animator 使用 Unscaled Time；左箭头、进度条、播放按钮和提示文字已移除。原生鼠标／单指左右拖动控制动画进度，拖动后暂停，点击画面或空格继续；保留滚轮与方向键。首次标记仅在内存中，重生／重开／跳关保留原流程。

配置见 [首次开局长卷介绍使用指引](首次开局长卷介绍使用指引.md)，新增文字和插画见 [开场动画新增内容速查](开场动画新增内容速查.md)。

2026-12-03 宽屏适配：FilmFrame 全屏，新增底部对齐的 PanoramaFrame（标准 AspectRatioFitter／Envelope Parent）承载插画长卷和横移标记；保留画面比例并裁切超出部分，消除两侧米色留边。按钮、片尾、白场和输入轨道仍在全屏画框；仅显式迁移或首次创建调整结构，运行时不重排。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyFirstIntroductionView.cs](../Script/Runtime/UI/JourneyFirstIntroductionView.cs) | 真实秒数自动播放、曲线横移与透明度、旁白渐显渐隐；Continue At End Card 在 End Card At 时刻自动回调转取名，不再显示旧标题；标准 ScrollRect 控制动画进度；暂停恢复、隐藏清理。2026-12-05 删除实际预制体的 SkipButton／Caption，skipButton 保持空引用；首次创建工具不再生成按钮，旧迁移工具安全跳过空绑定。Validate-FirstIntroduction 检查按钮不存在并通过片尾时刻继续。不重建或重排 UI。 |
| [JourneyFirstIntroductionTools.cs](../Editor/JourneyFirstIntroductionTools.cs) | 打开和预览、首次创建、显式恢复原动画；ReplaceTitleWithNaming 仅显式删除片尾标题与进入按钮，保留卷轴／旁白／输入引用；“改为金色连续箭头导航”只做一次指定控件替换与首次动画资源建立；“调整为三个慢速箭头”显式移除第四个箭头并将关键帧时间加倍，两者后续均不覆盖手工修改；追加一屏自动增加 5 秒、绑定新页动画及延后片尾，Prefab Mode 支持撤销。 |
| [Test-FirstIntroduction.ps1](../../Tools/Test-FirstIntroduction.ps1) / [Validate-FirstIntroduction.cs](../../Tools/Validate-FirstIntroduction.cs) | 独立 Unity 实测自动播放、原动画采样、双向拖动、暂停恢复、控件、进入／跳过及生命周期；追加页与重复迁移验证；哈希保护下安装预制体。 |
| [Build-FirstIntroductionPreview.py](../../Tools/Build-FirstIntroductionPreview.py) | 61 张真实 Unity 动画帧合成为恢复版 GIF／MP4，另输出来回拖动演示与检查图。 |
| [Fix-FirstIntroductionFullBleed.cs](../../Tools/Fix-FirstIntroductionFullBleed.cs) | 隔离迁移开场背景铺满结构；四画幅验证插画覆盖、底部对齐、控件与片尾可见，复用现有完整开场交互回归；主项目不自动执行此工具。 |

`LifeJourneySession.DebugPreviewFirstIntroduction()` 仅允许 Editor／Development Build 预览；`JourneyUI.ShowFirstIntroduction()` 使用实际预制体。Duration／Reveals／Scroll Progress／White Opacity／Continue At End Card／End Card At 可在 Inspector 配置；ScrollTrack 为绘制轨道，TimelineInputTrack 仅用于输入。原叙事动画曾完成 61 帧逐像素比对；新增金色导航使用标准 Image、CanvasGroup、AnimationClip、AnimatorController，可直接在 Inspector 和 Animation 窗口编辑，当前预览增加箭头动画帧。

## 2026-12-03 立体卡片展示

实际图鉴点击小卡后使用可编辑 `CardPreview3D.prefab`：全屏深色遮罩、中央悬浮大卡和右上关闭按钮，渲染 `CardPreview3DRig.prefab` 中的正反面薄片模型；原详情面板及翻面／回正按钮默认隐藏。配置、操作与验收方法详见 [3D卡片展示配置与使用指引](3D卡片展示配置与使用指引.md)。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyCardPreview3DView.cs](../Script/Runtime/UI/JourneyCardPreview3DView.cs) | 挂展示 UI 根节点；管理全屏深色背景上的悬浮大卡、收录状态、模型复用和右上关闭回调，F 翻面、R 回正。将 RawImage 四角投影为实际屏幕像素传给 Rig，计入 CanvasScaler／父节点缩放／相机视口。保留隐藏的标题／说明和翻面／回正按钮引用及 Flip／ResetView API；Show 拦截未收录状态，仅已收录卡片更新数据，不重新启用隐藏节点。布局和颜色直接编辑 UI 预制体，不在打开时重建。 |
| [JourneyCardPreview3DRig.cs](../Script/Runtime/UI/JourneyCardPreview3DRig.cs) | 挂模型根节点；专用 Camera、CardPivot、正反面 World Space Canvas 与嵌套 CardSlot，处理完整水平旋转、上下倾角、平移、缩放和锁定卡背。EnsureTarget(Vector2) 按显示像素默认 1.5 倍采样，最小宽 1024、宽高上限 4096／3072，达到设备／配置限制时等比缩小；同尺寸复用、隐藏／销毁释放，保留 aspect 重载。专用 CardPreview3D Layer 与远处独立世界坐标隔离关卡，首次制作优先选空闲第 30 层。CardBody 使用独立圆角网格与哑光材质；改厚度需同步 Canvas 和覆膜的 Z 偏移。Highlight Surface / Enable Highlight / Highlight Strength 控制独立卡面彩虹反光，默认强度 0.32，通过属性块更新，不复制材质；随真实观察角变化，不循环扫光。 |
| [JourneyCardPreview3DInput.cs](../Script/Runtime/UI/JourneyCardPreview3DInput.cs) | 挂显示预览的 RawImage；左键／单指旋转，右键或中键／双指平移，滚轮／捏合缩放，关闭清理输入；只接收展示区域操作。 |
| [CardSurfaceHighlight.shader](../Resources/JourneyUI/CardPreview3D/CardSurfaceHighlight.shader) | 3D 卡面彩虹反光，按 UV 与观察方向变化。使用 Screen 颜色混合并保持目标 Alpha，修复高光区域透出黑色遮罩的问题；默认饱和度 1、集中程度 40，Rig 强度 0.32。由原 CardSurfaceHighlight.mat 引用，保留 GUID。Validate-CardPreview3D 在三个角度检查彩色像素、卡面内部不变暗、Alpha 不降低及外沿 MSAA 覆盖差异。 |
| [Match-CardPreviewCorners.py](../../Tools/Match-CardPreviewCorners.py) | 按现有专武底签右侧 Alpha 轮廓与实际 46×15 卡面尺寸，显式修整 3D 正反遮罩、本体及表面网格四角；保持拓扑、厚度、GUID 和预制体布局。默认预览，--install 检查备份／上次安装哈希后安装，记录在 outputs/card-corners。Rig 默认 Initial Angles 为 (0,0)，打开及回正均正对镜头，拖拽仍可旋转。 |
| [JourneyCardPreview3DTools.cs](../Editor/JourneyCardPreview3DTools.cs) | Editor 显式菜单：打开展示 UI、打开模型、创建缺失展示并绑定图鉴。可为已有模型仅补充缺失的 HighlightSurface／材质／网格与绑定，已有几何、卡面和摄像机不重建；已有高光层不重复添加。新 UI 默认居中暗幕，旧 UI 仅在主动执行“应用居中暗幕展示样式（明确修改UI）”菜单时迁移。 |
| [Test-CardPreview3D.ps1](../../Tools/Test-CardPreview3D.ps1) / [Validate-CardPreview3D.cs](../../Tools/Validate-CardPreview3D.cs) | 在隔离 Unity 工程验证实际图鉴、渲染操作、资源清理与自适应清晰度；首次打开检查每时期仅一张基础卡预解锁，再在 QA 实例关闭测试开关检查锁定入口。核对六时期图片字、徽章、底签、道具、卡名及完整短描述，检查 TMP 无溢出并输出 Stage01～06、StageIndex01～06。`-InstallValidatedAssets` 显式安装首次制作资产；可选 `-RestyleAsLightbox` 仅用于明确迁移旧 UI，普通测试保留手工布局；报告在 outputs/card-preview-3d。 |
| [Configure-CardStageThemes.py](../../Tools/Configure-CardStageThemes.py) | 显式从原卡面图片字和现有徽章准备六时期配色，保留 Alpha、白色外沿和徽章 GUID，同时准备皮肤目录。默认只输出预览，`--install` 安装前校验哈希保护新手工修改；备份及实际六卡合图在 outputs/card-stage-themes。 |

`JourneyCollectionBookView.cardPreview3D` 绑定图鉴中的展示实例；`JourneyFlashcardPanel` 优先打开 3D 展示，未绑定时兼容原二维详情。关闭或 Esc 返回原页；未收录卡位禁用点击，直接回调与 Show(unlocked=false) 也不能打开 3D；原收录条件数据保持不变。六时期复用页的基础卡时期、收录键和条件文案使用实际当前时期。

卡面按本次要求使用 `CardSurfaceHighlight.shader`、`CardSurfaceHighlight.mat` 和 `CardHighlightSurface.asset` 提供随旋转变化的彩虹覆膜反光；Shader 使用只提亮 RGB、保持目标 Alpha 的 Screen 混合，防止黑色背景透进卡面。材质可调高光集中程度、展开形状、彩虹饱和度与色调。全屏背景和关闭按钮继续保持哑光。

## 2026-12-02 UI 功能接入

功能表、Inspector 配置与限制详见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。本节覆盖此前“设置仅展示”“图鉴状态图尚未绑定”等阶段性说明。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyLoadingView.cs](../Script/Runtime/UI/JourneyLoadingView.cs) | 挂 LoadingPanel 根节点；六个已有 Image 初始白色、每 0.2 秒单个暖赭金循环，真实时间播放、重开复位；Display Seconds 默认 2，由异步场景流程读取。 |
| [JourneySettingsView.cs](../Script/Runtime/UI/JourneySettingsView.cs) | 挂 SettingsPanel；绑定音乐／音效滑块、手册／联系／语言／不存档说明和弹窗；退出按钮在编辑器停止 Play、正式构建关闭游戏。Contact Text 和 Manual Text 在 Inspector 编辑；不创建 UI 或存档。 |
| [JourneyStageProgressView.cs](../Script/Runtime/UI/JourneyStageProgressView.cs) | 挂 PausePanel 与 StageTransition；按当前时期切换六期角色图，Current／Next Stage Icon 与六张 Stage Items 更新当前→下一时期代表物（奶瓶、风车、足球、电脑、公文包、拐杖），老年终点隐藏右图；更新百分比／Filled Image，不移动布局或覆盖颜色。 |
| [JourneyStageIntroductionView.cs](../Script/Runtime/UI/JourneyStageIntroductionView.cs) | 时期介绍的现有入场动画、标题／正文弹出与真实时间停留；Present 回调衔接闯关，时长和曲线在 Inspector 编辑。 |
| [JourneyAudioChannel.cs](../Script/Runtime/Audio/JourneyAudioChannel.cs) | 挂 AudioSource 所在对象，保留各源初始音量、分别乘音乐／音效系数；Auto 按 Loop 分类，可显式指定。场景载入和设置变化时刷新，支持同一对象多个 AudioSource。 |
| [Bind-UIFunctions.cs](../../Tools/Bind-UIFunctions.cs) | 隔离工程显式接入现有预制体引用与 JourneyUIPrefabs 目录，只首次创建缺失的说明／详情层；不放正式 Editor 自动执行。 |
| [Validate-UIFunctions.cs](../../Tools/Validate-UIFunctions.cs) / [Dump-UIBindings.cs](../../Tools/Dump-UIBindings.cs) | 隔离 Play Mode 实测 UI 按钮和加载、渲染新增弹窗、只读导出当前层级；输出位于本地 QA／outputs。 |

`JourneyUI` 已修复介绍页“开始”错误重载关卡，并调用设置、暂停／通关数据组件；`LifeJourneySession` 将真实异步读取与 2 秒展示并行。`JourneyEventPanel` / `JourneyEventPanelView` 兼容当前单页三卡确认后复用“继续”；`JourneyFlashcardPanel` / `JourneyCollectionBookView` 接入六时期翻页、锁定／已收录详情与页签选中图片。所有节点视觉仍在实际预制体中编辑。

## 字体清晰度

| 脚本或工具 | 作用与使用限制 |
| --- | --- |
| [JourneyUIFont.cs](../Script/Runtime/UI/JourneyUIFont.cs) | 为首次创建、开发测试面板和显式事件 Font 覆盖解析 SDF 字库，普通界面打开时不修改已编辑的字体与布局。共用资源位于 Resources/JourneyUI/Fonts。 |
| [Build-UIFontAssets.cs](../../Tools/Build-UIFontAssets.cs) / [Prepare-FontClarityQA.ps1](../../Tools/Prepare-FontClarityQA.ps1) | 显式隔离准备动态 SDF 字库与预填充字符，不自动覆盖已有字库或预制体。 |
| [Upgrade-ProjectFonts.py](../../Tools/Upgrade-ProjectFonts.py) | 一次性将隔离副本中的旧 UI Text 原位转换为标准 TMP，保留组件 ID、布局和数据字段名，并更新自有 View、控制器、首次创建器和验证器 API。 |
| [Validate-FontClarity.cs](../../Tools/Validate-FontClarity.cs) / [Install-FontClarity.py](../../Tools/Install-FontClarity.py) | 隔离验证 SDF、动态文案、小窗口渲染与实际主流程；安装前核对源文件哈希并备份，保护期间的新编辑。 |

## UI 图片处理工具

| 工具 | 作用与使用限制 |
| --- | --- |
| [Prepare-CollectionTabStates.py](../../Tools/Prepare-CollectionTabStates.py) | 将之前认可的彩色版与当前单色版分别保存为 PersonIconSelected / Unselected、BossIconSelected / Unselected 四张独立透明 Sprite；已有状态图片不覆盖，生成状态对照图，不修改图鉴当前布局和交互。 |
| [Build-CollectionTabIcons.py](../../Tools/Build-CollectionTabIcons.py) / [Preview-CollectionTabIcons.cs](../../Tools/Preview-CollectionTabIcons.cs) | 显式重绘图鉴人物／Boss 页签图标为单一奶油色的卡通头像，五官用透明留空，不再使用多色描边或白色外沿；仅替换 PersonIcon / BossIcon 图片，保留原 GUID、按钮位置和绑定。原图备份与实际预制体离屏预览在 outputs/collection-tab-icons。 |
| [Build-SettingsMatteArt.py](../../Tools/Build-SettingsMatteArt.py) / [Restyle-SettingsPanel.cs](../../Tools/Restyle-SettingsPanel.cs) | 2026-12-02 参考 PausePanel，将 SettingsPanel 原有控件明确改为横向奶油底、暖赭金哑光标题/按钮、单色图标与右上简洁关闭键；保留原组件、资源 GUID、Back 和 Slider 引用。图片仅创建缺失项，C# 只在隔离工程显式运行一次，含四尺寸渲染和真实打开/关闭验证，不在游戏中重建 UI。 |
| [Build-MenuWhiteOutline.py](../../Tools/Build-MenuWhiteOutline.py) / [Build-MenuWhiteOutline.cs](../../Tools/Build-MenuWhiteOutline.cs) | 从现有图标底板与纸签/暖赭金衬边的 alpha 轮廓派生纯白外沿 Sprite，并在隔离 Unity 工程为三个图标和四张纸签增加独立 WhiteOutline Image；不改原图、文字、位置和按钮绑定，已有外沿节点不重复创建。显式离线执行，输出 outputs/menu-white-outline。 |
| [Build-LoadingArt.py](../../Tools/Build-LoadingArt.py) | 首次创建蓝绿配色粗描边地球、菱形纹样、小锅徽章、四角星、进度条和六张白色 #FFFFFF 角色剪影；复用已有角色透明轮廓，已有图片及元数据不覆盖；显式 --rebuild-earth 仅重绘地球，--rebuild-silhouettes 仅重绘六张剪影，均保留元数据。 |
| [Build-LoadingReferenceUI.ps1](../../Tools/Build-LoadingReferenceUI.ps1) / [Build-LoadingReferenceUI.cs](../../Tools/Build-LoadingReferenceUI.cs) | 隔离制作和验证实际 LoadingPanel：暖金黄背景、地球及六阶段剪影、Loading 文字和真实进度条。已有 LoadingArtwork 不重建，保留 GUID；-PreviewOnly 仅渲染当前预制体，不安装或检查原版布局；验证四种横屏安全区，以及新人生、时期和主菜单异步加载。输出 outputs/loading-ui。 |
| [Build-DeathReferenceUI.ps1](../../Tools/Build-DeathReferenceUI.ps1) / [Build-DeathReferenceUI.cs](../../Tools/Build-DeathReferenceUI.cs) | 在隔离 Unity 工程明确迭代 DeathPanel 为奶油底、暖赭金哑光样式；中间显示当前时期和 Death Text，两个按钮为退出／重生。已有 DeathArtwork 不重建；保留原 GUID。检查六时期文案、四种横屏安全区、死亡返回菜单与老年死亡重生回幼年的实际流程，输出 outputs/death-ui。 |
| [Build-MainMenuArt.py](../../Tools/Build-MainMenuArt.py) | 首次创建主菜单的哑光纸签、暖赭金 #B9854B 右下衬边、绳子、图标、地面与原有六阶段人物裁切，已有图片时跳过；标题另由用户选定模型生成并整理为独立透明 PNG。 |
| [Build-MainMenuReferenceUI.ps1](../../Tools/Build-MainMenuReferenceUI.ps1) / [Build-MainMenuReferenceUI.cs](../../Tools/Build-MainMenuReferenceUI.cs) | 在隔离 Unity 副本明确制作 MainMenu，已有 MainMenuArtwork 不重建；-UpgradeMenuText 显式调整标准 TMP Caption / StageLabel，现有动作直接引用可见 Caption，旧布局仍保留。首次创建独立 SDF 字库，已有字库不覆盖；验证十个 TMP 标签不裁切、694 × 432 与四种横屏安全区及实际游戏按钮流程，输出 outputs/main-menu。 |
| [Build-OchreExitButton.py](../../Tools/Build-OchreExitButton.py) | 按参考图绘制暖赭金 #B9854B 旗形退出/返回按钮，输出 512 × 400 透明合图与独立底旗、左箭头 Sprite；只新增图片，不替换预制体或绑定功能。 |
| [Build-StageCardFrames.py](../../Tools/Build-StageCardFrames.py) | 生成幼儿粉、童年黄、少年蓝、青年绿、中年棕、老年灰六张哑光卡框，保存独立 Sprite 元数据、九宫格预览、配色表与 ZIP；只新增 StageFrames 图片，不修改默认卡框或界面绑定。 |
| [Prepare-CardFrameSticker.py](../../Tools/Prepare-CardFrameSticker.py) | 整理生成的贴纸风格卡框：清理边缘、匹配少年马甲蓝色、统一卡面米色，输出原尺寸 PNG 和九宫格预览；保留现有 Sprite 元数据。源图默认 outputs/card-frame-sticker/CardFrame.generated.png。 |
| [Build-EventChoiceArt.py](../../Tools/Build-EventChoiceArt.py) | 从旧参考图拆分三选一 UI 美术；默认保留现有 CardFrame，只有显式添加 --rebuild-card-frame 才覆盖新卡框为旧版提取结果。 |
| [Build-SettingsReferenceArt.py](../../Tools/Build-SettingsReferenceArt.py) | 按设置参考图绘制独立底板、标题、按钮、语言切换条、音量轨道与滑块和图标；PRIMARY 为暖赭金 #B9854B；--only-audio 仅输出音频滑块美术，不含业务功能。 |
| [Build-SettingsReferenceUI.ps1](../../Tools/Build-SettingsReferenceUI.ps1) / [Build-SettingsReferenceUI.cs](../../Tools/Build-SettingsReferenceUI.cs) | 离线设置页视觉制作与多比例渲染，C# 仅临时放入隔离 QA 工程编译，游戏 Assets 内不新增脚本；保留预制体 GUID、原关闭返回、隐藏旧控件，不为展示按钮接业务回调。已有 SettingsArtwork 不重建；显式 -AddAudioSliders 补充缺失的音乐/音效 Slider，不接音频业务，已有音频行不重建。 |

本索引解释所有现存自有 Unity 脚本的职责、挂载与配置入口。日常联调先读 [配置与测试手册](配置与测试手册.md)，再用 Unity 菜单“浮生六阶/配置与测试台”修改资源并进入指定时期。

正式人生不存档、不续玩、不分标准/短篇；死亡或重生从幼年开始。所有存档读写均已移除，闪卡和音量只在本次应用会话有效，重启或停止 Play 清空。Health、Combat 等兼容类不表示正式玩法启用攻击。

## 入口与资源关系

主菜单新增绑定：`JourneyScreenView` 保存喇叭 Image、开/关声音 Sprite 和 AboutPanel；`JourneyUI` 处理 About / CloseAbout / ToggleSound 动作，恢复此前非零音量，并在进入菜单时同步图标与关闭介绍弹窗。运行代码不设置标题文字、字体、图片配色或布局。继续游戏在当前无存档规则下保持禁用。

| 需要修改 | 入口 |
| --- | --- |
| 每时期速度、动作、时长、文案 | Assets/Resources/LifeJourneySettings.asset 的 Stages |
| 幽灵造型、水弹、入退场及预告时间 | Assets/Resources/JourneyDemonSettings.asset |
| 三次抉择、选项、增益与触发进度 | Assets/Resources/LifeEventSettings.asset |
| 走向角色、闪卡卡面和描述 | Assets/Resources/JourneyRouteSettings.asset |
| 普通预制体片段池与拼接长度 | 六阶段场景中的 ChunkSpawner |
| 单个障碍所属跑道 | 预制体具体障碍的 Journey Lane Hazard → 所属跑道：近道 / 远道 / 两道 / 自动分配；碰到即死亡：开 / 关 |
| 两条跑道的脚底高度、间距 | 六阶段场景中的 跑道射线 → 近道射线 / 远道射线，调整各自 Position Y；菜单“浮生六阶/选择跑道射线”可定位 |
| 程序地形备用模式权重 | Assets/Resources/JourneyGenerationSettings.asset |

## 当前主线运行脚本

标注“自动创建”的组件不用手动挂载；同一个职责只保留一份实例。以下按代码目录列出。

### 人生流程与测试

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyDebugTools.cs](../Script/Runtime/Core/JourneyDebugTools.cs) | 右上角“测试 · F8”按钮与六时期直达面板，可设置进度、传送、全技能解锁、测试免伤、预览抉择、进入 Boss 区、检测重生。打开时暂停跑酷，关闭后恢复。 | Editor 或 Development Build 自动挂在 Life Journey；正式非开发构建不启用。主菜单/跑酷/抉择/死亡均可点击常驻入口；点击时期或重新开始当前时期均从该关起点重开，清空本轮进度；滑块只用于当前关卡传送。加载后点“重新开始这一程”。全技能开关解除跳跃/二段跳/冲刺/滑铲限制，跨时期保留，可恢复原限制。测试收藏与正式收藏分离。 |
| [LifeJourneySession.cs](../Script/Runtime/Core/LifeJourneySession.cs) | 唯一人生状态机，管理主菜单、开场、跑酷、暂停、抉择、死亡、重生、阶段转场和结局；新人生从第0阶段开始。 | 启动时自动创建常驻 Life Journey 对象，不要再手挂第二份。NewJourney 开新人生；RestartCurrentStage 从当前时期起点重开并清空本轮进度，等地形与玩家初始化后自动开始跑酷，不再停在介绍页；DebugEnterStage 仅用于测试；Run 属性只是当前人生内存数据；不提供存档、续玩或检查点恢复接口。 |
| [LifeJourneySettings.cs](../Script/Runtime/Core/LifeJourneySettings.cs) | 六阶段总配置；按场景名定位阶段并加载 Boss、程序地形和公共图片引用。 | Assets/Resources/LifeJourneySettings.asset；六个 Stages 按幼年→老年排列。sceneName 必须在 Build Settings。旧 attackCooldown/checkpoint/short 字段仅兼容，不提供模式或续档。 |
| [LifeStage.cs](../Script/Runtime/Core/LifeStage.cs) | 声明六个时期、人生流程状态、心魔类型及 LifeStageProfile；Controls 根据当期能力生成操作文字。 | 数据声明，无需挂载。阶段速度、跳跃、冲刺、二段跳、下蹲、时长、场景名和文案在 LifeJourneySettings.asset 的 Stages 配置。 |

### 角色

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [PlayerController.cs](../Script/Runtime/Player/PlayerController.cs) | 持续移动、停止、换道、单跳/二段跳、冲刺/滑铲、落地检测（含同道非致命平台）、危险判定、走向外观替换、测试免伤及全技能解锁。 | 挂在玩家根节点，需 Rigidbody2D+CapsuleCollider2D、Player 标签、Ground 层掩码；阶段能力由总配置覆盖。Lane Change Seconds 默认 0.6 秒，动作中点提交跑道判定；Slide Duration 默认 0.72 秒，点按滑铲、半高碰撞体和低顶起身保护。跑道高度由场景 JourneyLaneRails 的两条射线控制，旧 laneSpacing 仅供没有射线的场景兼容；Route Artwork Height 控制显示高度；六时期预制体按婴儿 1.50、童年 2.40、少年 3.15、青年 3.60、中年 3.53、老年 3.15 配置（脚本新组件默认值仍为 2.4），脚底对齐，物理判定不随外观缩放。带 Animator 或视觉预制体的外观沿用自身动画缩放。测试台通过 SetDebugAllSkills 启用能力覆盖，CanJump/CanSprint/CanDoubleJump/CanSlide 与 Effective 数值供输入、物理和 HUD 共用，不改写阶段配置。 |

### 主界面与抉择界面

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyEventPanel.cs](../Script/Runtime/UI/JourneyEventPanel.cs) | 加载三选一 UI 预制体，填充事件数据、走向配图和数字颜色，绑定选卡、确认、结果、返回及快捷键。 | LifeEventDirector 自动添加；LifeEventSettings.panelPrefab 绑定 Assets/Prefabs/UI/EventChoicePanel.prefab。布局和样式直接改预制体，不运行时重建或重排。预览不提交；见横屏三选一卡片界面说明.md。 |
| [JourneyEventPanelView.cs](../Script/Runtime/UI/JourneyEventPanelView.cs) | 保存三选一和结果页的序列化控件引用；允许节点改名和直接调整标准 UI 组件。 | 挂在三选一界面预制体根节点；默认使用预制体的字体、颜色、字号和暗幕。Number Color 控制效果数字；Use Route Artwork 控制走向配图；Use Settings Appearance 仅在主动开启时应用全局字体 / 字号 / 暗幕设置。 |
| [JourneyHoldButton.cs](../Script/Runtime/UI/JourneyHoldButton.cs) | 将触摸/鼠标按下、抬起、移出按钮转为持续按住状态；关闭对象时清理按住输入。 | 挂在 GameHUD 预制体的 Stop / Sprint / Slide 按钮，onHeld 由 JourneyUI 绑定；无需在 Inspector 另挂回调。F8 沿用原实现。 |
| [JourneySafeArea.cs](../Script/Runtime/UI/JourneySafeArea.cs) | 读取屏幕安全区，刷新 UI 内容锚点并保留内边距，避开刘海/挖孔/手势区；支持左右横屏切换。 | HUD、对话内容、抉择页、图鉴页和测试台自动接入；Create 创建安全区内容容器，也可挂在 Canvas 下的拉伸内容 RectTransform；不要挂在相机、Canvas 根或全屏底色上，也不要重复嵌套。见横屏手机适配说明。 |
| [JourneyUI.cs](../Script/Runtime/UI/JourneyUI.cs) | 加载并复用 12 个独立界面预制体，绑定菜单、HUD、暂停、倒计时、死亡、过渡、结局、设置、回忆与抉择记录等数据和操作。 | 会话自动添加，从 Resources/JourneyUIPrefabs.asset 读取绑定；布局、字体、间距、颜色和固定按钮文案直接修改 Assets/Prefabs/UI 的英文预制体。运行时不创建视觉节点、不重排布局；时期和记录等动态文案仍由数据填写；死亡页只显示当期 deathText 与时期名，不追加统一结束语，退出返回主菜单，重生从幼年开始。 |
| [JourneyScreenView.cs](../Script/Runtime/UI/JourneyScreenView.cs) | 声明界面类型、操作类型及 Canvas、文本、按钮、音量、HUD 等序列化控件引用。 | 挂在 13 个新增界面根节点，Action Binding 将按钮与游戏操作关联；节点可改名，替换控件后重新绑定。 |
| [JourneyUIPrefabs.cs](../Script/Runtime/UI/JourneyUIPrefabs.cs) | 保存 13 个界面和闪卡列表项的资源目录。 | Assets/Resources/JourneyUIPrefabs.asset；换界面时替换对应引用，无需改运行时代码。 |
| [JourneyFlashcardView.cs](../Script/Runtime/UI/JourneyFlashcardView.cs) | 图鉴视图入口，支持新书本绑定并保留旧列表详情字段。 | CollectionBook.prefab 根节点的 book 关联 JourneyCollectionBookView；旧 FlashcardCollection.prefab 继续使用原字段。 |
| [JourneyCollectionBookView.cs](../Script/Runtime/UI/JourneyCollectionBookView.cs) | 保存双页签、六时期与 Boss 卡位、Base Cards 文案／立绘、详情及 3D 引用；Unlock All Stage Base Cards For Testing 控制开发环境每时期开放一张基础卡，保留旧婴儿单卡开关。 | CollectionBook.prefab 根节点；当前六卡预览开启、旧单卡开关关闭。关闭后重新 Play 恢复正常初始收录；位置和样式直接编辑预制体。 |
| [JourneyCollectionCardView.cs](../Script/Runtime/UI/JourneyCollectionCardView.cs) | CardSlot 分层绑定人物、卡名、时期、短描述、brand 图片字、徽章及上下道具；ApplyStage 按时期加载素材与底签颜色，保留布局和文字样式。 | CardSlot.prefab 根节点；Preview Stage 与 Apply Skin On Enable 控制默认时期；文字统一 MiSansRegularSDF，3D Rig 同步 brand Sprite。 |
| [JourneyCardSkinCatalog.cs](../Script/Runtime/UI/JourneyCardSkinCatalog.cs) | 六时期卡底、cardBrand 图片字、cardBack 背景、cardBackLettering 独立标题、徽章、道具图片的 Resources 路径，以及时期名、道具名、底签颜色目录，按需缓存 Sprite。 | Assets/Resources/JourneyCardSkinCatalog.asset 的 Skins；路径不带扩展名，原蓝卡背的 lettering 留空，其余五时期共用抠出的透明标题。 |
| [JourneyCollectionCardViewEditor.cs](../Editor/JourneyCollectionCardViewEditor.cs) | 在卡面组件 Inspector 提供“应用所选时期素材预览”按钮，支持 Undo；不自动生成或覆盖预制体。 | CardSlot 根节点的 JourneyCollectionCardView 自定义 Inspector。 |
| [Import-CardDeck.py](../../Tools/Import-CardDeck.py) | 原样导入卡组 PNG 与 PSD，建立无压缩 Sprite 元数据，保留已有文件和 GUID。 | PNG 到 Resources/JourneyUI/CardDeck，PSD 到 ArtSource/CardDeck；清单在 outputs/card-slot-upgrade。 |
| [Use-CardBrandImage.py](../../Tools/Use-CardBrandImage.py) | 从用户原闪卡裁切透明“浮生六阶”图片字及两个箭头，将 CardSlot/Brand 改为标准 Image，并按原图相对位置及大小对齐；其余 TMP 不变。 | 显式运行；已有标题图片不覆盖，后续在 Brand 的 Source Image 调整。 |
| [Restyle-MainMenuTitle.py](../../Tools/Restyle-MainMenuTitle.py) | 提取已确认卡背中的白色书法字形，制作 #B9854B 纯色文字与白色外沿的透明主菜单标题。 | 默认仅输出预览；加 --install 显式替换 TitleLogo.png，保留元数据、引用与预制体布局；原图备份和预览位于 outputs/main-menu-title-ochre。 |
| [Upgrade-CardSlot.ps1](../../Tools/Upgrade-CardSlot.ps1) / [Upgrade-CardSlot.cs](../../Tools/Upgrade-CardSlot.cs) | 隔离 Unity 工程中一次性升级现有 CardSlot 分层卡面，验证六时期、MiSansRegularSDF、按钮、布局保留及重复执行保护。 | 加 -InstallValidatedAssets 安装验证后的卡片和缺失目录；保留书本、字库和之后的手工修改。 |
| [JourneyFlashcardItemView.cs](../Script/Runtime/UI/JourneyFlashcardItemView.cs) | 保存闪卡列表项的按钮、标题、未解锁提示和选中标记。 | 挂在 FlashcardListItem.prefab 根节点；图鉴按走向数量实例化并复用，反复打开不会重复创建。 |

### 人生抉择

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [LifeEventDirector.cs](../Script/Runtime/Events/LifeEventDirector.cs) | 按进度或实体触发器打开抉择，确认后记录本轮选择并应用走向/增益，继续时直接恢复并提供保护，无倒计时；支持纯预览。 | 会话自动添加；Schedule By Progress 默认开启。幼年、老年不触发正式抉择；事件期间暂停游戏推进。不要用旧 Answer 问答替代。 |
| [LifeEventState.cs](../Script/Runtime/Events/LifeEventState.cs) | 声明本轮选择记录、待选快照和防重复提交数据；Commit 将一个待选事件写入本轮历史。 | 纯内存数据，不挂载、不跨局读档。重生/返回主菜单后由会话清空当前人生记录。 |
| [LifeEventSettings.cs](../Script/Runtime/Events/LifeEventSettings.cs) | 声明三类抉择、增益类型、事件与三个选项；校验ID唯一性及内容。 | Assets/Resources/LifeEventSettings.asset：四个时期各3个事件；kind 依次 StageBenefit/Direction/DemonBenefit，triggerProgress 默认.15/.35/.58；options 必须3项。走向填 routeId，增益填 benefit/benefitAmount。 |
| [LifeEventTrigger.cs](../Script/Runtime/Events/LifeEventTrigger.cs) | 可选实体事件范围：追踪玩家进入/离开，向Director提出请求，并显示范围Gizmo。 | 手动触发模式时挂在安全区域，BoxCollider2D 勾 Is Trigger；eventId 选事件库ID，requireGrounded 控制落地要求，reserveFlatGround+safePadding 仅在程序地形模式预留平地。自动模式无需重新布点。 |

### 走向与闪卡

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyFlashcardCollection.cs](../Script/Runtime/Routes/JourneyFlashcardCollection.cs) | 本次应用会话内记录走向闪卡 ID，去重；正式、测试、烟测分别用内存集合。 | 静态工具无需挂载。Clear 清当前集合，ResetSession 清所有集合；每次启动/进入 Play 自动清空，不使用 PlayerPrefs 或文件。 |
| [JourneyFlashcardPanel.cs](../Script/Runtime/Routes/JourneyFlashcardPanel.cs) | 绑定双页签书本、翻页、锁定收录条件、仅已收录卡片的 3D 展示、人物与 Boss 数量；兼容旧二维详情和列表视图。 | JourneyRouteRuntime 自动添加；进入时期和完成 Boss 的收录键共用会话内存集合。关闭展示返回原页；仅更新数据和可见性，不重排节点。编辑器／开发构建按 View 开关预解锁 Base Cards 对应 stage_0～5，或旧 stage_0 单卡；正式非开发构建不执行。 |
| [JourneyRouteRuntime.cs](../Script/Runtime/Routes/JourneyRouteRuntime.cs) | 应用第二抉择角色替换与卡片解锁；管理本阶段保护次数、预警加时、恢复保护；阶段切换重置临时增益。 | 会话自动添加。CurrentRoute 只在当前阶段有效；ProtectionCharges、WarningBonusSeconds、RecoveryGraceSeconds 为运行状态，配置值来源于事件选项。增益不会恢复年龄已失去的动作。 |
| [JourneyRouteSettings.cs](../Script/Runtime/Routes/JourneyRouteSettings.cs) | 定义走向ID、适用时期、标题描述、闪卡图片、角色图片/动画/纯视觉预制体与主题色，并校验重复ID。 | Assets/Resources/JourneyRouteSettings.asset；routeId 与第二抉择 option.routeId 一致。cardSprite 是整张卡面；characterSprite 是透明角色；样例复用时usesPreviewArt为true，正式替换后关闭；lockedSilhouette配置统一未解锁轮廓；characterVisualPrefab 只能有视觉，不能含刚体、碰撞器或玩家脚本。 |

### Boss遭遇

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyBossController.cs](../Script/Runtime/Encounters/JourneyBossController.cs) | 幽灵探头、靠近、悬浮、出招与缩小淡出；通关让路，不受伤、不需要玩家射击。 | 遭遇控制器自动创建 SpriteRenderer+此组件；外观高度/颜色/入退场秒数读Boss配置。旧 Health/TakeHit 接口仅兼容，不产生血条或击杀。 |
| [JourneyDemonAttack.cs](../Script/Runtime/Encounters/JourneyDemonAttack.cs) | 一次危险的预告→生效→清理生命周期；地面标记和叹号先出现，再生成阴影或移动水弹。 | Boss 自动创建；读取对应 JourneyDemonDefinition 与 JourneyDemonStrike。按 LaneIndex 过滤实际判定，预告/图片按远近道偏移。 |
| [JourneyDemonHitbox.cs](../Script/Runtime/Encounters/JourneyDemonHitbox.cs) | 将阴影障碍触发器 Enter/Stay 转交当前攻击拥有者，统一处理状态、跑道与危险判定。 | JourneyDemonAttack 自动添加；不单独配置，不要挂在普通地面。攻击退场后碰撞器失效。 |
| [JourneyDemonPatterns.cs](../Script/Runtime/Encounters/JourneyDemonPatterns.cs) | 纯规则生成单次攻击计划：目标跑道、位置、宽高、低障碍或水弹及速度；保证一轮只威胁单道。 | 纯代码，不挂载。调整出招组合改 Build 规则；数值必须适配当期剩余能力，不能要求青年冲刺或中年二段跳。 |
| [JourneyDemonSettings.cs](../Script/Runtime/Encounters/JourneyDemonSettings.cs) | 声明 Boss 生命周期和每个心魔的预告、持续、恢复、入退场、图片与文案。 | Assets/Resources/JourneyDemonSettings.asset；四个条目 Fear/Anxiety/Confusion/Pressure，默认.72入场/.94退场。sprite 暂共用幽灵，projectileSprite 配水弹；warningSeconds≥1，visualHeight 控显示尺寸。幼年/老年无Boss。 |
| [JourneyEncounterDirector.cs](../Script/Runtime/Encounters/JourneyEncounterDirector.cs) | 按路程进入 Boss 遭遇、驱动入场/活动/退场与通过结算；清理攻击；不再挡住玩家前进。 | 会话为当前关卡自动创建 Journey Encounters 并初始化。阶段 demon 关联同类型配置；MovementLimit 不再限制移动。SynchronizeProgressForTesting 供安全进度传送重置遭遇。 |

### Boss水弹

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyProjectile.cs](../Script/Runtime/Combat/JourneyProjectile.cs) | Boss 喷出的移动水弹；运动、寿命、跑道筛选和命中清理，已不再是玩家武器。 | JourneyDemonAttack 自动创建 Kinematic Rigidbody2D+Trigger；图片读Boss projectileSprite。与物理地面共用高度，仅视觉偏移跑道，判定先检查LaneIndex。 |

### 关卡生成

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [ChunkSpawner.cs](../Script/Runtime/Generation/ChunkSpawner.cs) | 场景持有片段目录与加载参数；正式时期启动 LifeCourseGenerator，目录全组走完一次，可组内洗牌；默认按实际背景边缘自动拼接。 | 六阶段场景原 ChunkSpawner 对象：difficultyLevels/chunks、appearanceCount建议1；connectByEdges显示“按边缘自动拼接”，允许不同宽度；spawnDistance/chunkStartLocalX仅作固定模式或测量失败备用。spawnOffset预载距离，initialChunkCount≥1，initialSpawnPosition为首块根坐标；playerStartInset为实际左端内侧出生距离；Scene显示出生标线；keepBehindChunks保留后段，shuffleWithinGroups可选；convertObstaclesToLanes与laneAssignment配置普通障碍跑道。 |
| [JourneyChunkBounds.cs](../Script/Runtime/Generation/JourneyChunkBounds.cs) | 测量预制体相对根节点的实际左右边缘；优先主要背景，再取 Ground 碰撞、图片与备用值。 | 由布局与Inspector调用，无需挂载；支持镜像和缩放，忽略障碍、隐藏图片与小装饰；按 Sprite 矩形测量，不裁透明像素，不调整上下高度或块内间距。 |
| [JourneyChunkLayout.cs](../Script/Runtime/Generation/JourneyChunkLayout.cs) | 运行与编辑器共用的确定性目录布局，按各段实际宽度累计边界、根坐标、出生、终点和总距离；支持不同宽度、重复及洗牌。 | 生成器初始化时构建，修改预制体或目录后需重新运行；IndexAt按实际边界查所在片段，末尾保护段不计入总长；无需挂载。 |
| [JourneyGenerationSettings.cs](../Script/Runtime/Generation/JourneyGenerationSettings.cs) | 程序地形的密度、障碍权重、阶段掩码、出现进度、恢复距离与图片。 | Assets/Resources/JourneyGenerationSettings.asset；tuning.rules 仅普通障碍。主要用于关闭usePrefabChunks后的备用模式，不能代替场景中的预制体目录。 |
| [JourneyHazard.cs](../Script/Runtime/Generation/JourneyHazard.cs) | 普通等待门的预告、危险窗口与安全间隙，持续触发危险判定；按laneIndex筛选跑道。 | 程序Gate自动添加；laneIndex=-1两道、0近道、1远道。普通目录中独立Obstacle由JourneyLaneHazard转换；Ground/Hole地形继续两道共用。 |
| [JourneyLaneHazard.cs](../Script/Runtime/Generation/JourneyLaneHazard.cs) | 普通预制体与程序障碍的双跑道判定：killOnTouch 开启使用致命 Trigger，关闭使用同道实体支撑与阻挡；异道忽略实体碰撞。保留原始图片与摆放位置，不再生成跑道偏移代理；含子碰撞 relay 和跑道分配规则。 | 具体障碍可手动添加“浮生六阶/障碍跑道”，laneSelection 选择近道、远道、两道或自动分配；手动选择优先于生成器，片段复用不覆盖。两道模式只改变两道判定，图片不复制、不偏移。显式选择可转换本体旧 Ground/Hole 碰撞，Ground/Hole 子物体仍排除；两道共用基础地面不要挂此组件。生成器也可自动给非 Ground 的 Obstacle 添加组件，自动分配跟随 ChunkSpawner.laneAssignment。killOnTouch 默认开启，Inspector 显示“碰到即死亡”，手动开关不受生成器覆盖。Level2/Chunk01 五个凸起物为近道、死亡关闭，Dead 两道、死亡开启，Square 保留实体地面。程序 Step/Ceiling 沿用自动分配。 |
| [JourneyLaneHazardEditor.cs](../Editor/JourneyLaneHazardEditor.cs) | 单个或多选物件的中文“所属跑道”下拉框、“碰到即死亡”开关与配置说明。 | Editor 专用；停止 Play 后在具体障碍上修改并保存预制体，运行时显示当前生效跑道。 |
| [JourneyObstacleLaneValidation.cs](../Editor/JourneyObstacleLaneValidation.cs) | 在隔离工程验证真实 Chunk01 的跑道配置、致命触发、关闭死亡开关后的站立与跳跃、异道无阻挡和复用保留。 | outputs/character-clarity/run-qa.ps1 -ObstacleLanes；报告在 outputs/obstacle-lanes。 |
| [JourneyObstacleSpawner.cs](../Script/Runtime/Generation/JourneyObstacleSpawner.cs) | 普通程序障碍专用对象池，按种类租出/归还，统计已建与已用数量；Boss不入此池。 | LifeCourseGenerator 自动添加；Rent/ReleaseSegment 管理生命周期，普通玩家无需手挂。 |
| [JourneyObstacleView.cs](../Script/Runtime/Generation/JourneyObstacleView.cs) | 为池中普通障碍设置碰撞、图片、尺寸、位置和Gate预告；复用时恢复状态。 | JourneyObstacleSpawner 自动创建。Step/Ceiling由JourneyLaneHazard按单道Trigger判定；Gate由JourneyHazard按跑道预警与判定；Gap保持双道共用沟坑。 |
| [JourneyPrefabPlan.cs](../Script/Runtime/Generation/JourneyPrefabPlan.cs) | 纯选片规则：SegmentCount计算一次完整目录的总段数；Resolve按appearanceCount访问每组各项，支持确定性洗牌和旧模式循环。正式时期只走一次目录。 | 不挂载。输入片段索引、组大小、次数和本轮种子；不依赖全局Random或对象池加载先后。修复旧版永久重复最后一组的问题。 |
| [JourneyRoutePlan.cs](../Script/Runtime/Generation/JourneyRoutePlan.cs) | 程序地形备用模式的确定性路段规划；决定低台阶、沟、等待门和低顶，限制在阶段可用能力内。 | 不挂载。配置来自JourneyGenerationSettings与阶段Profile；保留开头/结尾、回忆、恢复路段和Boss区域的平地。它不决定玩家人生走向。 |
| [LifeCourseGenerator.cs](../Script/Runtime/Generation/LifeCourseGenerator.cs) | 流式搭建与回收片段、对象池、按实际边缘布局计算距离/进度/终点、回忆点；保留预制体原始地形与美术，支持测试传送。 | ChunkSpawner 自动添加。默认使用预制体并按左右边缘自动衔接；关闭connectByEdges恢复固定间距，关闭usePrefabChunks用程序地形。出生以实际左端内侧为0米，不生成前置复制块；不补预制体缺失的地面碰撞。SeekProgress 只在Editor/开发构建开放、待选事件中拒绝；先重建目的地再落地并重置Boss。 |

### 回忆及旧片段收集物

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [Coin.cs](../Script/Runtime/Collectibles/Coin.cs) | 旧片段装饰性收集物；接触Player后隐藏，池复用时重新启用，没有货币/装备成长。 | 保留原预制体上的Trigger配置；若不需要可删片段中的Coin对象；新闪卡走向不使用金币。 |
| [JourneyMemory.cs](../Script/Runtime/Collectibles/JourneyMemory.cs) | 收集当前阶段的回忆光点，按slot记录本次人生并显示阶段回忆文字。 | 生成器自动挂在回忆Trigger；slot 0..2对应阶段memories数组。回忆不构成人生续档。 |
| [SpeedUp.cs](../Script/Runtime/Collectibles/SpeedUp.cs) | 旧演示临时加速道具；正式人生阶段Start时自动禁用，防止越过年龄能力边界。 | 仅兼容旧资源，不给新关卡添加。旧参数speedBoost/Duration/prop不影响正式人生能力。 |

### 镜头与表现

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [CameraFollow.cs](../Script/Runtime/Presentation/CameraFollow.cs) | LateUpdate 平滑跟随玩家X，固定Y/Z；视野比例变化时立即重新对齐，每帧强制左边界，暂停也生效；支持传送后立即对齐。 | 挂主相机，target由生成器对准玩家；smoothing调正常跟随速度，offset.x调前方视野，minPosition.x调最左位置；SetCourseStart设置实际背景左端，按窗口比例重算边界，防止左侧露蓝及窄窗口角色出画。 |
| [InfiniteBackground.cs](../Script/Runtime/Presentation/InfiniteBackground.cs) | 重复生成并滚动背景，补齐横向视野并回收离屏背景。 | 程序地形备用模式自动创建，backgroundPrefab来自阶段配置；普通预制体模式已有景观，不额外生成第二套地平线。 |
| [JourneyBackgroundAlignment.cs](../Script/Runtime/Presentation/JourneyBackgroundAlignment.cs) | 记录现有景观边界并将正交相机裁入原画范围，保留原场景图片布局。 | 生成器在识别出的既有背景SpriteRenderer上自动添加；相机orthographicSize只能缩小到图片范围内。 |
| [JourneyLaneRails.cs](../Script/Runtime/Presentation/JourneyLaneRails.cs) | 两条向右的水平射线，分别指定近道、远道的脚底基线，Scene 中显示彩色射线和方向。 | 六阶段场景的“跑道射线”根物体；nearRay / farRay 引用下面两个子物体。拖动子物体 Y 独立调整角色与Boss预告高度，普通障碍图片位置不变。showInGame 控制运行参考线；rayLength 仅控制 Scene 显示长度。 |
| [JourneyLaneGuide.cs](../Script/Runtime/Presentation/JourneyLaneGuide.cs) | 在镜头范围内画两条轻量地面参考线，并突出当前跑道，帮助看清前后道视觉位置。 | 关卡生成器初始化后自动挂在LifeCourseGenerator对象；高度读取PlayerController.GetLaneHeight，跟随场景射线，不添加第二套物理地面。 |
| [JourneyLaneRailsEditor.cs](../Editor/JourneyLaneRailsEditor.cs) | 射线使用说明、近远道选择按钮、Scene 垂直拖动手柄和快捷菜单。 | Editor 专用；菜单“浮生六阶/选择跑道射线”选中当前场景的根物体。停止 Play 后调整并保存场景可永久保留。 |
| [JourneyPresentation.cs](../Script/Runtime/Presentation/JourneyPresentation.cs) | 死亡时逐渐降低饱和度和音量，管理运行时URP后处理并在销毁时恢复原相机设置。 | 会话自动加到主相机，需URP相机支持；deathFadeSeconds在总配置调整。主音量读取runner.journey.volume设置。 |
| [ChunkLaneLines.cs](../Script/Runtime/Presentation/ChunkLaneLines.cs) | 压暗另一条跑道：远道时显示近道阴影 Line1，近道时显示远道阴影 Line2；同步所有地图块。 | 挂在 `Childhood/Chunk01.prefab` 根节点。Line1／Line2 绑定第一块地图，Additional Line1／Additional Line2 数组绑定后续地图阴影；OnEnable 重新同步，保留所有手动外观和布局。 |

### 声音

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [CollisionSound.cs](../Script/Runtime/Audio/CollisionSound.cs) | 障碍碰到Player时播放指定索引的音效。 | 按需挂带实体Collider2D的物体，soundIndex对应SoundManager.sounds；不是Boss预告系统。 |
| [SoundManager.cs](../Script/Runtime/Audio/SoundManager.cs) | 常驻音效播放器；支持按名称或列表索引播放AudioClip及调整音量。 | 原SoundManager预制体，需AudioSource；sounds列表配置唯一name与clip，volume调音量。保留一份单例。 |

### 仅内存的人生数据

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyRunState.cs](../Script/Runtime/Core/JourneyRunState.cs) | 当前人生阶段、回忆、抉择、心魔结果和计时的临时状态。 | 不挂载，无序列化存档、Load/Write/Persist 或检查点字段；NewJourney/RestartCurrentStage/DebugEnterStage 都创建全新状态，回菜单后丢弃。 |

## 旧资源兼容脚本

以下文件保留原 GUID，避免原场景与预制体出现 Missing Script。除 JourneyLegacyIsolation 仍主动隔离旧流程外，它们不应作为新玩法组件继续添加。旧 UI 由主线隐藏；旧 Boss、能量、伤害和结尾入口在正式流程隔离。

| 脚本 | 原用途 | 当前处理与旧配置 |
| --- | --- | --- |
| [FloatInScreenArea2D.cs](../Script/Legacy/Collectibles/FloatInScreenArea2D.cs) | 旧漂浮拾取物：跟随玩家FloatPoint，碰到NPC替换图片。 | Legacy兼容，不给新玩法添加；旧字段floatSpeedX/Y、floatRange、followSpeed、newSprite仅旧预制体使用。 |
| [Boss.cs](../Script/Legacy/Combat/Boss.cs) | 旧Boss跟随玩家并定时生成障碍的原型。 | Legacy兼容；正式关卡和克隆片段被JourneyLegacyIsolation停用。不要再挂到新Boss或Chunks。 |
| [Bossapper.cs](../Script/Legacy/Combat/Bossapper.cs) | 旧触发器进入时激活子Boss并关闭自身。 | Legacy兼容；正式流程停用，不要放到新Boss入场路径。 |
| [BossHealth.cs](../Script/Legacy/Combat/BossHealth.cs) | 旧Boss血量、受击闪烁与掉落物逻辑。 | Legacy兼容，正式流程停用。新Boss没有血量/掉落/击杀，不配置health或spawnPrefab。 |
| [EnergyCollector.cs](../Script/Legacy/Combat/EnergyCollector.cs) | 旧能量收集满后生成攻击物。 | Legacy兼容，正式流程停用；maxEnergy/prefabToSpawn/spawnPosition只服务旧演示，不添加新关卡。 |
| [ForwardMovement.cs](../Script/Legacy/Combat/ForwardMovement.cs) | 旧障碍按固定方向移动，到时销毁。 | Legacy兼容；如原资源仍引用会保留，moveSpeed/moveDirection/destroyTime为旧配置，新Boss水弹改用JourneyProjectile。 |
| [ObjectDamage.cs](../Script/Legacy/Combat/ObjectDamage.cs) | 旧玩家攻击体命中Enemy后扣BossHealth并隐藏。 | Legacy兼容，正式流程停用；不用于新Boss机制。 |
| [AnswerSO.cs](../Script/Legacy/Data/AnswerSO.cs) | 旧四选一答题题干、KeySO答案与正确标记。 | Legacy数据，旧Answer1/2资源引用保留；新三抉择使用LifeEventSettings，不再新增AnswerSO。 |
| [GameManager.cs](../Script/Legacy/Flow/GameManager.cs) | 旧关卡计时与通关面板。 | Legacy兼容，正式会话隔离该组件；timeText/gameVictoryPanel不驱动当前阶段结束。 |
| [GameOver.cs](../Script/Legacy/Flow/GameOver.cs) | 旧通关触发器；正式阶段转交会话CompleteStage，非正式演示转交旧GameManager。 | Legacy桥接，不给新片段添加终点触发器；当前主线按进度与Boss通过条件收束。 |
| [JourneyLegacyIsolation.cs](../Script/Legacy/Flow/JourneyLegacyIsolation.cs) | 主动隔离旧Boss、血量/能量/伤害、旧计时和旧结尾/相机触发器，避免两套逻辑同时运行。 | 虽然位于Legacy目录，但当前主线仍主动调用Apply/ApplyRoot；静态工具不用挂载，不要移除。 |
| [LoadingScene.cs](../Script/Legacy/Flow/LoadingScene.cs) | 旧场景加载页进度条和最短显示时长，附LoadingSceneData目标场景索引。 | Legacy兼容；loadingSlider/loadingText/minDisplayTime仅原Loading场景使用，正式会话直接异步加载时期场景。 |
| [StartGame.cs](../Script/Legacy/Flow/StartGame.cs) | 旧开始/退出按钮桥接。正式项目检测到会话后走新人生入口；旧演示仍能走场景索引。 | Legacy兼容，不配置新的开始菜单；原startButton/exitButton与场景索引保留给旧资源。 |
| [TheEnd.cs](../Script/Legacy/Flow/TheEnd.cs) | 旧终点触发器，进入后尝试结束/跳转后续关卡。 | Legacy兼容，正式流程停用；不要给新Chunks添加。 |
| [BarrierStart.cs](../Script/Legacy/Level/BarrierStart.cs) | 旧落物触发器：开始时清刚体速度，玩家进入后开启rbs重力。 | Legacy兼容，仅原预制体配置rbs；不要与新Boss预告攻击重叠。 |
| [Customsclearance.cs](../Script/Legacy/Level/Customsclearance.cs) | 旧过关时取消相机跟随。 | Legacy兼容，正式流程停用；新流程相机始终由CameraFollow和会话掌控。 |
| [DetachChild.cs](../Script/Legacy/Level/DetachChild.cs) | 旧触发器将指定子物体脱离父节点后销毁自身。 | Legacy兼容，正式流程停用；objectToDetach仅原资源使用，避免破坏新片段对象池。 |
| [Hole.cs](../Script/Legacy/Level/Hole.cs) | 只保留旧revivePoint序列化引用，实际跌落判定交给玩家。 | Legacy兼容，无复活/检查点功能；新设计死亡后重活一世。 |
| [LegacyChunkStreamer.cs](../Script/Legacy/Level/LegacyChunkStreamer.cs) | 非正式演示场景的旧随机分块加载器，过滤嵌入Boss预制体。 | 仅ChunkSpawner在不属于六个人生场景时才创建；正式主线用LifeCourseGenerator。不要再手挂第二个生成器。 |
| [MoveBarrier.cs](../Script/Legacy/Level/MoveBarrier.cs) | 旧障碍向左移动并在destroyTime后销毁。 | Legacy兼容；仅原资源保留moveSpeed/destroyTime，不用于新Boss。 |
| [Movebleobstacles.cs](../Script/Legacy/Level/Movebleobstacles.cs) | 旧玩家触发后向左运动一段时间的障碍。 | Legacy兼容；原moveSpeed/moveDuration保留，新增关卡优先统一普通障碍或Boss攻击。 |
| [ResetObstaclePosition.cs](../Script/Legacy/Level/ResetObstaclePosition.cs) | 旧对象启用/关闭时恢复指定位置与旋转，支持池中障碍复位。 | Legacy兼容；useInitialPosition选择记录初始位姿，否则用targetPosition/targetRotation。只保留原资源挂载。 |
| [Answer.cs](../Script/Legacy/UI/Answer.cs) | 旧随机题目、四个答案按钮和答对/答错面板。 | Legacy兼容，原AnswerSO/文本/面板引用保留；新人生三次抉择不使用此组件。 |
| [GameOverUI.cs](../Script/Legacy/UI/GameOverUI.cs) | 旧失败菜单和重启/退出按钮桥接。正式人生重启转交重活一世。 | Legacy兼容，旧Canvas隐藏；新死亡界面由JourneyUI生成，不再提供原地续档。 |
| [HealthBar.cs](../Script/Legacy/UI/HealthBar.cs) | 旧Boss血条和延迟条UI。 | Legacy兼容，正式关卡关闭，不给新Boss添加；BossHealthCurrent/Max不决定挑战完成。 |
| [PuaseUI.cs](../Script/Legacy/UI/PuaseUI.cs) | 旧暂停与倒计时界面桥接；保留原拼写类名以维持序列化绑定。 | Legacy兼容，正式关卡停用；新暂停由会话+JourneyUI控制，不给新Canvas添加。 |

## 编辑器脚本

Transform 方向微移使用方法见 [Transform微移工具使用指引](Transform微移工具使用指引.md)。

少年默认角色已接入按物理状态切换的跳跃动画。配置和测试见 [少年跳跃帧素材使用指引](少年跳跃帧素材使用指引.md)。

| 脚本 | 具体作用 | 打开方式与配置 |
| --- | --- | --- |
| [BatchRenameTool.cs](../Editor/BatchRenameTool.cs) | 按前缀与序号批量重命名Project中选中的资源，保留Unity资源GUID。 | 菜单 工具/批量重命名工具；设置资源前缀、起始数字后执行。编辑器窗口，不挂载。 |
| [TransformNudgeEditor.cs](../Editor/TransformNudgeEditor.cs) | 保留原生 Transform / Rect Transform Inspector，默认显示上下左右微移按钮；可输入任意正数步长，默认 0.5，按方向对齐到下一个刻度；支持多选、撤销和 Prefab 覆盖。 | 选中物体自动显示，无需挂载。“移动步长”输入距离，“方向微移”开关控制显示；普通物体使用本地 Position，UI 使用 Anchored Position。 |
| [BoyJumpValidation.cs](../Editor/BoyJumpValidation.cs) | 验证默认少年跳跃的 8 帧资源、状态机、统一比例和脚底轴心；隔离运行测试覆盖暂停、二段跳、落地打断、换道、待机/跑步恢复与重开。 | 菜单 浮生六阶/角色/验证少年跳跃资源；运行测试使用隔离副本的 RunPlaytest，带 -boyJumpOutput 参数。无需挂载。 |
| [BoyActionsValidation.cs](../Editor/BoyActionsValidation.cs) | 少年换道/滑铲的资源及实际运行验证：36 帧、换道中点判定、暂停、输入排队、滑铲碰撞体、低顶起身保护、跳跃打断和重开。 | 菜单“浮生六阶/角色/验证少年换道与滑铲资源”检查资源；隔离工程用 BoyActionsValidation.Run 做运行测试。 |
| [JourneyStageAnimationValidation.cs](../Editor/JourneyStageAnimationValidation.cs) | 验证五个新阶段的专属预制体与场景绑定、239 张图片、37 个动画片段、尺寸轴心、爬行/跑步/行走、换道、已有跳跃/滑铲、暂停、走向隔离与重开。 | 菜单“浮生六阶/角色/验证五阶段专属动画”检查资源；隔离运行使用 outputs/character-clarity/run-qa.ps1 -StageAnimations。无需挂载。 |
| [BatchTextureSetting.cs](../Editor/BatchTextureSetting.cs) | 批量设置选中贴图的Mipmap和压缩导入参数并重新导入。 | 菜单 工具/批量贴图参数设置；先选贴图，再选Mipmap/压缩。2D UI图通常关闭Mipmap；该工具不切换Sprite模式。 |
| [JourneyChunkSpawnerEditor.cs](../Editor/JourneyChunkSpawnerEditor.cs) | ChunkSpawner专用Inspector：自动拼接开关、实际边缘/宽度/测量依据、目录检查、12段顺序预览、实时组与池统计、下一段/起点测试。 | 选中场景ChunkSpawner自动显示；自动模式禁用固定长度与固定左端编辑；播放中先完成抉择再跳段。参数保存应在非播放模式完成。 |
| [JourneyChunkEdgesValidation.cs](../Editor/JourneyChunkEdgesValidation.cs) | 自动拼接专项检查，覆盖六时期实际边缘、变宽片段、镜像、偏移根节点、隐藏/障碍排除、重复/洗牌、前后传送、对象池、出生与终点，并保存接缝对比图。 | 执行outputs/character-clarity/run-qa.ps1 -ChunkEdges，在独立Unity副本运行；输出outputs/chunk-edges，成功标记CHUNK EDGES VALIDATION PASSED；不挂载。 |
| [JourneyMobileLayoutValidation.cs](../Editor/JourneyMobileLayoutValidation.cs) | 手机适配检查；同文件 JourneyEventCardValidation 验证三选一预制体保存重载、用户布局样式保留、触控、确认、长文滚动、预览隔离并输出渲染图。 | 执行outputs/character-clarity/run-qa.ps1 -MobileLayout 或 -EventCards；隔离Unity副本运行，分别输出outputs/mobile-layout、outputs/event-choice-ui；模拟安全区不代替真机验证，不挂载。 |
| [JourneyEventPanelPrefabBuilder.cs](../Editor/JourneyEventPanelPrefabBuilder.cs) | 三选一 UI 预制体的首次创建与打开入口，建立英文节点、中文字体和序列化绑定。 | 菜单“浮生六阶/UI/打开三选一界面预制体”，打开 Assets/Prefabs/UI/EventChoicePanel.prefab。资源存在时只打开，不重新生成；已修改的预制体不会被工具覆盖。BuildBatch 用于隔离副本首次制作。 |
| [JourneyUIPrefabBuilder.cs](../Editor/JourneyUIPrefabBuilder.cs) | 首次创建缺失的 13 个界面、闪卡列表项和资源目录，使用英文节点与项目中文字体。 | 菜单“浮生六阶/UI/打开界面预制体文件夹”和“创建缺失的界面预制体”；已有资源不覆盖，不自动执行。BuildBatch 只用于隔离工程首次制作。 |
| [JourneyUIPrefabValidation.cs](../Editor/JourneyUIPrefabValidation.cs) | 检查预制体保存重载、改名后绑定、样式保留、游戏按钮流程、音量、翻页、按住释放、图鉴复用与 52 组横屏安全区渲染。 | 执行 outputs/character-clarity/run-qa.ps1 -UIScreens -QaDirectory UIPrefabsQA，输出 outputs/ui-prefabs；仅在隔离副本运行。用户修改的三选一缺失引用作为既有问题记录，不计入这 13 个界面的通过范围。 |
| [JourneyCollectionBookBuilder.cs](../Editor/JourneyCollectionBookBuilder.cs) | 首次创建书本与分层卡面预制体，配置图像导入，显式接入图鉴目录；已有预制体不覆盖。 | 菜单“浮生六阶/UI/创建并接入书本图鉴”；命令行由 Tools/Build-CollectionBook.ps1 在隔离副本执行。翻页使用正方形弯箭头，左右镜像；配套 ClosedBook 图片一并作为 Sprite 导入。 |
| [JourneyCollectionBookValidation.cs](../Editor/JourneyCollectionBookValidation.cs) | 检查书本绑定、生成工具保留已有资源、入口返回、页签与指针点击、翻页、解锁和多尺寸渲染。 | Tools/Build-CollectionBook.ps1；输出 outputs/collection-book；包含进入时期与走过 Boss 的实际收录验证。 |
| [JourneyCharacterClarityValidation.cs](../Editor/JourneyCharacterClarityValidation.cs) | 角色图片清晰度专项检查，比较大图与小图的导入、显示高度、脚底位置、换道及渲染结果。 | outputs/character-clarity/run-qa.ps1，或加-Compact验证256像素版；在隔离Unity副本运行，结果保存于outputs/character-clarity；不挂载。 |
| [JourneyLaneRailsValidation.cs](../Editor/JourneyLaneRailsValidation.cs) | 验证射线独立改变角色、Boss攻击与水弹的高度；普通障碍保持原位，同时保持物理落脚与碰撞配置。 | outputs/character-clarity/run-qa.ps1 -LaneRays；报告及截图在outputs/lane-rays，使用隔离Unity副本；不挂载。 |
| [JourneyPrefabValidation.cs](../Editor/JourneyPrefabValidation.cs) | 原预制体烟测名称的兼容入口，现在转发统一新人生烟测。 | 不挂载；旧 -executeMethod JourneyPrefabValidation.RunSmoke 调用仍有效，推荐使用统一Run-JourneySmoke脚本。 |
| [JourneyRouteTools.cs](../Editor/JourneyRouteTools.cs) | 走向资源Inspector与校验入口，播放中打开图鉴；安全清空隔离测试收藏。 | 菜单 Life Journey/走向与闪卡。清空测试图鉴只在测试人生可用；新增正式角色和卡面后关闭usesPreviewArt，lockedSilhouette配置统一未解锁轮廓。 |
| [JourneySystemsMigration.cs](../Editor/JourneySystemsMigration.cs) | 从六场景现有预制体同步阶段美术引用，保留片段目录；校验脚本GUID与关卡绑定。 | 菜单 Life Journey/Sync Stage Art References (Preserve Chunks) 与 Audit Script And Scene Bindings；仅退出运行并保存场景后执行。会写配置/场景，不是常规启动必需。 |
| [JourneyValidation.cs](../Editor/JourneyValidation.cs) | 当前版本内容校验与隔离Unity完整流程烟测：主线、抉择/角色/图鉴、Boss、重生和片段回收。 | 菜单 Life Journey/Validate Campaign；自动烟测由 Tools/Run-JourneySmoke.ps1 在隔离副本调用RunSmoke，正式收藏不会被覆盖。 |
| [JourneyViewDiagnostics.cs](../Editor/JourneyViewDiagnostics.cs) | 记录当前画面的相机/物体边界等诊断数据并截图。 | 菜单 Life Journey/诊断/记录当前游戏画面；输出到Logs中诊断文件与截图，不改关卡。 |
| [JourneyWorkbench.cs](../Editor/JourneyWorkbench.cs) | 集中配置与测试窗口，可选择时期从起点启动，内嵌五种配置资源Inspector并保存。 | 菜单 浮生六阶/配置与测试台；修改资源须退出播放，点击保存配置资源。可打开主测试手册。 |
| [LifeEventTools.cs](../Editor/LifeEventTools.cs) | 事件库中文分组和时期筛选、中文抉择次序/用途/百分比、选项与增益配置；触发器中文下拉框和Scene标注、预览/验证工具、创建实体点。 | 菜单 Life Journey/人生事件 及 GameObject/Life Journey/人生事件点；“出现进度（%）”直接填35表示35%，点击保存抉择配置。高级折叠保留原始数组编辑。默认自动进度模式无需场景点；手动模式只在童年到中年使用C/T/Y/M01..03。 |
| [LifeEventValidation.cs](../Editor/LifeEventValidation.cs) | 校验12抉择、36选项、走向ID引用及角色图片配置；旧RunSmoke入口转发统一主线烟测。 | 菜单 Life Journey/人生事件/验证抉择走向与闪卡；不挂载。完整流程使用JourneyValidation/Run-JourneySmoke.ps1。 |

## 书本图鉴美术整理工具

| 脚本 | 作用 | 使用方式 |
| --- | --- | --- |
| [JourneyBookOpening.cs](../Script/Runtime/UI/JourneyBookOpening.cs) | 管理CloseBook的标准Animator播放和完成后切换OpenBook、BookContent；中断关闭取消，重新进入从头播放，使用不受暂停影响的时间。 | 挂在CollectionBook根节点；Inspector绑定两个书本、内容、Animator和动画；Playback Speed调速。只修改Sprite播放与可见性，不重排布局。 |
| [JourneyBookOpeningTools.cs](../Editor/JourneyBookOpeningTools.cs) | 显式给现有预制体接入12帧动画、控制器与节点引用，一次性对齐末帧，不重建层级。 | 菜单浮生六阶/UI/接入已有书本开启动画；绑定完整后不覆盖手工修改。 |
| [JourneyBookOpeningValidation.cs](../Editor/JourneyBookOpeningValidation.cs) | 在隔离工程验证原层级保留、重复安装、12帧编辑曲线、暂停播放、中途关闭重开、最后一帧渲染衔接和RectTransform保留。 | Tools/Test-CollectionBookOpening.ps1；输出outputs/collection-book-opening。 |
| [Test-CollectionBookOpening.ps1](../../Tools/Test-CollectionBookOpening.ps1) | 复制当前工程到隔离QA副本，执行开书验证，并可安装验证后的动画及预制体绑定。 | 加-InstallValidatedAssets安装；源预制体检查期间变化则停止，保护后续编辑。 |

| 脚本 | 作用 | 使用方式 |
| --- | --- | --- |
| [Prepare-CollectionBookOpening.py](../../Tools/Prepare-CollectionBookOpening.py) | 从已确认的开书过渡图整理12张透明Sprite，校准书脊和右页位置，输出GIF、合图、ZIP并验证原始首尾图未修改。 | 手动运行，依赖Pillow和NumPy；输入outputs/图鉴开书动画，输出CollectionBook/OpeningFrames。不会接入或重建UI预制体；已手改帧图须先备份，重跑会覆盖本组帧图。 |

## 已移除的装备系统

Runtime/Items 下 Inventory、InventoryManager、Loot、ItemSO、LootSO、BuffSo 六个脚本及对应装备数据、物品槽预制体已移除，不再配置背包、装备、掉落或攻击成长。旧引用已清理；Tools/Audit-ProjectScripts.ps1 仅对这六个明确删除的脚本 GUID 放行，其他原脚本丢失仍报错，并检查是否有残留序列化引用。

## 索引维护与验收

暂停界面离线制作工具（不挂载、不自动执行，不新增运行时脚本）：

| 脚本 | 作用 | 使用方式 |
| --- | --- | --- |
| [Prepare-PauseFootball.py](../../Tools/Prepare-PauseFootball.py) | 将提供的透明足球裁去外围空白并缩放为独立 UI Sprite。 | Python + Pillow，参数为原图片路径；输出 PauseReference/StageFootball.png，已有文件时停止，保护后续美术修改。 |
| [Build-PauseReferenceUI.cs](../../Tools/Build-PauseReferenceUI.cs) | 明确修改现有 PausePanel 的可见样式，复用设置页底板，使用独立的纯色 MatteTitle 标题与 MatteButton 按钮图片，配置六个足球、中文时期名与退出/继续绑定；保留停用的旧控件引用。 | 仅由配套 PowerShell 复制到隔离 Unity 副本执行，存在 PauseArtwork 时不重建。验证保存重载、重复执行、目录绑定与四种横屏边界并渲染截图。 |
| [Build-PauseReferenceUI.ps1](../../Tools/Build-PauseReferenceUI.ps1) | 在隔离副本制作、验证并安装 PausePanel；保留原资源 GUID，记录原版备份与截图。 | 显式运行；检查期间源预制体变化则停止，输出 outputs/pause-ui。后续调整直接编辑预制体，不需重跑工具。 |

当前索引逐项覆盖 145 个自有 C# 文件（Assets/Script 与 Assets/Editor）。Unity 包、TextMesh Pro 示例和其他第三方资源不计入此表。

新增、重命名或删除脚本时同步更新该表，再运行 Tools/Audit-ProjectScripts.ps1。审计只检查元数据、GUID、装备残留引用和索引覆盖率，不会用文件列表覆盖这份人工说明。测试命令与交接记录格式见主测试手册。

## 通用 Boss 与动画工具补充

| 脚本 | 作用 | 配置 |
| --- | --- | --- |
| [BossActor.cs](../Script/Runtime/Combat/BossActor.cs) | 通用 Boss 形态、受伤与变身状态，驱动展示和回调。 | 通用 Boss 预制体，指定 BossDefinition 和 BossPresentation；不涉及存档。 |
| [BossDefinition.cs](../Script/Runtime/Combat/BossDefinition.cs) | 每形态血量、尺寸、动作与预告/攻击/恢复时长的配置资源。 | Create → Life Journey → Boss Definition；forms 顺序决定变身顺序。 |
| [BossHealthState.cs](../Script/Runtime/Combat/BossHealthState.cs) | 纯内存血量和形态规则，伤害不溢出至下一形态。 | BossActor 自动创建，不挂载，不持久化。 |
| [BossPresentation.cs](../Script/Runtime/Presentation/BossPresentation.cs) | 只控制 Boss 视觉与动画，不移动玩法根节点。 | appearance/visual/animator 引用由预制体配置，动作来自各形态。 |
| [GhostPounceAnimation.cs](../Script/Runtime/Presentation/GhostPounceAnimation.cs) | 黑影怪扑袭动作播放。 | 对应怪物视觉组件指定 Animator，PlayAttack 触发。 |
| [BossPrefabTools.cs](../Editor/BossPrefabTools.cs) | 生成/选择通用 Boss 预制体和示例，验证形态切换，提供 BossActor Inspector。 | 菜单 浮生六阶 → Boss；仅编辑器工具。 |
| [BossRuntimeValidation.cs](../Editor/BossRuntimeValidation.cs) | 验证通用 Boss 运行时形态和动作。 | 批处理 Run 入口，仅编辑器使用。 |
| [GhostPounceWorkshop.cs](../Editor/GhostPounceWorkshop.cs) | 黑影怪扑袭动画制作与配置窗口。 | 菜单 浮生六阶 → 黑影怪扑袭动画。 |


## 2026-12-04 卷轴与片尾取名衔接

FirstJourneyIntroduction.prefab 已从删除前备份恢复，原 GUID、长卷画面、三段旁白、横移／白场曲线、拖动及暂停恢复保留。只删除 EndCard 标题及片尾进入按钮；Continue At End Card 在原 End Card At（13 秒）打开现有 NamingPanel，沿用旧标题 End Card Fade（1.2 秒）出场节奏。NamingPanel 根底色为实心 #FFFDF6，继续六字取名→原欢迎信→幼年关卡。Session 的首次观看标记与原重复播放设置恢复。

JourneyUI 与 JourneyLevelHUDView 对已手动删除的旧 HUD 控件、路线头像等引用安全跳过，不重新创建控件，不覆盖用户关卡排版。Tools/Validate-BirthSequence.cs 的 -replaceTitleCard 仅显式迁移片尾；完整流程与卷轴采样输出至 outputs/scroll-introduction-restored。

## 2026-12-05 音频脚本索引补充

配置与使用详见 [音效接入与配置](音效接入与配置.md) 和 [音乐配置与使用指引](音乐配置与使用指引.md)。

| 脚本 | 作用 | 使用方式 |
| --- | --- | --- |
| [JourneyAudioSettingsEditor.cs](../Editor/JourneyAudioSettingsEditor.cs) | 音效配置 Inspector、中文搜索与音效配置／试听菜单；不自动重建资产。 | 在 Unity 音频菜单打开配置，或选中 JourneyAudioSettings.asset。 |
| [JourneyMusicSettingsEditor.cs](../Editor/JourneyMusicSettingsEditor.cs) | 音乐配置 Inspector 与配置／试听菜单。 | 在 Unity 音频菜单打开音乐配置或试听页。 |
| [JourneyAudio.cs](../Script/Runtime/Audio/JourneyAudio.cs) | 持久音效池，控制并发、间隔、音量、暂停与切关清理。 | 旅程初始化唯一实例，读取 JourneyAudioSettings。 |
| [JourneyAudioSettings.cs](../Script/Runtime/Audio/JourneyAudioSettings.cs) | 音效条目、混音参数与六时期脚步配置。 | 直接编辑 Assets/Audio/Resources/JourneyAudioSettings.asset。 |
| [JourneyMusic.cs](../Script/Runtime/Audio/JourneyMusic.cs) | 两个固定音源按菜单、图鉴、时期及 Boss 状态交叉淡入淡出；结局静音。 | 旅程初始化，读取 JourneyMusicSettings 并按上下文自动切换。 |
| [JourneyMusicSettings.cs](../Script/Runtime/Audio/JourneyMusicSettings.cs) | 曲目、场景编号、音量、循环和过渡参数。 | 直接编辑 Assets/Audio/Resources/JourneyMusicSettings.asset。 |
| [JourneyPlayerFoley.cs](../Script/Runtime/Audio/JourneyPlayerFoley.cs) | 依据真实位移、着地和冲刺状态触发脚步与落地音效。 | 挂在玩家对象，依赖 PlayerController 和 Rigidbody2D。 |

## 2026-12-06 时期轨道代表物验证

`Tools/Test-StageTimeline.ps1`／`Tools/Validate-StageTimeline.cs` 在 `Logs/JourneyValidation/CollectionSleevesQA` 隔离副本检查实际六期暂停、五次通关与下一期按钮、角色与左右代表物、末期终点／缺失配置，以及 RectTransform 和颜色保留。`Tools/Bind-UIFunctions.cs` 的显式绑定兼容 StageItemIcon／旧 Football 节点，接入六个既有代表物；不随导入或打开页面执行。配置入口见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。

## 2026-12-06 童年期双跑道障碍样例

| 工具／组件 | 本次用途 |
| --- | --- |
| `Tools/Build-ChildhoodSample.cs` | 仅显式运行的隔离制作工具，入口 `ChildhoodSampleWorkshop.Run`；在现有 Childhood/Chunk01 中首次追加六个可编辑纯色障碍与一个 64×64 九宫格形状，已存在 Obstacles 时停止。验证原地图边界、实际童年期开局、双道过滤／平台支撑、两个横杆的真实滑铲净空、跳转复用和美术保留。Preview 入口只渲染现有布局。不会安装到正式 Assets/Editor 或自动执行。 |
| `Tools/Test-ChildhoodSample.ps1` | 准备 StageMapCleanupQA 隔离副本、保存源预制体与哈希、执行制作及验证；截图／报告到 outputs/childhood-chunk01，源文件测试期间变化则停止安装。日常编辑直接使用既有预制体。 |
| `JourneyLaneHazard.cs`（既有，无代码变更） | 本次样例每个障碍明确配置 Near/Far；箱体／低跨栏关闭 Kill On Touch，横杆开启；共享地面不加入障碍判定，运行时不修改美术颜色和位置。 |

布局、颜色、碰撞尺寸及修改方式见 [六时期地图配置指引](六时期地图配置指引.md)。旧 `JourneyObstacleLaneValidation` 的 TopDownHouse／Dead 六障碍假设适用于历史布局；本次使用上述针对新布局的独立验证，不为了旧断言重建用户删除的物体。

同日竖向摆放修正：`Build-ChildhoodSample.cs` 增加 `Reorient` 显式入口，原位修改现有四个跨栏／滑铲架的前后支脚、纵深横杆与装饰，保留节点 ID、配色和跑道位置；将碰撞宽度分别缩至 0.68／0.74，不旋转物理根节点。`Test-ChildhoodSample.ps1 -Operation Reorient` 在隔离工程执行并重验双跑道、真实滑铲净空与复用，输出 `outputs/childhood-chunk01-vertical/`；已修正布局拒绝再次应用，不自动执行。首次制作入口也使用相同的纵深摆放。

### 童年期用户切图改绘接入

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-ChildhoodObstacleArt.py` | 处理用户选择模型生成的三物体透明原图：固定哑光调色板、透明边缘、纵深比例、秋千座板高度和绳长；输出积木城堡、玩具车、秋千的近／远道小尺寸 PNG 及导入参数到 outputs/childhood-obstacle-restyle。不会修改原始切图或正式 Assets。依赖 Pillow、NumPy。 |
| `Tools/Build-ChildhoodSample.cs` 的 `Restyle` 入口 | 隔离副本中显式导入上述六个 Sprite，原位替换现有六个障碍的 Visual 内容，保留物理根 ID、跑道与片段配置；根节点改为 Near/FarBlockCastle、Near/FarToyCar、Near/FarSwing，更新对应碰撞尺寸和 1.40 米秋千净空。发现已接入时停止，不自动重建。 |
| `Tools/Test-ChildhoodSample.ps1 -Operation Restyle` | 准备隔离工程、备份当前源 prefab 与哈希，执行素材接入和实际童年期双道、滑铲、复用及视觉保留检查；源预制体变化时拒绝安装。 |

当前正式资源为 `Assets/Art/Obstacles/Childhood/` 中六张 Near/Far PNG，具体尺寸、来源和 Inspector 编辑方式见 [六时期地图配置指引](六时期地图配置指引.md)。未新增运行时代码。

### 书堆去白边与积木确认款替换

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-BookCastleReplacement.py` | 仅输出到 outputs：去书堆外部白色贴纸边并保留白色书页，裁边缩至最长边 256，制作确认款积木及远道浅色版，计算保持主体高度／底部位置的 PPU 与 Pivot；备份原图及 metadata。依赖 Pillow、NumPy。已安装后不应重复制作覆盖用户修改。 |
| `Tools/Validate-BookCastleReplacement.cs` | 显式在 StageMapCleanupQA 导入四张图片，配置无压缩小尺寸 Sprite，核对 GUID、尺寸、PPU、六个 Artwork 引用并调用既有 Preview 渲染；不重写预制体。 |
| `Tools/Test-BookCastleReplacement.ps1` | 准备隔离副本并运行上述导入／渲染，记录日志和截图，不改正式 Assets。 |
| `Tools/Apply-BookCastleReplacement.py` | 仅在 Unity 验证通过且源 PNG、metadata、预制体哈希未变化时安装指定四图与导入设置，保留 GUID，并再次确认预制体字节未改。已安装时拒绝覆盖。 |

输出目录为 `outputs/childhood-book-castle-update/`。本次保留用户近道书堆、Transform 与物理配置，无新增游戏脚本；日常调整直接编辑现有 Sprite 和预制体。


## 2026-12-06 童年障碍新增40种素材

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-ChildhoodObstacleExpansion.py` | 将已生成的五张 4×2 原图拆成 40 张透明 Sprite，裁透明边、保留水滴及风筝线等细节，输出总览、分组预览、尺寸清单和 ZIP。默认只输出 outputs，显式 `--install` 添加缺失 PNG 与独立 GUID 的 metadata；发现同名文件即停止，验证原有素材哈希，不自动运行或覆盖已有资产。依赖 Pillow、NumPy；不发起生图请求。 |

图片位于 `Assets/Art/Obstacles/Childhood`，导入设置、全部文件尺寸与使用方法见[童年障碍新增40种素材说明](童年障碍新增40种素材说明.md)。本次仅新增静态素材，无运行时代码或碰撞配置变更。


## 2026-12-06 童年滑铲障碍与可跑平台

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-ChildhoodActionObstacles.py` | 将两张指定生成图拆成六张独立透明 PNG，按物品材质改为木色、竹色、金属灰和绿灰布料，保留描边及透明间隙；默认输出 outputs，显式 `--install` 在隔离验证通过后添加六图、十二预制体及其元数据，拒绝覆盖同名资产，核对旧图片和童年地图哈希。依赖 Pillow、NumPy。 |
| `Tools/Build-ChildhoodActionObstacles.cs` | 只在 StageMapCleanupQA 显式首次建立近／远道各六个可编辑预制体，复用 JourneyLaneHazard 配置滑铲横杆或实体平台；验证实际童年场景胶囊、滑铲完整通过、平台落地与奔跑、跨道过滤及抑制复用，并渲染预览。不放入正式 Assets/Editor，不自动重建用户资产。 |
| `Tools/Test-ChildhoodActionObstacles.ps1` | 在路径边界检查后同步隔离副本并执行制作／运行验证，输出到 outputs/childhood-action-obstacles；不自动安装到正式 Assets。 |

预制体位置、自然配色、碰撞与美术编辑方法见[童年滑铲障碍与可跑平台说明](童年滑铲障碍与可跑平台说明.md)。未新增运行时组件或改写旧关卡。

## 2026-12-06 第一排玩具配色调整

| 工具 | 用途 |
| --- | --- |
| `Tools/Recolor-ChildhoodToyRow.py` | 对用户截图中八种玩具的现有 PNG 做独立配色映射；默认仅备份并输出预览，显式 `--apply` 在源哈希核对后替换这八张图片，同步四十种总览、清单与 ZIP，保持逐像素 Alpha、尺寸、暗色描边及全部 metadata。已应用即停止，避免重复套色或覆盖后续手动修改。依赖 Pillow、NumPy，不发起生图请求。 |

配色表、备份与图片位置见[童年障碍新增40种素材说明](童年障碍新增40种素材说明.md)的第一排八种玩具配色调整。


## 2026-12-07 青年西装形态跑步补帧

无新增游戏脚本。`青年动画/动画片段/西装形态/跑步.anim` 插入 `YoungAdultSuitRun_05a.png`，时间 0.28125 秒，保留原片段时长、循环和关键帧。Unity 透明导入、尺寸/Pivot/PPU、14 个实际采样区间验证通过。制作与验证脚本仅在忽略的 `outputs/youth-suit-run-inbetween` 中，不会自动运行。使用方法见[青年期跑步补帧说明](青年期跑步补帧说明.md)。


## 2026-12-07 幼年期障碍素材与预制体

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-InfancyObstacleSet.py` | 将三张指定 4×2 原图拆成二十四张透明 Sprite，裁空白、保留主体、输出预览／清单／ZIP；显式 `--install` 才新增缺失 PNG 和独立 metadata，验证旧障碍与幼年地图哈希。依赖 Pillow、NumPy，不发起生图请求。 |
| `Tools/Build-InfancyObstaclePrefabs.cs` | 仅在隔离 StageMapCleanupQA 显式首次建立四种爬行通道、四种低平台各近／远道共十六个预制体，复用 JourneyLaneHazard；使用实际幼年角色和原有低跳能力验证完整爬过、跳上并继续爬行、异道过滤和抑制复用。不放入正式 Assets/Editor。 |
| `Tools/Test-InfancyObstaclePrefabs.ps1` | 边界检查后镜像隔离工程并执行导入、首次制作和运行验证，报告／截图到 outputs/infancy-obstacle-set；不改源地图。 |
| `Tools/Install-InfancyObstaclePrefabs.py` | 只在隔离验证通过且图片／旧地图哈希未变时安装十六个缺失预制体，拒绝覆盖已有目标。 |

文件、配色与 Inspector 编辑方式见[幼年期障碍素材与预制体说明](幼年期障碍素材与预制体说明.md)。无运行时代码变更。


## 2026-12-07 童年校园新增素材与预制体

| 工具 | 功能 |
| --- | --- |
| `Tools/Prepare-ChildhoodSchoolSet.py` | 三张 4×2 原图及四张滑铲视角修订切片，整理为 24 张独立透明 Sprite；输出总览、尺寸／哈希清单和 ZIP。显式 --install 仅添加缺失图片与独立 metadata，验证全部旧障碍和地图哈希，不覆盖已安装目录。依赖 Pillow、NumPy，不发起生图请求。 |
| `Tools/Build-ChildhoodSchoolPrefabs.cs` | 仅在隔离 StageMapCleanupQA 首次建立四种滑铲、四种平台各近／远道共 16 个可编辑预制体；使用真实童年角色验证站立重叠、滑铲全程通过、平台落地／奔跑、异道过滤、抑制复用与美术位置保持。不进入正式 Assets/Editor。 |
| `Tools/Test-ChildhoodSchoolPrefabs.ps1` | 路径边界检查后镜像隔离工程，运行 Unity 制作／验证，报告与截图输出到 outputs/childhood-school-set，不改正式 Chunk。 |
| `Tools/Install-ChildhoodSchoolPrefabs.py` | 只在隔离验证通过、已有图片和地图哈希一致时安装 16 个缺失动作预制体及 metadata，拒绝覆盖用户资产。 |

素材和预制体均放在 Childhood/SchoolSet 新目录，采用每种物品正常的实物颜色；保留已做的童年、幼年素材。尺寸、英文文件名和 Inspector 操作见[童年校园新增素材与预制体说明](童年校园新增素材与预制体说明.md)。无运行时代码变更。


## 2026-12-07 童年期长平台与素材哑光修订

| 工具 | 用途 |
| --- | --- |
| `Tools/Matte-ChildhoodSchoolSprites.py` | 仅修订新 SchoolSet 24 图的亮条和渐变反光，保持尺寸、精确 Alpha、暗色轮廓、metadata／GUID 和预制体；先备份预览，显式 --apply 核对哈希后安装，刷新图片清单、总览与 ZIP，已应用拒绝覆盖。依赖 Pillow、NumPy，不发起生图请求。 |
| `Tools/Prepare-ChildhoodLongPlatforms.py` | 保持短版两端造型，延长中段，制作四张 12 世界单位的长平台图；显式 --install 添加缺失图和独立 GUID，核对旧资产哈希。依赖 Pillow、NumPy。 |
| `Tools/Build-ChildhoodLongPlatforms.cs` | 仅在隔离 StageMapCleanupQA 首次建立近／远道八个长平台预制体，验证实际童年角色连续跑动 8.4 单位、实体支撑、异道和抑制复用。不放入正式 Assets/Editor。 |
| `Tools/Test-ChildhoodLongPlatforms.ps1` | 路径边界检查后同步隔离工程并运行 Unity 制作／验证，报告与截图输出 outputs/childhood-long-platforms。 |
| `Tools/Install-ChildhoodLongPlatforms.py` | 仅在运行验证通过、图像和旧资产哈希一致时安装八个缺失长平台预制体，拒绝覆盖。 |

图片及预制体均位于 Childhood/SchoolSet，短版保留；当前共 28 图、24 个动作预制体。用法和范围见[童年期长平台与哑光修订说明](童年期长平台与哑光修订说明.md)。无运行时脚本或旧关卡排布变更。


## 2026-12-07 童年心魔朝向、两倍尺寸与四分之一处出现

| 脚本／工具 | 本次职责 |
| --- | --- |
| `Assets/Script/Runtime/Combat/BossDefinition.cs` | 每个形态提供 Flip X 镜像开关。童年正式形态显示高度 4.4（按反馈改为原来的两倍）、镜像开启。 |
| `Assets/Script/Runtime/Presentation/BossPresentation.cs` | 镜像完整 Appearance 挂点；缓存 Sprite 网格顶点并计算 VisibleBounds，按实际主体边缘定位，排除透明留白。 |
| `Assets/Script/Runtime/Encounters/JourneyDemonSettings.cs` | 提供 Anchor To Right Edge、Right Edge Inset（屏幕宽度比例）与 Vertical Offset（世界单位），保留 Inspector 编辑入口。 |
| `Assets/Script/Runtime/Encounters/JourneyBossController.cs` | 缩放／动画后测量可见右边缘，按相机宽度锚定；增加纵向偏移和直接在屏内入场选项。 |
| `Assets/Script/Runtime/Generation/ChunkSpawner.cs` | Boss Reveal Progress、Boss Reveal Inside Screen 控制第一块 BossChunk 内的显示阈值和入场方式；IsOrdinaryChunk 排除专属 Boss 重复引用。 |
| `Assets/Script/Runtime/Generation/JourneyChunkLayout.cs`、`LifeCourseGenerator.cs` | 实际布局／目录跳过专属 Boss 重复项；提供 BossRevealX、IsAtBossRevealPoint 等进度接口。 |
| `Assets/Script/Runtime/Encounters/JourneyEncounterDirector.cs` | 入场预警与距离阈值都满足后生成心魔；预警图片计时结束即可隐藏，不反复播放。 |
| `Assets/Editor/JourneyChunkSpawnerEditor.cs` | 预览使用同一普通目录过滤，提示重复 BossChunk，并说明显示进度的含义。 |
| `Tools/Configure-ChildhoodBossPresentation.py` | 此次正式配置工具，精确修改三个童年配置文件并备份，已有配置清单时拒绝重复运行。 |
| `Tools/Validate-ChildhoodBossPresentation.cs` | 隔离 Unity 中验证显示阈值、尺寸／镜像、三种屏幕比例和手动位置控件；检查伤害／暂停／胜利退场，并回归其他三时期入场。 |
| `Tools/Test-ChildhoodBossPresentation.ps1` | 路径边界检查后准备隔离工程、调用上述测试并输出报告，不改正式场景或预制体。 |

使用位置与当前数值见[Boss专属关卡与过场流程](Boss专属关卡与过场流程.md)。


## 2026-12-07 右侧可编辑 Boss 血量框

| 脚本／工具 | 用途 |
| --- | --- |
| `Assets/Script/Runtime/UI/JourneyLevelHUDView.cs` | 新增 BossCard 整体引用，按实际配置血量的 Boss 显隐；优先显示当前形态头像，沿用真实 Health / MaxHealth 与 Fill 数据更新，不改预制体布局。 |
| `Tools/Build-BossHealthHUD.cs` | 在隔离 Unity 工程显式克隆现有玩家框并镜像节点布局，首次添加可编辑 BossCard、TMP 血量和绑定；验证扣血／归零／形态切换／暂停／显隐／三种屏幕比例与安全区。已有 BossCard 时拒绝覆盖。 |
| `Tools/Test-BossHealthHUD.ps1` | 记录源 HUD 哈希与备份，准备隔离项目、执行制作及实际战斗 UI 验证；不自动安装到正式 Assets。 |
| `Tools/Apply-BossHealthHUD.py` | 验证通过且源 HUD 哈希未变时，仅合入新增分支、父节点子引用与四项数据绑定及整体 BossCard 引用；保留其他组件原文，安装后拒绝重复执行。 |

编辑入口为 `Assets/Prefabs/UI/GameHUD.prefab → SafeArea/LevelHUDArtwork/BossCard`，详见[Boss血量框编辑说明](Boss血量框编辑说明.md)。


童年心魔纵向配置更新：`JourneyDemonSettings.asset → Demons → Element 0 → Vertical Offset` 当前为 `0.5`；`JourneyBossController.Animate()` 将它加到本体 Y 坐标，正数上移、负数下移。Inspector 需滚动到条目底部查看。

## 2026-12-07 Android 开发环境安装

本次仅安装本机 Unity 2022.3.62f1 的 Android Build Support、SDK、NDK 和 OpenJDK，并配置为默认内置路径；没有新增或修改游戏运行时脚本。安装位置、版本和验证结果见 [Android开发环境安装说明](Android开发环境安装说明.md)。


## 2026-12-07 统一按钮机械开关音

| 脚本／工具 | 作用 |
| --- | --- |
| `Assets/Script/Runtime/UI/JourneyButtonClickSound.cs` | 挂在实际 UI Button 上，监听有效点击／提交并通过 JourneyAudio 播放可编辑 Sound Key；启用时绑定、禁用时解绑，不修改视觉或业务回调。 |
| `Assets/Script/Runtime/UI/JourneyUI.cs` | 移除 Invoke 中重复的通用 UI_Click，公共按钮声音交给预制体组件；原语义反馈保留。 |
| `Tools/Configure-ButtonSwitchSound.py` | 首次显式制作原创开关 WAV、添加112个非视觉按钮组件（20份预制体）并处理嵌套源继承；保留 GUID／UI 布局，更新配置／清单／试听说明，已有安装记录即停止。依赖 NumPy。 |
| `Tools/Validate-ButtonSwitchSound.cs` | 隔离 Unity 里核对预制体含嵌套按钮覆盖、真实指针／Submit 与禁用、暂停、音量及静音，确认只播放一次开关声。 |
| `Tools/Test-ButtonSwitchSound.ps1` | 检查锁与路径边界，准备未占用的 AudioIntegrationQA 隔离副本并运行专项测试，不自动改正式预制体。 |

日常调整见[音效接入与配置](音效接入与配置.md)的“按钮统一为机械开关点击声”。

## 2026-12-07 图鉴空卡位字体统一

`CollectionBook.prefab` 的 22 个 `LockedCaption` 统一使用童年 Card03 已编辑的手写 SDF 字体、配套材质和字号 20；更新 21 个旧卡位，仅变更字体、材质、字号与基准字号四项配置，无运行时脚本改动。详见 [书本图鉴预制体说明](书本图鉴预制体说明.md)。本次显式迁移及备份记录位于 `outputs/collection-locked-font-sync`，不会随游戏或编辑器启动自动执行。

## 2026-12-07 单侧挖孔 UI 水平居中

| 脚本／工具 | 本次职责 |
| --- | --- |
| `JourneySafeArea.cs` | 按左右较大挖孔避让值对称内缩，让共用 UI 容器保持屏幕水平中心；保留上下系统安全区、作者内边距和异常窄视口兼容。 |
| `Tools/Validate-SafeAreaCentering.cs` | 在隔离 Unity 工程验证真实组件与 RectTransform，复现 2772×1280 下单侧避让导致的偏移，检查旋转、内边距与回退。 |
| `Tools/Test-SafeAreaCentering.ps1` | 只建立并运行小型 SafeAreaCenteringQA 工程，不改正式预制体，不占用其他正在运行的 QA 工程。 |

说明与新 APK 复测步骤见 [横屏手机适配说明](横屏手机适配说明.md)。

## 2026-12-07 布艺隧道前后分层

| 脚本／工具 | 作用 |
| --- | --- |
| `Assets/Script/Runtime/Presentation/JourneyPassageLayers.cs` | 按现有障碍跑道归属切换前景 SpriteRenderer 的排序；同道遮住筒内角色，异道退至背景，支持 Inspector 编辑，不改布局、碰撞或启用状态。 |
| `Tools/Split-FabricTunnel.py` | 首次显式拆分布艺隧道圆面／左半洞沿与右洞沿／筒身，添加近远道前后层并备份原预制体；拒绝自动重复安装。 |
| `Tools/Validate-FabricTunnelLayers.cs` | 隔离 Unity 中检查真实分层与障碍组件、素材对齐、近远道和自动分配排序、抑制复用及顶部碰撞体；输出角色穿行静帧。玩家与会话仅使用测试 API 桩，不替代完整实机通关验证。 |
| `Tools/Test-FabricTunnelLayers.ps1` | 创建独立 FabricTunnelLayersQA，复制本次相关资产并启动 Unity 检查，不覆盖其他 QA 项目。 |

配置说明见 [幼年期障碍素材与预制体说明](幼年期障碍素材与预制体说明.md)。


## 2026-12-07 Boss 动画目录归类

| 工具 | 用途 |
| --- | --- |
| `Tools/Organize-BossAnimations.py` | 显式整理 11 个 Boss 素材根目录及黑影怪 Pounce 子目录至 `Assets/Sprite/Boss动画`，按四时期／形态／动作分类，连同 metadata 移动并逐文件核对 SHA-256；更新三个编辑器／配置工具的旧路径。默认预览，`--apply` 才执行，已整理拒绝覆盖，不自动运行或重建预制体。 |

未新增运行时组件。配置与旧目录对照见[Boss动画目录使用指引](Boss动画目录使用指引.md)。

## 2026-12-07 幼年期指定 13 种障碍

配置见 [幼年期13种障碍摆放指引](幼年期13种障碍摆放指引.md)。复用 JourneyLaneHazard 和 JourneyPassageLayers，无新增运行时布局脚本。

| 工具 | 用途 |
| --- | --- |
| `Tools/Build-InfancySelectedLayout.cs` | 隔离 AudioIntegrationQA 首次建立 22 个普通物件近远道预制体，将 13 种物件按 5／4／4 摆入三个 Chunk，并用原能力实跑验证；已有布局拒绝重建。 |
| `Tools/Test-InfancySelectedLayout.ps1` | 检查隔离工程锁、记录源哈希、同步测试副本并启动 Unity，不改正式关卡。 |
| `Tools/Install-InfancySelectedLayout.py` | 验证通过且源哈希未变化时，备份并安装三个 Chunk 和新增 Household；原 GUID 与其他资产保留，拒绝重复覆盖。 |


## 2026-12-07 技能按钮与冷却

| 脚本／工具 | 用途 |
| --- | --- |
| `Assets/Script/Runtime/UI/JourneyStageSkillButtonView.cs` | 仅当前时期已确认走向时显示，读取对应 Collection Card 的 Item Icon 专武；普通形态隐藏。提供技能事件、可配置秒数冷却、Radial360 遮罩和 TMP 秒数；暂停冻结、新时期／走向清空，保留预制体视觉编辑。 |
| `Tools/Configure-StageSkillButton.py` | 首次显式建立技能节点并拆出原跳跃／滑铲图标；备份 HUD，已有节点拒绝覆盖。 |
| `Tools/Validate-StageSkillButton.cs` | 隔离 Unity 验证六普通形态隐藏、12 个走向专武、收藏／F8 不触发、隐藏节点重新激活、冷却／输入／暂停／时期重置与横屏截图。 |
| `Tools/Test-StageSkillButton.ps1` | 同步到关闭的 AudioIntegrationQA 并启动验证，保留其他打开的工程。 |

| `Tools/Sync-StageSkillButtonToOpenQA.py` | 将新增技能分支与两个 Icon 的定向改动合入当前 QA，逐节点保留其他 HUD 用户编辑并备份；拒绝重复覆盖。 |

配置见 [GameHUD技能按钮与冷却说明](GameHUD技能按钮与冷却说明.md)。


2026-12-07 补充：`Configure-StageSkillButton.py` 的小人拆图增加连通轮廓筛选，清除细圆框残留；JumpIcon、SlideIcon 只保留透明小人。

## 2026-12-07 12 张角色形态闪卡

沿用实际 CardSlot 制作 12 个可编辑变体与独立预览场景，12 张立绘为 584×1056、已有专武为 256×256；全部文字使用 MiSansRegularSDF。十种专武图片待补。入口、完整缺件清单及正式收录接入边界见 [角色闪卡12张配置指引](角色闪卡12张配置指引.md)。未新增运行时脚本，不覆盖原卡位、书本和走向配置。

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-CharacterFlashcards.py` | 按项目既有画布等比缩放用户提供的角色与已有专武，生成新资源和清单；下载原图保留。 |
| `Tools/Build-CharacterFlashcards.cs` | 仅在隔离工程首次建立 12 个缺失 CardSlot 变体、可编辑预览场景、逐卡渲染，并验证实际 Play 和 3D 展示复制。 |
| `Tools/Test-CharacterFlashcards.ps1` | 检查隔离工程锁并记录原 UI／走向哈希，启动隔离 Unity 验证。 |
| `Tools/Install-CharacterFlashcards.py` | 验证通过且原文件未改时仅安装新卡片、图片与预览场景，打包可编辑资产，拒绝重复覆盖。 |

## 2026-12-07 F8 一键解锁所有闪卡

使用方式与解锁范围见 [F8闪卡解锁测试指引](F8闪卡解锁测试指引.md)。按钮位于技能解锁下方，外观来自可编辑 Resources/JourneyUI/DebugTools/UnlockAllFlashcardsButton.prefab；本轮正常／测试收藏同时解锁，退出运行清空，不产生存档。

| 脚本／资产 | 用途 |
| --- | --- |
| `JourneyDebugTools.UnlockAllFlashcards()` | F8 入口、状态提示和图鉴刷新；只解锁收藏，不更改玩法状态。每次打开测试台复用按钮实例。 |
| `JourneyFlashcardCollection.UnlockAllConfiguredForTesting()` | 动态读取时期、走向与 Boss ID，填入会话内 normal／test 集合，跳过空项并去重；仅编辑器和开发构建生效。 |
| `JourneyFlashcardPanel.RefreshCollection()` | 刷新已打开书本的当前页和锁定状态，未打开时不主动弹出图鉴。 |
| `Tools/Test-F8Flashcards.cs`、`Tools/Test-F8Flashcards.ps1` | 隔离 Unity 首次制作缺失按钮，验证真实 F8 点击解锁 22 张现有卡、图鉴翻页刷新、重复点击、按钮视觉修改保留、跨测试时期与会话清空。已有按钮资产不重建。 |

## 2026-12-07 Boss 预警背景渐显渐隐

`JourneyBossWarningView.cs` 在实际 BossWarningPanel 的 WarningBg 上播放一秒完整周期的平滑不透明度呼吸（半秒渐显、半秒渐隐）。Inspector 可调整周期和最暗倍数；最亮透明度由用户的 Image Color Alpha 决定，不改布局或 WarningArtwork。暂停冻结、结束恢复、再次显示重置。字段说明见 [Boss预警背景动画指引](Boss预警背景动画指引.md)。`Tools/Test-BossWarningPulse.cs` 仅在隔离工程验证真实预警及生命周期，报告位于 `outputs/boss-warning-pulse`。

## 2026-12-07 GameHUD 红／橙／灰血条

此方案已被下方 Boss 专用长血条方案替代；本节旧工具只作历史记录，不用于当前版本。

| 脚本／工具 | 用途 |
| --- | --- |
| `JourneyHealthBarView.cs` | 按真实血量控制水平填充及红色正常／橙色低血／灰色空槽，颜色与阈值可在 Inspector 编辑。 |
| `JourneyLevelHUDView.cs` | 将玩家和 Boss 当前／最大生命值传给各自血条组件，保留旧 Image 引用兼容。 |
| `Tools/Prepare-HUDHealthBars.py` | 备份 HUD，首次生成白色底图、灰色空槽及绑定，仅修改必要序列化块。 |
| `Tools/Test-HUDHealthBars.cs`、`Tools/Test-HUDHealthBars.ps1` | 隔离 Unity 验证三态预览、真实玩家血量、Boss 扣血和零血显示。 |
| `Tools/Install-HUDHealthBars.py` | 验证成功且源 HUD 哈希未变化时安装候选，拒绝覆盖后续用户编辑。 |

## 2026-12-07 Boss 专用红／橙／黄长血条（当前方案）

角色恢复原血条。仅 Boss 使用三张 2048×128 独立纯色长切图，去除旧图两端留白和灰色节点，填充均匀内缩 2 单位。配置见 [GameHUD血条配置指引](GameHUD血条配置指引.md)。

| 脚本／工具 | 用途 |
| --- | --- |
| `JourneyHealthBarView.cs` | Boss 水平血量填充及红／橙／黄 Sprite 切换，默认阈值 66%／33%，不操作角色。 |
| `JourneyLevelHUDView.cs` | Boss 传入新组件，角色沿用原 Image 填充逻辑。 |
| `Tools/Prepare-BossLongHealthBars.py` | 创建三色长图，备份 HUD，定向恢复角色并更新 Boss 填充范围与绑定。 |
| `Tools/Test-BossLongHealthBars.cs`、`.ps1` | 隔离 Unity 验证编译、四态预览、角色恢复和真实 Boss 扣血。 |
| `Tools/Install-BossLongHealthBars.py` | 验证通过且源哈希未变化后安装，拒绝覆盖后续编辑。 |


## 2026-12-07 设置按钮切换测试入口与教学调试

使用说明见 [设置测试入口与调试功能说明](设置测试入口与调试功能说明.md)。设置中的「手动存档」仅更换点击行为，整个 SettingsPanel.prefab 保持原样；点击切换「测试 · F8」入口。普通手机包可通过此按钮首次启用测试台，电脑版 F8 保留。

| 脚本／资产 | 用途 |
| --- | --- |
| `JourneySettingsView.Initialize()` | 将现有 manualSave 绑定到入口开关，不修改标签、图片或布局。 |
| `JourneyDebugTools.ToggleEntryFromSettings() / SetEntryVisible()` | 按需创建、显示隐藏入口；安全关闭测试台，保持原暂停状态。 |
| `JourneyDebugTools.PreviewTutorial() / ResetTutorialUnlocks() / ResetSkillCooldown()` | 四种教学单独预览、本轮教学解锁重置和实际角色技能冷却重置。 |
| `JourneyDebugTools.Available` | 编辑器／开发包和设置手动启用后的普通手机包统一开放调试接口；切关、进度、技能、教学和收藏使用相同条件。此前“仅编辑器和开发包”说明以本节为准。 |
| `JourneyDebugExtraControls.cs`、`ExtraDebugControls.prefab` | 六个新增按钮的逻辑绑定与可编辑纯色 TMP 控件；打开测试台复用，不重复重建。 |
| `Tools/Validate-DebugSettings.cs`、`Tools/Test-DebugSettings.ps1` | 隔离 Unity 首次建立缺失控件并执行 31 项实际设置与测试台集成检查，生成预览。 |
| `Tools/Install-DebugSettings.py` | 验证通过后首次安装新资产，检查 SettingsPanel 哈希不变，备份并定向同步 StageMapCleanupQA 的相关脚本和新增控件。已有新控件拒绝覆盖。 |


## 2026-12-07 Boss 血条圆角贴合底框

原胶囊填充拉伸后与底框弧度不同，现以标准 Image + Mask 使用原底框内沿裁切；主项目红／橙／黄统一轮廓，QA 保留自己的绿色、Simple 底框、内缩和扣血方向。角色血条及运行时玩法脚本不改。说明见 [Boss血条圆角修订说明](Boss血条圆角修订说明.md)，实际层级为 ProgressTrack/BossHealthMask/ProgressFill。

| 工具／资产 | 用途 |
| --- | --- |
| `BossHealthInnerMask.png`、实际 `GameHUD.prefab` | 从既有底框内槽提取轮廓，沿用底框的九宫格与像素映射，保留边框。 |
| `Tools/Prepare-BossHealthCorners.py` | 显式首次准备候选、图片与备份；仅修改 Boss 填充父节点及必要图片引用，规范化 QA 原有异常换行。 |
| `Tools/Test-BossHealthCorners.cs`、`.ps1` | 隔离 Unity 通过 19 项检查，两份实际 HUD 渲染、轮廓像素比对、半血／低血／零血和原布局保留。 |
| `Tools/Install-BossHealthCorners.py` | 检查源文件哈希及验证报告后定向安装；已有安装记录拒绝覆盖。 |




## 2026-12-07 正式图鉴接入 12 张角色皮肤卡

| 脚本／工具 | 用途 |
| --- | --- |
| `JourneyRouteSettings.cs` | Collection Card 引用可编辑角色卡；提供收藏标题／引语／立绘，并校验卡面时期，保留原走向与玩法字段。 |
| `JourneyCollectionCardView.cs` | CopyArtworkFrom 只复制卡面图片、颜色、文字和专武显示数据，不覆盖位置、尺寸或 TMP 样式；关闭启用时的默认时期皮肤覆盖。 |
| `JourneyFlashcardPanel.cs` | 正式书本与旧列表优先使用绑定卡面；书本缩略图传入原有 3D 展示，缺少绑定时保留原回退。 |
| `Tools/Validate-CharacterFlashcardIntegration.cs` | 隔离 Unity 中绑定现有 12 张卡，验证 F8／锁定／四时期图鉴／3D／专武文字与可编辑布局，输出截图。 |
| `Tools/Test-CharacterFlashcardIntegration.ps1` | 检查工程锁，同步测试依赖并启动隔离检查。 |
| `Tools/Install-CharacterFlashcardIntegration.py` | 验证通过后仅插入 12 条正式 Collection Card 引用，原字段变化时拒绝覆盖。 |

配置与映射见 [角色闪卡12张配置指引](角色闪卡12张配置指引.md)。

## 2026-12-08 角色闪卡专武补齐

十二张角色卡的专武现已齐备。本次新增十张 256×256 透明切图，并只更新对应卡的 ItemIcon 引用及启用状态；图鉴与 3D 使用既有复制逻辑。来源对照与编辑入口见 [角色闪卡12张配置指引](角色闪卡12张配置指引.md)。

| 工具 | 用途 |
| --- | --- |
| `Tools/Prepare-CardWeaponIcons.py` | 识别已提供的十张专武，等比缩小为现有尺寸，备份卡片并只准备 Sprite／Enabled 覆盖。 |
| `Tools/Validate-CardWeaponIcons.cs`、`Tools/Test-CardWeaponIcons.ps1` | 隔离 Unity 检查全部 12 张武器引用、尺寸、正式图鉴和 3D 复制。 |
| `Tools/Install-CardWeaponIcons.py` | 验证成功且卡片源哈希未变化后安装，保护用户后续编辑。 |

## 2026-12-08 六时期普通形态无专武

`JourneyFlashcardPanel.cs` 的 BookEntry.isBaseForm 仅标记六张普通卡；SetBookCard 在应用时期配色后将 ItemIcon 清空并隐藏、ItemName 设为“无”，关闭自动重新套皮以保持重复启用后的显示。特殊卡、Boss 卡与时期徽章不受此规则影响，无预制体布局改动。配置见 [角色闪卡12张配置指引](角色闪卡12张配置指引.md)。

`Tools/Validate-BaseFormsNoWeapon.cs`／`Tools/Test-BaseFormsNoWeapon.ps1` 在隔离 Unity 验证六时期普通卡的文本、图片隐藏、重复启用及 3D 点击，同时回归十二张特殊卡专武。结果和六页预览在 outputs/base-forms-no-weapon。

## 2026-12-08 技能按钮仅跟随已确认走向

| 脚本／资产 | 当前行为 |
| --- | --- |
| `JourneyStageSkillButtonView.cs` | 从 CurrentRoute 与当前时期判断显示；六普通形态隐藏，图标读取该走向 Collection Card 的 Item Icon，不回退时期道具。普通形态拒绝 UseSkill／StartCooldown；更换走向／时期／人生清空冷却，同走向重新打开 HUD 保留。 |
| `JourneyUI.cs` | ShowHUD 与 HUD 更新中调用 RefreshRouteSkill，查找包含未激活节点的组件，使确认走向后能显示原有按钮；不创建或重排 UI。 |
| `JourneyDebugTools.cs` | 普通形态重置技能冷却时提示先确认走向；F8 技能解锁仍只解锁原操作能力，不代替走向选择。 |
| `GameHUD.prefab` | SkillButton 默认隐藏、Icon 不预置道具；ActionButtons 采用标准 Middle Right 排列，显隐不挤动右侧跳跃／滑铲。 |
| `Tools/Validate-StageSkillButton.cs` / `Test-StageSkillButton.ps1` | 隔离 AudioIntegrationQA 验证六普通形态、12 个专武、F8／收藏、显隐／冷却及布局；结果输出 outputs/route-skill-button。 |
| `Tools/Configure-StageSkillButton.py` | 首次安装初始状态同步为隐藏走向技能；已有预制体仍拒绝重建，不自动运行。 |
| `Tools/Validate-DebugSettings.cs` | 测试重置冷却前先应用真实走向，补充普通形态不进入冷却断言。 |

编辑入口与配置见 [GameHUD技能按钮与冷却说明](GameHUD技能按钮与冷却说明.md)。

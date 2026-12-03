# 浮生六阶脚本功能与配置索引

## 2026-12-03 关卡 UI（玩家与 Boss 双卡）

实际接入 `GameHUD.prefab`：顶部节点路线、剩余进度纸签、右上暖赭金白边设置、左下玩家／Boss 双卡。纯色哑光、白色外沿，项目原有六时期角色与本关 Boss 立绘；根节点新增数据视图，旧控件停用但保留引用。详见 [UI预制体编辑说明](UI预制体编辑说明.md) 的关卡 UI 条目。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyLevelHUDView.cs](../Script/Runtime/UI/JourneyLevelHUDView.cs) | 挂实际 GameHUD；顶部剩余百分比／节点／标记；玩家名、真实当前／最大血量、能量、独立六时期大头像；Boss 名称／形态立绘／真实血量或遭遇状态；旧等级签数据引用保留但节点停用；不生成控件或覆盖排版。 |
| [JourneyLevelHUDTools.cs](../Editor/JourneyLevelHUDTools.cs) | 打开实际关卡预制体菜单；AuthorMissing 仅首次创建或显式隔离迁移，已有组件时不覆盖；布置标准 UI、两张可编辑卡、图标设置按钮，并保留停用旧控件及事件引用。 |
| [JourneyUI.cs](../Script/Runtime/UI/JourneyUI.cs) | 刷新新 HUD 数据；设置从游戏进入时暂停，关闭后倒计时恢复；从主菜单／暂停进入分别返回原页面；不重建视觉。 |
| [Build-LevelHUDArt.py](../../Tools/Build-LevelHUDArt.py) | 只创建缺失的纯色路线底板、剪影、卡片、纸签、进度条、白边暖赭金双齿轮 Sprite，保留已有图片和 GUID。 |
| [Build-LevelHUDCardArt.py](../../Tools/Build-LevelHUDCardArt.py) | 首次绘制名称签、能量角标、单色护盾和宽血条，裁切项目六时期头像；保留旧异形底、棋盘格、圆签素材但当前不使用，底板改用标准 Image 圆角矩形；额外创建 RoundedCardOuter／RoundedCardInner 九宫格白色遮罩；已有资产不覆盖。 |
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

实际新增 `NamingPanel.prefab` 和 `WelcomeLetterPanel.prefab`；长卷介绍结束／跳过后先取名，再展开欢迎信，最后进入幼年期。操作与素材入口见 [取名系统与降世欢迎信使用指引](取名系统与降世欢迎信使用指引.md)。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyNamingView.cs](../Script/Runtime/UI/JourneyNamingView.cs) | 挂 NamingPanel 根节点；标准 TMP_InputField，六个文字元素限制、组词期保护、空白校验、长度计数、确认回调和重开复位；不重排控件。 |
| [JourneyWelcomeLetterView.cs](../Script/Runtime/UI/JourneyWelcomeLetterView.cs) | 挂 WelcomeLetterPanel 根节点；将玩家名替换到 Message Template、生成 TO 和 Sender 落款；以 Unscaled Time 播放已序列化 Animator，完成后允许继续，不重建 UI。 |
| [JourneyBirthSequenceTools.cs](../Editor/JourneyBirthSequenceTools.cs) | 显式首次创建缺失的取名／欢迎信预制体、分层动画与控制器并接入目录；取名页采用暂停面板同款短标题签、圆形徽章及哑光描边样式；翻盖铰链留出与背板的重叠以消除透明留边接缝；提供打开预制体菜单；已有资产不重建。 |
| [Build-BirthLetterArt.py](../../Tools/Build-BirthLetterArt.py) | 首次创建暖赭金信封、米色信纸、白色外沿和徽章五张透明图层，保留已有图片与 GUID；显式 --repair-front-fold 仅将下封片折线限制在 V 形开口以下，备份旧图并保留 Sprite meta，默认不覆盖已有素材。 |
| [Test-BirthSequence.ps1](../../Tools/Test-BirthSequence.ps1) / [Validate-BirthSequence.cs](../../Tools/Validate-BirthSequence.cs) | 隔离 Unity 生成、实际流程测试、文字限制测试、四画幅和动画帧渲染；安装前核对哈希并备份。 |
| [Restyle-NamingPanel.cs](../../Tools/Restyle-NamingPanel.cs) | 显式隔离迁移取名页样式，保留原交互引用；渲染四画幅空白／六字状态并运行开场→取名→欢迎信→游戏回归；不会随主项目导入或运行自动改写预制体。 |

`JourneyRunState.playerName` 仅本次人生有效；`LifeJourneySession` 在首次开场结束后进入取名，随后读信并开始游戏，后续新人生仍取名，同人生重开时期保留名字，开发跳关不强制取名。`JourneyUI` 打开两个实际预制体并转交数据／回调；`JourneyUIPrefabBuilder` 的首次创建分支使用专用工具，`JourneyUIPrefabValidation` 允许这两个输入／动画界面使用各自字段而非旧版正文 ScrollRect。

## 2026-12-03 首次开局原动画与横向进度控制

实际资产 `Assets/Prefabs/UI/FirstJourneyIntroduction.prefab` 默认播放原版 15 秒动画，保留白场、三段旁白淡入淡出、长卷横移及片尾。右下角为三个金色圆角连续右箭头（#B9854B），1 秒顺序出现／消失循环，比原来慢一倍，Animator 使用 Unscaled Time；左箭头、进度条、播放按钮和提示文字已移除。原生鼠标／单指左右拖动控制动画进度，拖动后暂停，点击画面或空格继续；保留滚轮与方向键。首次标记仅在内存中，重生／重开／跳关保留原流程。

配置见 [首次开局长卷介绍使用指引](首次开局长卷介绍使用指引.md)，新增文字和插画见 [开场动画新增内容速查](开场动画新增内容速查.md)。

2026-12-03 宽屏适配：FilmFrame 全屏，新增底部对齐的 PanoramaFrame（标准 AspectRatioFitter／Envelope Parent）承载插画长卷和横移标记；保留画面比例并裁切超出部分，消除两侧米色留边。按钮、片尾、白场和输入轨道仍在全屏画框；仅显式迁移或首次创建调整结构，运行时不重排。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyFirstIntroductionView.cs](../Script/Runtime/UI/JourneyFirstIntroductionView.cs) | 真实秒数自动播放、曲线横移与透明度、旁白渐显渐隐；标准 ScrollRect 控制动画进度；暂停恢复、进入／跳过、隐藏清理。不重建或重排 UI。 |
| [JourneyFirstIntroductionTools.cs](../Editor/JourneyFirstIntroductionTools.cs) | 打开和预览、首次创建、显式恢复原动画；“改为金色连续箭头导航”只做一次指定控件替换与首次动画资源建立；“调整为三个慢速箭头”显式移除第四个箭头并将关键帧时间加倍，两者后续均不覆盖手工修改；追加一屏自动增加 5 秒、绑定新页动画及延后片尾，Prefab Mode 支持撤销。 |
| [Test-FirstIntroduction.ps1](../../Tools/Test-FirstIntroduction.ps1) / [Validate-FirstIntroduction.cs](../../Tools/Validate-FirstIntroduction.cs) | 独立 Unity 实测自动播放、原动画采样、双向拖动、暂停恢复、控件、进入／跳过及生命周期；追加页与重复迁移验证；哈希保护下安装预制体。 |
| [Build-FirstIntroductionPreview.py](../../Tools/Build-FirstIntroductionPreview.py) | 61 张真实 Unity 动画帧合成为恢复版 GIF／MP4，另输出来回拖动演示与检查图。 |
| [Fix-FirstIntroductionFullBleed.cs](../../Tools/Fix-FirstIntroductionFullBleed.cs) | 隔离迁移开场背景铺满结构；四画幅验证插画覆盖、底部对齐、控件与片尾可见，复用现有完整开场交互回归；主项目不自动执行此工具。 |

`LifeJourneySession.DebugPreviewFirstIntroduction()` 仅允许 Editor／Development Build 预览；`JourneyUI.ShowFirstIntroduction()` 使用实际预制体。Duration／Reveals／Scroll Progress／White Opacity 可在 Inspector 配置；ScrollTrack 为绘制轨道，TimelineInputTrack 仅用于输入。原叙事动画曾完成 61 帧逐像素比对；新增金色导航使用标准 Image、CanvasGroup、AnimationClip、AnimatorController，可直接在 Inspector 和 Animation 窗口编辑，当前预览增加箭头动画帧。

## 2026-12-03 立体卡片展示

实际图鉴点击小卡后使用可编辑 `CardPreview3D.prefab`：全屏深色遮罩、中央悬浮大卡和右上关闭按钮，渲染 `CardPreview3DRig.prefab` 中的正反面薄片模型；原详情面板及翻面／回正按钮默认隐藏。配置、操作与验收方法详见 [3D卡片展示配置与使用指引](3D卡片展示配置与使用指引.md)。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyCardPreview3DView.cs](../Script/Runtime/UI/JourneyCardPreview3DView.cs) | 挂展示 UI 根节点；管理全屏深色背景上的悬浮大卡、收录状态、模型复用和右上关闭回调，F 翻面、R 回正。保留隐藏的标题／说明和翻面／回正按钮引用及 Flip／ResetView API；Show 只更新数据，不重新启用隐藏节点。布局和颜色直接编辑 UI 预制体，不在打开时重建。 |
| [JourneyCardPreview3DRig.cs](../Script/Runtime/UI/JourneyCardPreview3DRig.cs) | 挂模型根节点；专用 Camera、CardPivot、正反面 World Space Canvas 与嵌套 CardSlot，处理完整水平旋转、上下倾角、平移、缩放和锁定卡背。渲染贴图按需创建、隐藏／销毁释放；专用 CardPreview3D Layer 与远处独立世界坐标隔离关卡，首次制作优先选空闲第 30 层。CardBody 使用独立圆角网格与哑光材质；改厚度需同步 Canvas 和覆膜的 Z 偏移。Highlight Surface / Enable Highlight / Highlight Strength 控制独立卡面淡反光，默认强度 0.16，通过属性块更新，不复制材质；随真实观察角变化，不循环扫光。 |
| [JourneyCardPreview3DInput.cs](../Script/Runtime/UI/JourneyCardPreview3DInput.cs) | 挂显示预览的 RawImage；左键／单指旋转，右键或中键／双指平移，滚轮／捏合缩放，关闭清理输入；只接收展示区域操作。 |
| [JourneyCardPreview3DTools.cs](../Editor/JourneyCardPreview3DTools.cs) | Editor 显式菜单：打开展示 UI、打开模型、创建缺失展示并绑定图鉴。可为已有模型仅补充缺失的 HighlightSurface／材质／网格与绑定，已有几何、卡面和摄像机不重建；已有高光层不重复添加。新 UI 默认居中暗幕，旧 UI 仅在主动执行“应用居中暗幕展示样式（明确修改UI）”菜单时迁移。 |
| [Test-CardPreview3D.ps1](../../Tools/Test-CardPreview3D.ps1) / [Validate-CardPreview3D.cs](../../Tools/Validate-CardPreview3D.cs) | 在隔离 Unity 工程制作与验证实际图鉴、渲染与操作、资源清理；`-InstallValidatedAssets` 显式安装验证后的首次制作资产；可选 `-RestyleAsLightbox` 仅用于明确迁移旧 UI，普通测试保留手工布局；报告在 outputs/card-preview-3d。 |

`JourneyCollectionBookView.cardPreview3D` 绑定图鉴中的展示实例；`JourneyFlashcardPanel` 优先打开 3D 展示，未绑定时兼容原二维详情。关闭或 Esc 返回原页；未收录卡片只显示卡背，原条件数据仍保留在隐藏字段中。六时期复用页的基础卡时期、收录键和条件文案使用实际当前时期。

卡面按本次要求使用 `CardSurfaceHighlight.shader`、`CardSurfaceHighlight.mat` 和 `CardHighlightSurface.asset` 提供随旋转变化的轻微覆膜反光；材质可调高光集中程度、展开形状、淡彩色与色调。全屏背景和关闭按钮继续保持哑光。

## 2026-12-02 UI 功能接入

功能表、Inspector 配置与限制详见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。本节覆盖此前“设置仅展示”“图鉴状态图尚未绑定”等阶段性说明。

| 脚本或工具 | 职责与配置 |
| --- | --- |
| [JourneyLoadingView.cs](../Script/Runtime/UI/JourneyLoadingView.cs) | 挂 LoadingPanel 根节点；六个已有 Image 初始白色、每 0.2 秒单个暖赭金循环，真实时间播放、重开复位；Display Seconds 默认 2，由异步场景流程读取。 |
| [JourneySettingsView.cs](../Script/Runtime/UI/JourneySettingsView.cs) | 挂 SettingsPanel；绑定音乐／音效滑块、手册／联系／语言／不存档说明、退出与说明弹窗。Contact Text 和 Manual Text 在 Inspector 编辑；不创建 UI 或存档。 |
| [JourneyStageProgressView.cs](../Script/Runtime/UI/JourneyStageProgressView.cs) | 挂 PausePanel 与 StageTransition；注入实际时期、百分比、当前／下一期、Filled Image 和六期角色图，不移动布局。 |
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
| [JourneyCollectionBookView.cs](../Script/Runtime/UI/JourneyCollectionBookView.cs) | 保存双页签、书页、六时期与 Boss 卡位、基础卡、大卡详情、3D 展示和翻页引用。 | 挂在 CollectionBook.prefab 根节点；位置和样式直接编辑预制体，Groups/Slots 和 Spreads 对应预先摆放的节点；Card Preview 3D 绑定嵌套的立体展示实例。 |
| [JourneyCollectionCardView.cs](../Script/Runtime/UI/JourneyCollectionCardView.cs) | CardSlot 分层绑定人物、卡名、时期、引语、颜色徽章与道具；ApplyStage 按时期加载皮肤，保留布局和用户文字样式。 | CardSlot.prefab 根节点；Preview Stage 与 Apply Skin On Enable 控制默认时期；文字统一 MiSansRegularSDF。 |
| [JourneyCardSkinCatalog.cs](../Script/Runtime/UI/JourneyCardSkinCatalog.cs) | 六时期卡底、颜色徽章、道具图片的 Resources 路径和名称目录，按需加载并缓存 Sprite。 | Assets/Resources/JourneyCardSkinCatalog.asset 的 Skins；路径不带扩展名。 |
| [JourneyCollectionCardViewEditor.cs](../Editor/JourneyCollectionCardViewEditor.cs) | 在卡面组件 Inspector 提供“应用所选时期素材预览”按钮，支持 Undo；不自动生成或覆盖预制体。 | CardSlot 根节点的 JourneyCollectionCardView 自定义 Inspector。 |
| [Import-CardDeck.py](../../Tools/Import-CardDeck.py) | 原样导入卡组 PNG 与 PSD，建立无压缩 Sprite 元数据，保留已有文件和 GUID。 | PNG 到 Resources/JourneyUI/CardDeck，PSD 到 ArtSource/CardDeck；清单在 outputs/card-slot-upgrade。 |
| [Use-CardBrandImage.py](../../Tools/Use-CardBrandImage.py) | 从用户原闪卡裁切透明“浮生六阶”图片字及两个箭头，将 CardSlot/Brand 改为标准 Image，并按原图相对位置及大小对齐；其余 TMP 不变。 | 显式运行；已有标题图片不覆盖，后续在 Brand 的 Source Image 调整。 |
| [Restyle-MainMenuTitle.py](../../Tools/Restyle-MainMenuTitle.py) | 提取已确认卡背中的白色书法字形，制作 #B9854B 纯色文字与白色外沿的透明主菜单标题。 | 默认仅输出预览；加 --install 显式替换 TitleLogo.png，保留元数据、引用与预制体布局；原图备份和预览位于 outputs/main-menu-title-ochre。 |
| [Upgrade-CardSlot.ps1](../../Tools/Upgrade-CardSlot.ps1) / [Upgrade-CardSlot.cs](../../Tools/Upgrade-CardSlot.cs) | 隔离 Unity 工程中一次性升级现有 CardSlot 分层卡面，验证六时期、MiSansRegularSDF、按钮、布局保留及重复执行保护。 | 加 -InstallValidatedAssets 安装验证后的卡片和缺失目录；保留书本、字库和之后的手工修改。 |
| [JourneyFlashcardItemView.cs](../Script/Runtime/UI/JourneyFlashcardItemView.cs) | 保存闪卡列表项的按钮、标题、未解锁提示和选中标记。 | 挂在 FlashcardListItem.prefab 根节点；图鉴按走向数量实例化并复用，反复打开不会重复创建。 |

### 人生抉择

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [LifeEventDirector.cs](../Script/Runtime/Events/LifeEventDirector.cs) | 按进度或实体触发器打开抉择，确认后记录本轮选择并应用走向/增益，继续时倒计时与保护；支持纯预览。 | 会话自动添加；Schedule By Progress 默认开启。幼年、老年不触发正式抉择；事件期间暂停游戏推进。不要用旧 Answer 问答替代。 |
| [LifeEventState.cs](../Script/Runtime/Events/LifeEventState.cs) | 声明本轮选择记录、待选快照和防重复提交数据；Commit 将一个待选事件写入本轮历史。 | 纯内存数据，不挂载、不跨局读档。重生/返回主菜单后由会话清空当前人生记录。 |
| [LifeEventSettings.cs](../Script/Runtime/Events/LifeEventSettings.cs) | 声明三类抉择、增益类型、事件与三个选项；校验ID唯一性及内容。 | Assets/Resources/LifeEventSettings.asset：四个时期各3个事件；kind 依次 StageBenefit/Direction/DemonBenefit，triggerProgress 默认.15/.35/.58；options 必须3项。走向填 routeId，增益填 benefit/benefitAmount。 |
| [LifeEventTrigger.cs](../Script/Runtime/Events/LifeEventTrigger.cs) | 可选实体事件范围：追踪玩家进入/离开，向Director提出请求，并显示范围Gizmo。 | 手动触发模式时挂在安全区域，BoxCollider2D 勾 Is Trigger；eventId 选事件库ID，requireGrounded 控制落地要求，reserveFlatGround+safePadding 仅在程序地形模式预留平地。自动模式无需重新布点。 |

### 走向与闪卡

| 脚本 | 具体作用 | 挂载与配置 |
| --- | --- | --- |
| [JourneyFlashcardCollection.cs](../Script/Runtime/Routes/JourneyFlashcardCollection.cs) | 本次应用会话内记录走向闪卡 ID，去重；正式、测试、烟测分别用内存集合。 | 静态工具无需挂载。Clear 清当前集合，ResetSession 清所有集合；每次启动/进入 Play 自动清空，不使用 PlayerPrefs 或文件。 |
| [JourneyFlashcardPanel.cs](../Script/Runtime/Routes/JourneyFlashcardPanel.cs) | 绑定双页签书本、翻页、锁定收录条件、3D 卡片展示、人物与 Boss 数量；兼容旧二维详情和列表视图。 | JourneyRouteRuntime 自动添加；资源由 JourneyUIPrefabs 绑定，人物来自 JourneyRouteSettings，Boss 来自 JourneyDemonSettings；进入时期和完成 Boss 的收录键与走向闪卡共用会话内存集合。关闭立体展示返回原页，Esc 优先关闭展示，打开期间不允许左右翻页；仅更新数据和可见性，不创建或重排书本节点。 |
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

当前索引逐项覆盖 131 个自有 C# 文件（Assets/Script 与 Assets/Editor）。Unity 包、TextMesh Pro 示例和其他第三方资源不计入此表。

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

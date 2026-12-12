> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# UI 预制体编辑说明

## 2026-12-06 心魔来袭预警图（素材已导入）

透明主体图片位于 `Assets/Resources/JourneyUI/BossWarning/BossWarning.png`，1577×447 RGBA；单行“心魔来袭！”与上下规则斜纹，已去除斜纹两端多出的方块，统一纯色哑光红 #C84D47。已配置 Sprite (2D and UI)／Single、Full Rect、透明 Alpha、关闭 Mip Maps、Bilinear／Clamp、NPOT 不缩放、Max Size=2048、无压缩，保留文字清晰度。可直接拖入已有 UI Image 的 Source Image；Image Color 设白色、开启 Preserve Aspect 保持原图颜色与比例。本次仅放入素材，未新建界面或接入 Boss 出场逻辑。

## 2026-12-05 路线终点旗与六时期配色（当前）

实际 `GameHUD.prefab` 已配置终点 `LevelRoute/RouteEnd/FinishFlag`：暖赭金哑光旗面、米色旗杆和白色外沿。旗子是独立 Image，RectTransform 可直接编辑，固定在终点，不随进度小人移动。

`RoutePlate` 使用白色外形遮罩，子节点 `RouteFill` 是可染色内底；`Skyline` 使用白色城市遮罩。根节点 `JourneyLevelHUDView` 的 **Route Background / Route Scenery / Route Themes** 绑定两层 Image 和六组深浅纯色（按幼年、童年、少年、青年、中年、老年顺序）：

| 时期 | 深色底 | 浅色城市 |
| --- | --- | --- |
| 幼年 | #C7808D | #EDB9C1 |
| 童年 | #D9B15B | #F1D48A |
| 少年 | #6F9DBB | #B4D3E5 |
| 青年 | #45654B | #78977D |
| 中年 | #79503D | #A7775D |
| 老年 | #76685F | #A09387 |

2026-12-05 黄色预览确认：童年期采用用户确认的奶油黄底 **#D9B15B** 与浅麦黄色城市 **#F1D48A**，同时更新 Inspector 编辑预览的 RouteFill／Skyline 颜色。使用已有可编辑 Image 分层实现，保持米色小人、白色外沿、终点旗和原布局。批准效果图留在 `outputs/route-stage-color-preview/butter-yellow-flat-preview.png`。

2026-12-05 粉／蓝预览确认：幼年（幼儿）期采用豆沙粉底 **#C7808D** 与浅粉城市 **#EDB9C1**；少年期采用柔和蓝底 **#6F9DBB** 与浅雾蓝城市 **#B4D3E5**。更新实际 GameHUD 的 Route Themes[0]／[2]，进入对应关卡时自动应用；童年黄色与其余时期保留。使用原可编辑 Image 与项目时期人物剪影，保留白色外沿、米色小人、旗子、进度线与布局。已确认效果图为 `outputs/route-stage-color-preview/rose-pink-flat-preview.png` 和 `adolescence-blue-flat-preview.png`。

`PlayerMarker/StageSilhouette` 绑定实际 Route Portrait，Stage Portraits 为六张 `LevelHUD/RouteInfancy～RouteOldAge.png`。它们复用项目 LoadingReference 的六时期人物轮廓，统一透明画布与落脚线；Image Color 为 **米色 #FFF2D1**，Preserve Aspect 开启。切换时期时换剪影，不影响左下角色头像。

配色和路线剪影只在时期改变时按数据更新；同一时期的重复 Refresh 不重置 Image Color 或精灵，方便运行中 Inspector 调试。小人仍只更新进度 X，保留原 Y、Z、尺寸与锚点；未增加运行时生成或重排逻辑。

`Tools/Prepare-RouteStageArt.py` 只首次创建缺失的遮罩、六张小剪影与简单旗子，不覆盖已有 PNG／meta；`Tools/Configure-RouteStageThemes.py` 是本次显式一次迁移，仅给当前预制体添加 RouteFill／FinishFlag、配色和图片绑定，已有配色时停止。`Tools/Validate-RouteStageThemes.cs` 在隔离工程验证真实六关启动、六组颜色和米色角色、终点旗、0/37/100% 与重置、小人高度／深度保留，以及普通／宽屏／小画幅。备份、配色清单和截图在 `outputs/route-stage-themes/`。

## 顶部进度条小人高度

`GameHUD.prefab → SafeArea/LevelHUDArtwork/LevelRoute/PlayerMarker` 的 RectTransform 控制小人高度、尺寸与锚点，子节点 `StageSilhouette` 控制剪影图片及其偏移。运行时 `JourneyLevelHUDView.Refresh` 只根据 RouteStart / RouteEnd 与关卡进度更新小人在父节点坐标中的 X，保留 Inspector 设置的 Y 和 Z。

此前直接写入端点插值的完整世界坐标：端点位于路线顶部，小人中心在更下方，开局第一次刷新就把小人拉高。现只更新横向进度；修改小人高度直接调整 PlayerMarker 的 Pos Y，无需修改端点高度。此次不修改预制体布局、字体或图片。`Tools/Test-RouteMarker.ps1` 验证实际进入关卡时高度、0%／37%／100% 及重置、再次编辑高度与深度，以及三种画幅；预览位于 `outputs/route-marker`。

## 统一视觉约定

后续新增或修改的 UI 统一使用纯色哑光风格。标题条、按钮及其他控件不使用光泽、渐变高光、反光或高光带；允许保留清晰描边和纯色内沿。该规则同步保存在项目根目录 AGENTS.md。

## 打开和修改

2026-12-02 设置页改版：`SettingsPanel / SafeArea / SettingsArtwork` 现为 820×590 横向奶油色面板，沿用 PausePanel 的暖赭金哑光标题与左上圆形徽章。右上 `CloseButton` 为独立暖赭金圆形按钮、米白叉号，继续绑定原 Back 返回。界面语言、音乐、音效在上半区；联系我们／游戏手册、清空存档／手动存档分两列，下方保留退出游戏和版本号。历史竖排布局说明以此条为准。

原按钮、两个可见音频 Slider、隐藏的 LegacyControls 及原总音量引用均保留。语言、存档等展示控件没有因视觉改版新增业务回调。新图位于 `Assets/Resources/JourneyUI/SettingsMatte`，全部为纯色哑光；图标为独立的米白线条图片。文字为标准 TMP SDF。直接编辑已有 RectTransform、Image、TMP 组件即可修改，运行时不重建或重排。圆角图使用 4x 源图和 Pixels Per Unit Multiplier=4；PauseReference 的标题条使用 2，避免圆角被拉成椭圆。

显式离线工具 `Tools/Build-SettingsMatteArt.py` 仅创建缺失的独立图片，`Tools/Restyle-SettingsPanel.cs` 在隔离工程修改已有控件一次并渲染验证，不随导入或打开页面执行。安装前核对源预制体哈希，备份和 1280／960／1600×720、694×432 截图在 `outputs/settings-matte`。已验证原资源目录引用、8 个按钮、两条滑块、SDF 文案无截断、视口边界，以及实际设置打开、滑块调值、右上关闭和再次打开后布局保留。

在 Project 展开 `Assets/Prefabs/UI`，双击需要修改的预制体进入 Prefab Mode。也可使用 Unity 菜单“浮生六阶 → UI → 打开界面预制体文件夹”。以下 13 个界面已接入游戏，无需再手动拖进场景。

| 界面 | 可直接编辑的预制体 |
| --- | --- |
| 主菜单 | `MainMenu.prefab` |
| 游戏设置 | `SettingsPanel.prefab`，按设置参考图制作的奶油金色面板 |
| 时期开场 | `StageIntroduction.prefab`；全屏米白底、暖赭金标题、深棕描述 |
| 游戏内关卡 UI | `GameHUD.prefab`；顶部路线／剩余进度、右上设置、左下玩家与 Boss 双卡 |
| 暂停 | `PausePanel.prefab` |
| 继续倒计时 | `ResumeCountdown.prefab` |
| 死亡 | `DeathPanel.prefab` |
| 时期过渡 | `StageTransition.prefab` |
| 通关结局 | `EndingPanel.prefab` |
| 回忆查看 | `MemoryPanel.prefab` |
| 人生抉择记录 | `ChoiceHistoryPanel.prefab` |
| 加载提示 | `LoadingPanel.prefab` |
| 闪卡图鉴 | `CollectionBook.prefab`，人物／Boss 双页签书本；原 `FlashcardCollection.prefab` 保留 |
| 书本中的人物与 Boss 卡片 | `CollectionFlashcard.prefab`，预先摆放并绑定；旧列表项 `FlashcardListItem.prefab` 保留兼容 |

所有新资源和节点使用英文，游戏文字和本说明使用中文。F8 测试台按用户要求保留原实现。三选一 `EventChoicePanel.prefab` 保留用户此前的修改，未重新生成；该界面既有的缺失引用见《横屏三选一卡片界面说明》，不属于本次 13 个界面的验证通过范围。

## 常改的位置

### 时期介绍（2026-12-03 简化）

`StageIntroduction.prefab` 只保留一个全屏底图、一个标题和一个描述文本：

- 根节点 `StageIntroduction` 的 Image：不透明米白底 #FFF9E6，可在 Inspector 中直接改颜色或指定 Sprite。没有半透明橙色横条。
- `SafeArea/Title`：暖赭金 #B9854B，真实 MiSansBoldSDF，字号 56，居中排版。
- `SafeArea/Description`：深棕 #5C4129，MiSansRegularSDF，字号 26，自动换行；字号、行距、矩形大小直接编辑此 TMP。

标准 CanvasScaler 使用 Expand 与 1280×720 参考分辨率，背景全屏，安全区只限制文字。JourneyScreenView 的 title、body 保留原引用，content 指向 SafeArea；去掉失效的按钮绑定和正文自动高度组件。`JourneyUI.ShowIntroduction` 仅填写当前时期名称与配置的介绍正文，不覆盖字体、颜色或布局。当前页面不设置开始按钮，沿用现有会话自动进关逻辑。

2026-12-09：六时期介绍使用用户确认的精简文案，正文在 `Assets/Resources/LifeJourneySettings.asset → Stages → Introduction` 编辑。人物状态与生活场景搭配当前时期的能力变化；`JourneyUI.ShowIntroduction` 直接显示正文，不再额外拼接提示。时期过渡引用同一份 Introduction 时同步显示。原有动画、布局、字号和停留时间沿用预制体配置。

- **幼年期**：你对什么都好奇，爬过房间的地板，慢慢认识这个世界。
- **童年期**：秋千和滑梯装满了你的童年，你总想去更远的地方看看。现在可以跳跃和滑铲。
- **少年期**：操场上的风吹起校服，你带着倔强，迫不及待地奔向未来。现在学会了冲刺。
- **青年期**：你提着行李站在月台，开始独自决定人生的方向。你失去了冲刺的能力。
- **中年期**：忙碌了一天，你在车站等车，心里惦记着家人。你失去了滑铲的能力。
- **老年期**：你沿着水边散步，看看晚霞，聊聊往事。如今只能小幅跳跃。

能力配置同步：童年 `canSprint=0`、`canSlide=1`；少年开放冲刺；青年起 `canSprint=0`；中年起 `canSlide=0`；老年保留 `jumpForce=4.5` 的小幅单跳且无二段跳。角色输入和 HUD 均读取时期能力开关。

首次创建缺失的时期介绍使用 `JourneyUIPrefabBuilder.BuildSimpleStageIntroduction`。已有预制体不会自动重建；`Tools/Restyle-StageIntroduction.cs` 仅供隔离工程显式迁移。Unity 编译及六时期×四画幅（1280×720、960×720、1760×720、694×432）实际文案渲染通过，文字无溢出／越界，运行时保留作者字号与颜色；134 个自有脚本索引／元数据审核通过。预览和原预制体备份在 `outputs/stage-introduction`。

### 主菜单

`MainMenu.prefab / SafeArea / MainMenuArtwork` 是当前实际主菜单，设计区域 1280 × 720。左上 `TitleImage` 使用独立的“浮生六阶”透明 PNG，采用参考图 1 的棕色手写笔画与白色外描边；标题由用户选定的 `gpt-image-2.5-sunburst` 生成，再去除杂点并整理为哑光纯色。若修改字形，替换 Image 的 Sprite 即可，显示标题不使用运行时 Text 重绘。原标题、正文与滚动框保留在停用的 `LegacyControls` 内，序列化引用继续有效。

右上 `HangingMenu` 下为四组纸签：`NewGameButtonGroup`、`ContinueGameButtonGroup`、`FlashcardCollectionButtonGroup`、`ExitGameButtonGroup`。各组的 `Cord` 是独立绳子图片，Button 的 Image 是不规则纸张图片，`Caption` 是可直接修改的中文竖排 TextMeshProUGUI，换行分开每个字。字体使用由项目现有乐米小奶泡体制作的 `MainMenuHandwritingSDF.asset`，90 点采样、9 像素 padding、1024 × 1024 动态 SDF 字库；四张纸签默认字号 42、普通字重、TMP Line Spacing 为 -15，不叠加模拟粗体；行距补偿原字体较大的字体行高，保持四行文字完整显示。六个人物下方的 `StageLabel` 同样使用 SDF，默认字号 28。修改文字时编辑可见的 TMP 组件；停用的 `CaptionBinding` 是原 Text 引用，仅用于兼容现有动作绑定，不负责显示。各组最底层的 `PaperBacking` 是参考图向右下延伸的衬边，使用独立的纯色暖赭金 `#B9854B` Sprite，默认相对纸张向右 7、向下 8 个设计单位。修改其 RectTransform 即可调整延伸宽度，Image 可替换图片或调色；它不接收射线，不影响按钮点击。纸张、衬边、绳子、文字、位置及尺寸可分别修改，不在打开菜单时重建。

新游戏仍从幼年开始，闪卡图鉴打开现有书本图鉴，退出游戏沿用 Application.Quit。当前项目规则仍为不存档、不续玩；“继续游戏”按蓝图保留显示，Button 的 Interactable 为关闭，不绑定读取存档或新造进度，不应仅开启交互就视为已有续玩功能。

`Stage01`～`Stage06` 各自包含 `Character` 与 `StageLabel`，从左到右为幼年、童年、少年、青年、中年、老年。人物是从现有六阶段待机图片裁去透明边距后保存的独立 Sprite，未替换游戏角色本体。默认共用脚底基线，并保留幼年爬行和各时期的身高差。可直接在各自 RectTransform 调整人物尺寸、排列或更换 Image。

左侧 `UtilityButtons` 下的 `SettingsButton`、`SoundButton`、`AboutButton` 仅显示齿轮、喇叭、人像图标。设置进入现有设置页；声音切换静音并恢复上一次非零总音量，同时切换喇叭图片；关于打开本预制体内的 `AboutPanel`。弹窗中的 `Paper / Title` 和 `Description` 文案可直接修改，`CloseAboutButton` 关闭弹窗。无需修改代码添加团队介绍。图标的空 AccessibleLabel 仅为现有 Action Binding 提供兼容引用，不显示文字。

主菜单根节点 JourneyScreenView 的 `Sound Icon`、`Sound On Sprite`、`Sound Off Sprite`、`About Panel` 保存动态绑定，代码仅改图标显示状态、音量与弹窗可见性。新增 Action 枚举追加在原值末尾，不改变其他预制体既有动作序号。重复进入菜单时关闭关于弹窗，保留用户编辑的视觉样式。

主菜单 CanvasScaler 使用标准 Expand 模式，参考尺寸 1408 × 800，给 1280 × 720 的设计区域留出边距，配合原有 SafeArea 组件适配横屏比例。背景是纯色奶油底与两块纯色地面曲线；Ground 独立挂在 Canvas 根节点，使用底部全宽锚点铺满不同横屏比例，AboutPanel 也使用根节点全屏锚点。全部独立图片位于 `Assets/Resources/JourneyUI/MainMenuReference`；标题、纸签与图标不使用渐变光泽。

`Tools/Build-MainMenuArt.py` 只创建缺失的纸签、图标、地面及人物裁切，不覆盖已有图片；`Tools/Build-MainMenuReferenceUI.ps1` 在隔离工程调用配套 C# 工具，明确修改现有主菜单并输出截图，存在 `MainMenuArtwork` 时不重建。`-UpgradeMenuText` 仅显式升级已有普通 Caption / StageLabel 为 TMP，已升级的节点不会重做；不会在运行时或打开菜单时修改字号和布局。检查期间源预制体发生变化则停止安装，防止覆盖后续手工修改。原版备份、694 × 432 小尺寸、四种 720 高横屏渲染、关于弹窗预览与交互验证报告位于 `outputs/main-menu`。

普通弹窗结构为 `SafeArea / Content`。标题在 `Title / Text`，正文在 `BodyScroll / Viewport / TextContent`，按钮按操作命名，例如 `StartJourneyButton / Caption`、`BackButton / Caption`。修改 Text 的字体、字号、颜色，Image 的图片和底色，RectTransform 的位置和尺寸即可。

标题和部分按钮默认开启 Text 的 Best Fit，避免长文字挤出边界；如果需要固定字号，关闭对应 Text 的 Best Fit 后填写 Font Size，或直接调整 Min Size / Max Size。

`Content` 的 Layout Element 控制普通界面的宽高上限，默认 820 × 650；其 Vertical Layout Group 控制内边距、间距和排列。按钮自身 Layout Element 的 Preferred Height 控制高度，正文 ScrollRect 分配剩余空间，长文在框内滚动。父节点使用 Layout Group 时，优先在父布局或子项 Layout Element 修改尺寸；如要完全自由摆放，可停用对应布局组件后调整 RectTransform。

2026-12-03 关卡 UI 改版：实际资产仍为 `GameHUD.prefab`，菜单 **浮生六阶 → 关卡UI → 打开关卡预制体** 可直接打开。只保留参考图中的设置按钮、两张角色卡、关卡进度路线、剩余关卡进度文本；双卡分别为玩家和本关 Boss。旧 Header、触摸按钮、提示文本与 FearShade 留在停用的 `SafeArea/LegacyControls` 中，原数据／按住事件引用保留，当前版本不显示这些旧控件。

| 节点 | 编辑方式 |
| --- | --- |
| SafeArea/LevelHUDArtwork/LevelRoute | 顶部中央路线，深蓝绿色纯色底、城市剪影、暖金色线、15 个节点；RectTransform 调位置与尺寸 |
| LevelRoute/PlayerMarker | 项目时期角色作进度标记；仅此节点的位置由实际进度在 RouteStart／RouteEnd 之间插值 |
| LevelRoute/RemainingProgressTag/RemainingProgress | 下挂米色纸签，标准 TMP，显示“剩余进度 XX%” |
| LevelHUDArtwork/SettingsButton | 右上暖赭金 #B9854B 双齿轮与白色外沿；标准 Button，绑定 Settings 动作 |
| CharacterCards/PlayerCard | 左下玩家卡：项目角色头像、玩家名（未取名时为时期名）、当前／最大血量；绿色条表示血量，蓝绿色角标显示实际能量 |
| CharacterCards/BossCard | 玩家卡右侧 Boss 卡：本关心魔名称、项目立绘、遭遇状态；配置战斗 Boss 时显示实际当前形态血量 |
| 两张卡内 CardPlate / Inner / Portrait / NameTag | 白色圆角矩形外沿、米色圆角矩形内底、左上叠放头像、圆角矩形名称签；独立标准 Image 与 TMP |

角色框按最新参考修正为简单圆角矩形，头像叠在左上角、探出底板；取消异形卡边、棋盘格和右上等级圆签。CardPlate 是白色标准 Image，子节点 Inner 是米色标准 Image；两层使用独立九宫格圆角 Sprite（RoundedCardOuter／RoundedCardInner），Image Type 为 Sliced。外圆角约 10、内圆角约 7 个设计单位，可在 Inspector 调整色彩、长宽和边框厚度，拉伸时保持圆角形状。旧 CheckerPatch／LevelBadge 如存在则停用。名称底签也使用 RoundedCardInner 九宫格 Sprite，纯色浅棕，无斜切边；底部角标图标改为米白单色护盾 ReferenceShield，数值绑定保持原样。底部蓝绿色角标与宽绿色血条独立，血量文本靠右置于血条上方。名称、血量、角标数值均为 TMP，不烘焙进底图。

玩家血条已由原先误用的关卡进度改为真实血量。PlayerController 的 CurrentHealth／MaxHealth 映射已有规则：通常 1/1；已有 SetProtected(true) 为 2/2，受击消耗保护后 1/2，再受击死亡为 0/2。没有更改敌人伤害、关卡难度或把参考图 100/150 当成实际数值。走向保护仍按原 TryProtect 机制抵挡，不计入基础血量。能量角标读取原 PlayerController.energy；Boss 角标读取实际 Boss 当前血量，未配置战斗血量时显示“—”。

新头像位于 LevelHUD/HeadInfancy～HeadOldAge，直接裁自项目六时期已有角色，主菜单原图保留；顶部进度标记继续使用原全身图。根节点 JourneyLevelHUDView 的 Player Card Portraits 单独绑定卡面头像，Stage Portraits 继续绑定路线标记。

所有新底板、齿轮和卡片均为哑光纯色、清楚白色外沿，没有渐变、高光或反光。素材目录为 `Assets/Resources/JourneyUI/LevelHUD`；角色复用主菜单六时期素材，Boss 默认复用本关 JourneyDemonSettings 中的 Sprite，有战斗形态时优先使用当前形态立绘。根节点 `JourneyLevelHUDView` 的 Stage Portraits、Boss Portraits 可在 Inspector 分时期指定卡面。没有心魔的幼年／老年显示“本关无心魔／安心向前”，不虚构敌人血量。原有跑图挑战显示“尚未登场／遭遇中／已通过”，只有实际战斗 Boss 才显示血量数值。

CanvasScaler 使用 1280×720 与 Expand，SafeArea 处理安全区；HUD 本身透明，不包含场景背景。设置从游戏中打开时暂停，右上关闭后经过原三秒倒计时返回关卡；从主菜单打开仍返回主菜单，从暂停页打开则返回暂停页。运行时只刷新动态文字、立绘、进度值和路线标记，不创建或重排 UI。

`JourneyLevelHUDTools.AuthorMissing` 只供首次创建缺失 UI 或显式隔离迁移；已有 JourneyLevelHUDView 时直接保留。RestyleReferenceCards 仅供本次显式离线修改，后续打开／导入／Play 不调用。`Tools/Build-LevelHUDArt.py` 与 `Build-LevelHUDCardArt.py` 仅创建缺失的分层 Sprite 和项目头像裁切；`Tools/Validate-LevelHUD.cs -referenceCards` 在隔离工程迁移并检查真实目录引用、六时期四画幅、进度边界、血量受击变化、设置暂停／返回和重复创建保护。预览背景只用于 outputs 下截图，不安装进 HUD 预制体。

本次验收：LEVEL HUD VALIDATION PASSED。六时期在 960×720、1280×720、1760×720、694×432 下共 24 张卡面截图，另有 0／36／100% 进度预览；可见 TMP 无溢出、布局无越界，玩家取名数据与时期切换正确，无心魔时期有明确文案。主菜单设置返回、游戏设置暂停／关闭／三秒倒计时恢复，以及暂停页设置返回均通过。136 个自有脚本元数据／索引审核通过，保留原有 45 个脚本 GUID。安装前核对源预制体哈希，原 GameHUD 备份在 outputs/level-hud/GameHUD.before-level-ui.prefab。

圆角矩形卡框与真实血量修正已安装至同一 GameHUD，原 GUID 不变。隔离验证通过实际 HitHazard 的 2/2→1/2→0/2、六时期四画幅和设置恢复流程；最新截图、报告及本次安装前备份位于 outputs/level-hud-rectangle-cards。

暂停界面 `PausePanel.prefab` 已按六点蓝图调整为与设置页一致的奶油色底板、暖赭金标题及按钮。可见内容为 `SafeArea / PauseArtwork`，设计尺寸 820 × 484；`TitleBackground / Title` 为“暂停”，`PauseBadge` 为双竖线暂停徽章。`StageTimeline` 内 `Stage01`～`Stage06` 是六个独立时期节点，各自包含 `Football`（用户提供的足球透明图片）与 `StageLabel`（幼年、童年、少年、青年、中年、老年）。`TrackOutline`、`TrackHighlight` 为独立连接线，可直接修改位置、颜色和宽度。足球与标签当前用于静态展示，不提供时期跳转或进度高亮。

下方 `ExitButton / Caption` 为“退出”，绑定现有 `ReturnToMenu`（结束当前旅程并返回主菜单）；`ResumeButton / Caption` 为“继续”，绑定现有 `Resume`（按原流程进入恢复倒计时）。主目录引用与 PausePanel 原 GUID 保持不变。原正文、回忆/记录按钮和音量控件保存在停用的 `LegacyControls` 中，正文、滚动框及音量的序列化引用继续保留，避免已有运行代码空引用；可见界面只保留蓝图要求的两个按钮。布局全部保存在预制体，无新增运行时布局脚本。

足球 Sprite 位于 `Assets/Resources/JourneyUI/PauseReference/StageFootball.png`，保留提供图片的黑白球面与透明背景；底板和徽章复用 `SettingsReference` 图片。标题条使用独立的 `PauseReference/MatteTitle.png`，退出与继续按钮使用独立的 `PauseReference/MatteButton.png`，填充均为纯色暖赭金 `#B9854B`，无渐变光泽，保留棕色描边与浅色内沿，可在两个按钮的 Image 上替换。`Tools/Prepare-PauseFootball.py` 只做裁边和缩放，已有输出时停止；`Tools/Build-PauseReferenceUI.ps1` 在隔离 Unity 副本执行一次明确的预制体修改并生成四种横屏渲染，已有 `PauseArtwork` 时不重建，不会在 Unity 导入或打开界面时自动运行。源 PausePanel 在检查期间发生编辑时停止安装。验证结果及改版前备份位于 `outputs/pause-ui`。

当前图鉴为 `CollectionBook` 的 `SafeArea / BookContent`，侧边两个页签切换人物和 Boss。人物分为 CharactersSpread01 与 CharactersSpread02；Boss 位于 BossSpread01；CardDetail 为详情。卡面修改 `CollectionFlashcard.prefab`，卡位位置和灰色加号修改书本中的 CardSlot。详细步骤见 [书本图鉴预制体说明](书本图鉴预制体说明.md)。旧 `FlashcardCollection` 的列表与详情布局保留兼容，只有重新绑定旧入口时才会使用。

设置界面现为参考图样式：`SettingsPanel / SafeArea / SettingsArtwork`，加入音乐、音效滑块后设计尺寸为 504 × 684。PanelBackground 为奶油色底板，TitleBackground 为“游戏设置”标题，GearBadge 为左上齿轮圆标，CloseButton 为右上红叉；LanguageSelector 是中文选中、English 未选中的双段条。ContactButton、ManualButton、ClearSaveButton、ManualSaveButton、ExitGameButton 各自包含独立 Caption 和 Icon；VersionLabel 显示 `Version No.1.0`。截图中的代码编辑器背景不属于游戏面板，游戏保留深色遮罩。

语言条下方新增 MusicVolumeRow（音乐）与 EffectsVolumeRow（音效）。每行包含 Label 和标准 UI Slider，Slider 内 Track、FillArea/Fill、HandleArea/Handle 分层可编辑；采用同款棕色描边、暖赭金填充和奶油色圆形滑块。两条默认均为 0.8，范围 0～1，可拖动预览；本次仅补充预制 UI，不接实际音频、存档或数值文本回调。它们不占用 JourneyScreenView.volume，旧会话总音量绑定保持原样。

设置页主色为用户指定的暖赭金 `#B9854B`，应用于标题条、语言选中项、菜单按钮与音量填充；搭配浅奶油底色、深棕文字/描边、浅米色未选中区域。`Build-SettingsReferenceArt.py` 的 PRIMARY 定义主色，渐变高光使用相近浅色。`Build-SettingsReferenceUI.ps1 -ApplyOchreTheme` 只在显式执行时同步可见文字的深棕配色。

另提供参考图样式的旗形退出/返回按钮 `SettingsReference/ExitBackButton.png`，512 × 400 透明 PNG，主色 `#B9854B`，向左的奶油色描边箭头。背景与箭头另存为同尺寸 `ExitFlagBackground.png`、`ExitBackArrow.png`，可叠放编辑。由 `Tools/Build-OchreExitButton.py` 绘制，仅交付独立图片，不替换设置面板的现有关闭或退出按钮，也不绑定功能。

旗形按钮已按反馈去除左上及右下的两块多余杂色；箭头使用连续的内外填充轮廓，修复左侧尖角缺口。合图、背景层和箭头层同步更新，保留透明背景与暖赭金主色。

本次只制作设置页预制 UI。语言切换、联系我们、游戏手册、清空存档、手动存档、退出游戏均未新增回调或业务功能；右上角关闭继续使用现有 Back 返回。存档字样只是参考图文案，游戏现有无存档规则保持不变。原操作说明与音量控件保留在停用的 LegacyControls 内，序列化引用仍保留，防止视觉改版影响其他界面的音量逻辑；暂停界面的旧音量滑块随本次蓝图改版保存在停用的 LegacyControls 内，不再显示。

设置美术位于 `Assets/Resources/JourneyUI/SettingsReference`，底板、标题条、黄色/橙色按钮、语言底条和所有小图标分别为透明 Sprite。布局通过 RectTransform 编辑，文案通过 TextMeshPro - Text (UI) 编辑，背景通过 Image 编辑。整个面板不使用打开时重建布局的代码。`Tools/Build-SettingsReferenceArt.py` 负责离线绘制简单图形，`--only-audio` 只输出 AudioTrack、AudioFill、AudioHandle，不覆盖其他美术；`Tools/Build-SettingsReferenceUI.ps1` 在隔离 QA 工程中执行 `Tools/Build-SettingsReferenceUI.cs`，只在缺少 SettingsArtwork 时应用一次；显式使用 `-AddAudioSliders` 可补齐本次两条滑块与配套间距，已有任一音频行时不重建。Unity 导入不会自动运行工具。旧版首次备份和 1280/960/1600 渲染截图在 `outputs/settings-ui`。

## 死亡界面（2026-12-01）

`DeathPanel.prefab / SafeArea / DeathArtwork` 按暂停参考图迭代，保留奶油色面板、暖赭金纯色哑光标题条和按钮。设计区域为 820 × 484；没有足球、连接线或时期进度条。`TitleBackground / Title` 默认“此生落幕”，`EndBadge / Symbol` 默认“终”，都可以直接编辑。

中间 `StageLabel` 显示当前时期，`DeathMessageScroll / Viewport / DeathMessage` 显示当前时期的死亡台词。台词来自 `Assets/Resources/LifeJourneySettings.asset` 的 `Stages → 对应时期 → Death Text`，不再追加统一的“人生不能倒带”段落。预制体文字仅用于编辑预览；字号、字体、颜色、位置和滚动区域大小都通过 Inspector 修改，打开界面时不会覆盖。

| 时期 | 当前死亡台词 |
| --- | --- |
| 幼年 | 世界太危险，你没能保护好自己。 |
| 童年 | 你被害怕困住了。 |
| 少年 | 压力太重，你走不下去了。 |
| 青年 | 生活太快，你没跟上。 |
| 中年 | 你太累了，撑不住了。 |
| 老年 | 这一生，走到这里了。 |

下方 `ExitButton / Caption` 显示“退出”，绑定 `ReturnToMenu`，结束当前旅程并返回主菜单；`RebirthButton / Caption` 显示“重生”，绑定 `StartJourney`，从幼年开始全新人生，不续接死亡位置。根节点 `JourneyScreenView` 的 Body、Body Scroll、Stage、Actions 关联可见控件。原 DeathPanel 的 GUID 和资源目录绑定保留；暂停预制体不受影响。

`Tools/Build-DeathReferenceUI.ps1` 与配套 C# 是明确执行的离线改版工具，在隔离工程内制作缺失的 `DeathArtwork`，已有时保留；不会随 Unity 导入、打开界面或 Play 自动重建。源预制体在检查期间被修改时停止安装。备份、六时期预览、四种横屏宽度渲染及实际死亡→退出、老年死亡→重生回幼年的流程验证报告输出至 `outputs/death-ui`。

## 关卡加载界面（2026-12-01）

实际接入的资产为 `Assets/Prefabs/UI/LoadingPanel.prefab`，通过原有 `JourneyUIPrefabs.asset` 自动加载。新人生、时期场景加载和返回主菜单共用此界面。布局参考提供的横版 Loading 图，中央地球采用足球参考图的粗黑轮廓和白色外沿，海洋为蓝色 `#4A95C9`，陆地为绿色 `#76A963`；背景为纯色暖金黄 `#D4B536`，无渐变或反光。参考图底部的小锅徽章、四角星、菱形格纹、Loading... 文字和底部进度条分层保留。

| 节点 | 可编辑内容 |
| --- | --- |
| 根节点 Image | 全屏背景色 `#D4B536` |
| `BackgroundPattern` | 全屏平铺的低透明度菱形纹样，不缩进安全区 |
| `SafeArea / LoadingArtwork / Earth` | 蓝色海洋、绿色陆地的地球 Sprite、位置及尺寸 |
| `CharacterArc` | 幼年、童年、少年、青年、中年、老年六个独立 Image，围绕地球上方排列 |
| `PotBadge` | 参考图下方小锅徽章 |
| `Sparkles / Sparkle01`～`Sparkle05` | 独立白色四角星 |
| `LoadingLabel` | 标准 TMP 文字 `Loading...`，使用现有手写 SDF 字库 |
| `ProgressBar / Track`、`Fill` | 进度条底轨和暖赭金填充；Fill 使用标准 Image → Filled → Horizontal |

六张剪影直接取自已有主菜单人物的透明轮廓，内部统一为白色 `#FFFFFF`（2026-12-02 调整），不保留五官或服装色块。可在各自 RectTransform 调整大小、位置、旋转角度，也可分别替换 Sprite。图片位于 `Assets/Resources/JourneyUI/LoadingReference`。当前地球为静态图。

CanvasScaler 使用 1280 × 720 参考尺寸和 Expand 模式，内容通过 JourneySafeArea 避开刘海及手势区，背景铺满屏幕。原版说明保存在停用的 `LegacyControls` 中，兼容引用保留。可见 `LoadingLabel` 绑定根 View 的 Title，进度填充绑定 Progress Fill；运行时不创建视觉节点，也不覆盖字体、颜色、位置和图片。

`JourneyUI.ShowLoading` 打开预制体并清零进度；`SetLoadingProgress` 只更新填充量。`LifeJourneySession.LoadScene` 使用真实 `AsyncOperation.progress / 0.9` 更新进度；资源就绪时显示 100%，保留一帧后激活目标场景。没有假进度或额外固定等待时间，加载很快时显示时间也会较短。完成后沿用原流程进入时期开场或主菜单。

`Tools/Build-LoadingArt.py` 首次创建缺失的图片和元数据，已有文件时跳过；--rebuild-silhouettes 可显式重绘六张剪影并保留元数据。`Tools/Build-LoadingReferenceUI.ps1` 与配套 C# 仅在明确执行时于隔离工程制作缺失的 LoadingArtwork，已存在则不重建；安装前检查源预制体哈希并保留原 GUID。参数 -PreviewOnly 只渲染当前预制体，不安装、不验证原版隐藏控件等布局约定，保留手动调整。备份、四种横屏安全区渲染，以及实际新人生／切换时期／返回菜单加载验证报告在 `outputs/loading-ui`。

## 代码会更新什么

代码只填写时期介绍、当前时期、进度、距离、回忆数、危险状态、倒计时、死亡原因、过渡及结局、回忆与抉择记录、闪卡数量与详情等动态数据；会根据能力、分页和锁定状态开关相应控件。普通按钮标题、菜单说明、字体、字号、颜色、位置、间距、图片底色由预制体保存，重新打开界面不会恢复代码默认布局。

动态文案的实际内容应修改 `LifeJourneySettings.asset`、`LifeEventSettings.asset` 或 `JourneyRouteSettings.asset`；预制体中的动态文字是编辑预览样例。用户可以自由修改节点名称，控制器通过序列化引用绑定，不依赖层级名称查找。

删除、复制或替换已绑定的控件后，在根节点 `JourneyScreenView` 或图鉴的 View 组件补回引用。按钮的 Action Binding 决定点击执行什么操作，通常不需要再填写 Button 的 On Click，游戏只绑定一次。HUD 的按住按钮还需要保留对应 Hold 引用。

## 资源绑定和首次创建工具

`Assets/Resources/JourneyUIPrefabs.asset` 保存 13 个界面和列表项的引用。可以在 Inspector 更换某个界面的预制体，不需要修改运行时代码。普通界面由 JourneyUI 初始化一次并重复使用；图鉴页面同样复用，只按数据数量补充列表项。

`JourneyUIPrefabBuilder` 只在显式调用“创建缺失的界面预制体”时创建缺失文件，不自动运行，不重建或覆盖已有预制体，也不会覆盖已有目录绑定。不要为了调整样式删除资产重新生成，直接编辑预制体即可。

Canvas 参考分辨率为 1280 × 720，按高度缩放；`SafeArea` 避开刘海和手势区，保留用户设置的内边距。相机、Canvas 根和全屏背景不缩进安全区。当前游戏为横屏，UI 使用锚点与标准布局组件响应不同横屏比例。

## 验证

```powershell
powershell -ExecutionPolicy Bypass -File Tools/Validate-Journey.ps1
powershell -ExecutionPolicy Bypass -File Tools/Audit-ProjectScripts.ps1
powershell -ExecutionPolicy Bypass -File outputs/character-clarity/run-qa.ps1 -UIScreens -QaDirectory UIPrefabsQA
```

专项检查在隔离工程中验证：13 个实际预制体、英文节点、中文字体、引用保存与重载、改名与样式修改保留、重复打开不重新生成、主菜单至关卡的实际按钮流程、音量同步、六期回忆翻页、空与非空抉择记录、结局返回、按住按钮释放、图鉴锁定及解锁和列表复用、三秒恢复倒计时。

同时渲染 13 个界面 × 4 种尺寸（1280、1600、1760、960，均为 720 高），共 52 组，包含左右刘海与底部安全区、按钮边界、长文滚动及滑块尺寸检查。报告和 PNG 截图在 `outputs/ui-prefabs`。用户修改的三选一引用缺失单独记录，不会被本检查自动修复或覆盖。模拟屏幕检查不代替手机真机检查。

## 全项目 SDF 字体与蓝天白云背景

126 个旧文字组件已原位升级，View 绑定同步使用 TextMeshProUGUI。主菜单 SkyMeadowBackground 为独立全屏 Image；文案和背景仍通过 Inspector 编辑。字库、轮廓材质、验证结果和现有未完成绑定说明见 [全项目字体清晰度与主菜单背景](全项目字体清晰度与主菜单背景.md)。

## 2026-12-02 功能接入

现有 LoadingPanel、SettingsPanel、PausePanel、StageTransition、EventChoicePanel、CollectionBook 已按当前节点接入功能；主菜单与阶段介绍的流程问题同步修复。新增可编辑说明与卡片详情层，运行时不重建布局。具体功能、2 秒加载与 0.2 秒人物轮播、尚未配置的翻译／联系方式，以及 Inspector 字段见 [UI功能接入与加载动画](UI功能接入与加载动画.md)。

2026-12-03 圆角与护盾细修：底板外沿／米色内底及名称底签均为圆角矩形，玩家和 Boss 的水滴替换为单色护盾；预览与本次备份位于 outputs/level-hud-rounded-cards。


## 2026-12-04 仅替换卷轴后的标题页

前段 FirstJourneyIntroduction 卷轴介绍已恢复：原 GUID、插画、三段旁白、横移／白场及拖动交互保留。仅删除片尾 EndCard“浮生六阶”标题与片尾进入按钮；JourneyFirstIntroductionView 的 Continue At End Card 在原 End Card At（13 秒）自动打开 NamingPanel。NamingPanel 背景为实心米白 #FFFDF6，出场沿用原片尾标题的 1.2 秒淡入节奏；六字取名、欢迎信、幼年关卡顺序保留。可在预制体编辑颜色、布局、Entrance Opacity／Seconds 与衔接时间。

完整流程：新游戏加载→卷轴介绍→片尾位置取名→现有欢迎信→关卡；同人生重开保留名字，后续新人生与 Repeat First Introduction 设置沿用原规则。脚本仅驱动数据与透明度，不重排／重建控件；允许已删旧 HUD 控件和路线头像为空。验证截图及备份在 outputs/scroll-introduction-restored。

## 2026-12-05 关于我们正文

实际 `Assets/Prefabs/UI/MainMenu.prefab` 中 `AboutPanel/Paper/Description` 的正文已替换为游戏介绍与玩法说明，共 84 字（含标点），与原占位正文一致：

> 《浮生六阶》是一款人生跑酷游戏，陪你从幼年走向老年，经历六个阶段。通过跳跃、下滑与冲刺躲避障碍，在关键时刻作出选择，面对成长中的心魔，收集人生闪卡，走出属于自己的旅程。

日常文案直接编辑该正文 TextMeshProUGUI 的 Text；保留原字号、字体、文本框尺寸和自动换行。此次仅修改序列化正文，不新增运行时脚本。

## 2026-12-05 设置透明背景可透出主菜单

### 设置界面的退出游戏

`SettingsPanel.prefab` 的 ExitGameButton 已绑定根节点 `JourneySettingsView.exitGame`。初始化时绑定真实退出回调：Unity 编辑器下设置 `EditorApplication.isPlaying=false`，直接停止 Play；非编辑器构建调用 `Application.Quit()` 关闭游戏。按钮不再打开“请手动停止 Play”的说明弹窗。编辑器 API 包在 `#if UNITY_EDITOR` 中，不进入正式构建。保留原按钮、样式和其他说明弹窗，不需要在 Inspector 的 OnClick 中重复添加监听。

已在隔离 Unity 工程从实际 GameStart 进入设置并触发 ExitGameButton，确认停止 Play、返回 Edit Mode，旧退出说明弹窗保持隐藏。验证记录在 `outputs/settings-quit/validation.txt`；本次未重新打包验证独立程序，非编辑器分支沿用原 Application.Quit。

### 设置按钮共用弹窗的圆角

设置里的语言、联系我们、游戏手册、清空／手动存档等反馈共用 `SettingsPanel.prefab` 的 `SafeArea/SettingsInfoPanel`。其背景 Image 已从无 Sprite 的直角矩形改为现有 `JourneyUI/SettingsMatte/Panel.png`，使用 Sliced 九宫格，Pixels Per Unit Multiplier=2，米色纯色底与暖赭金细边，四角保持明显圆润；Image Color 为白色以保留素材配色。

可直接在该 Image 调整 Source Image、Color 和 Pixels Per Unit Multiplier；倍率越小，显示圆角越大。尺寸、文字、滚动区域与返回按钮保留原配置，`JourneySettingsView.ShowInfo` 继续只更新文案和显示状态，不覆盖圆角或重建节点。实际 Unity 渲染预览在 `outputs/settings-popup-rounded/SettingsPopup.png`。

### 主菜单背景与输入

原 `JourneyUI.Open` 打开设置时会隐藏全部其他界面，因此 SettingsPanel 根节点 Image 的 Alpha 调到 0 也只能看到相机清屏色。现在从主菜单打开设置时，保留同一个 MainMenu 实例在后方显示；设置仍是当前交互界面。MainMenu 根节点新增标准 CanvasGroup（Alpha=1），显示设置期间临时关闭 Interactable 与 Blocks Raycasts，防止后方按钮响应鼠标、触屏或键盘导航；关闭设置或切换其他页面时恢复原值并清理背景状态。

SettingsPanel 根 Canvas 的 Sort Order 配置为 2001，高于 MainMenu 的 2000，确保设置稳定画在主菜单之上。此值直接在预制体编辑，代码不反复改写层级或外观。

透明度继续直接在实际 `Assets/Prefabs/UI/SettingsPanel.prefab` 根节点 **Image → Color → A** 调整，运行时代码不覆盖该值。A=0 完全透出，介于 0～1 为半透明遮罩。中央纸张底图是另一个 Image，需要改变纸张本身透明度时编辑对应节点。Play 中的临时调整停止后不会自动保存，请在预制体编辑并重新运行。不要删除 MainMenu 根节点的 CanvasGroup，也不要关闭 SettingsPanel 全屏 Image 的 Raycast Target。

从游戏内进入设置仍暂停，关闭后倒计时恢复；从暂停页进入则返回暂停页，不显示主菜单背景。隔离验证工具为 `Tools/Test-SettingsOverlay.ps1` / `Validate-SettingsOverlay.cs`，不安装或重建 UI；实际主菜单透明叠加、三次开关、背景输入禁用、重复打开、切换页面清理与游戏内返回验证已通过，报告和实际叠加截图在 `outputs/settings-overlay`。

## 2026-12-04 关于我们关闭按钮

MainMenu 根节点 `JourneyScreenView → Actions → CloseAbout → Button` 必须绑定 `AboutPanel/Paper/CloseAboutButton`。该字段为空时，右上角叉号会显示但无法关闭；已补回引用。关闭行为由 JourneyUI 初始化时绑定，不需要给 Button 额外添加持久化 OnClick。更新后退出当前 Play 再重新运行，以加载修复后的预制体。


## 2026-12-04 六时期纯头像素材

LevelHUD/HeadInfancy、HeadChildhood、HeadAdolescence、HeadYouth、HeadMiddleAge、HeadOldAge 六张 PNG 统一为 150×150 透明头像、纯白外沿，去掉脖子与衣领，并补齐下颌轮廓。HeadChildhood 使用本次确认的头像版本；其余沿原角色头部修整。只原位替换图片内容，保留六张 Sprite 的 meta／GUID 和已接入预制体引用，不改 RectTransform 或主菜单原角色图片。

Tools/Prepare-HeadOnlyAvatars.py 默认只输出预览；--install 为本次显式安装，检查原始备份或上次安装的图片哈希并保留 meta。预览不会改变 installed-hashes.json 中的安装记录；后续手工编辑头像后重跑会因源校验停止，避免覆盖。原图备份、六张成品、合图、ZIP 和校验报告在 outputs/head-avatar-update。

下颌细修：HeadInfancy 原脖子接头留下的凸角和双重轮廓已去掉，从耳下到右脸颊重新补成连续弧线，纯白外沿随新轮廓生成。此次只更改幼年头像内容，其余五张保持原成品；修正前版本保存在 outputs/head-avatar-update/before-chin-fix。

最新五张头像采用用户提供的 image-0 (33)、(36)、(39)、(35)、(40)，分别对应 Infancy、Adolescence、Youth、MiddleAge、OldAge。移除多余透明留白和游离杂点，保留原画与白色外沿，按图一 HeadChildhood 的占比等比缩放、居中放入 150×150 透明画布，并原位替换五张 Sprite；HeadChildhood 完全保留，meta／GUID 不变。本次成品、ZIP、预览和替换前备份在 outputs/provided-heads-150x150。使用 Tools/Resize-ProvidedHeadAvatars.py 生成预览，显式 --install 才安装；旧 Prepare-HeadOnlyAvatars.py 是上一版下颌修整工具，不用于生成当前五张新原画。

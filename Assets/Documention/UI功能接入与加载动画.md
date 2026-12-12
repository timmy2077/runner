> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# UI 功能接入与加载动画

更新：2026-12-02。本说明记录实际游戏接入情况；较早文档中的“仅展示、尚未绑定”说明以此处为准。

## LoadingPanel

实际预制体：`Assets/Prefabs/UI/LoadingPanel.prefab`。根节点新增 `JourneyLoadingView`，六个 `Characters` 按婴儿、童年、少年、青年、中年、老年顺序绑定现有 Image。背景、地球、人物位置和大小沿用当前编辑结果。

- 初始六人均为白色 `#FFFFFF`；首次打开和每次重开都会复位。
- 从 0.2 秒开始依次点亮一个人物，每个持续 0.2 秒，六人循环。点亮色为暖赭金 `#B9854B`；其余五人保持白色，不累积染色。
- 使用真实时间，暂停游戏时间也能播放。隐藏后恢复全部白色。
- `LifeJourneySession` 同步开始真实异步载入和 2 秒展示计时；进度条按展示时间连续推进，不会因场景瞬间读完而跳满。
- 正常场景读完后，在 2 秒结束并绘制满进度后切换场景。若设备真实读取超过 2 秒，界面继续显示、进度保留在 99%，读取完成才进入场景，避免切入未准备好的场景。帧率、场景激活耗时会带来一帧左右误差。
- 新游戏、跨时期、重开时期和返回主菜单共用此流程。重复加载请求会被忽略。

Inspector 可编辑：`Characters` 引用顺序、`Step Seconds`（默认 0.2）、`Display Seconds`（默认 2）、`Idle Color`、`Active Color`。进度条仍使用 `JourneyScreenView.progressFill` 指向的标准 Filled Image。

## 欢迎信退场、阶段介绍入场与显示时长

降世流程：取名 → 欢迎信 → 点“开启这一生” → **按钮淡出、信封上移出屏（真实时间 1 秒）** → **StageIntroduction（阶段介绍）文字从无到有弹出（0.5 秒）** → 界面停留到 `Display Seconds` → `BeginStage()` 开始闯关。

- 欢迎信：`JourneyWelcomeLetterView` 新增 `Exit Seconds`（默认 1）、`Exit Rise Pixels`（默认 900）、`Button Fade Portion`（默认 0.4）。点继续后按钮先淡出、再整封信用 SmoothStep 上移出屏，全部使用 `Time.unscaledDeltaTime`；结束时才调用原完成回调（进入阶段介绍）。期间重复点击被忽略。
- 阶段介绍：`JourneyUI.ShowIntroduction(profile, completed)` 填充标题和正文后启动 `JourneyStageIntroductionView`，**不再拼接 `profile.Controls`**（图二里那行操作说明来自代码拼接，不在预制体上；暂停面板和开局 HUD 提示仍保留该说明）。
- `JourneyStageIntroductionView` 只驱动预制体内已有的文字节点和动画，不生成或重排 UI。首次打开阶段介绍时若根节点没有该组件会补挂一个，已有组件（含 Inspector 配置）不会被覆盖。`Pop Text` 默认开：标题和正文按 `Pop Scale Curve`（0 → 1.12 → 1）在 `Pop Seconds`（默认 0.5）内弹出；若要完全使用自制 Animator 动画，把 `Pop Text` 关掉。动画另支持根节点 `Animator` 的 `Entrance State` / Controller 首段，以及 `Entrance Clip` 对 `Presentation Root` 的采样。演出期间 `IsStageIntroductionPresenting` 为真，会话 Update 的“无开始按钮自动进入”会等待，不会提前闯关。

**控制图二显示时长**：在 `StageIntroduction.prefab` 根节点选中 `JourneyStageIntroductionView`，调整 `Display Seconds`（真实秒，含入场动画，默认 3.5）。脚本不在运行时覆盖该值；没有手动挂组件时首次打开会补挂默认值，想长期改请在 Unity 里给预制体挂上该组件后保存预制体。该时长对每次显示阶段介绍都生效（出生后、重开、跨时期），不只是第一次。磁盘预制体视觉未被脚本改写，Animation 窗口中新录的动画需自行保存预制体后生效。

## 预制体功能表

| 预制体 | 当前功能 |
| --- | --- |
| MainMenu | 新游戏、图鉴、设置、静音与恢复音量、关于与关闭、退出。项目不存档，继续游戏置为不可点击，避免按钮无反馈。 |
| SettingsPanel | 可见音乐／音效 Slider 分别控制音频；关闭返回菜单。游戏手册、联系方式、语言及存档按钮显示可编辑说明弹窗。退出游戏按钮在正式构建中关闭程序，在 Unity 编辑器中直接停止 Play。 |
| StageIntroduction | 一张全屏米白底、一个标题和一个描述文本；读取当前时期介绍，不显示操作说明。点信封“开启这一生”后信封用 1 秒退场，进入此界面时文字 0.5 秒弹出，停留 `Display Seconds`（默认 3.5 秒）后开始闯关；平时没有开始按钮时仍自动进入当前关卡。时长和动画在 `JourneyStageIntroductionView` 中编辑。 |
| GameHUD | 当前时期、进度、距离、回忆、通知、心魔提示及暂停；触屏动作按阶段能力显示。 |
| PausePanel | 继续、3 秒倒计时恢复、结束人生返回菜单；当前时期、当前阶段百分比、两端时期、角色图片和轨道填充绑定实际数据。 |
| ResumeCountdown | 3、2、1 使用真实秒计时，暂停状态下也能完成。 |
| DeathPanel | 显示死亡与时期文案；重生从幼年开始，或返回菜单。 |
| StageTransition | 当前期 → 下一期、100% 进度、两端时期与角色图片；可见退出／继续按钮接入返回菜单／下一阶段，修复旧引用指向隐藏按钮的问题。 |
| EndingPanel | 人生结局、回忆统计、回忆／抉择历史和返回菜单。 |
| MemoryPanel | 按时期查看已获得和未获得的回忆，前后翻页与返回。 |
| ChoiceHistoryPanel | 查看本次人生已确认的抉择、效果，前后翻页与返回。 |
| EventChoicePanel | 适配当前单页 StatCard1～3：点选一张、暖赭金外沿、确认前禁止提交、确认后按钮变“继续”；记录选择并应用效果，继续后直接恢复游戏，无倒计时，保留恢复保护。保留 1／2／3 和 Enter 快捷键，受事件配置控制。 |
| CollectionBook | 正式图鉴。开书动画、人物／Boss 页签、选中彩色与未选中单色图标、人物六时期翻页、Boss 展示、锁定提示、卡片详情和返回。修复资源目录失效引用。 |
| CardSlot | 图鉴缩略卡和详情卡的可编辑分层外观；图鉴控制器注入时期皮肤、人物和解锁信息，单独拖到场景不会自行生成业务。 |
| StatCard | 三选一的卡片模板；EventChoicePanel 为三个实例分别绑定数据与选择动作，单独拖入场景不会自行触发事件。 |
| FlashcardCollection / FlashcardListItem | 旧列表图鉴及列表项已删除；正式入口继续使用CollectionBook。 |
| LoadingPanel | 六个人物轮播、2 秒展示和连续推进的进度条，详见上节。 |

## 设置与音频配置

`JourneySettingsView` 绑定当前可见按钮和滑块。新增的 `SettingsInfoPanel` 是序列化在预制体中的普通 Image、TMP、ScrollRect、Button，可在 Unity 中调整尺寸、字体、颜色、位置和文案。不会在运行时创建或重排。

音乐／音效设置只保留本次应用会话。主菜单喇叭仍控制全局静音，恢复后继续使用各自的音乐／音效设置。原有暂停页的隐藏总音量兼容引用保留。

`JourneyAudioChannel` 保留 AudioSource 初始音量并乘以对应音量系数，不会在拖动滑块时累乘衰减。场景载入时为已有 AudioSource 接入；默认 Auto 将 Loop 源归为音乐，其余归为音效。特殊音源可在 Inspector 显式选择 Music / Effects。运行中动态创建的音源可挂此组件自动读取设置。当前项目未添加新的音乐或音效素材。

尚无全游戏英文翻译和正式联系方式：English 按钮明确提示尚未配置；`JourneySettingsView.contactText` 可填写联系方式。存档功能遵循现有项目规则，不新增保存／续玩：原存档按钮弹出该规则说明，不会清除运行数据或写磁盘。

## 图鉴与事件的编辑入口

`JourneyCollectionBookView.characterStagePages` 启用时，当前人物页四个卡位依次承载六个时期：每期一张基础角色，以及配置中该期的走向卡。时期标题、前后页边界和解锁数据自动同步；不在运行时增删卡位。Boss 页保留现有四组，只展示每期实际配置的 Boss，其余空位隐藏。

四张页签状态图通过 `Character/Boss Selected/Unselected Sprite` 字段指定。锁定卡片也能点击查看获得提示；已收录卡片显示图片与完整可滚动描述。`CardDetailPanel` 是预制体内新增的可编辑详情层。当前人物／Boss 节点原有命名和布局不被重建。

`JourneyEventPanelView` 现仅要求当前页面实际存在的卡片、题干、选择提示和确认控件。没有独立 ResultPage 时，在现有卡片页显示确认结果并复用确认键；未来如重新绑定完整独立结果页，控制器仍支持。可选的 Answer / Scroll / SelectedMark 等不存在时不阻止整个界面打开。

`JourneyStageProgressView` 是暂停／通关的数据绑定组件；填充、文案和角色 Sprite 按运行数据更新，不移动人物、不重新排列轨道。两端标注当前时期与下一时期；老年下一端显示人生终点。

### 2026-12-06 暂停／过关时期小人与代表物

实际 `PausePanel.prefab` 与 `StageTransition.prefab` 根节点均已配置六张 **Stage Portraits**，小人显示当前关卡时期：过关后点击“走向下一程”之前仍显示刚完成时期的小人，进入下一关后才切换。

新增 **Current Stage Icon / Next Stage Icon / Stage Items** 绑定两个现有 Image 与六张项目代表物。顺序与 Settings 的六时期一致：

| 时期 | 代表物 | 前往下一时期 |
| --- | --- | --- |
| 幼年（幼儿） | 奶瓶 | 奶瓶 → 风车 |
| 童年 | 风车 | 风车 → 足球 |
| 少年 | 足球 | 足球 → 电脑 |
| 青年 | 电脑 | 电脑 → 公文包 |
| 中年 | 公文包 | 公文包 → 拐杖 |
| 老年 | 拐杖 | 人生终点（右侧代表物隐藏） |

图片复用 `JourneyUI/CardDeck/奶瓶、风车、足球、电脑、公文包、拐杖.png`。位置和尺寸继续在 `PauseArtwork/StageTimeline/Stage01、Stage02/StageItemIcon` 的 RectTransform 编辑；颜色、比例、人物位置和原轨道样式保留。原两个 Football 节点仅重命名为 StageItemIcon，未重建控件。默认编辑预览与幼年→童年一致。运行时只切换 Sprite 和必要的终点显示状态，缺失代表物槽安全隐藏，不改布局或 Image Color。

`Tools/Bind-UIFunctions.cs` 的显式一次绑定步骤同步代表物引用，但无需重新运行或生成预制体。`Tools/Test-StageTimeline.ps1`／`Validate-StageTimeline.cs` 在隔离工程检查真实六时期、暂停、五次实际通关与下一关按钮、代表物左右映射、小人、37%／100% 填充、老年终点及可编辑布局和颜色保留。源资产备份、核对记录与截图位于 `outputs/stage-timeline-items/`。

验证通过：实际进入六个时期并打开暂停页，完成五次真实通关并点击下一时期按钮，核对全部人物与左右代表物、37%／100% 填充；老年结束与缺失代表物配置无越界，原 RectTransform、Image Color 与源资产在验证期间保留。

## 验证与工具

- `Tools/Validate-Journey.ps1`：运行／编辑器 C# 编译与现有 77,976 条逻辑断言。
- `Tools/Audit-ProjectScripts.ps1`：脚本元数据、历史 GUID、脚本索引完整性。
- `Tools/Bind-UIFunctions.cs`：仅在 `Logs/JourneyValidation` 隔离 Unity 工程显式执行 `UIFunctionAuthoring.Run`，为现有控件接引用、首次补充缺失的详情／说明层，并修复 JourneyUIPrefabs 目录；不放入正式 Assets/Editor，不在导入或打开界面时自动运行。
- `Tools/Validate-UIFunctions.cs`：隔离 Play Mode 验证真实按钮、四个异步切场景、加载时长和中间进度、轮播顺序、两路音量、图鉴和三选一确认／继续。界面布局检查只比较手工制作的加载／时期美术节点，允许标准 LayoutGroup、TMP、Canvas、安全区按内容和屏幕计算尺寸。
- `Tools/Dump-UIBindings.cs`：显式导出预制体层级、组件与可见文案的只读诊断工具。

安装预制体前逐一比较源文件哈希；校验期间用户另改的文件不覆盖。资源 GUID 保留，新增脚本有独立 meta。验证输出与安装前备份保存在 `outputs/ui-functions`，不作为运行资源。

本次验证结果：四次真实切场景展示均约 2.001 秒；UI FUNCTION VALIDATION PASSED，覆盖实际下一阶段按钮；125 个自有脚本索引／GUID 审核通过，原有 45 个脚本 GUID 保留。新增弹窗已离屏渲染检查，正文与返回按钮可见，手工制作的加载／时期美术 RectTransform 在运行前后保持一致。

## 删除旧UI后的加载清理（2026-12-09）

- `EndingPanel`、`ChoiceHistoryPanel`已删除，JourneyUI不再要求加载这两个旧预制体。当前结局继续复用StageIntroduction显示endingTitle/endingText。
- 移除已删除人生抉择历史页的打开、翻页和返回回调；现有抉择选择流程及运行中的选择数据保留。
- JourneyUIPrefabs.asset清除这两个面板的失效screens项，flashcardItem清空已删除FlashcardListItem引用。正式图鉴CollectionBook保持原入口。
- 保留旧枚举数值作为占位，防止存活预制体的screen/action序列化编号错位。其他必需界面缺失仍会明确报错，不把所有加载错误静默忽略。
- 未恢复删除的资源，未重建或重排用户修改的UI预制体。脚本编译与静态引用检查，未启动Unity游戏测试。旧Console记录需要Clear；重新进入运行后观察新日志。

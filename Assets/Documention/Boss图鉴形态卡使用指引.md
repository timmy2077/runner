# Boss 图鉴形态卡使用指引

2026-12-12 更新。正式书本为 `Assets/Prefabs/UI/CollectionBook.prefab`。Boss 页签当前共三页、八张形态卡：首页左侧为童年黑影怪，右侧并排为少年小试卷龙和大试卷龙；第二页为青年两张巨人；第三页为中年三张旋风。Boss 页面隐藏顶部标题、说明和收录统计，保留卡片下方的时期形态标签及翻页页码。

| Boss | 来源情绪 | 形态卡 | 数量 |
| --- | --- | --- | --- |
| 黑影怪 | 对陌生与黑暗的恐惧 | 黑影怪 | 1 |
| 试卷长龙 | 学业与考试的焦虑 | 小试卷龙、大试卷龙 | 2 |
| 路牌巨人 | 面对人生岔路的迷茫 | 路牌巨人、暴走路牌巨人 | 2 |
| 时间旋风 | 工作、家庭与时间流逝的压力 | 小旋风、中旋风、大旋风 | 3 |

## 卡片与编辑入口

八张独立卡片位于 `Assets/Prefabs/UI/BossFlashcards/`，均为现有 CardSlot 的 Prefab Variant，可在 Unity Prefab Mode 直接调整。名字、介绍、立绘分别编辑 `CardArtwork/CardTitle`、`Quote`、`Portrait` 的标准 TMP/Image；字号沿用 8，介绍 Y 沿用 -71.5。各卡介绍分两行显示来源情绪、形态数量和技能摘要，图鉴小卡与 3D 大卡共用。详细描述在书本根组件 JourneyCollectionBookView 的 Boss Cards 配置编辑，包含来源、当前形态、攻击方式和躲避方法。

2026-12-10 技能文案已按 JourneyDemonPatterns、JourneyDemonAttack 与实际 Boss 配置核对。黑影怪交替使用双道水弹与跑道突袭，水弹首发跑道随机，另一道在 1 秒后发射；突袭锁定出招时玩家所在跑道。小试卷龙使用单道试卷连喷，与阴影封路交替。大试卷龙使用随机首道的 A→B→A 连喷，固定两次转向，张数越多喷射越久，每次转向前预警下一道；仍与阴影封路交替。路牌巨人、时间旋风保留高低阴影封路。卡面与详情同步实际技能，连喷编辑入口见《小试卷龙单道试卷连喷》《大试卷龙两次转向连喷》。

| 预制体 | 显示名称 | 时期／Form Index |
| --- | --- | --- |
| ShadowMonsterCard | 黑影怪 | Childhood / 0 |
| SmallPaperDragonCard | 小试卷龙 | Adolescence / 0 |
| LargePaperDragonCard | 大试卷龙 | Adolescence / 1 |
| SignGiantCard | 路牌巨人 | YoungAdult / 0 |
| RampagingSignGiantCard | 暴走路牌巨人 | YoungAdult / 1 |
| SmallWhirlwindCard | 小旋风 | MiddleAge / 0 |
| MediumWhirlwindCard | 中旋风 | MiddleAge / 1 |
| LargeWhirlwindCard | 大旋风 | MiddleAge / 2 |

历史两页版本（2026-12-10）：第一页面保留四种 Boss 的第一形态；新增 BossSleevePage02 展示大试卷龙、暴走路牌巨人、中旋风、大旋风，沿用现有四卡页位置、页头和书本素材。第二页各卡下的时期标签同步为少年、青年、中年、中年。Groups 的 Page 从 0 开始，Boss 卡位的 Boss Form Index 对应形态；Boss Spreads 数组绑定这两个页面。翻页统计仅计算当前页。

## 尺寸和专武区域

`Assets/Art/BossCards/` 是独立图鉴立绘，从对应战斗形态的真实 Sprite 裁掉多余透明留白，将各主体居中放入 512×512 透明画布。2026-12-10 按再次放大的要求，可见高度从 320 调为 400 像素，八张主体统一放大约 25%，对应当前卡面约 64 个 UI 单位；图鉴小卡与 3D 大卡共用这些图片。试卷龙在图鉴素材中旋转 -32° 斜向排布，宽度最大约 501 像素，完整保留长条身体。所有形态保留原长宽比。原始来源记录见 `outputs/boss-cards-2026-12-10/portraits.json`，本次大小与图片边界核对见 `outputs/boss-portrait-larger-2026-12-10/verification.json`。图片导入 GUID 与设置保留。

Boss 卡片关闭 JourneyCollectionCardView 的 Show Weapon Area，隐藏已有 ItemBackground 与 ItemCaption，不显示“专武”或“无”。人物卡保留该区域，无专武人物仍使用现有居中“无”。3D 放大卡通过统一 CopyArtworkFrom 复制同一可见状态，复用 Rig 切回人物卡时恢复专武区，不在运行时重建或重排 UI。

## 收录与验证

沿用 `boss_1` 到 `boss_4` 的收录条件：战胜该 Boss 后同时收录其全部形态，F8“解锁全部闪卡”也能预览八张。没有新增不同形态的战斗解锁条件。

隔离 Unity 已验证两页各四张卡、八张真实按钮打开 3D、情绪与形态介绍、TMP 字形与无溢出、字号 8、Boss 的专武区隐藏以及同一 Rig 切回人物卡后恢复专武区。已逐页检查截图。报告、两页截图、八张放大卡截图及验证源码在 `outputs/boss-cards-2026-12-10/`；未进行 Android 真机复测。

验证脚本只在隔离工程中首次建立缺失的八张卡并定向扩展 Boss 页，检测到已有 BossFlashcards 时拒绝覆盖；日常编辑直接修改正式资产，不重新生成书本。

本次放大后在隔离 Unity 工程重新验证两页八张 Boss 卡和八张 3D 大卡。已查看两页渲染，检查立绘完整、未越过卡内图片框；人物卡切回、Boss 专武区隐藏和原有文字检查通过。图片元数据未修改。预览及报告位于 `outputs/boss-portrait-larger-2026-12-10/`。

技能文案补充后再次验证两页八张卡及八张 3D 大卡，字号 8、TMP 字形与无溢出检查通过。卡面保持两行，已查看书本首页及黑影怪大卡的实际渲染。预览、文案和报告位于 `outputs/boss-skill-copy-2026-12-10/`。

## 紫色卡面与角度幻光

2026-12-10 将八张 Boss 卡的米色区域改为紫色。卡面底板为浅紫色，原有时期纹样为稍深的紫色，立绘框填色为更浅的紫色。后续按反馈把四张背景的纹样与底色差缩小 50%；底色约为 RGB(207,182,229)，纹样由 RGB(155,114,188) 调至 RGB(181,148,208)。四张背景在 `Assets/Art/BossCards/Purple/`，沿用原 Sprite 引用和 meta。

八张 Boss 源卡及书本中四张直接编辑的卡位均关闭 `PortraitGlow`，人物立绘周围没有紫色描边。该节点与旧轮廓图片留在预制体内，仅供恢复旧版时参考。`PortraitFrame` 的 Image Color 控制内框填色，`CardBackground` 的 Source Image 控制底板；卡片结构仍可直接在 Inspector 编辑。

`JourneyCollectionCardView.bossCard` 在八张 Boss 源预制体中启用，书本卡位复制时同步标记。展开 3D 卡后，`CardPreview3DRig` 使用 `CardPivot/HighlightSurface` 让紫色反光随实际旋转角度移动；停住卡片，反光也停住。Boss 默认强度 0.82、锐度 22，人物卡继续使用原有彩虹反光强度 0.32。强度和锐度在 Rig Inspector 编辑，两档紫色在 `CardSurfaceHighlight.mat` 编辑。反光位于卡面，不使用立绘外沿发光。

旧版紫色立绘辉光的隔离渲染报告位于 `outputs/boss-purple-2026-12-10/`，对应的是改动前的历史效果。本次紫色幻光与底纹调整已通过脚本编译、Prefab 序列化引用和四张背景 Alpha 检查；背景前后对比在 `outputs/boss-card-holo-2026-12-10/purple-pattern-before-after.png`。仍需在 Unity Game 视图转动 Boss 卡检查最终反光范围与强度；未进行 Android 真机复测。


## 历史：按时期独占分页（2026-12-12，已被下节取代）

CollectionBook实际预制体的Boss图鉴改为四页：童年1张、少年2张、青年2张、中年3张。每页只展示该时期的全部形态，顺序按第一、第二、第三形态排列。所有8张原卡、解锁规则和3D详情引用保留。翻页与本页收录统计继续读取bossSpreads和groups.page，无运行时重排。

Unity编辑：Assets/Prefabs/UI/CollectionBook.prefab，BossChildhoodPage、BossAdolescencePage、BossYoungAdultPage、BossMiddleAgePage为四个实际页面节点。卡位位置、下方形态说明可直接编辑RectTransform和TMP。分组绑定在JourneyCollectionBookView的Groups中；BossSpreads顺序对应童年到中年。

已静态验证四组1/2/2/3形态、8张卡各出现一次、父子层级和引用完整，保留所有嵌套卡片Prefab实例；未试玩。修改前备份及分页清单位于outputs/boss-book-stage-pages。

## 童年与少年同页（2026-12-12）

用户要求取消童年独占一整页的布局。实际 Boss Spreads 现在依次绑定 `BossChildhoodAdolescencePage`、`BossYoungAdultPage`、`BossMiddleAgePage`。Groups 中童年和少年都使用 Page=0，青年为1，中年为2；仍按各自时期和 Boss Form Index 读取原卡及解锁条件。

首页黑影怪在左页X=-225，右页小试卷龙X=132、大试卷龙X=337，卡位统一Y=0，下方时期标签Y=-178。使用现有卡位和原尺寸，未重新生成卡片。旧 `BossChildhoodPage` 已移出分页目录并停用，保留空节点供编辑记录参考。

所有 Boss 页的 `BossHeading`、`BossCaption`、`BossNote`、`BossRightNote` 节点在预制体中关闭；根组件 `Show Boss Collection Count` 关闭，只隐藏 Boss 页顶部收录统计，人物图鉴仍显示原统计。位置、大小与开关都在实际预制体里编辑；运行脚本只负责翻页和数据，不重排卡片。

Unity 2022.3.62f3隔离预览已完成：已逐张查看2169:1080下的三个Boss跨页、首页未收录状态和切回人物页的画面；顶部说明不再出现，三卡未重叠或越过书页，页码为1/3至3/3，人物统计保留。八张Boss的按钮及卡片引用与修改前一致。正式资产与预览副本完全一致；未做手机真机试玩。报告和画面位于 `outputs/boss-book-combined/`。

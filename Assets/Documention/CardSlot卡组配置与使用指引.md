> 2026-12-09更新：旧Tools生成／验证工具、程序地形和蘑菇回忆系统已移除；F8测试工具已恢复，现行操作见《F8测试工具使用说明》。原有可编辑资产请结合当前Inspector使用，目录以《当前资源清理与动画目录说明》为准。

# CardSlot 卡组配置与使用指引

## 资源位置

### 2026-12-05 六个道具图标分辨率优化

`奶瓶.png`、`风车.png`、`足球.png`、`电脑.png`、`公文包.png`、`拐杖.png` 六个独立图标由 1024×1024 缩为 **256×256**；Unity 默认与平台 Max Size 同步设为 256，保留无压缩、双线性过滤、关闭 Mipmap 和透明外沿。保留原方形画布／比例、GUID 和 Sprite 引用，普通卡位与 3D 卡片的 StageIcon、ItemIcon 自动共用新版。

该尺寸为普通卡位和现有可缩放 3D 预览留出采样余量；卡底、卡背、徽章底、标题和人物资源继续使用各自原有分辨率。六图 PNG 文件合计由 2,259,766 降到 210,121 字节；按无 Mipmap 的 RGBA32 理论纹理容量，由 24 MiB 降到 1.5 MiB（减少 93.75%，未计驱动开销）。

制作工具 `Tools/Optimize-CardItemIcons.py --install` 确定性缩图并保留透明边缘，备份原图与 meta 到 `outputs/card-item-icon-optimization/originals/`；检测尺寸或备份不匹配时拒绝覆盖。默认不加 `--install` 只导出候选图。报告和六图合图在同一输出目录；`Tools/Test-CardPreview3D.ps1 -BookLayoutOnly` 验证六时期实际卡面、图鉴点击与 3D 放大／旋转等交互，输出 `outputs/card-preview-3d/`。

- `Assets/Prefabs/UI/CardSlot.prefab`：已升级的实际卡位预制体。保留原有 Button、121 × 186 根节点尺寸与 GUID，现有书本中的嵌套实例直接继承。
- `Assets/Resources/JourneyUI/CardDeck`：从下载目录“卡组”导入的全部 21 张原始 PNG，保留原文件名和透明通道。按 Sprite、无压缩、关闭 Mipmap 导入。
- `Assets/ArtSource/CardDeck/闪卡.psd`：原始 PSD，放在 Resources 外，不作为游戏运行时素材加载。
- `Assets/Resources/JourneyCardSkinCatalog.asset`：六时期素材路径和道具名称配置。
- `Assets/Resources/JourneyUI/Fonts/MiSansRegularSDF.asset`：CardSlot 所有可编辑文字使用的现有 TMP SDF 字库。

卡组中的“闪卡.png”保留作参考，预制体已使用分层图片和 TMP 文字，不再把整张含字卡面缩小显示。

## 在 Unity 中调整卡面

双击 `CardSlot.prefab` 进入 Prefab Mode。展开 `CardArtwork`：

| 节点 | 用途 |
| --- | --- |
| CardArtwork | 各时期的完整卡底，运行时按时期切换 |
| Brand | “浮生六阶”及两个箭头，独立 Image；按时期切换 CardDeck/CardBrandInfancy～CardBrandOldAge，沿用原图字形、透明轮廓与白色外沿 |
| PortraitFrame | “人像底.png”，Inspector 的 Image Color 为纯色浅桃色 |
| Portrait | 角色立绘，Image 保持比例 |
| CardTitle | 卡名，独立 TMP |
| Quote | 卡面短说明，独立 TMP，长文省略显示 |
| StageBadge | 六时期的彩色放射徽章 |
| StageBadge/StageIcon | 徽章上的时期道具 |
| StageBadge/StageLabel | 时期名称，独立 TMP |
| ItemCaption | “专武”，仅为原卡面中的图鉴标签，不新增装备系统 |
| ItemBackground | 原“专武底.png”，用配置的时期颜色着色 |
| ItemBackground/ItemIcon | 右下角道具图 |
| ItemBackground/ItemName | 有专武时的道具名称，独立 TMP |
| ItemBackground/NoWeaponContent | 仅无专武时启用的居中 Horizontal Layout Group |
| ItemBackground/NoWeaponContent/NoWeaponName | 独立 TMP“无”，固定14号，整栏居中 |

位置、间距、大小直接修改 RectTransform。文字内容、字号、颜色、对齐直接修改 TextMeshProUGUI。文字默认开启 Auto Size，可在组件中关闭后输入固定字号；所有文字保持 MiSansRegularSDF 和 Normal，不叠加模拟粗体。

Brand 标题按最新要求使用图片字，通过 Image 的 Source Image 更换；RectTransform 已按原卡面 1036 × 1599 的标题区域定位，透明图含原来的两个箭头，比例由相对锚点保持，Image 不再二次缩放适配。其余可编辑文字继续用 MiSansRegularSDF。`Tools/Use-CardBrandImage.py` 仅显式提取缺失标题图片并将 Brand 的 TMP 替换成 Image，同时对齐原图标题区域；不改其他预制体块，已有图片不覆盖。

根节点 `Journey Collection Card View` 的 Preview Stage 是时期选择。选好后点击 **“应用所选时期素材预览”**。该按钮仅替换时期相关素材和时期／道具文案，不动卡名、描述、角色图、布局或字体。普通 Inspector 修改不会自动重建预制体。

## 六时期映射

| 时期 | 卡底 | 颜色徽章 | 道具 |
| --- | --- | --- | --- |
| Infancy／幼年期 | 奶瓶底 | PinkRadialBadge | 奶瓶 |
| Childhood／童年期 | 风车底 | ChildRadialBadge | 风车 |
| Adolescence／少年期 | 足球底 | Mask group | 足球 |
| YoungAdult／青年期 | 笔记本电脑底 | YouthRadialBadge | 电脑 |
| MiddleAge／中年期 | 公文包底 | MiddleAgeRadialBadge | 公文包 |
| OldAge／老年期 | 拐杖底 | ElderRadialBadge | 拐杖 |

映射直接在 `JourneyCardSkinCatalog.asset` 的 Skins 编辑。图片路径相对于 Resources，不带 `.png`，例如 `JourneyUI/CardDeck/YouthRadialBadge`。需要更换颜色底时，把新 PNG 放进 CardDeck，配置新路径即可，不用改代码。

## 运行时动态加载

`JourneyCollectionCardView.ApplyStage(LifeStage.YoungAdult)` 会通过目录中的 Resources 路径加载相应卡底、图片字、徽章、道具图，并同步时期、道具名与底签颜色。目录仅存路径字符串，图片请求后缓存复用；启用卡片时默认应用 Preview Stage。已经显示的 Image／编辑器预览 Sprite 仍会持有引用，不承诺打开图鉴时逐张卸载图片。

书本的数据填充入口 `JourneyFlashcardPanel.SetBookCard` 已调用 ApplyStage，正式数据到达卡位时会切换对应时期皮肤。卡名、立绘和引语仍由原来的收藏数据填充。运行时不生成、重排节点，也不覆盖 Inspector 中的字体、字号或位置。

需要完全手工指定图片时，关闭 Apply Skin On Enable，并避免业务代码调用 ApplyStage。单独更换 Portrait、CardTitle、Quote 不影响时期皮肤。

当前 CollectionBook 中已有的 4 个嵌套 CardSlot 会继承此次升级；书本中另有独立旧图片卡位及尚未接完的详情、收藏绑定，本次保留用户正在编辑的结构。独立旧图片不会自动变成 CardSlot；需要时可用此预制体替换，并在 JourneyCollectionBookView 的 Groups/Slots 补齐绑定。原本缺失的书本绑定不会因升级卡面自动恢复。

## 验证与工具

- `Tools/Import-CardDeck.py`：导入原始文件并写入无压缩 Sprite 元数据。已有项目文件不覆盖；导入核对清单在 `outputs/card-slot-upgrade/import-manifest.json`。
- `Tools/Upgrade-CardSlot.ps1 -InstallValidatedAssets`：复制到隔离 Unity 工程，显式执行一次迁移，检查字体、六时期动态切换、Button、布局保留和重复执行保护，渲染六张预览后安装通过的 CardSlot。
- `Tools/Upgrade-CardSlot.cs`：仅由上述脚本临时放入 QA 工程编译；检测到已有分层卡面后跳过制作，保留之后的手工修改。原项目的书本预制体、字库均不安装覆盖。

这是一次明确授权的旧卡面分层升级。日常调卡面直接编辑预制体，不要运行旧的 CollectionFlashcard 初始生成工具重建卡片。

## 2026-12-04 六时期配色和卡面文案

六时期图片字、右上多角徽章及右下底签已按用户色板配置；上下两处使用相同时期道具。具体颜色、卡名和完整短描述见 [书本图鉴预制体说明](书本图鉴预制体说明.md) 的六时期表。图片字由原 `CardBrandWithArrows.png` 确定性换色，保留白色外沿和原始 Alpha；已有徽章保留轮廓、透明度与资源 GUID。`JourneyCollectionCardView.brand` 引用现有 Brand Image，3D 模型同步同一图片字。

`Tools/Configure-CardStageThemes.py` 默认只准备预览，带 `--install` 才安装本次配色；安装前比对原文件／上次生成的哈希，遇到新手工改动会停止，避免覆盖。备份和记录在 `outputs/card-stage-themes/originals`、`installed-hashes.json`。不要用此工具替代日常 Inspector 编辑。

六张基础卡的文案位于 CollectionBook 的 Base Cards，卡面 Quote 沿用最多 18 字的短文显示规则，本次配置均完整显示。ItemName 自动字号范围为 7～10，适配“公文包”；CardTitle、Quote 仍可直接修改 TMP。隔离验证已检查实际 3D 卡面三处文字无溢出，结果在 `outputs/card-stage-themes/SixStageCards.png`。

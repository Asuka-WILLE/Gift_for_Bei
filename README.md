# 《呆呆萌萌团团镇》（TuanTuanTown）

> **融合「物理抓扔解压互动」与「温馨吃喝住玩小镇经营」的 3D 休闲模拟经营游戏**  
> 主角为 **长草颜团子**，PC（Windows）平台，基于 **Unity 2022.3.62f3 LTS（URP）** 与 **Blender 5.3** 构建。

> **当前源码版本 · v2.0.0（Unity 国际版）**

> **旧版下载 · [v1.9.0 雨雪小镇与小团镇更新器](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.9.0)（2026-12-31）**

[下载 Windows 64 位完整包](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/download/v1.9.0/DaidaimengmengTuanTuanTown-v1.9.0-Win64.zip) · [单独下载小团镇更新器](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/download/v1.9.0/TownUpdater.exe) · [更新日志](CHANGELOG.md) · [更新器使用说明](Tools/TownUpdater/README.md)

**首次游玩**　完整解压 ZIP，进入 `Daidaimengmeng_Win64`，运行 `呆呆萌萌团团镇.exe`。包内附带 `小团镇更新器.exe`。

**从 v1.8.0 升级**　先保存进度并退出游戏。下载上方的 `TownUpdater.exe`，放进旧版游戏所在目录，或打开后用「选择目录」定位到含游戏 exe 的文件夹。点击「检查更新」，确认目标版本后安装。v1.8.0 没有版本标记，首次提示“当前版本未知”是正常现象。旧程序会保留在「旧版备份」，存档沿用原位置。升级前建议另行备份存档。

**雨雪与风**　小雨会让草地和石板逐渐变湿。雨停之后，水洼慢慢退去。冬季更容易飘雪，路面积雪比草地更早消融。风会带起落叶，偶尔还有小龙卷风从广场穿过，让附近的团子打个滚。

| 雨滴与积水 | 草地与道路积雪 |
| --- | --- |
| ![小雨落在草地上](ReviewCaptures/Weather/Rain.png) | ![小镇积雪](ReviewCaptures/Weather/Snow.png) |

**移除装饰**　打开「建造 → 工具 → 移除装饰」，点击装饰底座所在的格子。拱门、路灯和围栏都可以这样移除，底下的道路与地表会保留。

[星愿邮局抽取概率和旧服装转换表](Docs/Market.md)

**星愿邮局**　打开「建造 → 工具 → 星愿邮局」，每封信花费 6666 游戏金币。可收集 18 款装饰、三星和四星特色建筑各 4 款，以及 3 张五星奇观图纸。小镇达到四星即可用新图纸建造星轨天仪、云端飞艇港和珊瑚水宫。全部 7 种奇观都能重复建造、独立施工。

![新增住宅、仓库和奇观](Docs/Market/Blueprints.png)

**自由镇民**　在「居民排班」的星级筛选下方，用加减号设置预留人数，也可以恢复默认的 20%。点击「调至目标」会调整已有岗位。自由镇民可以在长椅聊天、荡秋千、传球或乘坐游乐设施。团子外出吃饭、回屋睡觉后仍保留原岗位。

[查看产线与回收站](Docs/Market.md) · [查看建筑图样、配方和容量](Docs/Festival.md) · [保存和复用建筑模板](Docs/BuildingTemplates.md)

**直达链接**：[v1.2.0 完整版本说明](Docs/Update_2026-12-22_v1.2.0.md) · [新区规划与 20 项科研](Docs/TownPlanning_2026-12-21.md) · [玩法纵深验收报告](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md) · [商业化精修验收报告](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md) · [历史更新说明（2026-12-13）](Docs/Update_2026-12-13.md) · [配乐与音效](ArtSource/Audio/README.md)

![《呆呆萌萌团团镇》正式发售版主菜单](ReviewCaptures/MenuPicnic/07_Volley.png)

---

## 一、项目简介与核心特色

在《呆呆萌萌团团镇》中，玩家扮演小镇镇长兼一双随时可以伸手抓人的“无情大手”，带领一群圆滚滚、头顶长草、呆萌可爱的「长草颜团子」，将荒草地逐步建设为五星梦想小镇：

- **“无情大手”Q 弹物理抓扔（`M3_GrabPhysics`）**：左键拎起团子触发 `(⊙口⊙)` 惊恐表情、`Grabbed_Struggle` 蹬腿与 `Stretch` 拉伸；快速甩手抛飞落地触发 `Squash` 弹跳、`(@_@)` 晕眩 1.5 秒与 `GetUp` 起身，落入建筑光圈自动吸附上岗。
- **高密度自由建造与造景（`M4_GridBuilding` + `Art_Pack1`）**：`2.0m` 主网格 / `1.0m` 子格微调，支持 4 级原地升级（`Lv1 → Lv4`）与 4 种外观变体（`A/B/C/D`）切换、10 种风格道路 16 掩码自动拼接、12 种非道路地面材质多笔刷涂抹、增量 NavMesh 更新与 228 个 Pack1 预制体（含 20 种城镇动物与 4 款栖息小品）。
- **自主三围 AI、动态衣柜与喜剧吐槽（`M5_TuanziAI`）**：9 态自主状态机管理饱食、体力与心情三围（元气 `1.2×` 提速、饥饿 `0.5×` 含泪哭泣、困倦原地 `Slack_Sleep` 流口水打盹、心情差 `15s` 鼓腮小罢工）；支持 10 大职业与 23 款挂点配饰动态换装，以及不遮挡帽子的 3D 中文情绪/吐槽气泡。
- **双轨排班与 1★ 经济生产闭环（`M6_EconomyProd` + `Town_MVP`）**：支持「手抓扔进光圈」与「建筑面板一键 `+` / `-`」双轨排班无缝同步；已跑通 1★ 资源产销（原木、小麦、软绵面包、金币）、建造/升级资源拦截、拆除 50% 返还与 1★ 阶段目标。

- **昼夜与小镇生活**　25 种随机事件轮流登场，团子之间有 9 种双人互动。研究院提供 20 项科研。四星奇观分三阶段建成，竣工后可举办全镇烟花庆典。
- **糖果治愈 UI、AudioMixer 混音与个性化体验（`M8_UI_Audio_Polish` + `Town_Release`）**：实时 3D 微缩主菜单、5 分组 `AudioMixer`（昼夜双 BGM 交叉淡化 + 天气环境音 + Q 弹交互音效）、团子自定义起名/6 种头顶植物/6 种糖果淡染色、6 大类图鉴与 12 项治愈成就墙、一键纯净拍照（`H` 键导出洁净 PNG）、3 分钟 5 步轻量交互式新手引导与 `v4` 原子 JSON 存档（全版本兼容 `v1/v2/v3`）。

| 实时 3D 主菜单与旋转摩天轮 | 100 团子 + 完整 UI 与音频实机压力 |
| :---: | :---: |
| ![实时 3D 主菜单与旋转摩天轮](ReviewCaptures/MenuPicnic/01_Continue.png) | ![100 团子 + 完整 UI 与音频实机压力](ReviewCaptures/S10/Review_S10_07_100Tuanzi_Audio_FullUI_Stress.png) |

---

## 二、技术栈与环境要求

| 组件 | 版本 / 规格 | 说明 |
| --- | --- | --- |
| **游戏引擎** | Unity `2022.3.62f3`（`96770f904ca7`） | 工程目录位于 [`TuanTuanTown/`](TuanTuanTown/) |
| **渲染管线** | URP `14.1.0`（`com.unity.render-pipelines.universal`） | `URP_TuanTuanTown`，MSAA 4x，SRP Batcher 启用 |
| **寻路导航** | `com.unity.ai.navigation` `1.1.5` | 支持运行期增量 NavMesh 烘焙（Walkable `2.8` / Road `1.0`） |
| **3D 美术工具** | Blender `5.3` | 程序化 Python 建模、四视图渲染自检与 FBX 导出流水线 |
| **远程仓库** | [`Asuka-WILLE/Gift_for_Bei`](https://github.com/Asuka-WILLE/Gift_for_Bei) | GitHub 托管 |

---

## 三、开发里程碑进度总览（S0 ~ S10）

> **注记**：原路线图 [`Docs/Development_Roadmap_And_Review_Plan.md`](Docs/Development_Roadmap_And_Review_Plan.md) 中的 `S5` 已按模块解耦原则拆分为独立的 **`S5 (M5_TuanziAI)`** 与 **`S6 (M6_EconomyProd + Town_MVP)`** 两个阶段实施与验收。

| 阶段 | 状态 | 负责模块 / 交付物 | 验收 / Git 里程碑 |
| --- | --- | --- | --- |
| **S0** | ✅ 已完成 | 长草颜团子素体 `v1.0 → v1.3`、[`GDD v1.0`](Docs/GDD_TuanTuanTown.md)、S0~S10 路线图与 Git 建库 | `682042c` / `f8f5d7d` |
| **S1** | ✅ 已过审合入 `main` | 团结引擎 URP 工程与 9 `.asmdef` 骨架、`M0_Core`、`M1_Camera`、`M2_TuanziVisual`、`Test_S1` | Tag [`v0.1-s1-camera-visual`](CHANGELOG.md#v01-s1-camera-visual) · 17/17 PASS（100 团子 `696.3 FPS`） |
| **S2** | ✅ 已过审合入 `main` | `M3_GrabPhysics` 无情大手抓扔系统、团子 `v1.4` 腋下优化、`Test_S2` | Tag [`v0.2-s2-grab-physics`](CHANGELOG.md#v02-s2-grab-physics) · 7/7 PASS |
| **S3** | ✅ 已过审合入 `main` | `Art_Pack1 v2.0` 204 个 FBX（80 建筑、51 道路/草块、50 环境道具、23 配饰）+ 64 色色板 | Tag [`v0.3-s3-pack1-v2`](CHANGELOG.md#v03-s3-pack1-v2) |
| **S4** | ✅ 已过审合入 `main` | `M4_GridBuilding` 双精度网格建造、10 风格道路拼接、12 种地面材质、Pack1 v2.1 增补 20 动物 + 4 栖息小品（共 228 Prefab）、`Test_S4` | Tag [`v0.4-s4-grid-building`](CHANGELOG.md#v04-s4-grid-building) · 12/12 PASS |
| **S5** | ✅ 已过审合入 `main` | `M5_TuanziAI` 9 态自主 AI 与三围、10 职业/23 配饰衣柜、3D 中文气泡、M3/M4 解耦桥接、`Test_S5` | Tag [`v0.5-s5-tuanzi-ai`](CHANGELOG.md#v05-s5-tuanzi-ai) · 12/12 PASS（100 团子 AI+URP `440.9 FPS`） |
| **S6（程序）** | ✅ 已过审合入 `main` | `M6_EconomyProd` 1★ 经济生产链、双轨排班、建造扣费/50% 返还、`ISaveable`、`Test_S6` 与首个可玩切片 `Town_MVP.unity` | Tag [`v0.6.1-review-fixes`](CHANGELOG.md#v061-review-fixes) · 60/60 隔离回归 PASS（100 团子 MVP `350.6 FPS`） |
| **S6（美术）** | ✅ 已过审合入 `main` | `Art_Pack2` 217 个 FBX（12 座 2★~3★ 去同质化中级建筑×16 变体、12 款新职业配饰、13 款街景小品与灯具，复用共享 3 材质） | Tag [`v0.6.2-art-pack2`](CHANGELOG.md#v062-art-pack2) · 217/217 审计 PASS（0 未共享材质） |
| **S7** | ✅ 已完成 | `Town_S7`、Pack2 217 FBX、1★→3★ 生产与商队订单、多片区解锁、4 槽原子 JSON 存档 | [14 项 S7 自动验收](ReviewCaptures/S7/S7_Verification_Report.md) · [S7 收尾报告](ReviewCaptures/S7Closeout/S7_Closeout_Report.md) |
| **S8** | ✅ 已过审合入 `main` | `M7_WorldLoop`（轻昼夜/路灯自发光/跳夜、晴/太阳小雨/顽皮大风、5 个搞笑随机事件、研究院 4 项实用科技树、v2 统一 JSON 存档）、`Test_S8_WorldLoop` 与 `Town_S8` | [12 项 S8 自动验收](ReviewCaptures/S8/S8_Verification_Report.md) · 100 团子 `226.3 FPS` · S1~S8 全量 86/86 PASS |
| **S9** | ✅ 已过审合入 `main` | `Art_Pack3`（87 Prefab，532 共享 3 材质零越界）、4★~5★ 经济与片区 4、露天温泉泡汤、3 阶段可旋转梦想摩天轮奇观、全镇烟花庆典、无尽沙盒、v3 兼容 JSON 存档、`Test_S9_WonderAndPack3` 与 `Town_S9` | [12 项 S9 自动验收](ReviewCaptures/S9/S9_Verification_Report.md) · 100 团子 `298.8 FPS` · S1~S9 全量 98/98 PASS |
| **S10** | ✅ 已过审合入 `main` | `M8_UI_Audio_Polish` 全套糖果风 UI、16 WAV + `AudioMixer` 5 分组昼夜 BGM/环境/音效、实时 3D 主菜单 `MainMenu.unity`、正式发售小镇 `Town_Release.unity`、团子换装起名、6 类图鉴 + 12 成就、纯净拍照模式、5 步新手引导、v4 兼容存档、Windows 64 位独立 `.exe` 打包与实机冒烟 | [12 项 S10 自动验收](ReviewCaptures/S10/S10_Verification_Report.md) · 100 团子 `357.7 FPS` · S1~S10 全量 **110/110 PASS** · `TuanTuanTown.exe` 冒烟 0 报错 |
| **v1.1.0**（2026-12-14） | ✅ 已发布 | 超大四级地图（满级 `148×124` 格）与五分区村落群、Pack4 室内与三 Pass 半透明屋顶、团子入室工位作业（19 栋 37 工位 0 穿模）、20 套职业专属动作与 6 种个性步态、GitHub Release 免安装直玩包 | [S10 世界升级专项验收](ReviewCaptures/S10/S10_Verification_Report.md) · 20/20 动作 · 22/22 工位 · 6/6 步态 · 打包 0 Error（详见 [`CHANGELOG.md`](CHANGELOG.md#v110--超大地图与五分区村落pack4-室内与半透明屋顶20-套职业专属动作与-6-种个性步态2026-12-14)） |
| **v1.2.0**（2026-12-22） | ✅ 已发布 | **奶油手帐焕新与第一视角三键**（挥手比心 `Space` / 助威加速 `E` / 打卡拍照入相册）、**新区一键规划与 20 项团子研究院科技树**（含新建筑莓果甜点屋 / 彩釉窑坊与自动化管理）、**8 项商业化精修**（10 组拟声配音、268 条语料去重、Pack4 室内精修、36 粒子 Juice 对象池、40 步撤销重做、3 槽轮转存档、4 档画质、4K / 21:9 适配）、**4 大玩法纵深**（12 组建筑协同、18 种随机事件、四季 4 节庆、32 项成就、10 种个性词条、5 类社交微互动、12 项委托 + 小镇日记、无情大手特投/救援/叠叠乐/排球） | [玩法纵深验收报告](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md) · [商业化精修验收报告](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md) · [v1.2.0 完整版本说明](Docs/Update_2026-12-22_v1.2.0.md) · 13/13 自动化回归全绿（`195.1 ~ 211.2 FPS`，0 缺字）· Win64 `.exe`（`v1.2.0`）冒烟 0 Error |
| **v1.9.0**（2026-12-31） | ✅ 已发布 | 渐变天气、积雪与融雪、小龙卷风、更新器、移除装饰 | [发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.9.0) |
| **v1.8.0**（2026-12-29） | ✅ 已发布 | 建筑图纸、三座奇观、自由镇民与食宿动作 | [发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.8.0) |
| **v1.7.0**（2026-12-28） | ✅ 已发布 | 产线切换、回收站、石砖订单和星愿衣橱 | [玩法说明](Docs/Market.md) |
| **v1.6.0**（2026-12-28） | ✅ 已发布 | 建筑模板、奇观不限数量、排班分组、装饰分类与定点观看 | [模板指南](Docs/BuildingTemplates.md) |
| **v1.5.0**（2026-12-28） | ✅ 已发布 | 奇观与新街坊，新增 12 款建筑、6 种事件和 4 种双人互动 | [更新说明](Docs/Festival.md) |

---

## 四、仓库目录结构

```text
呆呆萌萌团团镇/
├── ArtSource/                  # Blender 源工程、Python 建模/贴图脚本、Versions/v1.x~v2.x 与四视图预览
│   ├── Characters/Tuanzi/      # 主角长草颜团子（v1.0 ~ v1.3 历史版本与预览）
│   ├── Pack1/                  # 核心小镇资产包（v1.0 ~ v2.1 脚本、28 张预览图与色板）
│   └── Pack2/                  # 2★~3★ 中级资产包（12 建筑/配饰/小品脚本、昼夜全景预览与 217-FBX 审计报告）
├── UnityExport/                # 从 Blender 导出的 FBX、贴图与脚本中转目录
│   ├── Characters/Tuanzi/      # Tuanzi_Base.fbx、FaceAtlas/Body/Sprout 贴图
│   ├── Pack1/                  # 228 个 Pack1 FBX（Buildings/80, Roads/51, Animals/20, Accessories/23 等）
│   └── Pack2/                  # 217 个 Pack2 FBX（Buildings/192, Accessories/12, StreetProps/10, Lamps/3）
├── TuanTuanTown/               # Unity URP 主工程
│   ├── Assets/_Project/
│   │   ├── Art/                # 导入材质、贴图、模型与 10 个 TuanTuanTown/* URP Shader
│   │   ├── Prefabs/            # Tuanzi Prefab 变体与 228 个 Pack1 Prefab
│   │   ├── Scenes/             # Town_MVP.unity 与 Tests/Test_S1~S6_*.unity 沙盒
│   │   ├── ScriptableObjects/  # EconomyConfig_S6.asset、目录与配置资产
│   │   └── Scripts/            # M0~M8 模块代码、Sandboxes/S1~S6 与 Editor 自动化验收脚本
│   ├── Packages/               # Unity 包清单（URP 14, AI Navigation 1.1.5 等）
│   └── ProjectSettings/        # EditorBuildSettings（已注册 6 个场景）与工程配置
├── Docs/                       # 游戏策划文档（GDD）、模块化开发进度规划、新区规划（TownPlanning_2026-12-21）与各版本更新说明（Update_*）
├── ReviewCaptures/             # S1~S10 自动化验收报告（.md）与 1280x720 实机 URP 截图
│   ├── GameplayDepth/          # v1.2.0 玩法纵深与情感留存验收报告（GAMEPLAY_DEPTH_REPORT.md）与 15 张实机截图
│   └── CommercialPolish/       # v1.2.0 商业化体验精修验收报告（COMMERCIAL_POLISH_REPORT.md）与实机截图
├── README.md                   # 项目总览（本文件）
├── HANDOFF.md                  # 跨会话工程交接手册、全量 Session 索引、红线约束与避坑指南
└── CHANGELOG.md                # 按阶段与版本记录的完整变更日志
```

---

## 五、9 大低耦合模块架构与自定义 URP Shader

工程严格遵循 **独立目录 + 独立 `.asmdef` + 接口/事件总线解耦** 原则；`M1`、`M2`、`M4`、`M6` 之间零直接代码引用：

| 模块目录 | `.asmdef` 程序集 | 核心职责 | 允许依赖 | 当前状态 |
| --- | --- | --- | --- | --- |
| `M0_Core` | `TuanTuanTown.Core` | `EventBus`、`ISaveable`、服务注册定位器与跨模块接口/事件 | 无业务模块依赖 | ✅ 已投入使用（S1~S6 持续扩展） |
| `M1_Camera` | `TuanTuanTown.Camera` | 35° 斜视角平移/缩放/中键俯仰旋转、边界限制、双击跟拍 | `Core` | ✅ 已过审（S1） |
| `M2_TuanziVisual` | `TuanTuanTown.TuanziVisual` | 8 表情 `FaceAtlas`、3 同步形态键、6 挂点与材质合批接口 | `Core` | ✅ 已过审（S1~S2） |
| `M3_GrabPhysics` | `TuanTuanTown.GrabPhysics` | 射线拎起、弹簧阻尼、抛飞抛物线、碰撞反弹与光圈吸附 | `Core`、`TuanziVisual` | ✅ 已过审（S2） |
| `M4_GridBuilding` | `TuanTuanTown.GridBuilding` | `2m/1m` 网格数据、建造预览/旋转/升级/搬迁/拆除、10 式铺路、12 地面刷涂、增量 NavMesh | `Core`、`Unity.AI.Navigation` | ✅ 已过审（S4，S6 接入可选扣费钩子） |
| `M5_TuanziAI` | `TuanTuanTown.TuanziAI` | 9 态自主 AI、三围阈值与倍率、10 职业/23 配饰衣柜、3D 气泡、双轨劳动力协调器 | `Core`、`TuanziVisual` | ✅ 已过审（S5，S6 接入真面包消耗） |
| `M6_EconomyProd` | `TuanTuanTown.EconomyProd` | 数据驱动配置、仓库上限、产销周期、建造成本与 50% 返还、招募与 1★ 目标、`ISaveable` | `Core` | ✅ 已过审（S6） |
| `M7_WorldLoop` | `TuanTuanTown.WorldLoop` | 轻昼夜光照/路灯、晴/小雨/大风/飘雪 4 种天气、25 种随机事件、20 项科研、四星奇观独立建造与全镇烟花庆典、`ISaveable` | `Core`、`TuanziVisual`、`TuanziAI`、`EconomyProd` | ✅ 已过审（S8~S9） |
| `M8_UI_Audio_Polish` | `TuanTuanTown.UIAudioPolish` | 糖果风全套 UI 皮肤、AudioMixer 5 分组音频系统、6 类图鉴 + 12 成就、5 步新手引导、纯净拍照模式与暂停设置面板 | `Core`、`WorldLoop`、`UnityEngine.UI`、`Unity.TextMeshPro` | ✅ 已过审（S10 正式发售） |

### 自定义 URP Shaders（`Assets/_Project/Art/Shaders/`）

共包含 **10 个** 针对 URP 14.1.0 编写的着色器（均已通过 0 Error 编译验证）：

- **角色与建筑光照**：`TuanTuanTown/SoftToonLit`、`TuanTuanTown/SoftToonGlow`、`TuanTuanTown/FaceDecal`
- **地表与建造交互**：`TuanTuanTown/StylizedGround`、`TuanTuanTown/MeadowGridS4`、`TuanTuanTown/GridPreviewOverlay`、`TuanTuanTown/DropRing`
- **3D 世界空间气泡**：`TuanTuanTown/SpeechBubble`、`TuanTuanTown/MoodIcon`、`TuanTuanTown/DynamicText`

---

## 六、快速开始与场景清单

### 直接试玩 Windows 64 位独立成品（推荐）

无需安装或启动编辑器，直接双击仓库根目录下已打包并通过实机冒烟的独立可执行文件即可开玩：

- **成品路径**：`Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe`（默认窗口 `1280×720` 启动，直入实时 3D 微缩主菜单，支持在设置内切换全屏/分辨率与 5 通道音量）
- *(注：`Builds/` 已加入 `.gitignore` 不提交入 Git 仓库，保留于本地磁盘供直接运行；如需重打，可在 Unity 内执行菜单 `TuanTuanTown/S10/5. Build Windows 64-bit Release (.exe)`。)*

### 在 Unity 编辑器中打开

1. 使用 **Unity `2022.3.62f3`（`96770f904ca7`）** 打开工程目录 [`TuanTuanTown/`](TuanTuanTown/)。
2. 在 Project 窗口打开 [`TuanTuanTown/Assets/_Project/Scenes/MainMenu.unity`](TuanTuanTown/Assets/_Project/Scenes/MainMenu.unity)（或直接打开 [`Town_Release.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_Release.unity) / 任意阶段沙盒 `Scenes/Tests/Test_S*.unity`）。
3. 点击顶部 **Play** 按钮即可立即试玩 1★→5★ 完整正式版。

### 已注册场景清单（`EditorBuildSettings` 共 14 个）

| 场景路径 | 用途 | 对应阶段 |
| --- | --- | --- |
| `Assets/_Project/Scenes/Tests/Test_S1_VisualAndCamera.unity` | 5 只不同表情/染色团子与斜 45°/35° 镜头独立验证 | S1 |
| `Assets/_Project/Scenes/Tests/Test_S2_GrabPhysics.unity` | 弹簧拎起、抛飞弹跳、晕眩起身与落点光圈吸附测试 | S2 |
| `Assets/_Project/Scenes/Tests/Test_S4_GridBuilding.unity` | `2m/1m` 自由建造、4 级升级、10 种铺路、12 种地面涂抹与 20 种动物生态测试 | S4 |
| `Assets/_Project/Scenes/Tests/Test_S5_TuanziAI.unity` | 9 态自主 AI、三围摸鱼罢工、10 职业换装与 3D 中文气泡测试 | S5 |
| `Assets/_Project/Scenes/Tests/Test_S6_EconomyProd.unity` | 不依赖 M4/M5 的 `M6_EconomyProd` 隔离数值、倍率、成本与 `ISaveable` 沙盒 | S6 |
| `Assets/_Project/Scenes/Town_MVP.unity` | 串联 M1~M6 的首个 1★ 最小可玩小镇 MVP 场景（含顶栏/底栏/排班/招募 HUD） | S6 |
| `Assets/_Project/Scenes/Tests/Test_S7_Pack2EconomySave.unity` | S7 经济/片区/4 槽原子 JSON 存档隔离沙盒 | S7 |
| `Assets/_Project/Scenes/Town_S7.unity` | 1★→3★ 完整经营、Pack2 资产与商队订单小镇 | S7 |
| `Assets/_Project/Scenes/Tests/Test_S8_WorldLoop.unity` | S8 轻昼夜/3 天气/5 随机事件/4 科技树交互测试台与探针沙盒 | S8 |
| `Assets/_Project/Scenes/Town_S8.unity` | 整合 S7 经营 + S8 世界循环的正式可玩小镇（清爽玩家 HUD + 默认隐藏调试层） | S8 |
| `Assets/_Project/Scenes/Tests/Test_S9_WonderAndPack3.unity` | S9 Pack3 / 露天温泉 / 3 阶段摩天轮奇观 / 烟花庆典与无尽沙盒测试台 | S9 |
| `Assets/_Project/Scenes/Town_S9.unity` | 1★→5★ 完整经营 + 温泉 + 梦想摩天轮奇观与烟花庆典小镇 | S9 |
| `Assets/_Project/Scenes/MainMenu.unity` | 正式发售版主菜单（实时 3D 旋转摩天轮微缩舞台、继续/新局/4 槽读档与备份恢复、设置） | S10 |
| `Assets/_Project/Scenes/Town_Release.unity` | **正式发售版主小镇**（全量 1★→5★ 玩法 + AudioMixer + 换装起名 + 图鉴成就 + 拍照模式 + 5 步新手引导） | S10 |

### 实机操作键位表（`Town_Release` 正式发售版）

| 按键 / 鼠标 | 功能 | 说明 |
| --- | --- | --- |
| `W / A / S / D` 或方向键 / 鼠标右键拖拽 | 镜头平移 | 受地图边界平滑限制（输入团子名字或暂停时自动锁定） |
| 鼠标滚轮 | 镜头缩放 | 俯角随缩放平滑变化（悬停滚动面板时自动拦截防误缩） |
| `Q` / `E` 或鼠标中键拖拽 | 镜头旋转与俯仰调整 | 默认约 `35°` 俯角，俯仰限制 `18° ~ 65°` |
| 鼠标左键（点击/拖拽团子） | 拎起与甩飞团子 | 拖至建筑光圈松手自动上岗；双击团子进入近景跟拍并自动打开换装起名面板 |
| 鼠标左键（点击建筑） | 选中建筑 | 打开建筑面板，支持一键 `+`/`-` 调岗、升级、换款、搬迁与拆除 |
| `R` | 旋转建造预览 | 建造/搬迁模式下按 90° 顺时针旋转 |
| `H` | 纯净拍照模式 | 一键隐藏全部 HUD 进入纯净拍照模式，支持导出 1280×720 洁净 PNG 至 `Screenshots/`，再按 `H`/`Esc` 恢复 |
| `Home` | 镜头复位 | 快速回到小镇默认最佳微缩俯瞰视角 |
| `Esc` | 优先级取消 / 暂停设置 | 依次退出拍照 → 关闭弹窗/面板 → 取消建造/选中/跟拍 → 打开暂停与设置面板（含 5 通道混音器、分辨率/全屏、4 槽存档、返回主菜单） |
| `F1` / `` ` `` | 调试浮层（仅编辑器/开发版） | 正式 Release 打包中自动隐藏禁用，保持纯净画面 |

---

## 七、自动化验收与编辑器菜单

工程内为每个阶段配备了独立的编辑器构建与自动化实机渲染验收工具（位于 Unity 顶部菜单 `TuanTuanTown/`）：

| 阶段 | 编辑器菜单入口 | 各阶段验收结果 | 100 团子 URP 实机性能 | 报告文件 |
| --- | --- | --- | --- | --- |
| **S1** | `TuanTuanTown/S1/1~2` | **17/17 PASS**（S6 回归只读复测通过） | `696.3 FPS`（S1 原测）/ `511.4 FPS`（S6 复测） | [`S1_Verification_Report.md`](ReviewCaptures/S1/S1_Verification_Report.md) |
| **S2** | `TuanTuanTown/S2/1~2` | **7/7 PASS**（S6 回归只读复测通过） | — | [`S2_Verification_Report.md`](ReviewCaptures/S2/S2_Verification_Report.md) |
| **S4** | `TuanTuanTown/S4/1~3` | **12/12 PASS**（S6 回归只读复测通过） | — | [`S4_Verification_Report.md`](ReviewCaptures/S4/S4_Verification_Report.md) |
| **S5** | `TuanTuanTown/S5/1~2` | **12/12 PASS**（S6 回归只读复测通过） | `440.9 FPS`（S5 原测）/ `520.5 FPS`（S6 复测） | [`S5_Verification_Report.md`](ReviewCaptures/S5/S5_Verification_Report.md) |
| **S6** | `TuanTuanTown/S6/1~2` | **12/12 PASS**（S8 回归只读复测通过） | `273.8 FPS`（S8 复测） | [`S6_Verification_Report.md`](ReviewCaptures/S6/S6_Verification_Report.md) |
| **S7** | `TuanTuanTown/S7/1~2` | **14/14 PASS**（S8 回归只读复测通过） | `362.4 FPS`（S8 复测） | [`S7_Verification_Report.md`](ReviewCaptures/S7/S7_Verification_Report.md) |
| **S8** | `TuanTuanTown/S8/1~2` | **12/12 PASS**（S10 回归只读复测通过） | `232.6 FPS` | [`S8_Verification_Report.md`](ReviewCaptures/S8/S8_Verification_Report.md) |
| **S9** | `TuanTuanTown/S9/1~2` | **12/12 PASS**（S10 回归只读复测通过） | `298.8 FPS` | [`S9_Verification_Report.md`](ReviewCaptures/S9/S9_Verification_Report.md) |
| **S10** | `TuanTuanTown/S10/1~5` | **12/12 PASS**（S1~S10 全量 **110/110 PASS**, 0 Error） | **`357.7 FPS`**（100 团子 + 全套 AudioMixer + 完整 Release UI） | [`S10_Verification_Report.md`](ReviewCaptures/S10/S10_Verification_Report.md) |

> **⚠️ 重要提示**：做回归验证时请勿运行 `TuanTuanTown/S1/1. Build All S1 Assets & Sandbox Scene`（`S1SandboxSetup.BuildAll` 会覆盖 `EditorBuildSettings.scenes`）；请使用只读验证入口（详情见 [`HANDOFF.md`](HANDOFF.md#四自动化验证手册与已知避坑清单)）。

---

## 八、项目文档索引

- 策划总案：[`Docs/GDD_TuanTuanTown.md`](Docs/GDD_TuanTuanTown.md)
- 全周期模块化路线图：[`Docs/Development_Roadmap_And_Review_Plan.md`](Docs/Development_Roadmap_And_Review_Plan.md)
- 跨会话工程交接手册（含全量 Session 索引与架构红线）：[`HANDOFF.md`](HANDOFF.md)
- v1.2.0 完整版本说明（含 SemVer 规范与四处版本号同步清单）：[`Docs/Update_2026-12-22_v1.2.0.md`](Docs/Update_2026-12-22_v1.2.0.md)
- 新区规划与 20 项团子研究院科技树：[`Docs/TownPlanning_2026-12-21.md`](Docs/TownPlanning_2026-12-21.md)
- v1.2.0 玩法纵深验收报告：[`ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md`](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md)
- v1.2.0 商业化精修验收报告：[`ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md`](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md)
- 代码审阅与排障修复辅助指南（含热区地图、P0~P2 隐患清单与 QA 剧本）：[`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md)
- 版本与里程碑变更日志：[`CHANGELOG.md`](CHANGELOG.md)

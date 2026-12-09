# 《唐唐笨笨团团镇》（TuanTuanTown）

> **融合「物理抓扔解压互动」与「温馨吃喝住玩小镇经营」的 3D 休闲模拟经营游戏**  
> 主角为 **长草颜团子**，PC（Windows）平台，基于 **团结引擎（Tuanjie / Unity URP）** 与 **Blender 5.3** 构建。

![Town_MVP 实机总览](ReviewCaptures/S6/Review_S6_01_TownMVPOverview.png)

---

## 一、项目简介与核心特色

在《唐唐笨笨团团镇》中，玩家扮演小镇镇长兼一双随时可以伸手抓人的“无情大手”，带领一群圆滚滚、头顶长草、呆萌可爱的「长草颜团子」，将荒草地逐步建设为五星梦想小镇：

- **“无情大手”Q 弹物理抓扔（`M3_GrabPhysics`）**：左键拎起团子触发 `(⊙口⊙)` 惊恐表情、`Grabbed_Struggle` 蹬腿与 `Stretch` 拉伸；快速甩手抛飞落地触发 `Squash` 弹跳、`(@_@)` 晕眩 1.5 秒与 `GetUp` 起身，落入建筑光圈自动吸附上岗。
- **高密度自由建造与造景（`M4_GridBuilding` + `Art_Pack1`）**：`2.0m` 主网格 / `1.0m` 子格微调，支持 4 级原地升级（`Lv1 → Lv4`）与 4 种外观变体（`A/B/C/D`）切换、10 种风格道路 16 掩码自动拼接、12 种非道路地面材质多笔刷涂抹、增量 NavMesh 更新与 228 个 Pack1 预制体（含 20 种城镇动物与 4 款栖息小品）。
- **自主三围 AI、动态衣柜与喜剧吐槽（`M5_TuanziAI`）**：9 态自主状态机管理饱食、体力与心情三围（元气 `1.2×` 提速、饥饿 `0.5×` 含泪哭泣、困倦原地 `Slack_Sleep` 流口水打盹、心情差 `15s` 鼓腮小罢工）；支持 10 大职业与 23 款挂点配饰动态换装，以及不遮挡帽子的 3D 中文情绪/吐槽气泡。
- **双轨排班与 1★ 经济生产闭环（`M6_EconomyProd` + `Town_MVP`）**：支持「手抓扔进光圈」与「建筑面板一键 `+` / `-`」双轨排班无缝同步；已跑通 1★ 资源产销（原木、小麦、软绵面包、金币）、建造/升级资源拦截、拆除 50% 返还与 1★ 阶段目标。

| 228 Pack1 资产与多地貌小镇 | 10 大职业与 23 款动态换装 |
| :---: | :---: |
| ![228 Pack1 资产与多地貌小镇](ReviewCaptures/S4/Review_S4_01_StarterTownOverview.png) | ![10 大职业与 23 款动态换装](ReviewCaptures/S5/Review_S5_02_All10ProfessionsLineup.png) |

---

## 二、技术栈与环境要求

| 组件 | 版本 / 规格 | 说明 |
| --- | --- | --- |
| **游戏引擎** | 团结引擎 `1.6.14`（Unity `2022.3.61t15`） | 工程目录位于 [`TuanTuanTown/`](TuanTuanTown/) |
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
| **S10** | 🚧 推进中 | `M8_UI_Audio_Polish` 糖果风全套 UI 美化、AudioMixer 音效与昼夜 BGM、新手引导、图鉴/成就/换装起名/拍照模式、PC `.exe` 独立打包 | 独立会话推进中 |

---

## 四、仓库目录结构

```text
唐唐笨笨团团镇/
├── ArtSource/                  # Blender 源工程、Python 建模/贴图脚本、Versions/v1.x~v2.x 与四视图预览
│   ├── Characters/Tuanzi/      # 主角长草颜团子（v1.0 ~ v1.3 历史版本与预览）
│   ├── Pack1/                  # 核心小镇资产包（v1.0 ~ v2.1 脚本、28 张预览图与色板）
│   └── Pack2/                  # 2★~3★ 中级资产包（12 建筑/配饰/小品脚本、昼夜全景预览与 217-FBX 审计报告）
├── UnityExport/                # 从 Blender 导出的 FBX、贴图与脚本中转目录
│   ├── Characters/Tuanzi/      # Tuanzi_Base.fbx、FaceAtlas/Body/Sprout 贴图
│   ├── Pack1/                  # 228 个 Pack1 FBX（Buildings/80, Roads/51, Animals/20, Accessories/23 等）
│   └── Pack2/                  # 217 个 Pack2 FBX（Buildings/192, Accessories/12, StreetProps/10, Lamps/3）
├── TuanTuanTown/               # 团结引擎（Unity URP）主工程
│   ├── Assets/_Project/
│   │   ├── Art/                # 导入材质、贴图、模型与 10 个 TuanTuanTown/* URP Shader
│   │   ├── Prefabs/            # Tuanzi Prefab 变体与 228 个 Pack1 Prefab
│   │   ├── Scenes/             # Town_MVP.unity 与 Tests/Test_S1~S6_*.unity 沙盒
│   │   ├── ScriptableObjects/  # EconomyConfig_S6.asset、目录与配置资产
│   │   └── Scripts/            # M0~M8 模块代码、Sandboxes/S1~S6 与 Editor 自动化验收脚本
│   ├── Packages/               # Unity/Tuanjie 包清单（URP 14.1.0, AI Navigation 1.1.5 等）
│   └── ProjectSettings/        # EditorBuildSettings（已注册 6 个场景）与工程配置
├── Docs/                       # 游戏策划文档（GDD）与模块化开发进度规划
├── ReviewCaptures/             # S1/S2/S4/S5/S6 自动化验收报告（.md）与 1280x720 实机 URP 截图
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
| `M7_WorldLoop` | `TuanTuanTown.WorldLoop` | 轻昼夜光照/路灯、晴/小雨/大风 3 天气、5 随机事件、研究院 4 项科技树、`ISaveable`（5★ 奇观归 S9） | `Core`、`TuanziVisual`、`TuanziAI`、`EconomyProd` | ✅ S8 已过审（S9 待扩展奇观） |
| `M8_UI_Audio_Polish` | `TuanTuanTown.UIAudioPolish` | 糖果风全套 UI 皮肤、音效/BGM、新手引导与发布优化 | 骨架占位 | 🚧 规划中（S10） |

### 自定义 URP Shaders（`Assets/_Project/Art/Shaders/`）

共包含 **10 个** 针对 URP 14.1.0 编写的着色器（均已通过 0 Error 编译验证）：

- **角色与建筑光照**：`TuanTuanTown/SoftToonLit`、`TuanTuanTown/SoftToonGlow`、`TuanTuanTown/FaceDecal`
- **地表与建造交互**：`TuanTuanTown/StylizedGround`、`TuanTuanTown/MeadowGridS4`、`TuanTuanTown/GridPreviewOverlay`、`TuanTuanTown/DropRing`
- **3D 世界空间气泡**：`TuanTuanTown/SpeechBubble`、`TuanTuanTown/MoodIcon`、`TuanTuanTown/DynamicText`

---

## 六、快速开始与场景清单

### 运行环境与试玩步骤

1. 使用 **团结引擎 `1.6.14`（Unity `2022.3.61t15`）** 打开工程目录 [`TuanTuanTown/`](TuanTuanTown/)。
2. 在 Project 窗口打开 [`TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity)（或任意模块沙盒 `Scenes/Tests/Test_S*.unity`）。
3. 点击顶部 **Play** 按钮即可立即试玩 1★ 小镇完整闭环。

### 已注册场景清单（`EditorBuildSettings` 共 10 个）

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

### 实机操作键位表

| 按键 / 鼠标 | 功能 | 说明 |
| --- | --- | --- |
| `W / A / S / D` 或方向键 / 鼠标右键拖拽 | 镜头平移 | 受地图边界平滑限制 |
| 鼠标滚轮 | 镜头缩放 | 俯角随缩放平滑变化 |
| `Q` / `E` 或鼠标中键拖拽 | 镜头旋转与俯仰调整 | 默认约 `35°` 俯角，俯仰限制 `18° ~ 65°` |
| 鼠标左键（点击/拖拽团子） | 拎起与甩飞团子 | 拖至建筑光圈松手自动上岗；双击团子进入跟拍模式 |
| 鼠标左键（点击建筑） | 选中建筑 | 打开建筑面板，支持一键 `+`/`-` 调岗、升级与拆除 |
| `R` | 旋转建造预览 | 建造/搬迁模式下按 90° 顺时针旋转 |
| `Esc` | 取消当前操作 | 取消建造/搬迁预览，或退出团子跟拍模式 |
| `H` | 镜头复位 | 在 `Town_MVP` 中快速回到小镇初始视角 |
| `F1` | 显隐 HUD | 切换隐藏/显示 `Town_MVP` 界面便于拍照赏景 |

---

## 七、自动化验收与编辑器菜单

工程内为每个阶段配备了独立的编辑器构建与自动化实机渲染验收工具（位于团结引擎顶部菜单 `TuanTuanTown/`）：

| 阶段 | 编辑器菜单入口 | 最新验收结果 | 100 团子 URP 实机性能 | 报告文件 |
| --- | --- | --- | --- | --- |
| **S1** | `TuanTuanTown/S1/1~2` | **17/17 PASS**（S6 回归只读复测通过） | `696.3 FPS`（S1 原测）/ `511.4 FPS`（S6 复测） | [`S1_Verification_Report.md`](ReviewCaptures/S1/S1_Verification_Report.md) |
| **S2** | `TuanTuanTown/S2/1~2` | **7/7 PASS**（S6 回归只读复测通过） | — | [`S2_Verification_Report.md`](ReviewCaptures/S2/S2_Verification_Report.md) |
| **S4** | `TuanTuanTown/S4/1~3` | **12/12 PASS**（S6 回归只读复测通过） | — | [`S4_Verification_Report.md`](ReviewCaptures/S4/S4_Verification_Report.md) |
| **S5** | `TuanTuanTown/S5/1~2` | **12/12 PASS**（S6 回归只读复测通过） | `440.9 FPS`（S5 原测）/ `520.5 FPS`（S6 复测） | [`S5_Verification_Report.md`](ReviewCaptures/S5/S5_Verification_Report.md) |
| **S6** | `TuanTuanTown/S6/1~2` | **12/12 PASS**（S8 回归只读复测通过） | `273.8 FPS`（S8 复测） | [`S6_Verification_Report.md`](ReviewCaptures/S6/S6_Verification_Report.md) |
| **S7** | `TuanTuanTown/S7/1~2` | **14/14 PASS**（S8 回归只读复测通过） | `362.4 FPS`（S8 复测） | [`S7_Verification_Report.md`](ReviewCaptures/S7/S7_Verification_Report.md) |
| **S8** | `TuanTuanTown/S8/1~2` | **12/12 PASS**（含 `Test_S8_WorldLoop` + `Town_S8` + 6 截图） | `232.6 FPS`（100 团子 + 荷叶伞 + 黄昏路灯 + 世界循环） | [`S8_Verification_Report.md`](ReviewCaptures/S8/S8_Verification_Report.md) |

> **⚠️ 重要提示**：做回归验证时请勿运行 `TuanTuanTown/S1/1. Build All S1 Assets & Sandbox Scene`（`S1SandboxSetup.BuildAll` 会覆盖 `EditorBuildSettings.scenes`）；请使用只读验证入口（详情见 [`HANDOFF.md`](HANDOFF.md#四自动化验证手册与已知避坑清单)）。

---

## 八、项目文档索引

- 策划总案：[`Docs/GDD_TuanTuanTown.md`](Docs/GDD_TuanTuanTown.md)
- 全周期模块化路线图：[`Docs/Development_Roadmap_And_Review_Plan.md`](Docs/Development_Roadmap_And_Review_Plan.md)
- 跨会话工程交接手册（含全量 Session 索引与架构红线）：[`HANDOFF.md`](HANDOFF.md)
- 代码审阅与排障修复辅助指南（含热区地图、P0~P2 隐患清单与 QA 剧本）：[`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md)
- 版本与里程碑变更日志：[`CHANGELOG.md`](CHANGELOG.md)

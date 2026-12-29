# 《呆呆萌萌团团镇》跨会话工程交接手册（HANDOFF）

> **交接基准时间**　2026-12-29（**v1.8.0 星愿建筑与自由镇民**）
> **适用对象**：后续接手开发的新会话 AI 代理、美术/程序协作者  
> **核心原则**：严守 `.asmdef` 模块隔离边界与已过审回归基线，避免任何破坏性跨层引用或覆盖工程设置。  
> **相关文档**：项目总览见 [`README.md`](README.md)，变更历史见 [`CHANGELOG.md`](CHANGELOG.md)，v1.2.0 版本说明见 [`Docs/Update_2026-12-22_v1.2.0.md`](Docs/Update_2026-12-22_v1.2.0.md)，代码审阅与缺陷排查指南见 [`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md)。

---

## 一、仓库与 Git 状态快照

### v1.8.0 发布与复测

[发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.8.0) · [发布源码 e0452bc](https://github.com/Asuka-WILLE/Gift_for_Bei/commit/e0452bce1859effecb2c30e7dfe261d21b839156) · [奖池及迁移表](Docs/Market.md)

- Windows 包为 `DaidaimengmengTuanTuanTown-v1.8.0-Win64.zip`，大小 146169514 字节。SHA-256 为 `de1e13a82a1f5ae3482024d6808f3ecd234c5535fbf50620f47cb2b9217c500a`。
- **版本差异**　GitHub 标签和压缩包为 v1.8.0，发布提交中的 `ReleaseVersion` 与 `bundleVersion` 仍为 1.7.0。核对下载包时以校验值为准。下次构建前按第 4.1 节同步版本。
- 设置 `TT_RESERVE_BUILD=1`，执行 `TuanTuanTown.Editor.S10BuildPipeline.BuildWindowsRelease`，输出到 `Builds/Blueprint_Win64/`。打包时保留 `Daidaimengmeng_Win64/` 根目录。
- `MarketCatalog.Migrate` 将旧服装 ID 转为图纸 ID。`TownEconomyManager.Market` 恢复收藏与保底进度。保留旧 ID 映射，无需恢复团子身上的 `outfitId`。普通建造、收藏入口和模板放置均需检查图纸。
- `TownEconomyManager` 用 `customReserve` 和 `reservedResidents` 区分默认比例与固定人数，旧档采用 20%。固定 0 人是有效设置。自动补位不撤岗，只有玩家主动点「调至目标」才会为预留人数撤岗。
- 复测入口均位于 `TuanTuanTown.Editor`。将 `TT_LEGACY_SLOT_1` 指向旧版存档副本，运行 `MarketAudit.VerifyBlueprints` 验证模型、抽卡、旧衣转换、重复奇观和旧档往返。运行 `LeisureAudit.Run` 与 `RosterAudit.Run` 检查乘坐、进食、睡眠、岗位恢复与排班界面。修改建筑模型后可运行 `FestivalAudit.BakeBlueprintIcons` 重生成 11 张图纸缩略图。
- 已知问题为近距离观看摩天轮时，部分角度会被支架遮挡。

### v1.7.0 历史版本

[发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.7.0) · [当时的奖池与配方](https://github.com/Asuka-WILLE/Gift_for_Bei/blob/v1.7.0/Docs/Market.md)。该版使用服装收藏和独立产线，复测旧行为请检出对应标签。

### v1.6.0 发布与复测

[发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.6.0) · [模板指南](Docs/BuildingTemplates.md)

- 构建时设置 `TT_TEMPLATE_BUILD=1`，将 `Builds/Templates_Win64/` 的内容打包到 ZIP 内的 `Daidaimengmeng_Win64/`。
- 复测入口为 `TemplateAudit.Run`、`RosterAudit.Run` 和 `FestivalAudit.ReleaseCheck`。旧档回归使用 `TT_LEGACY_SLOT_1` 指向旧版存档副本，再运行 `TemplateAudit.CheckLegacySave`。
- 模板独立存放于 `Release/Templates/`。奇观按建筑等级恢复，升星取全镇最高阶段。旧客户端会拒绝含多座奇观的存档。

### v1.5.0 发布与复测

[发布页](https://github.com/Asuka-WILLE/Gift_for_Bei/releases/tag/v1.5.0) · [发布提交 9d6a80f](https://github.com/Asuka-WILLE/Gift_for_Bei/commit/9d6a80f) · [建筑清单及配方](Docs/Festival.md)

- **建筑与经济**　`M0_Core/FestivalCatalog.cs` 定义 12 款建筑的 ID、用途、解锁星级、容量和成本。`GridBuildingController.EnsureFestivalCatalog` 在运行时扩展目录，`TownEconomyManager` 按原型复制经济规则。保留已发布 ID，避免旧档丢失建筑。
- **模型与缩略图**　`M4_GridBuilding/FestivalModels.cs` 按需生成并缓存模型，`FestivalRide.cs` 驱动过山车和木马。修改模型后运行 `TuanTuanTown.Editor.FestivalAudit.BakeIcons`，检查并提交 `Assets/_Project/Resources/Festival/` 下的图标及元数据。
- **奇观与事件**　奇观可重复建造，进度以每个建筑的等级为准。升星取最高阶段，毕业记录由全镇共享。修改奇观需同时检查放置、退款、读档和毕业庆典。新增事件沿用枚举值 19–24，维护 `WorldEventCatalogExtensions`、`RandomEventController` 和图鉴的 `AllEventCatalog`。双人互动由 `TuanziSocialController` 管理。
- **回归测试**　运行 `TuanTuanTown.Editor.FestivalAudit.ReleaseCheck`，使用临时存档。发布前已检查 180 个新模型组合、12 个原建筑升级组合、四种奇观放置与读档，以及正式场景中的新增互动、事件加成和旋转木马竣工。测试绕过了建造费用，实际资源扣除仍需单独复测。尚未在 Intel 358H 上实测 80 只团子的帧率。
- **发布包**　构建进程设置 `TT_FESTIVAL_BUILD=1` 时输出至 `Builds/Festival_Win64/`。压缩包内根目录为 `Daidaimengmeng_Win64/`。已从解压目录启动至主菜单，GitHub 附件与本地 ZIP 的 SHA-256 一致。


2026 年 12 月 13 日的菜单、声音、地表和存档路径调整见[本次更新说明](Docs/Update_2026-12-13.md)；2026 年 12 月 22 日的 v1.2.0 版本（奶油手帐焕新、20 项科研与新区自动规划、8 项商业化精修、四大玩法纵深）见[v1.2.0 完整版本说明](Docs/Update_2026-12-22_v1.2.0.md)。以下表格记录 v1.2.0 发布时的状态（历史 S0~S10 Session 表格保持不动）。

### 1.1 历史里程碑快照（v1.2.0）

| 项 | 当时值 | 状态说明 |
| --- | --- | --- |
| **本地 `main` 分支** | **S10 最终发售版 `v1.0` 合入后最新稳定主干** | 已合入 S0 ~ S10 全量交付；Pack1(228) + Pack2(217) + Pack3(87) = **532 Prefab** 严格共享 3 材质（`UnsharedMatCount = 0`）；`M8_UI_Audio_Polish`（16 音频 WAV + `AudioMixer` 5 分组路由 + 实时 3D `MainMenu.unity` + 正式版 `Town_Release.unity` + 团子换装起名 + 6 类图鉴/12 成就 + 纯净拍照 + 5 步新手引导 + v4 兼容 JSON 存档）全部通过 `pi-agent` 审计修复，S1~S10 全量只读回归 **110/110 PASS**（0 Error），Windows 64 位独立成品 `Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe`（224 MB）实机启动冒烟 0 报错通过（未推送远端） |

### 1.2 全量分支与里程碑 Tag 一览

| 分支 / Tag | 指向提交 / 说明 | 状态 |
| --- | --- | --- |
| `main` | **S10 最终发售版 `v1.0` 稳定主干** | S0 ~ S10 全量里程碑已合入（本地主干，未推送远端） |
| `feat/s10-ui-audio-polish-release` | S10 最终发售开发与审计修复分支 | 已合入本地 `main`（`M8_UI_Audio_Polish` + `MainMenu.unity` + `Town_Release.unity` + `TuanTuanTown.exe`） |
| `feat/s1-core-camera-visual` | `2d9c978` | S1 开发分支（已合入 `832582f`，Tag `v0.1-s1-camera-visual`） |
| `feat/s2-grab-physics` | `b4ff273` | S2 开发分支（已合入 `bde53e2`，Tag `v0.2-s2-grab-physics`） |
| `art/s3-pack1-core-assets` | `cd08779` | S3 美术分支（已合入 `99ccdc5`，Tag `v0.3-s3-pack1-v2`） |
| `feat/m4-grid-building` | `b74e737` | S4 开发分支（已合入 `ac374e4`，Tag `v0.4-s4-grid-building`） |
| `feat/m5-tuanzi-ai` | `c9237b5` | S5 开发分支（已合入 `139ba10`，Tag `v0.5-s5-tuanzi-ai`） |
| `feat/m6-economy-mvp` | `462c836` + 文档提交 `613ca6e` | S6 开发分支（已通过 Review Gate 合入 `main`，Tag `v0.6-s6-economy-mvp`） |
| `fix/s6-review-p0-p1` | 审阅 3 P0 + 3 P1 修复提交 | 审阅修复分支（已合入 `main`，Tag `v0.6.1-review-fixes`） |
| `art/s6-pack2-midtier-assets` | `24157df` | S6 美术分支 `Art_Pack2`（217 FBX，全量去同质化重构，已合入 `main`，Tag `v0.6.2-art-pack2`） |

---

## 二、本项目全量 Session 索引（共 7 个 Antigravity 会话）

全部 7 个会话已统一采用 `S阶段 中文职责 (模块代号)` 命名规范并完成标签整理：

| 阶段 | 会话标题（可点击跳转） | Conversation ID | 标签（Tags） | 活跃时间（UTC） | 核心交付与仓库落点 |
| --- | --- | --- | --- | --- | --- |
| **S0** | [S0 项目立项·团子素体v1.3与总策划 (Docs / Art_Protagonist)](conversation://fa91f750-7c71-4ff0-8f4a-0497670ea899) | `fa91f750-7c71-4ff0-8f4a-0497670ea899` | `S0`, `Docs`, `Art_Protagonist` | `2026-12-06 04:08` ~ `2026-12-07 12:42` | 团子素体 `v1.0 → v1.3`（`ArtSource/Characters/Tuanzi/`）、[`Docs/GDD_TuanTuanTown.md`](Docs/GDD_TuanTuanTown.md)、[`Docs/Development_Roadmap_And_Review_Plan.md`](Docs/Development_Roadmap_And_Review_Plan.md)、Git 建库（`682042c`、`f8f5d7d`） |
| **S1-S2** | [S1-S2 工程骨架·镜头·物理抓扔与S3初版 (M0-M3)](conversation://cb095982-cb26-458b-b3cf-b32d06628473) | `cb095982-cb26-458b-b3cf-b32d06628473` | `S1`, `S2`, `M0_Core`, `M1_Camera`, `M2_TuanziVisual`, `M3_GrabPhysics` | `2026-12-06 17:08` ~ `2026-12-07 06:46` | 团结引擎 URP 工程、9 `.asmdef`、M0/M1/M2（`v0.1-s1-camera-visual`）、M3 抓扔 + 团子 `v1.4`（`v0.2-s2-grab-physics`）、S3 `Art_Pack1 v1.1` 初版（`1f718cc`） |
| **S3** | [S3 核心3D美术资产包v2.0重构 (Art_Pack1)](conversation://a403c046-3299-4ea0-8e9f-bd377f8f484d) | `a403c046-3299-4ea0-8e9f-bd377f8f484d` | `S3`, `Art_Pack1` | `2026-12-07 07:52` ~ `2026-12-07 12:15` | `Art_Pack1 v2.0` 缩放 4× 重构与扩量：204 个 FBX（`UnityExport/Pack1/`）、64 色糖果色板、28 张预览图与 GDD v2.0 尺度规范（`v0.3-s3-pack1-v2`） |
| **S4** | [S4 网格自由建造系统 (M4_GridBuilding)](conversation://cdaf2365-c0cc-41c7-92e4-a7af169836c6) | `cdaf2365-c0cc-41c7-92e4-a7af169836c6` | `S4`, `M4_GridBuilding` | `2026-12-07 12:13` ~ `2026-12-07 17:00` | `M4_GridBuilding`（`2m/1m` 网格、4 级/4 变体、10 式道路、12 地面刷涂、增量 NavMesh）、Pack1 v2.1 扩充至 228 Prefab（含 20 动物 + 4 栖息小品）、`Test_S4`（`v0.4-s4-grid-building`） |
| **S5** | [S5 团子自主AI·换装与摸鱼系统 (M5_TuanziAI)](conversation://2510570c-2f67-4b04-97c0-f22ce8766546) | `2510570c-2f67-4b04-97c0-f22ce8766546` | `S5`, `M5_TuanziAI` | `2026-12-07 16:58` ~ `2026-12-08 01:55` | `M5_TuanziAI`（9 态 FSM、三围阈值与倍率、10 职业/23 配饰衣柜、3D 中文气泡、M3/M4 解耦桥接）、`Test_S5`（`v0.5-s5-tuanzi-ai`） |
| **S6** | [S6 经济生产链·双轨排班与Town_MVP闭环 (M6_EconomyProd / Town_MVP)](conversation://577822fe-b396-409e-aab6-b34e83b46e42) | `577822fe-b396-409e-aab6-b34e83b46e42` | `S6`, `M6_EconomyProd`, `Town_MVP` | `2026-12-08 01:54` ~ `2026-12-08 04:16` | `M6_EconomyProd` 1★ 经济生产链、双轨排班、建造资源拦截与 50% 返还、`ISaveable`、`Test_S6` 与 `Town_MVP.unity`（`v0.6-s6-economy-mvp`） |
| **Docs** | [Docs 项目会话整理与文档编写 (README / HANDOFF / CHANGELOG)](conversation://d105b455-5eb2-4fcd-b38c-de31acf78dc7) | `d105b455-5eb2-4fcd-b38c-de31acf78dc7` | `Docs`, `Handoff`, `Changelog` | `2026-12-08 04:18` ~ `2026-12-08 13:20` | 规范项目会话标题与标签，编写 `README.md`、`HANDOFF.md`、`CHANGELOG.md`、`REVIEW_AND_AUDIT_GUIDE.md` 并完成 S6 Review Gate 合入推送 |
| **S6-Art** | [S6 中级3D美术资产包与去同质化重构 (Art_Pack2)](conversation://4ef13d56-75e9-4251-894a-1849891e6eac) | `4ef13d56-75e9-4251-894a-1849891e6eac` | `S6`, `Art_Pack2` | `2026-12-08 13:21` ~ `2026-12-09 00:05` | 完成 `Art_Pack2` 217 FBX（12 建筑×16 变体、12 职业配饰、13 街景小品与灯具，零未共享材质）及全量去同质化建筑重构（`v0.6.2-art-pack2`） |

> **说明**：各历史会话 Brain 目录（`C:\Users\hz_wu\.gemini\antigravity\brain\<conversation-id>\`）下的预览图与阶段性文档已归档保留；正式工程成果与验收报告均已落盘在仓库 `ArtSource/`、`UnityExport/`、`TuanTuanTown/`、`Docs/` 与 `ReviewCaptures/` 中。

---

## 三、架构红线与不可破坏约束（Hard Invariants）

### 3.1 `.asmdef` 严格零越界依赖矩阵

所有模块位于 `TuanTuanTown/Assets/_Project/Scripts/`，任何新增代码不得打破以下依赖边界：

| 程序集（`.asmdef`） | 允许引用的项目内程序集 | 禁止引用 |
| --- | --- | --- |
| `TuanTuanTown.Core` | 无（底层契约与事件总线） | 一切上层模块 `M1~M8`、`Sandbox.*`、`TMP` |
| `TuanTuanTown.Camera` | `TuanTuanTown.Core` | `M2~M8` |
| `TuanTuanTown.TuanziVisual` | `TuanTuanTown.Core` | `M1`、`M3~M8` |
| `TuanTuanTown.GrabPhysics` | `TuanTuanTown.Core`、`TuanTuanTown.TuanziVisual` | `M1`、`M4~M8` |
| `TuanTuanTown.GridBuilding` | `TuanTuanTown.Core`（外部仅 `Unity.AI.Navigation`） | `M1~M3`、`M5~M8` |
| `TuanTuanTown.TuanziAI` | `TuanTuanTown.Core`、`TuanTuanTown.TuanziVisual` | `M1`、`M3`、`M4`、`M6~M8`、`TMP` |
| `TuanTuanTown.EconomyProd` | `TuanTuanTown.Core` | `M1~M5`、`M7`、`M8`、`TMP` |
| `TuanTuanTown.WorldLoop` | `TuanTuanTown.Core`、`TuanTuanTown.TuanziVisual`、`TuanTuanTown.TuanziAI`、`TuanTuanTown.EconomyProd` | `M1`、`M3`、`M4`、`M8`、`Sandbox.*` |
| `TuanTuanTown.UIAudioPolish` | `TuanTuanTown.Core`、`TuanTuanTown.WorldLoop`（及 `Unity.UI` / `Unity.TextMeshPro` 按需） | `M1~M6`、`Sandbox.*` |
| `TuanTuanTown.Sandbox.S1~S10` | 仅对应阶段组装所需模块（`S10` 组装 `MainMenu` 与 `Town_Release`） | 严禁被 `M0~M8` 反向引用 |

### 3.2 `M0_Core` 跨模块契约与服务注册器

跨模块协作统一通过 `TuanTuanTown.Core` 中的接口、注册表与 `EventBus` 完成：

- **事件总线与核心事件**：[`EventBus.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs)、[`CoreEvents.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/CoreEvents.cs)、[`CoreEconomyEvents.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/CoreEconomyEvents.cs)
- **接口与服务定位器**：
  - [`ICameraFollowTarget.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ICameraFollowTarget.cs)（双击跟拍目标契约）
  - [`IGrabDropZone.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IGrabDropZone.cs) + [`GrabDropZoneRegistry.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/GrabDropZoneRegistry.cs)
  - [`ITownBuilding.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ITownBuilding.cs) + [`TownBuildingRegistry.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownBuildingRegistry.cs)
  - [`IEconomyService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IEconomyService.cs)（`TownEconomyServiceRegistry`）
  - [`IWorkforceService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IWorkforceService.cs)（`TownWorkforceServiceRegistry`、`ITownWorkerInfo`）
  - [`WorldLoopContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/WorldLoopContracts.cs)（`IWorldLoopModifiers`、`TownWorldLoopRegistry`、`WorldWeatherType`、`WorldEventType`、`TownTechId` 与 S8 生命周期事件）
  - [`PolishContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/PolishContracts.cs)（`TownSessionLaunchRequest`、自定义起名换装/拍照/成就/引导/UI 音效/烟花音效事件）
  - [`ISaveable.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ISaveable.cs) & [`SaveContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/SaveLoad/SaveContracts.cs)（统一持久化契约；`TownSaveStorage` 已升级至 `v4` 并含 `ISaveableValidator` + `ITownPopulationSaveValidator` 读档前全量预校验、SHA-256 防篡改、`.bak` 有效备份保护与 `v1/v2/v3` 全版本向后兼容）
  - [`TownResourceTypes.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownResourceTypes.cs)（`TownResourceType` 与 `ResourceAmount`）
  - [`GameplayDepthContracts.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/GameplayDepthContracts.cs)（v1.2.0 玩法纵深跨模块契约：12 组建筑邻接协同组合、18 种随机事件扩展、四季节庆与 32 项成就的数据契约）
  - [`TownResearch.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownResearch.cs)（v1.2.0 团子研究院契约：四大领域 20 项科技树、自动化管理三开关状态与进阶配方解锁的持久化定义）

### 3.3 美术、网格、寻路与交互红线

1. **Pack1 共享材质合批**：228 个 Pack1 Prefab 严格共享 3 个 GPU-Instanced 材质（`Palette`、`WindowGlow`、`FairyGlow`），`UnsharedMatCount` 必须保持为 `0`。
2. **统一尺度与网格规格**：长草颜团子高 `1.0m`（`v1.4` 干净腋下挂点，6 个挂点 `Socket_Head/Sprout/Grab/Back/Hand_L/Hand_R`，8 种 FaceAtlas 表情，3 个同步 BlendShape `Squash/Stretch/CheekPuff`，6 个动画剪辑）；主建造网格 `2.0m × 2.0m`，小物件子格 `1.0m × 1.0m`。
3. **NavMesh 道路偏好权重**：Area 0（Walkable）代价 `2.8`，Area 3（Road）代价 `1.0`，团子沿路自动享受移速加成，同时避免穿墙或被困屋顶（抛落屋顶需维持安全弹射逻辑）。
4. **S4/S5 零回归成本开关**：[`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) 的 `EnforceEconomyCosts` 字段**默认必须保持 `false`**，确保 `Test_S4`、`Test_S5` 免费沙盒行为不被破坏；仅在 `Town_MVP` 或正式经济模式中显式设为 `true`。
5. **UI 穿透屏蔽**：新增任何可交互 UI 面板/按钮时，务必保证鼠标悬停 UI 时由 `PointerOverUIChecker` 拦截，避免穿透触发 `GodHandGrabber` 抓人或 `GridBuildingController` 放置/选中。

---

## 四、自动化验证手册与已知避坑清单

### 4.1 全阶段只读回归入口（BatchMode / 菜单）

所有验收报告输出位于 [`ReviewCaptures/`](ReviewCaptures/)，支持通过团结引擎 `-executeMethod` 离线执行只读验证（不破坏现有场景与构建列表）：

| 阶段 | 只读验证方法全类名 | 测试项数 | 报告输出 |
| --- | --- | --- | --- |
| **S1** | `TuanTuanTown.Editor.S1AutomatedReview.RunFromBatchMode` | 17 项 | [`ReviewCaptures/S1/S1_Verification_Report.md`](ReviewCaptures/S1/S1_Verification_Report.md) |
| **S2** | `TuanTuanTown.Editor.S2AutomatedReview.VerifyOnlyFromBatchMode`（重建验证为 `BuildAndVerifyFromBatchMode`） | 7 项 | [`ReviewCaptures/S2/S2_Verification_Report.md`](ReviewCaptures/S2/S2_Verification_Report.md) |
| **S4** | `TuanTuanTown.Editor.S4AutomatedReview.VerifyOnlyFromBatchMode` | 12 项 | [`ReviewCaptures/S4/S4_Verification_Report.md`](ReviewCaptures/S4/S4_Verification_Report.md) |
| **S5** | `TuanTuanTown.Editor.S5AutomatedReview.VerifyOnlyFromBatchMode` | 12 项 | [`ReviewCaptures/S5/S5_Verification_Report.md`](ReviewCaptures/S5/S5_Verification_Report.md) |
| **S6** | `TuanTuanTown.Editor.S6AutomatedReview.VerifyOnlyFromBatchMode` | 12 项 | [`ReviewCaptures/S6/S6_Verification_Report.md`](ReviewCaptures/S6/S6_Verification_Report.md) |
| **S7** | `TuanTuanTown.Editor.S7AutomatedReview.VerifyOnlyFromBatchMode`（菜单 `TuanTuanTown/S7/2. Verify S7 & Capture URP Screenshots`） | 14 项 | [`ReviewCaptures/S7/S7_Verification_Report.md`](ReviewCaptures/S7/S7_Verification_Report.md) / [`S7_Closeout_Report.md`](ReviewCaptures/S7Closeout/S7_Closeout_Report.md) |
| **S8** | `TuanTuanTown.Editor.S8AutomatedReview.VerifyOnlyFromBatchMode`（菜单 `TuanTuanTown/S8/2. Verify S8 & Capture URP Screenshots`） | 12 项 | [`ReviewCaptures/S8/S8_Verification_Report.md`](ReviewCaptures/S8/S8_Verification_Report.md) |
| **S9** | `TuanTuanTown.Editor.S9AutomatedReview.VerifyOnlyFromBatchMode`（菜单 `TuanTuanTown/S9/2. Verify S9 & Capture URP Screenshots`） | 12 项 | [`ReviewCaptures/S9/S9_Verification_Report.md`](ReviewCaptures/S9/S9_Verification_Report.md) |
| **S10** | `TuanTuanTown.Editor.S10AutomatedReview.VerifyOnlyFromBatchMode`（菜单 `TuanTuanTown/S10/4. Verify S10 & Capture URP Screenshots`） | 12 项 | [`ReviewCaptures/S10/S10_Verification_Report.md`](ReviewCaptures/S10/S10_Verification_Report.md) |
| **Win64 打包** | `TuanTuanTown.Editor.S10BuildPipeline.BuildWindowsRelease`（菜单 `TuanTuanTown/S10/5. Build Windows 64-bit Release (.exe)`） | 独立成品 | `Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe`（仅打包 `[MainMenu.unity, Town_Release.unity]`；版本号取自 `S10BuildPipeline.ReleaseVersion`，v1.8.0 的实际输出目录及版本差异见第一节） |
| **v1.2.0 玩法纵深** | `TuanTuanTown.Editor.GameplayDepthAudit.VerifyAllFromBatchMode` | 6 项 | [`ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md`](ReviewCaptures/GameplayDepth/GAMEPLAY_DEPTH_REPORT.md) |
| **v1.2.0 商业化精修** | `TuanTuanTown.Editor.CommercialPolishAudit.VerifyAllFromBatchMode` | 8 项 | [`ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md`](ReviewCaptures/CommercialPolish/COMMERCIAL_POLISH_REPORT.md) |
| **门流专项** | `TuanTuanTown.Editor.S10AutomatedReview.AuditDoorFlowFromBatchMode` | 6 项 | 隔空开门零拉伸零穿墙专项审计 |
| **动态室内干扰** | `TuanTuanTown.Editor.S10AutomatedReview.AuditDynamicIndoorInterference` | 22 栋 / 56 工位 | 3D 三角面-圆柱体防穿模动态探测（室内 32 + 室外 24，0 命中） |
| **新区规划 / 科研 / 工坊** | `TuanTuanTown.Editor.S10AutomatedReview` 的 `VerifyCampaign` / `VerifyResearch` / `VerifyWorkshops`（另含 `CampaignViews` 截图与 `BuildPlannerPlayer` 输出 `Builds/AutoPlanner_Win64`） | 规划/20 科技/生产升星 | 详见 [`Docs/TownPlanning_2026-12-21.md`](Docs/TownPlanning_2026-12-21.md)「工程验证」 |

### 4.1.1 版本号规范（SemVer 2.0.0）

发布新版本时，以下**四处版本号必须严格同步为同一 `MAJOR.MINOR.PATCH` 值**（v1.8.0 的已知差异见第一节）

1. [`TuanTuanTown/ProjectSettings/ProjectSettings.asset`](TuanTuanTown/ProjectSettings/ProjectSettings.asset) 的 `bundleVersion`；
2. [`S10BuildPipeline.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S10BuildPipeline.cs) 的 `public const string ReleaseVersion`（打包时写入 `PlayerSettings.bundleVersion`）；
3. [`CHANGELOG.md`](CHANGELOG.md) 顶部 `## [vX.Y.Z]` 条目；
4. Git Tag `vX.Y.Z`。

升级规则：存档破坏性变更加 `MAJOR`；向后兼容的功能更新加 `MINOR`；兼容性修复与打磨加 `PATCH`。存档承诺：`v1~v4` JSON 全版本向后兼容 + SHA-256 防篡改校验（详见 [`Docs/Update_2026-12-22_v1.2.0.md`](Docs/Update_2026-12-22_v1.2.0.md) 第一节）。

### 4.2 已知高危避坑清单（Pitfalls）

1. **✅ 回归测试请优先使用只读入口（历史覆写坑已修复）**  
   - 说明：[`S1SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S1SandboxSetup.cs#L563-L573) 与 `S2SandboxSetup.cs` 已在 `v0.6.1-review-fixes` 修复为通过 `RegisterBuildScene` 增量追加缺失场景（保留既有顺序与启用状态）；日常回归 S1/S2 仍建议直接调用只读入口 `RunFromBatchMode` / `VerifyOnlyFromBatchMode`，避免反复重写场景文件。
2. **🍽️ 面包零库存干粮降级兜底语义不可移除**  
   - 现状：在 `Town_MVP` 中，当库存面包为 `0` 时，[`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) 会让饥饿团子走干粮降级兜底恢复最低限度饱食度，防止全镇饥饿低效导致的生产死锁。后续扩充多食物配方（鲜果沙拉、蛋糕等）时，请保留该非死锁兜底语义。
3. **💾 S7 全局 JSON 存档与恢复**
   - 现状：S7 已完成 4 存档槽与原子 JSON 备份/恢复；跨进程存档验证已有日志实证，覆盖范围以 [`S7_Closeout_Report.md`](ReviewCaptures/S7Closeout/S7_Closeout_Report.md) 为准。后续改动须保留原子写入、失败回滚与备份恢复路径，不得改回非原子覆盖写入。

---

## 五、下一步行动路线与新会话交接模板

### 5.1 外部代码审阅与当前收口状态

- S7 已合入本地 `main` 基线 `c804605`：`Town_S7`、4 槽原子 JSON 备份/恢复、Pack2 接入后的 445 Prefab 三材质基线与 14 项收尾验证均已通过；跨进程存档验证已有日志实证，其余收尾测试结果见 [`S7_Closeout_Report.md`](ReviewCaptures/S7Closeout/S7_Closeout_Report.md)。
- 后续从本地 `main` 开发。实机和 Profiler 的后续验证见 [`REVIEW_AND_AUDIT_GUIDE.md`](REVIEW_AND_AUDIT_GUIDE.md) 第五节完整手工压力测试、关闭 Domain Reload 验证及 Frame Debugger Shader 合批分析。

### 5.2 后续并行推进路线（对应原路线图 S6 ~ S10）

- **路线 A（美术线 `Art_Pack2` — ✅ 已完成 `v0.6.2-art-pack2`）**：已完成全部 12 座 2★~3★ 核心建筑（192 FBX，去同质化独立造型）、12 款新职业配饰与 13 款街景小品/灯具（总计 217 FBX，0 未共享材质），已于 S7 接入 Unity 工程（Pack1 + Pack2 合计 445 Prefab，统一共享 3 材质）。
- **路线 B（`S7` — ✅ 已完成并合入本地 `main` `c804605`）**：Pack2 已接入 Unity（合计 445 Prefab 共享 3 材质），完成 `Town_S7`、4 槽原子 JSON 备份/恢复与 14 项收尾验证；跨进程存档已有日志实证，其余经济/订单/分区项以 [`S7_Closeout_Report.md`](ReviewCaptures/S7Closeout/S7_Closeout_Report.md) 为准。
- **路线 C（终局线 `S8 ~ S10`）**：
  - **S8（✅ 已完成并合入本地 `main`）**：`M7_WorldLoop` 轻昼夜（路灯与窗户自发光动态点亮/熄灭、1×~5× 倍速与跳过黑夜）、3 种治愈天气（晴天 / 太阳小雨顶荷叶 +50% / 顽皮大风安全打滚 +35%）、5 个温和搞笑随机事件（犯困潮、迷路商队、大胃王日、彩虹丰收节、神秘隐藏团子）、研究院 4 项实用科技树（铺路提速、搬运小推车、早操唤醒广播喇叭、智能自动排班表）、v2 统一 JSON 存档与 S7 旧存档兼容，`Test_S8_WorldLoop` + `Town_S8`，S1~S8 全量只读回归 **86/86 PASS**。
  - **S9（✅ 已完成并合入本地 `main`）**：`Art_Pack3`（87 Prefab，532 共享 3 材质零越界）+ 4★~5★ 经济与片区 4 + 露天温泉泡汤 + 3 阶段旋转梦想摩天轮奇观 + 烟花庆典 + 无尽沙盒 + v3 存档。
  - **S10（✅ 最终发售里程碑已完成并合入本地 `main`）**：`M8_UI_Audio_Polish` 完整糖果风 UI + 16 音频 WAV + `AudioMixer` 5 分组路由 + 实时 3D `MainMenu.unity` + 正式版 `Town_Release.unity` + 团子换装起名/6 类图鉴/12 成就/纯净拍照/5 步新手引导 + `v4` 兼容存档 + `pi-agent` 审计全量 P0/P1/P2 修复 + S1~S10 全量 **110/110 PASS** + Windows 64 位 `Builds/Daidaimengmeng_Win64/呆呆萌萌团团镇.exe` 独立打包与实机冒烟 0 报错通过。

### 5.3 新会话启动 Prompt 模板（可直接复制使用）

```markdown
请接手《呆呆萌萌团团镇》下一阶段开发。先阅读仓库根目录 README.md、HANDOFF.md、CHANGELOG.md、REVIEW_AND_AUDIT_GUIDE.md 与 Docs/Development_Roadmap_And_Review_Plan.md。

当前约定与约束：
1. 从已包含 S7 的本地 `main` 切出新分支。
2. 严格遵守 HANDOFF.md 第三节的 .asmdef 隔离红线（M1/M2/M4/M6 零直接引用，Pack1 + Pack2 合计 445 Prefab 共享 3 材质，GridBuildingController.EnforceEconomyCosts 默认 false）。
3. 回归已有阶段时仅使用 S1~S7 只读验证入口（严禁调用 S1SandboxSetup.BuildAll 覆盖 EditorBuildSettings）；S7 收尾证据见 ReviewCaptures/S7Closeout/S7_Closeout_Report.md。

S7 验收结束后，从 S8 开始推进。
- [审阅修复] 按 REVIEW_AND_AUDIT_GUIDE.md 核查并修复 P0/P1 隐患，跑通 S1~S7 全量只读回归。
- [程序线 S8] 实现 M7_WorldLoop 轻昼夜、晴/小雨/大风天气、5 个随机事件与研究院科技树；5★ 摩天轮奇观按 S9 推进。
- [美术线 Art_Pack3（S9）] 基于 ArtSource/Pack1 规范制作 5★ 奇观与终局资产，输出四视图与比例合照自检。
```

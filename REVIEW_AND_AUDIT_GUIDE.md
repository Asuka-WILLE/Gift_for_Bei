# 《唐唐笨笨团团镇》代码审阅与排障修复辅助指南（REVIEW & AUDIT GUIDE）

> **目标读者**：接手代码审阅、寻找显性/潜在缺陷并实施修复的第三方工程师或 QA 审阅者  
> **基准版本**：`main`（Tag `v0.6-s6-economy-mvp`，已通过 Review Gate 合入 `feat/m6-economy-mvp` @ `462c836`）  
> **工程环境**：团结引擎 `1.6.14`（Unity `2022.3.61t15`）+ URP `14.1.0` + `com.unity.ai.navigation` `1.1.5`

---

## 一、审阅目标与 15 分钟快速上手路径

本指南用于协助审阅者在不破坏现有架构解耦与全阶段自动化验收基线的前提下，快速定位《唐唐笨笨团团镇》中的**显性工具缺陷、潜在运行期竞态/内存/性能隐患及架构技术债**。

### 1.1 推荐阅读顺序（约 15 分钟）
1. [`README.md`](README.md) — 了解玩法定位、9 模块边界、10 个自定义 Shader、键位与 6 个场景。
2. [`HANDOFF.md`](HANDOFF.md) — 掌握 Git 分支/Tag 快照、`.asmdef` 红线、服务定位器与高危避坑清单。
3. **本文档** — 按「热区地图 → P0/P1/P2 隐患清单 → 分模块核对清单 → 手工 QA 剧本 → 回归验证」开展审阅与修复。
4. [`CHANGELOG.md`](CHANGELOG.md) — 追溯各阶段引入的变更与历史修复背景。

### 1.2 首次试玩与断点挂载目标
- **核心集成场景**：[`TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity)（串联 `M1 ~ M6`，包含顶栏/底栏/排班/招募 HUD）。
- **模块隔离沙盒**（适合单独复现单模块 Bug，排除跨模块干扰）：
  - `M1/M2`：[`Test_S1_VisualAndCamera.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S1_VisualAndCamera.unity)
  - `M3`：[`Test_S2_GrabPhysics.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S2_GrabPhysics.unity)
  - `M4`：[`Test_S4_GridBuilding.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S4_GridBuilding.unity)
  - `M5`：[`Test_S5_TuanziAI.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S5_TuanziAI.unity)
  - `M6`：[`Test_S6_EconomyProd.unity`](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S6_EconomyProd.unity)

---

## 二、代码复杂度与风险热区地图（Code Hotspots）

全工程共有 **75 个 C# 脚本**。以下为代码量最集中、状态转换最复杂、最值得优先深入阅读的 Top 10 运行时核心文件（按实测行数排序）：

| 排名 | 文件路径 | 行数（LOC） | 核心职责与审阅聚焦点 |
| --- | --- | ---: | --- |
| 1 | [`M5_TuanziAI/TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) | 2,333 | 9 态自主 FSM、三围阈值与效率倍率、摸鱼/罢工、NavMesh 寻路、面包消耗与干粮兜底、屋顶弹射 |
| 2 | [`M4_GridBuilding/GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) | 1,291 | 网格占用校验、建造/搬迁/升级/切换变体/拆除、成本扣减与 50% 返还、UI 穿透拦截 |
| 3 | [`M5_TuanziAI/TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs) | 1,118 | 3D 中文气泡渲染、共享图集/字体/材质管理、帽顶净空避让、Billboard 与显隐生命周期 |
| 4 | [`Sandboxes/S6/TownMvpHud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs) | 987 | `Town_MVP` 全套 UGUI 顶栏/底栏/工坊面板/招募弹窗、点击遮挡矩形 `_blockRects` |
| 5 | [`M5_TuanziAI/TownWorkforceCoordinator.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs) | 917 | `IWorkforceService` 实现、M3 DropZone 与面板双轨排班同步、建筑生命周期监听 |
| 6 | [`M6_EconomyProd/TownEconomyManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs) | 761 | `IEconomyService` 实现、产销周期推进、人口上限、招募、1★ 目标与 `ISaveable` |
| 7 | [`M5_TuanziAI/TuanziWardrobe.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziWardrobe.cs) | 647 | 10 职业/23 配饰挂点实例化、职业帽与头顶植物动态切换 |
| 8 | [`M3_GrabPhysics/TuanziGrabbable.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/TuanziGrabbable.cs) | 549 | 物理拎起、弹簧阻尼、抛飞弹跳、碰撞限位与晕眩恢复状态衔接 |
| 9 | [`M1_Camera/TownCameraController.cs`](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs) | 537 | 斜角平移/缩放/中键俯仰旋转、边界钳位与双击跟拍 |
| 10 | [`M4_GridBuilding/PlacedBuildingInstance.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs) | 531 | 建筑实体 Lv1~4 与 A/B/C/D 切换、施工围栏、Q 弹动效、选框与挂点材质 |

---

## 三、预审计发现的显性缺陷与高优先潜在隐患清单

以下清单由静态代码审计整理，**所有文件与行号均已在当前工作区核实**；部分标记为「需核查」的条目需要审阅者在团结引擎运行期实测确认或补齐防御性修复。

### P0 — 显性工程与工具缺陷（影响构建配置与协作效率）

| 编号 | 位置 | 问题描述与风险机制 | 检查 / 复现方法 | 建议修复方向 |
| --- | --- | --- | --- | --- |
| **P0-1** | [`S1SandboxSetup.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S1SandboxSetup.cs#L563-L567) | 第 564 行直接将 `EditorBuildSettings.scenes` 覆盖为仅含 `Test_S1_VisualAndCamera.unity` 的单元素数组。一旦有人误点 `TuanTuanTown/S1/1. Build All...` 或批处理执行 `BuildAndVerifyFromBatchMode`，会清空 S2/S4/S5/S6/`Town_MVP` 的构建场景列表。 | 查阅 `S1SandboxSetup.cs` 第 563–567 行，并对比 [`ProjectSettings/EditorBuildSettings.asset`](TuanTuanTown/ProjectSettings/EditorBuildSettings.asset)。 | 改为增量合并（仅当列表中不存在 S1 场景时追加，保留其余已注册场景）。 |
| **P0-2** | [`S4AssetImporter.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AssetImporter.cs)<br>[`S2AutomatedReview.cs`](TuanTuanTown/Assets/_Project/Scripts/Editor/S2AutomatedReview.cs) | 工具链一致性缺失：① `S4AssetImporter` 的菜单项仍命名为 `"TuanTuanTown/S4/1. Import 204 Pack1 Assets & Build Catalog"`，与 Pack1 v2.1 实际包含的 228 个资产不符；② `S2AutomatedReview` 仅有 `RunVerification` 与 `BuildAndVerifyFromBatchMode`，缺少与其他阶段统一的 `VerifyOnlyFromBatchMode` 只读批处理入口。 | 检查两个 Editor 脚本的 `[MenuItem]` 与 `public static void` 入口列表。 | 同步更新 `S4AssetImporter` 菜单文案，并为 `S2AutomatedReview` 补齐 `VerifyOnlyFromBatchMode`。 |

### P1 — 高概率潜在运行期隐患（重点代码审查与测试目标）

| 编号 | 位置 | 隐患分析与触发机制 | 复现 / 审阅切入点 | 建议修复方向 |
| --- | --- | --- | --- | --- |
| **P1-1** | **跨模块静态状态无 Domain Reload 守卫**：<br>[`EventBus.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs)<br>[`TownBuildingRegistry.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownBuildingRegistry.cs)<br>[`GrabDropZoneRegistry.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/GrabDropZoneRegistry.cs)<br>[`IEconomyService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IEconomyService.cs)<br>[`IWorkforceService.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IWorkforceService.cs)<br>[`GrabDropZoneTrigger.cs`](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GrabDropZoneTrigger.cs)<br>[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs)<br>[`BuildingDropZone.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/BuildingDropZone.cs)<br>[`S6MockTownBuilding.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/S6MockTownBuilding.cs) | 以上类均持有 `static` 字典、列表、单例引用或缓存 `Material`/`Texture2D`/`Font`，且全工程均未出现 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`。若开启 Unity **Enter Play Mode Settings（禁用 Domain Reload）** 或在连续 Play/切场景测试中旧对象未按预期 `OnDisable`/`OnDestroy`，可能残留失效订阅、幽灵建筑引用或已被销毁的静态材质。 | 检查各注册表的 `Register`/`Unregister` 对称性、检查静态共享材质在使用前是否做了 `if (_mat == null)` 判空重建、并核查是否在 `Enter Play Mode Options` 关闭 Domain Reload 下二次进入 Play 报错。 | 为各静态注册表、`EventBus` 与共享资源缓存补充 `SubsystemRegistration` 重置方法，或在使用前严谨校验 Unity 伪空（`== null`）并清理。 |
| **P1-2** | **拎人状态切换建造模式的竞态风险**：<br>[`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L112-L113) | `Update()` 中当 `gridBuilding.CurrentMode != BuildToolMode.None` 时直接将 `godHand.InputEnabled = false`。需核查若玩家**正用鼠标左键拎起一只团子**（或快捷键/UI 触发进入建造模式），此时禁用 `InputEnabled` 后 `GodHandGrabber` 是否会主动安全松手，还是会因跳过松手检测导致团子永远悬空卡在 `Grabbed` 状态。 | 审阅 `GodHandGrabber.cs` 对 `InputEnabled` 置 `false` 时的处理逻辑（`OnDisable` / 属性 setter / `Update` 早退前是否强制 `Release`）。 | 确保 `GodHandGrabber.InputEnabled = false` 或进入建造模式时，若当前持有抓取目标，立即触发安全松手释放。 |
| **P1-3** | **倍速模拟同步一致性风险**：<br>[`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L183-L197) | `SetSimSpeed(float speed)` 未使用 `Time.timeScale`，而是分别对 `economy` 与当前 `tuanzis` 列表设置 `SimulationSpeedMultiplier`（范围 `0.25f ~ 12f`）。需重点核查：① 切换 `2×`/`3×` 后新招募的团子是否立即同步 `_simSpeed`；② `NavMeshAgent.speed`、`Animator.speed`、`GridBuildingController` 施工倒计时、以及三围衰减速度是否全部乘以了相同的倍速系数。 | 审阅 `TownMvpController.Recruit` 路径及 `TuanziAIController` / `GridBuildingController` 对倍速的处理。 | 新招募团子生成时强制应用当前 `_simSpeed`；审阅 `NavMeshAgent`/动画/施工计时在 `3×` 下是否按同倍率加速。 |
| **P1-4** | **运行期窗口缩放与 HUD 点击遮挡错位风险**：<br>[`TownMvpHud.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L173-L184) | `BindCamera()` 仅在 HUD 初始化构建时计算一次 `_canvas.scaleFactor = Mathf.Max(0.3f, cam.pixelHeight / ReferenceHeight)`。如果玩家在运行期缩放窗口大小或切换分辨率，HUD 比例与基于 `_blockRects` 的 `IsPointOverUi` 遮挡检测可能与视觉边界产生偏差。 | 审阅 `TownMvpHud.cs` 全文是否监听分辨率变化及 `IsPointOverUi` 的坐标空间转换（`RectTransformUtility.RectangleContainsScreenPoint`）。 | 当 `cam.pixelHeight` 变化时动态刷新 `scaleFactor`（或改用标准 `CanvasScaler` + `ScaleWithScreenSize`），并验证 `IsPointOverUi` 在不同分辨率下的准确性。 |
| **P1-5** | **动态 `new Material(...)` 与 `FindObject(s)OfType` 性能/泄漏审计**：<br>[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L538)<br>[`TuanziMoodBubble3D.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L581)<br>[`PlacedBuildingInstance.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs#L525)<br>[`BuildingDropZone.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/BuildingDropZone.cs#L508)<br>[`PlacementPreviewController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacementPreviewController.cs#L56)<br>[`TownWorkforceCoordinator.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs#L869)<br>[`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L176)<br>[`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L224) | 静态扫描检出 **5 处**运行时 `new Material(` 与 **21 处** `FindObject(s)OfType`（其中 `TownMvpController.CollectTuanzis()` 在每次 `ApplySimSpeed()` 时调用 `FindObjectsOfType<TuanziAIController>()`；`TownWorkforceCoordinator.RefreshActiveWorkersList()` 也调用 `FindObjectsOfType`）。需核查：动态材质是否全局共享/在 `OnDestroy` 中销毁（防资产内存泄漏）；`FindObject(s)OfType` 是否会在 100 团子频繁排班或事件触发时引起卡顿。 | 检查这 5 处材质分配的生命周期与 `Destroy` 清理逻辑，以及 21 处 `FindObject(s)OfType` 的调用频率。 | 对退化/预览动态材质补齐 `OnDestroy` 释放或改用共享缓存；将高频路径的 `FindObjectsOfType` 替换为注册表维护。 |
| **P1-6** | **输入消歧、抛落边界与拆除清理边界**：<br>[`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs)<br>[`TownWorkforceCoordinator.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs)<br>[`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) | 需重点核查 4 类边缘交互：<br>1. 团子站在建筑前方时左键点击：优先抓取团子还是打开建筑面板？<br>2. 团子被甩出地图边界或抛落高大建筑屋顶时，NavMesh 采样与安全弹射是否可能卡在建筑碰撞体内部？<br>3. 拆除**正在有团子工作、或在途前往、或正被抓向该建筑**的工坊时，工位占用、职业帽回退与 `TownEconomyManager` 生产状态是否同步清空？<br>4. 库存面包为 `0` 时干粮降级兜底是否会导致气泡/事件高频刷屏？ | 阅读相关处理分支并结合第五节手工 QA 剧本实测。 | 明确射线分层优先级（如团子优先于建筑选中）；确保建筑销毁事件在任意 AI 状态都能打断并卸下职业帽恢复闲逛。 |

### P2 — 架构技术债与演进风险（规划重构与防劣化）

| 编号 | 位置 | 技术债描述 | 建议行动 |
| --- | --- | --- | --- |
| **P2-1** | [`TuanziAIController.cs`](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs)（2,333 LOC）<br>[`GridBuildingController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs)（1,291 LOC） | 单文件体量过大，多状态/多工具模式分支耦合在同一 MonoBehaviour 内，后期加新建筑交互或新状态（如泡温泉、躲雨）容易引入回归。 | 在不跨 `.asmdef` 的前提下，后续可按职责拆分为 `partial class` 或子组件（如 `TuanziNeedsSimulation` / `GridPlacementExecutor`）。 |
| **P2-2** | [`TownMvpController.cs`](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L238-L240)<br>[`TownEconomyManager.cs`](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs)<br>[`TownGroundPaintController.cs`](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/TownGroundPaintController.cs) | 当前仅有 `M6` 与 `M4` 地表实现了局部 `ISaveable`，`TownMvpController` 中 `_quickSave` / `_quickSaveGrid` / `_quickSaveTuanzis` 仍为内存原型字段；尚未组装全工程统一的磁盘 JSON `SaveLoadManager`。 | 审阅现有 `ISaveable` 的 JSON 结构是否预留版本号与缺省字段容错，为后续 S7 统一存档铺路。 |
| **P2-3** | [`Art/Shaders/`](TuanTuanTown/Assets/_Project/Art/Shaders/)（10 个 `.shader`） | 透明/半透明着色器（`DropRing`、`GridPreviewOverlay`、`SpeechBubble`、`MoodIcon`、`DynamicText`）与不透明卡通着色器（`SoftToonLit`、`SoftToonGlow`、`FaceDecal`、`StylizedGround`、`MeadowGridS4`）需持续核对 SRP Batcher 兼容性与深度排序。 | 在 Unity Frame Debugger 中检查 `Town_MVP` 的 DrawCall 与 SRP Batcher 状态，确认无材质实例化打断合批。 |

---

## 四、分模块代码审阅核对清单（Module-by-Module Checklist）

审阅者可按以下顺序逐模块打勾检查：

- **`M0_Core`**
  - [ ] `EventBus.Publish` 在回调中发生再次 `Subscribe`/`Unsubscribe` 或异常时，快照池归还与无效 `UnityEngine.Object` 自动摘除逻辑是否完全安全（查阅 [`EventBus.cs`](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs)）。
  - [ ] 所有事件 struct 是否避免了隐式装箱与高频 GC 分配。
- **`M1_Camera`**
  - [ ] 默认 `35°` 俯角、缩放联动（`30°~48°`）、中键俯仰旋转（`18°~65°`）及地图边界钳位是否平顺，双击跟拍目标销毁时是否安全退出跟拍。
  - [ ] 注意 `TownMvpController` 将 `cameraController.AllowResetHotkey` 置为 `false` 改由自身 `H` 键接管，需核查输入是否冲突。
- **`M2_TuanziVisual`**
  - [ ] 8 种表情切换、淡染色与 `Squash/Stretch/CheekPuff` 是否全走 `MaterialPropertyBlock`，零运行期材质克隆。
  - [ ] `Body` 与 `FaceDecal` 的形态键同步在极端拉伸/压扁下是否无穿模。
- **`M3_GrabPhysics`**
  - [ ] `GodHandGrabber` 射线拎起、弹簧阻尼拖拽、鼠标速度抛物线计算、墙壁反弹、落地弹跳与光圈吸附回调在极端帧率（低帧/高帧）下是否稳定。
  - [ ] `PointerOverUIChecker` 是否覆盖了 `Town_MVP` 所有 HUD 区域，拖动 UI 滑块/点击按钮时绝不误抓背景团子。
- **`M4_GridBuilding`**
  - [ ] `EnforceEconomyCosts` 默认为 `false`（S4/S5 免费沙盒零回归），`Town_MVP` 中为 `true`；搬迁操作与存档恢复是否正确绕过重复扣费。
  - [ ] 228 个 Pack1 Prefab 是否全部共享 3 个材质（`UnsharedMatCount == 0`）。
  - [ ] 建筑旋转（`R` 键）后非正方形占地、10 种道路 16 掩码拼接、拱门跨路及增量 NavMesh 挖洞范围是否精准。
- **`M5_TuanziAI`**
  - [ ] 9 态状态机所有状态入口/出口是否闭环（重点检查 `Grabbed` 被打断后恢复、工作/吃饭/睡觉/罢工切换）。
  - [ ] 10 职业/23 配饰换装切换时旧配饰是否被正确回收，头顶植物切换后是否保留。
  - [ ] 3D 气泡零碰撞体、`SortingGroup` 排序及帽顶净空高度在 100 团子同屏下是否无遮挡、无 GC 飙升。
- **`M6_EconomyProd` & `Town_MVP`**
  - [ ] 原子扣费（ResourceInventory）在部分资源不足时是否保证**零扣减**，拆除返还是否精确按 50% 向下/四舍五入且不超过仓库上限（或合理溢出处理）。
  - [ ] 双轨排班（面板 `+`/`-` vs 手抓进 `BuildingDropZone`）互相切换时，两边的岗位人数、UI 列表、团子职业帽及产线工作效率是否 100% 实时一致。

---

## 五、专门“玩坏游戏”的手工 QA 压力测试剧本

请在团结引擎中打开 [`Town_MVP.unity`](TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity) 点击 **Play**，逐条尝试以下极限操作：

1. **拎人切换建造模式**：左键拎起一只团子悬在半空不要松手，直接点击底部建造按钮（或按快捷键进入拆除模式），观察松手后团子是否正常落地起身，还是卡死在空中。
2. **零资源建造与升级拦截**：耗尽原木/金币后尝试放置新建筑或升级 Lv2，确认预览变红阻止建造、弹出清晰提示，且开启「免费建造」开关后可立即绕过。
3. **零面包饥饿恢复**：刻意不分配麦田或面包房员工直到团子饿哭（`饱食 < 25`，`0.5×` 效率），确认团子能走干粮兜底不致永久饿死或卡在 `Eating` 状态；随后补充面包库存，确认恢复正常吃面包（+饱食/+心情）。
4. **强拆在岗 / 在途建筑**：当某座面包房正有 1 名团子工作、另 1 名团子正走去面包房途中时，切换拆除工具强拆该面包房；观察两位团子是否安全退回自由市民状态、卸下厨师帽、退还 50% 资源且 Console 0 报错。
5. **原地升级 + A/B/C/D 切换 + 搬迁联动**：把已有员工的建筑升级至 Lv2、切换外观 B/C/D、再免费搬迁到新位置；检查 `BuildingDropZone` 光圈位置是否跟随移动、NavMesh 是否自动重新挖洞与解封旧地块。
6. **高空抛人上屋顶与撞边界**：用力将团子直接甩到高大建筑（如镇长广场/Lv4 木屋）屋顶或地图最边缘；确认团子能安全弹射回可行走地面，不穿地、不永久卡在屋顶。
7. **双击跟拍边界打断**：双击一只团子进入特写跟拍，期间抓取另一只团子、切换到建造模式或按 `Esc` / `H`，确认镜头状态平滑退出、不锁死视角控制。
8. **窗口拖拽改分辨率测试 HUD 遮挡**：在 Game 视图或独立窗口运行期拉大/拉小窗口比例，逐个点击顶栏、底部建造栏、建筑面板边缘按钮，确认不会穿透点击到地面或团子。
9. **倍速切换后招募新团子**：将模拟倍速切到 `3×` 后招募第 6、第 7 只团子，观察新团子的移动、三围消耗与工作进度是否同步 `3×` 加速，再切回 `1×` 观察是否正常降速。
10. **连续跨场景 Play 测试（无 Domain Reload 验证）**：在 Editor 中依次打开 `Test_S1` → `Test_S4` → `Test_S5` → `Town_MVP` 并反复 Enter/Exit Play（建议同时测一次开启/关闭 Domain Reload），检查 Console 是否有残留空引用或报错。

---

## 六、修复红线、全量回归流程与标准问题单模板

### 6.1 实施修复时绝不能触碰的红线
1. **严禁打破 `.asmdef` 隔离**：`M1/M2/M4/M6` 之间保持零直接代码引用；跨模块通信必须通过 `M0_Core` 的接口/注册表/`EventBus`（详见 [`HANDOFF.md`](HANDOFF.md#31-asmdef-严格零越界依赖矩阵)）。
2. **严禁破坏 `EnforceEconomyCosts` 默认值**：`GridBuildingController.EnforceEconomyCosts` 默认必须为 `false`，仅在 `Town_MVP` 中置为 `true`。
3. **严禁破坏 Pack1 共享材质规则**：228 个 Pack1 Prefab 必须保持共享 3 个 GPU-Instanced 材质（`UnsharedMatCount == 0`）。
4. **严禁覆写 `EditorBuildSettings`**：修复期间运行回归只允许调用只读验证入口。

### 6.2 修复后全量只读回归清单

每次修复完成后，请务必执行全量只读回归验证（全部需返回 `ALL CHECKS PASSED`，且 Console 无红字 Error）：

| 阶段 | 只读回归方法 | 合格基线 | 报告文件 |
| --- | --- | --- | --- |
| **S1** | `TuanTuanTown.Editor.S1AutomatedReview.RunFromBatchMode` | 17/17 PASS（100 团子 `>= 60 FPS`） | [`S1_Verification_Report.md`](ReviewCaptures/S1/S1_Verification_Report.md) |
| **S2** | `TuanTuanTown.Editor.S2AutomatedReview.RunVerification` | 7/7 PASS | [`S2_Verification_Report.md`](ReviewCaptures/S2/S2_Verification_Report.md) |
| **S4** | `TuanTuanTown.Editor.S4AutomatedReview.VerifyOnlyFromBatchMode` | 12/12 PASS（`UnsharedMatCount=0`） | [`S4_Verification_Report.md`](ReviewCaptures/S4/S4_Verification_Report.md) |
| **S5** | `TuanTuanTown.Editor.S5AutomatedReview.VerifyOnlyFromBatchMode` | 12/12 PASS（100 团子 AI `>= 60 FPS`） | [`S5_Verification_Report.md`](ReviewCaptures/S5/S5_Verification_Report.md) |
| **S6** | `TuanTuanTown.Editor.S6AutomatedReview.VerifyOnlyFromBatchMode` | 12/12 PASS（100 团子 MVP `>= 60 FPS` + 6 截图） | [`S6_Verification_Report.md`](ReviewCaptures/S6/S6_Verification_Report.md) |

### 6.3 标准问题单与修复记录模板

审阅者提交问题或直接开修时，可按以下精简模板归档，便于项目负责人快速复核：

```markdown
### [P0/P1/P2] 问题简述
- **影响模块与文件**：`M5_TuanziAI/TuanziAIController.cs#Lxxx`
- **复现步骤**：1. ... 2. ... 3. ...
- **预期表现 vs 实际表现**：...
- **根因分析**：...
- **修复方案（是否涉及 M0 接口变更）**：...
- **回归验证结果**：S1(17/17) / S2(7/7) / S4(12/12) / S5(12/12) / S6(12/12) + 手工复测结论
```

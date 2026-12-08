# 《唐唐笨笨团团镇》S1–S6 代码审阅与排障指南

> **审阅日期** 2026-12-08
>
> **S6 功能基准** `feat/m6-economy-mvp` 的实现提交 `462c836`。本地功能分支现指向文档提交 `613ca6e`。
>
> **审阅快照** `main` @ `d8be371`（`v0.6-s6-economy-mvp`）。`git diff --name-only 462c836 d8be371` 仅列出四份根目录 Markdown，以下源代码行号适用于两个提交。
>
> **引擎基准** 团结 1.6.14（`2022.3.61t15`）、URP 14.1.0、AI Navigation 1.1.5。

## 一、15 分钟快速上手

| 用时 | 阅读或操作 |
| --- | --- |
| 0–3 分钟 | 看 [README](README.md) 的场景和键位，以及 [CHANGELOG](CHANGELOG.md) 的 S1–S6 已交付范围。 |
| 3–6 分钟 | 看 [HANDOFF](HANDOFF.md) 的程序集引用矩阵和跨模块桥接，再读本文第三节。路线图是早期规划，阶段编号以已合入的里程碑为准。 |
| 6–10 分钟 | 打开 `TuanTuanTown/` 工程，在 Project 面板打开 [Town_MVP](TuanTuanTown/Assets/_Project/Scenes/Town_MVP.unity) 并 Play。优先检查 HUD 鼠标按钮，随后观察镜头、抓取、排班、库存。当前修复版可直接首开，见第 6.4 节。 |
| 10–15 分钟 | 根据问题进入隔离场景，记录场景、复现步骤、Console 和文件行号。S3 单独检查 Blender 源件、导出文件及预览。 |

| 阶段 | 隔离入口 |
| --- | --- |
| S1 · M1/M2 | [Test_S1_VisualAndCamera](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S1_VisualAndCamera.unity) |
| S2 · M3 | [Test_S2_GrabPhysics](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S2_GrabPhysics.unity) |
| S3 · Art_Pack1 | [Blender 源件与预览](ArtSource/Pack1/) · [FBX 导出](UnityExport/Pack1/) |
| S4 · M4 | [Test_S4_GridBuilding](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S4_GridBuilding.unity) |
| S5 · M5 | [Test_S5_TuanziAI](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S5_TuanziAI.unity) |
| S6 · M6 | [Test_S6_EconomyProd](TuanTuanTown/Assets/_Project/Scenes/Tests/Test_S6_EconomyProd.unity) |

## 二、代码复杂度与风险热区

`TuanTuanTown/Assets` 共 **75 个 C# 文件**。以物理行计数，包含注释和空行。运行时排名排除 `Editor` 目录，计入可在 Play Mode 运行的沙盒。

| 排名 | 文件 | LOC | 重点 |
| ---: | --- | ---: | --- |
| 1 | [TuanziAIController.cs](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs) | 2,333 | FSM、三围、NavMesh、抓取中断、恢复与吃饭 |
| 2 | [GridBuildingController.cs](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs) | 1,291 | 占位、扣费、施工、变体、拆迁、存档 |
| 3 | [TuanziMoodBubble3D.cs](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs) | 1,118 | 气泡、字体图集、共享材质与生命周期 |
| 4 | [TownMvpHud.cs](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs) | 987 | uGUI、输入拦截、建筑面板与招募 |
| 5 | [TownWorkforceCoordinator.cs](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs) | 917 | 岗位、注册表、光圈与面板排班 |
| 6 | [S4SandboxController.cs](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S4/S4SandboxController.cs) | 767 | S4 HUD、构建模式与演示场景 |
| 7 | [TownEconomyManager.cs](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs) | 761 | 库存、生产、招募、里程碑与存档 |
| 8 | [S5SandboxController.cs](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S5/S5SandboxController.cs) | 685 | S5 沙盒 UI、测试操作及注册同步 |
| 9 | [TuanziWardrobe.cs](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziWardrobe.cs) | 647 | 职业配饰、挂点与实例回收 |
| 10 | [TuanziGrabbable.cs](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/TuanziGrabbable.cs) | 549 | 拖拽、抛物线、反弹、吸附与恢复 |

紧随其后的是 [TownCameraController.cs](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs)（537）和 [PlacedBuildingInstance.cs](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs)（531）。

## 三、审计发现

本节保留基准提交的审阅发现及当时行号，工作区修复和复测状态见第 6.4 节。

P0 对应打开工程、主玩法操作或构建配置的阻塞。P1 对应运行错误、状态一致性和重点待测风险。P2 对应工具可用性、维护及覆盖缺口。「批处理复现」有隔离副本运行结果，「静态确认」有明确代码路径，「待实机」需在 Play Mode 或 Profiler 中核查。

### P0 · 工程及主流程阻塞

| 编号 | 证据 | 影响与验收 |
| --- | --- | --- |
| P0-1 · 干净检出无法解析包（批处理复现） | [manifest.json 52](TuanTuanTown/Packages/manifest.json#L52)、[.gitignore 25](.gitignore#L25) | 清洁克隆的 S1/S2/S4/S5/S6 批处理均在包解析时退出 1。清单依赖 `.codely-cli` 下未跟踪的 `cn.tuanjie.ai.generators`。将已安装的同一包复制到隔离副本后再测。修复验收应从全新克隆开始，验证团队约定的安装步骤或已提交的依赖能打开工程。 |
| P0-2 · 主场景 HUD 缺少鼠标事件入口（批处理确认组件缺失） | [TownMvpHud.cs 140–165](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L140-L165)、[218–226](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L218-L226)、[S6AutomatedReview.cs 380–392](TuanTuanTown/Assets/_Project/Scripts/Editor/S6AutomatedReview.cs#L380-L392) | 动态 HUD Canvas 没有 `GraphicRaycaster`，按钮通过 uGUI `onClick` 接收事件。批处理建出了含 34 个按钮的 HUD，`EventSystem.RaycastAll` 未命中倍速按钮。现有验收读取 `Hud.IsBuilt` 并直接调用玩法 API。修复后从 Game 视图实际点击建造、倍速、排班、存读档和招募，并验证点击只输入一次。 |
| P0-3 · 重建 S1 或 S2 覆盖场景列表（静态确认） | [S1SandboxSetup.cs 563–567](TuanTuanTown/Assets/_Project/Scripts/Editor/S1SandboxSetup.cs#L563-L567)、[S2SandboxSetup.cs 375–382](TuanTuanTown/Assets/_Project/Scripts/Editor/S2SandboxSetup.cs#L375-L382)、[EditorBuildSettings.asset 7–25](TuanTuanTown/ProjectSettings/EditorBuildSettings.asset#L7-L25) | S1 重建只保留 S1，S2 重建只保留 S1/S2。两者都会移除 S4/S5/S6 和 `Town_MVP`。用增量注册保留其他场景、顺序及启用状态，并在隔离副本上连续运行两次构建入口验证幂等。 |

**远端基准核对**。实查 `git ls-remote origin refs/heads/main` 返回 `d8be37188db9864af989581247b14b686e9b9d09`，与本地 `origin/main` 一致。`bde53e2` 是历史标签 `v0.2-s2-grab-physics`，远端停滞的问题已关闭。

### P1 · 运行期缺陷与重点待测风险

| 编号 | 证据 | 触发条件与验收 |
| --- | --- | --- |
| P1-1 · 快速读档混合存档与现有城镇（批处理复现） | [TownMvpController.cs 242–278](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L242-L278)、[GridBuildingController.cs 1259–1288](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs#L1259-L1288)、[TuanziAIController.cs 2142–2156](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L2142-L2156) | 5 只团子时存档，测试中添加第 6 只，再读档，结果仍是 6 只且 API 返回成功。团子按列表下标恢复，建筑重建时分配新实例 ID，岗位可能回退到最近的同类建筑。用“同类双工坊＋异地排班＋存档后招募”对比读档前后人数、库存、岗位和进度。 |
| P1-2 · 切换款式提前结束施工（批处理复现） | [TownMvpHud.cs 450–460](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L450-L460)、[GridBuildingController.cs 447–455](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs#L447-L455)、[PlacedBuildingInstance.cs 218–251](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs#L218-L251)、[331–335](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs#L331-L335) | 对施工中的木屋调用 `PanelSetVariant`，进度立即变为 100%，绕过定时完工回调。应保持剩余施工时间，并确保完工事件只触发一次。 |
| P1-3 · 批量扣费可部分成功（批处理复现重复资源） | [ResourceInventory.cs 62–69](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/ResourceInventory.cs#L62-L69)、[89–109](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/ResourceInventory.cs#L89-L109)、[TownEconomyManager.cs 450–475](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L450-L475)、[551–556](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L551-L556) | 实测库存 5 木材、两笔各 4 木材的费用，批量扣费返回成功且还剩 1 木材。逐项同步发事件也允许回调改变库存。按资源汇总及校验，完整提交后再通知，并把真实结果传回建造、升级和招募。 |
| P1-4 · 拎人后切建造或停用输入（静态确认与待实机） | [TownMvpController.cs 107–113](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L107-L113)、[GodHandGrabber.cs 81–101](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs#L81-L101)、[188–215](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs#L188-L215) | `InputEnabled=false` 后仍会处理正常的左键松开，但拖拽更新暂停，释放沿用已有抛掷速度和光圈。组件停用仅清光圈及轨迹，漏掉鼠标抬起时没有等效释放。验证持有中切模式、失焦松手及组件停用，观察物理和 AI 是否复位。 |
| P1-5 · 倍速只覆盖部分计时（静态确认与待实机） | [TownMvpController.cs 183–197](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L183-L197)、[407–414](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L407-L414)、[TuanziAIController.cs 560–566](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L560-L566)、[1820–1829](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L1820-L1829)、[PlacedBuildingInstance.cs 318–335](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs#L318-L335) | 已有和新招团子均获当前倍率，三围、生产和 NavMesh 速度代码均接入倍率。施工走普通 `Time.deltaTime`，[动画入口](TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziVisualFacade.cs#L78-L86)也未应用倍率。HUD 当前为 [1×、2×、5×](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L68)，3× 可借助 `SetSimSpeed(3f)` 检查。先确定施工和步态应该如何随模拟提速，再对照秒表测量。 |
| P1-6 · 无 Domain Reload 的静态残留（待实机） | [EventBus.cs 13–15、44–59](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs#L13-L15)、[TownBuildingRegistry.cs 13–38](TuanTuanTown/Assets/_Project/Scripts/M0_Core/TownBuildingRegistry.cs#L13-L38)、[GrabDropZoneRegistry.cs 12–33](TuanTuanTown/Assets/_Project/Scripts/M0_Core/GrabDropZoneRegistry.cs#L12-L33)、[IEconomyService.cs 36–57](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IEconomyService.cs#L36-L57)、[IWorkforceService.cs 47–68](TuanTuanTown/Assets/_Project/Scripts/M0_Core/IWorkforceService.cs#L47-L68) | 未找到 `SubsystemRegistration` 重置。注册表具备注销或清理路径，`EventBus` 会摘除直接指向已销毁 Unity 对象的订阅。[Editor Settings 配置](TuanTuanTown/ProjectSettings/EditorSettings.asset#L26-L27)当前禁用自定义 Enter Play Mode 选项。显式切换 Reload Domain 和 Reload Scene 后，检查重复订阅、注册数量、活动服务及旧 Unity 引用。 |
| P1-7 · 窗口缩放与 HUD 防穿透（待实机） | [TownMvpHud.cs 155–159](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L155-L159)、[173–184](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L173-L184)、[644–679](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L644-L679)、[TownMvpController.cs 133–140](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L133-L140)、[TownCameraController.cs 180–200](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs#L180-L200) | Play 中 `Tick()` 每帧调用 `BindCamera()`，按相机高度更新比例，拦截使用实时 `RectTransform` 和 Canvas 相机。HUD 拦截接到建造和抓取，镜头双击跟拍直接查世界射线。核查极端宽高比、布局更新首帧、HUD 双击、遮挡矩形边缘及 `F1` 隐藏后的输入。 |
| P1-8 · 屋顶或边界恢复忽略寻路失败（静态确认与待实机） | [TuanziAIController.cs 723–748](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L723-L748)、[1523–1545](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L1523-L1545)、[TownMvpController.cs 377–397](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L377-L397) | 当前点和历史安全点采样都失败时，恢复仍使用只做过边界钳位的坐标，可能重新启用一个未贴到 NavMesh 的 Agent。招募也在扣费后忽略采样结果。用密集布局和临时移除 NavMesh 确认恢复与招募的失败处理。 |
| P1-9 · 建筑、团子重叠点击（待实机） | [GridBuildingController.cs 1096–1114](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs#L1096-L1114)、[GodHandGrabber.cs 104–139](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs#L104-L139)、[TownCameraController.cs 180–204](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs#L180-L204) | 建筑选择、抓取与跟拍各做射线查询，距离、遮罩和触发时机不同。空闲建造模式下，对遮挡轮廓依次短点、长按和双击，检查单次输入只触发期望的动作。 |
| P1-10 · 拆除在岗、在途或投放目标（待实机） | [GridBuildingController.cs 489–514](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs#L489-L514)、[TownWorkforceCoordinator.cs 608–655](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs#L608-L655)、[762–803](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs#L762-L803)、[TownEconomyManager.cs 219–250](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L219-L250) | 已有卸岗、光圈注销和经济下一步清理路径。用同帧拆除、投放与 NavMesh 重建交叠复测，检查职业帽、工位、目标与生产进度，以及 50% 向下取整返还。 |
| P1-11 · 零面包提示集中与食物参数脱节（静态确认与待实机） | [TuanziAIController.cs 985–1063](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L985-L1063)、[TownEconomyManager.cs 510–529](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L510-L529) | 每次到访会锁定一次食物判定，零面包时恢复速度为 0.48×、饱食目标最多 55。多人同时吃干粮仍可能集中推送提示。另有独立配置问题，经济接口返回的 `satietyRestoreBonus` 被丢弃，消费事件数量写死为 1。分别测试默认配置、高密度和改过每餐消耗的配置。 |

#### 静态状态与资源所有权核对

补查 [GrabDropZoneTrigger.cs 17、56–79](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GrabDropZoneTrigger.cs#L56-L79) 的独立活动列表，[BuildingDropZone.cs 32、93–116](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/BuildingDropZone.cs#L93-L116) 的共享备用材质和注销，[TuanziMoodBubble3D.cs 84–91、128–145](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L84-L91) 的静态实例与字体缓存，以及 [S6MockTownBuilding.cs 9、33–55](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/S6MockTownBuilding.cs#L33-L55) 的模拟 ID 计数和生命周期。字体回调先解绑再绑定，仍需核对整轮 Play 的退出与原生资源所有权。参见 [TuanziMoodBubble3D.cs 602–635](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L602-L635)。

**5 处运行时 `new Material(...)`**。这些是分配点，泄漏结论需从重复切场景或 Play 前后的原生对象数量确认。

| 位置 | 核查点 |
| --- | --- |
| [TuanziMoodBubble3D.cs 538](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L538) | 共享运行时文字材质、动态字体和字体事件的生命周期。 |
| [TuanziMoodBubble3D.cs 581](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziMoodBubble3D.cs#L581) | 气泡底与图标分别走同一备用分配点，检查静态缓存更新与图集释放。 |
| [PlacedBuildingInstance.cs 525](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacedBuildingInstance.cs#L525) | 缺少配置材质时可为每栋建筑的不同部件创建备用材质，检查随建筑销毁的清理。 |
| [BuildingDropZone.cs 508](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/BuildingDropZone.cs#L508) | 光圈静态备用材质，核查跨场景重用与释放。 |
| [PlacementPreviewController.cs 56](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/PlacementPreviewController.cs#L56) | 预览控制器自建备用材质，核查销毁或配置替换时的所有权。 |

**21 处运行时 `FindObjectOfType` / `FindObjectsOfType`**。下表包含全部调用点。统计仅匹配这两个 API，排除 Editor。

| 文件与行号 | 数量 | 触发路径 |
| --- | ---: | --- |
| [TownMvpController.cs 119–123](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L119-L123)、[176](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpController.cs#L176) | 6 | 缺引用时补接，启动、切倍率及存读档时收集团子。 |
| [TownMvpHud.cs 161](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs#L161)、[S6EconomySandboxController.cs 167](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/S6EconomySandboxController.cs#L167) | 2 | 建 HUD 或补接经济服务。 |
| [TownWorkforceCoordinator.cs 869](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs#L869) | 1 | 常规查询的全场景刷新限频约 1 秒，建筑变更可直接刷新。经济每帧按建筑查询仍会遍历团子列表。 |
| [TuanziAIController.cs 224](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L224)、[GrabDropZoneTrigger.cs 185](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GrabDropZoneTrigger.cs#L185) | 2 | 团子缺协调器时初始化，显式扫描并补注册光圈。 |
| [S5SandboxController.cs 91–94](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S5/S5SandboxController.cs#L91-L94)、[380](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S5/S5SandboxController.cs#L380) | 5 | 启动补接，列表空时也会从 `OnGUI` 进入扫描。 |
| [S4SandboxController.cs 73–74](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S4/S4SandboxController.cs#L73-L74)、[S2SandboxController.cs 33–34](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S2/S2SandboxController.cs#L33-L34)、[S1SandboxController.cs 56](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S1/S1SandboxController.cs#L56) | 5 | 各沙盒的初始化补接。 |

在 100 团子下分别量测空闲、频繁换岗和批量拆除时的主线程与 `GC.Alloc`。优先核查逐建筑扫描团子的成本及 [NavMesh 更新后的同步](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TownWorkforceCoordinator.cs#L659-L688)，再决定是否维护岗位索引。

### P2 · 工具与架构债

| 编号 | 位置 | 问题与验收 |
| --- | --- | --- |
| P2-1 · S4 菜单数量过时 | [S4AssetImporter.cs 13、35](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AssetImporter.cs#L35)、[S4AutomatedReview.cs 307–309](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AutomatedReview.cs#L307-L309) | 标签仍写 204。204 是 S3 v2.0 的 FBX 数，当前 v2.1 有 228 个 FBX，S4 Catalog 验收目标也为 228。导入代码枚举 FBX，菜单文字本身不限制数量。 |
| P2-2 · S2 批处理入口和报告口径不齐 | [S2AutomatedReview.cs 30–31](TuanTuanTown/Assets/_Project/Scripts/Editor/S2AutomatedReview.cs#L30-L31)、[118–122](TuanTuanTown/Assets/_Project/Scripts/Editor/S2AutomatedReview.cs#L118-L122)、[S2 历史报告](ReviewCaptures/S2/S2_Verification_Report.md) | 缺少统一的 `VerifyOnlyFromBatchMode` 名称，公共静态 `RunVerification` 可直接用作批处理入口。仓库报告只有 6 条 PASS，现有代码包含第 7 项零视差校验。回归应验证新报告。 |
| P2-3 · 超长控制器职责集中 | [TuanziAIController.cs](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs)、[GridBuildingController.cs](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs)、[TownMvpHud.cs](TuanTuanTown/Assets/_Project/Scripts/Sandboxes/S6/TownMvpHud.cs) | 按三围、导航、占位交易、UI 输入等实际职责逐步拆分。保留序列化字段绑定、事件顺序和原有程序集边界。 |
| P2-4 · 存档格式演进与失败原子性 | [ISaveable.cs](TuanTuanTown/Assets/_Project/Scripts/M0_Core/ISaveable.cs)、[GridBuildingController.cs 1242–1286](TuanTuanTown/Assets/_Project/Scripts/M4_GridBuilding/GridBuildingController.cs#L1242-L1286)、[TownEconomyManager.cs 706–758](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L706-L758)、[TuanziAIController.cs 770–812](TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.cs#L770-L812) | 网格、经济、AI 各有 `ISaveable`，地表由网格嵌入。当前 HUD 使用内存快照。网格恢复先清空城镇、再解码地表和安置建筑，部分错误可导致半恢复。为版本、缺省字段和损坏输入制定行为，先验证与迁移再替换现有状态。 |
| P2-5 · 10 个 URP Shader 合批与深度 | [Shader 目录](TuanTuanTown/Assets/_Project/Art/Shaders/)、[URP_TuanTuanTown.asset 64](TuanTuanTown/Assets/_Project/Settings/URP_TuanTuanTown.asset#L64) | 透明组是 DropRing、GridPreviewOverlay、FaceDecal、SpeechBubble、MoodIcon、DynamicText。不透明组是 SoftToonLit、SoftToonGlow、StylizedGround、MeadowGridS4。用 Frame Debugger 逐 pass 记录 SRP Batcher 兼容性、GPU Instancing、MPB 开销及透明排序。共享材质和开启 SRP Batcher 的配置都需要对照实际 draw。 |
| P2-6 · Review Gate 覆盖实际输入和玩家帧率不足 | [S1AutomatedReview.cs 333–351](TuanTuanTown/Assets/_Project/Scripts/Editor/S1AutomatedReview.cs#L333-L351)、[S5AutomatedReview.cs 842–862](TuanTuanTown/Assets/_Project/Scripts/Editor/S5AutomatedReview.cs#L842-L862)、[S6AutomatedReview.cs 671–724](TuanTuanTown/Assets/_Project/Scripts/Editor/S6AutomatedReview.cs#L671-L724)、[797–828](TuanTuanTown/Assets/_Project/Scripts/Editor/S6AutomatedReview.cs#L797-L828) | 编辑器脚本驱动 API、手动步进及 `Camera.Render` 得出的 FPS 适用于同环境基线比较。补充实际鼠标交互与持续 Play/独立 Player 的帧时间，覆盖 HUD、输入、物理、动画及完整 Update 循环。 |
| P2-7 · 团结回归会重序列化工程资产（批处理复现） | [M_Trajectory_Arc.mat 24–60](TuanTuanTown/Assets/_Project/Art/Environment/M_Trajectory_Arc.mat#L24-L60)、[URP_TuanTuanTown_Renderer.asset 13–42](TuanTuanTown/Assets/_Project/Settings/URP_TuanTuanTown_Renderer.asset#L13-L42) | 两轮隔离回归均观察到 S2 验证后轨迹材质的透明关键字、队列及深度 pass 发生变化。冷启动直接运行 S1 的首轮还填充了 URP Renderer 的 shader 与 XR 引用。核查序列化差异与透明轨迹视觉，回归继续在隔离工作树执行。 |

## 四、分模块核对清单

- [ ] **M0_Core**。用嵌套 `Publish`、回调退订和回调异常核对事件快照，确认静态注册表在 Play 重启后只包含当前对象。查看 [EventBus.cs 63–102](TuanTuanTown/Assets/_Project/Scripts/M0_Core/EventBus.cs#L63-L102)。
- [ ] **M1_Camera / S1**。覆盖约 35° 默认俯角、极端缩放、平移边界、双击跟拍和追踪对象销毁。检查 `Town_MVP` 的 `H` 镜头复位、`R` 建造旋转及 `Esc` 的协调行为。查看 [TownCameraController.cs 180–204](TuanTuanTown/Assets/_Project/Scripts/M1_Camera/TownCameraController.cs#L180-L204)。
- [ ] **M2_TuanziVisual / S1**。八种表情、颜色和不同姿态的 Body/Face 形态键同步。验证捏扁、拉伸与鼓腮期间无穿模并检查 MPB。查看 [TuanziExpressionController.cs 176–223](TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziExpressionController.cs#L176-L223)。
- [ ] **M3_GrabPhysics / S2**。覆盖低帧率与高帧率下的短点、拖拽、抛掷、碰墙、恢复及 35° 光圈零视差。每次投放只接收一次成功事件，并测试 UI 及失焦。查看 [GodHandGrabber.cs 104–155](TuanTuanTown/Assets/_Project/Scripts/M3_GrabPhysics/GodHandGrabber.cs#L104-L155)。
- [ ] **Art_Pack1 / S3**。复核历史 v2.0 的 204 个 FBX 与现版 v2.1 的 228 个 FBX，重点查看高频建筑的门窗尺度、枢轴、道路接口和团子头部配饰挂点。对照 [Pack1 预览](ArtSource/Pack1/Previews/) 和 [S4 Catalog Gate](TuanTuanTown/Assets/_Project/Scripts/Editor/S4AutomatedReview.cs#L307-L309)。
- [ ] **M4_GridBuilding / S4**。复核 2 m 主格、1 m 子格、非正方形占地 90° 旋转、10 种路样和 16 方向掩码、12 种地表、拱门跨路及搬迁前后寻路。检查施工变体、修复后存档兼容以及 228 个 Prefab 三种共享材质。
- [ ] **M5_TuanziAI / S5**。跑通 9 态的关键转换、10 种职业和 23 款配饰。验证拎起恢复、工作及护理中断、职业帽切换、植物保留、3D 气泡无遮挡和百团子资源回收。
- [ ] **M6_EconomyProd / S6**。验证多资源扣费、库容、缺麦暂停、零面包兜底、人口上限和招募。验证拆除返还按 50% 向下取整，库存以实际入库量为准。查看 [TownEconomyManager.cs 478–499](TuanTuanTown/Assets/_Project/Scripts/M6_EconomyProd/TownEconomyManager.cs#L478-L499)。
- [ ] **Town_MVP / S6**。使用真实鼠标跑通 HUD、放置、面板加减人和抓取投放的双向同步。核对缩放、倍速、招募、读档和 1★ 四项目标。验证 `EnforceEconomyCosts` 在 MVP 启用，S4/S5 沙盒保留免费默认行为。

## 五、10 步手工压力测试

使用 `Town_MVP` 的同一初始场景，每步记录场景、分辨率、倍率、Console、资源和关键状态。第 1 步如果重现 P0-2，可用调试器或编辑器测试驱动走控制器 API 以继续核查下游，记录每条用例的实际入口。

1. **HUD 与窗口**。在默认、超宽和窄窗口中实际点击倍速、建造、排班及招募按钮。点击各面板边缘，并在团子经过 HUD 后方时双击面板，检查世界选中或跟拍。按 `F1` 隐藏 HUD，再用同一坐标选择世界对象。
2. **持有团子时切模式**。左键保持按住团子，由测试驱动调用 `BeginDemolish()`，再正常松手。另跑一轮按住时失焦并在窗口外松手。检查持有、光圈、轨迹、物理和 AI 状态。
3. **耗尽原木或金币**。尝试建造和升级，记录预览、失败提示和各库存。启用免费建造绕过成本后重试，关闭开关再测一次。S6 沙盒额外构造同一资源有两笔成本的配置。
4. **零面包与补货**。保留可进入的面包房，停止面包生产并耗尽库存。观察多个饥饿团子是否各自在一次到访中只判定一次进食，检查干粮恢复、提示密度与补货后真实消耗。
5. **拆除在岗、在途及即将落入光圈的工坊**。安排一只在岗和一只在途，另做一次投放过程中的拆除。检查岗位、职业帽、光圈、寻路、生产与退款。
6. **施工中切款、升级和搬迁**。先放置再切 A/B/C/D，观察剩余施工时间与完工回调。完工后升级及搬迁，检查旧格释放、新格占用、光圈跟随和 NavMesh。
7. **重叠点击与边界抛落**。团子站在建筑轮廓前后时依次短点、长按、双击；在跟拍中尝试抓取另一只并按 `Esc` / `H`。将团子抛上屋顶和地图边缘，检查最终位置、Agent 是否贴网及后续活动。
8. **倍速切换并招募**。用 HUD 测 1×、2×、5×，另由测试驱动用 3×。招募第 6、7 只团子，记录旧／新团子的移动时间、三围、生产、施工与动画节奏，再切回 1×。
9. **带变更读档**。放置同类双工坊并分别派人，存档后拆迁其一、改变库存和招募新团子。连续读档两次，对照人数、岗位、工坊位置、库存与生产进度。
10. **连续 Play 与跨场景**。依次在 S1、S2、S4、S5、S6 和 MVP 进出 Play，对照启用和禁用 Domain Reload 的两轮结果。记录事件次数、注册表规模、原生材质/字体数；测试结束后恢复原 Editor 设置。

## 六、修复红线、全量只读回归与记录模板

### 6.1 修复红线

- 遵守 [程序集引用矩阵](HANDOFF.md#31-asmdef-严格零越界依赖矩阵)。跨模块继续使用 M0 契约、注册表和事件，组装放在沙盒层。
- 保持 `EnforceEconomyCosts` 的免费默认值及 `Town_MVP` 的启用状态。保留搬迁、恢复和沙盒免费建造的行为。
- 保持 Pack1 的 228 个 Prefab 共用 `Palette`、`WindowGlow`、`FairyGlow`，并核查 `UnsharedMatCount=0`。
- 保留 6 个已注册场景的顺序和启用状态。验证入口只调用检查方法，重建和导入使用独立工作副本。
- 资源所有权按运行时创建与配置资产区分，释放自建对象时保留由项目资源管理的材质和字体。

### 6.2 只读回归入口

以下入口省略场景重建及资产导入菜单，会打开场景并写入报告和截图。团结导入以及验证退出时也可能重序列化资源。命令在隔离工作树执行，记录这些差异，并检查代码、场景、依赖和构建场景列表。完整回归需要可用图形设备。

| 阶段 | `-executeMethod` 或验收方式 | 合格标准 |
| --- | --- | --- |
| S1 | `TuanTuanTown.Editor.S1AutomatedReview.RunFromBatchMode` | 新 [报告](ReviewCaptures/S1/S1_Verification_Report.md) 17/17，100 团子 ≥60 FPS。 |
| S2 | `TuanTuanTown.Editor.S2AutomatedReview.VerifyOnlyFromBatchMode` | 新 [报告](ReviewCaptures/S2/S2_Verification_Report.md) 7/7，含 35° 零视差。菜单为 `TuanTuanTown/S2/2. Run Automated S2 Verification & Render Previews`。 |
| S3 | `git ls-tree` 查 S3 tag，`rg --files` 查现版；人工查看 Blender 预览，S4 验证导入 Catalog | v2.0 的 204 个与现版 v2.1 的 228 个 FBX，资产 Scale、枢轴与挂点查验按第四节执行。 |
| S4 | `TuanTuanTown.Editor.S4AutomatedReview.VerifyOnlyFromBatchMode` | 新 [报告](ReviewCaptures/S4/S4_Verification_Report.md) 12/12，228 Prefab 且 `UnsharedMatCount=0`。 |
| S5 | `TuanTuanTown.Editor.S5AutomatedReview.VerifyOnlyFromBatchMode` | 新 [报告](ReviewCaptures/S5/S5_Verification_Report.md) 12/12，100 团子 ≥60 FPS。 |
| S6 | `TuanTuanTown.Editor.S6AutomatedReview.VerifyOnlyFromBatchMode` | 新 [报告](ReviewCaptures/S6/S6_Verification_Report.md) 12/12，100 团子 ≥60 FPS，6 张有效截图。 |

Windows PowerShell，从仓库根目录执行。设置本机编辑器路径。默认在 HEAD 的临时工作树应用当前工程的未提交追踪文件差异。将 `$includeWorkingChanges` 设为 `$false` 可仅验证已提交版本。修复版无需复制本地 Codely 扩展。

```powershell
$editor = 'D:\unity\Editor\Tuanjie.exe'
$revision = (git rev-parse HEAD).Trim()
$includeWorkingChanges = $true
$auditRoot = Join-Path ([IO.Path]::GetTempPath()) ('tuanzi-review-' + [guid]::NewGuid())
$checkout = Join-Path $auditRoot 'repo'
$project = Join-Path $checkout 'TuanTuanTown'

if (!(Test-Path -LiteralPath $editor)) { throw "找不到团结编辑器 $editor" }
git worktree add --detach $checkout $revision
if ($LASTEXITCODE -ne 0) { throw '无法创建临时工作树' }
Write-Host "回归报告与日志目录 $auditRoot"

if ($includeWorkingChanges) {
    $patch = Join-Path $auditRoot 'working.patch'
    git diff --binary "--output=$patch" HEAD -- TuanTuanTown
    if ($LASTEXITCODE -ne 0) { throw '无法导出工程差异' }
    if ((Get-Item -LiteralPath $patch).Length -gt 0) {
        git -C $checkout apply $patch
        if ($LASTEXITCODE -ne 0) { throw '无法在隔离工作树应用工程差异' }
    }
}

$originalFbx = @(git -C $checkout ls-tree -r --name-only v0.3-s3-pack1-v2 -- UnityExport/Pack1 |
    Where-Object { $_ -match '\.fbx$' }).Count
$currentFbx = @(rg --files (Join-Path $checkout 'UnityExport/Pack1') -g '*.fbx').Count
if ($originalFbx -ne 204 -or $currentFbx -ne 228) {
    throw "S3/S4 FBX 数量异常。v2.0=$originalFbx，现版=$currentFbx"
}

$argumentBase = @('-batchmode', '-quit', '-projectPath', ('"' + $project + '"'))
$initLog = Join-Path $auditRoot 'import.log'
$import = Start-Process -FilePath $editor -ArgumentList ($argumentBase + @(
    '-logFile', ('"' + $initLog + '"'))) -WindowStyle Hidden -Wait -PassThru
if ($import.ExitCode -ne 0) { throw "团结首次导入失败。日志 $initLog" }
$scope = @('TuanTuanTown/Assets', 'TuanTuanTown/Packages', 'TuanTuanTown/ProjectSettings')
$afterImport = (git -C $checkout -c core.safecrlf=false diff --binary HEAD -- $scope) -join "`n"
$protected = @(
    'TuanTuanTown/Assets/_Project/Scripts', 'TuanTuanTown/Assets/_Project/Scenes',
    'TuanTuanTown/Packages', 'TuanTuanTown/ProjectSettings/EditorBuildSettings.asset'
)
$protectedAfterImport = (git -C $checkout -c core.safecrlf=false diff --binary HEAD -- $protected) -join "`n"
git -C $checkout -c core.safecrlf=false diff --stat HEAD -- $scope

$checks = [ordered]@{
    S1 = @{ Entry = 'RunFromBatchMode'; Count = 17 }
    S2 = @{ Entry = 'VerifyOnlyFromBatchMode'; Count = 7 }
    S4 = @{ Entry = 'VerifyOnlyFromBatchMode'; Count = 12 }
    S5 = @{ Entry = 'VerifyOnlyFromBatchMode'; Count = 12 }
    S6 = @{ Entry = 'VerifyOnlyFromBatchMode'; Count = 12 }
}
$failed = @()
foreach ($stage in $checks.Keys) {
    $check = $checks[$stage]
    $log = Join-Path $auditRoot "$stage.log"
    $report = Join-Path $checkout "ReviewCaptures/$stage/${stage}_Verification_Report.md"
    $before = (Get-Item -LiteralPath $report -ErrorAction SilentlyContinue).LastWriteTimeUtc
    $method = "TuanTuanTown.Editor.${stage}AutomatedReview.$($check.Entry)"
    $arguments = $argumentBase + @(
        '-executeMethod', $method, '-logFile', ('"' + $log + '"'))
    $proc = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
    $after = Get-Item -LiteralPath $report -ErrorAction SilentlyContinue
    $pass = 0
    $overall = $false
    if ($after -and $after.LastWriteTimeUtc -ne $before) {
        $pass = @(Select-String -LiteralPath $report -Pattern '^- \[PASS\]').Count
        $overall = [bool](Select-String -LiteralPath $report -Pattern '^## Overall Result: ALL CHECKS PASSED$')
    }
    if ($proc.ExitCode -ne 0 -or !$overall -or $pass -ne $check.Count) { $failed += $stage }
    Write-Host "$stage $pass/$($check.Count)，退出码 $($proc.ExitCode)，日志 $log"
}
$afterChecks = (git -C $checkout -c core.safecrlf=false diff --binary HEAD -- $scope) -join "`n"
if ($afterChecks -cne $afterImport) {
    Write-Warning '验证阶段另有工程文件差异，请查看以下清单'
    git -C $checkout -c core.safecrlf=false diff --name-status HEAD -- $scope
}
$protectedAfterChecks = (git -C $checkout -c core.safecrlf=false diff --binary HEAD -- $protected) -join "`n"
if ($protectedAfterChecks -cne $protectedAfterImport) { throw '脚本、场景、包配置或构建场景列表发生变化' }
if ($failed.Count) { throw "以下阶段未达到基线：$($failed -join ', ')" }
```

同时核对各阶段日志中的实际编译、渲染及脚本异常，检查生成的预览图是否为本轮输出。第五节的鼠标输入、焦点和运行期生命周期用例属于额外 Play 验收。

### 6.3 修复前审阅验证

对 `d8be371` 的干净克隆运行了两轮团结批处理。首轮的五个入口均因缺少本地 TJGenerators 包退出 1，未刷新报告。仅向隔离副本补入原工作区已有的包后，五个入口均退出 0 并生成新报告。

| 检查 | 本轮结果 |
| --- | --- |
| S1 | 17/17，100 团子编辑器渲染基准 648.8 FPS。 |
| S2 | 7/7，含 35° 零视差。 |
| S3 | 历史 tag 204 个 FBX，现版 228 个 FBX，导出清单新增 20 个动物及 4 个环境件。抽查了 [建筑比例预览](ArtSource/Pack1/Previews/Preview_Buildings_ScaleLineup.png) 和 [十职业配饰预览](ArtSource/Pack1/Previews/Preview_Accessories_10Professions_Fit.png)，未重新打开 Blender 测量枢轴和挂点。 |
| S4 | 12/12，228 Prefab，`UnsharedMatCount=0`。 |
| S5 | 12/12，100 团子编辑器渲染基准 492.3 FPS。 |
| S6 | 12/12，100 团子编辑器渲染基准 323.0 FPS，6 张截图通过检查。 |

另用独立编辑器探针核查 P0-2、P1-1、P1-2 和 P1-3。探针确认了 HUD 缺组件和原始射线未命中。临时添加组件后，批处理探针也未命中，因此修复验收仍需要 Game 视图的真实点击。另三项均有可重复的状态或数值输出。

隔离副本的 `EditorBuildSettings.asset` 与基准一致。冷启动回归期间有两份导入资产产生内容差异，详见 P2-7。源工作区只更新本文。第五节的完整手工 Play、Profiler 和 Frame Debugger 检查尚未执行。

### 6.4 工作区修复与回归

- **P0-1** 移除工程未引用的本地 TJGenerators 依赖。没有 `.codely-cli` 的隔离工作树已通过首次导入。
- **P0-2 / P1-4 / P1-7** HUD Canvas 已接入 `GraphicRaycaster`，镜头双击走 HUD 拦截。抓手禁用或失焦时结束持有状态。
- **P0-3 / P2-1 / P2-2** S1/S2 仅追加缺失场景。S4 导入菜单省去过时的资产数量，S2 增加统一批处理入口。
- **P1-1 / P1-2 / P1-3** 快照按团子身份、工作建筑 ID 恢复，保留施工状态。施工中换款不改变进度。批量扣费按资源汇总，扣减全部完成后通知。
- **P1-8 招募** 在确认可走的生成位置后扣费，位置采样失败时给出提示。

修复版隔离回归生成了五份新报告。S1 17/17、S2 7/7、S4 12/12、S5 12/12、S6 12/12。S6 的既有检查新增了 HUD 射线组件及重复资源扣费失败的断言。

隔离 Play Mode 定向验证通过。通过 `EventSystem.RaycastAll` 和 uGUI 点击事件实际将倍速从 1× 改为 2×。另核实了扣费通知前所有库存均已扣减、换款保持施工进度、读档移除存档后招募的团子、同类双工坊的岗位恢复、生产进度与库存恢复、重复读档、已销毁存档团子的重建，以及切换工具时安全松手。

在隔离副本反复调用了 S1/S2 的实际重建入口。已有的六个场景保持原顺序和禁用状态，移除 S2 后重建只在末尾追加 S2。完整手工压力剧本、性能分析、无 Domain Reload 和 Shader 合批仍待验证。

### 6.5 标准问题单

```markdown
### [P0/P1/P2] 玩家可见的症状或构建阻塞
- 基准提交 / 引擎 / 场景 / 分辨率 / 倍率
- 严重度、触发频率与影响范围
- 最短复现步骤及前置状态
- 预期表现与实际表现
- 文件和行号、日志、截图或 Profiler 证据
- 当前状态（批处理复现 / 静态确认 / 待实机）
```

### 6.6 修复记录

```markdown
### 问题编号与修复提交
- 根因与变更文件
- 受影响的 M0 契约、存档、资源所有权或场景配置
- 最小用例修复前后的结果
- S1 / S2 / S3 / S4 / S5 / S6 回归结果及报告位置
- Town_MVP 手工用例、尚未验证的路径及失败条件
```

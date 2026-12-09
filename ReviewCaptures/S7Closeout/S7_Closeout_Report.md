# S7 收尾验收

本轮补齐片区运行时导航、跨进程存档、长时间经济模拟和动态视觉验收，并更新 README、HANDOFF 与 CHANGELOG。验收使用团结引擎 2022.3.61t15 与 NVIDIA GeForce RTX 5070 Ti Laptop GPU。

## 专项结果

| 项目 | 实机结果 |
| --- | --- |
| 片区增量导航 | 在 `Town_S7` 的 Play Mode 验证两次逐级扩张、沙盒回缩、连续扩张和新建路障。始终使用同一运行时 `NavMeshData`，两份烘焙资产逐字节一致。该次测得总历时 58.6 ms，NavMesh 更新累计 45.8 ms。 |
| 跨进程本地存档 | 进程 319036 写入 JSON，退出后由进程 346696 从磁盘加载。冷世界恢复到 3★、三区、11 栋建筑和 8 名居民，含 45% 施工进度、3 段道路、地表、岗位、库存、商队、1.75× 倍速及镜头。恢复后继续产出，面包坊的生产周期与面包计数均增加。 |
| 正常经营模拟 | 10,800 游戏秒。末段小麦、面包、零售仍持续产出，共 180 次正式用餐、0 次干粮、6 单商队交付。期末金币 75,055。 |
| 断供与恢复 | 10,800 游戏秒，在第 600 到 2,400 秒切断小麦供应。断供期间 30 次干粮兜底。恢复排班及一次性补入 12 份小麦后，干粮计数停在 30，恢复 139 次正式用餐。后 10 分钟仍能产出。 |
| 动态视觉与 TMP | 正式场景 6 个目标圈均完成隐藏、渐入和渐出验证。5 套职业的 12 件配饰在工作与跑步姿态抽样中上身。临时导入 SimHei 后，21 个样本字符均生成了可见 SDF 网格，20 个独立字符缺字数为 0，uGUI 对照也正常渲染。详见 [27 项视觉探针报告](S7Closeout_Report.md)。 |

跨进程验证使用真实文件存储接口和独立测试目录，场景内容由冷世界探针布置。经营结果来自实际经济模拟步进与预设排班，金币累积应结合真人经营中的建设开支解读。配饰样张覆盖工作与跑步两种动画状态的代表帧。MiniMax M4 对两组样张做了独立像素审阅，未发现明显的帽子缺失或道具整件消失。部分手持物与脸侧轮廓重叠，单帧无法区分前后遮挡与轻微穿插。

## 回归和截图

六套只读回归均通过。批处理期间 Build Settings 文件逐字节一致，S7 报告记录 0 个失败、0 条 Unity Error、Exception 或 Assert，445 个 Prefab 继续共享 3 个材质，`UnsharedMatCount = 0`。

[S1](../S1/S1_Verification_Report.md) · [S2](../S2/S2_Verification_Report.md) · [S4](../S4/S4_Verification_Report.md) · [S5](../S5/S5_Verification_Report.md) · [S6](../S6/S6_Verification_Report.md) · [S7](../S7/S7_Verification_Report.md)

[目标圈渐入](S7Closeout_01_DropZone_GrabMid.png) · [稳定显示](S7Closeout_02_DropZone_GrabStable.png) · [目标圈渐出](S7Closeout_03_DropZone_ReleaseMid.png) · [职业工作姿态](S7Closeout_04_Pack2_5Professions_WorkPose.png) · [职业跑步姿态](S7Closeout_05_Pack2_5Professions_RunPose.png) · [中文 SDF 与 uGUI 对照](S7Closeout_06_TmpSdf_vs_uGUI.png)

## 复验入口

| 入口 | 运行方式 |
| --- | --- |
| `TuanTuanTown.Editor.S7BatchProbes.VerifyS7ZoneNavIncrementalInPlayModeFromBatchMode` | 批处理进入 Play Mode，方法结束时自行退出。 |
| `TuanTuanTown.Editor.S7BatchProbes.WriteS7CloseoutRestartFixtureFromBatchMode` | 将 `TTT_S7_RESTART_DIR` 指向专用空目录，启动第一个进程并传入 `-quit`。 |
| `TuanTuanTown.Editor.S7BatchProbes.VerifyS7CloseoutRestartFixtureFromBatchMode` | 使用同一目录，另启第二个进程并传入 `-quit`。 |
| `TuanTuanTown.Editor.S7BatchProbes.VerifyS7CloseoutEconomySoakFromBatchMode` | 传入 `-quit`，日志每 600 游戏秒记录一次库存、产耗和销售。 |
| `TuanTuanTown.Editor.S7VisualCloseoutProbe.VerifyInPlayModeFromBatchMode` | 批处理进入 Play Mode，方法结束时自行退出。`TTT_S7_VISUAL_DIR` 可指定证据目录。SDF 验证可临时导入官方 TMP Essentials 和本机中文字体，以 `TTT_S7_TMP_FONT_ASSET` 指向导入的字体并设置 `TTT_S7_TMP_REQUIRE=1`。 |

Play Mode 入口由探针负责退出，启动参数保留 `-batchmode` 并省略 `-quit`。SDF 测试结束后已移除临时官方资源和 SimHei，项目默认仍使用原生 uGUI 字体回退。

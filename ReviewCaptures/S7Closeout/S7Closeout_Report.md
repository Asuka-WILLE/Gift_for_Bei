# S7 视觉收尾只读探针报告

- 2026-12-09 19:42:05 · Tuanjie 2022.3.61t15 · NVIDIA GeForce RTX 5070 Ti Laptop GPU · Direct3D11
- 入口 `TuanTuanTown.Editor.S7VisualCloseoutProbe.VerifyInPlayModeFromBatchMode`（Play 模式 · 只读 · 不保存场景）
- 输出目录 `C:\Users\hz_wu\Desktop\唐唐笨笨团团镇\ReviewCaptures\S7Closeout`；固定步长 captureFramerate=120（已复原为 0）

- [PASS] **Town_S7 已初始化** — 场景 Town_S7，居民 6，建筑 6，HUD 画布 ScreenSpaceCamera
- [PASS] **实机图形设备** — NVIDIA GeForce RTX 5070 Ti Laptop GPU · Direct3D11 · Direct3D 11.0 [level 11.1] · 管线 URP_TuanTuanTown
- [PASS] **Play 场景为 Town_S7** — Assets/_Project/Scenes/Town_S7.unity

## 任务一 · 光圈显隐（TuanziGrabStateChangedEvent + Renderer.enabled + MPB alpha）
- [PASS] **任务一·默认隐藏** — 6/6 个光圈 Renderer.enabled=false，MPB _BaseColor.a 最大 0.000（代表 B_TownPlaza#2）
- [PASS] **任务一·抓起稳定** — 6/6 个光圈 enabled=true，_BaseColor.a≈0.850（目标 0.850），稳定帧 3，代表 dt=0.0012s
- [PASS] **任务一·抓起中间态** — 抓起阶段采样 237 个真实游戏帧，dt 范围 0.0003~0.1765s，中间态帧 93 个，样张 alpha=0.299，尝试 1 轮
- [PASS] **任务一·释放中间态** — 释放阶段中间态帧 131 个，样张 alpha=0.618
- [PASS] **任务一·最终隐藏** — 6/6 个光圈 Renderer.enabled=false，ComputeShouldBeVisible=false=True

## 任务二 · Pack2 职业配饰挂点与 Work / Run 姿态抽样
- [PASS] **任务二·12 件配饰上身** — 上身 12/12 件；缺失 0 件
- [PASS] **任务二·头 / 手持挂点齐备** — 6 名团子（5 套职业）Head / Hand_R 均有装备
- [PASS] **任务二·动画状态枚举** — TuanziAnimState 共 6 项，控制器内存在 6 项：Idle/Run/Grabbed_Struggle/Work/Slack_Sleep/GetUp
- [PASS] **任务二·Work 姿态非静止** — Scholar@B_ResearchInstitute: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；Cowboy@B_DairyRanch: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；Artisan@B_CraftWorkshop: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；Patissier@B_MilkTeaShop: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；Clerk@B_CornerCafe: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；Clerk@B_ConvenienceStore: Work Δ=0.161m, Run Δ=0.026m, 姿态差 Δ=0.158m；
- [PASS] **任务二·Run 姿态非静止** — 见上一条明细（同一姿态 0.10→0.45 归一化时间的世界坐标最大位移 > 5mm）
- [PASS] **任务二·Work/Run 姿态可区分** — 见上一条明细（两种姿态在同一归一化时间的世界坐标最大位移 > 5mm）
- [PASS] **任务二·两个姿态近照** — S7Closeout_04_Pack2_5Professions_WorkPose.png / S7Closeout_05_Pack2_5Professions_RunPose.png

## 任务三 · TMP 中文字体实机探针
- [PASS] **任务三·系统字体** — Microsoft YaHei 已安装（OS 字体共 395 个）
- [PASS] **任务三·SDF 中文无缺字（字形表）** — CreateFontAsset(SimHei) + TryAddCharacters(20 字) = True，缺字 0，图集 1024×1024
- [PASS] **任务三·uGUI 对照渲染** — 下排像素差 6150（阈值 300），类型 Text，cachedTextGenerator 可见字符 21/21
- [PASS] **任务三·CozyUiTheme SDF child** — 标签类型 CozySdfLabel，TMP 子对象 SDF Label，font==探针字库=True
- [PASS] **任务三·SDF 中文无缺字（网格）** — textInfo.characterCount=21/21，可见字形 21/21
- [PASS] **任务三·SDF 渲染** — 上排像素差 7852（阈值 300）
- [PASS] **样张 S7Closeout_01_DropZone_GrabMid.png** — 1280×720，色组 261
- [PASS] **样张 S7Closeout_02_DropZone_GrabStable.png** — 1280×720，色组 262
- [PASS] **样张 S7Closeout_03_DropZone_ReleaseMid.png** — 1280×720，色组 262
- [PASS] **样张 S7Closeout_04_Pack2_5Professions_WorkPose.png** — 1280×720，色组 164
- [PASS] **样张 S7Closeout_05_Pack2_5Professions_RunPose.png** — 1280×720，色组 200
- [PASS] **样张 S7Closeout_06_TmpSdf_vs_uGUI.png** — 1280×720，色组 35

## 本次样张
- `S7Closeout_01_DropZone_GrabMid.png`
- `S7Closeout_02_DropZone_GrabStable.png`
- `S7Closeout_03_DropZone_ReleaseMid.png`
- `S7Closeout_04_Pack2_5Professions_WorkPose.png`
- `S7Closeout_05_Pack2_5Professions_RunPose.png`
- `S7Closeout_06_TmpSdf_vs_uGUI.png`

## 结论：ALL CHECKS PASSED

- PASS 27，FAIL 0，SKIP 0，Unity Error / Exception / Assert 0，退出码 0。

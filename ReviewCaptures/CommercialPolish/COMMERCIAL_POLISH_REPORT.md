# 《呆呆萌萌团团镇》商业化体验精修总验收报告

- **验收日期**：2026-12-22
- **引擎版本**：Tuanjie `2022.3.61t15` (URP `14.1.0`)
- **图形设备**：NVIDIA GeForce RTX 5070 Ti Laptop GPU (Direct3D11)
- **Pi 协作模型**：`magpie` / `local-basalt/qwen4-35b-a3b`（严格单并发串行派发）

## 一、8 项商业化交付物完成清单

| # | 交付项 | 核心文件 | 实测验收结果 |
|---|---|---|---|
| 1 | **角色拟声配音**（语调驱动“叽叽咕咕”） | `M0_Core/PolishContracts.cs`, `M8_UI_Audio_Polish/TuanziGibberishVoice.cs`, `M8_UI_Audio_Polish/TownAudioController.cs`, `M8_UI_Audio_Polish/TownAudioSettings.cs` | 10 组程序化暖声共振峰音素合成（零外部音频膨胀、零爆音）；支持疑问上扬(`0.97→1.26`) / 困倦下行(`0.92→0.77`) / 惊慌高频(`1.28`) / 眩晕颤动 / 嘟嘴顿挫 / 干活节拍等语调曲线；3 通道语音池全路由至 `AudioMixer` `sfxGroup`，含距离衰减、26m 裁切、防刷屏冷却与设置面板独立开关。 |
| 2 | **气泡去重与语料扩库** | `M5_TuanziAI/TuanziQuipLibrary.cs`, `M5_TuanziAI/TuanziMoodBubble3D.cs`, `M5_TuanziAI/TuanziAIController.cs` | 扩充至 **268 条不重复**中文萌趣语料（覆盖全部 18 种职业与 13 类状态）；实现 18 秒全局台词冷却、严格零同屏重复（1/14）、常规气泡同屏上限 5 条、超过 28m 自动裁切；保留测试直调 `ShowQuip` 无条件兼容；同步触发 `TuanziVoiceUtteranceEvent` 拟声配音。 |
| 3 | **室内质感与光影精修** | `Art/Shaders/TuanTuan_SoftToonLit.shader`, `Art/Shaders/TuanTuan_CutawayShell.shader`, `Art/Pack4/Materials/M_Pack4_InteriorLit.mat`, `Editor/Pack4InteriorAssetBuilder.cs` | 通过本地着色器关键字 `#pragma shader_feature_local _PACK4_INTERIOR_ON` 仅为 Pack4 室内启用分材质微细节（木纹与地板拼缝、砖石勾缝、金属拉丝高光、陶瓷釉面、被褥/地毯编织纹 + 暖色室内反弹光与落地接触 AO），剖切内墙升级竖条护墙板、踢脚线与灰泥质感；Pack1–3 零改动、零额外 GPU 指令开销。 |
| 4 | **建造/交互 Juice 特效** | `M4_GridBuilding/TownBuildJuiceVfx.cs`, `M4_GridBuilding/GridBuildingController.cs` | 36 粒子零 GC 共享材质对象池（URP Unlit 透明柔光粒子，无粉屏风险），覆盖建筑落成/升级/拆除、装饰放置与团子重落地尘土星光爆裂，与原有建筑 Q 弹回弹动画及按钮弹性联动。 |
| 5 | **撤销 / 重做（Undo / Redo）** | `M0_Core/IEconomyService.cs`, `M6_EconomyProd/TownEconomyManager.cs`, `M4_GridBuilding/TownBuildUndoManager.cs`, `M4_GridBuilding/GridBuildingController.cs`, `Sandboxes/S10/TownReleaseController.cs`, `Sandboxes/S10/TownS10HudOverlay.Journal.cs` | 支持 40 步历史栈：建筑放置（100% 无损经济全额退款与重扣）、铺路/拆路（自动刷新四邻拼接与 NavMesh）、装饰放置、地表笔刷；支持 `Ctrl+Z` / `Ctrl+Y` / `Ctrl+Shift+Z` 与左下角纯净中文 `撤销` / `重做` 快捷胶囊。 |
| 6 | **自动定时轮转存档** | `M0_Core/SaveLoad/SaveLoadManager.cs`, `Sandboxes/S7/TownS7Controller.cs`, `Sandboxes/S10/TownReleaseController.cs`, `Sandboxes/S10/MainMenuController.cs` | 保留 `quicksave` 快速存档兼容，同时升级 `autosave_1..3` 3 槽环形轮转写入（独立 SHA-256 校验、完整 v4 状态），新增星级提升/区域解锁/奇观推进里程碑自动保存（15s 防抖），主菜单无缝续玩。 |
| 7 | **4 档画质分档与实时应用** | `M8_UI_Audio_Polish/TownGraphicsSettingsApplier.cs`, `M8_UI_Audio_Polish/TownAudioSettings.cs`, `M8_UI_Audio_Polish/PauseSettingsModal.cs` | 提供**省电·低 / 流畅·中 / 精致·高 / 极致·超高** 4 档持久化预设 + `SSAO` / `柔光` / `垂直同步` / `团子拟声` 独立开关；零 `.asmdef` 越界，纯反射实时驱动 URP 渲染缩放、MSAA、阴影距离/级联、SSAO 开关与相机后处理，严格隔离 `UI Overlay Camera`。 |
| 8 | **多分辨率与 21:9 超宽屏适配** | `M8_UI_Audio_Polish/TownAudioSettings.cs`, `M8_UI_Audio_Polish/PauseSettingsModal.cs`, `M8_UI_Audio_Polish/EncyclopediaAchievementPanel.cs`, `Sandboxes/S7/TownS7Hud.cs` | 新增 `3840×2160 (4K)` 与 `2560×1080 (21:9)` 分辨率预设，`TownS7Hud.SyncViewportResolution` 精确适配超宽屏，设置与图鉴弹窗支持动态视口防裁切缩放，实机采集 5 档分辨率零重叠、零裁切。 |

## 二、全量回归与自动化验收矩阵

| 测试项 | 退出码 | 核心指标 |
|---|---|---|
| `CommercialPolishAudit` | **0** | **8/8 PASS · 0 Error**（拟声/268语料与去重/Pack4质感/Juice+UndoRedo/轮转存档/4档画质/5分辨率截图） |
| `S10AutomatedReview` | **0** | **12/12 PASS · 0 Error · 0 缺字警告 · 100 团子压力 221.1 FPS** |
| `DoorFlow` 门流专项 | **0** | **6/6 PASS** |
| `AuditDynamicIndoorInterference` | **0** | **22/22 栋建筑 · 56/56 工位（室内 32 + 室外 24）· 47,268 探测 · 0 命中 · Pack1–3 532 预制体 UnsharedMatCount=0** |
| `S1 / S2 / S4 / S5 / S6 / S7 / S8 / S9` | **全 0** | 全部回归套件通过，零报错、零架构红线违规 |

## 三、实机视觉验证截图清单（均已肉眼核验）

- 多分辨率 HUD：`CP_01_HUD_1280x720.png`、`CP_02_HUD_1920x1080.png`、`CP_03_HUD_2560x1440.png`、`CP_04_HUD_3840x2160_4K.png`、`CP_05_HUD_2560x1080_Ultrawide21x9.png`
- 升级后设置面板与超宽屏适配：`CP_06_PauseSettings_1280x720.png`、`CP_07_PauseSettings_2560x1080_Ultrawide.png`、`../S10/Review_S10_06_PauseSettings_AudioMixer.png`
- 建造撤销/重做胶囊：`CP_08_UndoRedo_BuildBar_1920x1080.png`
- Pack4 室内质感精修特写：`CP_09_Pack4_BakeryInterior_CloseUp.png`、`CP_10_Pack4_CottageInterior_CloseUp.png`
- 去重后开局 HUD：`../S10/Review_S10_02_NewPlayerTutorial_HUD.png`

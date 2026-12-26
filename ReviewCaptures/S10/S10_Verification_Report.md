# S10 自动化验收报告（M8_UI_Audio_Polish · 音频混音器 · 主菜单 · 换装起名 · 图鉴成就 · 拍照模式 · 新手引导 · 100 团子稳定性）

- **验收时间**：2026-12-26 13:55:56 | Tuanjie `2022.3.61t15`
- **图形设备**：NVIDIA GeForce RTX 5070 Ti Laptop GPU · Direct3D11 · Direct3D 11.0 [level 11.1]
- **渲染配置**：URP 实机 1280×720（MSAA 4x / SSAO / Post-Processing），存档与拍照输出隔离写入临时目录。

- [PASS] **程序集依赖矩阵（M0~M8 + Sandbox.S10 零越界无循环）** — M0~M8 + Sandbox.S10 + Editor 严格零越界、零循环依赖（M8 仅引用 Core/WorldLoop/UI/TMP）。
- [PASS] **Build Settings 场景顺序（前 12 项 S1~S9 无破坏 + S10 两项）与 Standalone 防粉屏着色器** — 14 个启用场景（前 12 项 S1~S9 顺序完整保留 + 末尾 MainMenu/Town_Release）；全部 20 项运行期着色器已锁入 AlwaysIncludedShaders。
- [PASS] **532 Prefab 共享 3 材质合批红线与默认值约束** — 532 Prefab 严格共享 3 材质 (UnsharedMatCount=0), URP=URP_TuanTuanTown, EnforceEconomyCosts 默认 false。
- [PASS] **音频导入优化、AudioMixer 5 分组路由与昼夜 BGM/天气/SFX 事件联动** — 37 个实录母带 WAV（含 16/16 核心槽 + 主菜单/昼夜歌单/四层自然环境音/轮播拟音）按 optimize-audio 规范优化，AudioMixer 5 分组 (Master/BGM/SFX/Ambience/UI) 与 5 暴露参数就绪，全部 19 个 AudioSource 严格分组路由零遗漏。
- [PASS] **主菜单 MainMenu.unity 3D 微缩舞台、存档检测与零报错渲染** — MainMenu 3D 微缩舞台（旋转摩天轮 + 6 只展示团子）、AudioMixer 昼夜音乐、4 槽继续游戏检测与主菜单备份恢复 (latest=slot_1) 全部正常。
- [PASS] **Town_Release 开局城市规划、清爽 HUD 与 3 分钟 5 步交互式新手引导** — Town_Release 随机开局双种子验证通过（A=初雪奶油镇·花街村落型 (#104729) / B=樱花暖春岛·滨水双街型 #224737，布局互异且存档精确还原）· 门前接路 19/19（100.0%），路网连通=True，路灯总数=49，挡门路灯=0。清爽 HUD、5 步引导、目标面板无重叠均通过，已抓 Shot 02/08/09。
- [PASS] **团子换装起名面板（自定义起名 / 6 头顶植物 / 6 糖果染色 / 近景跟拍）** — 团子个性化换装起名通过（名=「草莓泡芙团」, 植物=向日葵, 染色=淡樱花粉, 已解锁「造型师镇长」成就）。
- [PASS] **小镇图鉴（6 大类）与 12 项治愈成就墙及解锁弹窗** — 6 大类图鉴（24 建筑/19 资源/18 职业/6 植物/5 事件/20 科技）与 32 项治愈成就墙、解锁弹窗与零穿透校验通过。
- [PASS] **纯净拍照隐藏 UI 模式（H 键隐藏 HUD + 洁净 PNG 保存 Screenshots/）** — 纯净拍照模式一键隐藏全部 HUD、同步导出 1280×720 无 UI 洁净 PNG（1512 KB）、解锁摄影师成就并无损恢复 HUD。
- [PASS] **暂停与设置面板（5 通道 AudioMixer 滑块、暂停时间与 -6dB 闪避恢复）** — 暂停与设置面板（竖排操作菜单、独立保存/读取存档面板含删除按键、5 通道 AudioMixer 滑块、分辨率/全屏/最高帧率、自动存档、Time.timeScale 暂停与恢复）全部通过。
- [PASS] **JSON v4 存档、v1/v2/v3 全版本兼容、换装成就持久化与原子回滚** — v4 JSON 精准还原团子起名/草莓头顶植物/薄荷淡染色/图鉴成就/引导，SHA-256 防篡改、v1/v2/v3 全版本向后兼容、P0-1/P0-2 预校验与 P0-3 备份保护全部通过。
- [PASS] **100 团子 + 全套音频 + 完整 UI 压力帧率（≥ 60 FPS）与 7 张实机截图完整性** — 100 只团子（含 18 职业 / 6 头顶植物 / 6 糖果染色 + 全套 AudioMixer 音频 + 完整 Release UI + URP SSAO/Bloom）实机 1280×720 压力渲染 190.3 FPS（≥ 60 FPS）；全部 7 张 1280×720 截图像素有效，Shot 01 主菜单 UI 覆盖率 42.1%，Shot 02 HUD 覆盖率 14.8%。

## ALL CHECKS PASSED

- 失败项 `0`，Unity Error / Exception / Assert `0`，缺字警告 `0`。

## 实机截图清单

- [Review_S10_01_MainMenu_3DStage.png](Review_S10_01_MainMenu_3DStage.png)
- [Review_S10_02_NewPlayerTutorial_HUD.png](Review_S10_02_NewPlayerTutorial_HUD.png)
- [Review_S10_03_TuanziCustomize_Naming.png](Review_S10_03_TuanziCustomize_Naming.png)
- [Review_S10_04_Encyclopedia_Achievements.png](Review_S10_04_Encyclopedia_Achievements.png)
- [Review_S10_05_PurePhotoMode_CleanView.png](Review_S10_05_PurePhotoMode_CleanView.png)
- [Review_S10_06_PauseSettings_AudioMixer.png](Review_S10_06_PauseSettings_AudioMixer.png)
- [Review_S10_07_100Tuanzi_Audio_FullUI_Stress.png](Review_S10_07_100Tuanzi_Audio_FullUI_Stress.png)
- [Review_S10_08_Milestones_Panel.png](Review_S10_08_Milestones_Panel.png)
- [Review_S10_09_RandomNewGame_VariantB.png](Review_S10_09_RandomNewGame_VariantB.png)

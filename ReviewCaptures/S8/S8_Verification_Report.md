# S8 自动化验收报告（轻昼夜、治愈天气、随机事件与研究院科技树）

- **验收时间**：2026-12-10 00:23:01 | Tuanjie `2022.3.61t15`
- **图形设备**：NVIDIA GeForce RTX 5070 Ti Laptop GPU · Direct3D11 · Direct3D 11.0 [level 11.1]
- **渲染配置**：URP 实机 1280×720（MSAA 4x / SSAO / Post-Processing），存档隔离写入临时目录。

- [PASS] **程序集依赖矩阵（M0~M7 + S7/S8）** — M0~M7 + Sandbox.S7/S8 严格零越界、零循环依赖。
- [PASS] **Build Settings 场景顺序（前 8 项无破坏 + S8 两项）** — 10 个启用场景，既有前 8 项顺序完整保留，末尾追加 Test_S8_WorldLoop 与 Town_S8。
- [PASS] **445 Prefab 共享 3 材质合批红线** — Pack1(228) + Pack2(217) = 445 Prefab 严格共享 3 个 GPU-Instanced 材质，UnsharedMatCount = 0。
- [PASS] **实机 URP 图形设备与默认值约束** — URP=URP_TuanTuanTown, EnforceEconomyCosts 默认 false。
- [PASS] **轻昼夜循环、夜景路灯自发光、倍速联动与跳过黑夜** — 白天自发光 0.08 → 夜景自发光 2.35（6 盏暖光路灯同步点亮），1×/2×/3×/5× 倍速同步，跳过黑夜进入第 2 天清晨。
- [PASS] **3 种治愈天气（太阳小雨顶荷叶 +50% / 顽皮大风安全打滚 +35%）** — 晴天基准通过；太阳小雨 8 只户外团子齐顶荷叶伞且农田/果园 ×1.50、雨停清零；顽皮大风吹滚 4 只团子（工坊 ×1.35），全部安全滚回边界内可走 NavMesh。
- [PASS] **5 个温和搞笑随机事件全实测（零拆家惩罚）** — 5 事件全实测通过（犯困潮 3 只打盹并摇醒、迷路商队 +44 金币、大胃王效率 1.20→2.40、双彩虹锁满心情 100% 且双倍产出、神秘团子抓进广场+喂食双轨免费收编，零拆家）。
- [PASS] **团子研究院 4 项实用科技树（金币+爱心消耗与减负实效）** — 4 项科技全部消耗金币+快乐爱心解锁：铺路提速 ×1.30、小推车单次产出 3→6、早操广播一键唤醒 2 只、智能自动排班自动补位 3 只空闲团子。
- [PASS] **统一 JSON 存档联动与 S7 v1 旧存档向后兼容** — v2 JSON 精准还原第 4 天夜景/太阳小雨/彩虹丰收节/3 项科技，SHA-256 拦截 worldLoopStateJson 篡改，旧版 S7 v1 存档零报错向后兼容加载。
- [PASS] **Town_S8 正式小镇整合、Cozy HUD 拦截穿透与清爽布局** — Town_S8 玩家 HUD 清爽无测试台、DevDebugOverlay 默认隐藏，世界状态胶囊与研究院科技面板经 GraphicRaycaster 与 PointerOverUIChecker 零穿透。
- [PASS] **100 团子 + 世界循环 URP 压力帧率** — 100 只团子（含 100 把荷叶伞 + 黄昏路灯 + URP SSAO/Bloom）实机 1280×720 压力渲染 232.6 FPS（≥ 60 FPS）。
- [PASS] **本次 6 张 1280×720 URP 截图完整性** — 6 张 1280×720 URP 实机截图全部落盘且像素有效。

## ALL CHECKS PASSED

- 失败项 `0`，Unity Error / Exception / Assert `0`。

## 实机截图清单

- [Review_S8_01_NightStreetlamps_Glow.png](Review_S8_01_NightStreetlamps_Glow.png)
- [Review_S8_02_SunShower_LotusUmbrellas.png](Review_S8_02_SunShower_LotusUmbrellas.png)
- [Review_S8_03_PlayfulWind_Tumbling.png](Review_S8_03_PlayfulWind_Tumbling.png)
- [Review_S8_04_RainbowFestival_Events.png](Review_S8_04_RainbowFestival_Events.png)
- [Review_S8_05_ResearchInstitute_TechTree.png](Review_S8_05_ResearchInstitute_TechTree.png)
- [Review_S8_06_100Tuanzi_WorldLoop_Stress.png](Review_S8_06_100Tuanzi_WorldLoop_Stress.png)

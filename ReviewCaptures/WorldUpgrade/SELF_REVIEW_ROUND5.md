# Round-5 可爱比例与隔空超能力审阅迭代报告

时间：2026-12-18 10:39（UTC+8）。针对上一轮（Round-4 / `aefe4c71-17ac-4ed8-8467-52ef7acc033a`）在第一/第三视角动作中出现的**手臂拉长破坏团子呆萌比例、擀面杖穿入搅拌碗、灰褐腕环与换道具突变**等问题，完成审阅定位与全量迭代修复。

## 一、发现的问题与根因

1. **第一视角长细条手臂（Slenderman 比例失真）**：`TuanziFirstPersonViewRig` 原使用 `UpperArmLength=0.36m + ForearmLength=0.34m`（0.70m 细长臂）并叠加最多 `+0.27m` 肩部前伸，且带有灰褐色 `FP_WristCuff` 腕环，在烘焙（Shot 12）、推门（Shot 14）和揉面镜头中显得细长突兀。
2. **第三视角骨骼轴向拉伸**：`TuanziWorkMotionDriver.AimDoorArmSegment` 为强制触碰 0.692m 处门把手，对 `Arm_Upper` / `Arm_Lower` 做了轴向 `localScale` 非等比缩放。
3. **穿模与闪烁风险**：`KneadBake` 强行伸向台面导致擀面杖穿入灰色搅拌碗；站位就绪时 `FaceIndoorStationDirection(0f)` 瞬间转头；道具切换缺少缩放过渡且旧 `0.025m` 强制物理贴靠门槛迫使手臂拉伸。

## 二、本轮核心改动

- **第三视角零拉伸 + 超能力隔空开门**（[`TuanziWorkMotionDriver.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziWorkMotionDriver.cs)）：移除 `AimDoorArmSegment` 与一切手臂 `localScale` 变形，所有第三视角动作和开门过程手臂骨骼保持静息比例；新增 `IsThirdPersonDoorTelekineticReady`（有效范围 `<= 0.85m`、垂直高度差 `<= 0.72m`、面向门体朝向 `dot >= 0.45`），保留诚实的真实手部距离报告。
- **第一视角团子短萌圆润麻薯手臂 + 四角星超能力星光**（[`TuanziFirstPersonViewRig.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziFirstPersonViewRig.cs)）：
  - 缩短为 `UpperArmLength=0.125m`、`ForearmLength=0.125m`（`MaxIkReach=0.242m`、`DualArmMaxReach=0.232m`），肩部基准 `ShoulderLocal=(±0.205, -0.265, 0.145)`；彻底禁用 `FP_WristCuff`；重塑高饱满度、手肘/手腕无缝衔接的短萌麻薯手模型，且 `ApplyArticulatedArm` 锁定 `localScale = Vector3.one`。
  - 移除 `OvenBake`/`KneadBake`/`CraftPolish` 远距伸手与肩部前倾覆写，将全部 20 种工作姿态、6 种步态、待机呼吸及持杯动作重调至 `0.14m..0.228m` 短萌臂展区间（`KneadBake` 在台前隔空揉面不穿碗；`OvenBake` 双萌爪对称护持木铲）。
  - 新增 `FP_MagicSparkle`（奶油金四角星 `✦` 隔空星光），在隔空推/拉门时浮现于爪尖与门把手之间，并增加道具出现平滑缩放 `_propRevealScale` 消除突兀弹出。
- **门控与平滑转向同步**（[`TuanziVisualFacade.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/M2_TuanziVisual/TuanziVisualFacade.cs)、[`TuanziAIController.IndoorWork.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/M5_TuanziAI/TuanziAIController.IndoorWork.cs)）：同步 0.85m 隔空有效门控（仍严格拒绝背身开门与高处 `+0.90m` 不可达把手）；第一视角抵达工位时改用平滑转向。
- **自动化门禁升级**（[`S10AutomatedReview.WorldUpgrade.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/Editor/S10AutomatedReview.WorldUpgrade.cs)、[`S10AutomatedReview.DoorFlowTests.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/Editor/S10AutomatedReview.DoorFlowTests.cs)、[`S10ShowcaseVideoRecorder.cs`](file:///c:/Users/hz_wu/Desktop/%E5%94%90%E5%94%90%E7%AC%A8%E7%AC%A8%E5%9B%A2%E5%9B%A2%E9%95%87/TuanTuanTown/Assets/_Project/Scripts/Editor/S10ShowcaseVideoRecorder.cs)）：加入第三/第一视角零手臂拉伸校验、臂展 `<= 0.245m` 门禁、连续帧手臂零闪烁校验及前景道具零穿模碰撞校验。

## 三、实际验收数据（全部在最终改动后实跑通过）

| 项目 | 结果 | 证据 |
|---|---|---|
| 门流专项 | 6/6 通过（背身拒开、+0.90m 不可达中止并恢复开门 0.4327m、全流程零 3P 手臂拉伸） | `DoorFlowAudit.txt`、`Logs/r5_doorflow.log`（EXIT=0） |
| 动态干涉审计 | 20/20 栋、51/51 工位（30 室内、21 室外）、43,709 探测、0 命中 | `DynamicInterferenceAudit.txt`、`Logs/r5_dynamic.log`（EXIT=0） |
| Pack1–3 资源完整性 | 532 预制体 `UnsharedMatCount=0`，共享材质无改动 | `DynamicInterferenceAudit.txt`、`Logs/r5_world_showcase.log` |
| 实拍 + 可爱比例审计 | 16/16 截图完成；20×12 全风格 FP 臂长 0.125m+0.125m、单位缩放、无腕环、零闪烁；室外严格遍历 163/163 阻挡物、12 类小动物、3 拱门、3 桥通过 | `OutdoorTraversalAudit.txt`、`Logs/r5_world_showcase.log`（EXIT=0） |
| 15 秒视频与 450 帧 | 450/450 帧 @ 1280×720 30fps；Act3 实机门控 90/90、Act4 单步 96/96、FP 最大臂展 0.232m（<=0.245m）全 267 帧零闪烁零穿模；MP4 大小 10,098,222 字节 | `TuanTuanTown_Showcase_15s.mp4`、`Logs/r5_video_frames.log`（EXIT=0） |
| S1–S9 回归 | S1 17/17、S2 7/7、S4 12/12、S5 12/12、S6 12/12、S7 14/14、S8 12/12、S9 12/12，全部退出码 0 | `Logs/r5_S*.log` |

## 四、视觉审阅结果

- 已人工查看 `12_FirstPerson_IndoorBakery_View.png`、`13_FirstPerson_OutdoorVillage_View.png`、`14_FirstPerson_DoorOpening_View.png`、`07_IndoorWork_BakeryAndCafe_Closeup.png`、`08_IndoorWork_WorkshopFarmQuarry_Closeup.png`、`10_IndoorWork_CottageAndCraft_Closeup.png`、视频帧 `frame_0194/0217/0230/0234/0238/0260.png` 及最终 `TuanTuanTown_Showcase_15s.mp4`。
- 视觉确认：短萌圆润纯白麻薯手与团子原本手办比例一致；推门镜头呈现干净不遮挡把手的奶油金四角星超能力光效；揉面与烤炉烘焙画面手爪对称可爱、无腕环接缝、无擀面杖穿搅拌碗、无闪烁与异常跳变。

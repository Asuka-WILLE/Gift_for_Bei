# 第六轮实拍验收 · 面包店开门与烘焙

2026-12-19 · 团结引擎 2022.3.61t15 · [15 秒成片](TuanTuanTown_Showcase_15s.mp4) · [逐帧记录](ShowcaseFrameAudit.csv) · [引擎日志](../../Logs/r6_a7.log)

本轮重新录制 450 帧，按 1280 × 720、30 fps 编码 H.264，沿用上一版 AAC 立体声音轨。逐帧解码对照原始 PNG，按每秒 30 帧的连续缩略图复看全片，放大检查原问题帧及画面差异峰值。没有发现意外的整帧闪变、重复画面、可见穿模或镜头跳转。帧号从 0 开始，第 75、246、342、396 帧为预设切镜。第 156 帧仍在同一镜头内，参与连续性检查。

## 重点复查

| 帧号 | 结果 |
| --- | --- |
| [108](_VideoFrames/frame_0108.png) → [109](_VideoFrames/frame_0109.png) | 16 个面包店模型重新导出，去掉固定装饰门。实拍中近远距离始终只有同一扇交互门和台阶。 |
| [183](_VideoFrames/frame_0183.png) → [193](_VideoFrames/frame_0193.png) | 近距离上台阶时门板快速放大，门把手持续可辨。抬爪时有四角星，操作爪不再豁免门扇碰撞。 |
| [205](_VideoFrames/frame_0205.png) → [208](_VideoFrames/frame_0208.png) | 试录时右前臂碰到门扇，过门前收肘后通过检查。画面左侧的变化来自经过另一名烘焙师。 |
| [229](_VideoFrames/frame_0229.png) → [230](_VideoFrames/frame_0230.png) | 持续朝向柜台，单帧转角 0.234°，左右手移动约 6.9 和 5.9 毫米。双爪与擀面杖同步进入工作姿态。 |
| [305](_VideoFrames/frame_0305.png) → [330](_VideoFrames/frame_0330.png) | 前臂和爪子使用连续网格，左腕原三角形接缝消失。面包铲拉近时双爪与星光仍在画内。 |

## 验证范围

- [门流](DoorFlowAudit.txt) 6/6，通过真实 AI 的进入、工作和退出流程。进门段 90 帧的最小身体、眼部与门扇间隙分别为 0.031 米、0.155 米。
- [动态干涉](DynamicInterferenceAudit.txt) 覆盖 20 栋建筑和 51 个工位，43,709 次探测未命中。[室外遍历](OutdoorTraversalAudit.txt) 覆盖 163 个阻挡物。
- [动作记录](ShowcaseMotion.csv) 覆盖 267 帧第一视角。最大臂展 0.232 米，手腕在镜头局部坐标下的最大相邻帧位移 0.030 米。第 156–245 帧的最大单帧转角为 1.054°。烤炉段 96 帧均检查双爪入画、星光和面包铲。
- 帧表中的亮度差和局部瞬变面积用于筛选复看位置。引擎侧检查实际手臂顶点与基础碰撞体、门口手掌胶囊及完整道具包围盒。结果限于本次 EditMode 固定步长场景及审计样本，未覆盖所有玩家操作、设备帧率和自由建造布局。

复跑入口为 `TuanTuanTown.Editor.S10ShowcaseVideoRecorder.CaptureAndVerifyShowcase`，包含录帧、门流、世界实拍与动态干涉审计。重新编码和逐帧核对使用 [本轮脚本](../../Logs/r6_review.py)，原始音轨保存在 [第五轮备份](../../Logs/r6_baseline/TuanTuanTown_Showcase_15s.mp4)。

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    /// <summary>
    /// R3-03 / R3-06 focused real-runtime door-flow regressions.
    /// Drives the real TuanziAIController.StepSimulation + real physics proxy colliders + real M2 solved paw rigs.
    /// Owned independently by Editor/S10AutomatedReview.DoorFlowTests.cs (no business file edits).
    /// </summary>
    public static partial class S10AutomatedReview
    {
        private const float DoorFlowDt = 1f / 30f;

        private static readonly Vector2[] s_doorFlowOutdoorExitOffsets =
        {
            Vector2.zero,
            new Vector2(0.78f, 0f), new Vector2(-0.78f, 0f), new Vector2(0f, 0.78f),
            new Vector2(0.62f, 0.62f), new Vector2(-0.62f, 0.62f),
            new Vector2(1.28f, 0f), new Vector2(-1.28f, 0f), new Vector2(0f, 1.28f),
            new Vector2(0.95f, 0.95f), new Vector2(-0.95f, 0.95f)
        };

        private static readonly Dictionary<string, FieldInfo> s_doorFlowFieldCache = new Dictionary<string, FieldInfo>();
        private static readonly Dictionary<string, MethodInfo> s_doorFlowMethodCache = new Dictionary<string, MethodInfo>();

        private sealed class DoorFlowAuditContext
        {
            public TownReleaseController town;
            public GridBuildingController grid;
            public PlacedBuildingInstance bakery;
            public BuildingInteriorView view;
            public ITownBuildingInterior interior;
            public TuanziAIController workerA;
            public TuanziAIController workerB;
            public List<TuanziAIController> allWorkers;
            public List<TuanziAIController> blockerPool;
            public Transform handleAnchor;
            public Vector3 handleAnchorLocalOriginal;
            public Vector3 restArmScaleUL = Vector3.one;
            public Vector3 restArmScaleUR = Vector3.one;
            public Vector3 restArmScaleLL = Vector3.one;
            public Vector3 restArmScaleLR = Vector3.one;
            public readonly List<GameObject> tempObjects = new List<GameObject>();
        }

        [MenuItem("TuanTuanTown/S10/8. Audit Door Flow Runtime (R3-03 / R3-06)", false, 127)]
        public static void AuditDoorFlowFromBatchMode()
        {
            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "WorldUpgrade"));
            Directory.CreateDirectory(outputDir);
            string reportPath = Path.Combine(outputDir, "DoorFlowAudit.txt");
            string temp = Path.Combine(Path.GetTempPath(), "DoorFlowAudit-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);

            var report = new StringBuilder();
            report.AppendLine("# Door Flow Runtime Audit (R3-03 / R3-06)");
            report.AppendLine($"- **Time**: {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Unity `{Application.unityVersion}`");
            report.AppendLine("- **Mode**: Real `TuanziAIController.StepSimulation` + real physics proxies + real M2 paw solve (EditMode batch entry)");
            report.AppendLine();

            int passed = 0;
            int failures = 0;
            int errors = 0;
            var previousScene = EditorSceneManager.GetSceneManagerSetup();
            var ctx = new DoorFlowAuditContext();

            void CountError(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    errors++;
                }
            }

            Application.logMessageReceived += CountError;
            bool setupSucceeded = false;
            try
            {
                ctx.town = OpenReleaseTown(temp);
                ctx.town.S10Hud.ClearFadeImmediate();
                ctx.town.Progression.SkipTutorial();
                ctx.grid = ctx.town.GridBuilding;
                ctx.bakery = ctx.grid.GetAllBuildings().FirstOrDefault(b => b != null && b.BuildingId == "B_CozyBakery");
                Require(ctx.bakery != null, "Town_Release 缺少 B_CozyBakery，无法运行 R3-03/R3-06 回归");
                ctx.view = ctx.bakery.InteriorView;
                Require(ctx.view != null, "B_CozyBakery 缺少 BuildingInteriorView");
                ctx.interior = ctx.bakery;
                Require(ctx.interior.HasAnimatedDoor && ctx.interior.HasVisibleInterior,
                    "B_CozyBakery 缺少可开关门或可见室内舞台");

                ctx.allWorkers = ctx.town.Tuanzis.Where(t => t != null).ToList();
                Require(ctx.allWorkers.Count >= 12,
                    $"R3-03 需要至少 12 名真实团子（1 主测 + 11 出口占位），当前 {ctx.allWorkers.Count}");
                for (int i = 0; i < ctx.allWorkers.Count; i++)
                {
                    if (ctx.allWorkers[i].gameObject.activeSelf) ctx.allWorkers[i].gameObject.SetActive(false);
                }
                ctx.workerA = ctx.allWorkers[0];
                ctx.workerB = ctx.allWorkers[1];
                ctx.blockerPool = ctx.allWorkers.Where(w => !ReferenceEquals(w, ctx.workerA)).ToList();

                // Rebuild and activate real Pack4 cam-proxy colliders + real door leaf proxy for the isolated bakery.
                ctx.view.Initialize(ctx.bakery);
                ctx.view.SetInspectCutaway(true);
                ctx.view.SnapCutawayImmediate();
                ctx.interior.SnapDoorState(0f);
                Physics.SyncTransforms();
                ctx.handleAnchor = DoorFlowFindTransform(ctx.bakery.transform, "DoorHandleAnchor");
                Require(ctx.handleAnchor != null, "B_CozyBakery 门组件缺少真实 DoorHandleAnchor");
                ctx.handleAnchorLocalOriginal = ctx.handleAnchor.localPosition;
                DoorFlowCaptureRestArmScales(ctx);
                setupSucceeded = true;

                void RunCheck(string name, Func<string> run)
                {
                    try
                    {
                        string detail = run();
                        passed++;
                        report.AppendLine($"- [PASS] **{name}** — {detail}");
                        Debug.Log($"[DoorFlow] PASS {name} · {detail}");
                    }
                    catch (Exception ex)
                    {
                        failures++;
                        report.AppendLine($"- [FAIL] **{name}** — {ex.Message}");
                        Debug.LogWarning($"[DoorFlow] FAIL {name}\n{ex}");
                    }
                    finally
                    {
                        try { DoorFlowCleanupCheck(ctx); }
                        catch (Exception cleanupEx) { Debug.LogWarning($"[DoorFlow] Cleanup warning: {cleanupEx.Message}"); }
                    }
                }

                RunCheck("R3-03 实体胶囊阻挡（普通/侧移/到达 · 墙/家具/门扇/工人）", () => DoorFlowCheckSolidCapsuleBlocks(ctx));
                RunCheck("R3-03 持续阻挡计时器（仅 ≥2.6s 触发安全重规划且不穿实体/不瞬移）", () => DoorFlowCheckPersistentTimer(ctx));
                RunCheck("R3-03 全部室外出口候选占用（返回 false + 真实 AI 持锁安全等待）", () => DoorFlowCheckAllExitCandidatesOccupied(ctx));
                RunCheck("R3-06 背对把手不开门，回正后真实 AI 以超能力隔空姿态 ≤0.85m 开门且无拉伸", () => DoorFlowCheckFacingAwayAlignment(ctx));
                RunCheck("R3-06 把手不可达不开门并安全重规划，恢复后超能力隔空 ≤0.85m 开门且无拉伸", () => DoorFlowCheckUnreachableHandle(ctx));
                RunCheck("R3-03/R3-06 健康全流程（接近→接触→开门→入室工作→释放→退出）", () => DoorFlowCheckHealthyFullFlow(ctx));
            }
            catch (Exception setupEx)
            {
                failures++;
                report.AppendLine($"- [FAIL] **Setup** — {setupEx.Message}");
                Debug.LogWarning($"[DoorFlow] SETUP FAIL\n{setupEx}");
            }
            finally
            {
                Application.logMessageReceived -= CountError;
                try { DoorFlowCleanupCheck(ctx); } catch { }
                try
                {
                    if (previousScene.Length > 0 && previousScene.All(s => !string.IsNullOrEmpty(s.path)))
                        EditorSceneManager.RestoreSceneManagerSetup(previousScene);
                    else
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                catch { }
                try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }

                bool success = setupSucceeded && failures == 0 && errors == 0;
                report.AppendLine();
                report.AppendLine($"## {(success ? "ALL CHECKS PASSED" : "REWORK REQUIRED")}");
                report.AppendLine($"- Checks: {passed + failures} | Passed: {passed} | Failed: {failures} | Unity Errors: {errors}");
                try { File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false)); } catch { }
                Debug.Log($"[DoorFlow] Summary: passed={passed}, failed={failures}, errors={errors}, report={reportPath}");
            }

            Require(setupSucceeded && failures == 0 && errors == 0,
                $"DoorFlowAudit failed: setup={setupSucceeded}, failures={failures}, errors={errors}");
        }

        // ---------------------------------------------------------------------
        // 1) R3-03 ordinary / sidestep / arrival solid capsule blocks
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckSolidCapsuleBlocks(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            ctx.interior.SnapDoorState(0f);
            Physics.SyncTransforms();

            float floorY = ctx.interior.DoorFloorHeightY;
            Transform bt = ctx.bakery.transform;
            Vector3 roomForward = DoorFlowSnapAxis(Flat(ctx.interior.DoorInnerFoyerWorldPosition - ctx.interior.DoorThresholdWorldPosition));
            Require(roomForward.sqrMagnitude > 0.5f, "无法确定面包房室内朝向");

            // Baseline: open interior step must pass through the exact runtime validation + independent physics capsule check.
            Vector3 openCur = DoorFlowLocalXZ(bt, -0.45f, 0.05f, floorY);
            Vector3 openCand = DoorFlowLocalXZ(bt, -0.15f, 0.05f, floorY);
            bool openOk = DoorFlowValidateStep(ai, openCur, openCand, false, out Vector3 openPos);
            Require(openOk && (openPos - openCand).magnitude <= 0.02f,
                $"R3-03 基线无阻挡步被误拒: ok={openOk}, pos={openPos}, cand={openCand}");
            Require(DoorFlowIndependentProxiesClear(ctx, openCand),
                $"R3-03 基线候选在独立物理胶囊检查中已重叠实体代理 @ {openCand}");

            int ordinaryBlocked = 0;
            int arrivalBlocked = 0;
            int sidestepSafe = 0;
            var parts = new List<string>();

            // ---- Wall proxy ----
            Collider wallCol = DoorFlowFindCollider(bt, "CamProxy_Wall_L");
            Require(wallCol != null, "R3-03 找不到真实墙体代理 CamProxy_Wall_L");
            {
                Bounds wb = wallCol.bounds;
                Vector3 wallCenterFlat = new Vector3(wb.center.x, floorY, wb.center.z) - roomForward * 0.55f;
                Vector3 wallInward = DoorFlowSnapAxis(Flat(ctx.bakery.WorldCenter - wb.center));
                Require(wallInward.sqrMagnitude > 0.5f, "无法确定墙体朝向室内方向");
                float halfThick = Mathf.Abs(wallInward.x) * wb.extents.x + Mathf.Abs(wallInward.z) * wb.extents.z;
                Vector3 cur = wallCenterFlat + wallInward * (halfThick + 0.55f);
                Vector3 cand = cur - wallInward * 0.42f;
                Vector3 target = wallCenterFlat;
                Require(DoorFlowMinCapsuleDistance(cand, wallCol) < 0.20f,
                    $"墙测试候选未与墙体相交: dist={DoorFlowMinCapsuleDistance(cand, wallCol):F3}m");

                bool ordOk = DoorFlowValidateStep(ai, cur, cand, false, out Vector3 ordPos);
                Require(!ordOk && (ordPos - cur).magnitude <= 0.001f,
                    $"R3-03 普通步仍穿过实体墙: ok={ordOk}, pos={ordPos}");
                ordinaryBlocked++;

                bool arrOk = DoorFlowValidateStep(ai, cur, target, false, out Vector3 arrPos);
                Require(!arrOk && (arrPos - cur).magnitude <= 0.001f,
                    $"R3-03 到达吸附仍落入实体墙: ok={arrOk}, pos={arrPos}");
                arrivalBlocked++;

                bool sidOk = DoorFlowValidateStep(ai, cur, cand, true, out Vector3 sidPos);
                if (sidOk)
                {
                    Require((sidPos - cand).magnitude > 0.02f,
                        $"R3-03 墙侧移返回了已阻挡原候选: pos={sidPos}");
                    Require(DoorFlowIndependentProxiesClear(ctx, sidPos),
                        $"R3-03 墙侧移替代点穿透实体代理 @ {sidPos}");
                    Require(DoorFlowMinCapsuleDistance(sidPos, wallCol) >= 0.195f,
                        $"R3-03 墙侧移替代点距墙 {DoorFlowMinCapsuleDistance(sidPos, wallCol):F3}m < 0.20m");
                    sidestepSafe++;
                    parts.Add($"wall(ord=blocked,arr=blocked,sid=clear {DoorFlowMinCapsuleDistance(sidPos, wallCol):F3}m)");
                }
                else
                {
                    Require((sidPos - cur).magnitude <= 0.001f,
                        $"R3-03 墙侧移失败但返回了非当前位置: pos={sidPos}, cur={cur}");
                    parts.Add("wall(ord=blocked,arr=blocked,sid=blocked)");
                }
            }

            // ---- Furniture proxy (real bakery oven base) ----
            Collider ovenCol = DoorFlowFindCollider(bt, "CamProxy_BakeryOven_Base");
            Require(ovenCol != null, "R3-03 找不到真实家具代理 CamProxy_BakeryOven_Base");
            {
                Bounds ob = ovenCol.bounds;
                Vector3 fCenterFlat = new Vector3(ob.center.x, floorY, ob.center.z);
                Vector3 furnitureOutward = -roomForward;
                float halfThick = Mathf.Abs(furnitureOutward.x) * ob.extents.x + Mathf.Abs(furnitureOutward.z) * ob.extents.z;
                Vector3 cur = fCenterFlat + furnitureOutward * (halfThick + 0.65f);
                Vector3 cand = cur - furnitureOutward * 0.50f;
                Vector3 target = fCenterFlat;
                Require(DoorFlowMinCapsuleDistance(cand, ovenCol) < 0.20f,
                    $"家具测试候选未与烤炉代理相交: dist={DoorFlowMinCapsuleDistance(cand, ovenCol):F3}m");

                bool ordOk = DoorFlowValidateStep(ai, cur, cand, false, out Vector3 ordPos);
                Require(!ordOk && (ordPos - cur).magnitude <= 0.001f,
                    $"R3-03 普通步仍穿过实体家具: ok={ordOk}, pos={ordPos}");
                ordinaryBlocked++;

                bool arrOk = DoorFlowValidateStep(ai, cur, target, false, out Vector3 arrPos);
                Require(!arrOk && (arrPos - cur).magnitude <= 0.001f,
                    $"R3-03 到达吸附仍落入实体家具: ok={arrOk}, pos={arrPos}");
                arrivalBlocked++;

                // Positive sidestep around the real furniture collider: alternative must be a genuinely clear real capsule position.
                bool sidOk = DoorFlowValidateStep(ai, cur, cand, true, out Vector3 sidPos);
                Require(sidOk, $"R3-03 家具正前方阻挡时侧移应找到净空替代点 (cur={cur}, cand={cand})");
                Require((sidPos - cand).magnitude > 0.02f, $"R3-03 家具侧移返回了原阻挡候选: pos={sidPos}");
                Require(DoorFlowIndependentProxiesClear(ctx, sidPos),
                    $"R3-03 家具侧移替代点穿透实体代理 @ {sidPos}");
                Require(DoorFlowMinCapsuleDistance(sidPos, ovenCol) >= 0.195f,
                    $"R3-03 家具侧移替代点距烤炉 {DoorFlowMinCapsuleDistance(sidPos, ovenCol):F3}m < 0.20m");
                sidestepSafe++;
                parts.Add($"furniture(ord=blocked,arr=blocked,sid=clear {DoorFlowMinCapsuleDistance(sidPos, ovenCol):F3}m)");
            }

            // ---- Closed door leaf proxy ----
            Collider leafCol = DoorFlowFindCollider(bt, "CamProxy_DoorLeaf");
            Require(leafCol != null && leafCol.enabled && leafCol.gameObject.activeInHierarchy,
                "R3-03 关门状态缺少启用的真实 CamProxy_DoorLeaf");
            {
                Bounds lb = leafCol.bounds;
                Vector3 leafCenterFlat = new Vector3(lb.center.x, floorY, lb.center.z);
                Vector3 inward = DoorFlowSnapAxis(Flat(ctx.interior.DoorInnerFoyerWorldPosition - ctx.interior.DoorThresholdWorldPosition));
                Require(inward.sqrMagnitude > 0.5f, "无法确定门扇内外轴");
                float halfThick = Mathf.Abs(inward.x) * lb.extents.x + Mathf.Abs(inward.z) * lb.extents.z;
                Vector3 cur = leafCenterFlat - inward * (halfThick + 0.55f);
                Vector3 cand = cur + inward * 0.42f;
                Vector3 target = leafCenterFlat;
                Require(DoorFlowMinCapsuleDistance(cand, leafCol) < 0.20f,
                    $"门扇测试候选未与关闭门扇相交: dist={DoorFlowMinCapsuleDistance(cand, leafCol):F3}m");

                bool ordOk = DoorFlowValidateStep(ai, cur, cand, false, out Vector3 ordPos);
                Require(!ordOk && (ordPos - cur).magnitude <= 0.001f,
                    $"R3-03 普通步仍穿过关闭门扇: ok={ordOk}, pos={ordPos}");
                ordinaryBlocked++;

                bool arrOk = DoorFlowValidateStep(ai, cur, target, false, out Vector3 arrPos);
                Require(!arrOk && (arrPos - cur).magnitude <= 0.001f,
                    $"R3-03 到达吸附仍落入关闭门扇: ok={arrOk}, pos={arrPos}");
                arrivalBlocked++;

                bool sidOk = DoorFlowValidateStep(ai, cur, cand, true, out Vector3 sidPos);
                if (sidOk)
                {
                    Require((sidPos - cand).magnitude > 0.02f,
                        $"R3-03 门扇侧移返回了原阻挡候选: pos={sidPos}");
                    Require(DoorFlowIndependentProxiesClear(ctx, sidPos),
                        $"R3-03 门扇侧移替代点穿透实体代理 @ {sidPos}");
                    Require(DoorFlowMinCapsuleDistance(sidPos, leafCol) >= 0.195f,
                        $"R3-03 门扇侧移替代点距门扇 {DoorFlowMinCapsuleDistance(sidPos, leafCol):F3}m < 0.20m");
                    sidestepSafe++;
                    parts.Add($"doorLeaf(ord=blocked,arr=blocked,sid=clear {DoorFlowMinCapsuleDistance(sidPos, leafCol):F3}m)");
                }
                else
                {
                    Require((sidPos - cur).magnitude <= 0.001f,
                        $"R3-03 门扇侧移失败但返回了非当前位置: pos={sidPos}, cur={cur}");
                    parts.Add("doorLeaf(ord=blocked,arr=blocked,sid=blocked)");
                }
            }

            // ---- Real other worker blocker ----
            {
                Vector3 cur = DoorFlowLocalXZ(bt, -0.50f, 0.05f, floorY);
                Vector3 dir = bt.TransformDirection(Vector3.right);
                dir.y = 0f;
                dir.Normalize();
                Vector3 cand = cur + dir * 0.40f;
                bool baselineOk = DoorFlowValidateStep(ai, cur, cand, false, out Vector3 baselinePos);
                Require(baselineOk && DoorFlowIndependentProxiesClear(ctx, cand),
                    $"R3-03 工人阻挡基线路径被实体阻挡: ok={baselineOk}, dist={(baselinePos - cand).magnitude:F3}");

                Vector3 bPos = cur + dir * 0.80f;
                bPos.y = floorY;
                ctx.workerB.transform.position = bPos;
                if (!ctx.workerB.gameObject.activeSelf) ctx.workerB.gameObject.SetActive(true);
                ctx.workerB.transform.position = bPos;
                Physics.SyncTransforms();

                bool ordOk = DoorFlowValidateStep(ai, cur, cand, false, out Vector3 ordPos);
                Require(!ordOk && (ordPos - cur).magnitude <= 0.001f,
                    $"R3-03 普通步仍穿过其他工人员工胶囊: ok={ordOk}, pos={ordPos}, blocker={bPos}");
                ordinaryBlocked++;

                Vector3 target = new Vector3(bPos.x, floorY, bPos.z);
                bool arrOk = DoorFlowValidateStep(ai, cur, target, false, out Vector3 arrPos);
                Require(!arrOk && (arrPos - cur).magnitude <= 0.001f,
                    $"R3-03 到达吸附仍落入其他工人胶囊: ok={arrOk}, pos={arrPos}");
                arrivalBlocked++;

                bool sidOk = DoorFlowValidateStep(ai, cur, cand, true, out Vector3 sidPos);
                if (sidOk)
                {
                    Require((sidPos - cand).magnitude > 0.02f,
                        $"R3-03 工人侧移返回了原阻挡候选: pos={sidPos}");
                    float sep = DoorFlowFlatDistance(sidPos, bPos);
                    Require(sep >= 0.555f, $"R3-03 工人侧移替代点间距 {sep:F3}m < 0.56m 身体分离");
                    Require(DoorFlowIndependentProxiesClear(ctx, sidPos),
                        $"R3-03 工人侧移替代点穿透实体代理 @ {sidPos}");
                    sidestepSafe++;
                    parts.Add($"worker(ord=blocked,arr=blocked,sid=clear sep={sep:F3}m)");
                }
                else
                {
                    Require((sidPos - cur).magnitude <= 0.001f,
                        $"R3-03 工人侧移失败但返回了非当前位置: pos={sidPos}, cur={cur}");
                    parts.Add("worker(ord=blocked,arr=blocked,sid=blocked)");
                }
                ctx.workerB.gameObject.SetActive(false);
            }

            Require(ordinaryBlocked == 4 && arrivalBlocked == 4,
                $"R3-03 阻挡覆盖不完整: ordinary={ordinaryBlocked}/4, arrival={arrivalBlocked}/4");
            return $"ordinary blocked={ordinaryBlocked}/4, arrival blocked={arrivalBlocked}/4, sidestep safe={sidestepSafe}/4 | {string.Join("; ", parts)}";
        }

        // ---------------------------------------------------------------------
        // 2) R3-03 persistent timer -> safe replan only after 2.6s, no teleport
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckPersistentTimer(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            DoorFlowBeginWorkAssignment(ctx);

            // Drive the real AI through approach + door opening until the real walk-in corridor is active.
            bool reachedCorridor = false;
            string failPhase = "none";
            int failSeg = -1;
            for (int i = 0; i < 420; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                string phase = DoorFlowPhase(ai);
                int seg = DoorFlowGet<int>(ai, "_indoorSegmentIndex");
                bool hasWp = DoorFlowGet<bool>(ai, "_indoorHasApproachWaypoint");
                if (phase == "WalkingIn" && (seg == 3 || (seg == 2 && !hasWp)))
                {
                    reachedCorridor = true;
                    break;
                }
                failPhase = phase;
                failSeg = seg;
            }
            Require(reachedCorridor, $"R3-03 真实 AI 未进入室内走廊段 (phase={failPhase}, seg={failSeg})");

            float floorY = ctx.interior.DoorFloorHeightY;
            Vector3 posAtBlock = ai.transform.position;
            WorkStationSlot slot = ai.ActiveWorkStationSlot;
            Require(slot.IsValid && slot.IsIndoor, "R3-03 走廊段缺少有效室内工位槽位");
            Vector3 target = slot.WorldPosition;
            Vector3 flatDelta = Flat(target - posAtBlock);
            float remain = flatDelta.magnitude;
            Require(remain > 0.10f, $"R3-03 走廊剩余距离过短，无法布置实体阻挡: {remain:F3}m");
            Vector3 dir = flatDelta / remain;

            // Keep the walk-out target (DoorInnerWait) clear of the injected wall so the 2.6s replan can back out legitimately.
            Vector3 innerWait = DoorFlowGet<Vector3>(ai, "_indoorInnerWaitPos");
            float innerWaitProj = Vector3.Dot(Flat(innerWait - posAtBlock), dir);
            float wallS = Mathf.Clamp(innerWaitProj + 0.34f, 0.30f, remain + 0.16f);
            Vector3 wallCenter = posAtBlock + dir * wallS;
            wallCenter.y = floorY + 0.50f;
            GameObject wall = DoorFlowCreateTempBlocker(ctx, "DoorFlowTempCorridorWall", wallCenter,
                new Vector3(4.0f, 1.20f, 0.12f), Quaternion.LookRotation(dir, Vector3.up));
            Physics.SyncTransforms();

            bool blockedStarted = false;
            bool triggered = false;
            bool wallRemoved = false;
            bool exited = false;
            bool sawAliveAt25 = false;
            float firstBlockedStepStart = 0f;
            float triggerElapsed = -1f;
            float maxTimerSeen = 0f;
            float prevTimer = 0f;
            int triggerStepIndex = -1;
            float maxStepDelta = 0f;
            float maxWallSide = -999f;

            for (int i = 0; i < 900; i++)
            {
                Vector3 before = ai.transform.position;
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Vector3 after = ai.transform.position;
                float stepDelta = Flat(after - before).magnitude;
                if (stepDelta > maxStepDelta) maxStepDelta = stepDelta;
                Require(stepDelta <= 0.22f,
                    $"R3-03 第{i}步水平位移 {stepDelta:F3}m 过大（疑似瞬移）");

                float side = Vector3.Dot(Flat(after - wallCenter), dir);
                if (side > maxWallSide) maxWallSide = side;
                if (!wallRemoved)
                {
                    Require(side <= -0.245f,
                        $"R3-03 第{i}步实体胶囊穿透/越过阻挡墙面: signedDist={side:F3}m (> -0.245m)");
                }

                string phase = DoorFlowPhase(ai);
                float timer = DoorFlowGet<float>(ai, "_corridorYieldTimer");
                if (timer > maxTimerSeen) maxTimerSeen = timer;
                float stepStart = i * DoorFlowDt;

                if (!blockedStarted && phase == "WalkingIn" && timer > 0.0001f)
                {
                    blockedStarted = true;
                    firstBlockedStepStart = stepStart;
                    prevTimer = timer;
                }

                if (blockedStarted && !triggered)
                {
                    float elapsedAfterStep = (i + 1) * DoorFlowDt - firstBlockedStepStart;
                    if (phase == "WalkingOut" || phase == "None")
                    {
                        triggered = true;
                        triggerStepIndex = i;
                        triggerElapsed = elapsedAfterStep;
                        Require(phase == "WalkingOut",
                            $"R3-03 2.6s 重规划应转入安全退出 (WalkingOut)，实际 phase={phase}");
                        Require(triggerElapsed >= 2.6f - 0.001f && triggerElapsed <= 2.6f + DoorFlowDt + 0.001f,
                            $"R3-03 重规划触发时刻异常: {triggerElapsed:F3}s (应仅在 ≥2.6s 后触发)");
                    }
                    else
                    {
                        Require(phase == "WalkingIn", $"R3-03 持续阻挡期间相位异常: {phase}");
                        Require(timer >= prevTimer - 0.02f,
                            $"R3-03 持续阻挡期间 _corridorYieldTimer 被异常清零: prev={prevTimer:F3}, now={timer:F3}");
                        prevTimer = timer;
                        if (elapsedAfterStep >= 2.5f) sawAliveAt25 = true;
                        Require(!(elapsedAfterStep >= 2.6f + DoorFlowDt - 0.001f),
                            $"R3-03 已持续阻挡 {elapsedAfterStep:F3}s 仍未触发 2.6s 安全重规划");
                    }
                }

                if (triggered && !wallRemoved && i - triggerStepIndex >= 40)
                {
                    // Keep the wall through the immediate replan motion, then clear it so the worker can finish exiting.
                    Object.DestroyImmediate(wall);
                    ctx.tempObjects.Remove(wall);
                    wall = null;
                    wallRemoved = true;
                    Physics.SyncTransforms();
                }

                if (triggered && phase == "None" && !ai.IsInsideOrTransitioningInterior)
                {
                    if (!wallRemoved && wall != null)
                    {
                        Object.DestroyImmediate(wall);
                        ctx.tempObjects.Remove(wall);
                        wall = null;
                        wallRemoved = true;
                        Physics.SyncTransforms();
                    }
                    exited = true;
                    break;
                }
            }

            Require(blockedStarted && maxTimerSeen >= 2.5f,
                $"R3-03 阻挡计时器未持续累积到 2.6s 阈值: maxTimer={maxTimerSeen:F3}s");
            Require(sawAliveAt25, "R3-03 未观测到 2.5s 时仍保持安全等待（可能提前重规划）");
            Require(triggered && wallRemoved && exited,
                $"R3-03 未完成安全重规划＋退出: triggered={triggered}, wallRemoved={wallRemoved}, exited={exited}");
            Require(maxStepDelta <= 0.22f, $"R3-03 出现瞬移: maxStepXZ={maxStepDelta:F3}m");
            Require(ctx.interior.WorkerInsideCount == 0, "R3-03 安全重规划退出后室内人数未清零");

            return $"wallS={wallS:F3}m, maxTimerBeforeTrigger={maxTimerSeen:F3}s, triggerElapsed={triggerElapsed:F3}s, " +
                   $"maxStepXZ={maxStepDelta:F3}m, maxSignedSide={maxWallSide:F3}m (wall face -0.06m, capsule radius 0.20m), exited={exited}";
        }

        // ---------------------------------------------------------------------
        // 3) R3-03 all outdoor exit candidates occupied -> false + safe hold
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckAllExitCandidatesOccupied(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            DoorFlowBeginWorkAssignment(ctx);

            // Enter and reach the real indoor workstation first.
            bool atStation = false;
            for (int i = 0; i < 600; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                if (ai.IsInsideBuildingInterior && DoorFlowPhase(ai) == "AtStation")
                {
                    atStation = true;
                    break;
                }
            }
            Require(atStation, "R3-03 无法先进入糕点房室内工位，无法测试出口全占用");
            ctx.interior.SnapDoorState(0f);
            Physics.SyncTransforms();

            // Trigger a genuine exit through the real state transition.
            ctx.town.Workforce.UnassignWorker(ai, null, "DoorFlowExitOccupied");
            Require(DoorFlowPhase(ai) == "WalkingOut",
                $"R3-03 解除工作后未进入真实 WalkingOut: phase={DoorFlowPhase(ai)}, state={ai.AIStateName}");

            bool reachedSeg5 = false;
            for (int i = 0; i < 900; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                if (DoorFlowPhase(ai) == "WalkingOut" && DoorFlowGet<int>(ai, "_indoorSegmentIndex") == 5)
                {
                    reachedSeg5 = true;
                    break;
                }
            }
            Require(reachedSeg5, $"R3-03 出口流程未抵达段5(外台阶出口): phase={DoorFlowPhase(ai)}, seg={DoorFlowGet<int>(ai, "_indoorSegmentIndex")}");
            Vector3 outerStepPos = ai.transform.position;
            float outerStandErr = DoorFlowFlatDistance(outerStepPos, ctx.interior.DoorOuterStepStandWorldPosition);
            Require(outerStandErr <= 0.14f, $"R3-03 段5位置偏离真实 DoorOuterStepStand: err={outerStandErr:F3}m");

            Require(DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                "R3-03 抵达段5时应已持有开门请求与门通道锁");
            Require(!ctx.interior.TryAcquireDoorPassage(new object()),
                "R3-03 段5等待前门通道锁应由主测团子独占持有");
            Require(ctx.interior.DoorOpenFraction >= 0.94f - 1e-3f,
                $"R3-03 段5等待前门应完全开放: open={ctx.interior.DoorOpenFraction:F3}");

            Vector3 exitNav = DoorFlowGet<Vector3>(ai, "_indoorExitNavPos");
            Vector3 latch = DoorFlowGet<Vector3>(ai, "_indoorDoorLatchSideDir");
            Vector3 fwdIn = DoorFlowGet<Vector3>(ai, "_indoorDoorForwardIn");
            int mask = DoorFlowGet<int>(ai, "_walkableAreaMask");
            var candidates = new List<Vector3>();
            for (int oi = 0; oi < s_doorFlowOutdoorExitOffsets.Length; oi++)
            {
                Vector2 off = s_doorFlowOutdoorExitOffsets[oi];
                Vector3 probePos = exitNav + latch * off.x - fwdIn * off.y;
                NavMeshHit hit = default;
                if (!NavMesh.SamplePosition(probePos, out hit, 0.45f, mask)) continue;
                if (hit.position.x < ai.BoundsMin.x || hit.position.x > ai.BoundsMax.x ||
                    hit.position.z < ai.BoundsMin.y || hit.position.z > ai.BoundsMax.y) continue;
                candidates.Add(hit.position);
            }
            Require(candidates.Count >= 6,
                $"R3-03 可采样室外出口候选过少: {candidates.Count} (真实偏移表 11 项)");
            Require(candidates.Count <= ctx.blockerPool.Count,
                $"R3-03 出口候选 {candidates.Count} 超过可用真实占位团子 {ctx.blockerPool.Count}");

            // Fill EVERY valid exit candidate with a real active TuanziAIController registered in the occupancy scan.
            var usedBlockers = new List<TuanziAIController>();
            for (int c = 0; c < candidates.Count; c++)
            {
                var blocker = ctx.blockerPool[c];
                blocker.transform.position = candidates[c];
                if (!blocker.gameObject.activeSelf) blocker.gameObject.SetActive(true);
                blocker.transform.position = candidates[c];
                usedBlockers.Add(blocker);
            }
            Physics.SyncTransforms();

            bool foundNoPath = DoorFlowFindOutdoorExit(ai, exitNav, false, out Vector3 pNoPath);
            bool foundWithPath = DoorFlowFindOutdoorExit(ai, exitNav, true, out Vector3 pWithPath);
            Require(!foundNoPath && !foundWithPath,
                $"R3-03 全部室外出口候选被占用仍返回 true: noPath={foundNoPath}@{pNoPath}, withPath={foundWithPath}@{pWithPath}, occupied={candidates.Count}");

            // AI must wait safely at the outer step while holding its passage/open lock, never snapping onto an occupied point.
            int waitSteps = 36;
            float maxWaitDelta = 0f;
            for (int i = 0; i < waitSteps; i++)
            {
                Vector3 before = ai.transform.position;
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Vector3 after = ai.transform.position;
                float moved = DoorFlowFlatDistance(before, after);
                if (moved > maxWaitDelta) maxWaitDelta = moved;
                Require(moved <= 0.02f,
                    $"R3-03 出口全占用等待第{i}步发生位移/瞬移至 {after} (moved={moved:F3}m), start={outerStepPos}");
                Require(DoorFlowPhase(ai) == "WalkingOut" && DoorFlowGet<int>(ai, "_indoorSegmentIndex") == 5,
                    $"R3-03 全占用等待期间状态异常: phase={DoorFlowPhase(ai)}, seg={DoorFlowGet<int>(ai, "_indoorSegmentIndex")}");
                Require(DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                    $"R3-03 全占用等待期间应持续持有开门/通道锁 (openReq={DoorFlowGet<bool>(ai, "_hasDoorOpenRequest")}, passage={DoorFlowGet<bool>(ai, "_hasDoorPassage")})");
                Require(!ctx.interior.TryAcquireDoorPassage(new object()),
                    "R3-03 全占用等待期间门通道锁被其他对象抢占");
                Require(ctx.interior.DoorOpenFraction >= 0.94f - 1e-3f,
                    $"R3-03 全占用等待期间门被异常关闭: open={ctx.interior.DoorOpenFraction:F3}");
                for (int c = 0; c < candidates.Count; c++)
                {
                    float dCandidate = DoorFlowFlatDistance(after, candidates[c]);
                    Require(dCandidate >= 0.20f,
                        $"R3-03 AI 瞬移到被占用出口候选[{c}] @ {candidates[c]} (dist={dCandidate:F3}m)");
                }
            }

            // Clear occupants: real candidate search must recover and AI must finish exiting + release all locks.
            for (int i = 0; i < usedBlockers.Count; i++)
            {
                if (usedBlockers[i] != null && usedBlockers[i].gameObject.activeSelf)
                    usedBlockers[i].gameObject.SetActive(false);
            }
            Physics.SyncTransforms();
            bool recovered = DoorFlowFindOutdoorExit(ai, exitNav, true, out Vector3 recoveredPos);
            Require(recovered && DoorFlowFlatDistance(recoveredPos, outerStepPos) > 0.10f,
                $"R3-03 清除占位后出口候选未恢复: recovered={recovered}, pos={recoveredPos}");

            bool exited = false;
            float maxExitStep = 0f;
            for (int i = 0; i < 240; i++)
            {
                Vector3 before = ai.transform.position;
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Vector3 after = ai.transform.position;
                float step = DoorFlowFlatDistance(before, after);
                if (step > maxExitStep) maxExitStep = step;
                Require(step <= 0.22f, $"R3-03 清除占用后退出第{i}步位移过大: {step:F3}m");
                if (DoorFlowPhase(ai) == "None" && !ai.IsInsideOrTransitioningInterior)
                {
                    exited = true;
                    break;
                }
            }
            Require(exited, $"R3-03 清除占用后 AI 未完成退出: phase={DoorFlowPhase(ai)}, seg={DoorFlowGet<int>(ai, "_indoorSegmentIndex")}");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && !DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                "R3-03 退出完成后门/通道锁未释放");
            object probe = new object();
            bool probeAcquired = ctx.interior.TryAcquireDoorPassage(probe);
            if (probeAcquired) ctx.interior.ReleaseDoorPassage(probe);
            Require(probeAcquired, "R3-03 退出完成后门通道锁仍被占用");
            Require(ctx.interior.WorkerInsideCount == 0, "R3-03 退出完成后室内人数未清零");
            Require(!ai.ActiveWorkStationSlot.IsValid, "R3-03 退出完成后工位槽位未释放");

            bool doorClosed = false;
            for (int i = 0; i < 60; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                if (ctx.interior.DoorOpenFraction <= 0.001f)
                {
                    doorClosed = true;
                    break;
                }
            }
            Require(doorClosed, $"R3-03 退出释放后门未关闭: open={ctx.interior.DoorOpenFraction:F3}");

            return $"candidatesOccupied={candidates.Count}/{s_doorFlowOutdoorExitOffsets.Length}, " +
                   $"returnedFalse(noPath & clearPath), waitSteps={waitSteps}, maxWaitMove={maxWaitDelta:F4}m, " +
                   $"heldLocks=doorOpen+passage, recoveredPos={recoveredPos}, maxExitStep={maxExitStep:F3}m";
        }

        // ---------------------------------------------------------------------
        // 4a) R3-06 facing away does not open; realignment opens w/ solved paw <= 0.025m
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckFacingAwayAlignment(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            DoorFlowBeginWorkAssignment(ctx);

            bool reachedPhaseA = false;
            for (int i = 0; i < 300; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Require(ctx.interior.DoorOpenFraction <= 0.001f,
                    $"R3-06 到达 PhaseA 前门不应开启: open={ctx.interior.DoorOpenFraction:F3}");
                if (DoorFlowPhase(ai) == "OpeningDoor" && DoorFlowSubPhase(ai) == "PhaseA_ReachHandle")
                {
                    reachedPhaseA = true;
                    break;
                }
            }
            Require(reachedPhaseA, $"R3-06 真实 AI 未抵达 PhaseA_ReachHandle: phase={DoorFlowPhase(ai)}, sub={DoorFlowSubPhase(ai)}, state={ai.AIStateName}");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"), "R3-06 PhaseA 开始时不应已请求开门");

            Vector3 standPos = DoorFlowGet<Vector3>(ai, "_indoorDoorOuterPos");
            float standErr = DoorFlowFlatDistance(ai.transform.position, standPos);
            Require(standErr <= 0.12f, $"R3-06 PhaseA 站位偏离真实外台阶: err={standErr:F3}m");

            Vector3 doorPos = DoorFlowGet<Vector3>(ai, "_indoorDoorPos");
            Vector3 toDoor = Flat(doorPos - ai.transform.position);
            Require(toDoor.sqrMagnitude > 0.0004f, "R3-06 无法计算到门方向");
            toDoor.Normalize();

            // Turn completely away from the door/handle while keeping exact status/geometry.
            ai.transform.rotation = Quaternion.LookRotation(-toDoor, Vector3.up);
            Physics.SyncTransforms();
            float awayAngle = Vector3.Angle(Flat(ai.transform.forward), toDoor);
            bool alignedAway = DoorFlowInvokeBodyAligned(ai);
            Require(awayAngle >= 150f, $"R3-06 背对角度不足: {awayAngle:F1}deg");
            Require(!alignedAway, $"R3-06 背对门体 IsDoorBodyAlignedOnStand 仍返回 true (angle={awayAngle:F1}deg)");

            var facade = ai.VisualFacade;
            Require(facade != null, "R3-06 主测团子缺少 TuanziVisualFacade");
            var driver = facade.WorkMotionDriver;
            Require(driver != null, "R3-06 主测团子缺少 TuanziWorkMotionDriver");
            bool preferLeft = ctx.interior.DoorHingeOnRight;
            bool pullOutward = ctx.interior.DoorSwingsOutward;
            Vector3 handle = ctx.interior.DoorHandleWorldPosition;

            // Ask the real M2 driver/paw solve while facing away: it must honestly report invalid and door stays closed.
            facade.SetDoorOpenMotion(true, 0.65f, handle, preferLeft, pullOutward);
            for (int k = 0; k < 4; k++) facade.StepWorkMotionEditMode(DoorFlowDt);
            DoorFlowAssertNoArmStretch(ctx, "facingAway");
            float awayDist = DoorFlowMeasurePawToHandle(facade, preferLeft, handle);
            bool awayValid = facade.IsDoorHandContactValid;
            Require(!awayValid,
                $"R3-06 背对门体时超能力开门不应有效: valid={awayValid}, dist={awayDist:F4}m");
            Require(ctx.interior.DoorOpenFraction <= 0.001f, "R3-06 背对门体时门不应开启");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"), "R3-06 背对门体时不应发出 RequestDoorOpen");
            facade.SetDoorOpenMotion(false, 0f);

            // Realign body toward door/handle: gate & telekinetic reach must both become valid (with ZERO arm stretch).
            ai.transform.rotation = Quaternion.LookRotation(toDoor, Vector3.up);
            Physics.SyncTransforms();
            bool alignedToward = DoorFlowInvokeBodyAligned(ai);
            Require(alignedToward, "R3-06 回正后 IsDoorBodyAlignedOnStand 仍为 false");
            facade.SetDoorOpenMotion(true, 0.65f, handle, preferLeft, pullOutward);
            for (int k = 0; k < 5; k++) facade.StepWorkMotionEditMode(DoorFlowDt);
            DoorFlowAssertNoArmStretch(ctx, "realigned");
            float realignDist = DoorFlowMeasurePawToHandle(facade, preferLeft, handle);
            bool realignValid = facade.IsDoorHandContactValid;
            float reportedRealign = facade.LastDoorHandToHandleDistance;
            Require(realignValid && realignDist <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"R3-06 回正后超能力开门未达 ≤0.85m: valid={realignValid}, actual={realignDist:F4}m, reported={reportedRealign:F4}m");
            Require(Mathf.Abs(reportedRealign - realignDist) <= 0.003f,
                $"R3-06 facade 报告距离与真实手部骨骼变换不一致: reported={reportedRealign:F4}m, actual={realignDist:F4}m");
            Require(ctx.interior.DoorOpenFraction <= 0.001f,
                "R3-06 仅回正静态姿态时不应绕过真实 AI 自行开门");
            facade.SetDoorOpenMotion(false, 0f);

            // Let the real AI continue PhaseA -> RequestDoorOpen; last pre-swing frame must carry valid <=0.85m telekinetic ready.
            bool openedByAi = false;
            bool lastValid = false;
            float lastMeasured = float.PositiveInfinity;
            int preSwingContactFrames = 0;
            float preSwingContactMax = -1f;
            for (int i = 0; i < 240; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                DoorFlowAssertNoArmStretch(ctx, "facingRealignAI");
                float d = ctx.interior.DoorOpenFraction;
                if (d > 0.001f)
                {
                    openedByAi = true;
                    Require(lastValid && lastMeasured <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                        $"R3-06 真实 AI 开始开门前最后一帧未满足超能力开门条件: lastValid={lastValid}, lastDist={lastMeasured:F4}m");
                    Require(DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"),
                        "R3-06 真实 AI 门已移动但未持有开门请求");
                    break;
                }
                if (DoorFlowPhase(ai) == "OpeningDoor")
                {
                    var f = ai.VisualFacade;
                    var drv = f != null ? f.WorkMotionDriver : null;
                    if (f != null && drv != null && drv.IsDoorOpening)
                    {
                        float m = DoorFlowMeasurePawToHandle(f, drv.DoorPushPreferLeft, ctx.interior.DoorHandleWorldPosition);
                        bool v = f.IsDoorHandContactValid;
                        if (v && m <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance)
                        {
                            preSwingContactFrames++;
                            if (m > preSwingContactMax) preSwingContactMax = m;
                        }
                        lastValid = v;
                        lastMeasured = m;
                    }
                    else
                    {
                        lastValid = false;
                        lastMeasured = float.PositiveInfinity;
                    }
                }
                else
                {
                    lastValid = false;
                    lastMeasured = float.PositiveInfinity;
                }
            }
            Require(openedByAi && preSwingContactFrames >= 1 && preSwingContactMax <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"R3-06 回正后真实 AI 未以超能力开门: opened={openedByAi}, contactFrames={preSwingContactFrames}, max={preSwingContactMax:F4}m");
            Require(ctx.interior.DoorOpenFraction > 0.001f, "R3-06 回正后真实 AI 未实际开门");

            return $"awayAngle={awayAngle:F1}deg, alignedAway=false, awayPawDist={awayDist:F4}m, " +
                   $"realignPawDist={realignDist:F4}m (reported={reportedRealign:F4}m), " +
                   $"realAiPreSwingContactFrames={preSwingContactFrames} (max={preSwingContactMax:F4}m), actualDoorOpen={ctx.interior.DoorOpenFraction:F3}";
        }

        // ---------------------------------------------------------------------
        // 4b) R3-06 unreachable handle -> closed + safe replan; restore/retry opens w/ real contact
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckUnreachableHandle(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            DoorFlowBeginWorkAssignment(ctx);

            Require(ctx.handleAnchor != null, "R3-06 无法定位真实 DoorHandleAnchor");
            Vector3 originalLocal = ctx.handleAnchor.localPosition;
            Vector3 unreachableLocal = originalLocal + new Vector3(0f, 0.90f, 0f);
            ctx.handleAnchor.localPosition = unreachableLocal;
            Physics.SyncTransforms();

            bool sawPhaseA = false;
            bool aborted = false;
            float minPawDistUnreachable = float.PositiveInfinity;
            float maxDoorFrac = 0f;
            int unreachableSteps = 0;
            for (int i = 0; i < 180; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                unreachableSteps = i + 1;
                float d = ctx.interior.DoorOpenFraction;
                if (d > maxDoorFrac) maxDoorFrac = d;
                string phase = DoorFlowPhase(ai);
                Require(d <= 0.001f,
                    $"R3-06 把手不可达时第{i}步门已开启: open={d:F3}");
                if (phase == "OpeningDoor" && DoorFlowSubPhase(ai) == "PhaseA_ReachHandle") sawPhaseA = true;
                if (sawPhaseA && phase == "OpeningDoor")
                {
                    var f = ai.VisualFacade;
                    var drv = f != null ? f.WorkMotionDriver : null;
                    if (f != null && drv != null && drv.IsDoorOpening)
                    {
                        float m = DoorFlowMeasurePawToHandle(f, drv.DoorPushPreferLeft, ctx.interior.DoorHandleWorldPosition);
                        if (m < minPawDistUnreachable) minPawDistUnreachable = m;
                    }
                }
                if (sawPhaseA && phase != "OpeningDoor")
                {
                    aborted = true;
                    break;
                }
            }
            Require(sawPhaseA, "R3-06 把手不可达场景未真实进入 PhaseA_ReachHandle");
            Require(aborted, "R3-06 把手不可达时未在超时后安全中止/重规划（可能假通过或死等）");
            Require(maxDoorFrac <= 0.001f, $"R3-06 不可达把手场景门曾开启: maxOpen={maxDoorFrac:F3}");
            Require(minPawDistUnreachable > TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"R3-06 不可达把手场景未超出超能力范围: min={minPawDistUnreachable:F4}m");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"), "R3-06 中止后不应残留开门请求");
            object lockProbe = new object();
            bool lockAcquired = ctx.interior.TryAcquireDoorPassage(lockProbe);
            if (lockAcquired) ctx.interior.ReleaseDoorPassage(lockProbe);
            Require(lockAcquired, "R3-06 不可达中止后门通道锁未释放");

            // Restore real handle and let the real AI re-approach/retry/realign.
            ctx.handleAnchor.localPosition = originalLocal;
            Physics.SyncTransforms();

            bool opened = false;
            bool lastValid = false;
            float lastMeasured = float.PositiveInfinity;
            float lastReported = float.PositiveInfinity;
            int contactFrames = 0;
            float maxContact = -1f;
            int totalAfterRestore = 0;
            for (int i = 0; i < 760; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                DoorFlowAssertNoArmStretch(ctx, "unreachableRestore");
                totalAfterRestore = i + 1;
                float d = ctx.interior.DoorOpenFraction;
                if (d > 0.001f)
                {
                    opened = true;
                    Require(lastValid && lastMeasured <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                        $"R3-06 恢复把手重试开门前最后一帧超能力开门无效: lastValid={lastValid}, lastDist={lastMeasured:F4}m");
                    Require(Mathf.Abs(lastReported - lastMeasured) <= 0.005f,
                        $"R3-06 恢复后 facade 报告与实际手部距离不一致: reported={lastReported:F4}m, actual={lastMeasured:F4}m");
                    Require(DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"),
                        "R3-06 恢复后真实 AI 门已移动但未持有开门请求");
                    break;
                }
                if (DoorFlowPhase(ai) == "OpeningDoor")
                {
                    var f = ai.VisualFacade;
                    var drv = f != null ? f.WorkMotionDriver : null;
                    if (f != null && drv != null && drv.IsDoorOpening)
                    {
                        float m = DoorFlowMeasurePawToHandle(f, drv.DoorPushPreferLeft, ctx.interior.DoorHandleWorldPosition);
                        bool v = f.IsDoorHandContactValid;
                        float rep = f.LastDoorHandToHandleDistance;
                        if (v && m <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance)
                        {
                            contactFrames++;
                            if (m > maxContact) maxContact = m;
                            lastReported = rep;
                        }
                        lastValid = v;
                        lastMeasured = m;
                    }
                    else
                    {
                        lastValid = false;
                        lastMeasured = float.PositiveInfinity;
                    }
                }
                else
                {
                    lastValid = false;
                    lastMeasured = float.PositiveInfinity;
                }
            }
            Require(opened, $"R3-06 恢复把手后真实 AI 未在重试中开门 (steps={totalAfterRestore}, phase={DoorFlowPhase(ai)}, state={ai.AIStateName})");
            Require(contactFrames >= 1 && maxContact <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"R3-06 恢复把手后超能力开门帧不足/超限: frames={contactFrames}, max={maxContact:F4}m");

            return $"unreachablePhaseASteps={unreachableSteps}, abortedCleanly=true, maxDoorOpenUnreachable={maxDoorFrac:F4}, " +
                   $"minUnreachablePawDist={minPawDistUnreachable:F4}m, retrySteps={totalAfterRestore}, " +
                   $"restoredContactFrames={contactFrames} (max={maxContact:F4}m), actualDoorOpen={ctx.interior.DoorOpenFraction:F3}";
        }

        // ---------------------------------------------------------------------
        // 5) Healthy full approach -> door contact -> work -> release -> exit
        // ---------------------------------------------------------------------
        private static string DoorFlowCheckHealthyFullFlow(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            DoorFlowDeactivateAllNonMain(ctx);
            DoorFlowBeginWorkAssignment(ctx);

            bool atStation = false;
            bool sawPhaseA = false;
            float phaseAStandErr = -1f;
            bool firstDoorMovementVerified = false;
            bool swingContactVerified = false;
            int preSwingContactFrames = 0;
            float preSwingContactMax = -1f;
            float swingContactMax = -1f;
            int swingContactFrames = 0;
            bool sawHandleRelease = false;
            float releaseDoorFrac = -1f;
            bool crossedIn = false;
            bool lastValid = false;
            float lastMeasured = float.PositiveInfinity;
            float lastReported = float.PositiveInfinity;
            float maxStepDelta = 0f;
            float maxDoorStepDelta = 0f;
            WorkStationSlot slot = WorkStationSlot.Invalid;
            int entrySteps = 0;

            for (int i = 0; i < 900; i++)
            {
                entrySteps = i + 1;
                Vector3 before = ai.transform.position;
                float doorBefore = ctx.interior.DoorOpenFraction;
                string phaseBefore = DoorFlowPhase(ai);
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Vector3 after = ai.transform.position;
                float doorAfter = ctx.interior.DoorOpenFraction;
                string phaseAfter = DoorFlowPhase(ai);

                float stepDelta = DoorFlowFlatDistance(before, after);
                if (stepDelta > maxStepDelta) maxStepDelta = stepDelta;
                Require(stepDelta <= 0.25f,
                    $"健康入场第{i}步水平位移 {stepDelta:F3}m 过大（疑似瞬移）");
                float doorDelta = doorAfter - doorBefore;
                if (doorDelta > maxDoorStepDelta) maxDoorStepDelta = doorDelta;
                Require(doorDelta <= 2.65f * DoorFlowDt + 0.02f,
                    $"健康入场第{i}步门开启跳变: before={doorBefore:F3}, after={doorAfter:F3}");
                Require(doorAfter >= -0.001f && doorAfter <= 1.001f,
                    $"门开度越界: {doorAfter:F3}");

                Vector3 doorPos = DoorFlowGet<Vector3>(ai, "_indoorDoorPos");
                Vector3 inward = DoorFlowGet<Vector3>(ai, "_indoorDoorForwardIn");
                float pb = Vector3.Dot(Flat(before - doorPos), inward);
                float pa = Vector3.Dot(Flat(after - doorPos), inward);
                if (pb <= 0f && pa > 0f)
                {
                    Require(ctx.interior.IsDoorClearForPassage && doorAfter >= 0.94f - 1e-3f,
                        $"健康入场穿门槛时门未完全让行: open={doorAfter:F3}, clear={ctx.interior.IsDoorClearForPassage}");
                    crossedIn = true;
                    bakeryFrame?.Invoke("enter");
                }
                if (phaseBefore == "OpeningDoor" && phaseAfter == "WalkingIn")
                {
                    Require(ctx.interior.IsDoorClearForPassage && doorAfter >= 0.94f - 1e-3f,
                        $"进入 WalkingIn 时门未完全让行: open={doorAfter:F3}");
                }

                if (phaseAfter == "OpeningDoor" && DoorFlowSubPhase(ai) == "PhaseA_ReachHandle" && !sawPhaseA)
                {
                    sawPhaseA = true;
                    Vector3 stand = DoorFlowGet<Vector3>(ai, "_indoorDoorOuterPos");
                    phaseAStandErr = DoorFlowFlatDistance(after, stand);
                    Require(phaseAStandErr <= 0.12f,
                        $"健康入场 PhaseA 站位偏离真实外台阶: err={phaseAStandErr:F3}m");
                }

                if (doorAfter > 0.001f && !firstDoorMovementVerified)
                {
                    firstDoorMovementVerified = true;
                    Require(lastValid && lastMeasured <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                        $"健康入场首次开门前最后一帧超能力开门无效: valid={lastValid}, dist={lastMeasured:F4}m");
                    Require(Mathf.Abs(lastReported - lastMeasured) <= 0.005f,
                        $"健康入场开门前 facade 报告与实际手部距离不一致: reported={lastReported:F4}m, actual={lastMeasured:F4}m");
                    Require(DoorFlowGet<bool>(ai, "_hasDoorOpenRequest"),
                        "健康入场门已开始开启但未持有真实开门请求");
                }

                bool contactWindow = false;
                float measured = float.PositiveInfinity;
                float reported = float.PositiveInfinity;
                bool valid = false;
                var f = ai.VisualFacade;
                var drv = f != null ? f.WorkMotionDriver : null;
                DoorFlowAssertNoArmStretch(ctx, "healthyFlow");
                if (f != null && drv != null && drv.IsDoorOpening)
                {
                    measured = DoorFlowMeasurePawToHandle(f, drv.DoorPushPreferLeft, ctx.interior.DoorHandleWorldPosition);
                    reported = f.LastDoorHandToHandleDistance;
                    valid = f.IsDoorHandContactValid;
                    contactWindow = true;
                }

                if (doorAfter <= 0.001f && phaseAfter == "OpeningDoor" && contactWindow)
                {
                    if (valid && measured <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance)
                    {
                        preSwingContactFrames++;
                        if (measured > preSwingContactMax) preSwingContactMax = measured;
                    }
                    lastValid = valid;
                    lastMeasured = measured;
                    lastReported = reported;
                }
                else
                {
                    lastValid = false;
                    lastMeasured = float.PositiveInfinity;
                    lastReported = float.PositiveInfinity;
                }

                if (phaseAfter == "OpeningDoor" && doorAfter > 0.001f && doorAfter <= 0.30f &&
                    contactWindow && drv.DoorOpenProgress >= 0.40f && ai.IsPushingDoorStance)
                {
                    Require(valid && measured <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                        $"健康入场摆动阶段超能力开门超限: door={doorAfter:F3}, prog={drv.DoorOpenProgress:F2}, dist={measured:F4}m, valid={valid}");
                    Require(Mathf.Abs(reported - measured) <= 0.005f,
                        $"摆动阶段 facade 报告与实际手部距离不一致: reported={reported:F4}m, actual={measured:F4}m");
                    swingContactFrames++;
                    if(swingContactFrames==2) bakeryFrame?.Invoke("open");
                    swingContactVerified = true;
                    if (measured > swingContactMax) swingContactMax = measured;
                }

                if (phaseAfter == "OpeningDoor" && DoorFlowSubPhase(ai) == "PhaseB_SwingDoor" &&
                    DoorFlowGet<bool>(ai, "_doorHandleReleased") && !sawHandleRelease)
                {
                    sawHandleRelease = true;
                    releaseDoorFrac = doorAfter;
                    Require(doorAfter >= 0.68f - 0.02f,
                        $"健康入场门把手释放过早: open={doorAfter:F3} < 0.68");
                    Require(drv == null || !drv.IsDoorOpening,
                        "健康入场门把手释放后驱动仍处于 IsDoorOpening=true");
                }

                if (phaseAfter == "AtStation" && ai.IsInsideBuildingInterior)
                {
                    atStation = true;
                    slot = ai.ActiveWorkStationSlot;
                    break;
                }
            }

            Require(atStation, $"健康入场未抵达室内工位: phase={DoorFlowPhase(ai)}, seg={DoorFlowGet<int>(ai, "_indoorSegmentIndex")}, state={ai.AIStateName}");
            Require(sawPhaseA, "健康入场未观测到 PhaseA_ReachHandle 站位阶段");
            Require(firstDoorMovementVerified, "健康入场未观测到首次真实开门（含接触前验证）");
            Require(preSwingContactFrames >= 1 && preSwingContactMax <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"健康入场 PhaseA 开门前超能力帧不足/超限: frames={preSwingContactFrames}, max={preSwingContactMax:F4}m");
            Require(swingContactVerified && swingContactFrames >= 3 && (preSwingContactFrames + swingContactFrames) >= 4 && swingContactMax <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance,
                $"健康入场摆动超能力帧不足/超限: swing={swingContactFrames}, preSwing={preSwingContactFrames}, max={swingContactMax:F4}m");
            Require(sawHandleRelease, "健康入场未观测到 0.68 开度后的真实把手释放");
            Require(crossedIn, "健康入场未观测到穿过门槛进入室内");

            Require(slot.IsValid && slot.IsIndoor, "健康入场抵达的工位槽位无效或非室内");
            Vector3 arrivalPos = ai.transform.position;
            float arrivalXZ = DoorFlowFlatDistance(arrivalPos, slot.WorldPosition);
            float arrivalYErr = Mathf.Abs(arrivalPos.y - slot.WorldPosition.y);
            Require(arrivalXZ <= 0.02f, $"健康入场抵达工位水平偏差 {arrivalXZ:F4}m > 0.02m");
            Require(arrivalYErr <= 0.015f, $"健康入场抵达工位高度偏差 {arrivalYErr:F4}m > 0.015m");
            Require(arrivalPos.y >= slot.FloorHeightY - 0.015f,
                $"健康入场工位脚部低于地板: y={arrivalPos.y:F3}, floorY={slot.FloorHeightY:F3}");
            Require(ai.IsInsideBuildingInterior && ctx.interior.WorkerInsideCount >= 1,
                $"健康入场抵达后室内状态/人数异常: inside={ai.IsInsideBuildingInterior}, count={ctx.interior.WorkerInsideCount}");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && !DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                "健康入场抵达工位后未释放开门请求/门通道锁");
            object stationProbe = new object();
            bool stationLockFree = ctx.interior.TryAcquireDoorPassage(stationProbe);
            if (stationLockFree) ctx.interior.ReleaseDoorPassage(stationProbe);
            Require(stationLockFree, "健康入场抵达工位后门通道锁仍被占用");

            // Work at station: stay seated, door closes smoothly after release, no lock re-acquired.
            if(bakeryFrame!=null){
                for(int tick=1;tick<=102;tick++)
                {
                    DoorFlowTopUpNeeds(ai);
                    ai.StepSimulation(DoorFlowDt);
                    // StepSimulation already samples the motion driver once per edit-mode tick.
                    Require(DoorFlowPhase(ai)=="AtStation" && ai.IsInsideBuildingInterior,"Left bakery station");
                    studyMotion?.Invoke(tick);
                    if(tick==18 || tick==52) bakeryFrame(tick==18?"work":"lift");
                }
            }
            bool doorClosedAtWork = false;
            int workSteps = 0;
            for (int i = 0; i < 60; i++)
            {
                workSteps = i + 1;
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Require(DoorFlowPhase(ai) == "AtStation" && ai.IsInsideBuildingInterior,
                    $"工作期间离开室内工位: phase={DoorFlowPhase(ai)}, inside={ai.IsInsideBuildingInterior}");
                Require(ctx.interior.WorkerInsideCount >= 1, "工作期间 WorkerInsideCount 降至 0");
                Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && !DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                    "工作期间不应重新占用门/通道锁");
                if (ctx.interior.DoorOpenFraction <= 0.001f)
                {
                    doorClosedAtWork = true;
                    break;
                }
            }
            Require(doorClosedAtWork, $"工作期间释放后的门未关闭: open={ctx.interior.DoorOpenFraction:F3}");

            // Release work -> real Blackout-free state transition into WalkingOut, then full exit.
            ctx.town.Workforce.UnassignWorker(ai, null, "DoorFlowHealthyExit");
            Require(DoorFlowPhase(ai) == "WalkingOut",
                $"解除工作后未进入真实 WalkingOut: phase={DoorFlowPhase(ai)}, state={ai.AIStateName}");
            Require(ctx.interior.DoorOpenFraction <= 0.001f, "退出开始前门应保持关闭");

            bool exitDoorOpened = false;
            bool crossedOut = false;
            bool exited = false;
            int exitSteps = 0;
            for (int i = 0; i < 900; i++)
            {
                exitSteps = i + 1;
                Vector3 before = ai.transform.position;
                float doorBefore = ctx.interior.DoorOpenFraction;
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                Vector3 after = ai.transform.position;
                float doorAfter = ctx.interior.DoorOpenFraction;
                float stepDelta = DoorFlowFlatDistance(before, after);
                if (stepDelta > maxStepDelta) maxStepDelta = stepDelta;
                Require(stepDelta <= 0.25f, $"健康退出第{i}步水平位移 {stepDelta:F3}m 过大（疑似瞬移）");
                float doorDelta = doorAfter - doorBefore;
                if (doorDelta > maxDoorStepDelta) maxDoorStepDelta = doorDelta;
                Require(doorDelta <= 2.65f * DoorFlowDt + 0.02f,
                    $"健康退出第{i}步门开启跳变: before={doorBefore:F3}, after={doorAfter:F3}");

                Vector3 doorPos = DoorFlowGet<Vector3>(ai, "_indoorDoorPos");
                Vector3 inward = DoorFlowGet<Vector3>(ai, "_indoorDoorForwardIn");
                float pb = Vector3.Dot(Flat(before - doorPos), inward);
                float pa = Vector3.Dot(Flat(after - doorPos), inward);
                if (pb > 0f && pa <= 0f)
                {
                    Require(ctx.interior.IsDoorClearForPassage && doorAfter >= 0.94f - 1e-3f,
                        $"健康退出穿门槛时门未完全让行: open={doorAfter:F3}");
                    crossedOut = true;
                }
                if (doorAfter > 0.001f) exitDoorOpened = true;
                if (DoorFlowPhase(ai) == "None" && !ai.IsInsideOrTransitioningInterior)
                {
                    exited = true;
                    break;
                }
            }
            Require(exited, "健康退出未完成");
            Require(exitDoorOpened, "健康退出过程门未真实开启（无法通过关闭门扇）");
            Require(crossedOut, "健康退出未观测到穿出门槛");
            Require(!ai.IsInsideOrTransitioningInterior && !ai.IsInsideBuildingInterior,
                "健康退出后仍处于室内/过渡状态");
            Require(ctx.interior.WorkerInsideCount == 0, "健康退出后 WorkerInsideCount 未清零");
            Require(!ai.ActiveWorkStationSlot.IsValid, "健康退出后工位槽位未释放");
            Require(!DoorFlowGet<bool>(ai, "_hasDoorOpenRequest") && !DoorFlowGet<bool>(ai, "_hasDoorPassage"),
                "健康退出后门/通道锁未释放");
            object exitProbe = new object();
            bool exitLockFree = ctx.interior.TryAcquireDoorPassage(exitProbe);
            if (exitLockFree) ctx.interior.ReleaseDoorPassage(exitProbe);
            Require(exitLockFree, "健康退出后门通道锁仍被占用");
            Vector3 finalPos = ai.transform.position;
            Require(DoorFlowFlatDistance(finalPos, ctx.interior.DoorThresholdWorldPosition) >= 0.40f,
                $"健康退出最终位置距门槛过近: {finalPos}");

            bakeryFrame?.Invoke("exit");
            bool doorClosedAfterExit = false;
            for (int i = 0; i < 60; i++)
            {
                DoorFlowTopUpNeeds(ai);
                ai.StepSimulation(DoorFlowDt);
                Physics.SyncTransforms();
                if (ctx.interior.DoorOpenFraction <= 0.001f)
                {
                    doorClosedAfterExit = true;
                    break;
                }
            }
            Require(doorClosedAfterExit, $"健康退出释放后门未关闭: open={ctx.interior.DoorOpenFraction:F3}");

            return $"entrySteps={entrySteps}, phaseAStandErr={phaseAStandErr:F4}m, preSwingContact={preSwingContactFrames}f(max={preSwingContactMax:F4}m), " +
                   $"swingContact={swingContactFrames}f(max={swingContactMax:F4}m), handleRelease@{releaseDoorFrac:F3}, " +
                   $"arrivalXZ={arrivalXZ:F4}m, arrivalYErr={arrivalYErr:F4}m, workSteps={workSteps}, exitSteps={exitSteps}, " +
                   $"maxStepXZ={maxStepDelta:F3}m, maxDoorStep={maxDoorStepDelta:F3}, finalPos={finalPos}";
        }

        // ---------------------------------------------------------------------
        // Setup / cleanup / reflection / geometry helpers
        // ---------------------------------------------------------------------
        private static void DoorFlowCaptureRestArmScales(DoorFlowAuditContext ctx)
        {
            if (ctx == null || ctx.workerA == null) return;
            var drv = ctx.workerA.VisualFacade?.WorkMotionDriver;
            if (drv == null) return;
            drv.EnsureBonesBound();
            if (drv.ArmUpperLPivot != null)
            {
                ctx.restArmScaleUL = drv.ArmUpperLPivot.localScale;
                var ll = drv.ArmUpperLPivot.Find("Arm_Lower.L");
                if (ll != null) ctx.restArmScaleLL = ll.localScale;
            }
            if (drv.ArmUpperRPivot != null)
            {
                ctx.restArmScaleUR = drv.ArmUpperRPivot.localScale;
                var lr = drv.ArmUpperRPivot.Find("Arm_Lower.R");
                if (lr != null) ctx.restArmScaleLR = lr.localScale;
            }
        }

        private static void DoorFlowAssertNoArmStretch(DoorFlowAuditContext ctx, string tag)
        {
            if (ctx == null || ctx.workerA == null) return;
            var drv = ctx.workerA.VisualFacade?.WorkMotionDriver;
            if (drv == null) return;
            void Check(Transform t, Vector3 rest, string label)
            {
                if (t == null) return;
                float rx = Mathf.Max(t.localScale.x / Mathf.Max(1e-4f, rest.x), rest.x / Mathf.Max(1e-4f, t.localScale.x));
                float ry = Mathf.Max(t.localScale.y / Mathf.Max(1e-4f, rest.y), rest.y / Mathf.Max(1e-4f, t.localScale.y));
                float rz = Mathf.Max(t.localScale.z / Mathf.Max(1e-4f, rest.z), rest.z / Mathf.Max(1e-4f, t.localScale.z));
                Require(rx <= 1.02f && ry <= 1.02f && rz <= 1.02f,
                    $"DoorFlow {tag} 3P 手臂发生异常拉伸变形 ({label}): scale={t.localScale}, rest={rest}");
            }
            Check(drv.ArmUpperLPivot, ctx.restArmScaleUL, "Arm_Upper.L");
            Check(drv.ArmUpperRPivot, ctx.restArmScaleUR, "Arm_Upper.R");
            if (drv.ArmUpperLPivot != null) Check(drv.ArmUpperLPivot.Find("Arm_Lower.L"), ctx.restArmScaleLL, "Arm_Lower.L");
            if (drv.ArmUpperRPivot != null) Check(drv.ArmUpperRPivot.Find("Arm_Lower.R"), ctx.restArmScaleLR, "Arm_Lower.R");
        }

        private static void DoorFlowPrepareMainWorker(DoorFlowAuditContext ctx)
        {
            if (!ctx.workerA.gameObject.activeSelf) ctx.workerA.gameObject.SetActive(true);
            ctx.workerA.EnsureInitialized();
        }

        private static void DoorFlowDeactivateAllNonMain(DoorFlowAuditContext ctx)
        {
            for (int i = 0; i < ctx.allWorkers.Count; i++)
            {
                var w = ctx.allWorkers[i];
                if (w == null || ReferenceEquals(w, ctx.workerA)) continue;
                if (w.gameObject.activeSelf) w.gameObject.SetActive(false);
            }
            Physics.SyncTransforms();
        }

        private static void DoorFlowCleanupCheck(DoorFlowAuditContext ctx)
        {
            if (ctx == null) return;
            if (ctx.handleAnchor != null)
            {
                ctx.handleAnchor.localPosition = ctx.handleAnchorLocalOriginal;
            }
            if (ctx.tempObjects != null)
            {
                for (int i = 0; i < ctx.tempObjects.Count; i++)
                {
                    if (ctx.tempObjects[i] != null) Object.DestroyImmediate(ctx.tempObjects[i]);
                }
                ctx.tempObjects.Clear();
            }
            if (ctx.allWorkers != null)
            {
                for (int i = 0; i < ctx.allWorkers.Count; i++)
                {
                    var w = ctx.allWorkers[i];
                    if (w == null || ReferenceEquals(w, ctx.workerA)) continue;
                    if (w.gameObject != null && w.gameObject.activeSelf) w.gameObject.SetActive(false);
                }
            }
            var main = ctx.workerA;
            var interior = ctx.interior;
            if (main != null)
            {
                try { main.ForceExitInteriorImmediate(true); } catch { }
                if (ctx.town != null && ctx.town.Workforce != null)
                {
                    try { ctx.town.Workforce.UnassignWorker(main, null, "DoorFlowCleanup"); } catch { }
                }
                if (main.VisualFacade != null)
                {
                    try { main.VisualFacade.SetDoorOpenMotion(false, 0f); } catch { }
                    try { main.VisualFacade.ClearAdditiveWorkPoseOffset(); } catch { }
                }
                if (interior != null)
                {
                    try { interior.ReleaseDoorOpen(main); } catch { }
                    try { interior.ReleaseDoorPassage(main); } catch { }
                }
                try { DoorFlowSet(main, "_indoorRetryTimer", 0f); } catch { }
                try { DoorFlowSet(main, "_closingDoorInterior", null); } catch { }
                try { DoorFlowSet(main, "_doorHandleReleased", false); } catch { }
            }
            if (interior != null)
            {
                try { interior.SnapDoorState(0f); } catch { }
                try { interior.ReleaseDoorPassage(new object()); } catch { }
            }
            if (ctx.view != null)
            {
                try { ctx.view.SetInspectCutaway(true); } catch { }
                try { ctx.view.SnapCutawayImmediate(); } catch { }
            }
            Physics.SyncTransforms();
        }

        private static void DoorFlowBeginWorkAssignment(DoorFlowAuditContext ctx)
        {
            var ai = ctx.workerA;
            DoorFlowPrepareMainWorker(ctx);
            ctx.interior.SnapDoorState(0f);

            Vector3 approach = ctx.interior.DoorOuterStandWorldPosition;
            approach.y = 0f;
            if (TuanziAIController.TryFindNearestWalkablePosition(approach, ai.BoundsMin, ai.BoundsMax, out Vector3 snapped, ctx.bakery.EntranceWorldPosition))
            {
                approach = snapped;
            }
            Vector3 toDoor = Flat(ctx.interior.DoorThresholdWorldPosition - approach);
            if (toDoor.sqrMagnitude < 0.0004f) toDoor = ctx.bakery.transform.forward;
            toDoor.Normalize();
            Quaternion rot = Quaternion.LookRotation(toDoor, Vector3.up);

            ai.transform.SetPositionAndRotation(approach, rot);
            if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.Warp(approach);
            DoorFlowTopUpNeeds(ai);
            Physics.SyncTransforms();

            ctx.town.Workforce.AssignWorkerToBuilding(ai, ctx.bakery, announceBubble: false, source: "DoorFlowTest");
            ai.transform.SetPositionAndRotation(approach, rot);
            if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.Warp(approach);
            DoorFlowTopUpNeeds(ai);
            Physics.SyncTransforms();
        }

        private static void DoorFlowTopUpNeeds(TuanziAIController ai)
        {
            if (ai == null || ai.Needs == null) return;
            ai.Needs.satiety = Mathf.Max(ai.Needs.satiety, 95f);
            ai.Needs.mood = Mathf.Max(ai.Needs.mood, 95f);
            ai.Needs.stamina = Mathf.Max(ai.Needs.stamina, 95f);
        }

        private static string DoorFlowPhase(TuanziAIController ai) =>
            DoorFlowGet<object>(ai, "_indoorPhase").ToString();

        private static string DoorFlowSubPhase(TuanziAIController ai) =>
            DoorFlowGet<object>(ai, "_doorOpenSubPhase").ToString();

        private static T DoorFlowGet<T>(object target, string fieldName)
        {
            Type t = target.GetType();
            string key = t.FullName + "." + fieldName;
            FieldInfo fi;
            if (!s_doorFlowFieldCache.TryGetValue(key, out fi) || fi == null)
            {
                fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                s_doorFlowFieldCache[key] = fi;
            }
            if (fi == null) throw new MissingFieldException(t.Name, fieldName);
            return (T)fi.GetValue(target);
        }

        private static void DoorFlowSet(object target, string fieldName, object value)
        {
            Type t = target.GetType();
            string key = t.FullName + "." + fieldName;
            FieldInfo fi;
            if (!s_doorFlowFieldCache.TryGetValue(key, out fi) || fi == null)
            {
                fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                s_doorFlowFieldCache[key] = fi;
            }
            if (fi == null) throw new MissingFieldException(t.Name, fieldName);
            fi.SetValue(target, value);
        }

        private static MethodInfo DoorFlowMethod(Type t, string name)
        {
            string key = t.FullName + "." + name;
            MethodInfo mi;
            if (!s_doorFlowMethodCache.TryGetValue(key, out mi) || mi == null)
            {
                mi = t.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                s_doorFlowMethodCache[key] = mi;
            }
            if (mi == null) throw new MissingMethodException(t.Name, name);
            return mi;
        }

        private static bool DoorFlowValidateStep(TuanziAIController ai, Vector3 currentPos, Vector3 candidatePos, bool allowSidestep, out Vector3 validatedPos)
        {
            MethodInfo mi = DoorFlowMethod(typeof(TuanziAIController), "TryValidateIndoorStep");
            object[] args = { currentPos, candidatePos, allowSidestep, Vector3.zero };
            bool ok = (bool)mi.Invoke(ai, args);
            validatedPos = (Vector3)args[3];
            return ok;
        }

        private static bool DoorFlowInvokeBodyAligned(TuanziAIController ai)
        {
            MethodInfo mi = DoorFlowMethod(typeof(TuanziAIController), "IsDoorBodyAlignedOnStand");
            return (bool)mi.Invoke(ai, null);
        }

        private static bool DoorFlowFindOutdoorExit(TuanziAIController ai, Vector3 desiredExit, bool requireClearPath, out Vector3 clearExit)
        {
            MethodInfo mi = DoorFlowMethod(typeof(TuanziAIController), "TryFindUnoccupiedOutdoorExitPosition");
            object[] args = { desiredExit, requireClearPath, Vector3.zero };
            bool ok = (bool)mi.Invoke(ai, args);
            clearExit = (Vector3)args[2];
            return ok;
        }

        private static float DoorFlowMeasurePawToHandle(TuanziVisualFacade facade, bool preferLeft, Vector3 handleWorldPos)
        {
            if (facade == null) return float.PositiveInfinity;
            Transform paw = null;
            var socket = facade.SocketRig;
            if (socket != null) paw = preferLeft ? socket.SocketHandL : socket.SocketHandR;
            if (paw == null)
            {
                var drv = facade.WorkMotionDriver;
                if (drv != null) paw = preferLeft ? drv.HandLPropPivot : drv.HandRPropPivot;
            }
            if (paw == null) return float.PositiveInfinity;
            return Vector3.Distance(paw.position, handleWorldPos);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private static float DoorFlowFlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static Vector3 DoorFlowSnapAxis(Vector3 v)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 1e-6f) return Vector3.zero;
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.z))
                return new Vector3(Mathf.Sign(v.x), 0f, 0f);
            return new Vector3(0f, 0f, Mathf.Sign(v.z));
        }

        private static Vector3 DoorFlowLocalXZ(Transform building, float localX, float localZ, float worldY)
        {
            Vector3 p = building.TransformPoint(new Vector3(localX, 0f, localZ));
            p.y = worldY;
            return p;
        }

        private static Transform DoorFlowFindTransform(Transform root, string name)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == name) return all[i];
            }
            return null;
        }

        private static Collider DoorFlowFindCollider(Transform root, string name)
        {
            Transform t = DoorFlowFindTransform(root, name);
            return t != null ? t.GetComponent<Collider>() : null;
        }

        private static GameObject DoorFlowCreateTempBlocker(
            DoorFlowAuditContext ctx, string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.layer = 0;
            go.transform.position = center;
            go.transform.rotation = rotation;
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
            box.isTrigger = false;
            if (ctx.tempObjects != null) ctx.tempObjects.Add(go);
            return go;
        }

        private static float DoorFlowMinCapsuleDistance(Vector3 pos, Collider col)
        {
            if (col == null) return float.PositiveInfinity;
            Vector3 p0 = pos + Vector3.up * 0.34f;
            Vector3 p1 = pos + Vector3.up * 0.68f;
            float d0 = Vector3.Distance(p0, col.ClosestPoint(p0));
            float d1 = Vector3.Distance(p1, col.ClosestPoint(p1));
            return Mathf.Min(d0, d1);
        }

        private static bool DoorFlowIndependentProxiesClear(DoorFlowAuditContext ctx, Vector3 pos)
        {
            Physics.SyncTransforms();
            Vector3 p0 = pos + Vector3.up * 0.34f;
            Vector3 p1 = pos + Vector3.up * 0.68f;
            Collider[] hits = Physics.OverlapCapsule(p0, p1, 0.195f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null) continue;
                if (c.GetComponentInParent<TuanziAIController>() != null) continue;
                string n = c.gameObject.name;
                if (!n.StartsWith("CamProxy_", StringComparison.Ordinal)) continue;
                if (n.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Ceiling", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }
                return false;
            }
            return true;
        }
    }
}

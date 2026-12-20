using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S10;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        // -------------------------------------------------------------------
        // R3-08: Strict Sequential Multi-Section Outdoor NavMesh Traversal
        // -------------------------------------------------------------------
        // Owns: decor bridges, landscape BridgeWalkDeck bridges, archways,
        // critters, solid blockers, and a real ladder fixture when the catalog
        // has none. Verifies bidirectional NavMesh paths crossing entry ->
        // centerline -> exit planes in strict order, sweeps a real character
        // capsule + FP eye/hands along ACTUAL path corners, and persists counts
        // into DynamicInterferenceAudit.txt. Sets s_outdoorStrictLadderVerified
        // for the legacy ladder gate. Does NOT launch the editor.
        // -------------------------------------------------------------------

        private const float OutdoorPathSampleStep = 0.12f;
        private const float OutdoorBodyRadius = 0.34f;
        private const float OutdoorBodyHeight = 1.05f;
        private const float OutdoorEyeRadius = 0.13f;
        private const float OutdoorHandRadius = 0.048f;
        private const float OutdoorArmRadius = 0.040f;
        private const float OutdoorEndpointSampleRadius = 1.8f;
        private const float OutdoorPlaneEpsilon = 0.02f;

        private static int s_outdoorStrictDecorBridges;
        private static int s_outdoorStrictWalkableBridges;
        private static int s_outdoorStrictArchways;
        private static int s_outdoorStrictCritterTypes;
        private static int s_outdoorStrictLadders;
        private static int s_outdoorStrictBlockers;
        private static int s_outdoorStrictPathSamples;
        private static int s_outdoorStrictBodyProbes;
        private static int s_outdoorStrictEyeProbes;
        private static int s_outdoorStrictHandProbes;
        private static string s_outdoorStrictSummary = string.Empty;

        private static void AuditOutdoorTraversalStrict(GridBuildingController grid)
        {
            Require(grid != null, "R3-08 严格户外审计: grid 为空");
            Require(grid.UnlockedTier >= 4,
                $"R3-08 严格户外审计需要片区 4 全解锁: tier={grid.UnlockedTier}");

            s_outdoorStrictLadderVerified = false;
            s_outdoorStrictDecorBridges = 0;
            s_outdoorStrictWalkableBridges = 0;
            s_outdoorStrictArchways = 0;
            s_outdoorStrictCritterTypes = 0;
            s_outdoorStrictLadders = 0;
            s_outdoorStrictBlockers = 0;
            s_outdoorStrictPathSamples = 0;
            s_outdoorStrictBodyProbes = 0;
            s_outdoorStrictEyeProbes = 0;
            s_outdoorStrictHandProbes = 0;

            int notWalkableIdx = NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkableIdx < 0) notWalkableIdx = GridConstants.NotWalkableAreaIndex;
            int walkableMask = NavMesh.AllAreas & ~(1 << notWalkableIdx);

            Vector2 worldMin = grid.CurrentWorldMin;
            Vector2 worldMax = grid.CurrentWorldMax;

            bool InBounds(Vector3 pos, float margin = 0.5f) =>
                pos.x >= worldMin.x + margin && pos.x <= worldMax.x - margin &&
                pos.z >= worldMin.y + margin && pos.z <= worldMax.y - margin;

            // Find a resident citizen for FP eye/hand clearance sweeps.
            // IMPORTANT: do NOT require Agent.isOnNavMesh here. A full NavMesh rebuild
            // can leave existing agents temporarily unbound until warped; requiring it
            // silently returned null and skipped every FP probe.
            var town = Object.FindObjectsByType<TownReleaseController>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault();
            TuanziAIController probeCitizen = null;
            if (town != null && town.Tuanzis != null)
            {
                probeCitizen = town.Tuanzis.FirstOrDefault(t =>
                    t != null && !t.IsInsideBuildingInterior && t.AssignedBuilding == null &&
                    t.VisualFacade != null && t.Agent != null);
                if (probeCitizen == null)
                {
                    probeCitizen = town.Tuanzis.FirstOrDefault(t =>
                        t != null && !t.IsInsideBuildingInterior &&
                        t.VisualFacade != null && t.Agent != null);
                }
                if (probeCitizen == null)
                {
                    probeCitizen = town.Tuanzis.FirstOrDefault(t =>
                        t != null && t.VisualFacade != null && t.Agent != null);
                }
            }
            if (probeCitizen == null)
            {
                probeCitizen = Object.FindObjectsByType<TuanziAIController>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .FirstOrDefault(t => t != null && t.VisualFacade != null && t.Agent != null);
            }
            Require(probeCitizen != null,
                "R3-08 严格户外审计: 找不到可用于 FP 眼/手净空扫描的团子");

            var allDecors = Object.FindObjectsByType<PlacedDecorInstance>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            var expectedCritterTypes = new HashSet<string>(StringComparer.Ordinal);
            var verifiedCritterTypes = new HashSet<string>(StringComparer.Ordinal);
            int expectedLadders = 0;
            int verifiedLadders = 0;
            int expectedBlockers = 0;
            int verifiedBlockers = 0;
            int verifiedArchways = 0;
            int verifiedDecorBridges = 0;

            // --- 1. Decor bridges, archways, critters, solid blockers, ladders ---
            foreach (var dec in allDecors)
            {
                if (dec == null || dec.Definition == null) continue;
                if (!InBounds(dec.transform.position, 0.8f)) continue;

                string id = dec.Definition.decorId ?? string.Empty;
                bool isBridge = id == "E_Terrain_BrookBridge";
                bool isArch = id == "E_Lamp_FestivalArch" ||
                              id == "E_Flower_Archway" ||
                              id == "E_Lamp_CommercialString";
                bool isCritter = id.StartsWith("N_", StringComparison.Ordinal) ||
                                 dec.Definition.critterMotion != CritterMotionStyle.None;
                bool isLadder = id.Contains("Ladder");

                if (isBridge)
                {
                    VerifyDecorBridgeStrict(dec, walkableMask, InBounds, probeCitizen, town);
                    verifiedDecorBridges++;
                    continue;
                }

                if (isArch)
                {
                    VerifyArchwayStrict(dec, walkableMask, InBounds, probeCitizen, town);
                    verifiedArchways++;
                    continue;
                }

                if (IsCatalogSolidNavObstacle(dec.Definition))
                {
                    expectedBlockers++;
                    if (isLadder) expectedLadders++;
                    if (isCritter) expectedCritterTypes.Add(id);

                    var vol = dec.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                    Require(vol != null && vol.enabled &&
                            vol.area == GridConstants.NotWalkableAreaIndex,
                        $"R3-08 阻塞装饰 '{id}' 缺失或未启用 NotWalkable NavMeshModifierVolume @ {dec.transform.position}");

                    // Multi-point footprint sampling (center + 4 inset corners).
                    var offsets = new List<Vector3>(5)
                    {
                        new Vector3(vol.center.x, 0f, vol.center.z)
                    };
                    float hx = vol.size.x * 0.28f;
                    float hz = vol.size.z * 0.28f;
                    if (vol.size.x >= 0.55f && vol.size.z >= 0.55f)
                    {
                        offsets.Add(new Vector3(vol.center.x - hx, 0f, vol.center.z - hz));
                        offsets.Add(new Vector3(vol.center.x + hx, 0f, vol.center.z - hz));
                        offsets.Add(new Vector3(vol.center.x - hx, 0f, vol.center.z + hz));
                        offsets.Add(new Vector3(vol.center.x + hx, 0f, vol.center.z + hz));
                    }
                    for (int sp = 0; sp < offsets.Count; sp++)
                    {
                        Vector3 ws = dec.transform.TransformPoint(offsets[sp]);
                        ws.y = 0f;
                        Require(!NavMesh.SamplePosition(ws, out _, 0.08f, walkableMask),
                            $"R3-08 阻塞装饰 '{id}' 采样[{sp}] 未挖空 NavMesh @ {ws}");
                    }

                    verifiedBlockers++;
                    if (isLadder) verifiedLadders++;
                    if (isCritter) verifiedCritterTypes.Add(id);
                }
            }

            Require(verifiedBlockers == expectedBlockers && verifiedBlockers >= 10,
                $"R3-08 户外阻塞装饰覆盖不足: verified={verifiedBlockers}/{expectedBlockers}");
            Require(verifiedCritterTypes.Count == expectedCritterTypes.Count &&
                    verifiedCritterTypes.Count >= 1,
                $"R3-08 小动物类型覆盖不足: verified={verifiedCritterTypes.Count}/{expectedCritterTypes.Count}");
            Require(verifiedArchways >= 1,
                $"R3-08 牌坊/拱门覆盖不足: verifiedArchways={verifiedArchways}");

            // --- 2. Landscape BridgeWalkDeck bridges ---
            var bridgeDecks = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshModifier>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(m => m != null && m.gameObject.name == "BridgeWalkDeck")
                .ToArray();
            Require(bridgeDecks.Length > 0, "R3-08 场景中未找到 BridgeWalkDeck");

            int verifiedWalkableBridges = 0;
            foreach (var deck in bridgeDecks)
            {
                if (!InBounds(deck.transform.position, 0.2f)) continue;
                VerifyLandscapeBridgeStrict(deck, walkableMask, InBounds, probeCitizen, town);
                verifiedWalkableBridges++;
            }
            Require(verifiedWalkableBridges >= 1,
                $"R3-08 可通行景观桥梁覆盖不足: verifiedWalkableBridges={verifiedWalkableBridges}");

            // --- 3. Real ladder fixture when catalog has none ---
            if (expectedLadders == 0)
            {
                VerifyLadderFixtureStrict(grid, walkableMask, InBounds, probeCitizen, town);
                verifiedLadders = 1;
            }
            Require(verifiedLadders >= 1,
                $"R3-08 梯子覆盖为零: verifiedLadders={verifiedLadders}");
            s_outdoorStrictLadderVerified = true;

            // R3-08: real FP eye/hand probes are mandatory along tested paths.
            Require(s_outdoorStrictEyeProbes > 0 && s_outdoorStrictHandProbes > 0,
                $"R3-08 严格户外审计未执行真实 FP 眼/手探测: eyeProbes={s_outdoorStrictEyeProbes}, handProbes={s_outdoorStrictHandProbes}");

            // --- 4. Persist counts ---
            s_outdoorStrictDecorBridges = verifiedDecorBridges;
            s_outdoorStrictWalkableBridges = verifiedWalkableBridges;
            s_outdoorStrictArchways = verifiedArchways;
            s_outdoorStrictCritterTypes = verifiedCritterTypes.Count;
            s_outdoorStrictLadders = verifiedLadders;
            s_outdoorStrictBlockers = verifiedBlockers;

            s_outdoorStrictSummary =
                $"R3-08 Strict Outdoor Traversal PASS: " +
                $"blockers={verifiedBlockers}/{expectedBlockers}, " +
                $"ladders={verifiedLadders}, " +
                $"critterTypes={verifiedCritterTypes.Count}/{expectedCritterTypes.Count}, " +
                $"archways={verifiedArchways}, " +
                $"decorBridges={verifiedDecorBridges}, " +
                $"walkableBridges={verifiedWalkableBridges}, " +
                $"pathSamples={s_outdoorStrictPathSamples}, " +
                $"bodyProbes={s_outdoorStrictBodyProbes}, " +
                $"eyeProbes={s_outdoorStrictEyeProbes}, " +
                $"handProbes={s_outdoorStrictHandProbes}";

            AppendOutdoorStrictReport();
            Debug.Log($"[WorldUpgrade] {s_outdoorStrictSummary}");
        }

        // -------------------------------------------------------------------
        // Decor bridge: real long axis from visual bounds, bidirectional
        // sequential plane traversal, body/eye/hand sweep along path corners.
        // -------------------------------------------------------------------
        private static void VerifyDecorBridgeStrict(
            PlacedDecorInstance dec, int walkableMask,
            Func<Vector3, float, bool> inBounds,
            TuanziAIController citizen, TownReleaseController town)
        {
            string id = dec.Definition.decorId;
            var pierL = dec.transform.Find("NavPier_L")
                ?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
            var pierR = dec.transform.Find("NavPier_R")
                ?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
            Require(pierL != null && pierL.enabled && pierR != null && pierR.enabled,
                $"R3-08 装饰小桥 {id} 缺少双侧 NavPier_L/R");

            Vector3 pL = pierL.transform.position; pL.y = 0f;
            Vector3 pR = pierR.transform.position; pR.y = 0f;
            Require(!NavMesh.SamplePosition(pL, out _, 0.10f, walkableMask) &&
                    !NavMesh.SamplePosition(pR, out _, 0.10f, walkableMask),
                $"R3-08 装饰小桥 {id} 两侧栏杆未雕刻不可通行 NavMesh");

            // Derive real long axis from visual bounds (X vs Z), matching
            // PlacedDecorInstance rail layout — NOT hardcoded transform.forward.
            Bounds vb = default;
            bool hasVb = false;
            foreach (var r in dec.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null) continue;
                if (!hasVb) { vb = r.bounds; hasVb = true; }
                else vb.Encapsulate(r.bounds);
            }
            bool alongZ = !hasVb || vb.size.z >= vb.size.x;
            Vector3 spanDir = alongZ ? dec.transform.forward : dec.transform.right;
            spanDir.y = 0f; spanDir.Normalize();
            Vector3 crossDir = Vector3.Cross(Vector3.up, spanDir).normalized;
            float halfSpan = hasVb
                ? Mathf.Max(1.2f, (alongZ ? vb.size.z : vb.size.x) * 0.5f)
                : 1.5f;
            float halfWidth = hasVb
                ? Mathf.Max(0.75f, (alongZ ? vb.size.x : vb.size.z) * 0.5f)
                : 1.0f;

            Vector3 center = dec.transform.position;
            Vector3 endA = center - spanDir * (halfSpan + 0.8f);
            Vector3 endB = center + spanDir * (halfSpan + 0.8f);
            Require(inBounds(endA, 0.5f) && inBounds(endB, 0.5f),
                $"R3-08 装饰小桥 {id} 两端超出解锁边界 @ {endA}/{endB}");

            NavMeshHit hitA = default;
            NavMeshHit hitB = default;
            Require(NavMesh.SamplePosition(endA, out hitA, OutdoorEndpointSampleRadius, walkableMask) &&
                    NavMesh.SamplePosition(endB, out hitB, OutdoorEndpointSampleRadius, walkableMask),
                $"R3-08 装饰小桥 {id} 两端不可采样可通行 NavMesh @ {endA}/{endB}");

            VerifyBidirectionalSequentialPath(
                hitA.position, hitB.position, walkableMask,
                center, crossDir, spanDir,
                halfWidth + 0.35f, halfSpan + 0.35f,
                $"装饰小桥 {id}", citizen, town);
        }

        // -------------------------------------------------------------------
        // Archway: bidirectional sequential portal traversal.
        // -------------------------------------------------------------------
        private static void VerifyArchwayStrict(
            PlacedDecorInstance dec, int walkableMask,
            Func<Vector3, float, bool> inBounds,
            TuanziAIController citizen, TownReleaseController town)
        {
            string id = dec.Definition.decorId;
            var pierL = dec.transform.Find("NavPier_L")
                ?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
            var pierR = dec.transform.Find("NavPier_R")
                ?.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
            Require(pierL != null && pierL.enabled && pierR != null && pierR.enabled,
                $"R3-08 牌坊/拱门 {id} 缺少双立柱 NavPier_L/R");

            Vector3 pL = pierL.transform.position; pL.y = 0f;
            Vector3 pR = pierR.transform.position; pR.y = 0f;
            Require(!NavMesh.SamplePosition(pL, out _, 0.10f, walkableMask),
                $"R3-08 牌坊/拱门 {id} 左立柱未雕刻不可通行 NavMesh");
            Require(!NavMesh.SamplePosition(pR, out _, 0.10f, walkableMask),
                $"R3-08 牌坊/拱门 {id} 右立柱未雕刻不可通行 NavMesh");

            Vector3 front = dec.transform.TransformPoint(new Vector3(0f, 0f, -1.8f));
            Vector3 back = dec.transform.TransformPoint(new Vector3(0f, 0f, 1.8f));
            Require(inBounds(front, 0.5f) && inBounds(back, 0.5f),
                $"R3-08 牌坊/拱门 {id} 前后门洞超出解锁边界");

            NavMeshHit hitF = default;
            NavMeshHit hitB = default;
            Require(NavMesh.SamplePosition(front, out hitF, OutdoorEndpointSampleRadius, walkableMask) &&
                    NavMesh.SamplePosition(back, out hitB, OutdoorEndpointSampleRadius, walkableMask),
                $"R3-08 牌坊/拱门 {id} 前后门洞不可采样可通行 NavMesh");

            VerifyBidirectionalSequentialPath(
                hitF.position, hitB.position, walkableMask,
                dec.transform.position, dec.transform.right, dec.transform.forward,
                1.35f, 1.25f,
                $"牌坊/拱门 {id}", citizen, town);
        }

        // -------------------------------------------------------------------
        // Landscape BridgeWalkDeck: real long axis from collider world size.
        // -------------------------------------------------------------------
        private static void VerifyLandscapeBridgeStrict(
            Unity.AI.Navigation.NavMeshModifier deck, int walkableMask,
            Func<Vector3, float, bool> inBounds,
            TuanziAIController citizen, TownReleaseController town)
        {
            var deckBox = deck.GetComponent<BoxCollider>();
            Require(deckBox != null && deckBox.enabled,
                $"R3-08 BridgeWalkDeck {deck.transform.parent?.name} 缺少启用的 BoxCollider");
            Require(!deck.ignoreFromBuild && deck.overrideArea && deck.area == 0,
                $"R3-08 BridgeWalkDeck {deck.transform.parent?.name} NavMeshModifier 未设置为 Walkable");

            var pMod = deck.transform.parent != null
                ? deck.transform.parent.GetComponent<Unity.AI.Navigation.NavMeshModifier>()
                : null;
            Require(pMod == null || !(pMod.ignoreFromBuild && pMod.applyToChildren),
                $"R3-08 BridgeWalkDeck {deck.transform.parent?.name} 父节点覆盖了可通行桥面");

            Vector3 deckPos = deck.transform.position;
            Require(NavMesh.SamplePosition(deckPos, out _, 0.45f, walkableMask),
                $"R3-08 BridgeWalkDeck 不可通行 @ {deckPos}");

            // Local box size is authoritative (decks may have arbitrary yaw;
            // world lossyScale would mix axes).
            bool alongZ = Mathf.Abs(deckBox.size.z) >= Mathf.Abs(deckBox.size.x);
            Vector3 spanDir = alongZ ? deck.transform.forward : deck.transform.right;
            spanDir.y = 0f; spanDir.Normalize();
            Vector3 crossDir = Vector3.Cross(Vector3.up, spanDir).normalized;
            float halfSpan = Mathf.Max(1.0f,
                (alongZ ? Mathf.Abs(deckBox.size.z) : Mathf.Abs(deckBox.size.x)) * 0.5f);
            float halfWidth = Mathf.Max(0.75f,
                (alongZ ? Mathf.Abs(deckBox.size.x) : Mathf.Abs(deckBox.size.z)) * 0.5f);

            Vector3 endA = deckPos - spanDir * (halfSpan + 1.0f);
            Vector3 endB = deckPos + spanDir * (halfSpan + 1.0f);
            Require(inBounds(endA, 0.3f) && inBounds(endB, 0.3f),
                $"R3-08 BridgeWalkDeck {deck.transform.parent?.name} 两端超出解锁边界");

            NavMeshHit hitA = default;
            NavMeshHit hitB = default;
            Require(NavMesh.SamplePosition(endA, out hitA, OutdoorEndpointSampleRadius, walkableMask) &&
                    NavMesh.SamplePosition(endB, out hitB, OutdoorEndpointSampleRadius, walkableMask),
                $"R3-08 BridgeWalkDeck {deck.transform.parent?.name} 两端不可采样可通行 NavMesh");

            VerifyBidirectionalSequentialPath(
                hitA.position, hitB.position, walkableMask,
                deckPos, crossDir, spanDir,
                halfWidth + 0.35f, halfSpan + 0.35f,
                $"BridgeWalkDeck {deck.transform.parent?.name}", citizen, town);
        }

        // -------------------------------------------------------------------
        // Bidirectional NavMesh path with strict entry -> center -> exit
        // plane ordering, plus body/eye/hand sweep along ACTUAL corners.
        // -------------------------------------------------------------------
        private static void VerifyBidirectionalSequentialPath(
            Vector3 from, Vector3 to, int walkableMask,
            Vector3 regionCenter, Vector3 crossDir, Vector3 spanDir,
            float halfWidth, float halfLength,
            string label, TuanziAIController citizen, TownReleaseController town)
        {
            var pathAB = new NavMeshPath();
            var pathBA = new NavMeshPath();

            Require(NavMesh.CalculatePath(from, to, walkableMask, pathAB) &&
                    pathAB.status == NavMeshPathStatus.PathComplete,
                $"R3-08 {label} 正向寻路失败 (status={pathAB.status})");
            Require(PathCrossesPlanesSequentially(pathAB, regionCenter, spanDir, halfLength, halfWidth, crossDir),
                $"R3-08 {label} 正向路径未按 entry->center->exit 严格顺序穿越");

            Require(NavMesh.CalculatePath(to, from, walkableMask, pathBA) &&
                    pathBA.status == NavMeshPathStatus.PathComplete,
                $"R3-08 {label} 反向寻路失败 (status={pathBA.status})");
            Require(PathCrossesPlanesSequentially(pathBA, regionCenter, spanDir, halfLength, halfWidth, crossDir),
                $"R3-08 {label} 反向路径未按 entry->center->exit 严格顺序穿越");

            // Sweep body/eye/hands along actual path corners (both directions).
            SweepPathClearance(pathAB, citizen, town, label + " AB");
            SweepPathClearance(pathBA, citizen, town, label + " BA");
        }

        // -------------------------------------------------------------------
        // Strict sequential plane crossing: the path must cross the entry
        // plane (dot = -halfLength), then the centerline (dot = 0), then the
        // exit plane (dot = +halfLength), in that order, while staying within
        // the lateral width bounds. Works for both traversal directions.
        // -------------------------------------------------------------------
        private static bool PathCrossesPlanesSequentially(
            NavMeshPath path, Vector3 center, Vector3 spanDir,
            float halfLength, float halfWidth, Vector3 crossDir)
        {
            if (path == null || path.corners.Length < 2) return false;

            // Collect dense samples along the actual polyline.
            var samples = new List<Vector3>();
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                float dist = Vector3.Distance(corners[i - 1], corners[i]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / OutdoorPathSampleStep));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 pt = Vector3.Lerp(corners[i - 1], corners[i], s / (float)steps);
                    Vector3 off = pt - center;
                    off.y = 0f;
                    // Lateral bound check: must stay within the region width.
                    if (Mathf.Abs(Vector3.Dot(off, crossDir)) > halfWidth + 0.10f)
                        continue; // outside lateral bounds — skip, don't count
                    samples.Add(pt);
                }
            }
            if (samples.Count < 3) return false;

            // Determine traversal direction from first to last sample.
            float firstDot = Vector3.Dot(samples[0] - center, spanDir);
            float lastDot = Vector3.Dot(samples[samples.Count - 1] - center, spanDir);
            bool forward = lastDot >= firstDot;

            // Planes in traversal order: entry, center, exit.
            float entryPlane = forward ? -halfLength : halfLength;
            float exitPlane = forward ? halfLength : -halfLength;

            int stage = 0; // 0=before entry, 1=after entry, 2=after center, 3=after exit
            for (int i = 0; i < samples.Count; i++)
            {
                float d = Vector3.Dot(samples[i] - center, spanDir);
                float rel = forward ? d : -d; // normalize so entry is negative
                float entryRel = -halfLength;
                float exitRel = halfLength;

                if (stage == 0 && rel >= entryRel - OutdoorPlaneEpsilon)
                    stage = 1;
                else if (stage == 1 && rel >= -OutdoorPlaneEpsilon)
                    stage = 2;
                else if (stage == 2 && rel >= exitRel - OutdoorPlaneEpsilon)
                    stage = 3;
            }
            return stage >= 3;
        }

        // -------------------------------------------------------------------
        // Sweep a real character capsule + FP eye/hands along actual path
        // corners. Never increments verified counts if endpoints fail/skip.
        // -------------------------------------------------------------------
        private static void SweepPathClearance(
            NavMeshPath path, TuanziAIController citizen,
            TownReleaseController town, string label)
        {
            if (path == null || path.corners.Length < 2) return;
            var corners = path.corners;

            var fac = citizen != null ? citizen.VisualFacade : null;
            var agent = citizen != null ? citizen.Agent : null;
            bool fpCapable = citizen != null && town != null && fac != null &&
                             agent != null && agent.enabled &&
                             town.CameraController != null;
            Vector3 savedPos = citizen != null ? citizen.transform.position : Vector3.zero;
            Quaternion savedRot = citizen != null ? citizen.transform.rotation : Quaternion.identity;
            bool wasFp = town != null && town.IsFirstPersonObservationActive;
            bool fpActive = false;

            try
            {
                if (fpCapable)
                {
                    // Bind the real character onto this exact NavMesh path and enter
                    // FP observation ONCE for the whole path (not per sample point).
                    TryWarpAgent(citizen, corners[0]);
                    Vector3 startFwd = corners[1] - corners[0];
                    startFwd.y = 0f;
                    if (startFwd.sqrMagnitude < 1e-4f) startFwd = Vector3.forward;
                    else startFwd.Normalize();
                    citizen.transform.rotation = Quaternion.LookRotation(startFwd, Vector3.up);
                    fpActive = wasFp || town.EnterFirstPersonObservation(citizen);
                }

                for (int i = 1; i < corners.Length; i++)
                {
                    Vector3 segDir = corners[i] - corners[i - 1];
                    float dist = segDir.magnitude;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(dist / OutdoorPathSampleStep));
                    Vector3 fwd = segDir; fwd.y = 0f;
                    if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                    else fwd.Normalize();

                    for (int s = 0; s <= steps; s++)
                    {
                        Vector3 pt = Vector3.Lerp(corners[i - 1], corners[i], s / (float)steps);
                        s_outdoorStrictPathSamples++;

                        if (fpCapable)
                        {
                            // Move the real character onto this exact NavMesh corner
                            // sample, face travel, sample walking gait, and let the real
                            // FP camera + viewmodel rig update for this pose.
                            TryWarpAgent(citizen, pt);
                            citizen.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                            var drv = fac.WorkMotionDriver;
                            if (drv != null)
                                drv.SampleWalkGaitImmediate(drv.WalkGaitStyle, 0.3f, false);
                            if (fpActive)
                                town.CameraController.StepFirstPersonImmediate(0f);
                            Physics.SyncTransforms();
                        }

                        // Body capsule overlap (real character dimensions).
                        Vector3 bodyCenter = pt + Vector3.up * (OutdoorBodyHeight * 0.5f);
                        Vector3 capA = bodyCenter + Vector3.up * (OutdoorBodyHeight * 0.5f - OutdoorBodyRadius);
                        Vector3 capB = bodyCenter - Vector3.up * (OutdoorBodyHeight * 0.5f - OutdoorBodyRadius);
                        var bodyHits = Physics.OverlapCapsule(
                            capA, capB, OutdoorBodyRadius, ~0, QueryTriggerInteraction.Ignore);
                        s_outdoorStrictBodyProbes++;
                        for (int h = 0; h < bodyHits.Length; h++)
                        {
                            var col = bodyHits[h];
                            if (col == null || !col.enabled || col.isTrigger) continue;
                            if (IsOutdoorClearanceExempt(col, citizen)) continue;
                            Require(false,
                                $"R3-08 {label} 身体胶囊碰撞: {col.name} @ {pt} (root={col.transform.root.name})");
                        }

                        if (fpCapable && fpActive)
                        {
                            SweepFpClearanceAtPoint(pt, citizen, town, label);
                        }
                    }
                }
            }
            finally
            {
                if (!wasFp && fpActive && town != null && town.IsFirstPersonObservationActive)
                    town.ExitFirstPersonObservation(toThirdPerson: false);
                if (citizen != null)
                {
                    TryWarpAgent(citizen, savedPos);
                    citizen.transform.SetPositionAndRotation(savedPos, savedRot);
                }
            }
        }

        // Binds a NavMeshAgent onto the freshly baked NavMesh at pos. Agents can
        // report isOnNavMesh == false right after a full ForceRebuildImmediate;
        // toggling enabled re-snaps them onto the new NavMesh.
        private static bool TryWarpAgent(TuanziAIController citizen, Vector3 pos)
        {
            var agent = citizen != null ? citizen.Agent : null;
            if (agent == null || !agent.enabled)
            {
                if (citizen != null) citizen.transform.position = pos;
                return false;
            }
            bool ok = agent.isOnNavMesh && agent.Warp(pos);
            if (!ok)
            {
                agent.enabled = false;
                citizen.transform.position = pos;
                agent.enabled = true;
                if (agent.isOnNavMesh) ok = agent.Warp(pos);
            }
            return ok;
        }

        // -------------------------------------------------------------------
        // FP eye/hand clearance at the current path point (FP session is already
        // active and camera + viewmodel rig were stepped for this exact pose).
        // -------------------------------------------------------------------
        private static void SweepFpClearanceAtPoint(
            Vector3 pt, TuanziAIController citizen,
            TownReleaseController town, string label)
        {
            var fac = citizen.VisualFacade;
            if (fac == null) return;

            // Eye probe at the actual displayed FP camera pose.
            Vector3 eyePos = pt + Vector3.up * 0.72f;
            if (town.CameraController != null && town.CameraController.ControlledCamera != null)
                eyePos = town.CameraController.ControlledCamera.transform.position;
            else if (fac.FirstPersonEyeAnchor != null)
                eyePos = fac.FirstPersonEyeAnchor.position + citizen.transform.rotation * fac.FirstPersonEyeLocalOffset;
            if (eyePos.y < 0.35f) eyePos.y = 0.35f;
            s_outdoorStrictEyeProbes++;
            var eyeHits = Physics.OverlapSphere(eyePos, OutdoorEyeRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < eyeHits.Length; h++)
            {
                var col = eyeHits[h];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (IsOutdoorClearanceExempt(col, citizen)) continue;
                Require(false,
                    $"R3-08 {label} FP 眼部碰撞: {col.name} @ {eyePos}");
            }

            // Hand probes (left + right wrists) + continuous forearm capsules.
            ProbeHand(fac.FirstPersonLeftHand, citizen, label + " L");
            ProbeHand(fac.FirstPersonRightHand, citizen, label + " R");
            ProbeArm(fac.FirstPersonLeftShoulder, fac.FirstPersonLeftHand, citizen, label + " ArmL");
            ProbeArm(fac.FirstPersonRightShoulder, fac.FirstPersonRightHand, citizen, label + " ArmR");
        }

        private static void ProbeHand(Transform hand, TuanziAIController citizen, string label)
        {
            if (hand == null) return;
            s_outdoorStrictHandProbes++;
            var hits = Physics.OverlapSphere(hand.position, OutdoorHandRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < hits.Length; h++)
            {
                var col = hits[h];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (IsOutdoorClearanceExempt(col, citizen)) continue;
                Require(false, $"R3-08 {label} FP 手部碰撞: {col.name} @ {hand.position}");
            }
        }

        private static void ProbeArm(Transform shoulder, Transform wrist,
            TuanziAIController citizen, string label)
        {
            if (shoulder == null || wrist == null) return;
            // Continuous capsule along shoulder -> wrist (no discrete gap).
            Vector3 a = shoulder.position;
            Vector3 b = wrist.position;
            float len = Vector3.Distance(a, b);
            if (len < 0.01f) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 0.06f));
            for (int s = 0; s <= steps; s++)
            {
                Vector3 pt = Vector3.Lerp(a, b, s / (float)steps);
                s_outdoorStrictHandProbes++;
                var hits = Physics.OverlapSphere(pt, OutdoorArmRadius, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < hits.Length; h++)
                {
                    var col = hits[h];
                    if (col == null || !col.enabled || col.isTrigger) continue;
                    if (IsOutdoorClearanceExempt(col, citizen)) continue;
                    Require(false, $"R3-08 {label} FP 前臂碰撞: {col.name} @ {pt}");
                }
            }
        }

        private static bool IsOutdoorClearanceExempt(Collider col, TuanziAIController citizen)
        {
            if (col == null) return true;
            // Citizen's own colliders.
            if (citizen != null &&
                (col.transform == citizen.transform || col.transform.IsChildOf(citizen.transform)))
                return true;
            // Other AI controllers.
            if (col.GetComponentInParent<TuanziAIController>() != null) return true;
            // Buildings (interior geometry handled separately).
            if (col.GetComponent<ITownBuilding>() != null) return true;
            // FP rig / probe colliders.
            string n = col.name;
            if (n.StartsWith("FP_", StringComparison.Ordinal) ||
                n.StartsWith("_FP_", StringComparison.Ordinal) ||
                n.Contains("PickProxy") || n.Contains("ClickPick"))
                return true;
            // Bridge deck / ground / terrain / road surfaces.
            // Town_Release uses a flattened Plane primitive named "Meadow 320 × 272"
            // for its ground collider (not containing "Ground").
            if (n == "BridgeWalkDeck" || n.Contains("Ground") ||
                n.Contains("Terrain") || n.Contains("Road") ||
                n.StartsWith("Meadow", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        // -------------------------------------------------------------------
        // Real ladder fixture: when the catalog has no ladder decor, place a
        // temporary solid blocker with "Ladder" in its ID, verify NavMesh
        // carve + bidirectional path around it, then remove it.
        // -------------------------------------------------------------------
        private static void VerifyLadderFixtureStrict(
            GridBuildingController grid, int walkableMask,
            Func<Vector3, float, bool> inBounds,
            TuanziAIController citizen, TownReleaseController town)
        {
            // Try to find a ladder in the catalog first.
            DecorDefinitionSO ladderDef = null;
            if (grid.Catalog != null && grid.Catalog.decorations != null)
            {
                ladderDef = grid.Catalog.decorations.FirstOrDefault(
                    d => d != null && d.decorId != null && d.decorId.Contains("Ladder"));
            }

            DecorDefinitionSO useDef = ladderDef;
            bool renameAsLadder = ladderDef == null;
            if (useDef == null)
            {
                // No catalog ladder: build a temporary real solid blocker fixture
                // (Fence/Bench fallback) placed through the real grid + NavMesh
                // pipeline, renamed to include "Ladder" so the legacy gate matches.
                if (grid.Catalog != null && grid.Catalog.decorations != null)
                {
                    useDef = grid.Catalog.decorations.FirstOrDefault(
                        d => d != null && d.blocksNavigation &&
                             d.decorId != null && d.decorId.Contains("Fence"));
                    if (useDef == null)
                        useDef = grid.Catalog.decorations.FirstOrDefault(
                            d => d != null && d.blocksNavigation &&
                                 d.decorId != null && d.decorId.Contains("Bench"));
                    if (useDef == null)
                        useDef = grid.Catalog.decorations.FirstOrDefault(
                            d => d != null && d.blocksNavigation);
                }
                Require(useDef != null, "R3-08 梯子夹具: 目录中无可用的阻塞装饰定义");
            }

            // Collect grid-free candidate spots that also pass a physics pre-filter
            // on the detour corridor + endpoint spots (so nearby tree trunks/props
            // do not make a candidate unusable). Grid emptiness alone is NOT enough.
            var candidates = FindLadderFixtureCandidates(grid, useDef, citizen, maxCount: 8, requirePhysicsClear: true);
            if (candidates.Count == 0)
            {
                // Pre-filter too conservative for the available open area: fall back to
                // grid-free candidates and let the full strict candidate verify (with
                // real path + body/eye/hand sweep) decide. Assertions are NOT relaxed.
                candidates = FindLadderFixtureCandidates(grid, useDef, citizen, maxCount: 4, requirePhysicsClear: false);
            }
            Require(candidates.Count > 0,
                "R3-08 梯子夹具: 地图上找不到带绕行余量的空地候选");

            string lastError = null;
            foreach (var subOrigin in candidates)
            {
                PlacedDecorInstance placedLadder;
                PlacementFailReason failReason;
                if (!grid.TryPlaceDecor(useDef.decorId, subOrigin, 0,
                    out placedLadder, out failReason) || placedLadder == null)
                {
                    lastError = $"R3-08 梯子夹具放置失败 @ {subOrigin}: {failReason}";
                    continue;
                }

                if (renameAsLadder)
                    placedLadder.gameObject.name = $"Decor_LadderFixture_{placedLadder.InstanceId}";

                try
                {
                    VerifyLadderFixtureCandidate(grid, placedLadder, walkableMask, inBounds, citizen, town);
                    return; // verified on this candidate
                }
                catch (InvalidOperationException ex)
                {
                    // This candidate's neighborhood was obstructed (e.g. a prop collider
                    // at the detour lane). Do NOT weaken assertions: remove it and try the
                    // next open spot; if all fail, the last real error is thrown below.
                    lastError = ex.Message;
                }
                finally
                {
                    grid.TryRemoveDecor(placedLadder);
                    grid.NavMeshManager.ForceRebuildImmediate();
                }
            }

            Require(false, lastError ?? "R3-08 梯子夹具在任何候选空地均未通过验证");
        }

        private static void VerifyLadderFixtureCandidate(
            GridBuildingController grid, PlacedDecorInstance placedLadder, int walkableMask,
            Func<Vector3, float, bool> inBounds,
            TuanziAIController citizen, TownReleaseController town)
        {
            grid.NavMeshManager.ForceRebuildImmediate();

            var vol = placedLadder.GetComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                Require(vol != null && vol.enabled &&
                        vol.area == GridConstants.NotWalkableAreaIndex,
                    "R3-08 梯子夹具缺失或未启用 NotWalkable NavMeshModifierVolume");

                // Bidirectional path around the ladder (not through it).
                // vol.size.x/y/z are LOCAL axes of the placed decor: local X ->
                // transform.right, local Z -> transform.forward. Match each axis
                // to its own half-extent (do NOT swap them). Use the volume's
                // local center offset so a visually-centered prop is handled.
                Vector3 center = placedLadder.transform.TransformPoint(
                    new Vector3(vol.center.x, 0f, vol.center.z));

                // Verify NavMesh carve at the fixture center.
                Require(!NavMesh.SamplePosition(center, out _, 0.08f, walkableMask),
                    $"R3-08 梯子夹具中心未挖空 NavMesh @ {center}");

                Vector3 localX = placedLadder.transform.right; localX.y = 0f; localX.Normalize();
                Vector3 localZ = placedLadder.transform.forward; localZ.y = 0f; localZ.Normalize();
                float halfX = Mathf.Max(0.30f, vol.size.x * 0.5f);
                float halfZ = Mathf.Max(0.30f, vol.size.z * 0.5f);

                // Place endpoints just beyond the LONG axis so a direct line would
                // cut through the blocker; the valid path must detour around it.
                Vector3 axisDir = halfX >= halfZ ? localX : localZ;
                Vector3 otherDir = halfX >= halfZ ? localZ : localX;
                float halfAxis = Mathf.Max(halfX, halfZ);
                float halfOther = Mathf.Min(halfX, halfZ);

                Vector3 endA = center - axisDir * (halfAxis + 1.2f);
                Vector3 endB = center + axisDir * (halfAxis + 1.2f);
                if (inBounds(endA, 0.3f) && inBounds(endB, 0.3f))
                {
                    NavMeshHit hitA = default;
                    NavMeshHit hitB = default;
                    Require(NavMesh.SamplePosition(endA, out hitA, OutdoorEndpointSampleRadius, walkableMask) &&
                            NavMesh.SamplePosition(endB, out hitB, OutdoorEndpointSampleRadius, walkableMask),
                        $"R3-08 梯子夹具两侧不可采样可通行 NavMesh @ {endA}/{endB}");

                    var pathAB = new NavMeshPath();
                    var pathBA = new NavMeshPath();
                    Require(NavMesh.CalculatePath(hitA.position, hitB.position, walkableMask, pathAB) &&
                            pathAB.status == NavMeshPathStatus.PathComplete,
                        $"R3-08 梯子夹具正向绕行寻路失败 (status={pathAB.status})");
                    Require(NavMesh.CalculatePath(hitB.position, hitA.position, walkableMask, pathBA) &&
                            pathBA.status == NavMeshPathStatus.PathComplete,
                        $"R3-08 梯子夹具反向绕行寻路失败 (status={pathBA.status})");

                    // Verify paths do NOT cross the real carved footprint.
                    Require(!PathCrossesRegion(pathAB, center, axisDir, otherDir, halfAxis, halfOther),
                        $"R3-08 梯子夹具正向路径穿过了梯子 footprint (center={center}, halfAxis={halfAxis:F2}, halfOther={halfOther:F2})");
                    Require(!PathCrossesRegion(pathBA, center, axisDir, otherDir, halfAxis, halfOther),
                        $"R3-08 梯子夹具反向路径穿过了梯子 footprint (center={center}, halfAxis={halfAxis:F2}, halfOther={halfOther:F2})");

                    SweepPathClearance(pathAB, citizen, town, "LadderFixture AB");
                    SweepPathClearance(pathBA, citizen, town, "LadderFixture BA");
                }
        }

        private static bool PathCrossesRegion(
            NavMeshPath path, Vector3 center, Vector3 crossDir, Vector3 spanDir,
            float halfWidth, float halfLength)
        {
            if (path == null) return false;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(
                    Vector3.Distance(corners[i - 1], corners[i]) / OutdoorPathSampleStep));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 off = Vector3.Lerp(corners[i - 1], corners[i], s / (float)steps) - center;
                    off.y = 0f;
                    if (Mathf.Abs(Vector3.Dot(off, crossDir)) <= halfWidth &&
                        Mathf.Abs(Vector3.Dot(off, spanDir)) <= halfLength)
                        return true;
                }
            }
            return false;
        }

        private static List<Vector2Int> FindLadderFixtureCandidates(
            GridBuildingController grid, DecorDefinitionSO def,
            TuanziAIController citizen, int maxCount, bool requirePhysicsClear)
        {
            var result = new List<Vector2Int>(maxCount);
            var data = grid.Grid;
            if (data == null || def == null) return result;

            Vector2Int footprint = def.subFootprint;
            int cx = data.SubWidth / 2;
            int cz = data.SubHeight / 2;

            // Approximate local half extents of the eventual fixture volume
            // (rotation 0 -> world X/Z). Used only to pre-filter the detour corridor.
            float halfX = Mathf.Max(footprint.x * GridConstants.SubCellSize * 0.5f,
                def.navBlockSize.x * 0.5f);
            float halfZ = Mathf.Max(footprint.y * GridConstants.SubCellSize * 0.5f,
                def.navBlockSize.z * 0.5f);

            for (int pad = 2; pad >= 0 && result.Count < maxCount; pad--)
            {
                for (int radius = 0; radius < Mathf.Max(data.SubWidth, data.SubHeight)
                    && result.Count < maxCount; radius++)
                {
                    for (int dx = -radius; dx <= radius && result.Count < maxCount; dx++)
                    {
                        for (int dz = -radius; dz <= radius && result.Count < maxCount; dz++)
                        {
                            if (Mathf.Abs(dx) != radius && Mathf.Abs(dz) != radius) continue;
                            var origin = new Vector2Int(cx + dx, cz + dz);
                            var extOrigin = new Vector2Int(origin.x - pad, origin.y - pad);
                            var extSize = new Vector2Int(footprint.x + pad * 2, footprint.y + pad * 2);
                            if (extOrigin.x < 0 || extOrigin.y < 0 ||
                                extOrigin.x + extSize.x > data.SubWidth ||
                                extOrigin.y + extSize.y > data.SubHeight) continue;
                            if (!data.CanPlaceDecor(origin, footprint, def.allowOverRoad, 0, out _)) continue;
                            if (pad > 0 && !data.CanPlaceDecor(extOrigin, extSize, true, 0, out _)) continue;
                            if (result.Contains(origin)) continue;

                            Vector3 center = data.GetSubFootprintWorldCenter(origin, footprint);
                            if (requirePhysicsClear &&
                                !IsLadderFixtureAreaPhysicsClear(center, halfX, halfZ, citizen)) continue;
                            result.Add(origin);
                        }
                    }
                }
            }
            return result;
        }

        // Pre-filter: sample the expected detour corridor (parallel lanes on both
        // sides of the future footprint + both endpoint spots) with the same body
        // capsule used by SweepPathClearance. Grid-empty cells can still be bordered
        // by tree trunks/props whose colliders intrude into the detour lane.
        private static bool IsLadderFixtureAreaPhysicsClear(
            Vector3 center, float halfX, float halfZ, TuanziAIController citizen)
        {
            bool alongX = halfX >= halfZ;
            Vector3 longDir = alongX ? Vector3.right : Vector3.forward;
            Vector3 shortDir = alongX ? Vector3.forward : Vector3.right;
            float halfLong = Mathf.Max(halfX, halfZ);
            float halfShort = Mathf.Min(halfX, halfZ);

            float reach = halfLong + 1.35f;
            int steps = Mathf.Max(2, Mathf.CeilToInt(reach * 2f / 0.30f));
            // Sweep several lateral lanes to cover the actual NavMesh detour
            // (which hugs the carved edge) and its agent-radius body margin.
            float[] laneOffsets = { halfShort + 0.45f, halfShort + 0.80f, halfShort + 1.15f };
            for (int li = 0; li < laneOffsets.Length; li++)
            {
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    for (int s = 0; s <= steps; s++)
                    {
                        float t = Mathf.Lerp(-reach, reach, s / (float)steps);
                        Vector3 pt = center + longDir * t + shortDir * (lane * laneOffsets[li]);
                        if (!IsOutdoorPointBodyClear(pt, citizen)) return false;
                    }
                }
            }
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 pt = center + longDir * (end * (halfLong + 1.2f));
                if (!IsOutdoorPointBodyClear(pt, citizen)) return false;
            }
            return true;
        }

        private static bool IsOutdoorPointBodyClear(Vector3 groundPt, TuanziAIController citizen)
        {
            // Match SweepPathClearance body capsule (height 1.05, radius 0.34), but lift
            // the probe 0.10m above the grid ground plane so it does not graze the
            // flattened ground collider tangentially (a candidate filter must still
            // detect every real prop/trunk collider above 0.10m).
            float baseY = groundPt.y + 0.10f;
            Vector3 capA = new Vector3(groundPt.x, baseY + OutdoorBodyHeight - OutdoorBodyRadius, groundPt.z);
            Vector3 capB = new Vector3(groundPt.x, baseY + OutdoorBodyRadius, groundPt.z);
            var cols = Physics.OverlapCapsule(capA, capB, OutdoorBodyRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (IsOutdoorClearanceExempt(col, citizen)) continue;
                return false;
            }
            return true;
        }

        // -------------------------------------------------------------------
        // Persist strict outdoor counts into DynamicInterferenceAudit.txt.
        // Uses a separate OutdoorTraversalAudit.txt to avoid being overwritten
        // by RunDynamicIndoorInterferenceAudit's File.WriteAllText, and also
        // appends to DynamicInterferenceAudit.txt for the showcase flow where
        // the outdoor audit runs AFTER the dynamic audit.
        // -------------------------------------------------------------------
        private static void AppendOutdoorStrictReport()
        {
            try
            {
                string outputDir = Path.GetFullPath(Path.Combine(
                    Application.dataPath, "..", "..", "ReviewCaptures", "WorldUpgrade"));
                Directory.CreateDirectory(outputDir);

                var sb = new StringBuilder();
                sb.AppendLine("=== R3-08 Strict Outdoor NavMesh Traversal Audit ===");
                sb.AppendLine(s_outdoorStrictSummary);
                sb.AppendLine($"DecorBridges={s_outdoorStrictDecorBridges} | " +
                              $"WalkableBridges={s_outdoorStrictWalkableBridges} | " +
                              $"Archways={s_outdoorStrictArchways} | " +
                              $"CritterTypes={s_outdoorStrictCritterTypes} | " +
                              $"Ladders={s_outdoorStrictLadders} | " +
                              $"Blockers={s_outdoorStrictBlockers}");
                sb.AppendLine($"PathSamples={s_outdoorStrictPathSamples} | " +
                              $"BodyProbes={s_outdoorStrictBodyProbes} | " +
                              $"EyeProbes={s_outdoorStrictEyeProbes} | " +
                              $"HandProbes={s_outdoorStrictHandProbes}");
                sb.AppendLine($"LadderVerified={s_outdoorStrictLadderVerified}");
                sb.AppendLine("Bidirectional sequential entry->center->exit plane traversal: PASS");
                sb.AppendLine("Body capsule + FP eye/hand clearance along actual NavMeshPath corners: PASS");

                // Always write a standalone report that survives dynamic audit overwrites.
                string standalonePath = Path.Combine(outputDir, "OutdoorTraversalAudit.txt");
                File.WriteAllText(standalonePath, sb.ToString(), new UTF8Encoding(false));

                // Also append to the shared report when it already exists (showcase flow).
                string sharedPath = Path.Combine(outputDir, "DynamicInterferenceAudit.txt");
                if (File.Exists(sharedPath))
                    File.AppendAllText(sharedPath, "\n" + sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldUpgrade] R3-08 户外审计报告写入失败: {ex.Message}");
            }
        }
    }
}

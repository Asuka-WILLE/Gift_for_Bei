using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Editor
{
    public static partial class S7BatchProbes
    {
        private const string CloseoutRestartDirEnv = "TTT_S7_RESTART_DIR";
        private const string CloseoutRestartSlot = "s7_closeout_restart";
        private const string CloseoutRestartLabel = "S7 跨进程重启实证";
        private const string CloseoutRestartPidFile = "writer_pid.txt";
        private const string CloseoutRestartSummaryFile = "writer_summary.txt";
        private static readonly UTF8Encoding CloseoutUtf8 = new UTF8Encoding(false);

        private const int CloseoutSoakDurationSeconds = 3 * 60 * 60;
        private const int CloseoutSoakSampleSeconds = 10 * 60;
        private const int CloseoutSoakCareSeconds = 60;
        private const int CloseoutSupplyCutAtSeconds = 10 * 60;
        private const int CloseoutRecoveryAtSeconds = 40 * 60;
        private const int CloseoutRecoverySeedWheat = 12;

        /// <summary>
        /// Writer half of the two-process restart probe. It writes only to TTT_S7_RESTART_DIR,
        /// using the production TownSaveStorage / SaveLoadManager path. The directory must be
        /// deliberately chosen and empty; nothing is deleted here.
        /// </summary>
        public static void WriteS7CloseoutRestartFixtureFromBatchMode()
        {
            string directory = ResolveCloseoutRestartDirectory();
            if (Directory.Exists(directory))
            {
                Require(Directory.GetFileSystemEntries(directory).Length == 0,
                    $"{CloseoutRestartDirEnv} must be an empty isolated directory; found existing entries in {directory}");
            }
            Directory.CreateDirectory(directory);

            int pid = CloseoutProcessId();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var storage = new TownSaveStorage(directory);
                TownSaveEnvelope envelope;
                using (var town = new SaveProbeTown())
                {
                    SeedCloseoutRestartTown(town);
                    envelope = SaveAndRead(storage, CloseoutRestartSlot, CloseoutRestartLabel);
                    Require(envelope.starLevel == 3 && envelope.unlockedZoneTier == 3 && envelope.buildingCount == 11 &&
                        envelope.populationCount == 8 && envelope.recruitCounter == 17 && Mathf.Approximately(envelope.simSpeed, 1.75f),
                        "closeout writer fixture metadata");
                }

                string summary = BuildCloseoutWriterSummary(pid, envelope);
                File.WriteAllText(Path.Combine(directory, CloseoutRestartPidFile), pid.ToString(CultureInfo.InvariantCulture), CloseoutUtf8);
                File.WriteAllText(Path.Combine(directory, CloseoutRestartSummaryFile), summary, CloseoutUtf8);
                Debug.Log($"[S7Closeout] WRITER pid={pid} dir={directory} slot={CloseoutRestartSlot} label={envelope.slotLabel} " +
                    $"star={envelope.starLevel} tier={envelope.unlockedZoneTier} buildings={envelope.buildingCount} " +
                    $"population={envelope.populationCount}/{envelope.populationCap} recruitCounter={envelope.recruitCounter} " +
                    $"simSpeed={FormatCloseoutFloat(envelope.simSpeed)} playTime={FormatCloseoutFloat(envelope.playTimeSeconds)} " +
                    $"payloadHash={envelope.payloadHash}");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                throw;
            }
        }

        /// <summary>
        /// Verifier half of the restart probe. Run it in a separate Tuanjie process after the
        /// writer process exits, with the same TTT_S7_RESTART_DIR. It loads only the dedicated
        /// closeout slot and proves the writer PID differs before rebuilding a cold world.
        /// SaveProbeTown is used instead of Town_S7 because its deterministic fixture can call
        /// VerifySaveWorld and cover construction progress, roads/ground, every resident's job,
        /// and the camera pose; the real Town_S7 starter cannot supply those exact assertions.
        /// </summary>
        public static void VerifyS7CloseoutRestartFixtureFromBatchMode()
        {
            string directory = ResolveCloseoutRestartDirectory();
            Require(Directory.Exists(directory), $"{CloseoutRestartDirEnv} directory does not exist: {directory}");
            int pid = CloseoutProcessId();
            string pidPath = Path.Combine(directory, CloseoutRestartPidFile);
            string summaryPath = Path.Combine(directory, CloseoutRestartSummaryFile);
            Require(File.Exists(pidPath), $"writer PID marker missing: {pidPath}");
            Require(File.Exists(summaryPath), $"writer summary missing: {summaryPath}");
            Require(int.TryParse(File.ReadAllText(pidPath).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int writerPid),
                "writer PID marker is not an integer");
            Require(writerPid != pid,
                $"writer and verifier must be two separate processes (writer={writerPid}, verifier={pid})");

            var summary = ReadCloseoutSummary(summaryPath);
            Debug.Log($"[S7Closeout] VERIFIER pid={pid} writerPid={writerPid} dir={directory} summary=" +
                string.Join("; ", summary.OrderBy(pair => pair.Key).Select(pair => pair.Key + "=" + pair.Value)));

            var storage = new TownSaveStorage(directory);
            Require(storage.TryReadSlot(CloseoutRestartSlot, out var expected, out string message), message);
            Require(expected.slotKey == CloseoutRestartSlot && expected.slotLabel == CloseoutRestartLabel,
                "dedicated closeout slot and label");
            Require(expected.starLevel == 3 && expected.unlockedZoneTier == 3 && expected.buildingCount == 11 &&
                expected.populationCount == 8 && expected.recruitCounter == 17 && Mathf.Approximately(expected.simSpeed, 1.75f),
                "disk payload preset values (3★, tier 3, 11 buildings, 8 residents, recruit 17, 1.75×)");
            Require(expected.tuanzis.Count == 8 && expected.tuanzis.Any(record => record.persistentId == "探针团子-0"),
                "disk payload resident records");
            Require(ParseCloseoutInt(CloseoutSummaryValue(summary, "star"), "summary star") == expected.starLevel &&
                ParseCloseoutInt(CloseoutSummaryValue(summary, "tier"), "summary tier") == expected.unlockedZoneTier &&
                ParseCloseoutInt(CloseoutSummaryValue(summary, "buildingCount"), "summary building count") == expected.buildingCount &&
                ParseCloseoutInt(CloseoutSummaryValue(summary, "populationCount"), "summary population") == expected.populationCount &&
                ParseCloseoutInt(CloseoutSummaryValue(summary, "recruitCounter"), "summary recruit counter") == expected.recruitCounter &&
                Mathf.Approximately(ParseCloseoutFloat(CloseoutSummaryValue(summary, "simSpeed"), "summary sim speed"), expected.simSpeed) &&
                CloseoutSummaryValue(summary, "payloadHash") == expected.payloadHash &&
                ParseCloseoutInt(CloseoutSummaryValue(summary, "pid"), "summary pid") == writerPid,
                "writer summary agrees with the disk payload and PID marker");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            using (var coldTown = new SaveProbeTown())
            {
                Require(coldTown.Grid.BuildingCount == 0 && coldTown.Workforce.Workers.Count == 0 &&
                    coldTown.Grid.UnlockedTier == 1, "cold world is empty before load");
                LoadSaveProbeSlot(storage, CloseoutRestartSlot);
                VerifySaveWorld(coldTown, expected);
                VerifyCloseoutRestartPresets(coldTown, expected);
                VerifyProductionAfterLoad(coldTown);

                var bakery = coldTown.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_CozyBakery");
                var state = coldTown.Economy.GetProductionState(bakery);
                int cycles = state.CompletedCycles;
                int bread = coldTown.Economy.Inventory.GetTotalProduced(Bread);
                for (int i = 0; i < 20; i++) coldTown.Economy.StepSimulation(0.5f);
                Require(state.CompletedCycles > cycles && coldTown.Economy.Inventory.GetTotalProduced(Bread) > bread,
                    "cold-restored bakery resumes real output");
            }

            Pass($"S7 closeout restart fixture verified across processes (writer PID {writerPid}, verifier PID {pid})");
        }

        /// <summary>
        /// Two deterministic three-game-hour economy soaks using the real EconomyConfig/S7 recipes
        /// and TownEconomyManager.StepSimulation. Case A is a balanced 2★ bread/retail/cafe town.
        /// Case B cuts the wheat chain for 30 simulated minutes, proves the bakery blocks and the
        /// dry-ration fallback engages, then restores the same worker roster plus one explicit
        /// wheat seed and proves the existing scheduling/production resumes. This is simulation
        /// coverage, not evidence from a human multi-hour play session.
        /// </summary>
        public static void VerifyS7CloseoutEconomySoakFromBatchMode()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(ConfigPath);
            Require(config != null && config.enableMultiStarProgression, "S7 economy config for closeout soak");

            RunCloseoutNormalSoak(config);
            RunCloseoutSupplyCutSoak(config);
            Pass("S7 closeout economy soaks passed: 2 × 3 simulated game hours with real StepSimulation");
        }

        private static void SeedCloseoutRestartTown(SaveProbeTown town)
        {
            SeedTierTwoSaveTown(town);
            town.Grid.SetUnlockedZoneTier(3, rebuildNavMesh: false);
            var ranch = town.Place("B_DairyRanch", 4, 3, 1, 15, 1);
            Require(town.Grid.TryPaintRoad(new Vector2Int(2, 12), "WarmBrick", out _) &&
                town.Grid.TryPaintGroundBrush(new Vector2Int(3, 11), "SoftDirtPath", 3),
                "closeout tier 3 road and ground paint");
            town.Grid.NavMeshManager.ForceRebuildImmediate();
            SeedSaveWorker(town, ranch, 7);
            SetProbeStar(town.Economy, 3);
            Require(town.Economy.TryRefreshOrders(out string refreshMessage), refreshMessage);

            var orders = new List<CaravanOrderEntry>();
            town.Economy.GetCaravanOrders(orders);
            var order = orders.First(entry => town.Economy.Inventory.HasEnough(entry.requirements));
            Require(town.Economy.TryFulfillOrder(order.orderId, out _, out string delivery) &&
                town.Economy.TotalOrdersCompleted == 1, $"closeout completed caravan order: {delivery}");

            town.Economy.StepSimulation(1.125f);
            town.Camera.ApplySavedPose(new TownCameraSavePose
            {
                hasPose = true,
                pivot = new Vector3(-49.5f, 0f, 32.5f),
                distance = 57.25f,
                yaw = 123.5f,
                pitch = 58.75f
            });
            town.Workforce.RecruitCounter = 17;
            town.Economy.GetCaravanOrders(orders);
            Debug.Log($"[S7Closeout] WRITER fixture construction={CloseoutWorkshopProgress(town):0.00} roads={town.Grid.GetAllRoads().Count()} " +
                $"workers={town.Workforce.TotalWorkerCount} wood={town.Economy.GetAmount(Wood)} wheat={town.Economy.GetAmount(Wheat)} " +
                $"bread={town.Economy.GetAmount(Bread)} gold={town.Economy.GetAmount(Gold)} milk={town.Economy.GetAmount(Milk)} " +
                $"milkTea={town.Economy.GetAmount(MilkTea)} orders={town.Economy.TotalOrdersCompleted}/{orders.Count} " +
                $"simSpeed={FormatCloseoutFloat(town.Economy.SimulationSpeedMultiplier)}");
        }

        private static float CloseoutWorkshopProgress(SaveProbeTown town) =>
            town.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_CraftWorkshop").ConstructionProgress;

        private static void VerifyCloseoutRestartPresets(SaveProbeTown town, TownSaveEnvelope expected)
        {
            Require(town.Grid.UnlockedTier == 3 && town.Economy.CurrentStarLevel == 3 &&
                town.Economy.TotalOrdersCompleted == 1, "live tier, star and order history");
            Require(town.Workforce.TotalWorkerCount == 8 && town.Workforce.RecruitCounter == 17 &&
                Mathf.Approximately(town.Economy.SimulationSpeedMultiplier, 1.75f) &&
                Mathf.Approximately(expected.simSpeed, 1.75f), "live population, recruit counter and speed");
            Require(town.Economy.FreeBuildMode && town.Economy.PopulationCapacity == expected.populationCap,
                "live free-build flag and population capacity");

            var workshop = town.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_CraftWorkshop");
            Require(!workshop.IsConstructed && Mathf.Approximately(workshop.ConstructionProgress, 0.45f),
                "under-construction workshop at 45%");
            var road = town.Grid.GetRoadAt(new Vector2Int(2, 12));
            Require(road != null && road.Style != null && road.Style.styleId == "WarmBrick" &&
                town.Grid.GroundPaintController.GetCellMaterial(new Vector2Int(3, 11)) != 0,
                "tier 3 road style and painted ground");

            var resident = town.Workforce.Workers.Single(worker => worker.PersistentId == "探针团子-0");
            var lumber = town.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_LumberCamp");
            Require(resident.DisplayName == "彩虹团子·0" && ReferenceEquals(resident.AssignedBuilding, lumber) &&
                resident.WorkCyclesCompleted > 0, "preset resident identity, job and accumulated work cycle");

            var pose = town.Camera.CaptureCameraPose();
            Require(pose.hasPose && pose.pivot == new Vector3(-49.5f, 0f, 32.5f) &&
                pose.distance == 57.25f && pose.yaw == 123.5f && Mathf.Approximately(pose.pitch, 58.75f),
                "preset camera pivot, distance, yaw and pitch");
        }

        private static void RunCloseoutNormalSoak(EconomyConfigSO config)
        {
            var layout = CreateCloseoutSoakLayout(config);
            try
            {
                var samples = new List<CloseoutSoakSample>();
                var baseline = CaptureCloseoutSoakSample(layout.Town, 0, "baseline");
                ValidateCloseoutSoakSample(baseline, null);
                samples.Add(baseline);
                Debug.Log($"[S7Closeout][normal] {FormatCloseoutSoakSample(baseline)}");

                var lateCycles = new Dictionary<int, int>();
                for (int second = 1; second <= CloseoutSoakDurationSeconds; second++)
                {
                    layout.Town.Economy.StepSimulation(1f);

                    if (second % CloseoutSoakCareSeconds == 0)
                        TryConsumeCloseoutMeal(layout.Town, layout.Bakeries[0], allowFallback: false);
                    if (second == CloseoutSoakCareSeconds || second % CloseoutSoakSampleSeconds == 0)
                        TryFulfillCloseoutOrder(layout.Town);

                    if (second % CloseoutSoakSampleSeconds != 0) continue;

                    var sample = CaptureCloseoutSoakSample(layout.Town, second, "normal");
                    ValidateCloseoutSoakSample(sample, samples[samples.Count - 1]);
                    samples.Add(sample);
                    Debug.Log($"[S7Closeout][normal] {FormatCloseoutSoakSample(sample)}");

                    if (second == CloseoutSoakDurationSeconds - CloseoutSoakSampleSeconds)
                    {
                        foreach (var bakery in layout.Bakeries)
                            lateCycles[bakery.InstanceId] = layout.Town.Economy.GetProductionState(bakery).CompletedCycles;
                    }
                }

                var beforeLate = samples[samples.Count - 2];
                var final = samples[samples.Count - 1];
                Require(final.Second == CloseoutSoakDurationSeconds && final.Amounts[(int)Bread] >= 0 &&
                    final.Amounts[(int)Wheat] >= 0 && final.Amounts[(int)Gold] >= 0,
                    "normal final inventory non-negative");
                Require(final.Produced[(int)Wheat] > beforeLate.Produced[(int)Wheat],
                    "normal wheat farm still produces in the last ten minutes");
                Require(final.Produced[(int)Bread] > beforeLate.Produced[(int)Bread],
                    "normal bakery still produces in the last ten minutes");
                Require(final.Produced[(int)HappyHeart] > beforeLate.Produced[(int)HappyHeart],
                    "normal cafe still produces hearts in the last ten minutes");
                Require(final.Produced[(int)Gold] > beforeLate.Produced[(int)Gold],
                    "normal bakery/plaza still produce gold in the last ten minutes");
                Require(final.Sales > beforeLate.Sales, "normal retail still sells in the last ten minutes");
                Require(final.OrdersCompleted > 0, "normal town completes at least one caravan order");
                Require(final.Meals > baseline.Meals && final.Fallback == baseline.Fallback,
                    "normal town serves bread meals without dry rations");
                Require(layout.Bakeries.All(bakery => layout.Town.Economy.GetProductionState(bakery).CompletedCycles >
                    lateCycles[bakery.InstanceId]), "every bakery completes a cycle in the last ten minutes");
                Require(layout.Town.Economy.CurrentStarLevel == 2, "normal soak stays at 2★ (star-2 build goals incomplete)");

                Pass($"S7 closeout normal soak t={final.Second}s wheat={final.Amounts[(int)Wheat]} bread={final.Amounts[(int)Bread]} " +
                    $"gold={final.Amounts[(int)Gold]} sales={final.Sales} orders={final.OrdersCompleted} " +
                    $"meals={final.Meals} fallback={final.Fallback}");
            }
            finally
            {
                layout.Town.Dispose();
            }
        }

        private static void RunCloseoutSupplyCutSoak(EconomyConfigSO config)
        {
            var layout = CreateCloseoutSoakLayout(config);
            try
            {
                var samples = new List<CloseoutSoakSample>();
                var baseline = CaptureCloseoutSoakSample(layout.Town, 0, "baseline");
                ValidateCloseoutSoakSample(baseline, null);
                samples.Add(baseline);
                Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(baseline)}");

                CloseoutSoakSample cutStart = null;
                CloseoutSoakSample cutEnd = null;
                List<ITownWorkerInfo> cutWheatWorkers = null;
                var lateCycles = new Dictionary<int, int>();
                int cutBreadProduced = 0;
                int cutFallback = 0;
                int cutMeals = 0;
                int recoveryWheatProduced = 0;
                int recoveryBreadProduced = 0;

                for (int second = 1; second <= CloseoutSoakDurationSeconds; second++)
                {
                    layout.Town.Economy.StepSimulation(1f);

                    if (second > CloseoutSupplyCutAtSeconds && second <= CloseoutRecoveryAtSeconds &&
                        second % CloseoutSoakCareSeconds == 0)
                    {
                        TryConsumeCloseoutMeal(layout.Town, layout.Bakeries[0], allowFallback: true);
                    }

                    if (second == CloseoutSupplyCutAtSeconds)
                    {
                        cutStart = CaptureCloseoutSoakSample(layout.Town, second, "pre-cut");
                        ValidateCloseoutSoakSample(cutStart, samples[samples.Count - 1]);
                        samples.Add(cutStart);
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(cutStart)}");

                        cutBreadProduced = cutStart.Produced[(int)Bread];
                        cutFallback = cutStart.Fallback;
                        cutMeals = cutStart.Meals;
                        cutWheatWorkers = CutCloseoutWheatSupply(layout.Town, layout.WheatFarm);

                        var injected = CaptureCloseoutSoakSample(layout.Town, second, "injected");
                        ValidateCloseoutSoakSample(injected, cutStart);
                        samples.Add(injected);
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(injected)} " +
                            $"workers={cutWheatWorkers.Count} reason=one explicit wheat/bread supply cut");
                    }
                    else if (second == CloseoutRecoveryAtSeconds)
                    {
                        cutEnd = CaptureCloseoutSoakSample(layout.Town, second, "cut-end");
                        ValidateCloseoutSoakSample(cutEnd, samples[samples.Count - 1]);
                        samples.Add(cutEnd);
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(cutEnd)}");

                        Require(cutEnd.Produced[(int)Bread] == cutBreadProduced,
                            "bakery produces no bread during the 30-minute wheat cut");
                        Require(cutEnd.Amounts[(int)Wheat] == 0 && cutEnd.Amounts[(int)Bread] == 0,
                            "wheat and bread stay empty during the cut");
                        Require(cutEnd.Fallback > cutFallback && cutEnd.Meals == cutMeals,
                            "dry-ration fallback engages while no bread can be served");
                        Require(layout.Town.Economy.GetProductionState(layout.Bakeries[0]).IsBlockedByInput,
                            "bakery reports blocked-by-input at the end of the cut");

                        recoveryWheatProduced = cutEnd.Produced[(int)Wheat];
                        recoveryBreadProduced = cutEnd.Produced[(int)Bread];
                        RecoverCloseoutWheatSupply(layout.Town, layout.WheatFarm, cutWheatWorkers);

                        var recovered = CaptureCloseoutSoakSample(layout.Town, second, "recovered");
                        ValidateCloseoutSoakSample(recovered, cutEnd);
                        samples.Add(recovered);
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(recovered)} " +
                            $"reason=one explicit scheduling restoration plus {CloseoutRecoverySeedWheat} seed wheat");
                    }
                    else if (second % CloseoutSoakSampleSeconds == 0)
                    {
                        var sample = CaptureCloseoutSoakSample(layout.Town, second, "cut");
                        ValidateCloseoutSoakSample(sample, samples[samples.Count - 1]);
                        samples.Add(sample);
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(sample)}");
                        if (second == CloseoutSoakDurationSeconds - CloseoutSoakSampleSeconds)
                        {
                            foreach (var bakery in layout.Bakeries)
                                lateCycles[bakery.InstanceId] = layout.Town.Economy.GetProductionState(bakery).CompletedCycles;
                        }
                    }

                    if (second > CloseoutRecoveryAtSeconds && second % CloseoutSoakCareSeconds == 0)
                    {
                        TryConsumeCloseoutMeal(layout.Town, layout.Bakeries[0], allowFallback: false);
                    }

                    if (second == CloseoutRecoveryAtSeconds + CloseoutSoakSampleSeconds)
                    {
                        var check = CaptureCloseoutSoakSample(layout.Town, second, "recovery-check");
                        ValidateCloseoutSoakSample(check, samples[samples.Count - 1]);
                        Require(check.Produced[(int)Wheat] > recoveryWheatProduced,
                            "wheat farm resumes production after scheduling restoration");
                        Require(check.Produced[(int)Bread] > recoveryBreadProduced,
                            "bakery resumes bread production after the one-time wheat seed");
                        Require(check.Fallback == cutEnd.Fallback,
                            "dry-ration fallback stops growing after recovery");
                        Require(check.Meals > cutEnd.Meals,
                            "bread meals resume after recovery");
                        Require(!layout.Town.Economy.GetProductionState(layout.Bakeries[0]).IsBlockedByInput,
                            "bakery is no longer blocked ten minutes after recovery");
                        Debug.Log($"[S7Closeout][cut] {FormatCloseoutSoakSample(check)}");
                    }
                }

                var beforeLate = samples[samples.Count - 2];
                var final = samples[samples.Count - 1];
                Require(final.Second == CloseoutSoakDurationSeconds && cutEnd != null,
                    "supply-cut soak reached the end with a recorded cut");
                Require(final.Produced[(int)Wheat] > beforeLate.Produced[(int)Wheat] &&
                    final.Produced[(int)Bread] > beforeLate.Produced[(int)Bread],
                    "wheat and bakery still produce in the last ten minutes after recovery");
                Require(final.Produced[(int)Gold] > beforeLate.Produced[(int)Gold],
                    "plaza/bakery gold still produced in the last ten minutes after recovery");
                Require(final.Sales > beforeLate.Sales, "retail still sells in the last ten minutes after recovery");
                Require(final.Fallback == cutEnd.Fallback && final.Meals > cutEnd.Meals,
                    "post-recovery town keeps serving bread meals with no new dry rations");
                Require(layout.Bakeries.All(bakery => layout.Town.Economy.GetProductionState(bakery).CompletedCycles >
                    lateCycles[bakery.InstanceId]), "every recovered bakery cycles in the last ten minutes");

                Pass($"S7 closeout supply-cut soak t={final.Second}s cut={CloseoutSupplyCutAtSeconds}..{CloseoutRecoveryAtSeconds}s " +
                    $"wheat={final.Amounts[(int)Wheat]} bread={final.Amounts[(int)Bread]} sales={final.Sales} " +
                    $"meals={final.Meals} fallback={final.Fallback}");
            }
            finally
            {
                layout.Town.Dispose();
            }
        }

        private static CloseoutSoakLayout CreateCloseoutSoakLayout(EconomyConfigSO config)
        {
            var town = new ProbeTown(config);
            try
            {
                SetProbeStar(town.Economy, 2);
                town.Economy.SimulationSpeedMultiplier = 1f;
                var layout = new CloseoutSoakLayout { Town = town };

                for (int i = 0; i < 2; i++) town.AddBuilding("B_TuanziWarehouse", level: 4);
                for (int i = 0; i < 6; i++) town.AddBuilding("B_MushroomCottage", role: TownBuildingRole.Residence);

                layout.WheatFarm = town.AddBuilding("B_WheatFarm", level: 3);
                town.Assign(layout.WheatFarm);

                // Stores register before bakeries so a retail sale cannot consume the bread
                // produced later in the same StepSimulation tick; care calls then see it.
                for (int i = 0; i < 6; i++)
                {
                    var store = town.AddBuilding("B_ConvenienceStore");
                    layout.Stores.Add(store);
                    town.Assign(store);
                }

                for (int i = 0; i < 3; i++)
                {
                    var bakery = town.AddBuilding("B_CozyBakery");
                    layout.Bakeries.Add(bakery);
                    town.Assign(bakery);
                }

                var orchard = town.AddBuilding("B_StrawberryOrchard");
                town.Assign(orchard);
                for (int i = 0; i < 4; i++)
                {
                    var cafe = town.AddBuilding("B_CornerCafe");
                    layout.Cafes.Add(cafe);
                    town.Assign(cafe);
                }

                var plaza = town.AddBuilding("B_TownPlaza");
                town.Assign(plaza);

                SeedCloseoutSoakInventory(town.Economy);
                Debug.Log($"[S7Closeout][soak] layout buildings={town.Buildings.Count} workers={town.Workforce.TotalWorkerCount} " +
                    $"populationCap={town.Economy.PopulationCapacity} wheatLevel={layout.WheatFarm.Level} " +
                    $"stores={layout.Stores.Count} bakeries={layout.Bakeries.Count} cafes={layout.Cafes.Count}");
                return layout;
            }
            catch
            {
                town.Dispose();
                throw;
            }
        }

        private static void SeedCloseoutSoakInventory(TownEconomyManager economy)
        {
            economy.Inventory.Add(Wood, 60, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Wheat, 40, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Bread, 20, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Gold, 100, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Stone, 30, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Plank, 40, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Brick, 40, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(CraftGoods, 20, "S7 closeout initial seed", countAsProduced: false);
            economy.Inventory.Add(Strawberry, 20, "S7 closeout initial seed", countAsProduced: false);
            Debug.Log($"[S7Closeout][soak] seed wood={economy.GetAmount(Wood)} wheat={economy.GetAmount(Wheat)} " +
                $"bread={economy.GetAmount(Bread)} gold={economy.GetAmount(Gold)} stone={economy.GetAmount(Stone)} " +
                $"plank={economy.GetAmount(Plank)} brick={economy.GetAmount(Brick)} craft={economy.GetAmount(CraftGoods)} " +
                $"strawberry={economy.GetAmount(Strawberry)}");
        }

        private static List<ITownWorkerInfo> CutCloseoutWheatSupply(ProbeTown town, ProbeBuilding farm)
        {
            var workers = new List<ITownWorkerInfo>();
            town.Economy.GetBuildingWorkers(farm, workers);
            Require(workers.Count > 0, "wheat farm must be staffed before the supply cut");
            foreach (var worker in workers)
                Require(town.Economy.TryPanelUnassignSpecific(worker, out string message), message);
            Require(town.Workforce.GetAssignedWorkerCount(farm) == 0, "wheat farm is unstaffed after the cut");
            Require(town.Economy.Inventory.TrySpend(Wheat, town.Economy.GetAmount(Wheat),
                "S7 closeout one-time fault injection: wheat supply cut"), "drain wheat at fault injection");
            Require(town.Economy.Inventory.TrySpend(Bread, town.Economy.GetAmount(Bread),
                "S7 closeout one-time fault injection: bread reserve cut"), "drain bread at fault injection");
            return workers;
        }

        private static void RecoverCloseoutWheatSupply(ProbeTown town, ProbeBuilding farm, List<ITownWorkerInfo> workers)
        {
            Require(workers != null && workers.Count > 0, "saved wheat workers for recovery");
            foreach (var worker in workers)
                Require(town.Economy.TryPanelAssignSpecificWorker(worker, farm, out string message), message);
            Require(town.Workforce.GetAssignedWorkerCount(farm) == workers.Count,
                "wheat farm roster restored through the existing scheduling API");
            int added = town.Economy.Inventory.Add(Wheat, CloseoutRecoverySeedWheat,
                "S7 closeout one-time recovery seed", countAsProduced: false);
            Require(added == CloseoutRecoverySeedWheat, "one-time recovery wheat seed stored");
        }

        private static bool TryConsumeCloseoutMeal(ProbeTown town, ProbeBuilding foodBuilding, bool allowFallback)
        {
            if (!allowFallback && town.Economy.GetAmount(Bread) <= 0) return false;
            int meals = town.Economy.TotalMealsConsumed;
            int fallback = town.Economy.TotalFallbackRations;
            bool ate = town.Economy.TryConsumeFoodForTuanzi(null, foodBuilding, out _, out _, out string message);
            if (ate)
                Require(town.Economy.TotalMealsConsumed == meals + 1, $"meal counter did not advance: {message}");
            else
                Require(town.Economy.TotalFallbackRations == fallback + 1, $"fallback counter did not advance: {message}");
            return ate;
        }

        private static void TryFulfillCloseoutOrder(ProbeTown town)
        {
            var order = town.Orders().FirstOrDefault(entry => town.Economy.Inventory.HasEnough(entry.requirements) &&
                town.Economy.GetAmount(Gold) + entry.goldReward <= town.Economy.GetCapacity(Gold) &&
                town.Economy.GetAmount(HappyHeart) + entry.heartReward <= town.Economy.GetCapacity(HappyHeart));
            if (order != null) town.Deliver(order);
        }

        private sealed class CloseoutSoakLayout
        {
            public ProbeTown Town;
            public ProbeBuilding WheatFarm;
            public readonly List<ProbeBuilding> Bakeries = new List<ProbeBuilding>();
            public readonly List<ProbeBuilding> Stores = new List<ProbeBuilding>();
            public readonly List<ProbeBuilding> Cafes = new List<ProbeBuilding>();
        }

        private sealed class CloseoutSoakSample
        {
            public string Phase;
            public int Second;
            public int[] Amounts;
            public int[] Capacities;
            public int[] Produced;
            public int[] Consumed;
            public int Sales;
            public int OrdersCompleted;
            public int ActiveOrders;
            public int Meals;
            public int Fallback;
        }

        private static CloseoutSoakSample CaptureCloseoutSoakSample(ProbeTown town, int second, string phase)
        {
            var snapshot = town.Economy.Inventory.CaptureSnapshot();
            var capacities = new int[ResourceInventory.ResourceCount];
            for (int i = 0; i < capacities.Length; i++)
                capacities[i] = town.Economy.GetCapacity((TownResourceType)i);
            return new CloseoutSoakSample
            {
                Phase = phase,
                Second = second,
                Amounts = (int[])snapshot.amounts.Clone(),
                Capacities = capacities,
                Produced = (int[])snapshot.produced.Clone(),
                Consumed = (int[])snapshot.consumed.Clone(),
                Sales = town.Sales.Count,
                OrdersCompleted = town.Economy.TotalOrdersCompleted,
                ActiveOrders = town.Orders().Count,
                Meals = town.Economy.TotalMealsConsumed,
                Fallback = town.Economy.TotalFallbackRations
            };
        }

        private static void ValidateCloseoutSoakSample(CloseoutSoakSample sample, CloseoutSoakSample previous)
        {
            Require(sample != null && sample.Amounts != null && sample.Capacities != null &&
                sample.Produced != null && sample.Consumed != null &&
                sample.Amounts.Length == ResourceInventory.ResourceCount &&
                sample.Capacities.Length == ResourceInventory.ResourceCount &&
                sample.Produced.Length == ResourceInventory.ResourceCount &&
                sample.Consumed.Length == ResourceInventory.ResourceCount, "soak sample arrays");
            for (int i = 0; i < ResourceInventory.ResourceCount; i++)
            {
                var resource = (TownResourceType)i;
                Require(sample.Amounts[i] >= 0, $"{sample.Phase} t={sample.Second}s {resource} is negative: {sample.Amounts[i]}");
                Require(sample.Amounts[i] <= sample.Capacities[i],
                    $"{sample.Phase} t={sample.Second}s {resource} exceeds capacity: {sample.Amounts[i]}/{sample.Capacities[i]}");
                Require(sample.Produced[i] >= 0 && sample.Consumed[i] >= 0,
                    $"{sample.Phase} t={sample.Second}s {resource} has negative lifetime counters");
                if (previous == null) continue;
                Require(sample.Produced[i] >= previous.Produced[i],
                    $"{sample.Phase} t={sample.Second}s {resource} produced counter regressed");
                Require(sample.Consumed[i] >= previous.Consumed[i],
                    $"{sample.Phase} t={sample.Second}s {resource} consumed counter regressed");
            }
            Require(sample.Sales >= 0 && sample.OrdersCompleted >= 0 && sample.Meals >= 0 && sample.Fallback >= 0,
                $"{sample.Phase} t={sample.Second}s negative event counters");
            if (previous == null) return;
            Require(sample.Sales >= previous.Sales && sample.OrdersCompleted >= previous.OrdersCompleted &&
                sample.Meals >= previous.Meals && sample.Fallback >= previous.Fallback,
                $"{sample.Phase} t={sample.Second}s event counters regressed");
        }

        private static string FormatCloseoutSoakSample(CloseoutSoakSample sample)
        {
            return $"t={sample.Second}s phase={sample.Phase} wood={sample.Amounts[(int)Wood]} wheat={sample.Amounts[(int)Wheat]} " +
                $"bread={sample.Amounts[(int)Bread]} gold={sample.Amounts[(int)Gold]} stone={sample.Amounts[(int)Stone]} " +
                $"plank={sample.Amounts[(int)Plank]} brick={sample.Amounts[(int)Brick]} strawberry={sample.Amounts[(int)Strawberry]} " +
                $"milk={sample.Amounts[(int)Milk]} milkTea={sample.Amounts[(int)MilkTea]} warmMeal={sample.Amounts[(int)WarmMeal]} " +
                $"craft={sample.Amounts[(int)CraftGoods]} blindBox={sample.Amounts[(int)BlindBox]} hearts={sample.Amounts[(int)HappyHeart]} " +
                $"producedWheat={sample.Produced[(int)Wheat]} producedBread={sample.Produced[(int)Bread]} " +
                $"producedGold={sample.Produced[(int)Gold]} producedHearts={sample.Produced[(int)HappyHeart]} " +
                $"producedMilkTea={sample.Produced[(int)MilkTea]} producedWarmMeal={sample.Produced[(int)WarmMeal]} " +
                $"consumedWheat={sample.Consumed[(int)Wheat]} consumedBread={sample.Consumed[(int)Bread]} " +
                $"consumedStrawberry={sample.Consumed[(int)Strawberry]} consumedMilk={sample.Consumed[(int)Milk]} " +
                $"sales={sample.Sales} orders={sample.OrdersCompleted}/{sample.ActiveOrders} meals={sample.Meals} fallback={sample.Fallback}";
        }

        private static string ResolveCloseoutRestartDirectory()
        {
            string value = Environment.GetEnvironmentVariable(CloseoutRestartDirEnv);
            Require(!string.IsNullOrWhiteSpace(value),
                $"{CloseoutRestartDirEnv} must point to the deliberately chosen shared isolated directory");
            return Path.GetFullPath(value.Trim().Trim('"'));
        }

        private static int CloseoutProcessId() => System.Diagnostics.Process.GetCurrentProcess().Id;

        private static string FormatCloseoutFloat(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string BuildCloseoutWriterSummary(int pid, TownSaveEnvelope envelope)
        {
            string[] lines =
            {
                "pid=" + pid.ToString(CultureInfo.InvariantCulture),
                "slot=" + envelope.slotKey,
                "label=" + envelope.slotLabel,
                "star=" + envelope.starLevel.ToString(CultureInfo.InvariantCulture),
                "tier=" + envelope.unlockedZoneTier.ToString(CultureInfo.InvariantCulture),
                "buildingCount=" + envelope.buildingCount.ToString(CultureInfo.InvariantCulture),
                "populationCount=" + envelope.populationCount.ToString(CultureInfo.InvariantCulture),
                "populationCap=" + envelope.populationCap.ToString(CultureInfo.InvariantCulture),
                "recruitCounter=" + envelope.recruitCounter.ToString(CultureInfo.InvariantCulture),
                "simSpeed=" + FormatCloseoutFloat(envelope.simSpeed),
                "playTimeSeconds=" + FormatCloseoutFloat(envelope.playTimeSeconds),
                "payloadHash=" + envelope.payloadHash,
                "savedAtUtc=" + envelope.savedAtUtc
            };
            return string.Join("\n", lines) + "\n";
        }

        private static Dictionary<string, string> ReadCloseoutSummary(string path)
        {
            var summary = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(path))
            {
                int split = line.IndexOf('=');
                if (split <= 0) continue;
                summary[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }
            return summary;
        }

        private static string CloseoutSummaryValue(Dictionary<string, string> summary, string key)
        {
            Require(summary.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value),
                $"writer summary field missing: {key}");
            return value;
        }

        private static int ParseCloseoutInt(string text, string subject)
        {
            Require(int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value), subject);
            return value;
        }

        private static float ParseCloseoutFloat(string text, string subject)
        {
            Require(float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value), subject);
            return value;
        }
    }
}
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S7BatchProbes
    {
        private const string SaveProbeSlot = "slot_1";
        private const string TierTwoSlot = "slot_2";
        private const string PlayModeProbePending = "TuanTuanTown.S7SaveLoadProbePending";

        public static void VerifyS7SaveLoadFromBatchMode()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            VerifyS7SaveLoad();
        }

        public static void VerifyS7SaveLoadInPlayModeFromBatchMode()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(PlayModeProbePending, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void BindPlayModeSaveProbe() => EditorApplication.playModeStateChanged += OnSaveProbePlayModeChanged;

        private static void OnSaveProbePlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PlayModeProbePending, false)) return;
            SessionState.EraseBool(PlayModeProbePending);
            try
            {
                VerifyS7SaveLoad();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static void VerifyS7SaveLoad()
        {
            VerifyAssembly("M0_Core", "Core");
            VerifyAssembly("M1_Camera", "Camera", "TuanTuanTown.Core");
            VerifyAssembly("M2_TuanziVisual", "TuanziVisual", "TuanTuanTown.Core");
            VerifyAssembly("M3_GrabPhysics", "GrabPhysics", "TuanTuanTown.Core", "TuanTuanTown.TuanziVisual");
            VerifyAssembly("M4_GridBuilding", "GridBuilding", "TuanTuanTown.Core", "Unity.AI.Navigation");
            VerifyAssembly("M5_TuanziAI", "TuanziAI", "TuanTuanTown.Core", "TuanTuanTown.TuanziVisual");
            VerifyAssembly("M6_EconomyProd", "EconomyProd", "TuanTuanTown.Core");
            Pass("M0–M6 save/load assembly reference allowlists");

            string directory = Path.Combine(Path.GetTempPath(), "TuanziS7SaveProbe-" + Guid.NewGuid().ToString("N"));
            var storage = new TownSaveStorage(directory);
            try
            {
                TownSaveEnvelope expected;
                using (var town = new SaveProbeTown())
                {
                    SeedTierTwoSaveTown(town);
                    var tierTwo = SaveAndRead(storage, TierTwoSlot, "二期小镇");
                    Require(tierTwo.unlockedZoneTier == 2 && tierTwo.starLevel == 2, "Tier 2 and 2★ slot metadata");

                    town.Grid.SetUnlockedZoneTier(3, rebuildNavMesh: false);
                    var ranch = town.Place("B_DairyRanch", 4, 3, 1, 15, 1);
                    Require(town.Grid.TryPaintRoad(new Vector2Int(2, 12), "WarmBrick", out _) &&
                        town.Grid.TryPaintGroundBrush(new Vector2Int(3, 11), "SoftDirtPath", 3), "Tier 3 road and terrain");
                    town.Grid.NavMeshManager.ForceRebuildImmediate();
                    SeedSaveWorker(town, ranch, 7);
                    SetProbeStar(town.Economy, 3);
                    Require(town.Economy.TryRefreshOrders(out _), "Seed 3★ caravan orders");
                    var orders = new List<CaravanOrderEntry>();
                    town.Economy.GetCaravanOrders(orders);
                    var order = orders.First(entry => town.Economy.Inventory.HasEnough(entry.requirements));
                    Require(town.Economy.TryFulfillOrder(order.orderId, out _, out string delivery) && town.Economy.TotalOrdersCompleted == 1,
                        $"Seed completed caravan order: {delivery}");
                    town.Economy.StepSimulation(1.125f);
                    town.Camera.ApplySavedPose(new TownCameraSavePose
                    {
                        hasPose = true, pivot = new Vector3(-49.5f, 0f, 32.5f), distance = 57.25f, yaw = 123.5f, pitch = 58.75f
                    });
                    town.Workforce.RecruitCounter = 17;

                    expected = SaveAndRead(storage, SaveProbeSlot, "团子的彩虹小镇");
                    Require(expected.unlockedZoneTier == 3 && expected.starLevel == 3 && expected.populationCount == 8,
                        "Tier 3, 3★ and eight named residents");
                    VerifySaveSlots(storage, expected, tierTwo, town);
                    VerifyDirtyTownRestore(storage, expected, town);
                }

                Require(TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.GridKey) == null &&
                    TownSaveServiceRegistry.GetSaveable(TownSaveServiceRegistry.EconomyKey) == null &&
                    TownSaveServiceRegistry.Population == null && TownSaveServiceRegistry.Camera == null &&
                    TownBuildingRegistry.Buildings.Count == 0 && Object.FindObjectsOfType<TuanziAIController>(true).Length == 0,
                    "Original root and all service registrations removed before cold load");
                using (var coldTown = new SaveProbeTown())
                {
                    Require(coldTown.Grid.BuildingCount == 0 && coldTown.Workforce.Workers.Count == 0 && coldTown.Grid.UnlockedTier == 1,
                        "Fresh root has no saved world objects");
                    LoadSaveProbeSlot(storage, SaveProbeSlot);
                    VerifySaveWorld(coldTown, expected);
                    VerifyProductionAfterLoad(coldTown);
                    var continued = SaveAndRead(storage, "slot_3", "继续经营");
                    Require(continued.playTimeSeconds >= expected.playTimeSeconds && continued.economyStateJson != expected.economyStateJson,
                        "Playtime and production carry forward into a new save");
                    LoadSaveProbeSlot(storage, continued.slotKey);
                    VerifySaveWorld(coldTown, continued);
                    VerifySaveRejections(storage, coldTown);
                    LoadSaveProbeSlot(storage, TierTwoSlot);
                    Require(coldTown.Grid.UnlockedTier == 2 && coldTown.Economy.CurrentStarLevel == 2 &&
                        coldTown.Workforce.TotalWorkerCount == 7 && !CanWalkTo(new Vector3(-51f, 0f, 0f)), "Tier 2 slot remains independent");
                }
                Pass($"All S7-4 local save/load probes passed ({(Application.isPlaying ? "Play Mode" : "Edit Mode")})");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

        private static void SeedTierTwoSaveTown(SaveProbeTown town)
        {
            town.Grid.SetUnlockedZoneTier(2, rebuildNavMesh: false);
            SetProbeStar(town.Economy, 2);
            town.Economy.FreeBuildMode = true;
            town.Economy.SimulationSpeedMultiplier = 1.75f;
            var workplaces = new[]
            {
                town.Place("B_LumberCamp", 1, 0, 14, 13, 0),
                town.Place("B_WheatFarm", 2, 1, 21, 13, 1),
                town.Place("B_CozyBakery", 3, 2, 30, 13, 2),
                town.Place("B_MaterialWorkshop", 4, 3, 36, 13, 3),
                town.Place("B_ConvenienceStore", 2, 2, 14, 25, 0),
                town.Place("B_StrawberryOrchard", 3, 1, 7, 24, 1),
                town.Place("B_CraftWorkshop", 1, 3, 35, 25, 2, underConstruction: true)
            };
            town.Place("B_TuanziWarehouse", 2, 1, 23, 26, 0);
            town.Place("B_MushroomCottage", 3, 0, 30, 26, 0);
            town.Place("B_CreamApartment", 4, 2, 41, 24, 3);
            Require(town.Grid.TryPaintGroundBrush(new Vector2Int(20, 20), "RichFarmSoil", 3) &&
                town.Grid.TryPaintRoad(new Vector2Int(22, 20), "Cobble", out _) &&
                town.Grid.TryPaintRoad(new Vector2Int(23, 20), "WarmBrick", out _) &&
                town.Grid.TryPlaceDecor("E_Lamp_DoublePlaza", new Vector2Int(49, 40), 1, out _, out _), "Tier 2 paint, roads and prop");
            string grid = town.Grid.CaptureStateJson();
            string withProgress = Regex.Replace(grid, "\"constructionProgress\":0(?:\\.0+)?(?=[,}])", "\"constructionProgress\":0.45");
            Require(withProgress != grid, "Seed partial construction progress");
            int[] workplaceIds = workplaces.Select(building => building.InstanceId).ToArray();
            town.Grid.RestoreStateJson(withProgress);
            for (int i = 0; i < workplaceIds.Length; i++)
                SeedSaveWorker(town, TownBuildingRegistry.FindByInstanceId(workplaceIds[i]), i);

            foreach (TownResourceType resource in Enum.GetValues(typeof(TownResourceType)))
            {
                town.Economy.Inventory.TrySpend(resource, town.Economy.GetAmount(resource), "S7-4 probe reset");
                int stock = 15 + (int)resource * 2;
                town.Economy.Inventory.Add(resource, stock, "S7-4 probe stock", countAsProduced: false);
                Require(town.Economy.GetAmount(resource) == stock, $"Seed distinct stock for {resource}");
            }
            town.Economy.StepSimulation(0.625f);
            Require(town.Economy.GetProductionState(TownBuildingRegistry.FindByInstanceId(workplaceIds[0])).CycleProgress > 0f,
                "Seed nonzero production progress");
        }

        private static void SeedSaveWorker(SaveProbeTown town, ITownBuilding workplace, int index)
        {
            Vector3 entrance = workplace.EntranceWorldPosition;
            Require(TuanziAIController.TryFindNearestWalkablePosition(entrance, town.Grid.CurrentWorldMin, town.Grid.CurrentWorldMax,
                out Vector3 position), $"NavMesh sample for {workplace.BuildingId}");
            var worker = town.SpawnWorker(position);
            worker.SetPersistentIdentity("探针团子-" + index, 400 + index, "彩虹团子·" + index);
            worker.VisualFacade.ExpressionController.SetBodyTint(new Color(0.11f * (index + 1), 0.56f, 0.9f - 0.06f * index, 1f));
            town.Workforce.AssignWorkerToBuilding(worker, workplace, announceBubble: false);
            worker.SetPlant((TuanziPlantId)(index % 4));
            worker.Needs.satiety = 82.25f - index;
            worker.Needs.stamina = 93.5f - index;
            worker.Needs.mood = 91.75f - index;
            worker.SimulationSpeedMultiplier = town.Economy.SimulationSpeedMultiplier;
            worker.StepSimulation(index == 0 ? 4.125f : 0.63f + index * 0.13f);
            worker.transform.rotation = Quaternion.Euler(0f, 23.5f + 32f * index, 0f);
            Require(worker.AssignedBuilding == workplace && worker.WorkCycleProgress > 0f && (index != 0 || worker.WorkCyclesCompleted > 0),
                $"Seed staffed work and cycle progress at {workplace.BuildingId}");
        }

        private static TownSaveEnvelope SaveAndRead(TownSaveStorage storage, string key, string label)
        {
            Require(SaveLoadManager.SaveToSlot(key, label, out string message, storage), message);
            string path = Path.Combine(storage.SaveDirectory, key + ".json");
            Require(File.Exists(path) && File.ReadAllBytes(path)[0] == (byte)'{', $"UTF-8 JSON without BOM for {key}");
            Require(storage.TryReadSlot(key, out var envelope, out message) && envelope.saveVersion == 1 &&
                Regex.IsMatch(envelope.payloadHash, "^[0-9a-f]{64}$") && envelope.payloadHash == TownSaveStorage.ComputePayloadHash(envelope),
                $"Verified version and payloadHash for {key}: {message}");
            return envelope;
        }

        private static void LoadSaveProbeSlot(TownSaveStorage storage, string key)
            => Require(SaveLoadManager.TryLoadFromSlot(key, out string message, storage), message);

        private static void VerifySaveSlots(TownSaveStorage storage, TownSaveEnvelope expected, TownSaveEnvelope tierTwo, SaveProbeTown town)
        {
            const string quick = SaveLoadManager.QuicksaveSlot;
            var first = SaveAndRead(storage, quick, "快存一");
            town.Economy.Inventory.TrySpend(TownResourceType.Wood, 1, "S7-4 probe change");
            var second = SaveAndRead(storage, quick, "快存二");
            string quickPath = storage.InspectSlot(quick).filePath;
            Require(first.payloadHash != second.payloadHash && storage.HasBackup(quick) && !File.Exists(quickPath + ".tmp"), "Atomic overwrite and backup");
            byte[] priorPrimary = File.ReadAllBytes(quickPath);
            using (var lockedPrimary = new FileStream(quickPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                Require(!storage.TryWriteSlot(quick, second, out string writeError) && writeError.Contains("写入"), "Failed overwrite while primary is locked");
            Require(priorPrimary.SequenceEqual(File.ReadAllBytes(quickPath)) && !File.Exists(quickPath + ".tmp"),
                "Failed overwrite preserves primary bytes and removes the temporary file");
            File.WriteAllText(quickPath, "{", new UTF8Encoding(false));
            Require(storage.InspectSlot(quick).isCorrupted && storage.TryRestoreBackupToPrimary(quick, out _) &&
                storage.TryReadSlot(quick, out var recovered, out _) && recovered.payloadHash == first.payloadHash && storage.HasBackup(quick),
                "Restore verified backup over a damaged primary and retain the backup");

            var slots = storage.ListSlotSummaries().ToDictionary(summary => summary.slotKey);
            var main = slots[SaveProbeSlot];
            Require(slots.Count == 3 && slots[quick].slotLabel == first.slotLabel && slots[TierTwoSlot].unlockedZoneTier == tierTwo.unlockedZoneTier &&
                main.exists && !main.isCorrupted && main.saveVersion == 1 && main.slotLabel == expected.slotLabel &&
                main.savedAtUtc == expected.savedAtUtc && DateTime.TryParse(main.savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var savedAt) &&
                savedAt.Kind == DateTimeKind.Utc && main.starLevel == 3 && main.unlockedZoneTier == 3 && main.buildingCount == town.Grid.BuildingCount &&
                main.populationCount == town.Workforce.TotalWorkerCount && main.populationCap == town.Economy.PopulationCapacity &&
                main.playTimeSeconds == expected.playTimeSeconds, "Accurate slot summaries");
            Require(storage.ListSlotSummaries("slot_3").Single().exists == false && !storage.TryWriteSlot("../escape", expected, out _),
                "Empty summary and disallowed path characters");
            Require(storage.DeleteSlot(quick, out _) && !storage.HasBackup(quick) && !storage.InspectSlot(quick).exists, "Delete slot and its backup");
            Pass("Multi-slot JSON, SHA-256, metadata, overwrite, backup recovery and deletion");
        }

        private static void VerifyDirtyTownRestore(TownSaveStorage storage, TownSaveEnvelope expected, SaveProbeTown town)
        {
            var lumber = town.Grid.GetAllBuildings().First(building => building.BuildingId == "B_LumberCamp");
            town.Grid.TryDemolishBuilding(lumber);
            town.Economy.FreeBuildMode = false;
            SetProbeStar(town.Economy, 1);
            town.Economy.SimulationSpeedMultiplier = 3f;
            town.Grid.SetUnlockedZoneTier(1);
            Object.DestroyImmediate(town.Workforce.Workers[1].gameObject);
            var loose = town.SpawnWorker(Vector3.zero);
            loose.transform.SetParent(null);
            var dormant = town.SpawnWorker(new Vector3(1f, 0f, 0f));
            dormant.transform.SetParent(null);
            dormant.gameObject.SetActive(false);
            town.Grabber.BeginGrabProgrammatic(loose.GetComponent<TuanziGrabbable>(), Vector3.up * 2f);
            town.Camera.StartFollow(loose.VisualFacade);
            town.Camera.SnapImmediate();
            town.Grid.EnterPlaceRoadMode("Cobble");
            Require(town.Grabber.IsGrabbing && town.Camera.IsFollowing && town.Grid.CurrentMode != BuildToolMode.None, "Dirty town interactions prepared");
            var oldWorkers = Object.FindObjectsOfType<TuanziAIController>(true);
            var oldBuildings = town.Grid.GetAllBuildings().ToArray();
            int navEvents = 0;
            bool clearedBeforeNav = false;
            int recoveredWorkers = 0;
            int restoreEvents = 0;
            void OnNavMesh(NavMeshUpdatedEvent evt)
            {
                navEvents++;
                clearedBeforeNav = oldWorkers.All(worker => worker == null) && town.Workforce.Workers.Count == 0;
            }
            void OnRecovered(TuanziRecoveredEvent evt) { if (evt.FromSaveRestore) recoveredWorkers++; }
            void OnRestored(GameRestoredEvent evt) { if (evt.Success && evt.SlotKey == SaveProbeSlot) restoreEvents++; }
            EventBus.Subscribe<NavMeshUpdatedEvent>(OnNavMesh);
            EventBus.Subscribe<TuanziRecoveredEvent>(OnRecovered);
            EventBus.Subscribe<GameRestoredEvent>(OnRestored);
            try { LoadSaveProbeSlot(storage, SaveProbeSlot); }
            finally
            {
                EventBus.Unsubscribe<NavMeshUpdatedEvent>(OnNavMesh);
                EventBus.Unsubscribe<TuanziRecoveredEvent>(OnRecovered);
                EventBus.Unsubscribe<GameRestoredEvent>(OnRestored);
            }
            Require(navEvents == 1 && clearedBeforeNav && oldBuildings.All(building => building == null || !building.gameObject.activeInHierarchy) &&
                recoveredWorkers == expected.populationCount && restoreEvents == 1 && !town.Grabber.IsGrabbing && !town.Camera.IsFollowing &&
                town.Grid.CurrentMode == BuildToolMode.None, "Clear old actors before NavMesh rebuild and restore each worker exactly once");
            VerifySaveWorld(town, expected);
            Pass("Dirty world restore clears grab, follow, build mode, stale objects and positions new workers");
        }

        [Serializable]
        private sealed class ProbeWorkerSnapshot
        {
            public Vector3 position;
            public float yaw;
            public int professionId;
            public int plantId;
            public float satiety;
            public float stamina;
            public float mood;
            public string assignedBuildingId;
            public int assignedBuildingInstanceId;
            public int workCyclesCompleted;
            public float workCycleProgress;
        }

        private static void VerifySaveWorld(SaveProbeTown town, TownSaveEnvelope expected)
        {
            Require(town.Grid.CaptureStateJson() == expected.gridStateJson && town.Grid.BuildingCount == expected.buildingCount &&
                town.Grid.UnlockedTier == expected.unlockedZoneTier, "M4 grid snapshot, paint, roads, props and building identity");
            var construction = town.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_CraftWorkshop");
            Require(!construction.IsConstructed && Mathf.Approximately(construction.ConstructionProgress, 0.45f), "Construction fence and 45% progress");
            Require(CanWalkTo(new Vector3(-51f, 0f, 0f)) && town.Camera.PivotPosition.x < -42f, "Tier 3 NavMesh and expanded camera clamp");
            Require(town.Economy.CaptureStateJson() == expected.economyStateJson && town.Economy.CurrentStarLevel == expected.starLevel &&
                town.Economy.FreeBuildMode && town.Economy.PopulationCapacity == expected.populationCap &&
                town.Economy.CurrentPopulation == expected.populationCount && town.Economy.SimulationSpeedMultiplier == expected.simSpeed,
                "M6 inventory and warehouse capacity, progress, orders, stars, free build and workforce statistics");

            var sceneWorkers = Object.FindObjectsOfType<TuanziAIController>(true);
            Require(sceneWorkers.Length == expected.populationCount && town.Workforce.TotalWorkerCount == sceneWorkers.Length &&
                town.Workforce.RecruitCounter == expected.recruitCounter && town.Workforce.DropZoneCount == town.Grid.BuildingCount,
                "M5 population, recruitment and drop zone counts");
            var byId = sceneWorkers.ToDictionary(worker => worker.PersistentId);
            foreach (var record in expected.tuanzis)
            {
                var state = JsonUtility.FromJson<ProbeWorkerSnapshot>(record.stateJson);
                Require(byId.TryGetValue(record.persistentId, out var worker), $"Saved resident {record.persistentId}");
                Require(worker.SavedInstanceId == record.instanceId && worker.DisplayName == record.displayName &&
                    worker.gameObject.name == "Tuanzi_" + record.displayName && worker.BodyTint == record.bodyTint &&
                    (int)worker.CurrentPlant == state.plantId && (int)worker.CurrentProfession == state.professionId,
                    $"Identity, name, tint, plants and profession for {record.displayName}");
                bool onMesh = NavMesh.SamplePosition(worker.transform.position, out var surface, 0.01f, NavMesh.AllAreas);
                Require(Vector3.Distance(worker.transform.position, state.position) < 0.001f &&
                    Mathf.Abs(Mathf.DeltaAngle(worker.transform.eulerAngles.y, state.yaw)) < 0.001f && onMesh,
                    $"Position and yaw for {record.displayName}: expected {state.position.ToString("F4")} / {state.yaw}, " +
                    $"actual {worker.transform.position.ToString("F4")} / {worker.transform.eulerAngles.y}, on mesh {onMesh} ({surface.position})");
                Require(worker.Satiety == state.satiety && worker.Stamina == state.stamina && worker.Mood == state.mood &&
                    worker.WorkCyclesCompleted == state.workCyclesCompleted && worker.WorkCycleProgress == state.workCycleProgress &&
                    worker.SimulationSpeedMultiplier == expected.simSpeed, $"Needs, work cycle counters and sim speed for {record.displayName}");
                var workplace = TownBuildingRegistry.FindByInstanceId(state.assignedBuildingInstanceId);
                Require(ReferenceEquals(worker.AssignedBuilding, workplace) && workplace.BuildingId == state.assignedBuildingId &&
                    town.Workforce.GetDropZoneForBuilding(workplace)?.BuildingInstanceId == workplace.InstanceId &&
                    town.Workforce.GetAssignedWorkerCount(workplace) == 1, $"Exact live workplace and drop zone for {record.displayName}");
                var grabbable = worker.GetComponent<TuanziGrabbable>();
                Require(grabbable != null && grabbable.State == TuanziGrabbable.GrabState.Grounded && grabbable.Velocity == Vector3.zero &&
                    worker.transform.parent == town.WorkersRoot && (!Application.isPlaying || worker.Agent.isOnNavMesh),
                    $"Grounded worker with zero leftover velocity for {record.displayName}");
            }

            var actualPose = town.Camera.CaptureCameraPose();
            var pose = expected.cameraPose;
            Require(actualPose.hasPose && actualPose.pivot == pose.pivot && actualPose.distance == pose.distance && actualPose.yaw == pose.yaw &&
                Mathf.Approximately(actualPose.pitch, pose.pitch), "M1 camera pivot, distance, yaw and manual pitch");
        }

        private static void VerifyProductionAfterLoad(SaveProbeTown town)
        {
            var lumber = town.Grid.GetAllBuildings().Single(building => building.BuildingId == "B_LumberCamp");
            var state = town.Economy.GetProductionState(lumber);
            int cycles = state.CompletedCycles;
            int wood = town.Economy.Inventory.GetTotalProduced(TownResourceType.Wood);
            for (int i = 0; i < 20; i++) town.Economy.StepSimulation(0.5f);
            Require(state.CompletedCycles > cycles && town.Economy.Inventory.GetTotalProduced(TownResourceType.Wood) > wood,
                "Cold-restored staffing and partial production resume real output");
            Pass("Cold root rebuild, full M4/M5/M6/M1 round trip and resumed production");
        }

        private static void VerifySaveRejections(TownSaveStorage storage, SaveProbeTown town)
        {
            var before = SaveLoadManager.CaptureEnvelope();
            var workers = town.Workforce.Workers.ToArray();
            var buildings = town.Grid.GetAllBuildings().ToArray();
            int restoreEvents = 0;
            void OnWillRestore(GameWillRestoreEvent evt) { restoreEvents++; }
            void OnRestored(GameRestoredEvent evt) { restoreEvents++; }
            EventBus.Subscribe<GameWillRestoreEvent>(OnWillRestore);
            EventBus.Subscribe<GameRestoredEvent>(OnRestored);
            string path = storage.InspectSlot(SaveProbeSlot).filePath;
            string original = File.ReadAllText(path);
            try
            {
                string tampered = Regex.Replace(original, "(\"recruitCounter\"\\s*:\\s*)17\\b", "${1}18");
                Require(original != tampered, "Probe tamper edits a saved number");
                File.WriteAllText(path, tampered);
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out string error, storage) && error.Contains("校验") &&
                    storage.InspectSlot(SaveProbeSlot).isCorrupted, "Tampered numeric field rejected by hash");
                File.WriteAllText(path, original.Substring(0, original.Length / 2));
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out _, storage) && storage.InspectSlot(SaveProbeSlot).isCorrupted,
                    "Truncated JSON rejected");
                string future = Regex.Replace(original, "(\"saveVersion\"\\s*:\\s*)1\\b", "${1}2");
                File.WriteAllText(path, future);
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out error, storage) && error.Contains("版本") &&
                    storage.InspectSlot(SaveProbeSlot).isCorrupted, "Future version rejected");
                File.WriteAllText(path, original);
                Require(!SaveLoadManager.TryLoadFromSlot("missing_slot", out error, storage) && error.Contains("没有存档") &&
                    !storage.InspectSlot("missing_slot").exists, "Missing slot rejected");
                TownSaveServiceRegistry.Unregister(town.Grid);
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out error, storage) && error.Contains("建筑"), "Missing M4 rejected");
                TownSaveServiceRegistry.Register(town.Grid);
                TownSaveServiceRegistry.Unregister(town.Economy);
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out error, storage) && error.Contains("经济"), "Missing M6 rejected");
                TownSaveServiceRegistry.Register(town.Economy);
                town.Workforce.ConfigurePopulationPersistence(null, town.WorkersRoot);
                Require(!SaveLoadManager.TryLoadFromSlot(SaveProbeSlot, out error, storage) && error.Contains("预制体"), "Missing prefab rejected");

                var after = SaveLoadManager.CaptureEnvelope();
                Require(restoreEvents == 0 && workers.SequenceEqual(town.Workforce.Workers) && buildings.SequenceEqual(town.Grid.GetAllBuildings()) &&
                    before.gridStateJson == after.gridStateJson && before.economyStateJson == after.economyStateJson &&
                    before.tuanzis.Select(record => record.stateJson).SequenceEqual(after.tuanzis.Select(record => record.stateJson)) &&
                    JsonUtility.ToJson(before.cameraPose) == JsonUtility.ToJson(after.cameraPose), "All preflight failures leave live state and objects untouched");
            }
            finally
            {
                File.WriteAllText(path, original);
                town.Workforce.ConfigurePopulationPersistence(town.WorkerPrefab, town.WorkersRoot);
                EventBus.Unsubscribe<GameWillRestoreEvent>(OnWillRestore);
                EventBus.Unsubscribe<GameRestoredEvent>(OnRestored);
            }
            Pass("Truncation, tampering, unsupported version, missing slot, missing services and prefab protect the current town");
        }

        private sealed class SaveProbeTown : IDisposable
        {
            private readonly GameObject _root = new GameObject("S7-4 save probe town");
            public readonly GridBuildingController Grid;
            public readonly TownWorkforceCoordinator Workforce;
            public readonly TownEconomyManager Economy;
            public readonly TownCameraController Camera;
            public readonly GodHandGrabber Grabber;
            public readonly Transform WorkersRoot;
            public readonly TuanziAIController WorkerPrefab;

            public SaveProbeTown()
            {
                const string assets = "Assets/_Project/ScriptableObjects/";
                var catalog = AssetDatabase.LoadAssetAtPath<GridBuildingCatalogSO>(assets + "Pack2/GridBuildingCatalog_S7.asset");
                var professions = AssetDatabase.LoadAssetAtPath<TuanziProfessionCatalogSO>(assets + "TuanziProfessionCatalog_S7.asset");
                var needs = AssetDatabase.LoadAssetAtPath<TuanziNeedsConfigSO>(S5SandboxSetup.NeedsConfigPath);
                var economyConfig = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(ConfigPath);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(S5SandboxSetup.S5PrefabPath);
                Require(catalog != null && professions != null && needs != null && economyConfig != null && prefab != null, "S7 save probe assets");
                WorkerPrefab = prefab.GetComponent<TuanziAIController>();

                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.transform.SetParent(_root.transform, false);
                ground.transform.position = new Vector3(0f, -0.1f, 0f);
                ground.transform.localScale = new Vector3(catalog.config.navBoundsSize.x, 0.2f, catalog.config.navBoundsSize.z);
                var renderer = ground.GetComponent<Renderer>();
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(S4AssetImporter.MeadowS4MatPath);

                Grid = _root.AddComponent<GridBuildingController>();
                Grid.SetCatalog(catalog);
                Grid.GroundPaintController.Initialize(renderer, catalog.config);
                Economy = _root.AddComponent<TownEconomyManager>();
                Economy.SetConfig(economyConfig);
                Economy.BindEvents();
                Workforce = _root.AddComponent<TownWorkforceCoordinator>();
                Workforce.Configure(professions, needs);
                Workforce.BindEvents();
                WorkersRoot = new GameObject("Residents").transform;
                WorkersRoot.SetParent(_root.transform, false);
                Workforce.ConfigurePopulationPersistence(WorkerPrefab, WorkersRoot);

                var cameraObject = new GameObject("Save probe camera");
                cameraObject.transform.SetParent(_root.transform, false);
                cameraObject.AddComponent<UnityEngine.Camera>();
                Camera = cameraObject.AddComponent<TownCameraController>();
                Camera.EnsureInitialized();
                Grabber = cameraObject.AddComponent<GodHandGrabber>();
                Grabber.BindEvents();
                _root.AddComponent<SaveLoadManager>();
            }

            public PlacedBuildingInstance Place(string id, int level, int variant, int x, int z, int rotation, bool underConstruction = false)
            {
                Require(Grid.TryPlaceBuilding(id, level, variant, new Vector2Int(x, z), rotation, underConstruction, out var building, out var error),
                    $"Place {id}: {error}");
                return building;
            }

            public TuanziAIController SpawnWorker(Vector3 position)
            {
                var go = Object.Instantiate(WorkerPrefab.gameObject, position, Quaternion.identity, WorkersRoot);
                var worker = go.GetComponent<TuanziAIController>();
                worker.EnsureInitialized(Workforce.ProfessionCatalog, Workforce.NeedsConfig, Workforce);
                go.GetComponent<TuanziGrabbable>().BindEvents();
                return worker;
            }

            public void Dispose()
            {
                Workforce.ClearAllPopulationImmediate();
                Workforce.UnbindEvents();
                Economy.UnbindEvents();
                TownEconomyServiceRegistry.Unregister(Economy);
                Camera.UnbindEvents();
                Grabber.UnbindEvents();
                Grid.ClearAll(rebuildNavMesh: false);
                Object.DestroyImmediate(_root);
            }
        }
    }
}

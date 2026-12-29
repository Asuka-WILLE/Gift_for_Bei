using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Sandbox.S6;
using TuanTuanTown.TuanziAI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Editor
{
    public static partial class S7BatchProbes
    {
        private const string ConfigPath = "Assets/_Project/ScriptableObjects/EconomyConfig_S7.asset";

        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string[] references;
            public string[] precompiledReferences;
        }

        public static void CreateS7EconomyConfigAndVerifyFromBatchMode()
        {
            try
            {
                VerifyS7();
                VerifyS7ZoneUnlockFromBatchMode();
                VerifyS7SaveLoadFromBatchMode();
            }
            finally
            {
                if (Environment.GetCommandLineArgs().Contains("-s7WithS4Review"))
                    S4AutomatedReview.VerifyOnlyFromBatchMode();

                if (Environment.GetCommandLineArgs().Contains("-s7WithLegacyReviews"))
                {
                    S6AutomatedReview.VerifyOnlyFromBatchMode();
                    S5AutomatedReview.VerifyOnlyFromBatchMode();
                }
            }
        }

        private static void VerifyS7()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var config = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EconomyConfigSO>();
                config.PopulateDefaultS7Defaults();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            else
            {
                config.PopulateDefaultS7Defaults();
                EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();

            VerifyAssembly("M0_Core", "Core");
            VerifyAssembly("M5_TuanziAI", "TuanziAI", "TuanTuanTown.Core", "TuanTuanTown.TuanziVisual");
            VerifyAssembly("M6_EconomyProd", "EconomyProd", "TuanTuanTown.Core");
            Pass("M0, M5 and M6 assembly reference allowlists");
            VerifyConfig(config);

            using (var town = new ProbeTown(config))
            {
                VerifyCaravanAtStar1(town);
                VerifyStar1AndScheduling(town);
                VerifyStar2AndRetail(town, config);
                VerifyStar3AndCare(town);
                VerifySave(town);
            }
            Pass("All S7 probes passed");
        }

        private static void VerifyAssembly(string module, string assembly, params string[] references)
        {
            string path = Path.Combine(Application.dataPath, "_Project", "Scripts", module, $"TuanTuanTown.{assembly}.asmdef");
            var definition = JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
            Require((definition.references ?? Array.Empty<string>()).OrderBy(x => x).SequenceEqual(references.OrderBy(x => x)) &&
                (definition.precompiledReferences == null || definition.precompiledReferences.Length == 0), $"{module} assembly reference allowlist");
        }

        private static void VerifyConfig(EconomyConfigSO config)
        {
            Require(config.enableMultiStarProgression && config.resources.Length == 14 && ResourceInventory.ResourceCount == 14,
                "S7 resource count and progression flag");
            var resources = config.resources.Select(spec => (int)spec.resource).OrderBy(id => id);
            Require(resources.SequenceEqual(Enumerable.Range(0, 14)), "All resource slots are unique and contiguous");
            foreach (TownResourceType type in Enum.GetValues(typeof(TownResourceType)))
                Require(ResourceAmount.GetDisplayName(type) != type.ToString(), $"Display name for {type}");

            string[] folders = { "Assets/_Project/ScriptableObjects/Pack1/Buildings", "Assets/_Project/ScriptableObjects/Pack2/Buildings" };
            var definitions = AssetDatabase.FindAssets("t:BuildingDefinitionSO", folders)
                .Select(guid => AssetDatabase.LoadAssetAtPath<BuildingDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Require(definitions.Length == 17 && config.buildingRules.Length == 17, "17 building definitions and economy rules");
            foreach (var definition in definitions)
            {
                var rule = config.FindRule(definition.buildingId);
                Require(rule != null && rule.unlockStar == definition.unlockStar && rule.buildCost.Length > 0 &&
                    rule.upgradeCostMultiplier > 1f && Mathf.Approximately(rule.refundFraction, 0.5f), $"Building rule for {definition.buildingId}");
            }
            var s6 = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/_Project/ScriptableObjects/EconomyConfig_S6.asset");
            Require(s6 != null && !s6.enableMultiStarProgression && s6.resources.Length == 4 && s6.buildingRules.Length == 5,
                "S6 asset retains its legacy configuration");
            Pass("14 named resources, 17 catalog-aligned building rules and legacy S6 asset");
        }

        private static void VerifyCaravanAtStar1(ProbeTown town)
        {
            var econ = town.Economy;
            var start = town.Orders();
            Require(start.Count == 3 && start.All(order => order.minStarLevel == 1),
                $"Three 1★ orders at startup (star={econ.CurrentStarLevel}, count={start.Count}, enabled={econ.MultiStarProgressionEnabled})");
            Require(start.SelectMany(order => order.requirements).Select(item => item.resource).Distinct().Count() == 4, "1★ order resource variety");
            econ.StepSimulation(1f);
            Require(Mathf.Approximately(town.Orders()[0].remainingSeconds, start[0].remainingSeconds - 1f), "Order countdown");
            econ.StepSimulation(start.Max(order => order.totalSeconds));
            var rotated = town.Orders();
            Require(rotated.Count == 3 && !rotated.Select(order => order.orderId).Intersect(start.Select(order => order.orderId)).Any(), "Expired orders rotate");

            var chosen = rotated.First(order => order.requirements.Any(item => item.resource == Wood));
            int wood = econ.GetAmount(Wood);
            town.Drain(Wood);
            string beforeReject = econ.CaptureStateJson();
            Require(!econ.TryFulfillOrder(chosen.orderId, out _, out _) && econ.CaptureStateJson() == beforeReject,
                "Insufficient stock changes neither inventory nor orders");
            econ.Inventory.Add(Wood, wood, "Probe setup", countAsProduced: false);
            town.Deliver(chosen);
            Pass("Caravan startup, countdown, expiry, atomic debit and rewards, duplicate delivery protection");
        }

        private static void VerifyStar1AndScheduling(ProbeTown town)
        {
            var econ = town.Economy;
            Require(!econ.CanAffordBuild("B_ConvenienceStore", 1, out string locked) && locked.Contains("2★"), "Future building locked at 1★");
            var lumber = town.AddBuilding("B_LumberCamp");
            var farm = town.AddBuilding("B_WheatFarm");
            var bakery = town.AddBuilding("B_CozyBakery");
            var quarry = town.AddBuilding("B_StoneQuarry");
            var cottage = town.AddBuilding("B_MushroomCottage", role: TownBuildingRole.Residence);
            town.AddBuilding("B_MushroomCottage", role: TownBuildingRole.Residence);
            var unfinished = town.AddBuilding("B_TownPlaza", constructed: false);
            var prior = town.Assign(farm);
            for (int i = 0; i < 5; i++) town.Workforce.AddWorker($"Probe worker {i}");

            Require(econ.PopulationCapacity == 8 && !econ.TryPromoteStarLevel(out _), "Cottage capacity and early promotion rejection");
            Require(econ.TryAutoAssignIdleWorkers(out int assigned, out _) && assigned == 4, "Keep one of six residents free");
            Require(prior.AssignedBuilding == farm && town.Workforce.GetAssignedWorkerCount(cottage) == 0 &&
                town.Workforce.GetAssignedWorkerCount(unfinished) == 0, "Keep existing assignments and skip homes/unfinished sites");
            Require(town.Workforce.GetAssignedWorkerCount(lumber) > 0 && town.Workforce.GetAssignedWorkerCount(bakery) > 0 &&
                town.Workforce.GetAssignedWorkerCount(quarry) > 0, "Staff distinct production steps");
            var workers = new List<ITownWorkerInfo>();
            econ.GetOverviewWorkerRows(workers);
            Require(workers.Count == 6 && !econ.TryAutoAssignIdleWorkers(out assigned, out _) && assigned == 0, "Overview worker list and repeat assignment");
            Require(econ.TryPanelUnassignSpecific(prior, out _) && econ.TryPanelAssignSpecificWorker(prior, farm, out _), "Directed assignment after unassigning");
            Require(econ.TryPanelUnassignWorker(quarry, out _) && econ.TryPanelAssignWorker(quarry, false, out _), "Single-step minus and plus");

            town.Step(24);
            Require(econ.CurrentStarLevel == 2 && econ.CountGoalsDone() == 4 && econ.AreAllStar1GoalsDone(), "Automatic 1★ → 2★ promotion");
            Require(town.Promotions.Count == 1 && town.Promotions[0].OldStar == 1 && town.Promotions[0].NewStar == 2, "1★ promotion event");
            foreach (var resource in new[] { Wood, Wheat, Bread, Stone })
                Require(econ.Inventory.GetTotalProduced(resource) > 0, $"1★ production of {resource}");
            var rows = new List<OverviewBuildingRow>();
            econ.GetOverviewBuildingRows(rows);
            var bakerRow = rows.Single(row => row.Building == bakery);
            Require(bakerRow.Level == 1 && bakerRow.AssignedWorkerCount > 0 && bakerRow.MaxWorkers == 3 &&
                bakerRow.EfficiencyMultiplier > 0f && !string.IsNullOrEmpty(bakerRow.StatusText), "Overview building fields");
            Pass("Overview assignment and 1★ production with automatic 2★ promotion");
        }

        private static void VerifyStar2AndRetail(ProbeTown town, EconomyConfigSO config)
        {
            var econ = town.Economy;
            int baseWood = econ.GetCapacity(Wood);
            var warehouse = town.AddBuilding("B_TuanziWarehouse", constructed: false);
            Require(econ.GetCapacity(Wood) == baseWood, "Unfinished warehouse does not add capacity");
            warehouse.IsConstructed = true;
            EventBus.Publish(new BuildingConstructionCompletedEvent(warehouse.GameObject, warehouse.BuildingId, warehouse.Level, warehouse.PrimaryCell));
            Require(econ.GetCapacity(Wood) == baseWood + 60, "Completion grants +60 capacity");
            warehouse.Level = 2;
            EventBus.Publish(new BuildingUpgradedEvent(warehouse.GameObject, warehouse.BuildingId, 1, 2, 0));
            var otherWarehouse = town.AddBuilding("B_TuanziWarehouse");
            Require(econ.GetCapacity(Wood) == baseWood + 160 && econ.GetCapacity(Gold) == 99999 && econ.GetCapacity(HappyHeart) == 99999,
                "Warehouse bonuses stack and both currencies retain their caps");
            econ.Inventory.Add(Wood, 1000, "Probe overflow");
            int priorStock = econ.GetAmount(Wood);
            TownBuildingRegistry.Unregister(otherWarehouse);
            Require(econ.GetCapacity(Wood) == baseWood + 100 && econ.GetAmount(Wood) == priorStock && econ.Inventory.Add(Wood, 1, "Probe overflow") == 0,
                "Removing warehouse preserves stock and blocks new deposits above cap");

            town.Assign(town.AddBuilding("B_MaterialWorkshop"));
            town.Assign(town.AddBuilding("B_StrawberryOrchard"));
            town.Assign(town.AddBuilding("B_CraftWorkshop"));
            var store = town.AddBuilding("B_ConvenienceStore", level: 2);
            var clerk = town.Assign(store);
            town.AddBuilding("B_CornerCafe");
            town.AddBuilding("B_ResearchInstitute");
            Require(town.Workforce.TotalWorkerCount >= 8, "2★ population target");
            Require(econ.TryRefreshOrders(out _) && !econ.TryRefreshOrders(out _), "Manual refresh cooldown");
            Require(town.Orders().All(order => order.minStarLevel == 2), "2★ generation after refresh");

            var breadOnly = new ResourceInventory();
            breadOnly.ResetFromConfig(config);
            breadOnly.Add(Bread, 1, "Probe bread reserve");
            var retail = new BuildingProductionState(store);
            clerk.Active = false;
            int sales = town.Sales.Count;
            retail.Step(10f, config, breadOnly, new List<ITownWorkerInfo> { clerk }, 2);
            Require(town.Sales.Count == sales && retail.CycleProgress == 0f, "Retail requires active staffing");
            clerk.Active = true;
            retail.Step(10f, config, breadOnly, new List<ITownWorkerInfo> { clerk }, 2);
            retail.Step(10f, config, breadOnly, new List<ITownWorkerInfo> { clerk }, 2);
            var sale = town.Sales.Last();
            Require(town.Sales.Count == sales + 1 && sale.SoldResource == Bread && sale.SoldAmount == 1 && sale.GoldEarned == 4 &&
                sale.HeartEarned == 1 && breadOnly.GetAmount(Bread) == 6 && breadOnly.GetAmount(HappyHeart) == 1, "Bread reserve and sale payout");
            town.Step(50);
            Require(econ.CaravanRefreshCooldownRemaining == 0f && town.Sales.Count > sales + 1, "Retail in town simulation and cooldown elapses");
            foreach (var resource in new[] { Plank, Brick, Strawberry, CraftGoods })
                Require(econ.Inventory.GetTotalProduced(resource) > 0, $"2★ production of {resource}");
            while (econ.TotalOrdersCompleted < config.star2Goals.targetOrdersCompleted)
                town.Deliver(town.Orders().First(order => econ.Inventory.HasEnough(order.requirements)));
            Require(econ.TryPromoteStarLevel(out _) && econ.CurrentStarLevel == 3 && town.Promotions.Count == 2 &&
                town.Promotions[1].OldStar == 2 && town.Promotions[1].NewStar == 3, "Manual 2★ → 3★ promotion");
            Pass("Stacked warehouse capacity, 2★ production, retail staffing/reserve, refresh cooldown and manual 3★ promotion");
        }

        private static void VerifyStar3AndCare(ProbeTown town)
        {
            var econ = town.Economy;
            var bakery = town.Buildings.Single(building => building.BuildingId == "B_CozyBakery");
            var cafe = town.Buildings.Single(building => building.BuildingId == "B_CornerCafe");
            var cottage = town.Buildings.First(building => building.BuildingId == "B_MushroomCottage");
            var plaza = town.Buildings.Single(building => building.BuildingId == "B_TownPlaza");
            plaza.IsConstructed = true;
            town.Assign(town.AddBuilding("B_DairyRanch"));
            var teaShop = town.AddBuilding("B_MilkTeaShop");
            town.Assign(teaShop);
            var canteen = town.AddBuilding("B_WarmCanteen");
            town.Assign(canteen);
            var apartment = town.AddBuilding("B_CreamApartment", level: 2, role: TownBuildingRole.Residence);
            Require(econ.PopulationCapacity == 18 && Mathf.Approximately(econ.GetResidenceStaminaBonusMultiplier(apartment), 1.4f),
                "Apartment population and stamina effects");
            town.Step(55);
            foreach (var resource in new[] { Milk, MilkTea, WarmMeal, BlindBox, HappyHeart })
                Require(econ.Inventory.GetTotalProduced(resource) > 0, $"3★ production of {resource}");
            Require(econ.TryRefreshOrders(out _) && town.Orders().All(order => order.minStarLevel == 3), "3★ order generation");
            town.Deliver(town.Orders().First(order => econ.Inventory.HasEnough(order.requirements)));
            var goals = new List<MilestoneGoalEntry>();
            econ.GetCurrentStarGoals(goals);
            Require(goals.Count == 5 && goals[0].Done && goals[1].Done, "3★ facility and production milestones");
            Require(!econ.TryPromoteStarLevel(out _), "3★ is the progression cap");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(S5SandboxSetup.S5PrefabPath);
            var workerObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            workerObject.transform.SetParent(town.Root.transform);
            var worker = workerObject.GetComponent<TuanziAIController>();
            worker.EnsureInitialized();
            worker.BindEvents();

            VerifyFoodDrop(town, worker, canteen, WarmMeal);
            VerifyFoodDrop(town, worker, teaShop, MilkTea);
            VerifyFoodDrop(town, worker, bakery, Bread);
            town.Drain(Bread);
            town.Drain(WarmMeal);
            town.Drain(MilkTea);
            int fallback = econ.TotalFallbackRations;
            DropWorker(worker, bakery, 10f, 90f, 70f);
            for (int i = 0; i < 70; i++) worker.StepSimulation(0.1f);
            Require(econ.TotalFallbackRations == fallback + 1 && worker.CurrentState != TuanziAIState.SeekFood && worker.Satiety >= 50f,
                "Dry ration exits the seek-food state when all food is gone");

            econ.Inventory.Add(Strawberry, 1, "Probe cafe");
            int strawberries = econ.GetAmount(Strawberry);
            worker.CheerUpAndRestoreNeeds();
            worker.transform.position = cafe.EntranceWorldPosition;
            worker.Needs.stamina = 10f;
            worker.Needs.mood = 10f;
            for (int i = 0; i < 4; i++) worker.StepSimulation(0.1f);
            Require(econ.GetAmount(Strawberry) == strawberries - 1 && worker.Stamina >= 80f && worker.Mood >= 50f, "Cafe takes priority for exhaustion and low mood");
            econ.Inventory.Add(Strawberry, 1, "Probe cafe drop");
            strawberries = econ.GetAmount(Strawberry);
            DropWorker(worker, cafe, 90f, 10f, 10f);
            worker.StepSimulation(0.25f);
            Require(econ.GetAmount(Strawberry) == strawberries - 1 && worker.Stamina >= 80f && worker.Mood >= 50f, "Cafe drop consumes and restores both needs");

            DropWorker(worker, cottage, 90f, 10f, 50f);
            worker.StepSimulation(0.25f);
            float cottageGain = worker.Stamina - 10f;
            DropWorker(worker, apartment, 90f, 10f, 50f);
            worker.StepSimulation(0.25f);
            Require(Mathf.Abs((worker.Stamina - 10f) / cottageGain - 1.4f * 1.15f) < 0.01f, "Apartment stamina multiplier applies in the AI rest tick");
            DropWorker(worker, plaza, 90f, 10f, 10f);
            worker.StepSimulation(0.25f);
            Require(worker.CurrentState == TuanziAIState.SeekRest && worker.Stamina > 10f && worker.Mood > 10f, "Plaza drop treats exhaustion and low mood");
            Pass("3★ production, orders, food drops and dry ration, automatic cafe and cafe/apartment/cottage/plaza drops");
        }

        private static void VerifyFoodDrop(ProbeTown town, TuanziAIController worker, ProbeBuilding building, TownResourceType resource)
        {
            var econ = town.Economy;
            econ.Inventory.Add(resource, 1, "Probe food drop");
            int before = econ.GetAmount(resource);
            DropWorker(worker, building, 10f, 45f, 55f);
            worker.StepSimulation(0.25f);
            Require(econ.GetAmount(resource) == before - 1 && worker.Satiety > 55f && worker.Mood > 55f &&
                (resource != WarmMeal || worker.Stamina > 70f), $"{building.BuildingId} consumes {resource} and restores needs");
        }

        private static void DropWorker(TuanziAIController worker, ProbeBuilding building, float satiety, float stamina, float mood)
        {
            var zone = building.GameObject.GetComponent<BuildingDropZone>();
            if (zone == null)
            {
                zone = building.GameObject.AddComponent<BuildingDropZone>();
                zone.Initialize(building, null);
            }
            worker.CheerUpAndRestoreNeeds();
            worker.transform.position = building.EntranceWorldPosition;
            worker.Needs.satiety = satiety;
            worker.Needs.stamina = stamina;
            worker.Needs.mood = mood;
            EventBus.Publish(new TuanziGrabbedEvent(worker.gameObject));
            EventBus.Publish(new TuanziDroppedInZoneEvent(worker.gameObject, zone));
            EventBus.Publish(new TuanziRecoveredEvent(worker.gameObject));
            Require(worker.CurrentState == (satiety < 20f ? TuanziAIState.SeekFood : TuanziAIState.SeekRest) && worker.AssignedBuilding == null,
                $"Care drop at {building.BuildingId} enters care without assigning a job");
        }

        private static void VerifySave(ProbeTown town)
        {
            var econ = town.Economy;
            econ.StepSimulation(1.25f);
            var orders = town.Orders();
            float cooldown = econ.CaravanRefreshCooldownRemaining;
            int completed = econ.TotalOrdersCompleted;
            Require(cooldown > 0f && completed > 0, "Nonzero order cooldown and history before save");
            ISaveable saveable = econ;
            string json = saveable.CaptureStateJson();
            econ.Inventory.TrySpend(Gold, 8, "Probe mutation");
            econ.StepSimulation(1f);
            saveable.RestoreStateJson(json);
            Require(saveable.CaptureStateJson() == json && econ.CurrentStarLevel == 3 && econ.TotalOrdersCompleted == completed &&
                Mathf.Approximately(econ.CaravanRefreshCooldownRemaining, cooldown) && town.Orders().Select(order => order.orderId)
                    .SequenceEqual(orders.Select(order => order.orderId)), "Full S7 JSON round trip");

            const string legacy = "{\"inventory\":{\"amounts\":[11,12,13,14],\"capacities\":[120,100,80,9999],\"produced\":[1,2,3,4],\"consumed\":[4,3,2,1]}}";
            Require(econ.TryRestoreStateJson(legacy) && econ.CurrentStarLevel == 1 && econ.GetAmount(Wood) == 11 && econ.GetAmount(Gold) == 14 &&
                econ.GetAmount(MilkTea) == 0 && econ.GetCapacity(Gold) == 99999 && econ.Inventory.GetTotalProduced(Bread) == 3 &&
                econ.TotalOrdersCompleted == 0 && town.Orders().All(order => order.minStarLevel == 1), "Read a four-resource S6 save in S7");
            Pass("S7 ISaveable round trip and S6 four-resource snapshot migration");
        }

        private static void Require(bool condition, string subject)
        {
            if (!condition) throw new InvalidOperationException($"[S7BatchProbes] FAIL {subject}");
        }

        private static void Pass(string subject) => Debug.Log($"[S7BatchProbes] PASS {subject}");

        private sealed class ProbeTown : IDisposable
        {
            private readonly List<CaravanOrderFulfilledEvent> _deliveries = new List<CaravanOrderFulfilledEvent>();
            private NavMeshData _navMeshData;
            private NavMeshDataInstance _navMeshInstance;

            public readonly GameObject Root = new GameObject("S7 probe town");
            public readonly TownEconomyManager Economy;
            public readonly S6MockWorkforceService Workforce = new S6MockWorkforceService();
            public readonly List<ProbeBuilding> Buildings = new List<ProbeBuilding>();
            public readonly List<StarLevelChangedEvent> Promotions = new List<StarLevelChangedEvent>();
            public readonly List<StoreSaleCompletedEvent> Sales = new List<StoreSaleCompletedEvent>();

            public ProbeTown(EconomyConfigSO config)
            {
                Economy = Root.AddComponent<TownEconomyManager>();
                Economy.SetConfig(config);
                Economy.BindEvents();
                TownWorkforceServiceRegistry.Register(Workforce);
                EventBus.Subscribe<StarLevelChangedEvent>(Promotions.Add);
                EventBus.Subscribe<StoreSaleCompletedEvent>(Sales.Add);
                EventBus.Subscribe<CaravanOrderFulfilledEvent>(_deliveries.Add);
                var ground = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = new Vector3(50f, 0.2f, 50f),
                    transform = Matrix4x4.Translate(new Vector3(0f, -0.1f, 0f))
                };
                _navMeshData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), new List<NavMeshBuildSource> { ground },
                    new Bounds(Vector3.zero, new Vector3(52f, 4f, 52f)), Vector3.zero, Quaternion.identity);
                _navMeshInstance = NavMesh.AddNavMeshData(_navMeshData);
            }

            public void Dispose()
            {
                EventBus.Unsubscribe<StarLevelChangedEvent>(Promotions.Add);
                EventBus.Unsubscribe<StoreSaleCompletedEvent>(Sales.Add);
                EventBus.Unsubscribe<CaravanOrderFulfilledEvent>(_deliveries.Add);
                Economy.UnbindEvents();
                TownEconomyServiceRegistry.Unregister(Economy);
                TownWorkforceServiceRegistry.Unregister(Workforce);
                foreach (var building in Buildings) TownBuildingRegistry.Unregister(building);
                UnityEngine.Object.DestroyImmediate(Root);
                _navMeshInstance.Remove();
                UnityEngine.Object.DestroyImmediate(_navMeshData);
            }

            public ProbeBuilding AddBuilding(string id, bool constructed = true, int level = 1, TownBuildingRole role = TownBuildingRole.Workshop)
            {
                var building = new ProbeBuilding(Root.transform, Buildings.Count + 1, id, constructed, level, role);
                Buildings.Add(building);
                TownBuildingRegistry.Register(building);
                return building;
            }

            public S6MockWorker Assign(ProbeBuilding building)
            {
                var worker = Workforce.AddWorker("Probe for " + building.BuildingId);
                Require(Economy.TryPanelAssignSpecificWorker(worker, building, out _), $"Assign to {building.BuildingId}");
                return worker;
            }

            public void Step(int seconds)
            {
                for (int i = 0; i < seconds; i++) Economy.StepSimulation(1f);
            }

            public void Drain(TownResourceType resource) => Economy.Inventory.TrySpend(resource, Economy.GetAmount(resource), "Probe stock depletion");

            public List<CaravanOrderEntry> Orders()
            {
                var orders = new List<CaravanOrderEntry>();
                Economy.GetCaravanOrders(orders);
                return orders;
            }

            public void Deliver(CaravanOrderEntry order)
            {
                int gold = Economy.GetAmount(Gold);
                int hearts = Economy.GetAmount(HappyHeart);
                int completed = Economy.TotalOrdersCompleted;
                var stock = order.requirements.ToDictionary(item => item.resource, item => Economy.GetAmount(item.resource));
                Require(Economy.TryFulfillOrder(order.orderId, out var delivered, out string message), $"Deliver {order.title}: {message}");
                var delivery = _deliveries.Last();
                Require(delivered.orderId == order.orderId && delivery.OrderId == order.orderId && delivery.GoldReward == order.goldReward &&
                    delivery.HeartReward == order.heartReward && Economy.TotalOrdersCompleted == completed + 1 &&
                    Economy.GetAmount(Gold) == gold + order.goldReward && Economy.GetAmount(HappyHeart) == hearts + order.heartReward &&
                    order.requirements.All(item => Economy.GetAmount(item.resource) == stock[item.resource] - item.amount), "Delivery costs and rewards");
                Require(Orders().Count == 3 && !Economy.TryFulfillOrder(order.orderId, out _, out _), "Delivery refills board and rejects old ID");
            }
        }

        private sealed class ProbeBuilding : ITownBuilding
        {
            public int InstanceId { get; }
            public string BuildingId { get; }
            public string DisplayName => BuildingId;
            public TownBuildingRole BuildingRole { get; }
            public int Level { get; set; }
            public bool IsConstructed { get; set; }
            public bool IsHiddenForRelocation => false;
            public Vector2Int PrimaryCell { get; }
            public Vector3 WorldCenter => EntranceWorldPosition;
            public Vector3 EntranceWorldPosition => new Vector3(PrimaryCell.x * 3f, 0f, PrimaryCell.y * 3f);
            public float DropZoneRadius => 1.25f;
            public Vector3 FootprintWorldSize => new Vector3(6f, 0f, 6f);
            public GameObject GameObject { get; }

            public ProbeBuilding(Transform parent, int instanceId, string id, bool constructed, int level, TownBuildingRole role)
            {
                InstanceId = instanceId;
                BuildingId = id;
                IsConstructed = constructed;
                Level = level;
                BuildingRole = role;
                PrimaryCell = new Vector2Int(instanceId % 5, instanceId / 5);
                GameObject = new GameObject(id);
                GameObject.transform.SetParent(parent);
                GameObject.transform.position = WorldCenter;
            }
        }
    }
}

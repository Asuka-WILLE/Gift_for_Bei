using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.EconomyProd
{
    public enum MilestoneKind { Building, Cottage, BakeryChain, Population, Bread, Order, Hearts, Production, Wonder, Graduation, Research }

    /// <summary>Display data for one live milestone, with a stable kind for navigation.</summary>
    public sealed class MilestoneGoalEntry
    {
        public MilestoneKind Kind;
        public string Label;
        public string Detail;
        public bool Done;
    }

    public sealed class OverviewBuildingRow
    {
        public ITownBuilding Building;
        public string DisplayName;
        public int Level;
        public int AssignedWorkerCount;
        public int ActiveWorkerCount;
        public int MaxWorkers;
        public float EfficiencyMultiplier;
        public string StatusText;
    }

    [DisallowMultipleComponent]
    public partial class TownEconomyManager : MonoBehaviour, IEconomyService, ISaveable, ITownEconomySaveInfo, ITownProductionBoostService
    {
        [Serializable]
        private class BuildingStateSave
        {
            public int instanceId;
            public string buildingId;
            public int cellX;
            public int cellY;
            public float progress;
            public int cycles, line;
        }

        [Serializable]
        private class EconomySavePayload
        {
            public CollectionSave collection;
            public ResourceInventorySnapshot inventory;
            public bool freeBuildMode;
            public int mealsConsumed;
            public bool customReserve;
            public int reservedResidents;
            public int fallbackRations;
            public float rallyCooldown;
            public int currentStarLevel;
            public int researchRulesVersion;
            public int legacyStar;
            public int completedCaravanOrders;
            public float caravanRefreshCooldown;
            public int nextCaravanTemplate;
            public List<CaravanOrderEntry> activeCaravanOrders;
            public List<BuildingStateSave> buildings = new List<BuildingStateSave>();
        }

        [Header("Config")]
        [SerializeField] private EconomyConfigSO config;
        [SerializeField] private bool autoStepInUpdate = true;
        [SerializeField] private bool freeBuildMode;

        private readonly ResourceInventory _inventory = new ResourceInventory();
        private readonly CaravanOrderManager _caravan = new CaravanOrderManager();
        private readonly Dictionary<int, BuildingProductionState> _states = new Dictionary<int, BuildingProductionState>();
        private readonly List<BuildingStateSave> _pendingStates = new List<BuildingStateSave>();
        private readonly List<ITownWorkerInfo> _scratchWorkers = new List<ITownWorkerInfo>(96);
        private readonly Dictionary<int,List<ITownWorkerInfo>> _workersByBuilding = new Dictionary<int,List<ITownWorkerInfo>>();
        private readonly Stack<List<ITownWorkerInfo>> _workerLists = new Stack<List<ITownWorkerInfo>>();
        private readonly List<ITownBuilding> _scratchBuildings = new List<ITownBuilding>(32);
        private readonly HashSet<int> _seenIds = new HashSet<int>();
        private readonly List<int> _removeIds = new List<int>(8);

        private bool _initialized;
        private bool _eventsBound;
        private int _lastPopulation = -1;
        private int _lastPopulationCap = -1;
        private int _lastGoalsDone = -1;
        private int _lastGoalStar;
        private float _rallyCooldownRemaining;
        private int _manualPopulation;

        public EconomyConfigSO Config => config;
        public ResourceInventory Inventory => _inventory;
        public bool MultiStarProgressionEnabled
        {
            get
            {
                EnsureInitialized();
                return config.enableMultiStarProgression;
            }
        }
        public int MaxStarLevel
        {
            get
            {
                EnsureInitialized();
                return config.enableMultiStarProgression ? Mathf.Clamp(config.maxStarLevel, 1, 5) : 1;
            }
        }
        // Old towns keep the blueprints and recipes available at their saved star.
        private int _legacyStar;
        public bool CampaignResearch { get; set; }
        public int CurrentStarLevel { get; private set; } = 1;
        public int TotalOrdersCompleted => _caravan.TotalOrdersCompleted;
        public float CaravanRefreshCooldownRemaining => _caravan.RefreshCooldownRemaining;
        public int TotalMealsConsumed { get; private set; }
        public int TotalFallbackRations { get; private set; }
        public float SimulationSpeedMultiplier { get; set; } = 1f;
        public float RallyCooldownRemaining => _rallyCooldownRemaining;
        public int TotalProductionStates => _states.Count;
        public bool AutoStepInUpdate { get => autoStepInUpdate; set => autoStepInUpdate = value; }
        public string SaveKey => TownSaveServiceRegistry.EconomyKey;

        public bool FreeBuildMode
        {
            get => freeBuildMode;
            set => freeBuildMode = value;
        }

        /// <summary>Used only when no IWorkforceService is registered (isolated Test_S6 sandbox).</summary>
        public int ManualPopulation
        {
            get => _manualPopulation;
            set => _manualPopulation = Mathf.Max(0, value);
        }

        public int CurrentPopulation
        {
            get
            {
                var wf = TownWorkforceServiceRegistry.Current;
                return TownWorkforceServiceRegistry.IsAlive(wf) ? wf.TotalWorkerCount : _manualPopulation;
            }
        }

        public int PopulationCapacity
        {
            get
            {
                EnsureInitialized();
                int cap = config.basePopulationCap;
                var list = TownBuildingRegistry.Buildings;
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (!TownBuildingRegistry.IsAlive(b) || !b.IsConstructed) continue;
                    var rule = config.FindRule(b.BuildingId);
                    if (rule != null) cap += rule.GetPopulationBonus(Mathf.Max(1, b.Level));
                }
                return cap;
            }
        }

        // ---------------------------------------------------------------------
        // Lifecycle
        // ---------------------------------------------------------------------

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            TownEconomyServiceRegistry.Register(this);
            BindEvents();
        }

        private void OnDisable()
        {
            UnbindEvents();
            TownEconomyServiceRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            UnbindEvents();
            TownEconomyServiceRegistry.Unregister(this);
        }

        private void Update()
        {
            if (!Application.isPlaying || !autoStepInUpdate) return;
            StepSimulation(Time.deltaTime);
        }

        public void SetConfig(EconomyConfigSO newConfig, bool resetInventory = true)
        {
            if(resetInventory) _collection=new CollectionSave();
            var previousInventory = resetInventory ? null : _inventory.CaptureSnapshot();
            config = newConfig;
            _initialized = false;
            EnsureInitialized();
            if (previousInventory != null) _inventory.RestoreSnapshot(previousInventory);
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EconomyConfigSO>();
                config.hideFlags = HideFlags.DontSave;
                config.PopulateDefaultStar1Defaults();
            }

            if (config.FindRule(FestivalCatalog.Wheel) != null && config.FindRule(FestivalCatalog.All[0].Id) == null)
            {
                config = Instantiate(config);
                var rules = new List<BuildingEconomyRule>(config.buildingRules);
                foreach (var item in FestivalCatalog.All)
                {
                    var rule = JsonUtility.FromJson<BuildingEconomyRule>(JsonUtility.ToJson(config.FindRule(item.Family)));
                    rule.buildingId = item.Id;
                    rule.unlockStar = item.Star;
                    rule.buildCost = item.Cost;
                    if (item.Family == FestivalCatalog.Depot)
                    {
                        rule.warehouseCapacityBonus = item.Capacity;
                        rule.warehouseCapacityBonusPerExtraLevel = item.Growth;
                    }
                    else
                    {
                        rule.populationCapBonus = item.Capacity;
                        rule.populationCapBonusPerExtraLevel = item.Growth;
                    }
                    rules.Add(rule);
                }
                AddMarketRules(rules,config);
                config.buildingRules = rules.ToArray();
            }
            _reservedResidents = -1;
            _inventory.ResetFromConfig(config);
            CurrentStarLevel = 1;
            _legacyStar = 0;
            _caravan.CanSupply = CanSupply;
            _lastGoalsDone = -1;
            RefreshWarehouseCapacity();
            TownEconomyServiceRegistry.Register(this);
            _caravan.Restore(CurrentStarLevel, 0, 0f, 0, null, config.enableMultiStarProgression);
            if (config.enableMultiStarProgression) _caravan.PublishUpdated("商队订单已就绪");
        }

        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            TownSaveServiceRegistry.Register(this);
            TownProductionBoostRegistry.Register(this);
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            TownBuildingRegistry.OnRegistered += OnBuildingRegistryChanged;
            TownBuildingRegistry.OnUnregistered += OnBuildingRegistryChanged;
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            TownSaveServiceRegistry.Unregister(this);
            TownProductionBoostRegistry.Unregister(this);
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            TownBuildingRegistry.OnRegistered -= OnBuildingRegistryChanged;
            TownBuildingRegistry.OnUnregistered -= OnBuildingRegistryChanged;
        }

        private void OnBuildingConstructionCompleted(BuildingConstructionCompletedEvent e)
        {
            RefreshDerived();
        }

        private void OnBuildingDemolished(BuildingDemolishedEvent e)
        {
            RefreshDerived();
        }

        private void OnBuildingUpgraded(BuildingUpgradedEvent e)
        {
            RefreshDerived();
        }

        private void OnBuildingRegistryChanged(ITownBuilding building)
        {
            if (config != null && config.enableMultiStarProgression) RefreshWarehouseCapacity();
        }

        private void RefreshWarehouseCapacity()
        {
            if (!config.enableMultiStarProgression) return;
            int bonus = 0;
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (!TownBuildingRegistry.IsAlive(building) || !building.IsConstructed) continue;
                var rule = config.FindRule(building.BuildingId);
                if (rule != null) bonus += rule.GetWarehouseBonus(building.Level);
            }
            var world = TownWorldLoopRegistry.Current;
            if (TownWorldLoopRegistry.IsAlive(world) && world.IsTechUnlocked(TownTechId.Shelving)) bonus += 30;
            _inventory.SetExtraStorageCapacity(bonus);
        }

        // ---------------------------------------------------------------------
        // Simulation
        // ---------------------------------------------------------------------

        public void StepSimulation(float dt)
        {
            EnsureInitialized();
            if (dt <= 0f) return;

            float simDt = dt * Mathf.Max(0f, SimulationSpeedMultiplier);
            RefreshWarehouseCapacity();
            if (_rallyCooldownRemaining > 0f)
            {
                _rallyCooldownRemaining = Mathf.Max(0f, _rallyCooldownRemaining - simDt);
            }

            var wf = TownWorkforceServiceRegistry.Current;
            // Snapshot assignments once per economy tick, preserving the workforce order.
            foreach (var list in _workersByBuilding.Values)
            {
                list.Clear();
                _workerLists.Push(list);
            }
            _workersByBuilding.Clear();
            _scratchWorkers.Clear();
            if (TownWorkforceServiceRegistry.IsAlive(wf)) wf.GetAllWorkers(_scratchWorkers);
            foreach (var worker in _scratchWorkers)
            {
                var target = worker?.AssignedBuilding;
                if (!TownBuildingRegistry.IsAlive(target)) continue;
                if (!_workersByBuilding.TryGetValue(target.InstanceId, out var group))
                {
                    group = _workerLists.Count > 0 ? _workerLists.Pop() : new List<ITownWorkerInfo>(8);
                    _workersByBuilding.Add(target.InstanceId, group);
                }
                group.Add(worker);
            }

            _scratchBuildings.Clear();
            var live = TownBuildingRegistry.Buildings;
            for (int i = 0; i < live.Count; i++) _scratchBuildings.Add(live[i]);

            _seenIds.Clear();
            for (int i = 0; i < _scratchBuildings.Count; i++)
            {
                var b = _scratchBuildings[i];
                if (!TownBuildingRegistry.IsAlive(b) || b.IsHiddenForRelocation) continue;
                var rule = config.FindRule(b.BuildingId);
                if (rule == null) continue;

                _seenIds.Add(b.InstanceId);
                if (!_states.TryGetValue(b.InstanceId, out var state))
                {
                    state = new BuildingProductionState(b);
                    _states[b.InstanceId] = state;
                    TryApplyPendingState(state);
                }
                state.Building = b;

                _workersByBuilding.TryGetValue(b.InstanceId, out var assigned);
                state.Step(simDt, config, _inventory, assigned, CurrentStarLevel, HasRecipeResearch(b.BuildingId));
            }

            _removeIds.Clear();
            foreach (var kv in _states)
            {
                if (!_seenIds.Contains(kv.Key) && !IsHiddenButAlive(kv.Value.Building)) _removeIds.Add(kv.Key);
            }
            for (int i = 0; i < _removeIds.Count; i++) _states.Remove(_removeIds[i]);

            if (config.enableMultiStarProgression) _caravan.Step(simDt, CurrentStarLevel);
            RefreshDerived(updateWarehouse: false);
            if (simDt > 0f && config.enableMultiStarProgression && CurrentStarLevel < MaxStarLevel && _lastGoalsDone == _currentGoalScratch.Count)
                TryPromoteStarLevel(out _);
        }

        private static bool IsHiddenButAlive(ITownBuilding b)
        {
            return TownBuildingRegistry.IsAlive(b) && b.IsHiddenForRelocation;
        }

        private void TryApplyPendingState(BuildingProductionState state)
        {
            for (int i = _pendingStates.Count - 1; i >= 0; i--)
            {
                var p = _pendingStates[i];
                bool match = state.Building == null && p.instanceId == state.BuildingInstanceId && p.buildingId == state.BuildingId;
                if (!match && state.Building != null)
                {
                    var cell = state.Building.PrimaryCell;
                    match = p.buildingId == state.BuildingId && p.cellX == cell.x && p.cellY == cell.y;
                }
                if (!match) continue;

                state.CycleProgress = p.progress;
                state.CompletedCycles = p.cycles;
                state.Line = Mathf.Clamp(p.line,0,2);
                _pendingStates.RemoveAt(i);
                return;
            }
        }

        public BuildingProductionState GetProductionState(ITownBuilding building)
        {
            if (!TownBuildingRegistry.IsAlive(building)) return null;
            _states.TryGetValue(building.InstanceId, out var s);
            return s;
        }

        /// <summary>Recomputes population / goals and publishes change events (idempotent).</summary>
        public void RefreshDerived() => RefreshDerived(updateWarehouse: true);

        private void RefreshDerived(bool updateWarehouse)
        {
            EnsureInitialized();
            if (updateWarehouse) RefreshWarehouseCapacity();

            int pop = CurrentPopulation;
            int cap = PopulationCapacity;
            if (pop != _lastPopulation || cap != _lastPopulationCap)
            {
                string reason = _lastPopulation < 0 ? "初始化" : (cap != _lastPopulationCap ? "人口上限变化" : "人口变化");
                _lastPopulation = pop;
                _lastPopulationCap = cap;
                EventBus.Publish(new PopulationChangedEvent(pop, cap, reason));
            }

            GetCurrentStarGoals(_currentGoalScratch);
            int done = CountDone(_currentGoalScratch);
            if (done != _lastGoalsDone || CurrentStarLevel != _lastGoalStar)
            {
                _lastGoalsDone = done;
                _lastGoalStar = CurrentStarLevel;
                EventBus.Publish(new MilestoneGoalUpdatedEvent(CurrentStarLevel, done, _currentGoalScratch.Count, done == _currentGoalScratch.Count));
            }
        }

        // ---------------------------------------------------------------------
        // 1-star goals
        // ---------------------------------------------------------------------

        public void GetStar1Goals(List<MilestoneGoalEntry> results)
        {
            if (results == null) return;
            EnsureInitialized();
            results.Clear();
            var g = config.star1Goals;

            int cottages = CountConstructed("B_MushroomCottage");
            results.Add(new MilestoneGoalEntry
            {
                Kind = MilestoneKind.Cottage,
                Label = $"建起 {g.targetCottages} 座蘑菇小木屋",
                Detail = $"{Mathf.Min(cottages, g.targetCottages)}/{g.targetCottages}",
                Done = cottages >= g.targetCottages
            });

            bool lumber = CountConstructed("B_LumberCamp") > 0;
            bool farm = CountConstructed("B_WheatFarm") > 0;
            bool bakery = CountConstructed("B_CozyBakery") > 0;
            bool chain = !g.requireCoreProdChain || (lumber && farm && bakery);
            results.Add(new MilestoneGoalEntry
            {
                Kind = MilestoneKind.BakeryChain,
                Label = "伐木营地 + 麦田农场 + 面包房 生产链",
                Detail = $"{(lumber ? "伐" : "-")}{(farm ? "麦" : "-")}{(bakery ? "烘" : "-")}",
                Done = chain
            });

            int pop = CurrentPopulation;
            results.Add(new MilestoneGoalEntry
            {
                Kind = MilestoneKind.Population,
                Label = $"人口达到 {g.targetPopulation} 只",
                Detail = $"{Mathf.Min(pop, g.targetPopulation)}/{g.targetPopulation}",
                Done = pop >= g.targetPopulation
            });

            int breadMade = _inventory.GetTotalProduced(TownResourceType.Bread);
            results.Add(new MilestoneGoalEntry
            {
                Kind = MilestoneKind.Bread,
                Label = $"累计烤出 {g.targetBreadProduced} 个软绵面包",
                Detail = $"{Mathf.Min(breadMade, g.targetBreadProduced)}/{g.targetBreadProduced}",
                Done = breadMade >= g.targetBreadProduced
            });
        }

        private readonly List<MilestoneGoalEntry> _goalScratch = new List<MilestoneGoalEntry>(4);
        private readonly List<MilestoneGoalEntry> _currentGoalScratch = new List<MilestoneGoalEntry>(5);

        public int CountGoalsDone()
        {
            GetStar1Goals(_goalScratch);
            return CountDone(_goalScratch);
        }

        private static int CountDone(List<MilestoneGoalEntry> goals)
        {
            int count = 0;
            foreach (var goal in goals)
            {
                if (goal.Done) count++;
            }
            return count;
        }

        public void GetCurrentStarGoals(List<MilestoneGoalEntry> results)
        {
            EnsureInitialized();
            GetGoalsForStar(CurrentStarLevel, results);
        }

        public void GetGoalsForStar(int star, List<MilestoneGoalEntry> results)
        {
            if (results == null) return;
            EnsureInitialized();
            results.Clear();
            switch (star)
            {
                case 1:
                    GetStar1Goals(results);
                    break;
                case 2:
                    var second = config.star2Goals;
                    AddCountGoal(results, "建起建材加工坊、草莓果园、手作杂货坊和小卖部", CountBuiltTypes(
                        "B_MaterialWorkshop", "B_StrawberryOrchard", "B_CraftWorkshop", "B_ConvenienceStore"), 4);
                    AddTradeGoals(results, star, second.targetPopulation, second.targetOrdersCompleted, second.targetHeartsProduced);
                    break;
                case 3:
                    var third = config.star3Goals;
                    AddCountGoal(results, "建起奶牛牧场、奶茶店、暖心食堂和任一三星住宅", CountBuiltTypes(
                        "B_DairyRanch", "B_MilkTeaShop", "B_WarmCanteen", "B_CreamApartment"), 4);
                    AddCountGoal(results, "生产鲜草奶茶、暖心料理和团子盲盒", CountProducedTypes(
                        TownResourceType.MilkTea, TownResourceType.WarmMeal, TownResourceType.BlindBox), 3, MilestoneKind.Production);
                    AddTradeGoals(results, star, third.targetPopulation, third.targetOrdersCompleted, third.targetHeartsProduced);
                    break;
                case 4:
                    var fourth = config.star4Goals ?? new Star4GoalConfig();
                    AddCountGoal(results, "建起任一四星住宅、精致工艺厂、温泉汤屋和游乐厅", CountBuiltTypes(
                        "B_GardenVilla", "B_FineCraftFactory", "B_OnsenBathhouse", "B_ClawArcade"), 4);
                    AddCountGoal(results, "生产彩绘玻璃、精致构件和庆典烟花包", CountProducedTypes(
                        TownResourceType.StainedGlass, TownResourceType.FineComponent, TownResourceType.FireworkPack), 3, MilestoneKind.Production);
                    AddTradeGoals(results, star, fourth.targetPopulation, fourth.targetOrdersCompleted, fourth.targetHeartsProduced);
                    if (fourth.requireWonderCompleted)
                    {
                        var wonder = TownWonderServiceRegistry.Current;
                        int stage = TownWonderServiceRegistry.IsAlive(wonder) ? Mathf.Clamp(wonder.WonderStage, 0, 3) : 0;
                        AddCountGoal(results, "任选一座奇观，完成 3 阶段建造", stage, 3, MilestoneKind.Wonder);
                    }
                    break;
                case 5:
                    results.Add(new MilestoneGoalEntry
                    {
                        Kind = MilestoneKind.Graduation,
                        Label = "已达成 5★ 梦想团团镇！畅玩无尽沙盒与随时重放烟花庆典~",
                        Detail = "5★ 毕业",
                        Done = true
                    });
                    break;
            }

            if (CampaignResearch && !FreeBuildMode && star >= 2 && star <= 4)
            {
                int done = 0, branches = 0;
                for (int i = 0; i < ResearchNode.All.Length; i++)
                {
                    if (!Studied(ResearchNode.All[i].Id)) continue;
                    done++;
                    if (i % ResearchNode.BranchSize == 0) branches++;
                }
                int target = star == 2 ? 4 : star == 3 ? 9 : 15;
                string label = $"研究 {target} 项科技，覆盖 {star} 个领域（已有 {branches}）";
                bool needsMould = star == 3 && !HasRecipeResearch("B_CraftWorkshop");
                bool needsFactory = star == 4 && RequiredBlueprint("B_FineCraftFactory").HasValue;
                if (needsMould) label += "，含手作模具";
                if (needsFactory) label += "，含精密装配";
                var goal = new MilestoneGoalEntry
                {
                    Kind = MilestoneKind.Research, Label = label, Detail = $"{done}/{target}",
                    Done = done >= target && branches >= star && !needsMould && !needsFactory
                };
                results.Insert(0, goal);
            }
        }

        private void AddTradeGoals(List<MilestoneGoalEntry> goals, int star, int population, int orders, int hearts)
        {
            AddCountGoal(goals, $"人口达到 {population} 只", CurrentPopulation, population, MilestoneKind.Population);
            if (CampaignResearch && !FreeBuildMode) orders += star - 1;
            AddCountGoal(goals, $"累计交付 {orders} 个商队订单", TotalOrdersCompleted, orders, MilestoneKind.Order);
            AddCountGoal(goals, $"累计获得 {hearts} 颗快乐爱心", _inventory.GetTotalProduced(TownResourceType.HappyHeart), hearts, MilestoneKind.Hearts);
        }

        private static void AddCountGoal(List<MilestoneGoalEntry> goals, string label, int amount, int target, MilestoneKind kind = MilestoneKind.Building)
        {
            goals.Add(new MilestoneGoalEntry { Kind = kind, Label = label, Detail = $"{Mathf.Min(amount, target)}/{target}", Done = amount >= target });
        }

        private static int CountBuiltTypes(string first, string second, string third, string fourth)
        {
            return Mathf.Min(1, CountConstructed(first)) + Mathf.Min(1, CountConstructed(second)) +
                   Mathf.Min(1, CountConstructed(third)) + Mathf.Min(1, CountConstructed(fourth));
        }

        private int CountProducedTypes(TownResourceType first, TownResourceType second, TownResourceType third)
        {
            return Mathf.Min(1, _inventory.GetTotalProduced(first)) + Mathf.Min(1, _inventory.GetTotalProduced(second)) +
                   Mathf.Min(1, _inventory.GetTotalProduced(third));
        }

        public bool TryPromoteStarLevel(out string message)
        {
            EnsureInitialized();
            if (!config.enableMultiStarProgression || CurrentStarLevel >= MaxStarLevel)
            {
                message = "已达到当前配置的最高星级";
                return false;
            }
            GetCurrentStarGoals(_goalScratch);
            if (CountDone(_goalScratch) != _goalScratch.Count)
            {
                message = $"请先完成 {CurrentStarLevel}★ 星级目标";
                return false;
            }

            int oldStar = CurrentStarLevel;
            CurrentStarLevel++;
            message = $"小镇晋升为 {CurrentStarLevel}★！";
            _caravan.Step(0f, CurrentStarLevel);
            EventBus.Publish(new StarLevelChangedEvent(oldStar, CurrentStarLevel));
            RefreshDerived(updateWarehouse: false);
            return true;
        }

        public void GetCaravanOrders(List<CaravanOrderEntry> results)
        {
            EnsureInitialized();
            _caravan.GetActiveOrders(results);
        }

        public bool TryFulfillOrder(string orderId, out CaravanOrderEntry fulfilled, out string message)
        {
            fulfilled = null;
            if (!MultiStarProgressionEnabled)
            {
                message = "商队订单尚未开放";
                return false;
            }
            if (!_caravan.TryFulfillOrder(orderId, _inventory, out fulfilled, out message)) return false;
            RefreshDerived(updateWarehouse: false);
            return true;
        }

        public bool TryDeliverSurplus()
        {
            if (!Studied(TownTechId.NightFreight)) return false;
            var id = _caravan.FindSurplusOrder(_inventory);
            if (id == null || !TryFulfillOrder(id, out _, out string message)) return false;
            EventBus.Publish(new EconomyActionFeedbackEvent("自动配送 · " + message, false, Vector3.zero, false));
            return true;
        }

        public bool TryRefreshOrders(out string message)
        {
            if (MultiStarProgressionEnabled) return _caravan.TryRefreshOrders(CurrentStarLevel, out message);
            message = "商队订单尚未开放";
            return false;
        }

        public bool AddSpecialCaravanOrder(
            string orderId,
            string title,
            string caravanName,
            ResourceAmount[] requirements,
            int goldReward,
            int heartReward,
            float durationSeconds)
        {
            EnsureInitialized();
            if (!MultiStarProgressionEnabled) return false;
            var entry = new CaravanOrderEntry
            {
                orderId = orderId,
                title = title,
                caravanName = caravanName,
                minStarLevel = 1,
                requirements = requirements,
                goldReward = Mathf.Max(0, goldReward),
                heartReward = Mathf.Max(0, heartReward),
                totalSeconds = Mathf.Max(10f, durationSeconds),
                remainingSeconds = Mathf.Max(10f, durationSeconds)
            };
            return _caravan.AddSpecialOrder(entry);
        }

        public bool RemoveSpecialCaravanOrder(string orderId)
        {
            EnsureInitialized();
            return _caravan.RemoveOrderById(orderId);
        }

        public bool HasCaravanOrder(string orderId)
        {
            EnsureInitialized();
            return _caravan.HasOrder(orderId);
        }

        public bool CanAffordResources(ResourceAmount[] costs, out string reason)
        {
            EnsureInitialized();
            reason = string.Empty;
            if (costs == null || costs.Length == 0) return true;
            if (_inventory.HasEnough(costs)) return true;
            reason = "资源不足: " + _inventory.FormatMissing(costs);
            return false;
        }

        public bool TrySpendResources(ResourceAmount[] costs, string spendReason, out string failReason)
        {
            EnsureInitialized();
            failReason = string.Empty;
            if (costs == null || costs.Length == 0) return true;
            if (_inventory.TrySpendBatch(costs, string.IsNullOrEmpty(spendReason) ? "消耗" : spendReason)) return true;
            failReason = "资源不足: " + _inventory.FormatMissing(costs);
            return false;
        }

        public bool AreAllStar1GoalsDone()
        {
            return CountGoalsDone() >= 4;
        }

        private static int CountConstructed(string buildingId)
        {
            int n = 0;
            var list = TownBuildingRegistry.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                if (TownBuildingRegistry.IsAlive(b) && b.IsConstructed && FestivalCatalog.FamilyOf(b.BuildingId) == buildingId) n++;
            }
            return n;
        }

        // ---------------------------------------------------------------------
        // Costs (IEconomyService)
        // ---------------------------------------------------------------------

        public ResourceAmount[] GetUpgradeStepCost(string buildingId, int toLevel)
        {
            EnsureInitialized();
            var rule = config.FindRule(buildingId);
            if (rule == null || rule.buildCost == null || toLevel <= 1) return new ResourceAmount[0];

            var result = new ResourceAmount[rule.buildCost.Length];
            for (int i = 0; i < result.Length; i++)
            {
                float v = rule.buildCost[i].amount * (toLevel - 1) * rule.upgradeCostMultiplier;
                result[i] = new ResourceAmount(rule.buildCost[i].resource, Mathf.CeilToInt(v));
            }
            return result;
        }

        public ResourceAmount[] GetUpgradeCost(string buildingId, int fromLevel, int toLevel)
        {
            var totals = new int[ResourceInventory.ResourceCount];
            for (int lv = Mathf.Max(2, fromLevel + 1); lv <= toLevel; lv++)
            {
                var step = GetUpgradeStepCost(buildingId, lv);
                for (int i = 0; i < step.Length; i++) totals[(int)step[i].resource] += step[i].amount;
            }
            return PackTotals(totals);
        }

        public ResourceAmount[] GetBuildCost(string buildingId, int level)
        {
            EnsureInitialized();
            var rule = config.FindRule(buildingId);
            if (rule == null || rule.buildCost == null) return new ResourceAmount[0];

            var totals = new int[ResourceInventory.ResourceCount];
            for (int i = 0; i < rule.buildCost.Length; i++) totals[(int)rule.buildCost[i].resource] += rule.buildCost[i].amount;
            var up = GetUpgradeCost(buildingId, 1, Mathf.Max(1, level));
            for (int i = 0; i < up.Length; i++) totals[(int)up[i].resource] += up[i].amount;
            return PackTotals(totals);
        }

        private static ResourceAmount[] PackTotals(int[] totals)
        {
            var list = new List<ResourceAmount>(4);
            for (int i = 0; i < totals.Length; i++)
            {
                if (totals[i] > 0) list.Add(new ResourceAmount((TownResourceType)i, totals[i]));
            }
            return list.ToArray();
        }

        public int GetAmount(TownResourceType resource) => _inventory.GetAmount(resource);
        public int GetCapacity(TownResourceType resource) => _inventory.GetCapacity(resource);

        private static bool Studied(TownTechId id)
        {
            var world = TownWorldLoopRegistry.Current;
            return TownWorldLoopRegistry.IsAlive(world) && world.IsTechUnlocked(id);
        }

        public TownTechId? RequiredBlueprint(string id)
        {
            if (!CampaignResearch || FreeBuildMode) return null;
            TownTechId tech;
            switch (id)
            {
                case "B_BerryKitchen": tech = TownTechId.Baking; break;
                case "B_GlazeKiln": tech = TownTechId.Kiln; break;
                case "B_FineCraftFactory" when _legacyStar < 4: tech = TownTechId.Precision; break;
                default: return null;
            }
            if (Studied(tech)) return null;
            return tech;
        }

        public bool HasRecipeResearch(string id)
        {
            if (!CampaignResearch || FreeBuildMode) return true;
            switch (id)
            {
                case "B_CraftWorkshop": return _legacyStar >= 3 || Studied(TownTechId.Handcraft);
                case "B_MilkTeaShop": return _legacyStar >= 4 || Studied(TownTechId.TeaBlending);
                case "B_WarmCanteen": return _legacyStar >= 4 || Studied(TownTechId.WellFed);
                default: return true;
            }
        }

        private bool CanSupply(TownResourceType resource)
        {
            switch (resource)
            {
                case TownResourceType.CreamCake: return HasRecipeResearch("B_MilkTeaShop");
                case TownResourceType.DeluxeBento: return HasRecipeResearch("B_WarmCanteen");
                case TownResourceType.BlindBox: return HasRecipeResearch("B_CraftWorkshop");
                case TownResourceType.StainedGlass:
                case TownResourceType.FineComponent:
                case TownResourceType.FireworkPack: return !RequiredBlueprint("B_FineCraftFactory").HasValue;
                default: return true;
            }
        }

        public bool IsBuildingUnlocked(string buildingId, out string reason)
        {
            EnsureInitialized();
            reason = string.Empty;
            if (MarketCatalog.Locked(buildingId)) { reason="请先在星愿邮局解锁建筑图纸"; return false; }
            if (!config.enableMultiStarProgression) return true;
            int requiredStar = config.FindRule(buildingId)?.unlockStar ?? 1;
            if (requiredStar <= CurrentStarLevel)
            {
                var tech = RequiredBlueprint(buildingId);
                if (!tech.HasValue) return true;
                reason = "请先研究「" + ResearchNode.Find(tech.Value).Name + "」";
                return false;
            }
            reason = $"需要小镇达到 {requiredStar}★";
            return false;
        }

        public bool CanAffordBuild(string buildingId, int level, out string reason)
        {
            if (MarketCatalog.Locked(buildingId)) { reason="请先在星愿邮局解锁建筑图纸"; return false; }
            if (freeBuildMode)
            {
                reason = string.Empty;
                return true;
            }
            if (!IsBuildingUnlocked(buildingId, out reason)) return false;
            var cost = GetBuildCost(buildingId, level);
            if (_inventory.HasEnough(cost)) return true;
            reason = "建造资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool TrySpendForBuild(string buildingId, int level, out string reason)
        {
            if (freeBuildMode)
            {
                reason = string.Empty;
                return true;
            }
            if (!IsBuildingUnlocked(buildingId, out reason)) return false;
            var cost = GetBuildCost(buildingId, level);
            if (_inventory.TrySpendBatch(cost, "建造")) return true;
            reason = "建造资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool CanAffordUpgrade(string buildingId, int fromLevel, int toLevel, out string reason)
        {
            reason = string.Empty;
            if (FestivalCatalog.IsWonder(buildingId) && toLevel <= 3)
            {
                reason = "请在奇观建造面板投入高阶建材推进奇观阶段";
                return false;
            }
            if (freeBuildMode) return true;
            var cost = GetUpgradeCost(buildingId, fromLevel, toLevel);
            if (_inventory.HasEnough(cost)) return true;
            reason = "升级资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool TrySpendForUpgrade(string buildingId, int fromLevel, int toLevel, out string reason)
        {
            reason = string.Empty;
            if (FestivalCatalog.IsWonder(buildingId) && toLevel <= 3)
            {
                reason = "请在奇观建造面板投入高阶建材推进奇观阶段";
                return false;
            }
            if (freeBuildMode) return true;
            var cost = GetUpgradeCost(buildingId, fromLevel, toLevel);
            if (_inventory.TrySpendBatch(cost, "升级")) return true;
            reason = "升级资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool CanAffordZoneUnlock(int targetTier, out int requiredStar, out ResourceAmount[] cost, out string reason)
        {
            EnsureInitialized();
            requiredStar = 1;
            cost = Array.Empty<ResourceAmount>();
            reason = string.Empty;
            if (!config.enableMultiStarProgression) return true;

            var rule = config.FindZoneUnlockRule(targetTier);
            if (rule == null)
            {
                reason = $"缺少片区 {targetTier} 的解锁配置";
                return false;
            }

            requiredStar = rule.requiredStar;
            cost = rule.unlockCost ?? Array.Empty<ResourceAmount>();
            if (CurrentStarLevel < requiredStar)
            {
                reason = $"需要小镇达到 {requiredStar}★";
                return false;
            }
            if (FreeBuildMode || _inventory.HasEnough(cost)) return true;
            reason = "片区解锁资源不足：" + _inventory.FormatMissing(cost);
            return false;
        }

        public bool TrySpendForZoneUnlock(int targetTier, out string reason)
        {
            if (!CanAffordZoneUnlock(targetTier, out _, out var cost, out reason)) return false;
            if (FreeBuildMode || _inventory.TrySpendBatch(cost, "解锁片区")) return true;
            reason = "片区解锁资源不足：" + _inventory.FormatMissing(cost);
            return false;
        }

        public void GrantDemolishRefund(string buildingId, int level)
        {
            EnsureInitialized();
            if (freeBuildMode) return;
            var rule = config.FindRule(buildingId);
            if (rule == null) return;

            ResourceAmount[] cost;
            if (FestivalCatalog.IsWonder(buildingId))
            {
                // P1-02: Compute refund from actual Wonder Stage 1..3 investments instead of generic Lv* multiplier
                var totals = new Dictionary<TownResourceType, int>();
                void Accumulate(ResourceAmount[] items)
                {
                    if (items == null) return;
                    for (int k = 0; k < items.Length; k++)
                    {
                        if (items[k].amount <= 0) continue;
                        totals.TryGetValue(items[k].resource, out int cur);
                        totals[items[k].resource] = cur + items[k].amount;
                    }
                }
                Accumulate(GetBuildCost(buildingId, 1));
                if (level >= 2)
                {
                    Accumulate(new[]
                    {
                        new ResourceAmount(TownResourceType.StainedGlass, 8),
                        new ResourceAmount(TownResourceType.FineComponent, 8),
                        new ResourceAmount(TownResourceType.Plank, 16),
                        new ResourceAmount(TownResourceType.Gold, 220)
                    });
                }
                if (level >= 3)
                {
                    Accumulate(new[]
                    {
                        new ResourceAmount(TownResourceType.StainedGlass, 12),
                        new ResourceAmount(TownResourceType.FineComponent, 12),
                        new ResourceAmount(TownResourceType.FireworkPack, 8),
                        new ResourceAmount(TownResourceType.Gold, 350),
                        new ResourceAmount(TownResourceType.HappyHeart, 40)
                    });
                }
                cost = new ResourceAmount[totals.Count];
                int idx = 0;
                foreach (var kv in totals) cost[idx++] = new ResourceAmount(kv.Key, kv.Value);
            }
            else
            {
                cost = GetBuildCost(buildingId, Mathf.Max(1, level));
            }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < cost.Length; i++)
            {
                int refund = Mathf.FloorToInt(cost[i].amount * rule.refundFraction);
                if (refund <= 0) continue;
                int stored = _inventory.Add(cost[i].resource, refund, "拆除返还", countAsProduced: false);
                if (stored <= 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(ResourceAmount.GetDisplayName(cost[i].resource)).Append('×').Append(stored);
            }

            if (sb.Length > 0)
            {
                EventBus.Publish(new EconomyActionFeedbackEvent("拆除返还 " + sb, false, Vector3.zero, false));
            }
        }

        /// <summary>
        /// Refunds 100% of the exact build cost of (buildingId, level) via the same inventory helper
        /// GrantDemolishRefund uses, so undoing a placed building is completely lossless.
        /// </summary>
        public void RefundFullBuildCost(string buildingId, int level)
        {
            EnsureInitialized();
            if (freeBuildMode) return;
            var rule = config.FindRule(buildingId);
            if (rule == null) return;

            var cost = GetBuildCost(buildingId, Mathf.Max(1, level));
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < cost.Length; i++)
            {
                if (cost[i].amount <= 0) continue;
                int stored = _inventory.Add(cost[i].resource, cost[i].amount, "撤销返还", countAsProduced: false);
                if (stored <= 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(ResourceAmount.GetDisplayName(cost[i].resource)).Append('×').Append(stored);
            }

            if (sb.Length > 0)
            {
                EventBus.Publish(new EconomyActionFeedbackEvent("撤销返还 " + sb, false, Vector3.zero, false));
            }
        }

        // ---------------------------------------------------------------------
        // Food / recruit
        // ---------------------------------------------------------------------

        public bool TryConsumeFoodForTuanzi(
            GameObject tuanziObject,
            ITownBuilding foodBuilding,
            out float satietyRestoreBonus,
            out float moodRestoreBonus,
            out string feedbackMessage)
        {
            return TryConsumeBread(out satietyRestoreBonus, out moodRestoreBonus, out feedbackMessage);
        }

        public bool CanConsumeCareAtBuilding(ITownBuilding careBuilding)
        {
            EnsureInitialized();
            if (!IsOperational(careBuilding)) return false;
            if (careBuilding.BuildingId == "B_CozyBakery") return _inventory.HasEnough(config.foodResource, config.foodAmountPerMeal);
            if (careBuilding.BuildingId == "B_MilkTeaShop" && MaxStarLevel >= 4 && _inventory.HasEnough(TownResourceType.CreamCake, 1)) return true;
            if (careBuilding.BuildingId == "B_WarmCanteen" && MaxStarLevel >= 4 && _inventory.HasEnough(TownResourceType.DeluxeBento, 1)) return true;
            var care = config.enableMultiStarProgression ? config.FindRule(careBuilding.BuildingId)?.careService : null;
            return care != null && care.amount > 0 && _inventory.HasEnough(care.resource, care.amount);
        }

        public bool TryConsumeCareAtBuilding(GameObject tuanziObject, ITownBuilding careBuilding,
            out float satietyGain, out float staminaGain, out float moodGain,
            out TownResourceType consumedResource, out int consumedAmount, out string feedbackMessage)
        {
            EnsureInitialized();
            satietyGain = staminaGain = moodGain = 0f;
            consumedResource = config.foodResource;
            consumedAmount = 0;
            feedbackMessage = "护理设施暂不可用";
            if (!IsOperational(careBuilding)) return false;

            if (careBuilding.BuildingId == "B_CozyBakery")
            {
                bool ate = TryConsumeBread(out satietyGain, out moodGain, out feedbackMessage);
                if (ate) consumedAmount = config.foodAmountPerMeal;
                return ate;
            }

            if (MaxStarLevel >= 4)
            {
                if (careBuilding.BuildingId == "B_MilkTeaShop" && _inventory.TrySpend(TownResourceType.CreamCake, 1, "享用招牌奶油蛋糕"))
                {
                    TotalMealsConsumed++;
                    consumedResource = TownResourceType.CreamCake;
                    consumedAmount = 1;
                    satietyGain = 78f;
                    staminaGain = 22f;
                    moodGain = 52f;
                    feedbackMessage = "-1 招牌奶油蛋糕";
                    return true;
                }
                if (careBuilding.BuildingId == "B_WarmCanteen" && _inventory.TrySpend(TownResourceType.DeluxeBento, 1, "享用豪华大福便当"))
                {
                    TotalMealsConsumed++;
                    consumedResource = TownResourceType.DeluxeBento;
                    consumedAmount = 1;
                    satietyGain = 96f;
                    staminaGain = 50f;
                    moodGain = 58f;
                    feedbackMessage = "-1 豪华大福便当";
                    return true;
                }
            }

            var care = config.enableMultiStarProgression ? config.FindRule(careBuilding.BuildingId)?.careService : null;
            if (care == null || care.amount <= 0) return false;
            consumedResource = care.resource;
            string resourceName = ResourceAmount.GetDisplayName(care.resource);
            if (!_inventory.TrySpend(care.resource, care.amount, careBuilding.DisplayName + "护理"))
            {
                if (care.satietyGain > 0f) TotalFallbackRations++;
                feedbackMessage = resourceName + (care.satietyGain > 0f ? "库存不足，团子先吃干粮" : "库存不足");
                return false;
            }

            if (care.satietyGain > 0f) TotalMealsConsumed++;
            consumedAmount = care.amount;
            satietyGain = care.satietyGain;
            staminaGain = care.staminaGain;
            moodGain = care.moodGain;
            feedbackMessage = $"-{care.amount} {resourceName}";
            return true;
        }

        public float GetResidenceStaminaBonusMultiplier(ITownBuilding residenceBuilding)
        {
            EnsureInitialized();
            if (!config.enableMultiStarProgression || !IsOperational(residenceBuilding)) return 1f;
            return 1f + (config.FindRule(residenceBuilding.BuildingId)?.staminaRecoveryBonus ?? 0f);
        }

        public float GetResidenceMoodBonus(ITownBuilding residenceBuilding)
        {
            EnsureInitialized();
            if (!config.enableMultiStarProgression || !IsOperational(residenceBuilding)) return 0f;
            return Mathf.Max(0f, config.FindRule(residenceBuilding.BuildingId)?.moodWakeBonus ?? 0f);
        }

        /// <summary>Promotes town to the requested star (up to MaxStarLevel), e.g. when Wonder Stage 3 triggers 5★ graduation.</summary>
        public bool TrySetStarLevelAtLeast(int targetStar, out string message)
        {
            EnsureInitialized();
            int clamped = Mathf.Clamp(targetStar, 1, MaxStarLevel);
            if (CurrentStarLevel >= clamped)
            {
                message = $"小镇已达 {CurrentStarLevel}★";
                return false;
            }
            int oldStar = CurrentStarLevel;
            CurrentStarLevel = clamped;
            message = $"小镇晋升为 {CurrentStarLevel}★！";
            _caravan.Step(0f, CurrentStarLevel);
            EventBus.Publish(new StarLevelChangedEvent(oldStar, CurrentStarLevel));
            RefreshDerived(updateWarehouse: false);
            return true;
        }

        private bool TryConsumeBread(out float satietyRestoreBonus, out float moodRestoreBonus, out string feedbackMessage)
        {
            EnsureInitialized();
            satietyRestoreBonus = 0f;
            moodRestoreBonus = 0f;

            if (_inventory.TrySpend(config.foodResource, config.foodAmountPerMeal, "团子吃面包"))
            {
                TotalMealsConsumed++;
                satietyRestoreBonus = config.breadSatietyBonus;
                moodRestoreBonus = config.breadMoodBonus;
                feedbackMessage = $"-{config.foodAmountPerMeal} {ResourceAmount.GetDisplayName(config.foodResource)}";
                return true;
            }

            TotalFallbackRations++;
            feedbackMessage = "面包库存不足！团子只能吃干粮，请安排面包师烤面包";
            return false;
        }

        public bool CanRecruitTuanzi(out string reason)
        {
            EnsureInitialized();
            reason = string.Empty;
            int pop = CurrentPopulation;
            int cap = PopulationCapacity;
            if (pop >= cap)
            {
                reason = $"人口已满 ({pop}/{cap})，请先建蘑菇小木屋扩容";
                return false;
            }
            if (!_inventory.HasEnough(config.recruitCosts))
            {
                reason = "招募资源不足: " + _inventory.FormatMissing(config.recruitCosts);
                return false;
            }
            return true;
        }

        public bool TrySpendForRecruit(out string reason)
        {
            if (!CanRecruitTuanzi(out reason)) return false;
            if (_inventory.TrySpendBatch(config.recruitCosts, "招募团子")) return true;
            reason = "招募资源不足: " + _inventory.FormatMissing(config.recruitCosts);
            return false;
        }

        public string FormatRecruitCost()
        {
            EnsureInitialized();
            return ResourceInventory.FormatCosts(config.recruitCosts);
        }

        // ---------------------------------------------------------------------
        // Dual-track panel bridge (all via M0 IWorkforceService)
        // ---------------------------------------------------------------------

        public int GetMaxWorkers(ITownBuilding building)
        {
            EnsureInitialized();
            if (!TownBuildingRegistry.IsAlive(building)) return 0;
            var rule = config.FindRule(building.BuildingId);
            return rule != null ? rule.GetMaxWorkers(Mathf.Max(1, building.Level)) : 3;
        }

        public void GetOverviewBuildingRows(List<OverviewBuildingRow> results)
        {
            if (results == null) return;
            EnsureInitialized();
            results.Clear();
            var workers = new List<ITownWorkerInfo>();
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (!TownBuildingRegistry.IsAlive(building) || building.IsHiddenForRelocation) continue;
                GetBuildingWorkers(building, workers);
                var state = GetProductionState(building);
                var rule = config.FindRule(building.BuildingId);
                int maxWorkers = GetMaxWorkers(building);
                int activeCount = 0;
                float efficiency = 0f;
                for (int i = 0; i < Mathf.Min(maxWorkers, workers.Count); i++)
                {
                    var worker = workers[i];
                    if (worker == null || !worker.IsActivelyWorking) continue;
                    activeCount++;
                    efficiency += worker.WorkEfficiencyMultiplier;
                }
                var wl = TownWorldLoopRegistry.Current;
                float worldSpeedMul = TownWorldLoopRegistry.IsAlive(wl) ? Mathf.Max(0.1f, wl.GetBuildingProductionSpeedMultiplier(building.BuildingId)) : 1f;
                results.Add(new OverviewBuildingRow
                {
                    Building = building, DisplayName = building.DisplayName, Level = building.Level,
                    AssignedWorkerCount = workers.Count, MaxWorkers = maxWorkers, ActiveWorkerCount = activeCount,
                    EfficiencyMultiplier = efficiency * (rule?.GetLevelSpeedMultiplier(building.Level) ?? 1f) * worldSpeedMul,
                    StatusText = !building.IsConstructed ? "施工中" : state?.StatusText ?? "待运行"
                });
            }
        }

        public void GetOverviewWorkerRows(List<ITownWorkerInfo> results)
        {
            if (results == null) return;
            results.Clear();
            var workforce = TownWorkforceServiceRegistry.Current;
            if (TownWorkforceServiceRegistry.IsAlive(workforce)) workforce.GetAllWorkers(results);
        }

        public bool TryAutoAssignIdleWorkers(out int assignedCount, out string message)
        {
            EnsureInitialized();
            assignedCount = 0;
            var workforce = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(workforce))
            {
                message = "排班系统不可用";
                return false;
            }

            assignedCount = FillAutomaticVacancies(workforce, out int free);
            message = $"已安排 {assignedCount} 只上岗，剩余 {free} 只自由镇民";
            PublishFeedback(message, false, null);
            return assignedCount > 0;
        }

        public bool TryAutoAssignIdleWorkersSilent(out int assignedCount)
        {
            EnsureInitialized();
            assignedCount = 0;
            var workforce = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(workforce)) return false;
            assignedCount = FillAutomaticVacancies(workforce, out int free);
            if (assignedCount > 0)
                PublishFeedback($"智能排班补位 {assignedCount} 只，剩余 {free} 只自由镇民", false, null);
            return assignedCount > 0;
        }

        private int _reservedResidents = -1;
        public bool CustomReserve => _reservedResidents >= 0;
        public int ReserveTarget(int population) => CustomReserve ?
            Mathf.Min(_reservedResidents, population) : Mathf.RoundToInt(population * .2f);

        public void SetReserveTarget(int count)
        {
            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf)) return;
            _reservedResidents = Mathf.Clamp(count, -1, wf.TotalWorkerCount);
        }

        // Only an explicit rebalance may free existing workers. Keep single-worker shops staffed first.
        public void ApplyReserveTarget()
        {
            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf)) return;
            var workers = new List<ITownWorkerInfo>();
            wf.GetAllWorkers(workers);
            int free = 0;
            var counts = new Dictionary<ITownBuilding,int>();
            foreach (var w in workers)
            {
                var b = w.AssignedBuilding;
                if (!TownBuildingRegistry.IsAlive(b)) { free++; continue; }
                counts.TryGetValue(b,out int n);
                counts[b] = n+1;
            }
            int target = ReserveTarget(workers.Count);
            if (free < target)
            {
                while (free < target)
                {
                    ITownWorkerInfo pick = null;
                    int most = 0;
                    foreach (var w in workers)
                    {
                        var b = w.AssignedBuilding;
                        if (!TownBuildingRegistry.IsAlive(b) || !counts.TryGetValue(b,out int n) || n <= most) continue;
                        pick = w;
                        most = n;
                    }
                    if (pick == null) break;
                    var site = pick.AssignedBuilding;
                    workers.Remove(pick);
                    if (!wf.TryUnassignSpecificWorker(pick,out _)) continue;
                    counts[site]--;
                    free++;
                }
            }
            else FillAutomaticVacancies(wf,out free);
            PublishFeedback($"自由镇民 {free} 只 · 预留目标 {target} 只",false,null);
        }

        // Automatic fills alone never dismiss existing workers.
        private readonly List<ITownWorkerInfo> _automaticRoster = new List<ITownWorkerInfo>();
        private int FillAutomaticVacancies(IWorkforceService workforce, out int free)
        {
            workforce.GetAllWorkers(_automaticRoster);
            free = 0;
            foreach (var worker in _automaticRoster)
                if (!TownBuildingRegistry.IsAlive(worker.AssignedBuilding)) free++;
            int budget = free - ReserveTarget(_automaticRoster.Count);
            _automaticRoster.Clear();
            if (budget <= 0) return 0;
            int assignedCount = 0;
            var candidates = new List<ITownBuilding>();
            foreach (var building in TownBuildingRegistry.Buildings)
            {
                if (CanScheduleAt(building)) candidates.Add(building);
            }
            candidates.Sort((left, right) =>
            {
                int priority = config.FindRule(left.BuildingId).productionPriority.CompareTo(config.FindRule(right.BuildingId).productionPriority);
                return priority != 0 ? priority : left.InstanceId.CompareTo(right.InstanceId);
            });

            // Staff distinct production steps first, then fill the remaining slots in priority order.
            foreach (var building in candidates)
            {
                if (assignedCount >= budget) break;
                if (workforce.GetAssignedWorkerCount(building) != 0) continue;
                if (CanScheduleAt(building) && workforce.TryAssignNextAvailableWorker(building, false, GetMaxWorkers(building), out _, out _)) assignedCount++;
            }
            foreach (var building in candidates)
            {
                if (assignedCount >= budget) break;
                if (!CanScheduleAt(building)) continue;
                int maxWorkers = GetMaxWorkers(building);
                int vacancies = maxWorkers - workforce.GetAssignedWorkerCount(building);
                for (int i = 0; i < vacancies && assignedCount < budget; i++)
                {
                    if (!workforce.TryAssignNextAvailableWorker(building, false, maxWorkers, out _, out _)) break;
                    assignedCount++;
                }
            }

            free -= assignedCount;
            return assignedCount;
        }

        public bool TryPanelAssignSpecificWorker(ITownWorkerInfo worker, ITownBuilding building, out string message)
        {
            EnsureInitialized();
            var workforce = TownWorkforceServiceRegistry.Current;
            if (worker == null || !TownWorkforceServiceRegistry.IsAlive(workforce) || !CanScheduleAt(building))
            {
                message = "团子或岗位不可用";
                return false;
            }
            bool assigned = workforce.TryAssignSpecificWorker(worker, building, GetMaxWorkers(building), out message);
            if (assigned) message = $"{worker.DisplayName} 已调派到 {building.DisplayName}";
            PublishFeedback(message, !assigned, building);
            return assigned;
        }

        public bool CanScheduleAt(ITownBuilding building)
        {
            if (!IsOperational(building) || !IsBuildingUnlocked(building.BuildingId, out _)) return false;
            var rule = config.FindRule(building.BuildingId);
            return rule != null && (rule.hasRecipe || rule.isRetailStore) && rule.GetMaxWorkers(building.Level) > 0;
        }

        private static bool IsOperational(ITownBuilding building)
            => TownBuildingRegistry.IsAlive(building) && building.IsConstructed && !building.IsHiddenForRelocation;

        public void GetBuildingWorkers(ITownBuilding building, List<ITownWorkerInfo> results)
        {
            if (results == null) return;
            results.Clear();
            var wf = TownWorkforceServiceRegistry.Current;
            if (TownWorkforceServiceRegistry.IsAlive(wf)) wf.GetWorkersAtBuilding(building, results);
        }

        public bool TryPanelAssignWorker(ITownBuilding building, bool allowReassignFromOtherBuilding, out string message)
        {
            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf) || !TownBuildingRegistry.IsAlive(building))
            {
                message = "排班系统不可用";
                PublishFeedback(message, true, building);
                return false;
            }

            if (wf.TryAssignNextAvailableWorker(building, allowReassignFromOtherBuilding, GetMaxWorkers(building), out var worker, out string fail))
            {
                message = $"{worker.DisplayName} 已调派到 {building.DisplayName}";
                PublishFeedback(message, false, building);
                return true;
            }

            message = fail;
            PublishFeedback(fail, true, building);
            return false;
        }

        public bool TryPanelUnassignWorker(ITownBuilding building, out string message)
        {
            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf))
            {
                message = "排班系统不可用";
                return false;
            }

            if (wf.TryUnassignOneWorker(building, out var worker, out string fail))
            {
                message = $"{worker.DisplayName} 已下岗";
                PublishFeedback(message, false, building);
                return true;
            }

            message = fail;
            PublishFeedback(fail, true, building);
            return false;
        }

        public bool TryPanelUnassignSpecific(ITownWorkerInfo worker, out string message)
        {
            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf) || worker == null)
            {
                message = "排班系统不可用";
                return false;
            }

            bool ok = wf.TryUnassignSpecificWorker(worker, out message);
            if (ok) message = $"{worker.DisplayName} 已下岗";
            PublishFeedback(message, !ok, worker.AssignedBuilding);
            return ok;
        }

        public bool TryTriggerPlazaRally(ITownBuilding plaza, out string message)
        {
            if (_rallyCooldownRemaining > 0f)
            {
                message = $"集合铃冷却中 ({_rallyCooldownRemaining:0.0}s)";
                PublishFeedback(message, true, plaza);
                return false;
            }

            var wf = TownWorkforceServiceRegistry.Current;
            if (!TownWorkforceServiceRegistry.IsAlive(wf))
            {
                message = "排班系统不可用";
                return false;
            }

            wf.RallyAndCheerAllWorkers(plaza);
            _rallyCooldownRemaining = config.rallyCooldownSeconds;
            message = "全镇集合鼓舞！团子们元气满满~";
            PublishFeedback(message, false, plaza);
            return true;
        }

        private static void PublishFeedback(string msg, bool warn, ITownBuilding at)
        {
            bool hasPos = TownBuildingRegistry.IsAlive(at);
            Vector3 pos = hasPos ? at.WorldCenter + Vector3.up * 3.0f : Vector3.zero;
            EventBus.Publish(new EconomyActionFeedbackEvent(msg, warn, pos, hasPos));
        }

        // ---------------------------------------------------------------------
        // ISaveable
        // ---------------------------------------------------------------------

        public string CaptureStateJson()
        {
            EnsureInitialized();
            var p = new EconomySavePayload
            {
                collection = _collection,
                inventory = _inventory.CaptureSnapshot(),
                freeBuildMode = freeBuildMode,
                mealsConsumed = TotalMealsConsumed,
                customReserve = CustomReserve,
                reservedResidents = _reservedResidents,
                fallbackRations = TotalFallbackRations,
                rallyCooldown = _rallyCooldownRemaining,
                currentStarLevel = CurrentStarLevel,
                researchRulesVersion = 1, legacyStar = _legacyStar,
                completedCaravanOrders = TotalOrdersCompleted,
                caravanRefreshCooldown = CaravanRefreshCooldownRemaining,
                nextCaravanTemplate = _caravan.NextTemplate,
                activeCaravanOrders = new List<CaravanOrderEntry>()
            };
            _caravan.GetActiveOrders(p.activeCaravanOrders);
            p.buildings.AddRange(_pendingStates);

            foreach (var kv in _states)
            {
                var s = kv.Value;
                if (s == null || !TownBuildingRegistry.IsAlive(s.Building)) continue;
                p.buildings.Add(new BuildingStateSave
                {
                    instanceId = s.BuildingInstanceId,
                    buildingId = s.BuildingId,
                    cellX = s.Building.PrimaryCell.x,
                    cellY = s.Building.PrimaryCell.y,
                    progress = s.CycleProgress,
                    line = s.Line, cycles = s.CompletedCycles
                });
            }

            return JsonUtility.ToJson(p);
        }

        public void RestoreStateJson(string json)
        {
            if (!TryRestoreStateJson(json))
                throw new InvalidOperationException("经济存档数据无效或已损坏。");
        }

        public bool TryBoostBuildingProgress(ITownBuilding building, float amount01, out float added)
        {
            added = 0f;
            if (!TownBuildingRegistry.IsAlive(building) || !building.IsConstructed || amount01 <= 0f) return false;
            if (!_states.TryGetValue(building.InstanceId, out var state)) return false;
            float before = state.CycleProgress;
            state.CycleProgress = Mathf.Min(1f, before + amount01);
            added = Mathf.Max(0f, state.CycleProgress - before);
            if (added <= 0.001f && before >= 0.999f)
            {
                // Already full, still give a small cheer bonus of +1 HappyHeart!
                _inventory.Add(TownResourceType.HappyHeart, 1, "助威加油");
                added = 0.05f;
            }
            return true;
        }

        public void GrantRewardResources(int gold, int hearts, string reason)
        {
            EnsureInitialized();
            if (gold > 0) _inventory.Add(TownResourceType.Gold, gold, reason);
            if (hearts > 0) _inventory.Add(TownResourceType.HappyHeart, hearts, reason);
        }

        public bool TryRestoreStateJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;

            EconomySavePayload payload;
            try
            {
                payload = JsonUtility.FromJson<EconomySavePayload>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }
            if (payload == null || payload.inventory == null) return false;

            EnsureInitialized();
            freeBuildMode = payload.freeBuildMode;
            TotalMealsConsumed = payload.mealsConsumed;
            _reservedResidents = payload.customReserve ? Mathf.Max(0,payload.reservedResidents) : -1;
            TotalFallbackRations = payload.fallbackRations;
            _rallyCooldownRemaining = payload.rallyCooldown;
            int oldStar = CurrentStarLevel;
            bool multiStar = config.enableMultiStarProgression;
            CurrentStarLevel = multiStar ? Mathf.Clamp(payload.currentStarLevel, 1, MaxStarLevel) : 1;
            _legacyStar = payload.researchRulesVersion == 0 ? CurrentStarLevel : Mathf.Clamp(payload.legacyStar, 0, CurrentStarLevel);
            _caravan.Restore(CurrentStarLevel, multiStar ? payload.completedCaravanOrders : 0,
                multiStar ? payload.caravanRefreshCooldown : 0f, payload.nextCaravanTemplate, payload.activeCaravanOrders, multiStar);

            _states.Clear();
            _pendingStates.Clear();
            if (payload.buildings != null)
            {
                foreach (var saved in payload.buildings)
                {
                    var building = TownBuildingRegistry.FindByInstanceId(saved.instanceId);
                    if (!TownBuildingRegistry.IsAlive(building) || building.BuildingId != saved.buildingId ||
                        building.PrimaryCell != new Vector2Int(saved.cellX,saved.cellY))
                    {
                        building = TownBuildingRegistry.FindByPrimaryCell(new Vector2Int(saved.cellX, saved.cellY));
                    }
                    if (TownBuildingRegistry.IsAlive(building) && building.BuildingId == saved.buildingId)
                    {
                        _states[building.InstanceId] = new BuildingProductionState(building)
                        {
                            CycleProgress = saved.progress,
                            Line = Mathf.Clamp(saved.line,0,2), CompletedCycles = saved.cycles
                        };
                    }
                    else
                    {
                        _pendingStates.Add(saved);
                    }
                }
            }

            _inventory.ResetFromConfig(config);
            RefreshWarehouseCapacity();
            RestoreCollection(payload.collection);
            _inventory.RestoreSnapshot(payload.inventory);
            if (oldStar != CurrentStarLevel) EventBus.Publish(new StarLevelChangedEvent(oldStar, CurrentStarLevel));
            if (multiStar) _caravan.PublishUpdated("商队订单已读档");
            _lastPopulation = -1;
            _lastGoalsDone = -1;
            RefreshDerived();
            return true;
        }
    }
}

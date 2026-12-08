using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.EconomyProd
{
    /// <summary>One line of the 1-star milestone checklist shown on the Town Plaza panel.</summary>
    public sealed class MilestoneGoalEntry
    {
        public string Label;
        public string Detail;
        public bool Done;
    }

    /// <summary>
    /// M6_EconomyProd orchestrator (references ONLY M0_Core): warehouse, production chain, build/upgrade/demolish
    /// cost gating, bread consumption, population cap, recruit cost, 1-star goals, dual-track panel bridge and ISaveable.
    /// </summary>
    [DisallowMultipleComponent]
    public class TownEconomyManager : MonoBehaviour, IEconomyService, ISaveable
    {
        [Serializable]
        private class BuildingStateSave
        {
            public int instanceId;
            public string buildingId;
            public int cellX;
            public int cellY;
            public float progress;
            public int cycles;
        }

        [Serializable]
        private class EconomySavePayload
        {
            public ResourceInventorySnapshot inventory;
            public bool freeBuildMode;
            public int mealsConsumed;
            public int fallbackRations;
            public float rallyCooldown;
            public List<BuildingStateSave> buildings = new List<BuildingStateSave>();
        }

        [Header("Config")]
        [SerializeField] private EconomyConfigSO config;
        [SerializeField] private bool autoStepInUpdate = true;
        [SerializeField] private bool freeBuildMode;

        private readonly ResourceInventory _inventory = new ResourceInventory();
        private readonly Dictionary<int, BuildingProductionState> _states = new Dictionary<int, BuildingProductionState>();
        private readonly List<BuildingStateSave> _pendingStates = new List<BuildingStateSave>();
        private readonly List<ITownWorkerInfo> _scratchWorkers = new List<ITownWorkerInfo>(8);
        private readonly List<ITownBuilding> _scratchBuildings = new List<ITownBuilding>(32);
        private readonly HashSet<int> _seenIds = new HashSet<int>();
        private readonly List<int> _removeIds = new List<int>(8);

        private bool _initialized;
        private bool _eventsBound;
        private int _lastPopulation = -1;
        private int _lastPopulationCap = -1;
        private int _lastGoalsDone = -1;
        private float _rallyCooldownRemaining;
        private int _manualPopulation;

        public EconomyConfigSO Config => config;
        public ResourceInventory Inventory => _inventory;
        public int TotalMealsConsumed { get; private set; }
        public int TotalFallbackRations { get; private set; }
        public float SimulationSpeedMultiplier { get; set; } = 1f;
        public float RallyCooldownRemaining => _rallyCooldownRemaining;
        public int TotalProductionStates => _states.Count;
        public bool AutoStepInUpdate { get => autoStepInUpdate; set => autoStepInUpdate = value; }
        public string SaveKey => "M6_EconomyProd";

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
            config = newConfig;
            _initialized = false;
            EnsureInitialized();
            if (!resetInventory) return;
            _inventory.ResetFromConfig(config);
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

            _inventory.ResetFromConfig(config);
            TownEconomyServiceRegistry.Register(this);
        }

        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<BuildingConstructionCompletedEvent>(OnBuildingConstructionCompleted);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
        }

        private void OnBuildingConstructionCompleted(BuildingConstructionCompletedEvent e)
        {
            RefreshDerived();
        }

        private void OnBuildingDemolished(BuildingDemolishedEvent e)
        {
            RefreshDerived();
        }

        // ---------------------------------------------------------------------
        // Simulation
        // ---------------------------------------------------------------------

        public void StepSimulation(float dt)
        {
            EnsureInitialized();
            if (dt <= 0f) return;

            float simDt = dt * Mathf.Max(0f, SimulationSpeedMultiplier);
            if (_rallyCooldownRemaining > 0f)
            {
                _rallyCooldownRemaining = Mathf.Max(0f, _rallyCooldownRemaining - simDt);
            }

            var wf = TownWorkforceServiceRegistry.Current;
            bool hasWorkforce = TownWorkforceServiceRegistry.IsAlive(wf);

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

                _scratchWorkers.Clear();
                if (hasWorkforce) wf.GetWorkersAtBuilding(b, _scratchWorkers);
                state.Step(simDt, config, _inventory, _scratchWorkers);
            }

            _removeIds.Clear();
            foreach (var kv in _states)
            {
                if (!_seenIds.Contains(kv.Key) && !IsHiddenButAlive(kv.Value.Building)) _removeIds.Add(kv.Key);
            }
            for (int i = 0; i < _removeIds.Count; i++) _states.Remove(_removeIds[i]);

            RefreshDerived();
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
                bool match = p.instanceId == state.BuildingInstanceId && p.buildingId == state.BuildingId;
                if (!match && state.Building != null)
                {
                    var cell = state.Building.PrimaryCell;
                    match = p.buildingId == state.BuildingId && p.cellX == cell.x && p.cellY == cell.y;
                }
                if (!match) continue;

                state.CycleProgress = p.progress;
                state.CompletedCycles = p.cycles;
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
        public void RefreshDerived()
        {
            EnsureInitialized();

            int pop = CurrentPopulation;
            int cap = PopulationCapacity;
            if (pop != _lastPopulation || cap != _lastPopulationCap)
            {
                string reason = _lastPopulation < 0 ? "初始化" : (cap != _lastPopulationCap ? "人口上限变化" : "人口变化");
                _lastPopulation = pop;
                _lastPopulationCap = cap;
                EventBus.Publish(new PopulationChangedEvent(pop, cap, reason));
            }

            int done = CountGoalsDone();
            if (done != _lastGoalsDone)
            {
                _lastGoalsDone = done;
                EventBus.Publish(new MilestoneGoalUpdatedEvent(1, done, 4, done >= 4));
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
                Label = "伐木营地 + 麦田农场 + 面包房 生产链",
                Detail = $"{(lumber ? "伐" : "-")}{(farm ? "麦" : "-")}{(bakery ? "烘" : "-")}",
                Done = chain
            });

            int pop = CurrentPopulation;
            results.Add(new MilestoneGoalEntry
            {
                Label = $"人口达到 {g.targetPopulation} 只",
                Detail = $"{Mathf.Min(pop, g.targetPopulation)}/{g.targetPopulation}",
                Done = pop >= g.targetPopulation
            });

            int breadMade = _inventory.GetTotalProduced(TownResourceType.Bread);
            results.Add(new MilestoneGoalEntry
            {
                Label = $"累计烤出 {g.targetBreadProduced} 个软绵面包",
                Detail = $"{Mathf.Min(breadMade, g.targetBreadProduced)}/{g.targetBreadProduced}",
                Done = breadMade >= g.targetBreadProduced
            });
        }

        private readonly List<MilestoneGoalEntry> _goalScratch = new List<MilestoneGoalEntry>(4);

        public int CountGoalsDone()
        {
            GetStar1Goals(_goalScratch);
            int n = 0;
            for (int i = 0; i < _goalScratch.Count; i++) if (_goalScratch[i].Done) n++;
            return n;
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
                if (TownBuildingRegistry.IsAlive(b) && b.IsConstructed && b.BuildingId == buildingId) n++;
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

        public bool CanAffordBuild(string buildingId, int level, out string reason)
        {
            reason = string.Empty;
            if (freeBuildMode) return true;
            var cost = GetBuildCost(buildingId, level);
            if (_inventory.HasEnough(cost)) return true;
            reason = "建造资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool TrySpendForBuild(string buildingId, int level, out string reason)
        {
            reason = string.Empty;
            if (freeBuildMode) return true;
            var cost = GetBuildCost(buildingId, level);
            if (_inventory.TrySpendBatch(cost, "建造")) return true;
            reason = "建造资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool CanAffordUpgrade(string buildingId, int fromLevel, int toLevel, out string reason)
        {
            reason = string.Empty;
            if (freeBuildMode) return true;
            var cost = GetUpgradeCost(buildingId, fromLevel, toLevel);
            if (_inventory.HasEnough(cost)) return true;
            reason = "升级资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public bool TrySpendForUpgrade(string buildingId, int fromLevel, int toLevel, out string reason)
        {
            reason = string.Empty;
            if (freeBuildMode) return true;
            var cost = GetUpgradeCost(buildingId, fromLevel, toLevel);
            if (_inventory.TrySpendBatch(cost, "升级")) return true;
            reason = "升级资源不足: " + _inventory.FormatMissing(cost);
            return false;
        }

        public void GrantDemolishRefund(string buildingId, int level)
        {
            EnsureInitialized();
            if (freeBuildMode) return;
            var rule = config.FindRule(buildingId);
            if (rule == null) return;

            var cost = GetBuildCost(buildingId, Mathf.Max(1, level));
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
                inventory = _inventory.CaptureSnapshot(),
                freeBuildMode = freeBuildMode,
                mealsConsumed = TotalMealsConsumed,
                fallbackRations = TotalFallbackRations,
                rallyCooldown = _rallyCooldownRemaining
            };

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
                    cycles = s.CompletedCycles
                });
            }

            return JsonUtility.ToJson(p);
        }

        public void RestoreStateJson(string json)
        {
            TryRestoreStateJson(json);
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
            TotalFallbackRations = payload.fallbackRations;
            _rallyCooldownRemaining = payload.rallyCooldown;

            _states.Clear();
            _pendingStates.Clear();
            if (payload.buildings != null)
            {
                foreach (var saved in payload.buildings)
                {
                    var building = TownBuildingRegistry.FindByInstanceId(saved.instanceId);
                    if (!TownBuildingRegistry.IsAlive(building) || building.BuildingId != saved.buildingId)
                    {
                        building = TownBuildingRegistry.FindByPrimaryCell(new Vector2Int(saved.cellX, saved.cellY));
                    }
                    if (TownBuildingRegistry.IsAlive(building) && building.BuildingId == saved.buildingId)
                    {
                        _states[building.InstanceId] = new BuildingProductionState(building)
                        {
                            CycleProgress = saved.progress,
                            CompletedCycles = saved.cycles
                        };
                    }
                    else
                    {
                        _pendingStates.Add(saved);
                    }
                }
            }

            _inventory.RestoreSnapshot(payload.inventory);
            _lastPopulation = -1;
            _lastGoalsDone = -1;
            RefreshDerived();
            return true;
        }
    }
}

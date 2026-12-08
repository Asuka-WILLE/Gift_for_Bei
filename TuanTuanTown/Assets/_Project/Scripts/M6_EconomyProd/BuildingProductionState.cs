using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.EconomyProd
{
    /// <summary>Per-building runtime production tracker driven by TownEconomyManager.</summary>
    public sealed class BuildingProductionState
    {
        public ITownBuilding Building;
        public int BuildingInstanceId;
        public string BuildingId;
        public float CycleProgress;
        public int CompletedCycles;
        public int AssignedWorkerCount;
        public int ActiveWorkerCount;
        public float CombinedEfficiencyMultiplier;
        public string StatusText = "无在岗团子";
        public bool IsBlockedByInput;
        public bool IsBlockedByStorage;
        public float LastOutputPerMinute;

        public BuildingProductionState(ITownBuilding building)
        {
            Building = building;
            BuildingInstanceId = building.InstanceId;
            BuildingId = building.BuildingId;
        }

        public void Step(float dt, EconomyConfigSO config, ResourceInventory inventory, List<ITownWorkerInfo> workers)
        {
            IsBlockedByInput = false;
            IsBlockedByStorage = false;
            AssignedWorkerCount = 0;
            ActiveWorkerCount = 0;
            CombinedEfficiencyMultiplier = 0f;
            LastOutputPerMinute = 0f;

            var rule = config != null ? config.FindRule(BuildingId) : null;
            if (rule == null || !rule.hasRecipe)
            {
                StatusText = rule == null ? "无产出配方" : "提供设施效果";
                return;
            }

            if (!TownBuildingRegistry.IsAlive(Building) || !Building.IsConstructed)
            {
                StatusText = "施工中";
                return;
            }

            int level = Mathf.Max(1, Building.Level);
            int maxWorkers = rule.GetMaxWorkers(level);
            AssignedWorkerCount = workers != null ? workers.Count : 0;

            float effSum = 0f;
            int counted = 0;
            if (workers != null)
            {
                for (int i = 0; i < workers.Count && counted < maxWorkers; i++)
                {
                    var w = workers[i];
                    if (w == null) continue;
                    counted++;
                    if (!w.IsActivelyWorking) continue;
                    ActiveWorkerCount++;
                    effSum += w.WorkEfficiencyMultiplier;
                }
            }

            float levelMul = rule.GetLevelSpeedMultiplier(level);
            CombinedEfficiencyMultiplier = effSum * levelMul;
            float cycle = Mathf.Max(0.1f, rule.cycleSeconds);
            LastOutputPerMinute = ComputePrimaryOutputAmount(rule) * (CombinedEfficiencyMultiplier / cycle) * 60f;

            if (AssignedWorkerCount == 0)
            {
                StatusText = "无在岗团子";
                return;
            }
            if (ActiveWorkerCount == 0)
            {
                StatusText = "团子赶路/休息中";
                return;
            }

            if (CycleProgress < 1f)
            {
                CycleProgress = Mathf.Min(1f, CycleProgress + dt * CombinedEfficiencyMultiplier / cycle);
            }

            if (CycleProgress < 1f)
            {
                StatusText = "生产中";
                return;
            }

            // Cycle finished: verify inputs and storage atomically.
            if (!inventory.HasEnough(rule.inputs))
            {
                IsBlockedByInput = true;
                StatusText = "缺少原料: " + inventory.FormatMissing(rule.inputs);
                return;
            }

            for (int i = 0; i < rule.outputs.Length; i++)
            {
                var o = rule.outputs[i];
                if (o.resource == TownResourceType.Gold) continue;
                if (inventory.GetAmount(o.resource) >= inventory.GetCapacity(o.resource))
                {
                    IsBlockedByStorage = true;
                    StatusText = $"仓库已满: {ResourceAmount.GetDisplayName(o.resource)}";
                    return;
                }
            }

            string reason = $"{Building.DisplayName}产出";
            if (!inventory.TrySpendBatch(rule.inputs, reason))
            {
                IsBlockedByInput = true;
                StatusText = "缺少原料: " + inventory.FormatMissing(rule.inputs);
                return;
            }

            Vector3 popPos = Building.WorldCenter + Vector3.up * 3.2f;
            for (int i = 0; i < rule.outputs.Length; i++)
            {
                var o = rule.outputs[i];
                int stored = inventory.Add(o.resource, o.amount, reason);
                if (stored <= 0) continue;
                EventBus.Publish(new ProductionCompletedEvent(
                    Building.GameObject, BuildingId, BuildingInstanceId, o.resource, stored, ActiveWorkerCount, CombinedEfficiencyMultiplier));
                EventBus.Publish(new EconomyActionFeedbackEvent(
                    $"+{stored} {ResourceAmount.GetDisplayName(o.resource)}", false, popPos + Vector3.up * (0.45f * i), true));
            }

            CycleProgress = 0f;
            CompletedCycles++;
            StatusText = "生产中";
        }

        private static int ComputePrimaryOutputAmount(BuildingEconomyRule rule)
        {
            if (rule.outputs == null || rule.outputs.Length == 0) return 0;
            return rule.outputs[0].amount;
        }
    }
}

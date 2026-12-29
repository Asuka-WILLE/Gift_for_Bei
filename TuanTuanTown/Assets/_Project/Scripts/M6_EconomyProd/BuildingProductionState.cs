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
        public int Line;
        internal static readonly ResourceAmount[] Timber={new ResourceAmount(TownResourceType.Wood,2)};
        internal static readonly ResourceAmount[] Boards={new ResourceAmount(TownResourceType.Plank,2)};
        static readonly ResourceAmount[] Rocks={new ResourceAmount(TownResourceType.Stone,2)};
        static readonly ResourceAmount[] Bricks={new ResourceAmount(TownResourceType.Brick,2)};
        static readonly ResourceAmount[] Glass={new ResourceAmount(TownResourceType.StainedGlass,2)};
        static readonly ResourceAmount[] Parts={new ResourceAmount(TownResourceType.FineComponent,2),new ResourceAmount(TownResourceType.FireworkPack,1)};
        public string LineName => Line==0 ? "联合生产" : BuildingId==MarketCatalog.Materials ?
            (Line==1?"木材 → 木板":"石料 → 石砖") : (Line==1?"石砖 → 彩绘玻璃":"木板 → 构件、烟花");

        public void SelectRecipe(ref ResourceAmount[] inputs,ref ResourceAmount[] outputs)
        {
            if(Line==0) return;
            if(BuildingId==MarketCatalog.Materials)
            {
                inputs=Line==1?Timber:Rocks;
                outputs=Line==1?Boards:Bricks;
            }
            if(BuildingId==MarketCatalog.Fine)
            {
                inputs=Line==1?Bricks:Boards;
                outputs=Line==1?Glass:Parts;
            }
        }
        public int CompletedCycles;
        public int AssignedWorkerCount;
        public int ActiveWorkerCount;
        public float CombinedEfficiencyMultiplier;
        public string StatusText = "无在岗团子";
        public bool IsBlockedByInput;
        public bool IsBlockedByStorage;
        public float LastOutputPerMinute;

        // Pace production independently of hunger, day length and the player's speed controls.
        // Keep staple food flowing as population rises. Extra workers and upgrades still help.
        public static float PacedRate(string id, float rate, int stars)
        {
            if (rate <= 0f) return 0f;
            bool staple = id == "B_WheatFarm" || id == "B_CozyBakery";
            float scale = staple ? .9f : stars <= 1 ? .82f : stars == 2 ? .72f : .65f;
            float bonus = Mathf.Max(0f, rate - 2f);
            return scale * (rate - bonus * (staple ? .15f : .42f));
        }

        public BuildingProductionState(ITownBuilding building)
        {
            Building = building;
            BuildingInstanceId = building.InstanceId;
            BuildingId = building.BuildingId;
        }

        public void Step(float dt, EconomyConfigSO config, ResourceInventory inventory, List<ITownWorkerInfo> workers, int starLevel = 1, bool recipeUnlocked = true)
        {
            IsBlockedByInput = false;
            IsBlockedByStorage = false;
            AssignedWorkerCount = 0;
            ActiveWorkerCount = 0;
            CombinedEfficiencyMultiplier = 0f;
            LastOutputPerMinute = 0f;

            var rule = config != null ? config.FindRule(BuildingId) : null;
            if (!TownBuildingRegistry.IsAlive(Building) || !Building.IsConstructed)
            {
                StatusText = "施工中";
                return;
            }
            if (rule == null || (!rule.hasRecipe && !rule.isRetailStore))
            {
                StatusText = rule == null ? "无产出配方" : "提供设施效果";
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

            var wl = TownWorldLoopRegistry.Current;
            bool hasWl = TownWorldLoopRegistry.IsAlive(wl);
            float worldSpeedMul = hasWl ? Mathf.Max(0.1f, wl.GetBuildingProductionSpeedMultiplier(BuildingId)) : 1f;
            float haulMul = hasWl ? Mathf.Max(1f, wl.GetBuildingOutputQuantityMultiplier(BuildingId)) : 1f;

            var syn = BuildingSynergyRegistry.Current;
            bool hasSyn = BuildingSynergyRegistry.IsAlive(syn);
            float synergySpeedMul = hasSyn ? Mathf.Max(1f, syn.GetProductionSpeedMultiplier(Building)) : 1f;
            float synergySaleMul = hasSyn ? Mathf.Max(1f, syn.GetSaleValueMultiplier(Building)) : 1f;
            float synergyHeartMul = hasSyn ? Mathf.Max(1f, syn.GetHeartBonusMultiplier(Building)) : 1f;

            float levelMul = rule.GetLevelSpeedMultiplier(level);
            CombinedEfficiencyMultiplier = effSum * levelMul * worldSpeedMul * synergySpeedMul;
            float rate = config.enableMultiStarProgression
                ? PacedRate(BuildingId, CombinedEfficiencyMultiplier, starLevel)
                : CombinedEfficiencyMultiplier;
            float cycle = Mathf.Max(0.1f, rule.cycleSeconds);
            bool useAdvanced = recipeUnlocked && CanRunAdvanced(rule, inventory, starLevel);
            var inputs = useAdvanced ? rule.advancedInputs : rule.inputs;
            var outputs = useAdvanced ? rule.advancedOutputs : rule.outputs;
            SelectRecipe(ref inputs,ref outputs);
            if (outputs.Length > 0) LastOutputPerMinute = Mathf.Max(1, Mathf.RoundToInt(outputs[0].amount * haulMul)) * (rate / cycle) * 60f;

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
                CycleProgress = Mathf.Min(1f, CycleProgress + dt * rate / cycle);
            }

            if (CycleProgress < 1f)
            {
                StatusText = rule.isRetailStore ? "营业中" : "生产中";
                return;
            }

            if (rule.isRetailStore)
            {
                CompleteRetailSale(config.retailItems, inventory, level, synergySaleMul, synergyHeartMul);
                return;
            }

            if (!inventory.HasEnough(inputs))
            {
                IsBlockedByInput = true;
                StatusText = "缺少原料: " + inventory.FormatMissing(inputs);
                return;
            }

            if (TryGetFullOutput(inventory, outputs, out var fullResource))
            {
                IsBlockedByStorage = true;
                StatusText = $"仓库已满: {ResourceAmount.GetDisplayName(fullResource)}";
                return;
            }

            string reason = $"{Building.DisplayName}产出";
            if (!inventory.TrySpendBatch(inputs, reason))
            {
                IsBlockedByInput = true;
                StatusText = "缺少原料: " + inventory.FormatMissing(inputs);
                return;
            }

            Vector3 popPos = Building.WorldCenter + Vector3.up * 3.2f;
            for (int i = 0; i < outputs.Length; i++)
            {
                var o = outputs[i];
                int yieldAmount = Mathf.Max(1, Mathf.RoundToInt(o.amount * haulMul));
                int stored = inventory.Add(o.resource, yieldAmount, reason);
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

        private void CompleteRetailSale(RetailItemRule[] items, ResourceInventory inventory, int level, float saleMul = 1f, float heartMul = 1f)
        {
            int maxSale = Mathf.Max(1, Mathf.FloorToInt(CombinedEfficiencyMultiplier)) + level - 1;
            bool rewardCapacityBlocked = false;
            foreach (var item in items)
            {
                if (item == null) continue;
                int excess = inventory.GetAmount(item.resource) - Mathf.Max(0, item.reserveAmount);
                int sold = Mathf.Min(maxSale, excess);
                if (sold <= 0) continue;

                int gold = Mathf.Max(1, Mathf.RoundToInt(sold * item.goldPerUnit * saleMul));
                int hearts = Mathf.Max(0, Mathf.RoundToInt(sold * item.heartPerUnit * heartMul));
                var cost = new[] { new ResourceAmount(item.resource, sold) };
                if (!inventory.TryTrade(cost, gold, hearts, "小卖部零售", out var changes))
                {
                    rewardCapacityBlocked = true;
                    continue;
                }

                CycleProgress = 0f;
                CompletedCycles++;
                StatusText = "营业中";
                foreach (var change in changes) EventBus.Publish(change);
                EventBus.Publish(new StoreSaleCompletedEvent(Building.GameObject, BuildingId, item.resource, sold, gold, hearts));
                EventBus.Publish(new EconomyActionFeedbackEvent(
                    $"售出 {ResourceAmount.GetDisplayName(item.resource)}×{sold}  +{gold} 金币 +{hearts} 快乐爱心",
                    false, Building.WorldCenter + Vector3.up * 3.2f, true));
                return;
            }

            IsBlockedByStorage = rewardCapacityBlocked;
            IsBlockedByInput = !rewardCapacityBlocked;
            StatusText = rewardCapacityBlocked ? "金币或快乐爱心已接近存储上限" : "暂无超出保留库存的商品";
        }

        public static bool CanRunAdvanced(BuildingEconomyRule rule, ResourceInventory inventory, int star)
        {
            if (rule.advancedRecipeMinStar <= 0 || star < rule.advancedRecipeMinStar ||
                !inventory.HasEnough(rule.advancedInputs) || TryGetFullOutput(inventory, rule.advancedOutputs, out _)) return false;
            // Both tea-shop recipes use the same ingredients. Keep tea available for mixed orders.
            return rule.buildingId != "B_MilkTeaShop" || inventory.GetAmount(TownResourceType.MilkTea) >= 4;
        }

        private static bool TryGetFullOutput(ResourceInventory inventory, ResourceAmount[] outputs, out TownResourceType resource)
        {
            foreach (var output in outputs)
            {
                resource = output.resource;
                if (resource == TownResourceType.Gold || resource == TownResourceType.HappyHeart) continue;
                if (inventory.GetAmount(resource) >= inventory.GetCapacity(resource)) return true;
            }
            resource = default;
            return false;
        }
    }
}

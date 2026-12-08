using System;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.EconomyProd
{
    [Serializable]
    public class ResourceSpec
    {
        public TownResourceType resource;
        public int startAmount;
        public int capacity = 100;
    }

    /// <summary>Per-building economy rule: costs, worker slots, production recipe, and population contribution.</summary>
    [Serializable]
    public class BuildingEconomyRule
    {
        public string buildingId;
        public int maxWorkersBase = 3;
        public int extraWorkersPerLevel = 1;

        [Header("Build / Upgrade / Refund")]
        public ResourceAmount[] buildCost = new ResourceAmount[0];
        [Tooltip("Each upgrade step toLevel costs buildCost * (toLevel - 1) * this multiplier (rounded up).")]
        public float upgradeCostMultiplier = 1.5f;
        [Range(0f, 1f)] public float refundFraction = 0.5f;

        [Header("Production Recipe (optional)")]
        public bool hasRecipe;
        public float cycleSeconds = 5f;
        public ResourceAmount[] inputs = new ResourceAmount[0];
        public ResourceAmount[] outputs = new ResourceAmount[0];
        [Tooltip("Cycle-speed multiplier = 1 + this * (level - 1).")]
        public float levelSpeedBonusPerLevel = 0.35f;

        [Header("Population")]
        public int populationCapBonus;
        public int populationCapBonusPerExtraLevel;

        public int GetMaxWorkers(int level)
        {
            return Mathf.Max(0, maxWorkersBase + extraWorkersPerLevel * Mathf.Max(0, level - 1));
        }

        public float GetLevelSpeedMultiplier(int level)
        {
            return 1f + levelSpeedBonusPerLevel * Mathf.Max(0, level - 1);
        }

        public int GetPopulationBonus(int level)
        {
            return populationCapBonus + populationCapBonusPerExtraLevel * Mathf.Max(0, level - 1);
        }
    }

    [Serializable]
    public class Star1GoalConfig
    {
        public int targetCottages = 2;
        public bool requireCoreProdChain = true;
        public int targetPopulation = 6;
        public int targetBreadProduced = 6;
    }

    /// <summary>ScriptableObject-driven 1-star economy table (resources, recipes, costs, recruit, meals, goals).</summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "TuanTuanTown/EconomyProd/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Resources & Warehouse Caps")]
        public ResourceSpec[] resources = new ResourceSpec[0];

        [Header("Population & Recruit")]
        public int basePopulationCap = 2;
        public ResourceAmount[] recruitCosts = new ResourceAmount[0];
        public float rallyCooldownSeconds = 8f;

        [Header("Food (Bread) Consumption")]
        public TownResourceType foodResource = TownResourceType.Bread;
        public int foodAmountPerMeal = 1;
        public float breadSatietyBonus = 65f;
        public float breadMoodBonus = 18f;

        [Header("Building Rules")]
        public BuildingEconomyRule[] buildingRules = new BuildingEconomyRule[0];

        [Header("1-Star Goals")]
        public Star1GoalConfig star1Goals = new Star1GoalConfig();

        public BuildingEconomyRule FindRule(string buildingId)
        {
            if (buildingRules == null || string.IsNullOrEmpty(buildingId)) return null;
            for (int i = 0; i < buildingRules.Length; i++)
            {
                var r = buildingRules[i];
                if (r != null && string.Equals(r.buildingId, buildingId, StringComparison.Ordinal)) return r;
            }
            return null;
        }

        public ResourceSpec FindResource(TownResourceType type)
        {
            if (resources == null) return null;
            for (int i = 0; i < resources.Length; i++)
            {
                if (resources[i] != null && resources[i].resource == type) return resources[i];
            }
            return null;
        }

        /// <summary>Fills this config with the complete 1-star GDD defaults.</summary>
        public void PopulateDefaultStar1Defaults()
        {
            resources = new[]
            {
                new ResourceSpec { resource = TownResourceType.Wood,  startAmount = 18, capacity = 120 },
                new ResourceSpec { resource = TownResourceType.Wheat, startAmount = 6,  capacity = 100 },
                new ResourceSpec { resource = TownResourceType.Bread, startAmount = 6,  capacity = 80 },
                new ResourceSpec { resource = TownResourceType.Gold,  startAmount = 40, capacity = 9999 },
            };

            basePopulationCap = 2;
            recruitCosts = new[]
            {
                new ResourceAmount(TownResourceType.Bread, 4),
                new ResourceAmount(TownResourceType.Wood, 5),
                new ResourceAmount(TownResourceType.Gold, 15),
            };
            rallyCooldownSeconds = 8f;

            foodResource = TownResourceType.Bread;
            foodAmountPerMeal = 1;
            breadSatietyBonus = 65f;
            breadMoodBonus = 18f;

            buildingRules = new[]
            {
                new BuildingEconomyRule
                {
                    buildingId = "B_LumberCamp", maxWorkersBase = 3, extraWorkersPerLevel = 1,
                    buildCost = new[] { new ResourceAmount(TownResourceType.Wood, 10), new ResourceAmount(TownResourceType.Gold, 5) },
                    upgradeCostMultiplier = 1.5f, refundFraction = 0.5f,
                    hasRecipe = true, cycleSeconds = 5f,
                    inputs = new ResourceAmount[0],
                    outputs = new[] { new ResourceAmount(TownResourceType.Wood, 3), new ResourceAmount(TownResourceType.Gold, 1) },
                    levelSpeedBonusPerLevel = 0.35f,
                },
                new BuildingEconomyRule
                {
                    buildingId = "B_WheatFarm", maxWorkersBase = 3, extraWorkersPerLevel = 1,
                    buildCost = new[] { new ResourceAmount(TownResourceType.Wood, 12), new ResourceAmount(TownResourceType.Gold, 8) },
                    upgradeCostMultiplier = 1.5f, refundFraction = 0.5f,
                    hasRecipe = true, cycleSeconds = 5f,
                    inputs = new ResourceAmount[0],
                    outputs = new[] { new ResourceAmount(TownResourceType.Wheat, 3), new ResourceAmount(TownResourceType.Gold, 1) },
                    levelSpeedBonusPerLevel = 0.35f,
                },
                new BuildingEconomyRule
                {
                    buildingId = "B_CozyBakery", maxWorkersBase = 3, extraWorkersPerLevel = 1,
                    buildCost = new[] { new ResourceAmount(TownResourceType.Wood, 15), new ResourceAmount(TownResourceType.Gold, 12) },
                    upgradeCostMultiplier = 1.5f, refundFraction = 0.5f,
                    hasRecipe = true, cycleSeconds = 6f,
                    inputs = new[] { new ResourceAmount(TownResourceType.Wheat, 2) },
                    outputs = new[] { new ResourceAmount(TownResourceType.Bread, 2), new ResourceAmount(TownResourceType.Gold, 4) },
                    levelSpeedBonusPerLevel = 0.35f,
                },
                new BuildingEconomyRule
                {
                    buildingId = "B_MushroomCottage", maxWorkersBase = 2, extraWorkersPerLevel = 0,
                    buildCost = new[] { new ResourceAmount(TownResourceType.Wood, 15), new ResourceAmount(TownResourceType.Gold, 10) },
                    upgradeCostMultiplier = 1.5f, refundFraction = 0.5f,
                    hasRecipe = false,
                    populationCapBonus = 3, populationCapBonusPerExtraLevel = 1,
                },
                new BuildingEconomyRule
                {
                    buildingId = "B_TownPlaza", maxWorkersBase = 2, extraWorkersPerLevel = 0,
                    buildCost = new[] { new ResourceAmount(TownResourceType.Wood, 25), new ResourceAmount(TownResourceType.Gold, 25) },
                    upgradeCostMultiplier = 1.5f, refundFraction = 0.5f,
                    hasRecipe = true, cycleSeconds = 8f,
                    inputs = new ResourceAmount[0],
                    outputs = new[] { new ResourceAmount(TownResourceType.Gold, 5) },
                    levelSpeedBonusPerLevel = 0.35f,
                },
            };

            star1Goals = new Star1GoalConfig
            {
                targetCottages = 2,
                requireCoreProdChain = true,
                targetPopulation = 6,
                targetBreadProduced = 6,
            };
        }
    }
}

using System;
using TuanTuanTown.Core;
using UnityEngine;
using static TuanTuanTown.Core.TownResourceType;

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
        public int advancedRecipeMinStar;
        public ResourceAmount[] advancedInputs = new ResourceAmount[0];
        public ResourceAmount[] advancedOutputs = new ResourceAmount[0];
        public int productionPriority;
        public bool isRetailStore;
        public int unlockStar = 1;
        [Tooltip("Cycle-speed multiplier = 1 + this * (level - 1).")]
        public float levelSpeedBonusPerLevel = 0.35f;

        [Header("Population")]
        public int populationCapBonus;
        public int populationCapBonusPerExtraLevel;
        public int warehouseCapacityBonus;
        public int warehouseCapacityBonusPerExtraLevel;
        public float staminaRecoveryBonus;
        public float moodWakeBonus;
        public CareServiceRule careService;

        public int GetWarehouseBonus(int level)
        {
            return warehouseCapacityBonus + warehouseCapacityBonusPerExtraLevel * Mathf.Max(0, level - 1);
        }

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

    [Serializable]
    public class CareServiceRule
    {
        public TownResourceType resource;
        public int amount;
        public float satietyGain;
        public float staminaGain;
        public float moodGain;
    }

    [Serializable]
    public class RetailItemRule
    {
        public TownResourceType resource;
        public int reserveAmount;
        public int goldPerUnit;
        public int heartPerUnit;
    }

    [Serializable]
    public class ZoneUnlockRule
    {
        public int tier;
        public string zoneName;
        public int requiredStar;
        public ResourceAmount[] unlockCost = Array.Empty<ResourceAmount>();
    }

    [Serializable]
    public class Star2GoalConfig
    {
        public int targetPopulation = 8;
        public int targetOrdersCompleted = 2;
        public int targetHeartsProduced = 10;
    }

    [Serializable]
    public class Star3GoalConfig
    {
        public int targetPopulation = 12;
        public int targetOrdersCompleted = 5;
        public int targetHeartsProduced = 30;
    }

    [Serializable]
    public class Star4GoalConfig
    {
        public int targetPopulation = 20;
        public int targetOrdersCompleted = 8;
        public int targetHeartsProduced = 60;
        public bool requireWonderCompleted = true;
    }

    /// <summary>ScriptableObject-driven town economy table.</summary>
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

        [Header("Star Progression & Retail")]
        public bool enableMultiStarProgression;
        [Range(1, 5)] public int maxStarLevel = 3;
        public Star1GoalConfig star1Goals = new Star1GoalConfig();
        public Star2GoalConfig star2Goals = new Star2GoalConfig();
        public Star3GoalConfig star3Goals = new Star3GoalConfig();
        public Star4GoalConfig star4Goals = new Star4GoalConfig();
        public RetailItemRule[] retailItems = new RetailItemRule[0];
        public ZoneUnlockRule[] zoneUnlockRules = Array.Empty<ZoneUnlockRule>();

        public ZoneUnlockRule FindZoneUnlockRule(int tier)
        {
            if (zoneUnlockRules == null) return null;
            foreach (var rule in zoneUnlockRules)
            {
                if (rule != null && rule.tier == tier) return rule;
            }
            return null;
        }

        // Extra definitions for the two research buildings in the release catalog.
        [NonSerialized] private BuildingEconomyRule _berryKitchen, _glazeKiln;
        private static BuildingEconomyRule CreateKiln()
        {
            var kiln = Rule("B_GlazeKiln", 3, 2, 8f, 25,
                new[] { A(Plank, 6), A(Brick, 8), A(Gold, 45) },
                new[] { A(Stone, 3), A(Wood, 1) }, new[] { A(Brick, 5) });
            kiln.advancedRecipeMinStar = 4;
            kiln.advancedInputs = new[] { A(Stone, 3), A(Wood, 1), A(CraftGoods, 1) };
            kiln.advancedOutputs = new[] { A(Brick, 3), A(StainedGlass, 2) };
            return kiln;
        }

        public BuildingEconomyRule FindRule(string buildingId)
        {
            if (buildingId == "B_GlazeKiln") return _glazeKiln ??= CreateKiln();
            if (buildingId == "B_BerryKitchen") return _berryKitchen ??= Rule("B_BerryKitchen", 3, 2, 8f, 25,
                new[] { A(Plank, 8), A(Brick, 6), A(Gold, 42) },
                new[] { A(Wheat, 2), A(Strawberry, 1) }, new[] { A(Bread, 4), A(HappyHeart, 2) });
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
            enableMultiStarProgression = false;
            maxStarLevel = 1;
            zoneUnlockRules = Array.Empty<ZoneUnlockRule>();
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

        public void PopulateDefaultS7Defaults()
        {
            PopulateDefaultStar1Defaults();
            enableMultiStarProgression = true;
            maxStarLevel = 3;
            zoneUnlockRules = new[]
            {
                new ZoneUnlockRule { tier = 1, zoneName = "1★ 中央草地核心区", requiredStar = 1 },
                new ZoneUnlockRule
                {
                    tier = 2, zoneName = "2★ 河畔肥沃农区", requiredStar = 2,
                    unlockCost = new[] { A(Wood, 24), A(Stone, 12), A(Gold, 60) }
                },
                new ZoneUnlockRule
                {
                    tier = 3, zoneName = "3★ 林间矿山工坊区", requiredStar = 3,
                    unlockCost = new[] { A(Plank, 18), A(Brick, 14), A(Gold, 120) }
                }
            };
            resources[(int)Gold].capacity = ResourceInventory.CurrencyCapacity;
            Array.Resize(ref resources, 14);
            resources[(int)Stone] = Spec(Stone, 8, 120);
            resources[(int)Plank] = Spec(Plank, 0, 100);
            resources[(int)Brick] = Spec(Brick, 0, 100);
            resources[(int)Strawberry] = Spec(Strawberry, 0, 80);
            resources[(int)Milk] = Spec(Milk, 0, 80);
            resources[(int)MilkTea] = Spec(MilkTea, 0, 80);
            resources[(int)WarmMeal] = Spec(WarmMeal, 0, 80);
            resources[(int)CraftGoods] = Spec(CraftGoods, 0, 100);
            resources[(int)BlindBox] = Spec(BlindBox, 0, 100);
            resources[(int)HappyHeart] = Spec(HappyHeart, 0, ResourceInventory.CurrencyCapacity);

            FindRule("B_LumberCamp").productionPriority = 10;
            FindRule("B_WheatFarm").productionPriority = 10;
            FindRule("B_CozyBakery").productionPriority = 20;
            FindRule("B_TownPlaza").productionPriority = 60;

            var quarry = Rule("B_StoneQuarry", 1, 3, 5f, 10, new[] { A(Wood, 12), A(Gold, 8) },
                Array.Empty<ResourceAmount>(), new[] { A(Stone, 3), A(Gold, 1) });
            var warehouse = Rule("B_TuanziWarehouse", 2, 0, 0f, 0, new[] { A(Wood, 18), A(Stone, 10), A(Gold, 22) });
            warehouse.warehouseCapacityBonus = 60;
            warehouse.warehouseCapacityBonusPerExtraLevel = 40;
            var materials = Rule("B_MaterialWorkshop", 2, 3, 7f, 20, new[] { A(Wood, 16), A(Stone, 12), A(Gold, 25) },
                new[] { A(Wood, 2), A(Stone, 2) }, new[] { A(Plank, 2), A(Brick, 2) });
            var orchard = Rule("B_StrawberryOrchard", 2, 3, 6f, 10, new[] { A(Wood, 16), A(Stone, 6), A(Gold, 18) },
                Array.Empty<ResourceAmount>(), new[] { A(Strawberry, 3) });
            var craft = Rule("B_CraftWorkshop", 2, 3, 7f, 30, new[] { A(Plank, 6), A(Brick, 4), A(Gold, 28) },
                new[] { A(Plank, 1), A(Wheat, 1) }, new[] { A(CraftGoods, 2) });
            craft.advancedRecipeMinStar = 3;
            craft.advancedInputs = new[] { A(CraftGoods, 3), A(Plank, 1) };
            craft.advancedOutputs = new[] { A(BlindBox, 2) };
            var store = Rule("B_ConvenienceStore", 2, 2, 6f, 50, new[] { A(Plank, 5), A(Brick, 4), A(Gold, 24) });
            store.isRetailStore = true;
            var cafe = Rule("B_CornerCafe", 2, 2, 8f, 50, new[] { A(Plank, 5), A(Brick, 4), A(Gold, 26) },
                new[] { A(Strawberry, 1) }, new[] { A(HappyHeart, 2) });
            cafe.careService = Care(Strawberry, 0f, 75f, 45f);
            var research = Rule("B_ResearchInstitute", 2, 0, 0f, 0,
                new[] { A(Plank, 8), A(Brick, 8), A(Gold, 45), A(HappyHeart, 5) });
            var dairy = Rule("B_DairyRanch", 3, 3, 6f, 10, new[] { A(Plank, 8), A(Brick, 6), A(Gold, 38) },
                Array.Empty<ResourceAmount>(), new[] { A(Milk, 3) });
            var milkTea = Rule("B_MilkTeaShop", 3, 3, 8f, 30, new[] { A(Plank, 8), A(Brick, 6), A(Gold, 42) },
                new[] { A(Strawberry, 2), A(Milk, 1), A(Bread, 1) }, new[] { A(MilkTea, 2) });
            milkTea.careService = Care(MilkTea, 48f, 0f, 35f);
            var canteen = Rule("B_WarmCanteen", 3, 3, 8f, 30, new[] { A(Plank, 10), A(Brick, 8), A(Gold, 48) },
                new[] { A(Bread, 2), A(Milk, 1), A(Strawberry, 1) }, new[] { A(WarmMeal, 3) });
            canteen.careService = Care(WarmMeal, 85f, 38f, 42f);
            var apartment = Rule("B_CreamApartment", 3, 0, 0f, 0, new[] { A(Plank, 12), A(Brick, 12), A(Gold, 55) });
            apartment.populationCapBonus = 8;
            apartment.populationCapBonusPerExtraLevel = 2;
            apartment.staminaRecoveryBonus = 0.40f;

            var pack2 = new[] { quarry, warehouse, materials, orchard, craft, store, cafe, research, dairy, milkTea, canteen, apartment };
            int pack1Count = buildingRules.Length;
            Array.Resize(ref buildingRules, pack1Count + pack2.Length);
            Array.Copy(pack2, 0, buildingRules, pack1Count, pack2.Length);

            retailItems = new[]
            {
                Retail(BlindBox, 0, 12, 3), Retail(CraftGoods, 3, 7, 2), Retail(MilkTea, 2, 9, 2),
                Retail(Strawberry, 3, 3, 1), Retail(Bread, 6, 4, 1), Retail(Plank, 2, 4, 1)
            };
            star2Goals = new Star2GoalConfig();
            star3Goals = new Star3GoalConfig();
        }

        public void PopulateDefaultS9Defaults()
        {
            PopulateDefaultS7Defaults();
            enableMultiStarProgression = true;
            maxStarLevel = 5;

            zoneUnlockRules = new[]
            {
                new ZoneUnlockRule { tier = 1, zoneName = "1★ 中央草地核心区", requiredStar = 1 },
                new ZoneUnlockRule
                {
                    tier = 2, zoneName = "2★ 河畔肥沃农区", requiredStar = 2,
                    unlockCost = new[] { A(Wood, 24), A(Stone, 12), A(Gold, 60) }
                },
                new ZoneUnlockRule
                {
                    tier = 3, zoneName = "3★ 林间矿山工坊区", requiredStar = 3,
                    unlockCost = new[] { A(Plank, 18), A(Brick, 14), A(Gold, 120) }
                },
                new ZoneUnlockRule
                {
                    tier = 4, zoneName = "4★~5★ 商业街与奇观高地", requiredStar = 4,
                    unlockCost = new[] { A(Plank, 24), A(Brick, 20), A(Gold, 180), A(HappyHeart, 20) }
                }
            };

            Array.Resize(ref resources, ResourceInventory.ResourceCount);
            resources[(int)StainedGlass] = Spec(StainedGlass, 0, 100);
            resources[(int)FineComponent] = Spec(FineComponent, 0, 100);
            resources[(int)FireworkPack] = Spec(FireworkPack, 0, 80);
            resources[(int)CreamCake] = Spec(CreamCake, 0, 80);
            resources[(int)DeluxeBento] = Spec(DeluxeBento, 0, 80);

            // Upgrade 3★ food buildings with 4★ luxury recipes (graceful fallback to base recipe so zero deadlock)
            var milkTeaRule = FindRule("B_MilkTeaShop");
            if (milkTeaRule != null)
            {
                milkTeaRule.advancedRecipeMinStar = 4;
                milkTeaRule.advancedInputs = new[] { A(Strawberry, 2), A(Milk, 2), A(Bread, 1) };
                milkTeaRule.advancedOutputs = new[] { A(CreamCake, 2) };
            }
            var canteenRule = FindRule("B_WarmCanteen");
            if (canteenRule != null)
            {
                canteenRule.advancedRecipeMinStar = 4;
                canteenRule.advancedInputs = new[] { A(WarmMeal, 2), A(Strawberry, 1), A(Milk, 1) };
                canteenRule.advancedOutputs = new[] { A(DeluxeBento, 2) };
            }

            // 5 Pack3 4★~5★ High-Tier & Endgame Wonder buildings
            var villa = Rule("B_GardenVilla", 4, 0, 0f, 0,
                new[] { A(Plank, 16), A(Brick, 14), A(StainedGlass, 4), A(Gold, 90) });
            villa.populationCapBonus = 12;
            villa.populationCapBonusPerExtraLevel = 3;
            villa.staminaRecoveryBonus = 0.55f;
            villa.moodWakeBonus = 38f;

            var fineCraft = Rule("B_FineCraftFactory", 4, 3, 8f, 35,
                new[] { A(Plank, 14), A(Brick, 14), A(Gold, 80) },
                new[] { A(Plank, 2), A(Brick, 2) },
                new[] { A(StainedGlass, 2), A(FineComponent, 2), A(FireworkPack, 1) });
            fineCraft.advancedRecipeMinStar = 4;
            fineCraft.advancedInputs = new[] { A(Plank, 2), A(Brick, 2), A(CraftGoods, 1) };
            fineCraft.advancedOutputs = new[] { A(StainedGlass, 3), A(FineComponent, 3), A(FireworkPack, 2) };

            var onsen = Rule("B_OnsenBathhouse", 4, 2, 9f, 55,
                new[] { A(Plank, 14), A(Brick, 12), A(Stone, 10), A(Gold, 85) },
                Array.Empty<ResourceAmount>(),
                new[] { A(HappyHeart, 4), A(Gold, 8) });

            var arcade = Rule("B_ClawArcade", 4, 2, 7f, 55,
                new[] { A(Plank, 12), A(Brick, 10), A(StainedGlass, 4), A(Gold, 95) },
                Array.Empty<ResourceAmount>(),
                new[] { A(Gold, 16), A(HappyHeart, 6) });
            arcade.advancedRecipeMinStar = 4;
            arcade.advancedInputs = new[] { A(BlindBox, 1) };
            arcade.advancedOutputs = new[] { A(Gold, 28), A(HappyHeart, 10) };

            // Endgame Wonder unlocks at 4★ so players can lay foundation & advance Stages 1→2→3 to achieve 5★!
            var wonder = Rule("B_DreamFerrisWheel", 4, 0, 0f, 0,
                new[] { A(Plank, 20), A(Brick, 20), A(StainedGlass, 6), A(FineComponent, 6), A(Gold, 150) });
            wonder.populationCapBonus = 0;

            var pack3 = new[] { villa, fineCraft, onsen, arcade, wonder };
            int existingCount = buildingRules.Length;
            Array.Resize(ref buildingRules, existingCount + pack3.Length);
            Array.Copy(pack3, 0, buildingRules, existingCount, pack3.Length);

            retailItems = new[]
            {
                Retail(DeluxeBento, 2, 22, 5),
                Retail(CreamCake, 2, 18, 4),
                Retail(FireworkPack, 4, 20, 4),
                Retail(FineComponent, 4, 15, 3),
                Retail(StainedGlass, 4, 15, 3),
                Retail(BlindBox, 0, 12, 3),
                Retail(CraftGoods, 3, 7, 2),
                Retail(MilkTea, 2, 9, 2),
                Retail(Strawberry, 3, 3, 1),
                Retail(Bread, 6, 4, 1),
                Retail(Plank, 2, 4, 1)
            };
            star4Goals = new Star4GoalConfig();
        }

        private static ResourceSpec Spec(TownResourceType resource, int amount, int capacity)
            => new ResourceSpec { resource = resource, startAmount = amount, capacity = capacity };

        private static ResourceAmount A(TownResourceType resource, int amount) => new ResourceAmount(resource, amount);

        private static BuildingEconomyRule Rule(string id, int star, int workers, float seconds, int priority,
            ResourceAmount[] cost, ResourceAmount[] inputs = null, ResourceAmount[] outputs = null)
        {
            return new BuildingEconomyRule
            {
                buildingId = id, unlockStar = star, maxWorkersBase = workers, extraWorkersPerLevel = workers > 0 ? 1 : 0,
                buildCost = cost, cycleSeconds = seconds, productionPriority = priority, hasRecipe = outputs != null,
                inputs = inputs ?? Array.Empty<ResourceAmount>(), outputs = outputs ?? Array.Empty<ResourceAmount>()
            };
        }

        private static CareServiceRule Care(TownResourceType resource, float satiety, float stamina, float mood)
            => new CareServiceRule { resource = resource, amount = 1, satietyGain = satiety, staminaGain = stamina, moodGain = mood };

        private static RetailItemRule Retail(TownResourceType resource, int reserve, int gold, int hearts)
            => new RetailItemRule { resource = resource, reserveAmount = reserve, goldPerUnit = gold, heartPerUnit = hearts };
    }
}

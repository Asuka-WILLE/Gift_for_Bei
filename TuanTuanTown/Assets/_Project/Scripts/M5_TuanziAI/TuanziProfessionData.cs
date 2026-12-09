using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>Stable IDs for Pack1 and Pack2 Tuanzi professions.</summary>
    public enum TuanziProfessionId
    {
        Citizen = 0,
        Farmer = 1,
        Lumber = 2,
        Chef = 3,
        Mayor = 4,
        Merchant = 5,
        Shopper = 6,
        Gardener = 7,
        Miner = 8,
        Postman = 9,
        Scholar = 10,
        Cowboy = 11,
        Artisan = 12,
        Patissier = 13,
        Clerk = 14,
        CraftMaster = 15,
        OnsenGuest = 16,
        CelebrationStar = 17
    }

    /// <summary>Head sprout customization options (built-in default + Pack1/Pack3 A_Plant_* replacements).</summary>
    public enum TuanziPlantId
    {
        Default = 0,
        Sprout = 1,
        Clover = 2,
        Daisy = 3,
        Mushroom = 4,
        Strawberry = 5,
        Sunflower = 6
    }

    /// <summary>Autonomous AI finite-state-machine states for M5_TuanziAI.</summary>
    public enum TuanziAIState
    {
        Idle = 0,
        Wander = 1,
        GoToWork = 2,
        Working = 3,
        SeekFood = 4,
        SeekRest = 5,
        SlackSleep = 6,
        PoutStrike = 7,
        GrabbedInterrupted = 8
    }

    /// <summary>Definition of a single profession's accessories, building affinity, and quip lines.</summary>
    [Serializable]
    public class TuanziProfessionSpec
    {
        public TuanziProfessionId professionId = TuanziProfessionId.Citizen;
        public string roleKey = "Citizen";
        public string displayName = "市民团子";
        public string preferredBuildingId = "B_MushroomCottage";
        public string headAccessoryId = "A_Hat_Citizen";
        public string handAccessoryId = "A_Prop_Citizen_Mug";
        public string backAccessoryId = string.Empty;
        public GameObject headPrefab;
        public GameObject handRPrefab;
        public GameObject backPrefab;
        public List<BuildingPropOverride> buildingPropOverrides = new List<BuildingPropOverride>();
        [Range(0.75f, 1.5f)] public float moveSpeedMultiplier = 1.0f;
        public string[] workQuips = Array.Empty<string>();
    }

    /// <summary>Replaces the assigned hand or back prop for a specific workplace.</summary>
    [Serializable]
    public class BuildingPropOverride
    {
        public string buildingId;
        public GameObject handRPrefab;
        public GameObject backPrefab;
    }

    /// <summary>Definition of a replaceable Socket_Sprout head plant prefab.</summary>
    [Serializable]
    public class TuanziPlantSpec
    {
        public TuanziPlantId plantId = TuanziPlantId.Sprout;
        public string accessoryId = "A_Plant_Sprout";
        public string displayName = "经典嫩芽";
        public GameObject prefab;
    }
}

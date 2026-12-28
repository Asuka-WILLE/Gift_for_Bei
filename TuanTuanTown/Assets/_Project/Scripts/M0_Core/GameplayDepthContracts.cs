using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    // -------------------------------------------------------------------
    // Pillar 1: Building Adjacency Synergy System (12 combos)
    // -------------------------------------------------------------------

    public enum BuildingSynergyId
    {
        None = 0,
        AfternoonTeaDistrict = 1,
        HealingLivable = 2,
        PastoralFreshDelivery = 3,
        ArtisanInspiration = 4,
        SweetRetailStrip = 5,
        ForestQuarryLink = 6,
        BakerySupplyChain = 7,
        BerryCreamPair = 8,
        OnsenResortCluster = 9,
        PlazaHeartland = 10,
        CanteenDormLink = 11,
        WonderLandmarkGlow = 12
    }

    public sealed class BuildingSynergyDef
    {
        public readonly BuildingSynergyId Id;
        public readonly string Code;
        public readonly string Title;
        public readonly string BonusSummary;
        public readonly string[] BuildingIdsA;
        public readonly string[] BuildingIdsB;
        public readonly string[] DecorPrefixesB;
        public readonly float MaxDistanceMeters;
        public readonly float ProdSpeedBonus;
        public readonly float SaleValueBonus;
        public readonly float HeartBonus;
        public readonly float RestRecoveryBonus;
        public readonly bool AllowAnyBForWonder;

        public BuildingSynergyDef(
            BuildingSynergyId id,
            string code,
            string title,
            string bonusSummary,
            string[] buildingIdsA,
            string[] buildingIdsB,
            string[] decorPrefixesB,
            float maxDistanceMeters,
            float prodSpeedBonus,
            float saleValueBonus,
            float heartBonus,
            float restRecoveryBonus,
            bool allowAnyBForWonder = false)
        {
            Id = id;
            Code = code;
            Title = title;
            BonusSummary = bonusSummary;
            BuildingIdsA = buildingIdsA ?? Array.Empty<string>();
            BuildingIdsB = buildingIdsB ?? Array.Empty<string>();
            DecorPrefixesB = decorPrefixesB ?? Array.Empty<string>();
            MaxDistanceMeters = maxDistanceMeters;
            ProdSpeedBonus = prodSpeedBonus;
            SaleValueBonus = saleValueBonus;
            HeartBonus = heartBonus;
            RestRecoveryBonus = restRecoveryBonus;
            AllowAnyBForWonder = allowAnyBForWonder;
        }

        public bool MatchesA(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return false;
            for (int i = 0; i < BuildingIdsA.Length; i++)
                if (BuildingIdsA[i] == FestivalCatalog.FamilyOf(buildingId)) return true;
            return false;
        }

        public bool MatchesB(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return false;
            if (AllowAnyBForWonder) return !FestivalCatalog.IsWonder(buildingId);
            for (int i = 0; i < BuildingIdsB.Length; i++)
                if (BuildingIdsB[i] == FestivalCatalog.FamilyOf(buildingId)) return true;
            return false;
        }

        public bool MatchesDecorB(string decorId)
        {
            if (string.IsNullOrEmpty(decorId) || DecorPrefixesB.Length == 0) return false;
            for (int i = 0; i < DecorPrefixesB.Length; i++)
                if (decorId.IndexOf(DecorPrefixesB[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }

    public static class BuildingSynergyCatalog
    {
        public static readonly BuildingSynergyDef[] All =
        {
            new BuildingSynergyDef(
                BuildingSynergyId.AfternoonTeaDistrict, "afternoon_tea", "下午茶黄金商圈", "产出+20% · 售价+25%",
                new[] { "B_CozyBakery", "B_BerryKitchen" },
                new[] { "B_CornerCafe", "B_MilkTeaShop" },
                Array.Empty<string>(), 12f, 0.20f, 0.25f, 0.10f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.HealingLivable, "healing_livable", "治愈宜居", "体力心情恢复+30%",
                new[] { "B_MushroomCottage", "B_CreamApartment", "B_GardenVilla" },
                new[] { "B_OnsenBathhouse", "B_TownPlaza" },
                new[] { "Planter", "Sakura", "Flower", "Fountain", "Bench", "Garden", "E_Lamp_", "D_Flower", "D_Park", "Tree" },
                11f, 0f, 0f, 0f, 0.30f),

            new BuildingSynergyDef(
                BuildingSynergyId.PastoralFreshDelivery, "pastoral_fresh", "田园鲜送", "产出速度+20%",
                new[] { "B_WheatFarm", "B_StrawberryOrchard", "B_DairyRanch" },
                new[] { "B_TuanziWarehouse", "B_ConvenienceStore" },
                Array.Empty<string>(), 13f, 0.20f, 0f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.ArtisanInspiration, "artisan_inspiration", "匠心灵感", "工坊效率+25%",
                new[] { "B_MaterialWorkshop", "B_CraftWorkshop", "B_GlazeKiln", "B_FineCraftFactory" },
                new[] { "B_ResearchInstitute" },
                Array.Empty<string>(), 13f, 0.25f, 0f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.SweetRetailStrip, "sweet_retail", "甜香商业街", "产出+10% · 售价+20%",
                new[] { "B_ConvenienceStore" },
                new[] { "B_CozyBakery", "B_MilkTeaShop", "B_WarmCanteen" },
                Array.Empty<string>(), 11f, 0.10f, 0.20f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.ForestQuarryLink, "forest_quarry", "山林建材链", "采集加工+20%",
                new[] { "B_LumberCamp" },
                new[] { "B_StoneQuarry", "B_MaterialWorkshop" },
                Array.Empty<string>(), 14f, 0.20f, 0f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.BakerySupplyChain, "bakery_supply", "麦香直供烘焙", "产出速度+25%",
                new[] { "B_WheatFarm" },
                new[] { "B_CozyBakery", "B_BerryKitchen" },
                Array.Empty<string>(), 14f, 0.25f, 0f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.BerryCreamPair, "berry_cream", "莓果鲜奶工坊", "产出速度+25%",
                new[] { "B_StrawberryOrchard", "B_DairyRanch" },
                new[] { "B_MilkTeaShop", "B_BerryKitchen" },
                Array.Empty<string>(), 14f, 0.25f, 0f, 0f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.OnsenResortCluster, "onsen_resort", "温泉度假区", "恢复+35% · 爱心+20%",
                new[] { "B_OnsenBathhouse" },
                new[] { "B_GardenVilla", "B_CreamApartment", "B_ClawArcade" },
                Array.Empty<string>(), 13f, 0f, 0f, 0.20f, 0.35f),

            new BuildingSynergyDef(
                BuildingSynergyId.PlazaHeartland, "plaza_heartland", "广场元气商圈", "效率+15% · 爱心+20%",
                new[] { "B_TownPlaza" },
                new[] { "B_CornerCafe", "B_ClawArcade", "B_ConvenienceStore" },
                Array.Empty<string>(), 13f, 0.15f, 0f, 0.20f, 0f),

            new BuildingSynergyDef(
                BuildingSynergyId.CanteenDormLink, "canteen_dorm", "暖心食堂社区", "产出+15% · 恢复+20%",
                new[] { "B_WarmCanteen" },
                new[] { "B_MushroomCottage", "B_CreamApartment", "B_GardenVilla" },
                Array.Empty<string>(), 12f, 0.15f, 0f, 0f, 0.20f),

            new BuildingSynergyDef(
                BuildingSynergyId.WonderLandmarkGlow, "wonder_glow", "奇观星光辐射", "全能效率+30% · 恢复+25%",
                new[] { "B_DreamFerrisWheel" },
                Array.Empty<string>(),
                Array.Empty<string>(), 19f, 0.30f, 0.15f, 0.25f, 0.25f, allowAnyBForWonder: true)
        };

        public static BuildingSynergyDef Find(BuildingSynergyId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }

        public static BuildingSynergyDef FindByCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            for (int i = 0; i < All.Length; i++)
                if (All[i].Code == code) return All[i];
            return null;
        }
    }

    public sealed class BuildingSynergyMatch
    {
        public BuildingSynergyDef Def;
        public string PartnerName;
        public int PartnerInstanceId;
        public Vector3 PartnerWorldPos;
        public bool IsDecorPartner;
        public float Distance;
    }

    public interface IBuildingSynergyService
    {
        int ActiveSynergyPairCount { get; }
        int DistinctActiveSynergyTypeCount { get; }
        float GetProductionSpeedMultiplier(ITownBuilding building);
        float GetSaleValueMultiplier(ITownBuilding building);
        float GetHeartBonusMultiplier(ITownBuilding building);
        float GetRestRecoveryMultiplier(ITownBuilding building);
        void GetSynergiesForBuilding(ITownBuilding building, List<BuildingSynergyMatch> results);
        void PreviewSynergiesAt(string buildingId, Vector3 worldPos, List<BuildingSynergyMatch> results);
    }

    public static class BuildingSynergyRegistry
    {
        public static IBuildingSynergyService Current { get; private set; }

        public static void Register(IBuildingSynergyService service)
        {
            if (IsAlive(service)) Current = service;
        }

        public static void Unregister(IBuildingSynergyService service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(IBuildingSynergyService service)
        {
            if (ReferenceEquals(service, null)) return false;
            return !(service is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }

    public readonly struct BuildingSynergyActivatedEvent
    {
        public readonly string BuildingAId;
        public readonly string BuildingBId;
        public readonly string SynergyCode;
        public readonly string Title;
        public readonly string BonusSummary;
        public readonly Vector3 PosA;
        public readonly Vector3 PosB;

        public BuildingSynergyActivatedEvent(string buildingAId, string buildingBId, string synergyCode,
            string title, string bonusSummary, Vector3 posA, Vector3 posB)
        {
            BuildingAId = buildingAId;
            BuildingBId = buildingBId;
            SynergyCode = synergyCode;
            Title = title;
            BonusSummary = bonusSummary;
            PosA = posA;
            PosB = posB;
        }
    }

    // -------------------------------------------------------------------
    // Pillar 1: Season & Festival System
    // -------------------------------------------------------------------

    public enum TownSeason
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3
    }

    public enum TownFestivalType
    {
        None = 0,
        CherryBlossomPicnic = 1,
        SummerShavedIce = 2,
        AutumnBreadFest = 3,
        WinterWarmOnsen = 4
    }

    public interface ITownSeasonService
    {
        TownSeason CurrentSeason { get; }
        string CurrentSeasonName { get; }
        TownFestivalType ActiveFestival { get; }
        string ActiveFestivalName { get; }
        int DayInSeason { get; }
        float GetFestivalSpeedMultiplier(string buildingId);
        float RestRecoveryMultiplier { get; }
        float MoodDrainMultiplier { get; }
        Color LightingTintOffset { get; }
    }

    public static class TownSeasonServiceRegistry
    {
        public static ITownSeasonService Current { get; private set; }

        public static void Register(ITownSeasonService service)
        {
            if (IsAlive(service)) Current = service;
        }

        public static void Unregister(ITownSeasonService service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(ITownSeasonService service)
        {
            if (ReferenceEquals(service, null)) return false;
            return !(service is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }

    public readonly struct SeasonChangedEvent
    {
        public readonly TownSeason OldSeason;
        public readonly TownSeason NewSeason;
        public readonly string SeasonName;
        public readonly int DayIndex;

        public SeasonChangedEvent(TownSeason oldSeason, TownSeason newSeason, string seasonName, int dayIndex)
        {
            OldSeason = oldSeason;
            NewSeason = newSeason;
            SeasonName = seasonName;
            DayIndex = dayIndex;
        }
    }

    public readonly struct FestivalStartedEvent
    {
        public readonly TownFestivalType FestivalType;
        public readonly string Title;
        public readonly string Description;
        public readonly TownSeason Season;

        public FestivalStartedEvent(TownFestivalType festivalType, string title, string description, TownSeason season)
        {
            FestivalType = festivalType;
            Title = title;
            Description = description;
            Season = season;
        }
    }

    // -------------------------------------------------------------------
    // Pillar 2: Tuanzi Personality Traits (10 traits)
    // -------------------------------------------------------------------

    public enum TuanziTraitId
    {
        None = 0,
        Foodie = 1,
        Workaholic = 2,
        Shy = 3,
        NightOwl = 4,
        Strongman = 5,
        SlackerPro = 6,
        Fashionista = 7,
        Chatterbox = 8,
        DessertLover = 9,
        Cheerful = 10
    }

    public sealed class TuanziTraitDef
    {
        public readonly TuanziTraitId Id;
        public readonly string Name;
        public readonly string ShortTag;
        public readonly string EffectSummary;
        public readonly string BadgeColorHex;
        public readonly float SatietyDrainMul;
        public readonly float StaminaDrainMul;
        public readonly float MoodDrainMul;
        public readonly float WorkEffMul;
        public readonly float NightWorkBonus;
        public readonly float DayWorkPenalty;
        public readonly float SlackChanceMul;
        public readonly float RestRecoveryMul;
        public readonly float VoicePitchOffset;
        public readonly float VoiceTempoMul;
        public readonly float QuipFreqMul;

        public TuanziTraitDef(
            TuanziTraitId id, string name, string shortTag, string effectSummary, string badgeColorHex,
            float satietyDrainMul, float staminaDrainMul, float moodDrainMul, float workEffMul,
            float nightWorkBonus, float dayWorkPenalty, float slackChanceMul, float restRecoveryMul,
            float voicePitchOffset, float voiceTempoMul, float quipFreqMul)
        {
            Id = id;
            Name = name;
            ShortTag = shortTag;
            EffectSummary = effectSummary;
            BadgeColorHex = badgeColorHex;
            SatietyDrainMul = satietyDrainMul;
            StaminaDrainMul = staminaDrainMul;
            MoodDrainMul = moodDrainMul;
            WorkEffMul = workEffMul;
            NightWorkBonus = nightWorkBonus;
            DayWorkPenalty = dayWorkPenalty;
            SlackChanceMul = slackChanceMul;
            RestRecoveryMul = restRecoveryMul;
            VoicePitchOffset = voicePitchOffset;
            VoiceTempoMul = voiceTempoMul;
            QuipFreqMul = quipFreqMul;
        }
    }

    public static class TuanziTraitLibrary
    {
        public static readonly TuanziTraitDef[] All =
        {
            new TuanziTraitDef(TuanziTraitId.Foodie, "吃货", "贪吃", "饱食消耗+20%，干饭心情+35%，烘焙/食堂效率+15%", "#FFAE6D",
                1.20f, 1.00f, 0.90f, 1.05f, 0f, 0f, 1.05f, 1.10f, -0.02f, 0.96f, 1.15f),
            new TuanziTraitDef(TuanziTraitId.Workaholic, "卷王", "拼命", "工作速度+22%，摸鱼概率大幅降低，体力消耗+18%", "#E56B6F",
                1.05f, 1.18f, 1.08f, 1.22f, 0.05f, 0f, 0.35f, 0.92f, 0.04f, 1.14f, 1.00f),
            new TuanziTraitDef(TuanziTraitId.Shy, "社恐", "害羞", "安静干活+12%，被拎起易慌张，贴贴后超开心", "#B8A6E8",
                0.95f, 0.95f, 1.05f, 1.12f, 0f, 0f, 0.85f, 1.08f, 0.07f, 0.92f, 0.72f),
            new TuanziTraitDef(TuanziTraitId.NightOwl, "夜猫子", "夜勤", "夜晚效率+28%不犯困，白天略迷糊(-10%)", "#5E81AC",
                1.00f, 0.90f, 0.95f, 1.00f, 0.28f, 0.10f, 0.80f, 1.05f, -0.05f, 0.94f, 1.00f),
            new TuanziTraitDef(TuanziTraitId.Strongman, "大力士", "搬砖", "伐木/采石/工艺效率+25%，耐力更足抗大风", "#7EB77F",
                1.10f, 0.82f, 0.95f, 1.12f, 0f, 0f, 0.75f, 1.00f, -0.08f, 0.90f, 0.90f),
            new TuanziTraitDef(TuanziTraitId.SlackerPro, "摸鱼高手", "摸鱼", "打盹概率+40%，但泡温泉/喝咖啡恢复+40%", "#F3C969",
                0.95f, 1.05f, 0.85f, 0.94f, 0f, 0f, 1.40f, 1.40f, -0.03f, 0.86f, 1.25f),
            new TuanziTraitDef(TuanziTraitId.Fashionista, "爱美达人", "颜控", "心情更稳，换装超开心，商业店热情度高", "#F49AC2",
                0.95f, 0.98f, 0.82f, 1.06f, 0f, 0f, 0.90f, 1.15f, 0.08f, 1.06f, 1.15f),
            new TuanziTraitDef(TuanziTraitId.Chatterbox, "话痨", "叽叽", "爱冒文字气泡，也爱找伙伴聊天", "#68C3D4",
                1.00f, 1.00f, 0.88f, 1.03f, 0f, 0f, 1.00f, 1.05f, 0.06f, 1.18f, 1.50f),
            new TuanziTraitDef(TuanziTraitId.DessertLover, "甜品控", "爱甜", "奶茶/甜点/烘焙效率+20%，吃甜点超治愈", "#F6A6B2",
                1.08f, 0.95f, 0.84f, 1.06f, 0f, 0f, 0.95f, 1.12f, 0.05f, 1.04f, 1.10f),
            new TuanziTraitDef(TuanziTraitId.Cheerful, "开心果", "元气", "心情衰减-30%，欢呼带动身边同伴好心情", "#8FD694",
                1.00f, 0.95f, 0.70f, 1.08f, 0f, 0f, 0.70f, 1.20f, 0.05f, 1.08f, 1.25f)
        };

        public static TuanziTraitDef Find(TuanziTraitId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }

        public static void DeterministicPickTraits(string seedKey, out TuanziTraitId primary, out TuanziTraitId secondary)
        {
            unchecked
            {
                uint hash = 2166136261u;
                string key = string.IsNullOrEmpty(seedKey) ? "tuanzi" : seedKey;
                for (int i = 0; i < key.Length; i++)
                {
                    hash ^= key[i];
                    hash *= 16777619u;
                }
                int idx1 = (int)(hash % (uint)All.Length);
                primary = All[idx1].Id;
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                if ((hash % 10u) < 3u)
                {
                    secondary = TuanziTraitId.None;
                }
                else
                {
                    int idx2 = (idx1 + 1 + (int)((hash >> 4) % (uint)(All.Length - 1))) % All.Length;
                    secondary = All[idx2].Id;
                }
            }
        }

        public static string FormatTraits(TuanziTraitId primary, TuanziTraitId secondary)
        {
            var p = Find(primary);
            var s = Find(secondary);
            if (p != null && s != null && s.Id != p.Id) return $"{p.Name} · {s.Name}";
            if (p != null) return p.Name;
            if (s != null) return s.Name;
            return "软萌本萌";
        }
    }

    public interface ITuanziTraitProvider
    {
        TuanziTraitId PrimaryTrait { get; }
        TuanziTraitId SecondaryTrait { get; }
        string TraitsDisplayText { get; }
    }

    // -------------------------------------------------------------------
    // Pillars 2, 3, 4: Cross-Module Events & Interaction Services
    // -------------------------------------------------------------------

    public readonly struct TuanziSocialInteractionEvent
    {
        public readonly string InteractionId;
        public readonly string ActorAName;
        public readonly string ActorBName;
        public readonly string Summary;
        public readonly Vector3 WorldPos;

        public TuanziSocialInteractionEvent(string interactionId, string actorAName, string actorBName, string summary, Vector3 worldPos)
        {
            InteractionId = interactionId;
            ActorAName = actorAName;
            ActorBName = actorBName;
            Summary = summary;
            WorldPos = worldPos;
        }
    }

    public readonly struct TuanziSpecialDropEvent
    {
        public readonly GameObject TuanziObject;
        public readonly string TuanziName;
        public readonly string TargetBuildingId;
        public readonly string TargetDisplayName;
        public readonly string DropKind; // "Cafe" or "Onsen"
        public readonly Vector3 WorldPos;

        public TuanziSpecialDropEvent(GameObject tuanziObject, string tuanziName, string targetBuildingId,
            string targetDisplayName, string dropKind, Vector3 worldPos)
        {
            TuanziObject = tuanziObject;
            TuanziName = tuanziName;
            TargetBuildingId = targetBuildingId;
            TargetDisplayName = targetDisplayName;
            DropKind = dropKind;
            WorldPos = worldPos;
        }
    }

    public readonly struct WindMidAirRescueEvent
    {
        public readonly GameObject TuanziObject;
        public readonly string TuanziName;
        public readonly int RescueCombo;
        public readonly Vector3 WorldPos;

        public WindMidAirRescueEvent(GameObject tuanziObject, string tuanziName, int rescueCombo, Vector3 worldPos)
        {
            TuanziObject = tuanziObject;
            TuanziName = tuanziName;
            RescueCombo = rescueCombo;
            WorldPos = worldPos;
        }
    }

    public readonly struct MochiStackUpdatedEvent
    {
        public readonly int CurrentStackHeight;
        public readonly int BestStackHeight;
        public readonly string TopTuanziName;
        public readonly Vector3 BaseWorldPos;

        public MochiStackUpdatedEvent(int currentStackHeight, int bestStackHeight, string topTuanziName, Vector3 baseWorldPos)
        {
            CurrentStackHeight = currentStackHeight;
            BestStackHeight = bestStackHeight;
            TopTuanziName = topTuanziName;
            BaseWorldPos = baseWorldPos;
        }
    }

    public readonly struct VolleyComboEvent
    {
        public readonly int CurrentCombo;
        public readonly int BestCombo;
        public readonly Vector3 BallPos;

        public VolleyComboEvent(int currentCombo, int bestCombo, Vector3 ballPos)
        {
            CurrentCombo = currentCombo;
            BestCombo = bestCombo;
            BallPos = ballPos;
        }
    }

    public readonly struct FirstPersonWaveEvent
    {
        public readonly GameObject ActorObject;
        public readonly string ActorName;
        public readonly int GreetedCount;
        public readonly Vector3 WorldPos;

        public FirstPersonWaveEvent(GameObject actorObject, string actorName, int greetedCount, Vector3 worldPos)
        {
            ActorObject = actorObject;
            ActorName = actorName;
            GreetedCount = greetedCount;
            WorldPos = worldPos;
        }
    }

    public readonly struct FirstPersonCheerEvent
    {
        public readonly GameObject ActorObject;
        public readonly string ActorName;
        public readonly string BuildingId;
        public readonly string BuildingName;
        public readonly float ProgressAdded;
        public readonly Vector3 WorldPos;

        public FirstPersonCheerEvent(GameObject actorObject, string actorName, string buildingId,
            string buildingName, float progressAdded, Vector3 worldPos)
        {
            ActorObject = actorObject;
            ActorName = actorName;
            BuildingId = buildingId;
            BuildingName = buildingName;
            ProgressAdded = progressAdded;
            WorldPos = worldPos;
        }
    }

    public readonly struct FirstPersonPostcardEvent
    {
        public readonly string FilePath;
        public readonly string TuanziName;
        public readonly string LocationName;
        public readonly int DayIndex;
        public readonly string SeasonName;

        public FirstPersonPostcardEvent(string filePath, string tuanziName, string locationName, int dayIndex, string seasonName)
        {
            FilePath = filePath;
            TuanziName = tuanziName;
            LocationName = locationName;
            DayIndex = dayIndex;
            SeasonName = seasonName;
        }
    }

    public readonly struct TownQuestCompletedEvent
    {
        public readonly string QuestId;
        public readonly string Title;
        public readonly int GoldReward;
        public readonly int HeartReward;

        public TownQuestCompletedEvent(string questId, string title, int goldReward, int heartReward)
        {
            QuestId = questId;
            Title = title;
            GoldReward = goldReward;
            HeartReward = heartReward;
        }
    }

    public readonly struct TownDiaryRecordRequestEvent
    {
        public readonly string Category;
        public readonly string Title;
        public readonly string Content;
        public readonly int DayIndex;
        public readonly string SeasonName;

        public TownDiaryRecordRequestEvent(string category, string title, string content, int dayIndex, string seasonName)
        {
            Category = category;
            Title = title;
            Content = content;
            DayIndex = dayIndex;
            SeasonName = seasonName;
        }
    }

    public readonly struct TownSpecialPlayVfxEvent
    {
        public readonly string VfxKind; // Heart, Note, CoffeeZap, SteamBubble, Confetti, CheerRing
        public readonly Vector3 WorldPos;
        public readonly int Count;

        public TownSpecialPlayVfxEvent(string vfxKind, Vector3 worldPos, int count = 8)
        {
            VfxKind = vfxKind;
            WorldPos = worldPos;
            Count = count;
        }
    }

    public readonly struct TownAlbumOpenRequestEvent
    {
        public readonly bool Open;
        public TownAlbumOpenRequestEvent(bool open) => Open = open;
    }

    public readonly struct TownDiaryOpenRequestEvent
    {
        public readonly bool Open;
        public TownDiaryOpenRequestEvent(bool open) => Open = open;
    }

    public readonly struct TownQuestOpenRequestEvent
    {
        public readonly bool Open;
        public TownQuestOpenRequestEvent(bool open) => Open = open;
    }

    public interface ITownProductionBoostService
    {
        bool TryBoostBuildingProgress(ITownBuilding building, float amount01, out float added);
        void GrantRewardResources(int gold, int hearts, string reason);
    }

    public static class TownProductionBoostRegistry
    {
        public static ITownProductionBoostService Current { get; private set; }
        public static void Register(ITownProductionBoostService service) { if (IsAlive(service)) Current = service; }
        public static void Unregister(ITownProductionBoostService service) { if (ReferenceEquals(Current, service)) Current = null; }
        public static bool IsAlive(ITownProductionBoostService service) => !ReferenceEquals(service, null) && (!(service is UnityEngine.Object uo) || uo != null);
        public static void Clear() => Current = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }

    public interface ITownFirstPersonInteractService
    {
        bool TriggerWaveAndHeart(out int greetedCount, out string message);
        bool TriggerStationCheer(out string buildingName, out string message);
    }

    public static class TownFirstPersonInteractRegistry
    {
        public static ITownFirstPersonInteractService Current { get; private set; }
        public static void Register(ITownFirstPersonInteractService service) { if (IsAlive(service)) Current = service; }
        public static void Unregister(ITownFirstPersonInteractService service) { if (ReferenceEquals(Current, service)) Current = null; }
        public static bool IsAlive(ITownFirstPersonInteractService service) => !ReferenceEquals(service, null) && (!(service is UnityEngine.Object uo) || uo != null);
        public static void Clear() => Current = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Current = null;
    }
}

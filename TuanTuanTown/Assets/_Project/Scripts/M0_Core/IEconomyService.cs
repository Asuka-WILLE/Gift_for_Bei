using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled economy contract implemented by M6_EconomyProd.TownEconomyManager.
    /// M4_GridBuilding (build/upgrade/demolish costs) and M5_TuanziAI (food consumption) talk to the
    /// economy exclusively through this interface and TownEconomyServiceRegistry.
    /// </summary>
    public interface IEconomyService
    {
        bool FreeBuildMode { get; set; }
        int GetAmount(TownResourceType resource);
        int GetCapacity(TownResourceType resource);
        int CurrentPopulation { get; }
        int PopulationCapacity { get; }

        bool IsBuildingUnlocked(string buildingId, out string reason);
        ResourceAmount[] GetBuildCost(string buildingId, int level);
        bool CanAffordBuild(string buildingId, int level, out string reason);
        bool TrySpendForBuild(string buildingId, int level, out string reason);
        bool CanAffordUpgrade(string buildingId, int fromLevel, int toLevel, out string reason);
        bool TrySpendForUpgrade(string buildingId, int fromLevel, int toLevel, out string reason);
        void GrantDemolishRefund(string buildingId, int level);
        /// <summary>Refunds 100% of the exact build cost of (buildingId, level) so Place -> Undo -> Redo stays lossless.</summary>
        void RefundFullBuildCost(string buildingId, int level);

        bool CanAffordZoneUnlock(int targetTier, out int requiredStar, out ResourceAmount[] cost, out string reason);
        bool TrySpendForZoneUnlock(int targetTier, out string reason);

        bool TryConsumeFoodForTuanzi(
            GameObject tuanziObject,
            ITownBuilding foodBuilding,
            out float satietyRestoreBonus,
            out float moodRestoreBonus,
            out string feedbackMessage);

        bool MultiStarProgressionEnabled { get; }
        int MaxStarLevel { get; }
        bool CanConsumeCareAtBuilding(ITownBuilding careBuilding);
        bool TryConsumeCareAtBuilding(
            GameObject tuanziObject,
            ITownBuilding careBuilding,
            out float satietyGain,
            out float staminaGain,
            out float moodGain,
            out TownResourceType consumedResource,
            out int consumedAmount,
            out string feedbackMessage);
        float GetResidenceStaminaBonusMultiplier(ITownBuilding residenceBuilding);
        float GetResidenceMoodBonus(ITownBuilding residenceBuilding);

        bool CanRecruitTuanzi(out string reason);
        bool TrySpendForRecruit(out string reason);
    }

    /// <summary>Static locator so other modules can find the active IEconomyService without assembly references.</summary>
    public static class TownEconomyServiceRegistry
    {
        public static IEconomyService Current { get; private set; }

        public static void Register(IEconomyService service)
        {
            if (!IsAlive(service)) return;
            Current = service;
        }

        public static void Unregister(IEconomyService service)
        {
            if (ReferenceEquals(Current, service)) Current = null;
        }

        public static bool IsAlive(IEconomyService s)
        {
            if (ReferenceEquals(s, null)) return false;
            return !(s is UnityEngine.Object uo) || uo != null;
        }

        public static void Clear()
        {
            Current = null;
        }
    }
}

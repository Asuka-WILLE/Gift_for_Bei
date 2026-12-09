using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// High-level functional category of a placed building, decoupled from M4_GridBuilding.
    /// Aligns 1:1 with M4_GridBuilding.BuildingCategory.
    /// </summary>
    public enum TownBuildingRole
    {
        CoreManagement = 0,
        Residence = 1,
        Gathering = 2,
        Workshop = 3,
        Commerce = 4,
        Entertainment = 5
    }

    /// <summary>
    /// Decoupled building-site contract implemented by M4_GridBuilding.PlacedBuildingInstance
    /// (and standalone test sites). M5_TuanziAI and M6_EconomyProd read buildings strictly
    /// through this interface and TownBuildingRegistry.
    /// </summary>
    public interface ITownBuilding
    {
        int InstanceId { get; }
        string BuildingId { get; }
        string DisplayName { get; }
        TownBuildingRole BuildingRole { get; }
        int Level { get; }
        bool IsConstructed { get; }
        bool IsHiddenForRelocation { get; }
        Vector2Int PrimaryCell { get; }
        Vector3 WorldCenter { get; }
        Vector3 EntranceWorldPosition { get; }
        float DropZoneRadius { get; }
        Vector3 FootprintWorldSize { get; }
        GameObject GameObject { get; }
    }

    /// <summary>Optional visual diameter limit for an entrance ring, independent of its capture radius.</summary>
    public interface ITownBuildingDropZoneVisual
    {
        float DropZoneRingMaxDiameter { get; }
    }
}

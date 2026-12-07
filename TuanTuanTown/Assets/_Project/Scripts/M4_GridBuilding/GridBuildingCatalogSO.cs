using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    [Serializable]
    public class AccessoryEntry
    {
        public string accessoryId;
        public string displayName;
        public string roleName;
        public string socketType; // Head, Hand_R, Back, Sprout
        public GameObject prefab;
    }

    /// <summary>Master Pack1 catalog connecting all 204 imported assets cleanly for M4, M5, and M6.</summary>
    [CreateAssetMenu(fileName = "GridBuildingCatalog_Pack1", menuName = "TuanTuanTown/GridBuilding/Pack1 Master Catalog")]
    public class GridBuildingCatalogSO : ScriptableObject
    {
        public GridBuildingConfigSO config;
        public GameObject grassTile2mPrefab;
        public List<BuildingDefinitionSO> buildings = new List<BuildingDefinitionSO>();
        public List<RoadStyleDefinitionSO> roadStyles = new List<RoadStyleDefinitionSO>();
        public List<DecorDefinitionSO> decorations = new List<DecorDefinitionSO>();
        public List<AccessoryEntry> accessories = new List<AccessoryEntry>();

        public BuildingDefinitionSO FindBuilding(string buildingId)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i] != null && buildings[i].buildingId == buildingId) return buildings[i];
            }
            return null;
        }

        public RoadStyleDefinitionSO FindRoadStyle(string styleId)
        {
            for (int i = 0; i < roadStyles.Count; i++)
            {
                if (roadStyles[i] != null && roadStyles[i].styleId == styleId) return roadStyles[i];
            }
            return null;
        }

        public DecorDefinitionSO FindDecoration(string decorId)
        {
            for (int i = 0; i < decorations.Count; i++)
            {
                if (decorations[i] != null && decorations[i].decorId == decorId) return decorations[i];
            }
            return null;
        }
    }
}

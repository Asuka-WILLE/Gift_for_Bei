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

    [Serializable]
    public class GroundMaterialEntry
    {
        public int shaderIndex;
        public string groundId;
        public string displayName;
        public Color swatchColor = new Color(0.64f, 0.86f, 0.56f, 1f);
    }

    /// <summary>Master Pack1 catalog connecting all 204 imported assets & 12 ground materials cleanly for M4, M5, and M6.</summary>
    [CreateAssetMenu(fileName = "GridBuildingCatalog_Pack1", menuName = "TuanTuanTown/GridBuilding/Pack1 Master Catalog")]
    public class GridBuildingCatalogSO : ScriptableObject
    {
        public GridBuildingConfigSO config;
        public GameObject grassTile2mPrefab;
        public List<BuildingDefinitionSO> buildings = new List<BuildingDefinitionSO>();
        public List<RoadStyleDefinitionSO> roadStyles = new List<RoadStyleDefinitionSO>();
        public List<DecorDefinitionSO> decorations = new List<DecorDefinitionSO>();
        public List<AccessoryEntry> accessories = new List<AccessoryEntry>();
        public List<GroundMaterialEntry> groundMaterials = new List<GroundMaterialEntry>();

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

        public GroundMaterialEntry FindGroundMaterial(string groundId)
        {
            EnsureDefaultGroundMaterials();
            for (int i = 0; i < groundMaterials.Count; i++)
            {
                if (groundMaterials[i] != null && groundMaterials[i].groundId == groundId) return groundMaterials[i];
            }
            return null;
        }

        public void EnsureDefaultGroundMaterials()
        {
            if (groundMaterials != null && groundMaterials.Count >= 12) return;
            if (groundMaterials == null) groundMaterials = new List<GroundMaterialEntry>();
            groundMaterials.Clear();

            void Add(int idx, string id, string cn, float r, float g, float b)
            {
                groundMaterials.Add(new GroundMaterialEntry
                {
                    shaderIndex = idx,
                    groundId = id,
                    displayName = cn,
                    swatchColor = new Color(r, g, b, 1f)
                });
            }

            Add( 0, "PastelMeadow",     "清新嫩草地", 0.66f, 0.87f, 0.58f);
            Add( 1, "CloverWildflower", "三叶草花甸", 0.46f, 0.78f, 0.45f);
            Add( 2, "SakuraGrass",      "樱花飘落草", 0.95f, 0.82f, 0.88f);
            Add( 3, "AutumnGolden",     "金秋暖麦草", 0.91f, 0.78f, 0.46f);
            Add( 4, "MossyForest",      "森林青苔地", 0.38f, 0.62f, 0.40f);
            Add( 5, "WarmBeachSand",    "奶油细沙滩", 0.96f, 0.89f, 0.72f);
            Add( 6, "RichFarmSoil",     "松软耕作土", 0.66f, 0.49f, 0.34f);
            Add( 7, "SoftDirtPath",     "乡间暖土坡", 0.81f, 0.67f, 0.51f);
            Add( 8, "CreamCourtyard",   "奶油庭院石", 0.95f, 0.92f, 0.84f);
            Add( 9, "MintCeramicTile",  "薄荷糖瓷砖", 0.71f, 0.92f, 0.87f);
            Add(10, "SnowFluffy",       "绵绵初雪地", 0.92f, 0.96f, 1.00f);
            Add(11, "ShallowLagoon",    "浅蓝波光水", 0.48f, 0.85f, 0.94f);
        }
    }
}

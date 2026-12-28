using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    [Serializable]
    public class BuildingVariantEntry
    {
        public BuildingVariant variant = BuildingVariant.A;
        public string variantDisplayName = "A";
        public GameObject prefab;
    }

    [Serializable]
    public class BuildingLevelEntry
    {
        [Range(1, 4)] public int level = 1;
        public float buildDurationSeconds = 1.4f;
        public int woodCost = 10;
        public int stoneCost = 5;
        public BuildingVariantEntry[] variants = new BuildingVariantEntry[4];

        public BuildingVariantEntry GetVariant(int variantIndex)
        {
            if (variants == null || variants.Length == 0) return null;
            int idx = Mathf.Clamp(variantIndex, 0, variants.Length - 1);
            return variants[idx];
        }
    }

    /// <summary>Data-driven definition for a 4-level x 4-variant Pack1 building.</summary>
    [CreateAssetMenu(fileName = "BuildingDef_", menuName = "TuanTuanTown/GridBuilding/Building Definition")]
    public class BuildingDefinitionSO : ScriptableObject
    {
        public string buildingId;
        public string displayName;
        public BuildingCategory category = BuildingCategory.Residence;
        public int unlockStar = 1;

        [Header("Primary Grid Footprint (2.0m cells, e.g. 3x3 = 6x6m, 4x4 = 8x8m)")]
        public Vector2Int primaryFootprint = new Vector2Int(3, 3);
        public float visualHeightEstimate = 4.5f;
        public float navObstacleMargin = 0.30f;

        [Header("S5 Ready Drop Zone Metadata")]
        public Vector3 dropZoneLocalOffset = new Vector3(0f, 0f, -2.5f);
        public float dropZoneRadius = 1.15f;
        [Min(0f)] public float dropZoneRingMaxDiameter;

        [Header("FBX Default Facing Offset (degrees around Y)")]
        public float meshYawOffset = 0f;

        [Header("Lv1 -> Lv4 Progression (Each with A/B/C/D Variants)")]
        public BuildingLevelEntry[] levels = new BuildingLevelEntry[4];

        [Header("UI")]
        public Sprite thumbnail;
        [NonSerialized] internal FestivalModels models;

        public BuildingLevelEntry GetLevelEntry(int level)
        {
            if (levels == null || levels.Length == 0) return null;
            int idx = Mathf.Clamp(level - 1, 0, levels.Length - 1);
            return levels[idx];
        }

        public GameObject GetPrefab(int level, int variantIndex)
        {
            if (models != null) return models.Template(this, level, variantIndex);
            var lv = GetLevelEntry(level);
            var vr = lv?.GetVariant(variantIndex);
            return vr != null ? vr.prefab : null;
        }
    }
}

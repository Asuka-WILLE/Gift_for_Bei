using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    [Serializable]
    public struct ZoneTierSpec
    {
        public string displayName;
        public Vector2Int origin;
        public Vector2Int size;

        public ZoneTierSpec(string displayName, int x, int z, int width, int height)
        {
            this.displayName = displayName;
            origin = new Vector2Int(x, z);
            size = new Vector2Int(width, height);
        }

        public RectInt PrimaryRect => new RectInt(origin, size);
    }

    /// <summary>Global grid sizing, preview materials, construction & NavMesh tuning.</summary>
    [CreateAssetMenu(fileName = "GridBuildingConfig", menuName = "TuanTuanTown/GridBuilding/Grid Building Config")]
    public class GridBuildingConfigSO : ScriptableObject
    {
        [Header("1-Star Core Area: 28x28 Primary Cells (2.0m) = 56x56m")]
        public int primaryGridWidth = GridConstants.DefaultPrimaryWidth;
        public int primaryGridHeight = GridConstants.DefaultPrimaryHeight;
        public Vector3 gridOrigin = new Vector3(-28f, 0f, -28f);

        [Header("Zone Unlocks (in tier order)")]
        public bool enableMultiZoneUnlocks = false;
        public ZoneTierSpec[] zoneTiers =
        {
            new ZoneTierSpec("1★ 中央草地核心区", 14, 8, 28, 28),
            new ZoneTierSpec("2★ 河畔肥沃农区", 6, 4, 44, 36),
            new ZoneTierSpec("3★ 林间矿山工坊区", 0, 0, 56, 44)
        };

        public bool HasZoneTiers => enableMultiZoneUnlocks && zoneTiers != null && zoneTiers.Length > 0;

        [Header("Preview & Overlay Materials")]
        public Material previewGhostMaterial;
        public Material footprintQuadMaterial;
        public Material sharedPaletteMaterial;
        public Material constructionFenceMaterial;

        [Header("Construction & Juice Animation")]
        public float constructionDurationScale = 1.0f;
        public float buildBounceDuration = 0.44f;
        public float buildBounceOvershoot = 1.15f;

        [Header("Road Auto-Tiling Orientation Calibration (Set from Imported FBX Inspection)")]
        [Tooltip("Bitmask of open arms on Straight at 0 deg Unity yaw")]
        public int straightBaseMask = (int)(RoadNeighborMask.North | RoadNeighborMask.South);
        [Tooltip("Bitmask of open arms on Corner at 0 deg Unity yaw")]
        public int cornerBaseMask = (int)(RoadNeighborMask.North | RoadNeighborMask.West);
        [Tooltip("Bitmask of open arms on T-junction at 0 deg Unity yaw")]
        public int tBaseMask = (int)(RoadNeighborMask.North | RoadNeighborMask.East | RoadNeighborMask.West);
        [Tooltip("Bitmask of open arms on End cap at 0 deg Unity yaw")]
        public int endBaseMask = (int)RoadNeighborMask.North;

        [Header("NavMesh Settings (All costs >= 1.0 so A* heuristic stays admissible)")]
        public Vector3 navBoundsSize = new Vector3(64f, 8f, 64f);
        public float walkableAreaCost = 2.8f;
        public float roadAreaCost = 1.0f;
        public float navVoxelSize = 0.14f;
        public int navTileSize = 48;
    }
}

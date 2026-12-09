using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>Data-driven definition for Pack1 environment decorations & cute town animals (1.0m sub-grid capable).</summary>
    [CreateAssetMenu(fileName = "DecorDef_", menuName = "TuanTuanTown/GridBuilding/Decor Definition")]
    public class DecorDefinitionSO : ScriptableObject
    {
        public string decorId;
        public string displayName;
        public DecorCategory category = DecorCategory.Lamps;

        [Header("1.0m Sub-Grid Placement")]
        public Vector2Int subFootprint = new Vector2Int(1, 1);
        public bool snapToPrimaryGrid = false;
        public bool allowOverRoad = false;
        public bool blocksNavigation = true;
        public Vector3 navBlockSize = new Vector3(0.85f, 2.5f, 0.85f);
        public float meshYawOffset = 0f;
        public CritterMotionStyle critterMotion = CritterMotionStyle.None;
        public GameObject prefab;

        [Header("UI")]
        public Sprite thumbnail;
    }
}

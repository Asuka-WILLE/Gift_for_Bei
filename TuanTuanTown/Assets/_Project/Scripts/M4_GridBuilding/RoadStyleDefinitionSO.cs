using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>Data-driven definition for 1 of the 10 auto-tiling 2.0m road styles.</summary>
    [CreateAssetMenu(fileName = "RoadStyle_", menuName = "TuanTuanTown/GridBuilding/Road Style Definition")]
    public class RoadStyleDefinitionSO : ScriptableObject
    {
        public string styleId;
        public string displayName;
        public float speedBonusRatio = 0.25f;
        public GameObject straightPrefab;
        public GameObject cornerPrefab;
        public GameObject tPrefab;
        public GameObject crossPrefab;
        public GameObject endPrefab;

        [Header("UI")]
        public Sprite thumbnail;

        public GameObject GetPrefab(RoadShape shape)
        {
            switch (shape)
            {
                case RoadShape.Straight: return straightPrefab;
                case RoadShape.Corner: return cornerPrefab;
                case RoadShape.T: return tPrefab;
                case RoadShape.Cross: return crossPrefab;
                case RoadShape.End:
                default: return endPrefab;
            }
        }
    }
}

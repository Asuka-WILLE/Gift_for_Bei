using Unity.AI.Navigation;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime instance of a 2.0m x 2.0m auto-tiling road tile.
    /// Applies a Road NavMeshModifierVolume so 1.0m Tuanzis naturally prefer paved roads.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlacedRoadInstance : MonoBehaviour
    {
        [SerializeField, HideInInspector] private int instanceId;
        [SerializeField, HideInInspector] private Vector2Int primaryCell;
        [SerializeField, HideInInspector] private RoadStyleDefinitionSO style;
        [SerializeField, HideInInspector] private RoadShape currentShape;
        [SerializeField, HideInInspector] private float currentYawDegrees;
        [SerializeField, HideInInspector] private GameObject _visualGo;
        [SerializeField, HideInInspector] private NavMeshModifierVolume _roadVolume;

        public int InstanceId { get => instanceId; private set => instanceId = value; }
        public Vector2Int PrimaryCell { get => primaryCell; private set => primaryCell = value; }
        public RoadStyleDefinitionSO Style { get => style; private set => style = value; }
        public RoadShape CurrentShape { get => currentShape; private set => currentShape = value; }
        public float CurrentYawDegrees { get => currentYawDegrees; private set => currentYawDegrees = value; }

        public void RehydrateRuntime(int assignedId)
        {
            InstanceId = assignedId;
            if (_roadVolume == null) _roadVolume = GetComponent<NavMeshModifierVolume>();
        }

        public void Initialize(int instanceId, Vector2Int primaryCell, Vector3 worldCenter, RoadStyleDefinitionSO style)
        {
            InstanceId = instanceId;
            PrimaryCell = primaryCell;
            Style = style;
            transform.position = worldCenter;
            transform.rotation = Quaternion.identity;

            var mod = gameObject.GetComponent<NavMeshModifier>();
            if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            mod.applyToChildren = true;

            _roadVolume = gameObject.GetComponent<NavMeshModifierVolume>();
            if (_roadVolume == null) _roadVolume = gameObject.AddComponent<NavMeshModifierVolume>();
            _roadVolume.area = GridConstants.RoadAreaIndex;
            _roadVolume.center = new Vector3(0f, 0.25f, 0f);
            _roadVolume.size = new Vector3(1.96f, 1.4f, 1.96f);
        }

        public void ApplyTile(RoadStyleDefinitionSO style, RoadShape shape, float yawDegrees)
        {
            bool changed = Style != style || CurrentShape != shape || Mathf.Abs(Mathf.DeltaAngle(CurrentYawDegrees, yawDegrees)) > 1f || _visualGo == null;
            Style = style;
            CurrentShape = shape;
            CurrentYawDegrees = yawDegrees;

            if (!changed) return;

            if (_visualGo != null)
            {
                if (Application.isPlaying) Destroy(_visualGo);
                else DestroyImmediate(_visualGo);
                _visualGo = null;
            }

            GameObject prefab = Style != null ? Style.GetPrefab(shape) : null;
            if (prefab == null) return;

            _visualGo = Instantiate(prefab, transform, false);
            _visualGo.name = $"{Style.styleId}_{shape}";
            _visualGo.transform.localPosition = Vector3.zero;
            _visualGo.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _visualGo.transform.localScale = Vector3.one;
        }
    }
}

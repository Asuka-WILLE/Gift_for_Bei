using Unity.AI.Navigation;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime instance of a Pack1 environment decoration (1.0m sub-grid or 2m+ prop).
    /// Supports Q-bounce placement pop, 90 deg rotation, and optional NavMesh blocking.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlacedDecorInstance : MonoBehaviour
    {
        [SerializeField, HideInInspector] private int instanceId;
        [SerializeField, HideInInspector] private DecorDefinitionSO definition;
        [SerializeField, HideInInspector] private Vector2Int subOrigin;
        [SerializeField, HideInInspector] private int rotationSteps;
        [SerializeField, HideInInspector] private GameObject _visualGo;
        [SerializeField, HideInInspector] private BoxCollider _pickCollider;
        [SerializeField, HideInInspector] private NavMeshModifierVolume _navObstacle;

        public int InstanceId { get => instanceId; private set => instanceId = value; }
        public DecorDefinitionSO Definition { get => definition; private set => definition = value; }
        public Vector2Int SubOrigin { get => subOrigin; private set => subOrigin = value; }
        public int RotationSteps { get => rotationSteps; private set => rotationSteps = value; }

        private float _bounceElapsed = 99f;
        private const float BounceDuration = 0.35f;

        public void RehydrateRuntime(int assignedId)
        {
            InstanceId = assignedId;
            if (_pickCollider == null) _pickCollider = GetComponent<BoxCollider>();
            if (_navObstacle == null) _navObstacle = GetComponent<NavMeshModifierVolume>();
            if (_visualGo != null) _visualGo.transform.localScale = Vector3.one;
        }

        public Vector2Int RotatedSubSize =>
            Definition != null
                ? GridMath.GetRotatedSize(Definition.subFootprint, RotationSteps)
                : Vector2Int.one;

        public void Initialize(int instanceId, DecorDefinitionSO definition, Vector2Int subOrigin, int rotationSteps, Vector3 worldCenter)
        {
            InstanceId = instanceId;
            Definition = definition;
            SubOrigin = subOrigin;
            RotationSteps = GridMath.NormalizeRotationSteps(rotationSteps);

            transform.position = worldCenter;
            transform.rotation = Quaternion.Euler(0f, GridMath.StepsToYawDegrees(RotationSteps), 0f);

            var mod = gameObject.GetComponent<NavMeshModifier>();
            if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            mod.applyToChildren = true;

            _pickCollider = gameObject.GetComponent<BoxCollider>();
            if (_pickCollider == null) _pickCollider = gameObject.AddComponent<BoxCollider>();
            float sx = Mathf.Max(0.85f, definition.subFootprint.x * GridConstants.SubCellSize - 0.1f);
            float sz = Mathf.Max(0.85f, definition.subFootprint.y * GridConstants.SubCellSize - 0.1f);
            _pickCollider.center = new Vector3(0f, 0.9f, 0f);
            _pickCollider.size = new Vector3(sx, 1.8f, sz);

            if (definition.blocksNavigation)
            {
                _navObstacle = gameObject.GetComponent<NavMeshModifierVolume>();
                if (_navObstacle == null) _navObstacle = gameObject.AddComponent<NavMeshModifierVolume>();
                _navObstacle.area = GridConstants.NotWalkableAreaIndex;
                _navObstacle.center = new Vector3(0f, definition.navBlockSize.y * 0.5f, 0f);
                _navObstacle.size = definition.navBlockSize;
            }

            if (definition.prefab != null)
            {
                _visualGo = Instantiate(definition.prefab, transform, false);
                _visualGo.name = definition.decorId;
                _visualGo.transform.localPosition = Vector3.zero;
                _visualGo.transform.localRotation = Quaternion.Euler(0f, definition.meshYawOffset, 0f);
                _visualGo.transform.localScale = Vector3.one;

                var childCols = _visualGo.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < childCols.Length; i++) childCols[i].enabled = false;
            }

            _bounceElapsed = 0f;
        }

        private void Update()
        {
            if (_visualGo == null) return;

            if (_bounceElapsed < BounceDuration)
            {
                _bounceElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_bounceElapsed / BounceDuration);
                _visualGo.transform.localScale = PlacedBuildingInstance.EvaluateQBounceScale(t, 1.12f);
                if (t >= 1f) _visualGo.transform.localScale = Vector3.one;
                return;
            }

            if (!Application.isPlaying || definition == null || definition.critterMotion == CritterMotionStyle.None)
            {
                return;
            }

            float phase = (instanceId * 1.73f) + Time.time;
            float baseYaw = definition.meshYawOffset;

            switch (definition.critterMotion)
            {
                case CritterMotionStyle.BirdHop:
                {
                    float cycle = Mathf.Repeat(phase * 0.42f, 1f);
                    float hop = cycle < 0.22f ? Mathf.Sin((cycle / 0.22f) * Mathf.PI) : 0f;
                    float y = hop * 0.14f;
                    float stretch = 1f + hop * 0.08f;
                    float squash = 1f / Mathf.Sqrt(stretch);
                    float peck = Mathf.Sin(phase * 3.1f) * 4.5f;
                    _visualGo.transform.localPosition = new Vector3(0f, y, 0f);
                    _visualGo.transform.localRotation = Quaternion.Euler(peck, baseYaw + Mathf.Sin(phase * 0.9f) * 7f, 0f);
                    _visualGo.transform.localScale = new Vector3(squash, stretch, squash);
                    break;
                }
                case CritterMotionStyle.PetBreatheAndWiggle:
                {
                    float breathe = Mathf.Sin(phase * 2.4f) * 0.032f;
                    float cycle = Mathf.Repeat(phase * 0.28f, 1f);
                    float hop = cycle < 0.16f ? Mathf.Sin((cycle / 0.16f) * Mathf.PI) : 0f;
                    float wag = Mathf.Sin(phase * 5.2f) * (hop > 0.01f ? 6.5f : 2.2f);
                    _visualGo.transform.localPosition = new Vector3(0f, hop * 0.09f, 0f);
                    _visualGo.transform.localRotation = Quaternion.Euler(0f, baseYaw + wag, Mathf.Sin(phase * 2.4f) * 1.8f);
                    _visualGo.transform.localScale = new Vector3(1f - breathe * 0.5f, 1f + breathe + hop * 0.06f, 1f - breathe * 0.5f);
                    break;
                }
                case CritterMotionStyle.FarmGentleGraze:
                {
                    float breathe = Mathf.Sin(phase * 1.7f) * 0.024f;
                    float graze = Mathf.Max(0f, Mathf.Sin(phase * 0.65f)) * 7.5f;
                    _visualGo.transform.localPosition = Vector3.zero;
                    _visualGo.transform.localRotation = Quaternion.Euler(graze, baseYaw + Mathf.Sin(phase * 0.45f) * 3.5f, 0f);
                    _visualGo.transform.localScale = new Vector3(1f - breathe * 0.5f, 1f + breathe, 1f - breathe * 0.5f);
                    break;
                }
            }
        }
    }
}

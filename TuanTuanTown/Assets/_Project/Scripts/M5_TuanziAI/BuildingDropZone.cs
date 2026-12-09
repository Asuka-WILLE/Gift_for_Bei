using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Ground drop-zone and multi-worker front-arc slot manager attached to each placed ITownBuilding.
    /// Implements M0_Core.IGrabDropZone so M3_GrabPhysics can highlight and drop Tuanzis onto any
    /// building without cross-assembly dependencies.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildingDropZone : MonoBehaviour, IGrabDropZone
    {
        private const string RingChildName = "DropRingVisual";
        private const string DropRingShaderName = "TuanTuanTown/DropRing";
        private const float PlayableMinXZ = -27.4f;
        private const float PlayableMaxXZ = 27.4f;
        private const float RingYOffset = 0.04f;
        private const float RingDiameterScale = 2.15f;
        private const float EntranceSampleRadius = 2.4f;
        private const float SlotSampleRadius = 1.4f;
        private const int NotWalkableAreaIndex = 1;
        private const int WalkableMask = NavMesh.AllAreas & ~(1 << NotWalkableAreaIndex);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HighlightColorId = Shader.PropertyToID("_HighlightColor");
        private static readonly int HighlightAmountId = Shader.PropertyToID("_HighlightAmount");

        private static Material _sharedFallbackMaterial;

        private struct SlotOccupant
        {
            public bool Occupied;
            public int WorkerInstanceId;
        }

        [Header("Zone Metadata")]
        [SerializeField, HideInInspector] private UnityEngine.Object serializedBuilding;
        [SerializeField, HideInInspector] private int cachedBuildingInstanceId;
        [SerializeField] private string zoneId = "building_drop_zone";
        [SerializeField] private string displayName = "建筑上岗区";
        [SerializeField] private float captureRadius = 1.25f;

        [Header("Visuals")]
        [SerializeField] private Renderer ringRenderer;
        [SerializeField] private Color idleColor = new Color(0.32f, 0.90f, 0.72f, 0.85f);
        [SerializeField] private Color highlightColor = new Color(1.00f, 0.88f, 0.28f, 0.96f);
        [SerializeField] private float visibilityFadeSpeed = 6.5f;

        private ITownBuilding _building;
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseRingScale = Vector3.one;
        private bool _isHovered;
        private bool _isAnyTuanziGrabbed;
        private bool _isBuildingSelected;
        private float _highlightBlend;
        private float _visibilityBlend;
        private float _acceptFlashTimer;
        private bool _eventsBound;
        private readonly List<SlotOccupant> _slots = new List<SlotOccupant>(8);

        public ITownBuilding Building
        {
            get
            {
                if (_building == null && serializedBuilding is ITownBuilding restored)
                {
                    _building = restored;
                }
                return _building;
            }
            private set
            {
                _building = value;
                serializedBuilding = value as UnityEngine.Object;
            }
        }

        public int BuildingInstanceId => TownBuildingRegistry.IsAlive(Building) ? Building.InstanceId : cachedBuildingInstanceId;
        public string ZoneId => zoneId;
        public string DisplayName => displayName;
        public Vector3 CenterPosition => transform.position;
        public float CaptureRadius => captureRadius;
        public Renderer RingRenderer => ringRenderer;

        private void Awake()
        {
            RestoreBuildingReference();
            _baseRingScale = ComputeBaseRingScale();
        }

        private void OnEnable()
        {
            RestoreBuildingReference();
            _baseRingScale = ComputeBaseRingScale();
            GrabDropZoneRegistry.Register(this);
            BindEvents();

            _isAnyTuanziGrabbed = false;
            _isBuildingSelected = false;
            _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
            ApplyVisuals(_highlightBlend, _visibilityBlend);
        }

        private void OnDisable()
        {
            UnbindEvents();
            GrabDropZoneRegistry.Unregister(this);

            _isAnyTuanziGrabbed = false;
            _isHovered = false;
            _isBuildingSelected = false;
            _acceptFlashTimer = 0f;
            _highlightBlend = 0f;
            _visibilityBlend = 0f;
            if (ringRenderer != null) ringRenderer.enabled = false;
        }

        private void OnDestroy()
        {
            UnbindEvents();
            GrabDropZoneRegistry.Unregister(this);
        }

        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<TuanziGrabStateChangedEvent>(OnGrabStateChanged);
            EventBus.Subscribe<BuildingSelectedEvent>(OnBuildingSelected);
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<TuanziGrabStateChangedEvent>(OnGrabStateChanged);
            EventBus.Unsubscribe<BuildingSelectedEvent>(OnBuildingSelected);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            float dt = Time.unscaledDeltaTime;

            if (_acceptFlashTimer > 0f)
            {
                _acceptFlashTimer = Mathf.Max(0f, _acceptFlashTimer - dt);
            }

            float targetVisibility = ComputeShouldBeVisible() ? 1f : 0f;
            float targetHighlight = (_isHovered || _acceptFlashTimer > 0f) ? 1f : 0f;
            bool changed = false;

            if (!Mathf.Approximately(_visibilityBlend, targetVisibility))
            {
                _visibilityBlend = Mathf.MoveTowards(_visibilityBlend, targetVisibility, dt * Mathf.Max(1f, visibilityFadeSpeed));
                changed = true;
            }

            if (!Mathf.Approximately(_highlightBlend, targetHighlight))
            {
                _highlightBlend = Mathf.MoveTowards(_highlightBlend, targetHighlight, dt * 7f);
                changed = true;
            }

            if (changed || _acceptFlashTimer > 0f)
            {
                ApplyVisuals(_highlightBlend, _visibilityBlend);
            }

            if (ringRenderer != null)
            {
                bool shouldEnable = IsBuildingAlive() && !Building.IsHiddenForRelocation && _visibilityBlend > 0.005f;
                if (ringRenderer.enabled != shouldEnable) ringRenderer.enabled = shouldEnable;
            }
        }

        /// <summary>Binds this drop zone to a building and ensures its ground ring quad is configured.</summary>
        /// <summary>Binds this drop zone to its owning building and builds/refreshes the ground ring visual.</summary>
        public void Initialize(ITownBuilding building, Material ringMaterial)
        {
            Building = building;
            if (TownBuildingRegistry.IsAlive(Building))
            {
                cachedBuildingInstanceId = Building.InstanceId;
            }

            EnsureRingVisual(ringMaterial);
            GrabDropZoneRegistry.Register(this);
            if (isActiveAndEnabled) BindEvents();
            SyncFromBuilding();
        }

        /// <summary>Synchronizes world position, NavMesh clamping, ring visibility, scale, and role color from Building.</summary>
        public void SyncFromBuilding()
        {
            RestoreBuildingReference();
            if (isActiveAndEnabled) BindEvents();
            if (!TownBuildingRegistry.IsAlive(Building))
            {
                _visibilityBlend = 0f;
                if (ringRenderer != null) ringRenderer.enabled = false;
                return;
            }

            cachedBuildingInstanceId = Building.InstanceId;
            zoneId = string.IsNullOrEmpty(Building.BuildingId)
                ? $"building_{Building.InstanceId}"
                : $"building_{Building.BuildingId}_{Building.InstanceId}";
            displayName = string.IsNullOrEmpty(Building.DisplayName) ? gameObject.name : Building.DisplayName;
            captureRadius = Mathf.Max(0.8f, Building.DropZoneRadius);

            Vector3 targetPos = ClampPlayableXZ(Building.EntranceWorldPosition);
            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, EntranceSampleRadius, WalkableMask))
            {
                targetPos = ClampPlayableXZ(hit.position);
            }
            transform.position = targetPos;

            idleColor = ResolveZoneColor(Building);
            _baseRingScale = ComputeBaseRingScale();

            if (!Application.isPlaying)
            {
                _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
            }

            ApplyVisuals(_highlightBlend, _visibilityBlend);
        }

        /// <summary>Returns true if this drop zone is active and its owning building is alive and operational.</summary>
        public bool CanAccept(GameObject grabbable)
        {
            return isActiveAndEnabled &&
                   grabbable != null &&
                   TownBuildingRegistry.IsAlive(Building) &&
                   !Building.IsHiddenForRelocation;
        }

        public void SetHoverHighlight(bool highlighted)
        {
            _isHovered = highlighted;
            if (!Application.isPlaying)
            {
                _highlightBlend = highlighted ? 1f : 0f;
                _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
                ApplyVisuals(_highlightBlend, _visibilityBlend);
            }
        }

        public void OnTuanziDropped(GameObject grabbable)
        {
            if (!CanAccept(grabbable)) return;

            _acceptFlashTimer = 0.85f;
            _highlightBlend = 1f;
            _visibilityBlend = 1f;
            ApplyVisuals(1f, 1f);

            EventBus.Publish(new TuanziDroppedInZoneEvent(grabbable, this));

            if (!Application.isPlaying)
            {
                _acceptFlashTimer = 0f;
                _highlightBlend = _isHovered ? 1f : 0f;
                _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
                ApplyVisuals(_highlightBlend, _visibilityBlend);
            }
        }

        private void OnGrabStateChanged(TuanziGrabStateChangedEvent evt)
        {
            bool changed = _isAnyTuanziGrabbed != evt.IsGrabbing;
            _isAnyTuanziGrabbed = evt.IsGrabbing;
            if (!Application.isPlaying && changed)
            {
                _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
                ApplyVisuals(_highlightBlend, _visibilityBlend);
            }
        }

        private void OnBuildingSelected(BuildingSelectedEvent evt)
        {
            bool selected = IsBuildingAlive() &&
                ((evt.Building != null &&
                  (ReferenceEquals(evt.Building, Building) || evt.Building.InstanceId == BuildingInstanceId)) ||
                 (evt.BuildingObject != null && Building.GameObject != null && evt.BuildingObject == Building.GameObject));

            _isBuildingSelected = selected;
            if (!Application.isPlaying)
            {
                _visibilityBlend = ComputeShouldBeVisible() ? 1f : 0f;
                ApplyVisuals(_highlightBlend, _visibilityBlend);
            }
        }

        public bool ComputeShouldBeVisible()
        {
            return IsBuildingAlive() &&
                   !Building.IsHiddenForRelocation &&
                   (_isAnyTuanziGrabbed || _isHovered || _isBuildingSelected || _acceptFlashTimer > 0f);
        }

        /// <summary>
        /// Assigns a stable slot index (0, 1, 2, ...) for a worker and returns its NavMesh-validated
        /// front-arc world position around the building entrance.
        /// </summary>
        public Vector3 ReserveOrGetWorkSlotWorldPosition(int workerInstanceId)
        {
            int slotIndex = ReserveOrFindSlotIndex(workerInstanceId);
            return ComputeValidatedSlotPosition(slotIndex);
        }

        /// <summary>Releases any work slot reserved by the specified worker instance id.</summary>
        public void ReleaseWorkSlot(int workerInstanceId)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Occupied && _slots[i].WorkerInstanceId == workerInstanceId)
                {
                    _slots[i] = default;
                }
            }

            while (_slots.Count > 0 && !_slots[_slots.Count - 1].Occupied)
            {
                _slots.RemoveAt(_slots.Count - 1);
            }
        }

        /// <summary>Clears all reserved worker slots.</summary>
        public void ClearWorkSlots()
        {
            _slots.Clear();
        }

        private int ReserveOrFindSlotIndex(int workerInstanceId)
        {
            int firstFree = -1;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Occupied)
                {
                    if (_slots[i].WorkerInstanceId == workerInstanceId)
                    {
                        return i;
                    }
                }
                else if (firstFree < 0)
                {
                    firstFree = i;
                }
            }

            if (firstFree >= 0)
            {
                _slots[firstFree] = new SlotOccupant { Occupied = true, WorkerInstanceId = workerInstanceId };
                return firstFree;
            }

            int newIndex = _slots.Count;
            _slots.Add(new SlotOccupant { Occupied = true, WorkerInstanceId = workerInstanceId });
            return newIndex;
        }

        private Vector3 ComputeValidatedSlotPosition(int slotIndex)
        {
            Vector3 anchor = IsBuildingAlive()
                ? ClampPlayableXZ(Building.EntranceWorldPosition)
                : ClampPlayableXZ(transform.position);

            Vector3 outward = ResolveOutwardDirectionXZ();
            Vector3 tangent = new Vector3(outward.z, 0f, -outward.x);

            GetSlotLocalOffset(slotIndex, out float lateral, out float outwardOffset);
            Vector3 candidate = ClampPlayableXZ(anchor + tangent * lateral + outward * outwardOffset);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, SlotSampleRadius, WalkableMask))
            {
                return ClampPlayableXZ(hit.position);
            }

            if (NavMesh.SamplePosition(anchor, out NavMeshHit anchorHit, EntranceSampleRadius, WalkableMask))
            {
                return ClampPlayableXZ(anchorHit.position);
            }

            return candidate;
        }

        private Vector3 ResolveOutwardDirectionXZ()
        {
            if (IsBuildingAlive())
            {
                Vector3 dir = Building.EntranceWorldPosition - Building.WorldCenter;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    return dir.normalized;
                }

                if (Building.GameObject != null)
                {
                    Vector3 fallbackDir = -Building.GameObject.transform.forward;
                    fallbackDir.y = 0f;
                    if (fallbackDir.sqrMagnitude > 0.0001f)
                    {
                        return fallbackDir.normalized;
                    }
                }
            }

            return Vector3.back;
        }

        private static void GetSlotLocalOffset(int slotIndex, out float lateral, out float outwardOffset)
        {
            switch (slotIndex)
            {
                case 0:
                    lateral = 0f;
                    outwardOffset = 0f;
                    return;
                case 1:
                    lateral = -1.20f;
                    outwardOffset = -0.15f;
                    return;
                case 2:
                    lateral = 1.20f;
                    outwardOffset = -0.15f;
                    return;
                case 3:
                    lateral = -0.68f;
                    outwardOffset = 1.15f;
                    return;
                case 4:
                    lateral = 0.68f;
                    outwardOffset = 1.15f;
                    return;
            }

            // Outer front-arc rings starting at 2.60m guarantee >= 1.22m clearance from slots 0-4
            // and >= 1.26m spacing between neighboring workers in the same/adjacent rings.
            const float firstRingRadius = 2.60f;
            const float ringRadialStep = 1.28f;
            const float minChordSpacing = 1.26f;
            const float arcSpanRad = 160f * Mathf.Deg2Rad;

            int remaining = slotIndex - 5;
            float radius = firstRingRadius;

            for (int ring = 0; ring < 32; ring++)
            {
                float minSinHalf = Mathf.Min(0.95f, minChordSpacing / (2f * radius));
                float minStepAngle = 2f * Mathf.Asin(minSinHalf);
                int countInRing = Mathf.Max(2, Mathf.FloorToInt(arcSpanRad / minStepAngle) + 1);

                if (remaining < countInRing)
                {
                    float actualStep = arcSpanRad / Mathf.Max(1, countInRing - 1);
                    float angle = ComputeSymmetricRingAngle(remaining, countInRing, actualStep);
                    lateral = radius * Mathf.Sin(angle);
                    outwardOffset = radius * Mathf.Cos(angle);
                    return;
                }

                remaining -= countInRing;
                radius += ringRadialStep;
            }

            lateral = 0f;
            outwardOffset = radius;
        }

        private static float ComputeSymmetricRingAngle(int indexInRing, int countInRing, float stepRad)
        {
            if (countInRing % 2 == 0)
            {
                int pair = indexInRing / 2;
                float sign = (indexInRing % 2 == 0) ? -1f : 1f;
                return sign * (pair + 0.5f) * stepRad;
            }

            if (indexInRing == 0) return 0f;
            int oddIdx = indexInRing - 1;
            int oddPair = oddIdx / 2;
            float oddSign = (oddIdx % 2 == 0) ? -1f : 1f;
            return oddSign * (oddPair + 1f) * stepRad;
        }

        private void EnsureRingVisual(Material ringMaterial)
        {
            Transform child = transform.Find(RingChildName);
            GameObject quadGo;

            if (child != null)
            {
                quadGo = child.gameObject;
            }
            else
            {
                quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quadGo.name = RingChildName;
                quadGo.transform.SetParent(transform, false);
            }

            quadGo.transform.localPosition = new Vector3(0f, RingYOffset, 0f);
            quadGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TuanziAIInternalUtil.DisableCollidersInHierarchy(quadGo, destroy: true);

            ringRenderer = quadGo.GetComponent<Renderer>();
            if (ringRenderer != null)
            {
                ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
                ringRenderer.receiveShadows = false;
                ringRenderer.sharedMaterial = ringMaterial != null ? ringMaterial : GetOrCreateFallbackMaterial();
            }
        }

        private void ApplyVisuals(float highlight, float visibility)
        {
            if (ringRenderer == null) return;

            bool shouldEnable = IsBuildingAlive() && !Building.IsHiddenForRelocation && visibility > 0.005f;
            ringRenderer.enabled = shouldEnable;
            if (!shouldEnable) return;

            _mpb ??= new MaterialPropertyBlock();
            ringRenderer.GetPropertyBlock(_mpb);

            Color visibleIdle = idleColor;
            visibleIdle.a *= Mathf.Clamp01(visibility);
            Color visibleHighlight = highlightColor;
            visibleHighlight.a *= Mathf.Clamp01(visibility);

            _mpb.SetColor(BaseColorId, visibleIdle);
            _mpb.SetColor(HighlightColorId, visibleHighlight);
            _mpb.SetFloat(HighlightAmountId, highlight);
            ringRenderer.SetPropertyBlock(_mpb);

            float pop = 1f + highlight * 0.06f + (_acceptFlashTimer > 0f ? Mathf.Sin(_acceptFlashTimer * 18f) * 0.04f : 0f);
            float diameter = _baseRingScale.x * pop;
            if (Building is ITownBuildingDropZoneVisual visual && visual.DropZoneRingMaxDiameter > 0f)
            {
                diameter = Mathf.Min(diameter, visual.DropZoneRingMaxDiameter);
            }
            ringRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
        }

        private void RestoreBuildingReference()
        {
            if (_building == null && serializedBuilding is ITownBuilding restored)
            {
                _building = restored;
            }
        }

        private Vector3 ComputeBaseRingScale()
        {
            float diameter = Mathf.Max(0.8f, captureRadius) * RingDiameterScale;
            return new Vector3(diameter, diameter, 1f);
        }

        private bool IsBuildingAlive()
        {
            return TownBuildingRegistry.IsAlive(Building);
        }

        private static Color ResolveZoneColor(ITownBuilding building)
        {
            if (!building.IsConstructed)
            {
                return new Color(0.98f, 0.74f, 0.30f, 0.85f);
            }

            switch (building.BuildingRole)
            {
                case TownBuildingRole.CoreManagement:
                    return new Color(0.95f, 0.80f, 0.36f, 0.85f);
                case TownBuildingRole.Residence:
                    return new Color(0.45f, 0.78f, 1.00f, 0.85f);
                case TownBuildingRole.Gathering:
                    return new Color(0.32f, 0.90f, 0.68f, 0.85f);
                case TownBuildingRole.Workshop:
                    return new Color(1.00f, 0.68f, 0.44f, 0.85f);
                default:
                    return new Color(0.32f, 0.90f, 0.72f, 0.85f);
            }
        }

        private static Vector3 ClampPlayableXZ(Vector3 pos)
        {
            return new Vector3(
                Mathf.Clamp(pos.x, PlayableMinXZ, PlayableMaxXZ),
                0f,
                Mathf.Clamp(pos.z, PlayableMinXZ, PlayableMaxXZ));
        }

        private static Material GetOrCreateFallbackMaterial()
        {
            if (_sharedFallbackMaterial != null) return _sharedFallbackMaterial;

            var shader = Shader.Find(DropRingShaderName);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            _sharedFallbackMaterial = new Material(shader)
            {
                name = "M_DropZone_Ring_Fallback",
                enableInstancing = true,
                hideFlags = HideFlags.DontSave
            };
            return _sharedFallbackMaterial;
        }
    }
}

using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime dollhouse interior & cutaway controller attached to PlacedBuildingInstance.
    /// * Never mutates Pack1/Pack2/Pack3 prefab assets on disk.
    /// * When closed (_cutawayAmount == 0), the exterior model uses its original Pack1-3 shared materials (zero draw-call/batching cost).
    /// * When a Tuanzi enters to work/rest (or the player inspects/selects the building), smoothly slices the roof & front facade via
    ///   TuanTuanTown/CutawayShell + MaterialPropertyBlock and reveals the persisted Pack4 high-detail interior diorama stage.
    /// * Manages unique per-building WorkStationSlot reservations in local -> world coordinates.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuildingInteriorView : MonoBehaviour
    {
        private readonly struct LocalSlotDef
        {
            public readonly Vector3 LocalPos;
            public readonly Vector3 LocalFacing;
            public readonly WorkStationKind Kind;
            public readonly bool IsIndoor;
            public readonly Vector3 LocalPropAnchor;
            public readonly Vector3 LocalApproachWaypoint;
            public readonly float FloorHeightY;

            public LocalSlotDef(
                Vector3 pos,
                Vector3 facing,
                WorkStationKind kind,
                bool isIndoor,
                Vector3 propAnchor,
                Vector3 approachWaypoint,
                float floorHeightY)
            {
                LocalPos = pos;
                LocalFacing = facing.sqrMagnitude > 0.001f ? facing.normalized : Vector3.forward;
                Kind = kind;
                IsIndoor = isIndoor;
                LocalPropAnchor = propAnchor;
                LocalApproachWaypoint = approachWaypoint;
                FloorHeightY = floorHeightY;
            }
        }

        private sealed class BuildingInteriorProfile
        {
            public string InteriorKey;
            public bool HasVisibleInterior;
            public bool UsesCutawayShell;
            public float CutWallHeight;
            public float MinFrontCutY;
            public LocalSlotDef[] Slots;
        }

        private struct CachedExteriorRenderer
        {
            public Renderer Renderer;
            public Material[] OriginalMaterials;
            public Material[] CutawayMaterials;
        }

        private static readonly int PropCutawayAmount = Shader.PropertyToID("_CutawayAmount");
        private static readonly int PropCutawayCenterWS = Shader.PropertyToID("_CutawayCenterWS");
        private static readonly int PropCutawayForwardWS = Shader.PropertyToID("_CutawayForwardWS");
        private static readonly int PropCutawayRightWS = Shader.PropertyToID("_CutawayRightWS");
        private static readonly int PropCutawayParams = Shader.PropertyToID("_CutawayParams");

        private static Pack4InteriorRegistrySO s_registry;
        private static bool s_registryLoaded;
        private static Material s_fallbackCutawayLit;
        private static Material s_fallbackCutawayGlow;
        private static Dictionary<string, BuildingInteriorProfile> s_profiles;
        private static readonly List<BuildingInteriorView> s_activeViews = new List<BuildingInteriorView>(32);
        private static bool s_renderHookRegistered;

        public const float AutoCutawayCloseDistance = 36f;
        public const float AutoCutawayLowAngleMaxDistance = 44f;
        public const float AutoCutawayLowAngleMaxPitchDeg = 32f;
        public const float AutoCutawayLowCameraMaxHeightY = 22f;
        public const float AutoCutawayFarCutoffDistance = 46f;

        private PlacedBuildingInstance _owner;
        private BuildingInteriorProfile _profile;
        private Transform _interiorRoot;
        private GameObject _spawnedStageGo;
        private string _spawnedStageKey;

        private readonly List<CachedExteriorRenderer> _exteriorRenderers = new List<CachedExteriorRenderer>(4);
        private MaterialPropertyBlock _mpb;
        private bool _isUsingCutawayMaterials;

        private object[] _slotOccupants;
        private readonly HashSet<object> _workersInside = new HashSet<object>();
        private int _explicitWorkerCount;
        private bool _inspectCutaway;
        private float _cutawayAmount;
        private float _targetCutaway;
        private Vector3 _lastAppliedCenter;
        private Quaternion _lastAppliedRotation = Quaternion.identity;

        private const float CutawayTransitionSpeed = 3.25f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            s_registry = null;
            s_registryLoaded = false;
            s_fallbackCutawayLit = null;
            s_fallbackCutawayGlow = null;
            s_activeViews.Clear();
            if (s_renderHookRegistered)
            {
                RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
                s_renderHookRegistered = false;
            }
        }

        private static void EnsureRenderHook()
        {
            if (s_renderHookRegistered) return;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            s_renderHookRegistered = true;
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam == null) return;
            if (cam.cameraType != CameraType.Game && cam != Camera.main) return;
            if (Application.isPlaying) return;

            // In EditMode (e.g. BatchMode automated showcase captures), immediately sync every active
            // cutaway against the exact camera being rendered so wide panoramas keep all roofs intact
            // while close-ups (<= 36m, pitch >= 12 deg) reveal the Pack4 interior dioramas.
            for (int i = s_activeViews.Count - 1; i >= 0; i--)
            {
                var v = s_activeViews[i];
                if (v == null)
                {
                    s_activeViews.RemoveAt(i);
                    continue;
                }
                if (v._profile != null && v._profile.UsesCutawayShell &&
                    (v.WorkerInsideCount > 0 || v._inspectCutaway || v._cutawayAmount > 0.001f))
                {
                    v.SnapCutawayForCamera(cam);
                }
            }
        }

        public static void InvalidateRegistryCache()
        {
            s_registry = null;
            s_registryLoaded = false;
            s_fallbackCutawayLit = null;
            s_fallbackCutawayGlow = null;
        }

        public void SnapCutawayImmediate()
        {
            SnapCutawayForCamera(Camera.main);
        }

        public void SnapCutawayForCamera(Camera referenceCamera)
        {
            RecomputeTargetCutaway(referenceCamera);
            if (_profile != null && _profile.UsesCutawayShell)
            {
                _cutawayAmount = _targetCutaway;
                ApplyCutawayVisuals(force: true);
            }
        }

        private bool IsCameraWithinAutoCutawayRange(Camera cam)
        {
            if (cam == null) return false;
            Vector3 camPos = cam.transform.position;
            float sqrDist = (camPos - transform.position).sqrMagnitude;

            // Keep far/high panoramic shots (> 46m) at 100% opaque original Pack1-3 materials
            if (sqrDist > AutoCutawayFarCutoffDistance * AutoCutawayFarCutoffDistance)
                return false;

            // Close zoom (<= 36m) turns the roof silky semi-transparent at any camera angle
            if (sqrDist <= AutoCutawayCloseDistance * AutoCutawayCloseDistance)
                return true;

            // Lowered camera angle or low camera altitude opens translucent roof up to 44m
            if (sqrDist <= AutoCutawayLowAngleMaxDistance * AutoCutawayLowAngleMaxDistance)
            {
                float pitchDeg = -Mathf.Asin(Mathf.Clamp(cam.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                if (pitchDeg <= AutoCutawayLowAngleMaxPitchDeg || camPos.y <= AutoCutawayLowCameraMaxHeightY)
                    return true;
            }

            return false;
        }

        private void OnEnable()
        {
            EnsureRenderHook();
            if (!s_activeViews.Contains(this)) s_activeViews.Add(this);
        }

        public bool HasVisibleInterior => _profile != null && _profile.HasVisibleInterior;
        public float CurrentCutawayAmount => _cutawayAmount;
        public int WorkerInsideCount => Mathf.Max(_workersInside.Count, _explicitWorkerCount);

        public Vector3 DoorThresholdWorldPosition
        {
            get
            {
                float halfD = 3.0f;
                if (_owner != null && _owner.Definition != null)
                {
                    halfD = _owner.Definition.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f;
                }
                Vector3 pos = transform.TransformPoint(new Vector3(0f, 0f, -halfD + 0.12f));
                pos.y = 0f;
                return pos;
            }
        }

        public void Initialize(PlacedBuildingInstance owner)
        {
            _owner = owner;
            string buildingId = owner != null && owner.Definition != null ? owner.Definition.buildingId : string.Empty;
            _profile = ResolveProfile(buildingId);

            int slotCount = _profile != null && _profile.Slots != null ? _profile.Slots.Length : 0;
            if (_slotOccupants == null || _slotOccupants.Length != slotCount)
            {
                _slotOccupants = slotCount > 0 ? new object[slotCount] : Array.Empty<object>();
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            EnsureInteriorRoot();
            RefreshOpenAirVisibility();
        }

        public void BindExteriorModel(GameObject activeModelGo)
        {
            _exteriorRenderers.Clear();
            _isUsingCutawayMaterials = false;

            if (activeModelGo == null || _profile == null || !_profile.UsesCutawayShell)
            {
                RefreshOpenAirVisibility();
                return;
            }

            GetCutawayMaterials(out var cutLit, out var cutGlow);
            var renderers = activeModelGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var orig = r.sharedMaterials;
                if (orig == null || orig.Length == 0) continue;

                var cut = new Material[orig.Length];
                for (int m = 0; m < orig.Length; m++)
                {
                    var om = orig[m];
                    bool isGlow = om != null && (
                        om.name.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (om.shader != null && om.shader.name.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0));
                    cut[m] = isGlow && cutGlow != null ? cutGlow : (cutLit != null ? cutLit : om);
                }

                _exteriorRenderers.Add(new CachedExteriorRenderer
                {
                    Renderer = r,
                    OriginalMaterials = orig,
                    CutawayMaterials = cut
                });
            }

            // Re-apply cutaway immediately if already open (e.g., level upgrade or variant switch while working)
            if (_cutawayAmount > 0.001f)
            {
                ApplyCutawayVisuals(force: true);
            }
            else
            {
                RefreshOpenAirVisibility();
            }
        }

        public void OnBuildingHiddenOrUnderConstruction()
        {
            ClearAllOccupancy();
            _inspectCutaway = false;
            _targetCutaway = 0f;
            _cutawayAmount = 0f;
            RestoreOriginalMaterials();
            if (_interiorRoot != null) _interiorRoot.gameObject.SetActive(false);
        }

        public void OnBuildingPlacementUpdated()
        {
            if (_cutawayAmount > 0.001f)
            {
                ApplyCutawayVisuals(force: true);
            }
        }

        public bool TryReserveWorkStation(object worker, out WorkStationSlot slot)
        {
            slot = WorkStationSlot.Invalid;
            if (!IsBuildingOperable() || _profile == null || !_profile.HasVisibleInterior || _profile.Slots == null || _profile.Slots.Length == 0)
            {
                return false;
            }

            PruneDeadOccupants();

            // Idempotent: return existing reservation if this worker already holds a slot
            if (worker != null)
            {
                for (int i = 0; i < _slotOccupants.Length; i++)
                {
                    if (ReferenceEquals(_slotOccupants[i], worker))
                    {
                        slot = BuildWorldSlot(i, _profile.Slots[i]);
                        return true;
                    }
                }
            }

            // Find first free verified slot (never spawn unverified overflow slots that could clip furniture/walls)
            for (int i = 0; i < _slotOccupants.Length; i++)
            {
                if (_slotOccupants[i] == null)
                {
                    _slotOccupants[i] = worker ?? (object)this;
                    slot = BuildWorldSlot(i, _profile.Slots[i]);
                    return true;
                }
            }

            return false;
        }

        public void ReleaseWorkStation(object worker)
        {
            if (worker == null) return;
            if (_slotOccupants != null)
            {
                for (int i = 0; i < _slotOccupants.Length; i++)
                {
                    if (ReferenceEquals(_slotOccupants[i], worker))
                    {
                        _slotOccupants[i] = null;
                    }
                }
            }
            if (_workersInside.Remove(worker))
            {
                RecomputeTargetCutaway();
            }
        }

        public void NotifyWorkerEnteredInterior(object worker)
        {
            if (worker == null) return;
            if (_workersInside.Add(worker))
            {
                RecomputeTargetCutaway();
            }
        }

        public void NotifyWorkerExitedInterior(object worker)
        {
            if (worker == null) return;
            if (_workersInside.Remove(worker))
            {
                RecomputeTargetCutaway();
            }
        }

        public void SetWorkerInsideCount(int count)
        {
            int clamped = Mathf.Max(0, count);
            if (_explicitWorkerCount == clamped) return;
            _explicitWorkerCount = clamped;
            RecomputeTargetCutaway();
        }

        public void SetInspectCutaway(bool active)
        {
            if (_inspectCutaway == active) return;
            _inspectCutaway = active;
            RecomputeTargetCutaway();
        }

        private void ClearAllOccupancy()
        {
            if (_slotOccupants != null)
            {
                for (int i = 0; i < _slotOccupants.Length; i++) _slotOccupants[i] = null;
            }
            _workersInside.Clear();
            _explicitWorkerCount = 0;
        }

        private void OnDisable()
        {
            s_activeViews.Remove(this);
            ClearAllOccupancy();
            _inspectCutaway = false;
            _targetCutaway = 0f;
            _cutawayAmount = 0f;
            RestoreOriginalMaterials();
        }

        private void Update()
        {
            if (_profile == null || !_profile.UsesCutawayShell) return;

            // Dynamically evaluate camera distance/pitch when workers are inside so zooming out
            // smoothly closes roofs for village panoramas and zooming in reveals interiors.
            if (WorkerInsideCount > 0 && !_inspectCutaway && IsBuildingOperable())
            {
                float desired = IsCameraWithinAutoCutawayRange(Camera.main) ? 1f : 0f;
                if (!Mathf.Approximately(_targetCutaway, desired))
                {
                    _targetCutaway = desired;
                }
            }

            bool needsStep = !Mathf.Approximately(_cutawayAmount, _targetCutaway);
            bool transformChanged = _cutawayAmount > 0.001f &&
                ((transform.position - _lastAppliedCenter).sqrMagnitude > 0.0001f ||
                 Quaternion.Angle(transform.rotation, _lastAppliedRotation) > 0.1f);

            if (!needsStep && !transformChanged) return;

            if (needsStep)
            {
                float dt = Time.deltaTime > 0f ? Time.deltaTime : 0.016f;
                _cutawayAmount = Mathf.MoveTowards(_cutawayAmount, _targetCutaway, CutawayTransitionSpeed * dt);
            }

            ApplyCutawayVisuals(force: transformChanged);
        }

        private void RecomputeTargetCutaway()
        {
            RecomputeTargetCutaway(Camera.main);
        }

        private void RecomputeTargetCutaway(Camera referenceCamera)
        {
            if (!IsBuildingOperable() || _profile == null)
            {
                _targetCutaway = 0f;
            }
            else if (_profile.UsesCutawayShell)
            {
                bool openByWorker = WorkerInsideCount > 0 && IsCameraWithinAutoCutawayRange(referenceCamera);
                _targetCutaway = (_inspectCutaway || openByWorker) ? 1f : 0f;
            }
            else
            {
                _targetCutaway = 0f;
                RefreshOpenAirVisibility();
                return;
            }

            if (!Application.isPlaying)
            {
                _cutawayAmount = _targetCutaway;
                ApplyCutawayVisuals(force: true);
            }
        }

        private void ApplyCutawayVisuals(bool force)
        {
            if (_cutawayAmount <= 0.001f)
            {
                RestoreOriginalMaterials();
                if (_interiorRoot != null && _interiorRoot.gameObject.activeSelf)
                {
                    _interiorRoot.gameObject.SetActive(false);
                }
                return;
            }

            EnsureInteriorStageSpawned();
            if (_interiorRoot != null)
            {
                if (!_interiorRoot.gameObject.activeSelf)
                {
                    _interiorRoot.gameObject.SetActive(true);
                }
                float pop = Mathf.SmoothStep(0.86f, 1.0f, Mathf.Clamp01(_cutawayAmount * 1.4f));
                _interiorRoot.localScale = new Vector3(1f, pop, 1f);
            }

            if (!_isUsingCutawayMaterials)
            {
                for (int i = 0; i < _exteriorRenderers.Count; i++)
                {
                    var item = _exteriorRenderers[i];
                    if (item.Renderer != null && item.CutawayMaterials != null)
                    {
                        item.Renderer.sharedMaterials = item.CutawayMaterials;
                    }
                }
                _isUsingCutawayMaterials = true;
            }

            float halfW = 3.0f;
            float halfD = 3.0f;
            float buildH = 5.5f;
            if (_owner != null && _owner.Definition != null)
            {
                halfW = _owner.Definition.primaryFootprint.x * GridConstants.PrimaryCellSize * 0.5f;
                halfD = _owner.Definition.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f;
                buildH = Mathf.Max(3.2f, _owner.Definition.visualHeightEstimate);
            }

            _lastAppliedCenter = transform.position;
            _lastAppliedRotation = transform.rotation;

            _mpb.Clear();
            _mpb.SetFloat(PropCutawayAmount, _cutawayAmount);
            _mpb.SetVector(PropCutawayCenterWS, new Vector4(_lastAppliedCenter.x, _lastAppliedCenter.y, _lastAppliedCenter.z, 0f));
            Vector3 backAxis = transform.forward;
            Vector3 rightAxis = transform.right;
            float minFrontCutY = _profile != null && _profile.MinFrontCutY > 0.01f ? _profile.MinFrontCutY : 0.42f;
            _mpb.SetVector(PropCutawayForwardWS, new Vector4(backAxis.x, backAxis.y, backAxis.z, 0f));
            _mpb.SetVector(PropCutawayRightWS, new Vector4(rightAxis.x, rightAxis.y, rightAxis.z, minFrontCutY));
            _mpb.SetVector(PropCutawayParams, new Vector4(halfW, _profile.CutWallHeight, halfD, buildH));

            for (int i = 0; i < _exteriorRenderers.Count; i++)
            {
                var r = _exteriorRenderers[i].Renderer;
                if (r != null) r.SetPropertyBlock(_mpb);
            }
        }

        private void RestoreOriginalMaterials()
        {
            if (!_isUsingCutawayMaterials) return;
            for (int i = 0; i < _exteriorRenderers.Count; i++)
            {
                var item = _exteriorRenderers[i];
                if (item.Renderer != null)
                {
                    item.Renderer.sharedMaterials = item.OriginalMaterials;
                    item.Renderer.SetPropertyBlock(null);
                }
            }
            _isUsingCutawayMaterials = false;
        }

        private void RefreshOpenAirVisibility()
        {
            if (_profile == null || _profile.UsesCutawayShell) return;
            if (string.IsNullOrEmpty(_profile.InteriorKey))
            {
                if (_interiorRoot != null) _interiorRoot.gameObject.SetActive(false);
                return;
            }

            bool show = IsBuildingOperable();
            if (show)
            {
                EnsureInteriorStageSpawned();
            }
            if (_interiorRoot != null)
            {
                _interiorRoot.gameObject.SetActive(show);
                _interiorRoot.localScale = Vector3.one;
            }
        }

        private void EnsureInteriorRoot()
        {
            if (_interiorRoot != null) return;
            var existing = transform.Find("Pack4InteriorRoot");
            if (existing != null)
            {
                _interiorRoot = existing;
            }
            else
            {
                var go = new GameObject("Pack4InteriorRoot");
                go.transform.SetParent(transform, false);
                _interiorRoot = go.transform;

                var mod = go.AddComponent<NavMeshModifier>();
                mod.ignoreFromBuild = true;
                mod.applyToChildren = true;
            }
            _interiorRoot.gameObject.SetActive(false);
        }

        private void EnsureInteriorStageSpawned()
        {
            if (_profile == null || string.IsNullOrEmpty(_profile.InteriorKey)) return;
            if (_spawnedStageGo != null && string.Equals(_spawnedStageKey, _profile.InteriorKey, StringComparison.Ordinal))
            {
                return;
            }

            if (_spawnedStageGo != null)
            {
                if (Application.isPlaying) Destroy(_spawnedStageGo);
                else DestroyImmediate(_spawnedStageGo);
                _spawnedStageGo = null;
            }

            EnsureInteriorRoot();
            var reg = GetRegistry();
            var prefab = reg != null ? reg.FindInteriorStagePrefab(_profile.InteriorKey) : null;
            if (prefab != null)
            {
                _spawnedStageGo = Instantiate(prefab, _interiorRoot, false);
                _spawnedStageGo.name = $"Stage_{_profile.InteriorKey}";
                _spawnedStageGo.transform.localPosition = Vector3.zero;
                _spawnedStageGo.transform.localRotation = Quaternion.identity;
                _spawnedStageGo.transform.localScale = Vector3.one;
                DisableChildColliders(_spawnedStageGo);
                _spawnedStageKey = _profile.InteriorKey;
            }
            else if (Application.isPlaying)
            {
                _spawnedStageGo = BuildMinimalFallbackStage(_interiorRoot);
                _spawnedStageKey = _profile.InteriorKey;
            }
        }

        private static GameObject BuildMinimalFallbackStage(Transform parent)
        {
            var root = new GameObject("Stage_Fallback");
            root.transform.SetParent(parent, false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "FallbackFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            floor.transform.localScale = new Vector3(3.8f, 0.08f, 3.6f);
            DisableChildColliders(floor);
            return root;
        }

        private static void DisableChildColliders(GameObject go)
        {
            var cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = false;
            }
        }

        private bool IsBuildingOperable()
        {
            return _owner != null && _owner.IsConstructed && !_owner.IsHiddenForRelocation;
        }

        private void PruneDeadOccupants()
        {
            if (_slotOccupants == null) return;
            for (int i = 0; i < _slotOccupants.Length; i++)
            {
                if (_slotOccupants[i] is UnityEngine.Object uo && uo == null)
                {
                    _slotOccupants[i] = null;
                }
            }
            if (_workersInside.Count > 0)
            {
                List<object> dead = null;
                foreach (var w in _workersInside)
                {
                    if (w is UnityEngine.Object uo && uo == null)
                    {
                        dead ??= new List<object>();
                        dead.Add(w);
                    }
                }
                if (dead != null)
                {
                    for (int i = 0; i < dead.Count; i++) _workersInside.Remove(dead[i]);
                    RecomputeTargetCutaway();
                }
            }
        }

        private WorkStationSlot BuildWorldSlot(int index, LocalSlotDef def)
        {
            Vector3 worldPos = transform.TransformPoint(def.LocalPos);
            Vector3 facing = transform.TransformDirection(def.LocalFacing);
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f) facing = transform.forward;
            else facing.Normalize();

            Vector3 propAnchor = transform.TransformPoint(def.LocalPropAnchor);
            Vector3 approachWaypoint = transform.TransformPoint(def.LocalApproachWaypoint);
            return new WorkStationSlot
            {
                SlotIndex = index,
                WorldPosition = worldPos,
                FacingDirection = facing,
                WorkStationKind = def.Kind,
                IsIndoor = def.IsIndoor,
                PropAnchorWorldPos = propAnchor,
                ApproachWaypointWorldPos = approachWaypoint,
                FloorHeightY = transform.position.y + def.FloorHeightY
            };
        }

        private static Pack4InteriorRegistrySO GetRegistry()
        {
            if (s_registry == null && (!s_registryLoaded || !Application.isPlaying))
            {
                s_registry = Resources.Load<Pack4InteriorRegistrySO>(Pack4InteriorRegistrySO.ResourcesLoadPath);
                s_registryLoaded = true;
            }
            return s_registry;
        }

        private static void GetCutawayMaterials(out Material cutLit, out Material cutGlow)
        {
            var reg = GetRegistry();
            if (reg != null && reg.cutawayLitMaterial != null)
            {
                cutLit = reg.cutawayLitMaterial;
                cutGlow = reg.cutawayGlowMaterial != null ? reg.cutawayGlowMaterial : reg.cutawayLitMaterial;
                return;
            }

            if (s_fallbackCutawayLit == null)
            {
                var sh = Shader.Find("TuanTuanTown/CutawayShell") ?? Shader.Find("TuanTuanTown/SoftToonLit");
                if (sh != null)
                {
                    s_fallbackCutawayLit = new Material(sh) { enableInstancing = true };
                    s_fallbackCutawayGlow = new Material(sh) { enableInstancing = true };
                    s_fallbackCutawayGlow.SetFloat("_EmissionStrength", 1.65f);
                }
            }
            cutLit = s_fallbackCutawayLit;
            cutGlow = s_fallbackCutawayGlow;
        }

        // =========================================================================
        // PER-BUILDING INTERIOR PROFILES & WORKSTATION SLOT DEFINITIONS
        // =========================================================================

        private static BuildingInteriorProfile ResolveProfile(string buildingId)
        {
            if (s_profiles == null) BuildProfiles();
            if (!string.IsNullOrEmpty(buildingId) && s_profiles.TryGetValue(buildingId, out var p))
            {
                return p;
            }

            // Clean generic indoor fallback for any custom/test building
            return new BuildingInteriorProfile
            {
                InteriorKey = "Cottage",
                HasVisibleInterior = true,
                UsesCutawayShell = true,
                CutWallHeight = 2.15f,
                MinFrontCutY = 0.42f,
                Slots = new[]
                {
                    new LocalSlotDef(new Vector3(-0.65f, 0.22f, 0.35f), Vector3.forward, WorkStationKind.GenericIndoor, true, new Vector3(-0.65f, 0.85f, 1.15f), new Vector3(-0.25f, 0.22f, -0.06f), 0.22f),
                    new LocalSlotDef(new Vector3( 0.65f, 0.22f, 0.35f), Vector3.forward, WorkStationKind.GenericIndoor, true, new Vector3( 0.65f, 0.85f, 1.15f), new Vector3( 0.25f, 0.22f, -0.06f), 0.22f)
                }
            };
        }

        private static void BuildProfiles()
        {
            s_profiles = new Dictionary<string, BuildingInteriorProfile>(24, StringComparer.Ordinal)
            {
                ["B_CozyBakery"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Bakery",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.82f, 0.22f,  0.34f), new Vector3(-0.06f, 0f, 1f), WorkStationKind.BakeryOven, true, new Vector3(-0.88f, 0.96f, 1.38f), new Vector3(-0.32f, 0.22f, -0.08f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.76f, 0.22f,  0.06f), new Vector3( 0.06f, 0f, 1f), WorkStationKind.BakeryCounter, true, new Vector3( 0.84f, 0.98f, 0.93f), new Vector3( 0.32f, 0.22f, -0.10f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.22f, -0.68f), new Vector3( 0.35f, 0f, 0.94f), WorkStationKind.BakeryCounter, false, new Vector3( 0.84f, 0.98f, 0.93f), new Vector3( 0.00f, 0.22f, -0.68f), 0.22f)
                    }
                },
                ["B_CornerCafe"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Cafe",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.18f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.62f, 0.22f,  0.40f), Vector3.forward, WorkStationKind.CafeEspresso, true, new Vector3(-0.62f, 1.12f, 1.36f), new Vector3(-0.28f, 0.22f, -0.05f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.86f, 0.22f,  0.40f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 0.90f, 1.00f, 1.34f), new Vector3( 0.32f, 0.22f, -0.05f), 0.22f)
                    }
                },
                ["B_MilkTeaShop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "MilkTea",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.18f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.10f, 0.22f,  0.38f), Vector3.forward, WorkStationKind.MilkTeaShaker, true, new Vector3(-1.05f, 1.12f, 1.36f), new Vector3(-0.60f, 0.22f, -0.05f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.22f,  0.36f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 0.00f, 1.08f, 1.36f), new Vector3( 0.00f, 0.22f, -0.05f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.10f, 0.22f,  0.38f), Vector3.forward, WorkStationKind.MilkTeaShaker, true, new Vector3( 0.90f, 1.10f, 1.36f), new Vector3( 0.60f, 0.22f, -0.05f), 0.22f)
                    }
                },
                ["B_WarmCanteen"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Canteen",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.28f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.98f, 0.22f,  0.68f), Vector3.forward, WorkStationKind.CanteenWok, true, new Vector3(-1.10f, 1.08f, 1.67f), new Vector3(-0.20f, 0.22f, -0.35f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.98f, 0.22f,  0.66f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 1.11f, 1.00f, 1.60f), new Vector3( 0.20f, 0.22f, -0.35f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.22f,  0.12f), Vector3.forward, WorkStationKind.CottageTable, true, new Vector3( 0.00f, 0.90f, 1.50f), new Vector3( 0.00f, 0.22f, -0.35f), 0.22f)
                    }
                },
                ["B_ConvenienceStore"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Shop",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.68f, 0.22f,  0.42f), Vector3.forward, WorkStationKind.ShopShelfSort, true, new Vector3(-0.70f, 1.02f, 1.34f), new Vector3(-0.28f, 0.22f, -0.05f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.38f, 0.22f,  0.56f), Vector3.right,   WorkStationKind.ShopShelfSort, true, new Vector3( 1.21f, 0.96f, 0.96f), new Vector3( 0.16f, 0.22f, -0.05f), 0.22f)
                    }
                },
                ["B_LumberCamp"] = new BuildingInteriorProfile
                {
                    InteriorKey = "LumberCamp",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.02f,
                    MinFrontCutY = 1.88f, // Roof-only canopy lift so all 4 corner timber posts stay intact!
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.68f, 0.22f,  0.30f), Vector3.forward, WorkStationKind.LumberSawbuck, true, new Vector3(-0.68f, 0.80f, 1.20f), new Vector3(-0.12f, 0.22f, -0.10f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.76f, 0.22f,  0.28f), new Vector3(0.18f, 0f, 0.98f), WorkStationKind.LumberSawbuck, true, new Vector3( 0.90f, 0.78f, 1.18f), new Vector3( 0.08f, 0.22f, -0.10f), 0.22f),
                        new LocalSlotDef(new Vector3(-0.04f, 0.22f, -0.78f), Vector3.forward, WorkStationKind.WarehouseCrates, false, new Vector3( 0.15f, 0.64f, 1.64f), new Vector3(-0.04f, 0.22f, -0.78f), 0.22f)
                    }
                },
                ["B_StoneQuarry"] = new BuildingInteriorProfile
                {
                    InteriorKey = "StoneQuarry",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 1.78f, // Translucent shelter roof above open mine bay
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.35f, 0.22f,  0.40f), Vector3.forward, WorkStationKind.QuarryOreVein, true, new Vector3(-0.35f, 0.92f, 1.52f), new Vector3(-0.35f, 0.22f, -0.32f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.00f, 0.22f,  0.32f), Vector3.forward, WorkStationKind.QuarryOreVein, true, new Vector3( 1.02f, 0.72f, 1.38f), new Vector3( 0.80f, 0.22f, -0.32f), 0.22f),
                        new LocalSlotDef(new Vector3(-1.12f, 0.22f, -0.68f), new Vector3(0.50f, 0f, 0.86f), WorkStationKind.WarehouseCrates, false, new Vector3(-0.35f, 0.92f, 1.52f), new Vector3(-0.60f, 0.22f, -0.95f), 0.22f)
                    }
                },
                ["B_WheatFarm"] = new BuildingInteriorProfile
                {
                    InteriorKey = "WheatFarm",
                    HasVisibleInterior = true,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.35f, 0.10f, -0.38f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3(-1.35f, 0.52f, 0.85f), new Vector3(-1.35f, 0.10f, -1.25f), 0.10f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.10f, -0.38f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3( 0.00f, 0.52f, 0.85f), new Vector3( 0.00f, 0.10f, -1.25f), 0.10f),
                        new LocalSlotDef(new Vector3( 1.35f, 0.10f, -0.38f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3( 1.35f, 0.52f, 0.85f), new Vector3( 1.35f, 0.10f, -1.25f), 0.10f)
                    }
                },
                ["B_StrawberryOrchard"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Orchard",
                    HasVisibleInterior = true,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.0f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.48f, 0.08f, -0.50f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3(-1.48f, 0.72f, 0.55f), new Vector3(-1.48f, 0.08f, -1.35f), 0.08f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.08f, -0.50f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3( 0.00f, 0.72f, 0.55f), new Vector3( 0.00f, 0.08f, -1.35f), 0.08f),
                        new LocalSlotDef(new Vector3( 1.48f, 0.08f, -0.50f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3( 1.48f, 0.72f, 0.55f), new Vector3( 1.48f, 0.08f, -1.35f), 0.08f)
                    }
                },
                ["B_DairyRanch"] = new BuildingInteriorProfile
                {
                    InteriorKey = "DairyRanch",
                    HasVisibleInterior = true,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.95f, 0.12f,  0.08f), Vector3.forward, WorkStationKind.RanchPen, false, new Vector3(-0.95f, 0.56f, 1.05f), new Vector3(-0.55f, 0.12f, -1.10f), 0.12f),
                        new LocalSlotDef(new Vector3( 0.85f, 0.12f,  0.18f), Vector3.forward, WorkStationKind.RanchPen, false, new Vector3( 1.05f, 0.56f, 1.15f), new Vector3( 0.55f, 0.12f, -1.10f), 0.12f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.12f, -0.88f), Vector3.forward, WorkStationKind.RanchPen, false, new Vector3(-0.45f, 0.56f, 1.05f), new Vector3( 0.00f, 0.12f, -1.35f), 0.12f)
                    }
                },
                ["B_CraftWorkshop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "CraftWorkshop",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.02f, 0.22f,  0.10f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3(-1.04f, 0.78f, 0.96f), new Vector3(-0.50f, 0.22f, -0.06f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.88f, 0.22f,  0.36f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 0.92f, 0.95f, 1.34f), new Vector3( 0.40f, 0.22f, -0.06f), 0.22f)
                    }
                },
                ["B_MaterialWorkshop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "CraftWorkshop",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 0.88f, 0.22f,  0.36f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 0.92f, 0.95f, 1.34f), new Vector3( 0.40f, 0.22f, -0.06f), 0.22f),
                        new LocalSlotDef(new Vector3(-1.02f, 0.22f,  0.10f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3(-1.04f, 0.78f, 0.96f), new Vector3(-0.50f, 0.22f, -0.06f), 0.22f)
                    }
                },
                ["B_FineCraftFactory"] = new BuildingInteriorProfile
                {
                    InteriorKey = "FineCraftFactory",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.32f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 0.08f, 0.22f,  0.52f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 0.08f, 0.96f, 1.56f), new Vector3( 0.05f, 0.22f, -0.30f), 0.22f),
                        new LocalSlotDef(new Vector3(-1.38f, 0.22f,  0.52f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3(-1.42f, 0.82f, 1.66f), new Vector3(-0.75f, 0.22f, -0.30f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.52f, 0.22f,  0.42f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 1.54f, 0.94f, 1.44f), new Vector3( 0.80f, 0.22f, -0.30f), 0.22f)
                    }
                },
                ["B_ResearchInstitute"] = new BuildingInteriorProfile
                {
                    InteriorKey = "ResearchInstitute",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.28f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.05f, 0.22f,  0.28f), new Vector3(-0.26f, 0f, 0.96f), WorkStationKind.ResearchTelescope, true, new Vector3(-1.28f, 1.12f, 1.24f), new Vector3(-0.55f, 0.22f, -0.06f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.95f, 0.22f,  0.34f), Vector3.forward, WorkStationKind.ResearchDesk, true, new Vector3( 0.98f, 1.00f, 1.32f), new Vector3( 0.45f, 0.22f, -0.06f), 0.22f),
                        new LocalSlotDef(new Vector3(-0.08f, 0.22f,  0.62f), Vector3.forward, WorkStationKind.ResearchDesk, true, new Vector3(-0.15f, 1.08f, 1.62f), new Vector3( 0.00f, 0.22f, -0.06f), 0.22f)
                    }
                },
                ["B_MushroomCottage"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Cottage",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.84f, 0.74f,  0.94f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-0.84f, 0.74f, 1.46f), new Vector3( 0.04f, 0.22f,  0.36f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.88f, 0.22f,  0.04f), Vector3.forward, WorkStationKind.CottageTable, true, new Vector3( 0.92f, 0.78f, 1.00f), new Vector3( 0.40f, 0.22f, -0.08f), 0.22f)
                    }
                },
                ["B_CreamApartment"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Apartment",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.25f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.42f, 0.74f,  0.94f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-1.42f, 0.74f, 1.46f), new Vector3(-0.62f, 0.22f,  0.24f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.42f, 0.74f,  0.94f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3( 1.42f, 0.74f, 1.46f), new Vector3( 0.62f, 0.22f,  0.24f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.22f,  0.12f), Vector3.forward, WorkStationKind.CottageTable, true, new Vector3( 0.00f, 0.64f, 0.96f), new Vector3( 0.00f, 0.22f, -0.08f), 0.22f)
                    }
                },
                ["B_GardenVilla"] = new BuildingInteriorProfile
                {
                    InteriorKey = "GardenVilla",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.35f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.40f, 0.74f,  1.28f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-1.40f, 0.74f, 1.80f), new Vector3(-0.68f, 0.22f,  0.20f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.40f, 0.74f,  1.28f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3( 1.40f, 0.74f, 1.80f), new Vector3( 0.68f, 0.22f,  0.20f), 0.22f),
                        new LocalSlotDef(new Vector3(-0.92f, 0.22f, -0.22f), new Vector3(0.60f, 0f, 0.80f), WorkStationKind.CottageTable, true, new Vector3( 0.00f, 0.78f, 0.85f), new Vector3(-0.45f, 0.22f, -0.38f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.92f, 0.22f, -0.22f), new Vector3(-0.60f, 0f, 0.80f), WorkStationKind.CottageTable, true, new Vector3( 0.00f, 0.78f, 0.85f), new Vector3( 0.45f, 0.22f, -0.38f), 0.22f)
                    }
                },
                ["B_TownPlaza"] = new BuildingInteriorProfile
                {
                    InteriorKey = "TownPlaza",
                    HasVisibleInterior = true,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 0.00f, 0.08f, -3.02f), Vector3.forward, WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.25f, -2.05f), new Vector3( 0.00f, 0.08f, -3.35f), 0.08f),
                        new LocalSlotDef(new Vector3(-1.12f, 0.08f, -2.92f), new Vector3(0.55f, 0f, 0.83f), WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.25f, -2.05f), new Vector3(-0.80f, 0.08f, -3.35f), 0.08f),
                        new LocalSlotDef(new Vector3( 1.12f, 0.08f, -2.92f), new Vector3(-0.55f, 0f, 0.83f), WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.25f, -2.05f), new Vector3( 0.80f, 0.08f, -3.35f), 0.08f)
                    }
                },
                ["B_TuanziWarehouse"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Warehouse",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 0.82f, 0.22f,  0.36f), Vector3.forward, WorkStationKind.WarehouseCrates, true, new Vector3( 0.84f, 0.90f, 1.32f), new Vector3( 0.35f, 0.22f, -0.05f), 0.22f),
                        new LocalSlotDef(new Vector3(-0.68f, 0.22f,  0.32f), Vector3.forward, WorkStationKind.WarehouseCrates, true, new Vector3(-0.68f, 0.80f, 1.42f), new Vector3(-0.30f, 0.22f, -0.05f), 0.22f)
                    }
                },
                ["B_ClawArcade"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Arcade",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.32f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.32f, 0.22f,  0.48f), Vector3.forward, WorkStationKind.ArcadeCabinet, true, new Vector3(-1.34f, 1.22f, 1.56f), new Vector3(-0.75f, 0.22f, -0.30f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.32f, 0.22f,  0.48f), Vector3.forward, WorkStationKind.ArcadeCabinet, true, new Vector3( 1.34f, 1.22f, 1.56f), new Vector3( 0.75f, 0.22f, -0.30f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.22f,  0.48f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 0.00f, 0.90f, 1.48f), new Vector3( 0.00f, 0.22f, -0.30f), 0.22f)
                    }
                },
                ["B_OnsenBathhouse"] = new BuildingInteriorProfile
                {
                    InteriorKey = null,
                    HasVisibleInterior = false,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = Array.Empty<LocalSlotDef>()
                },
                ["B_DreamFerrisWheel"] = new BuildingInteriorProfile
                {
                    InteriorKey = null,
                    HasVisibleInterior = false,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = Array.Empty<LocalSlotDef>()
                }
            };
        }
    }
}

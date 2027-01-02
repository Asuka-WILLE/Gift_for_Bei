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
            public bool HasFrontDoor;
            public Vector3 DoorLocalPos;
            public float DoorWidth;
            public float DoorHeight;
            public float DoorCutDepth;
            public bool DoorArched;
            public bool DoorHingeRight;
            public float DoorOpenAngleDeg;
            public float DoorFoyerDepth = 0.68f;
            public bool HasCustomInnerWait;
            public Vector3 DoorInnerWaitLocal;
            public LocalSlotDef[] Slots;
        }

        private struct CachedExteriorRenderer
        {
            public Renderer Renderer;
            public Material[] OriginalMaterials;
            public Material[] CutawayMaterials;
            public bool HadPropertyBlock;
            public MaterialPropertyBlock OriginalPropertyBlock;
        }

        private struct DisplayVisualState : IEquatable<DisplayVisualState>
        {
            public bool Initialized;
            public bool FpActive;
            public bool FpInside;
            public bool FpNearDoor;
            public bool DoorHoleEnabled;
            public bool DoorVisible;
            public bool ShowInterior;
            public bool DoorLeafColliderEnabled;
            public bool UsingCutawayMaterials;

            public bool Equals(DisplayVisualState other)
            {
                return Initialized == other.Initialized &&
                       FpActive == other.FpActive &&
                       FpInside == other.FpInside &&
                       FpNearDoor == other.FpNearDoor &&
                       DoorHoleEnabled == other.DoorHoleEnabled &&
                       DoorVisible == other.DoorVisible &&
                       ShowInterior == other.ShowInterior &&
                       DoorLeafColliderEnabled == other.DoorLeafColliderEnabled &&
                       UsingCutawayMaterials == other.UsingCutawayMaterials;
            }
        }

        private static readonly int PropCutawayAmount = Shader.PropertyToID("_CutawayAmount");
        private static readonly int PropCutawayCenterWS = Shader.PropertyToID("_CutawayCenterWS");
        private static readonly int PropCutawayForwardWS = Shader.PropertyToID("_CutawayForwardWS");
        private static readonly int PropCutawayRightWS = Shader.PropertyToID("_CutawayRightWS");
        private static readonly int PropCutawayParams = Shader.PropertyToID("_CutawayParams");
        private static readonly int PropInteriorFloorY = Shader.PropertyToID("_InteriorFloorY");
        private static readonly int PropInteriorMidCapCutY = Shader.PropertyToID("_InteriorMidCapCutY");
        private static readonly int PropDoorCutoutPos = Shader.PropertyToID("_DoorCutoutPos");
        private static readonly int PropDoorCutoutSize = Shader.PropertyToID("_DoorCutoutSize");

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
        public const float FirstPersonIndoorRevealRadius = 4.2f;
        public const float FirstPersonMaxEyeHeightY = 3.5f;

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
        private readonly HashSet<object> _doorRequesters = new HashSet<object>();
        private object _doorPassageHolder;
        private int _explicitWorkerCount;
        private int _interiorLayoutVersion = 1;
        private bool _inspectCutaway;
        private float _cutawayAmount;
        private float _targetCutaway;
        private float _doorOpenAmount;
        private float _targetDoorOpen;
        private GameObject _spawnedDoorGo;
        private GameObject _spawnedDoorPrefab;
        private GameObject _doorFrameVisualGo;
        private GameObject _doorLeafVisualGo;
        private Transform _doorHingePivot;
        private Transform _doorHandleAnchor;
        private Transform _camProxyRoot;
        private Transform _doorLeafProxy;
        private DisplayVisualState _lastDisplayState;
        private Vector3 _lastAppliedCenter;
        private Quaternion _lastAppliedRotation = Quaternion.identity;

        private const float CutawayTransitionSpeed = 3.25f;
        private const float DoorTransitionSpeed = 2.65f;
        private const float FirstPersonDoorRevealDistance = 4.5f;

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
                EventBus.Unsubscribe<CameraFirstPersonChangedEvent>(OnFirstPersonModeChanged);
                s_renderHookRegistered = false;
            }
        }

        private static void EnsureRenderHook()
        {
            // EventBus.Subscribe is idempotent, so re-subscribing here survives EventBus.ClearAll() between test scenes.
            EventBus.Subscribe<CameraFirstPersonChangedEvent>(OnFirstPersonModeChanged);
            if (s_renderHookRegistered) return;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            s_renderHookRegistered = true;
        }

        private static void OnFirstPersonModeChanged(CameraFirstPersonChangedEvent evt)
        {
            var cam = Camera.main;
            for (int i = s_activeViews.Count - 1; i >= 0; i--)
            {
                var v = s_activeViews[i];
                if (v == null)
                {
                    s_activeViews.RemoveAt(i);
                    continue;
                }
                if (v._profile == null || !v._profile.UsesCutawayShell) continue;
                if (evt.Active)
                {
                    v.ForceZeroCutawayForFirstPerson(cam);
                }
                else
                {
                    v.OnFirstPersonModeExited(cam);
                }
            }
        }

        private void ForceZeroCutawayForFirstPerson(Camera referenceCamera)
        {
            if (_profile == null || !_profile.UsesCutawayShell) return;
            // P0-01: Entering First-Person immediately zeros cutaway on frame 0 (no 0.31s ghost decay, overrides _inspectCutaway).
            _targetCutaway = 0f;
            _cutawayAmount = 0f;
            ApplyCutawayVisuals(force: true, referenceCamera);
        }

        private void OnFirstPersonModeExited(Camera referenceCamera)
        {
            if (_profile == null || !_profile.UsesCutawayShell) return;
            RecomputeTargetCutaway(referenceCamera);
            if (!Application.isPlaying)
            {
                _cutawayAmount = _targetCutaway;
            }
            ApplyCutawayVisuals(force: true, referenceCamera);
        }

        private static void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam == null) return;
            if (cam.cameraType != CameraType.Game && cam != Camera.main) return;

            if (Application.isPlaying)
            {
                // P0-01 & P0-02: Guarantee frame-0 zero cutaway & synced FP display state before the very first rendered frame
                // even if First-Person was entered or target switched during LateUpdate after Update() ran.
                bool fpActiveNow = FirstPersonViewContext.IsFirstPersonActive;
                for (int i = s_activeViews.Count - 1; i >= 0; i--)
                {
                    var v = s_activeViews[i];
                    if (v == null)
                    {
                        s_activeViews.RemoveAt(i);
                        continue;
                    }
                    if (v._profile == null || !v._profile.UsesCutawayShell) continue;
                    if (fpActiveNow)
                    {
                        var desired = v.ComputeDesiredDisplayState(cam);
                        if (v._cutawayAmount > 0.0001f || v._targetCutaway > 0.0001f || !v._lastDisplayState.Initialized || !v._lastDisplayState.Equals(desired))
                        {
                            v.ForceZeroCutawayForFirstPerson(cam);
                        }
                    }
                    else if (v._lastDisplayState.Initialized && v._lastDisplayState.FpActive)
                    {
                        v.OnFirstPersonModeExited(cam);
                    }
                }
                return;
            }

            // In EditMode (e.g. BatchMode automated showcase captures), immediately sync every active
            // cutaway/door/FP view against the exact camera being rendered.
            for (int i = s_activeViews.Count - 1; i >= 0; i--)
            {
                var v = s_activeViews[i];
                if (v == null)
                {
                    s_activeViews.RemoveAt(i);
                    continue;
                }
                if (v._profile == null || !v._profile.UsesCutawayShell) continue;
                var desired = v.ComputeDesiredDisplayState(cam);
                bool stateChanged = !v._lastDisplayState.Initialized || !v._lastDisplayState.Equals(desired);
                if (stateChanged ||
                    v.WorkerInsideCount > 0 || v.BlocksFollowView() || v._inspectCutaway || v._cutawayAmount > 0.001f ||
                    v._doorOpenAmount > 0.001f || v._doorRequesters.Count > 0 ||
                    desired.FpInside || desired.FpNearDoor)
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
                if (HasAnimatedDoor)
                {
                    _targetDoorOpen = _doorRequesters.Count > 0 ? 1f : 0f;
                    ApplyDoorVisual();
                }
                ApplyCutawayVisuals(force: true, referenceCamera);
            }
        }

        private bool IsFirstPersonCameraInsideBuilding(Camera cam)
        {
            if (cam == null || _profile == null || !_profile.UsesCutawayShell) return false;
            if (!FirstPersonViewContext.IsFirstPersonActive) return false;
            Vector3 camPos = cam.transform.position;
            if (camPos.y > FirstPersonMaxEyeHeightY) return false;

            float halfW = 2.5f;
            float halfD = 2.5f;
            float buildH = 4.5f;
            if (_owner != null && _owner.Definition != null)
            {
                halfW = _owner.Definition.primaryFootprint.x * GridConstants.PrimaryCellSize * 0.5f;
                halfD = _owner.Definition.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f;
                buildH = Mathf.Max(2.8f, _owner.Definition.visualHeightEstimate);
            }

            Vector3 localPos = transform.InverseTransformPoint(camPos);
            return Mathf.Abs(localPos.x) <= halfW + 0.30f &&
                   Mathf.Abs(localPos.z) <= halfD + 0.30f &&
                   localPos.y >= -0.25f &&
                   localPos.y <= buildH + 0.25f;
        }

        private bool IsFirstPersonCameraNearClosedDoor(Camera cam)
        {
            if (cam == null || !HasAnimatedDoor) return false;
            if (!FirstPersonViewContext.IsFirstPersonActive) return false;
            Vector3 camPos = cam.transform.position;
            if (camPos.y > FirstPersonMaxEyeHeightY) return false;
            Vector3 doorWorld = DoorThresholdWorldPosition;
            float sqrDist = (new Vector2(camPos.x - doorWorld.x, camPos.z - doorWorld.z)).sqrMagnitude;
            return sqrDist <= FirstPersonDoorRevealDistance * FirstPersonDoorRevealDistance;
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
        public bool HasAnimatedDoor => _profile != null && _profile.HasFrontDoor && _profile.UsesCutawayShell;
        public bool DoorHingeOnRight => _profile != null && _profile.DoorHingeRight;
        public bool DoorSwingsOutward => _profile != null && _profile.HasFrontDoor && _profile.DoorOpenAngleDeg > 1f;
        public float DoorFloorHeightY => transform.position.y + GetLocalInteriorFloorY();
        public bool IsDoorClearForPassage => !HasAnimatedDoor || _doorOpenAmount >= 0.94f;
        public int InteriorLayoutVersion => _interiorLayoutVersion;
        public float DoorOpenFraction => _doorOpenAmount;
        public float CurrentCutawayAmount => _cutawayAmount;
        public int WorkerInsideCount => Mathf.Max(_workersInside.Count, _explicitWorkerCount);

        private float GetLocalInteriorFloorY()
        {
            if (_profile != null && _profile.Slots != null && _profile.Slots.Length > 0)
            {
                for (int i = 0; i < _profile.Slots.Length; i++)
                {
                    if (_profile.Slots[i].IsIndoor) return _profile.Slots[i].FloorHeightY;
                }
                return _profile.Slots[0].FloorHeightY;
            }
            if (_profile != null && _profile.HasFrontDoor)
            {
                return Mathf.Max(0.20f, _profile.DoorLocalPos.y + 0.04f);
            }
            return 0.22f;
        }

        private void GetDoorAssemblyScale(out float scaleX, out float scaleY)
        {
            if (_profile != null && _profile.HasFrontDoor)
            {
                scaleX = Mathf.Clamp(_profile.DoorWidth / 0.92f, 0.85f, 1.45f);
                scaleY = Mathf.Clamp(_profile.DoorHeight / 1.38f, 0.85f, 1.35f);
            }
            else
            {
                scaleX = 1f;
                scaleY = 1f;
            }
        }

        public Vector3 DoorInnerFoyerWorldPosition
        {
            get
            {
                float floorY = GetLocalInteriorFloorY();
                if (_profile != null && _profile.HasFrontDoor)
                {
                    // Walk straight past the door jamb before turning left/right to workstations (P0-05 / P0-10)
                    float foyerDepth = _profile.DoorFoyerDepth > 0.1f ? _profile.DoorFoyerDepth : 0.68f;
                    return transform.TransformPoint(new Vector3(_profile.DoorLocalPos.x, floorY, _profile.DoorLocalPos.z + foyerDepth));
                }
                Vector3 fallback = DoorThresholdWorldPosition + transform.forward * 0.65f;
                fallback.y = transform.position.y + floorY;
                return fallback;
            }
        }

        public Vector3 DoorInnerWaitWorldPosition
        {
            get
            {
                if (_profile == null || !_profile.HasFrontDoor || DoorSwingsOutward)
                {
                    return DoorInnerFoyerWorldPosition;
                }
                float floorY = GetLocalInteriorFloorY();
                if (_profile.HasCustomInnerWait)
                {
                    Vector3 p = _profile.DoorInnerWaitLocal;
                    p.y = floorY;
                    return transform.TransformPoint(p);
                }
                // Automatic safe inward-door exit wait strictly outside R_leaf + 0.34m from hinge on the latch side
                GetDoorAssemblyScale(out float scaleX, out _);
                float rLeaf = 0.80f * scaleX;
                float latchDir = _profile.DoorHingeRight ? -1f : 1f;
                float safeDepth = rLeaf + 0.34f;
                Vector3 fallbackLocal = new Vector3(_profile.DoorLocalPos.x + latchDir * (0.12f * scaleX), floorY, _profile.DoorLocalPos.z + safeDepth);
                return transform.TransformPoint(fallbackLocal);
            }
        }

        public Vector3 DoorThresholdSurfaceWorldPosition
        {
            get
            {
                if (_profile != null && _profile.HasFrontDoor)
                {
                    GetDoorAssemblyScale(out _, out float scaleY);
                    // Matches Pack4 BuildHingedDoorAssembly stone threshold sill top (y=+0.036m in door local space).
                    float sillTopY = Mathf.Max(0f, _profile.DoorLocalPos.y + 0.036f * scaleY);
                    return transform.TransformPoint(new Vector3(_profile.DoorLocalPos.x, sillTopY, _profile.DoorLocalPos.z));
                }
                Vector3 flat = DoorThresholdWorldPosition;
                flat.y = DoorFloorHeightY;
                return flat;
            }
        }

        public Vector3 DoorOuterStepStandWorldPosition
        {
            get
            {
                if (_profile != null && _profile.HasFrontDoor)
                {
                    GetDoorAssemblyScale(out float scaleX, out float scaleY);
                    // Both Pack4 landing variants share the same top height in door-local space.
                    float stepLocalY = Mathf.Max(0f, _profile.DoorLocalPos.y - 0.040f * scaleY);
                    if (DoorSwingsOutward)
                    {
                        // P0-05 / P0-B / R4: Strictly outside 0..85 deg outward sweep (dist from hinge = sqrt(0.90^2+0.56^2)=1.060*scaleX -> >=0.292*scaleX clear of sampled leaf)
                        // AND seated 100% on Pack4's widened upper stone landing deck (0.632*scaleX inside X edge, 0.332*scaleX inside Z edge).
                        // Latch offset 0.50*scaleX also keeps the straight AI OuterStepStand->Threshold capsule (r=0.20m) clear of CamProxy_DoorJamb_R by >=0.233m.
                        float latchDir = _profile.DoorHingeRight ? -1f : 1f;
                        float standX = _profile.DoorLocalPos.x + latchDir * (0.50f * scaleX);
                        float standZ = _profile.DoorLocalPos.z - 0.56f * scaleX;
                        return transform.TransformPoint(new Vector3(standX, stepLocalY, standZ));
                    }
                    else
                    {
                        // The compact landing's flat deck extends to z = -0.572 in door-local space.
                        float standZ = _profile.DoorLocalPos.z - 0.38f * scaleX;
                        return transform.TransformPoint(new Vector3(_profile.DoorLocalPos.x, stepLocalY, standZ));
                    }
                }
                Vector3 outer = DoorOuterStandWorldPosition;
                outer.y = transform.position.y;
                return outer;
            }
        }

        public Vector3 DoorOuterYieldWorldPosition
        {
            get
            {
                if (_profile != null && _profile.HasFrontDoor && DoorSwingsOutward)
                {
                    GetDoorAssemblyScale(out float scaleX, out float scaleY);
                    float stepLocalY = Mathf.Max(0f, _profile.DoorLocalPos.y - 0.040f * scaleY);
                    // P0-B: Full latch-side yield stand strictly inside Pack4 flat plateau (|x|=0.88 <= 0.952, z=-0.66 >= -0.712 -> >=0.23m foot margin!)
                    // and dist from hinge = sqrt(1.28^2 + 0.66^2)*scaleX = 1.440*scaleX -> 0.640*scaleX clear of outward door leaf!
                    float latchDir = _profile.DoorHingeRight ? -1f : 1f;
                    float yieldX = _profile.DoorLocalPos.x + latchDir * (0.88f * scaleX);
                    float yieldZ = _profile.DoorLocalPos.z - 0.66f * scaleX;
                    return transform.TransformPoint(new Vector3(yieldX, stepLocalY, yieldZ));
                }
                return DoorOuterStepStandWorldPosition;
            }
        }

        public Vector3 DoorHandleWorldPosition
        {
            get
            {
                if (_doorHandleAnchor != null && _spawnedDoorGo != null && _spawnedDoorGo.activeInHierarchy)
                {
                    return _doorHandleAnchor.position;
                }
                if (_profile != null)
                {
                    GetDoorAssemblyScale(out float scaleX, out float scaleY);
                    float hx = (_profile.DoorHingeRight ? -0.30f : 0.30f) * scaleX;
                    return transform.TransformPoint(_profile.DoorLocalPos + new Vector3(hx, 0.63f * scaleY, -0.09f * scaleX));
                }
                return DoorThresholdWorldPosition + Vector3.up * 0.63f;
            }
        }

        public bool TryAcquireDoorPassage(object requester)
        {
            if (requester == null) return false;
            PruneDeadDoorPassageHolder();
            if (_doorPassageHolder == null || ReferenceEquals(_doorPassageHolder, requester))
            {
                _doorPassageHolder = requester;
                return true;
            }
            return false;
        }

        public void ReleaseDoorPassage(object requester)
        {
            if (requester == null) return;
            if (ReferenceEquals(_doorPassageHolder, requester))
            {
                _doorPassageHolder = null;
            }
        }

        private void PruneDeadDoorPassageHolder()
        {
            if (_doorPassageHolder is UnityEngine.Object uo && uo == null)
            {
                _doorPassageHolder = null;
            }
        }

        public Vector3 DoorThresholdWorldPosition
        {
            get
            {
                if (_profile != null && _profile.HasFrontDoor)
                {
                    Vector3 p = transform.TransformPoint(new Vector3(_profile.DoorLocalPos.x, 0f, _profile.DoorLocalPos.z));
                    p.y = 0f;
                    return p;
                }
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

        public Vector3 DoorOuterStandWorldPosition
        {
            get
            {
                if (_profile != null && _profile.HasFrontDoor)
                {
                    float halfD = 3.0f;
                    if (_owner != null && _owner.Definition != null)
                    {
                        halfD = _owner.Definition.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f;
                    }
                    float outerZ = Mathf.Min(_profile.DoorLocalPos.z - 0.90f, -halfD - 0.50f);
                    Vector3 p = transform.TransformPoint(new Vector3(_profile.DoorLocalPos.x, 0f, outerZ));
                    p.y = 0f;
                    return p;
                }
                if (_owner != null)
                {
                    return _owner.EntranceWorldPosition;
                }
                return DoorThresholdWorldPosition - transform.forward * 0.88f;
            }
        }

        public void RequestDoorOpen(object requester)
        {
            if (requester == null || !HasAnimatedDoor) return;
            if (_doorRequesters.Add(requester))
            {
                // P0-C: Unified PlayMode/EditMode door timeline — never instant-snap _doorOpenAmount = 1f in EditMode;
                // both Update() (PlayMode) and StepDoorAnimation(dt) (EditMode) advance at DoorTransitionSpeed (2.65/s).
                _targetDoorOpen = 1f;
                EnsureDoorAssemblySpawned();
                ApplyCutawayVisuals(force: true);
            }
        }

        public void ReleaseDoorOpen(object requester)
        {
            if (requester == null) return;
            if (_doorRequesters.Remove(requester))
            {
                _targetDoorOpen = _doorRequesters.Count > 0 ? 1f : 0f;
                ApplyCutawayVisuals(force: true);
            }
        }

        public void SnapDoorState(float openFraction)
        {
            _targetDoorOpen = Mathf.Clamp01(openFraction);
            _doorOpenAmount = _targetDoorOpen;
            if (!HasAnimatedDoor) return;
            EnsureDoorAssemblySpawned();
            ApplyDoorVisual();
            ApplyCutawayVisuals(force: true);
        }

        /// <summary>
        /// Deterministically steps the door swing animation by <paramref name="dt"/> seconds toward its current target
        /// (supports synchronized EditMode/PlayMode door timelines for P0-04).
        /// </summary>
        public void StepDoorAnimation(float dt)
        {
            if (!HasAnimatedDoor || dt <= 0f) return;
            PruneDeadDoorRequesters();
            _targetDoorOpen = _doorRequesters.Count > 0 ? 1f : 0f;
            if (!Mathf.Approximately(_doorOpenAmount, _targetDoorOpen))
            {
                _doorOpenAmount = Mathf.MoveTowards(_doorOpenAmount, _targetDoorOpen, DoorTransitionSpeed * dt);
                EnsureDoorAssemblySpawned();
                ApplyDoorVisual();
                ApplyCutawayVisuals(force: true);
            }
        }

        public void Initialize(PlacedBuildingInstance owner)
        {
            _owner = owner;
            string buildingId = owner != null && owner.Definition != null ? owner.Definition.buildingId : string.Empty;
            _profile = ResolveProfile(FestivalCatalog.FamilyOf(buildingId));
            _interiorLayoutVersion++;

            int slotCount = _profile != null && _profile.Slots != null ? _profile.Slots.Length : 0;
            if (_slotOccupants == null || _slotOccupants.Length != slotCount)
            {
                _slotOccupants = slotCount > 0 ? new object[slotCount] : Array.Empty<object>();
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            EnsureRenderHook();
            if (!s_activeViews.Contains(this)) s_activeViews.Add(this);
            EnsureInteriorRoot();
            EnsureCameraCollisionProxies();
            RefreshOpenAirVisibility();
        }

        public void BindExteriorModel(GameObject activeModelGo)
        {
            RestoreOriginalMaterials();
            _exteriorRenderers.Clear();
            _isUsingCutawayMaterials = false;
            _interiorLayoutVersion++;

            if (activeModelGo == null || _profile == null || !_profile.UsesCutawayShell)
            {
                RefreshOpenAirVisibility();
                EnsureCameraCollisionProxies();
                return;
            }

            GetCutawayMaterials(out var cutLit, out var cutGlow);
            var renderers = activeModelGo.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || (IsTieredBakery && r.GetComponentInParent<BakeryRabbits>() != null)) continue;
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

                bool hasMpb = r.HasPropertyBlock();
                MaterialPropertyBlock origMpb = null;
                if (hasMpb)
                {
                    origMpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(origMpb);
                }

                _exteriorRenderers.Add(new CachedExteriorRenderer
                {
                    Renderer = r,
                    OriginalMaterials = orig,
                    CutawayMaterials = cut,
                    HadPropertyBlock = hasMpb,
                    OriginalPropertyBlock = origMpb
                });
            }

            EnsureCameraCollisionProxies();
            EnsureDoorAssemblySpawned();
            ApplyDoorVisual();

            // Re-apply cutaway immediately if already open (e.g., level upgrade or variant switch while working)
            if (_cutawayAmount > 0.001f || _doorOpenAmount > 0.001f || FirstPersonViewContext.IsFirstPersonActive)
            {
                ApplyCutawayVisuals(force: true);
            }
            else
            {
                RefreshOpenAirVisibility();
                ApplyCutawayVisuals(force: true);
            }
        }

        public void OnBuildingHiddenOrUnderConstruction()
        {
            ClearAllOccupancy();
            _inspectCutaway = false;
            _targetCutaway = 0f;
            _cutawayAmount = 0f;
            _targetDoorOpen = 0f;
            _doorOpenAmount = 0f;
            _lastDisplayState = default;
            RestoreOriginalMaterials();
            if (_interiorRoot != null) _interiorRoot.gameObject.SetActive(false);
            if (_spawnedDoorGo != null) _spawnedDoorGo.SetActive(false);
            if (_camProxyRoot != null) _camProxyRoot.gameObject.SetActive(false);
            if (_doorLeafProxy != null)
            {
                var leafCol = _doorLeafProxy.GetComponent<Collider>();
                if (leafCol != null) leafCol.enabled = false;
            }
        }

        public void OnBuildingPlacementUpdated()
        {
            _interiorLayoutVersion++;
            EnsureCameraCollisionProxies();
            if (_cutawayAmount > 0.001f || _doorOpenAmount > 0.001f)
            {
                ApplyCutawayVisuals(force: true);
            }
        }

        public bool HasVacantBed
        {
            get
            {
                if (!IsBuildingOperable() || _profile?.Slots == null || !_profile.HasVisibleInterior) return false;
                PruneDeadOccupants();
                for (int i=0; i<_slotOccupants.Length; i++)
                    if (_slotOccupants[i]==null && _profile.Slots[i].Kind==WorkStationKind.CottageBed) return true;
                return false;
            }
        }

        public bool TryReserveWorkStation(object worker, out WorkStationSlot slot, bool visitor = false)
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

            // Keep diners out of kitchens and sleepers off tables. Occupancy is shared
            // with staff, so guests never overlap a working clerk or an existing sleeper.
            if (visitor)
            {
                for (int i = 0; i < _slotOccupants.Length; i++)
                {
                    var def = _profile.Slots[i];
                    if (_slotOccupants[i] != null || !def.IsIndoor) continue;
                    if (def.Kind != WorkStationKind.CottageBed && def.Kind != WorkStationKind.ShopCounter &&
                        def.Kind != WorkStationKind.BakeryCounter) continue;
                    _slotOccupants[i] = worker;
                    slot = BuildWorldSlot(i, def);
                    return true;
                }
                return false;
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
            EnsureRenderHook();
            if (!s_activeViews.Contains(this)) s_activeViews.Add(this);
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
            _doorRequesters.Clear();
            _doorPassageHolder = null;
            _explicitWorkerCount = 0;
        }

        private void OnDisable()
        {
            s_activeViews.Remove(this);
            ClearAllOccupancy();
            _inspectCutaway = false;
            _targetCutaway = 0f;
            _cutawayAmount = 0f;
            _targetDoorOpen = 0f;
            _doorOpenAmount = 0f;
            _lastDisplayState = default;
            ApplyDoorVisual();
            RestoreOriginalMaterials();
            if (_spawnedDoorGo != null) _spawnedDoorGo.SetActive(false);
            if (_camProxyRoot != null) _camProxyRoot.gameObject.SetActive(false);
            if (_doorLeafProxy != null)
            {
                var leafCol = _doorLeafProxy.GetComponent<Collider>();
                if (leafCol != null) leafCol.enabled = false;
            }
        }

        // Pack1 bakery shells omit the decorative door. Keep the actual entrance and sill
        // present at all distances, independently of the expensive interior stage.
        private bool PermanentEntrance => _profile?.InteriorKey == "Bakery" || IsTieredShop || HasCottageRoom || HasAtelier || HasFlat || HasCanteen || HasLab || HasFactory || HasArcade || HasDepot || HasSweets || HasVilla;

        private DisplayVisualState ComputeDesiredDisplayState(Camera cam)
        {
            bool operable = IsBuildingOperable();
            // P0-01: First-Person view ALWAYS has highest priority over _inspectCutaway.
            bool fpActive = FirstPersonViewContext.IsFirstPersonActive;
            bool fpInside = operable && fpActive && IsFirstPersonCameraInsideBuilding(cam);
            bool fpNearDoor = operable && fpActive && HasAnimatedDoor && IsFirstPersonCameraNearClosedDoor(cam);
            bool doorOpen = operable && HasAnimatedDoor && (_doorOpenAmount > 0.001f || _doorRequesters.Count > 0);
            bool doorHoleEnabled = operable && HasAnimatedDoor && (PermanentEntrance || doorOpen || fpInside || fpNearDoor);
            bool doorVisible = doorHoleEnabled;
            bool showInterior = operable && (_cutawayAmount > 0.001f || doorOpen || fpInside);
            // P0-02: Closed-door physical collider lifecycle is decoupled from cutaway material state.
            bool doorLeafColliderEnabled = operable && HasAnimatedDoor;
            bool usingCutawayMaterials = operable && (_cutawayAmount > 0.001f || doorHoleEnabled || fpInside);

            return new DisplayVisualState
            {
                Initialized = true,
                FpActive = fpActive,
                FpInside = fpInside,
                FpNearDoor = fpNearDoor,
                DoorHoleEnabled = doorHoleEnabled,
                DoorVisible = doorVisible,
                ShowInterior = showInterior,
                DoorLeafColliderEnabled = doorLeafColliderEnabled,
                UsingCutawayMaterials = usingCutawayMaterials
            };
        }

        private void Update()
        {
            if (_profile == null || !_profile.UsesCutawayShell) return;

            var mainCam = Camera.main;
            // P0-01: First-Person view unconditionally overrides _inspectCutaway with highest priority.
            bool fpActive = FirstPersonViewContext.IsFirstPersonActive;
            bool operable = IsBuildingOperable();

            if (operable)
            {
                if (fpActive)
                {
                    // P0-01: Entering/staying in First-Person immediately zeros cutaway on frame 0 (no 0.31s MoveTowards ghost decay).
                    _targetCutaway = 0f;
                    _cutawayAmount = 0f;
                }
                else
                {
                    bool openByWorker = (WorkerInsideCount > 0 && IsCameraWithinAutoCutawayRange(mainCam)) || BlocksFollowView();
                    float desiredCut = (_inspectCutaway || openByWorker) ? 1f : 0f;
                    if (!Mathf.Approximately(_targetCutaway, desiredCut))
                    {
                        _targetCutaway = desiredCut;
                    }
                }
            }
            else
            {
                _targetCutaway = 0f;
            }

            if (HasAnimatedDoor && operable)
            {
                PruneDeadDoorRequesters();
                float desiredDoor = _doorRequesters.Count > 0 ? 1f : 0f;
                if (!Mathf.Approximately(_targetDoorOpen, desiredDoor))
                {
                    _targetDoorOpen = desiredDoor;
                }
            }

            float rawDt = Time.deltaTime > 0f ? Time.deltaTime : 0.016f;
            bool isPaused = Application.isPlaying &&
                            (Time.timeScale <= 0.0001f || FirstPersonViewContext.ActiveSimulationTimeScale <= 0.0001f);
            float simSpeed = Application.isPlaying ? Mathf.Clamp(FirstPersonViewContext.ActiveSimulationTimeScale, 0f, 5f) : 1f;
            float doorDt = isPaused ? 0f : rawDt * Mathf.Max(0.5f, simSpeed);
            float cutDt = Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : rawDt;

            bool needsStep = !fpActive && !Mathf.Approximately(_cutawayAmount, _targetCutaway);
            bool doorNeedsStep = doorDt > 0f && !Mathf.Approximately(_doorOpenAmount, _targetDoorOpen);

            if (needsStep)
            {
                _cutawayAmount = Mathf.MoveTowards(_cutawayAmount, _targetCutaway, CutawayTransitionSpeed * cutDt);
            }
            if (doorNeedsStep)
            {
                _doorOpenAmount = Mathf.MoveTowards(_doorOpenAmount, _targetDoorOpen, DoorTransitionSpeed * doorDt);
                ApplyDoorVisual();
            }

            // P0-02: Compare full display state tuple so ANY transition (outside->inside, switching FP target,
            // leaving 4.5m range, exiting FP, toggling door/interior/collider) triggers an immediate visual sync.
            var desiredState = ComputeDesiredDisplayState(mainCam);
            bool stateChanged = !_lastDisplayState.Initialized || !_lastDisplayState.Equals(desiredState);
            bool transformChanged = (desiredState.UsingCutawayMaterials || _doorOpenAmount > 0.001f) &&
                ((transform.position - _lastAppliedCenter).sqrMagnitude > 0.0001f ||
                 Quaternion.Angle(transform.rotation, _lastAppliedRotation) > 0.1f);

            if (!needsStep && !doorNeedsStep && !transformChanged && !stateChanged) return;

            ApplyCutawayVisuals(force: transformChanged || doorNeedsStep || stateChanged, mainCam);
        }

        private bool BlocksFollowView()
        {
            Vector4 target = Shader.GetGlobalVector("_TTFollowPoint");
            if (target.w < .5f || _owner == null || _owner.Definition == null) return false;
            Vector3 eye = Shader.GetGlobalVector("_TTFollowEye");
            Vector3 delta = (Vector3)target - eye;
            var size = _owner.Definition.primaryFootprint;
            var bounds = new Bounds(new Vector3(0,3,0),new Vector3(size.x*2+1,7,size.y*2+1));
            var ray = new Ray(transform.InverseTransformPoint(eye),transform.InverseTransformDirection(delta));
            return bounds.IntersectRay(ray,out var d) && d <= delta.magnitude;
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
                // P0-01: First-Person view ALWAYS takes highest priority over _inspectCutaway.
                bool fpActive = FirstPersonViewContext.IsFirstPersonActive;
                if (fpActive)
                {
                    _targetCutaway = 0f;
                    _cutawayAmount = 0f;
                }
                else
                {
                    bool openByWorker = (WorkerInsideCount > 0 && IsCameraWithinAutoCutawayRange(referenceCamera)) || BlocksFollowView();
                    _targetCutaway = (_inspectCutaway || openByWorker) ? 1f : 0f;
                }
            }
            else
            {
                _targetCutaway = 0f;
                RefreshOpenAirVisibility();
                return;
            }

            if (!Application.isPlaying || FirstPersonViewContext.IsFirstPersonActive)
            {
                _cutawayAmount = _targetCutaway;
                ApplyCutawayVisuals(force: true, referenceCamera);
            }
        }

        private void ApplyCutawayVisuals(bool force, Camera referenceCamera = null)
        {
            Camera cam = referenceCamera != null ? referenceCamera : Camera.main;
            if (FirstPersonViewContext.IsFirstPersonActive)
            {
                _targetCutaway = 0f;
                _cutawayAmount = 0f;
            }

            var state = ComputeDesiredDisplayState(cam);

            // P0-02: Keep door assembly root & CamProxy_DoorLeaf collider lifecycle independent of cutaway shader state.
            if (HasAnimatedDoor && IsBuildingOperable())
            {
                EnsureDoorAssemblySpawned();
                if (_spawnedDoorGo != null && !_spawnedDoorGo.activeSelf)
                {
                    _spawnedDoorGo.SetActive(true);
                }
                if (_doorFrameVisualGo != null && _doorFrameVisualGo.activeSelf != state.DoorVisible)
                {
                    _doorFrameVisualGo.SetActive(state.DoorVisible);
                }
                if (_doorLeafVisualGo != null && _doorLeafVisualGo.activeSelf != state.DoorVisible)
                {
                    _doorLeafVisualGo.SetActive(state.DoorVisible);
                }
                if (_doorLeafProxy != null)
                {
                    var leafCol = _doorLeafProxy.GetComponent<Collider>();
                    if (leafCol != null && leafCol.enabled != state.DoorLeafColliderEnabled)
                    {
                        leafCol.enabled = state.DoorLeafColliderEnabled;
                    }
                }
            }
            else
            {
                if (_spawnedDoorGo != null && _spawnedDoorGo.activeSelf)
                {
                    _spawnedDoorGo.SetActive(false);
                }
                if (_doorLeafProxy != null)
                {
                    var leafCol = _doorLeafProxy.GetComponent<Collider>();
                    if (leafCol != null) leafCol.enabled = false;
                }
            }

            if (state.ShowInterior)
            {
                EnsureInteriorStageSpawned();
                if (_interiorRoot != null)
                {
                    if (!_interiorRoot.gameObject.activeSelf)
                    {
                        _interiorRoot.gameObject.SetActive(true);
                    }
                    float popScale = (!state.FpActive && _cutawayAmount > 0.001f)
                        ? Mathf.SmoothStep(0.86f, 1.0f, Mathf.Clamp01(_cutawayAmount * 1.4f))
                        : 1.0f;
                    _interiorRoot.localScale = new Vector3(1f, popScale, 1f);
                }
            }
            else if (_interiorRoot != null && _interiorRoot.gameObject.activeSelf)
            {
                _interiorRoot.gameObject.SetActive(false);
            }

            if (!state.UsingCutawayMaterials)
            {
                RestoreOriginalMaterials();
                _lastDisplayState = state;
                return;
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

            Vector3 backAxis = transform.forward;
            Vector3 rightAxis = transform.right;
            float minFrontCutY = _profile != null && _profile.MinFrontCutY > 0.01f ? _profile.MinFrontCutY : 0.42f;
            float interiorFloorY = DoorFloorHeightY;
            // B_WarmCanteen (y=0.87m) and B_FineCraftFactory (y=0.98m) immutable Pack2/Pack3 FBXs contain un-deleted
            // flat horizontal internal cube-stack cap quads spanning the full room hall; discard only those internal
            // horizontal mid-room baffles in shader without modifying Pack1-3 assets.
            float midCapCutY = -10f;
            if (_profile != null)
            {
                if (string.Equals(_profile.InteriorKey, "Canteen", StringComparison.Ordinal))
                    midCapCutY = _lastAppliedCenter.y + 0.87f;
                else if (string.Equals(_profile.InteriorKey, "FineCraftFactory", StringComparison.Ordinal))
                    midCapCutY = _lastAppliedCenter.y + 0.98f;
            }

            _mpb.Clear();
            for (int i = 0; i < _exteriorRenderers.Count; i++)
            {
                var item = _exteriorRenderers[i];
                var r = item.Renderer;
                if (r == null) continue;
                if (item.HadPropertyBlock && item.OriginalPropertyBlock != null)
                {
                    r.GetPropertyBlock(_mpb);
                    Color baseCol = item.OriginalPropertyBlock.GetColor("_BaseColor");
                    if (baseCol.a > 0f) _mpb.SetColor("_BaseColor", baseCol);
                }
                _mpb.SetFloat(PropCutawayAmount, _cutawayAmount);
                _mpb.SetVector(PropCutawayCenterWS, new Vector4(_lastAppliedCenter.x, _lastAppliedCenter.y, _lastAppliedCenter.z, 0f));
                _mpb.SetVector(PropCutawayForwardWS, new Vector4(backAxis.x, backAxis.y, backAxis.z, 0f));
                _mpb.SetVector(PropCutawayRightWS, new Vector4(rightAxis.x, rightAxis.y, rightAxis.z, minFrontCutY));
                _mpb.SetVector(PropCutawayParams, new Vector4(halfW, _profile.CutWallHeight, halfD, buildH));
                _mpb.SetFloat(PropInteriorFloorY, interiorFloorY);
                _mpb.SetFloat(PropInteriorMidCapCutY, midCapCutY);
                if (state.DoorHoleEnabled)
                {
                    _mpb.SetVector(PropDoorCutoutPos, new Vector4(_profile.DoorLocalPos.x, _profile.DoorLocalPos.y, _profile.DoorLocalPos.z, 1f));
                    _mpb.SetVector(PropDoorCutoutSize, new Vector4(_profile.DoorWidth * 0.5f, _profile.DoorHeight, _profile.DoorCutDepth * 0.5f, _profile.DoorArched ? 1f : 0f));
                }
                else
                {
                    _mpb.SetVector(PropDoorCutoutPos, Vector4.zero);
                    _mpb.SetVector(PropDoorCutoutSize, Vector4.zero);
                }
                r.SetPropertyBlock(_mpb);
                _mpb.Clear();
            }

            _lastDisplayState = state;
        }

        private void EnsureDoorAssemblySpawned()
        {
            if (_profile == null || !_profile.HasFrontDoor || !_profile.UsesCutawayShell)
            {
                if (_spawnedDoorGo != null) _spawnedDoorGo.SetActive(false);
                return;
            }

            var reg = GetRegistry();
            GameObject prefab = null;
            if (reg != null)
            {
                var rectangular = DoorSwingsOutward ? reg.doorOutwardAssemblyPrefab : reg.doorAssemblyPrefab;
                var arched = DoorSwingsOutward ? reg.doorArchOutwardAssemblyPrefab : reg.doorArchAssemblyPrefab;
                prefab = _profile.DoorArched && arched != null ? arched : rectangular;
            }

            if (_spawnedDoorGo != null && _spawnedDoorPrefab != prefab)
            {
                _spawnedDoorGo.SetActive(false);
                _spawnedDoorGo.name = "RetiredPack4AnimatedDoor";
                if (Application.isPlaying) Destroy(_spawnedDoorGo);
                else DestroyImmediate(_spawnedDoorGo);
                _spawnedDoorGo = null;
                _doorFrameVisualGo = null;
                _doorLeafVisualGo = null;
                _doorHingePivot = null;
                _doorHandleAnchor = null;
                _doorLeafProxy = null;
            }

            if (_spawnedDoorGo == null)
            {
                // Clean up any pre-existing serialized door child so we never spawn duplicate door assemblies on scene reload.
                var stale = transform.Find("Pack4AnimatedDoor");
                if (stale != null)
                {
                    if (Application.isPlaying) Destroy(stale.gameObject);
                    else DestroyImmediate(stale.gameObject);
                }

                if (prefab != null)
                {
                    _spawnedDoorGo = Instantiate(prefab, transform, false);
                    _spawnedDoorGo.name = "Pack4AnimatedDoor";
                    _spawnedDoorPrefab = prefab;
                    DisableChildColliders(_spawnedDoorGo);
                    var mod = _spawnedDoorGo.AddComponent<NavMeshModifier>();
                    mod.ignoreFromBuild = true;
                    mod.applyToChildren = true;

                    var frameTf = _spawnedDoorGo.transform.Find("DoorFrame");
                    _doorFrameVisualGo = frameTf != null ? frameTf.gameObject : null;
                    _doorHingePivot = _spawnedDoorGo.transform.Find("DoorHingePivot");

                    if (_doorHingePivot != null)
                    {
                        var leafTf = _doorHingePivot.Find("DoorLeaf");
                        _doorLeafVisualGo = leafTf != null ? leafTf.gameObject : null;

                        var handleGo = new GameObject("DoorHandleAnchor");
                        handleGo.transform.SetParent(_doorHingePivot, false);
                        handleGo.transform.localPosition = new Vector3(0.70f, 0.63f, -0.09f);
                        _doorHandleAnchor = handleGo.transform;

                        // Camera-collision proxy on the swinging door leaf (P0-02/P0-03), decoupled from visual mesh visibility
                        var leafColGo = new GameObject("CamProxy_DoorLeaf");
                        leafColGo.layer = 2; // Ignore Raycast (ignored by click-pick, hit by FP SphereCast!)
                        leafColGo.transform.SetParent(_doorHingePivot, false);
                        var box = leafColGo.AddComponent<BoxCollider>();
                        // Mirror the offset with the hinge, but give PhysX a positive box transform.
                        leafColGo.transform.localPosition = new Vector3(0.40f, 0.66f, 0f);
                        leafColGo.transform.localScale = _profile.DoorHingeRight ? new Vector3(-1f, 1f, 1f) : Vector3.one;
                        box.center = Vector3.zero;
                        box.size = new Vector3(0.80f, 1.32f, 0.12f);
                        _doorLeafProxy = leafColGo.transform;
                    }
                }
            }

            if (_spawnedDoorGo != null)
            {
                bool operable = IsBuildingOperable();
                _spawnedDoorGo.SetActive(operable);
                _spawnedDoorGo.transform.localPosition = _profile.DoorLocalPos;
                _spawnedDoorGo.transform.localRotation = Quaternion.identity;
                // Equal X & Z scale prevents shear distortion on child DoorHingePivot when rotating (P1-10)
                GetDoorAssemblyScale(out float scaleX, out float scaleY);
                _spawnedDoorGo.transform.localScale = new Vector3(_profile.DoorHingeRight ? -scaleX : scaleX, scaleY, scaleX);

                bool showVisual = operable && (PermanentEntrance || _doorOpenAmount > 0.001f || _doorRequesters.Count > 0 ||
                    (FirstPersonViewContext.IsFirstPersonActive && (IsFirstPersonCameraInsideBuilding(Camera.main) || IsFirstPersonCameraNearClosedDoor(Camera.main))));
                if (_doorFrameVisualGo != null) _doorFrameVisualGo.SetActive(showVisual);
                if (_doorLeafVisualGo != null) _doorLeafVisualGo.SetActive(showVisual);
                if (_doorLeafProxy != null)
                {
                    var leafCol = _doorLeafProxy.GetComponent<Collider>();
                    if (leafCol != null) leafCol.enabled = operable;
                }
            }
        }

        private void ApplyDoorVisual()
        {
            if (_spawnedDoorGo == null && HasAnimatedDoor)
            {
                EnsureDoorAssemblySpawned();
            }
            if (_doorHingePivot == null) return;
            float openDeg = (_profile != null && Mathf.Abs(_profile.DoorOpenAngleDeg) > 1f) ? _profile.DoorOpenAngleDeg : 88f;
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_doorOpenAmount));
            _doorHingePivot.localRotation = Quaternion.Euler(0f, openDeg * eased, 0f);
        }

        private void PruneDeadDoorRequesters()
        {
            if (_doorRequesters.Count == 0) return;
            List<object> dead = null;
            foreach (var r in _doorRequesters)
            {
                if (r is UnityEngine.Object uo && uo == null)
                {
                    dead ??= new List<object>();
                    dead.Add(r);
                }
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++) _doorRequesters.Remove(dead[i]);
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
                    item.Renderer.SetPropertyBlock(item.HadPropertyBlock ? item.OriginalPropertyBlock : null);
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
                // Release scenes can already contain a saved stage. Rebuild it on the
                // first fit so we don't draw it underneath the current model.
                if(_profile!=null && !string.IsNullOrEmpty(_profile.InteriorKey)){
                    var saved=existing.Find("Stage_"+_profile.InteriorKey);
                    if(saved) _spawnedStageGo=saved.gameObject;
                }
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

        private int _stageLevel,_stageVariant;
        private bool HasCanteen => _owner && _owner.BuildingId=="B_WarmCanteen" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasLab => _owner && _owner.BuildingId=="B_ResearchInstitute" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasFactory => _owner && _owner.BuildingId=="B_FineCraftFactory" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasArcade => _owner && _owner.BuildingId=="B_ClawArcade" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasDepot => _owner && (_owner.BuildingId=="B_TuanziWarehouse" || FestivalModels.WarehouseNames.ContainsKey(_owner.BuildingId)) && _owner.Definition && _owner.Definition.models!=null;
        private bool HasSweets => _owner && _owner.BuildingId=="B_BerryKitchen" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasVilla => _owner && (_owner.BuildingId=="B_GardenVilla" || FestivalModels.ManorNames.ContainsKey(_owner.BuildingId)) && _owner.Definition && _owner.Definition.models!=null;
        private bool HasFlat => _owner && (_owner.BuildingId=="B_CreamApartment" || FestivalModels.ResidenceNames.ContainsKey(_owner.BuildingId)) && _owner.Definition && _owner.Definition.models!=null;
        private bool HasAtelier => _owner && _owner.BuildingId=="B_CraftWorkshop" && _owner.Definition && _owner.Definition.models!=null;
        private bool HasCottageRoom => _owner && _owner.BuildingId=="B_MushroomCottage" && _owner.Definition && _owner.Definition.models!=null;
        private bool IsTieredBakery => IsTieredShop && _owner.BuildingId=="B_CozyBakery";
        private bool IsTieredShop => _owner!=null && FestivalModels.IsShopModel(_owner.BuildingId) &&
            _owner.Definition!=null && _owner.Definition.models!=null;

        private void EnsureInteriorStageSpawned()
        {
            if (_profile == null || string.IsNullOrEmpty(_profile.InteriorKey)) return;
            bool openWorkshop=_owner && _owner.Definition && (_owner.BuildingId=="B_TownPlaza" || _owner.BuildingId=="B_GlazeKiln" || _owner.BuildingId==MarketCatalog.Station || _owner.BuildingId==MarketCatalog.Mill || _owner.BuildingId=="B_MaterialWorkshop" || _profile.InteriorKey=="LumberCamp" || _profile.InteriorKey=="Shop") && _owner.Definition.models!=null;
            string stageKey = openWorkshop?"Open_"+_profile.InteriorKey:_profile.InteriorKey;
            bool tiered=IsTieredShop || HasCottageRoom || HasAtelier || HasFlat || HasCanteen || HasLab || HasFactory || HasArcade || HasDepot || HasSweets || HasVilla;
            bool sameFit=!tiered || (_stageLevel==_owner.CurrentLevel && _stageVariant==_owner.CurrentVariant);
            if (_spawnedStageGo != null && sameFit && string.Equals(_spawnedStageKey, stageKey, StringComparison.Ordinal))
            {
                return;
            }

            _stageLevel=tiered?_owner.CurrentLevel:0;
            _stageVariant=tiered?_owner.CurrentVariant:0;
            if (_spawnedStageGo != null)
            {
                _spawnedStageGo.SetActive(false);
                if (Application.isPlaying) Destroy(_spawnedStageGo);
                else DestroyImmediate(_spawnedStageGo);
                _spawnedStageGo = null;
            }

            EnsureInteriorRoot();
            if(openWorkshop)
            {
                // This open shed carries its own working tools, including when the roof is visible.
                _spawnedStageGo=new GameObject("Stage_"+_profile.InteriorKey);
                _spawnedStageGo.transform.SetParent(_interiorRoot,false);
                _spawnedStageKey=stageKey;
                EnsureCameraCollisionProxies();
                return;
            }
            var reg = GetRegistry();
            var prefab = reg != null ? reg.FindInteriorStagePrefab(_profile.InteriorKey) : null;
            if (prefab != null)
            {
                _spawnedStageGo = Instantiate(prefab, _interiorRoot, false);
                _spawnedStageGo.name = $"Stage_{_profile.InteriorKey}";
                // Move the churns and hay out of the diagonal walk to the left milking stall.
                _spawnedStageGo.transform.localPosition = _profile.InteriorKey=="DairyRanch" && _owner.Definition.models!=null
                    ? RanchYard.SupplyOffset : Vector3.zero;
                _spawnedStageGo.transform.localRotation = Quaternion.identity;
                _spawnedStageGo.transform.localScale = Vector3.one;
                if(HasCanteen)
                    _owner.Definition.models.FitCanteen(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasLab)
                    _owner.Definition.models.FitLab(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasFactory)
                    _owner.Definition.models.FitFactory(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasArcade)
                    _owner.Definition.models.FitArcade(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasDepot)
                    _owner.Definition.models.FitDepot(_owner.BuildingId,_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasSweets)
                    _owner.Definition.models.FitSweets(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasVilla)
                    _owner.Definition.models.FitVilla(_owner.BuildingId,_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasFlat)
                    _owner.Definition.models.FitFlat(_owner.BuildingId,_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasAtelier)
                    _owner.Definition.models.FitAtelier(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(HasCottageRoom)
                    _owner.Definition.models.FurnishCottage(_spawnedStageGo.transform,this,_owner.CurrentVariant,_owner.CurrentLevel);
                if(IsTieredShop)
                    _owner.Definition.models.FurnishPantry(_spawnedStageGo.transform,_owner.BuildingId,_owner.CurrentVariant,_owner.CurrentLevel);
                if(!HasSweets && !HasCanteen && (!IsTieredBakery || _owner.CurrentLevel>=3) && !(IsTieredShop && _profile.InteriorKey=="MilkTea"))
                    LeisureModels.FoodCounter(_spawnedStageGo.transform, _profile.InteriorKey);
                DisableChildColliders(_spawnedStageGo);
                _spawnedStageKey = stageKey;
                EnsureCameraCollisionProxies();
            }
            else if (Application.isPlaying)
            {
                _spawnedStageGo = BuildMinimalFallbackStage(_interiorRoot);
                _spawnedStageKey = stageKey;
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

        private void EnsureCameraCollisionProxies()
        {
            if (_camProxyRoot == null)
            {
                var existing = transform.Find("Pack4CamCollisionProxies");
                if (existing != null)
                {
                    _camProxyRoot = existing;
                }
                else
                {
                    var go = new GameObject("Pack4CamCollisionProxies");
                    go.layer = 2; // Ignore Raycast
                    go.transform.SetParent(transform, false);
                    _camProxyRoot = go.transform;

                    var mod = go.AddComponent<NavMeshModifier>();
                    mod.ignoreFromBuild = true;
                    mod.applyToChildren = true;
                }
            }

            for (int i = _camProxyRoot.childCount - 1; i >= 0; i--)
            {
                var ch = _camProxyRoot.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(ch);
                else DestroyImmediate(ch);
            }

            if (_profile == null || !IsBuildingOperable())
            {
                if (_camProxyRoot != null) _camProxyRoot.gameObject.SetActive(false);
                return;
            }

            if (!_camProxyRoot.gameObject.activeSelf)
            {
                _camProxyRoot.gameObject.SetActive(true);
            }

            string key = _profile.InteriorKey ?? string.Empty;
            float floorY = GetLocalInteriorFloorY();
            float ceilY = Mathf.Max(floorY + 1.95f, _profile.CutWallHeight + 0.25f);

            // 1. Accurate per-building room shell walls (curved rotundas & inset cavities), floor slab, ceiling cap, door jambs & lintel (P0-09)
            if (_profile.UsesCutawayShell)
            {
                BuildAccurateShellCamProxies(key, floorY, ceilY);
            }

            // 2. Accurate per-building Pack4 furniture & fixture collision proxies matching true mesh dimensions (P0-09)
            BuildAccurateFurnitureCamProxies(key, floorY);
        }

        private void BuildAccurateShellCamProxies(string key, float floorY, float ceilY)
        {
            switch (key)
            {
                case "Cottage":
                    // Circular mushroom stem centered at (0, 0.32), inner radius 1.36m
                    CreateCircularRoomCamProxies(new Vector2(0f, 0.32f), 1.36f, floorY, 2.28f, 12);
                    return;
                case "MilkTea":
                    if(IsTieredShop){
                        CreateRectRoomCamProxies(-1.819f,1.819f,-1.543f,2.005f,.43f,2.442f);
                        return;
                    }
                    // Circular rotunda centered at (0, 0.30), inner radius 1.88m
                    CreateCircularRoomCamProxies(new Vector2(0f, 0.30f), 1.88f, floorY, 2.52f, 14);
                    return;
                case "ResearchInstitute":
                    // Circular observatory rotunda centered at (-1.35, 0.45), inner radius 1.66m
                    CreateCircularRoomCamProxies(new Vector2(-1.35f, 0.45f), 1.66f, floorY, 2.58f, 12);
                    return;
                case "Bakery":
                    CreateRectRoomCamProxies(-1.52f, 1.52f, -0.88f, 1.52f, 0.52f, 2.55f);
                    return;
                case "Cafe":
                    CreateRectRoomCamProxies(-1.62f, 1.62f, -0.88f, 1.82f, 0.82f, 2.85f);
                    return;
                case "Canteen":
                    CreateRectRoomCamProxies(-2.10f, 2.65f, 0.18f, 2.75f, 0.22f, 2.50f);
                    return;
                case "Shop":
                    CreateRectRoomCamProxies(-1.68f, 1.68f, -1.05f, 1.88f, 0.22f, 2.38f);
                    return;
                case "CraftWorkshop":
                    if (_profile.HasFrontDoor)
                    {
                        CreateRectRoomCamProxies(-3.35f, 0.45f, 0.48f, 2.65f, 0.56f, 2.65f);
                    }
                    else
                    {
                        // B_MaterialWorkshop: front courtyard is open-air; guard solid workshop rear/side masonry behind courtyard
                        CreateCamProxyBox("CamProxy_Wall_Rear", new Vector3(-1.65f, 1.40f, 1.65f), new Vector3(3.60f, 2.60f, 1.70f));
                    }
                    return;
                case "FineCraftFactory":
                    CreateRectRoomCamProxies(-1.00f, 2.05f, -1.10f, 2.20f, 0.22f, 2.55f);
                    return;
                case "Apartment":
                    CreateRectRoomCamProxies(-0.74f, 2.24f, 0.72f, 2.36f, 0.40f, 2.55f);
                    return;
                case "GardenVilla":
                    CreateRectRoomCamProxies(-0.72f, 1.96f, -0.78f, 2.14f, 0.52f, 2.75f);
                    return;
                case "Arcade":
                    CreateRectRoomCamProxies(-2.55f, 2.55f, -1.50f, 2.25f, 0.64f, 2.85f);
                    return;
                case "Warehouse":
                    CreateRectRoomCamProxies(-2.05f, 2.05f, 0.05f, 2.75f, HasDepot?.22f:1.04f, 2.75f);
                    return;
                case "LumberCamp":
                    // Open-air timber pavilion: overhead roof canopy cap + 4 corner timber posts
                    CreateCamProxyBox("CamProxy_Ceiling", new Vector3(0f, 2.26f, 0.88f), new Vector3(3.40f, 0.24f, 2.15f));
                    CreateCamProxyBox("CamProxy_Post_FL", new Vector3(-1.58f, 1.15f, -0.04f), new Vector3(0.22f, 2.20f, 0.22f));
                    CreateCamProxyBox("CamProxy_Post_FR", new Vector3( 1.58f, 1.15f, -0.04f), new Vector3(0.22f, 2.20f, 0.22f));
                    CreateCamProxyBox("CamProxy_Post_BL", new Vector3(-1.58f, 1.15f,  1.80f), new Vector3(0.22f, 2.20f, 0.22f));
                    CreateCamProxyBox("CamProxy_Post_BR", new Vector3( 1.58f, 1.15f,  1.80f), new Vector3(0.22f, 2.20f, 0.22f));
                    return;
                default:
                    float halfW = _owner != null && _owner.Definition != null ? _owner.Definition.primaryFootprint.x * GridConstants.PrimaryCellSize * 0.5f : 2.5f;
                    float halfD = _owner != null && _owner.Definition != null ? _owner.Definition.primaryFootprint.y * GridConstants.PrimaryCellSize * 0.5f : 2.5f;
                    CreateRectRoomCamProxies(-halfW + 0.14f, halfW - 0.14f, -halfD + 0.14f, halfD - 0.14f, floorY, ceilY);
                    return;
            }
        }

        private void CreateRectRoomCamProxies(float minX, float maxX, float minZ, float maxZ, float floorY, float ceilY)
        {
            const float wallT = 0.22f;
            float wallH = Mathf.Max(2.20f, ceilY - floorY + 0.24f);
            float wallMidY = floorY + wallH * 0.5f - 0.12f;
            float roomW = maxX - minX;
            float roomD = maxZ - minZ;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;

            // Floor slab (top flush just beneath floorY) & ceiling/roof cap
            CreateCamProxyBox("CamProxy_Floor", new Vector3(midX, floorY - 0.13f, midZ), new Vector3(roomW + wallT, 0.24f, roomD + wallT));
            CreateCamProxyBox("CamProxy_Ceiling", new Vector3(midX, ceilY + 0.12f, midZ), new Vector3(roomW + wallT * 2f, 0.24f, roomD + wallT * 2f));

            // Inset left, right, and rear walls matching true room cavity
            CreateCamProxyBox("CamProxy_Wall_L", new Vector3(minX - wallT * 0.5f, wallMidY, midZ), new Vector3(wallT, wallH, roomD + wallT));
            CreateCamProxyBox("CamProxy_Wall_R", new Vector3(maxX + wallT * 0.5f, wallMidY, midZ), new Vector3(wallT, wallH, roomD + wallT));
            CreateCamProxyBox("CamProxy_Wall_B", new Vector3(midX, wallMidY, maxZ + wallT * 0.5f), new Vector3(roomW + wallT * 2f, wallH, wallT));

            if (_profile.HasFrontDoor)
            {
                GetDoorAssemblyScale(out float scaleX, out _);
                float dz = _profile.DoorLocalPos.z;
                // Match Pack4 doorframe outer jamb edge exactly (0.44 + 0.095/2 = 0.4875 * scaleX, P1-B)
                float outerJambHalf = 0.4875f * scaleX;
                float dl = _profile.DoorLocalPos.x - outerJambHalf;
                float dr = _profile.DoorLocalPos.x + outerJambHalf;
                float leftSpan = dl - minX;
                if (leftSpan > 0.06f)
                    CreateCamProxyBox("CamProxy_Wall_FL", new Vector3(minX + leftSpan * 0.5f, wallMidY, dz), new Vector3(leftSpan, wallH, wallT));
                float rightSpan = maxX - dr;
                if (rightSpan > 0.06f)
                    CreateCamProxyBox("CamProxy_Wall_FR", new Vector3(dr + rightSpan * 0.5f, wallMidY, dz), new Vector3(rightSpan, wallH, wallT));

                CreateDoorFrameCamProxies(ceilY);
            }
            else
            {
                // R4 (S7 B_ConvenienceStore): doorless open-front interiors must keep a real central entrance aperture.
                // Previously a full-width solid CamProxy_Wall_F spanned the entire front and blocked the AI torso capsule
                // sweep (r=0.20m) on the straight outdoor -> ApproachWaypoint entry (worker stalled outside, zero sales).
                float gapHalf = 0.95f;
                float frontZ = minZ - wallT * 0.5f;
                float leftEnd = midX - gapHalf;
                if (leftEnd - minX > 0.06f)
                    CreateCamProxyBox("CamProxy_Wall_FL", new Vector3(minX + (leftEnd - minX) * 0.5f, wallMidY, frontZ), new Vector3(leftEnd - minX, wallH, wallT));
                float rightStart = midX + gapHalf;
                if (maxX - rightStart > 0.06f)
                    CreateCamProxyBox("CamProxy_Wall_FR", new Vector3(rightStart + (maxX - rightStart) * 0.5f, wallMidY, frontZ), new Vector3(maxX - rightStart, wallH, wallT));
                // Overhead lintel preserves high camera collision while staying >=0.44m above the AI capsule top (floorY + 0.88m).
                float lintelBottomY = floorY + 1.30f;
                float lintelH = Mathf.Max(0.18f, wallMidY + wallH * 0.5f - lintelBottomY);
                CreateCamProxyBox("CamProxy_Wall_FLintel", new Vector3(midX, lintelBottomY + lintelH * 0.5f, frontZ), new Vector3(gapHalf * 2f, lintelH, wallT));
            }
        }

        private void CreateCircularRoomCamProxies(Vector2 centerXZ, float innerRadius, float floorY, float ceilY, int segments)
        {
            const float wallT = 0.22f;
            float wallH = Mathf.Max(2.15f, ceilY - floorY + 0.24f);
            float wallMidY = floorY + wallH * 0.5f - 0.12f;
            float ringR = innerRadius + wallT * 0.5f;

            // Floor disc proxy & ceiling cap proxy
            CreateCamProxyBox("CamProxy_Floor", new Vector3(centerXZ.x, floorY - 0.13f, centerXZ.y), new Vector3(innerRadius * 2.05f, 0.24f, innerRadius * 2.05f));
            CreateCamProxyBox("CamProxy_Ceiling", new Vector3(centerXZ.x, ceilY + 0.12f, centerXZ.y), new Vector3((innerRadius + wallT) * 2.05f, 0.24f, (innerRadius + wallT) * 2.05f));

            float segChord = 2f * ringR * Mathf.Sin(Mathf.PI / segments) + 0.08f;
            for (int i = 0; i < segments; i++)
            {
                float ang = (i + 0.5f) * (Mathf.PI * 2f / segments);
                float px = centerXZ.x + Mathf.Cos(ang) * ringR;
                float pz = centerXZ.y + Mathf.Sin(ang) * ringR;

                // Skip wall segments overlapping the front doorway aperture
                if (_profile.HasFrontDoor)
                {
                    float dxDoor = Mathf.Abs(px - _profile.DoorLocalPos.x);
                    bool onFrontSide = pz < centerXZ.y - innerRadius * 0.35f;
                    if (onFrontSide && dxDoor < _profile.DoorWidth * 0.62f)
                    {
                        continue;
                    }
                }

                float yawDeg = -ang * Mathf.Rad2Deg + 90f;
                CreateCamProxyBoxRotated(
                    $"CamProxy_CurvedWall_{i}",
                    new Vector3(px, wallMidY, pz),
                    new Vector3(segChord, wallH, wallT),
                    Quaternion.Euler(0f, yawDeg, 0f));
            }

            if (_profile.HasFrontDoor)
            {
                CreateDoorFrameCamProxies(ceilY);
            }
        }

        private void CreateDoorFrameCamProxies(float ceilY)
        {
            if (!_profile.HasFrontDoor) return;
            GetDoorAssemblyScale(out float scaleX, out float scaleY);
            float dx = _profile.DoorLocalPos.x;
            float dy = _profile.DoorLocalPos.y;
            float dz = _profile.DoorLocalPos.z;
            // P1-B: Exact match to Pack4 BuildHingedDoorAssembly timber jambs (center ±0.44 * scaleX, width 0.095 * scaleX, inner edge ±0.3925 * scaleX).
            float jambCenterOffX = 0.44f * scaleX;
            float jambW = 0.095f * scaleX;
            float jambD = 0.18f * scaleX;
            float doorH = _profile.DoorHeight;

            CreateCamProxyBox("CamProxy_DoorJamb_L", new Vector3(dx - jambCenterOffX, dy + doorH * 0.5f, dz), new Vector3(jambW, doorH, jambD));
            CreateCamProxyBox("CamProxy_DoorJamb_R", new Vector3(dx + jambCenterOffX, dy + doorH * 0.5f, dz), new Vector3(jambW, doorH, jambD));

            // Lintel starts at Pack4's fixed transom sill bar (1.245*scaleY arched) or rect header rail (1.32*scaleY), sealing top cleanly.
            float lintelBotY = dy + (_profile.DoorArched ? 1.245f * scaleY : 1.32f * scaleY);
            float lintelH = Mathf.Max(0.18f, ceilY - lintelBotY + 0.16f);
            float fullFrameW = (jambCenterOffX + jambW * 0.5f) * 2f;
            CreateCamProxyBox("CamProxy_DoorLintel", new Vector3(dx, lintelBotY + lintelH * 0.5f, dz), new Vector3(fullFrameW, lintelH, jambD + 0.04f));

            if (_profile.DoorArched)
            {
                // Upper arch corner spandrels outside the arched aperture, seated flush inside the jamb inner edge (±0.3925*scaleX)
                float innerHalfW = 0.3925f * scaleX;
                float spH = Mathf.Max(0.12f, 0.24f * scaleY);
                float spW = Mathf.Max(0.08f, innerHalfW * 0.24f);
                CreateCamProxyBox("CamProxy_DoorArchSpandrel_L", new Vector3(dx - innerHalfW + spW * 0.5f, lintelBotY - spH * 0.5f, dz), new Vector3(spW, spH, jambD));
                CreateCamProxyBox("CamProxy_DoorArchSpandrel_R", new Vector3(dx + innerHalfW - spW * 0.5f, lintelBotY - spH * 0.5f, dz), new Vector3(spW, spH, jambD));
            }
        }

        private void BuildAccurateFurnitureCamProxies(string key, float floorY)
        {
            switch (key)
            {
                case "Bakery":
                {
                    const float fy = 0.52f;
                    // Bakery oven base (0.94x0.62m, top y=0.98m) + protruding stone hearth ledge (1.08x0.20m, top y=1.006m)
                    // Leaves oven mouth cavity (x in [-0.95..-0.41], y in [1.01..1.48], z in [0.57..1.05]) open for bread peel work!
                    CreateCamProxyBox("CamProxy_BakeryOven_Base", new Vector3(-0.68f, fy + 0.23f, 0.88f), new Vector3(0.94f, 0.46f, 0.62f));
                    CreateCamProxyBox("CamProxy_BakeryOven_HearthLedge", new Vector3(-0.68f, 0.966f, 0.56f), new Vector3(1.08f, 0.08f, 0.20f));
                    CreateCamProxyBox("CamProxy_BakeryOven_VaultL", new Vector3(-1.04f, 1.24f, 0.88f), new Vector3(0.18f, 0.54f, 0.58f));
                    CreateCamProxyBox("CamProxy_BakeryOven_VaultR", new Vector3(-0.32f, 1.24f, 0.88f), new Vector3(0.18f, 0.54f, 0.58f));
                    CreateCamProxyBox("CamProxy_BakeryOven_VaultBack", new Vector3(-0.68f, 1.24f, 1.12f), new Vector3(0.86f, 0.54f, 0.14f));
                    CreateCamProxyBox("CamProxy_BakeryOven_VaultTop", new Vector3(-0.68f, 1.56f, 0.88f), new Vector3(0.86f, 0.16f, 0.58f));
                    CreateCamProxyBox("CamProxy_BakeryOven_Chimney", new Vector3(-0.68f, 1.84f, 0.94f), new Vector3(0.34f, 0.38f, 0.34f));
                    if(IsTieredBakery && _owner.CurrentLevel==1)
                    {
                        CreateCamProxyBox("CamProxy_BakeryShelf",new Vector3(.66f,1.26f,1.29f),new Vector3(1.12f,.07f,.42f));
                        return;
                    }
                    // Kneading & checkout counter (1.02x0.52m) + cash register
                    CreateCamProxyBox("CamProxy_BakeryCounter", new Vector3(0.66f, fy + 0.37f, 0.82f), new Vector3(1.02f, 0.74f, 0.52f));
                    if(IsTieredBakery && _owner.CurrentLevel==2) return;
                    CreateCamProxyBox("CamProxy_BakeryRegister", new Vector3(0.98f, fy + 0.86f, 0.84f), new Vector3(0.30f, 0.24f, 0.26f));
                    return;
                }
                case "Cafe":
                {
                    const float fy = 0.82f;
                    // Espresso bar (1.52x0.66m) + espresso machine + checkout counter (1.10x0.64m) + cash register
                    CreateCamProxyBox("CamProxy_CafeBar", new Vector3(-0.60f, fy + 0.41f, 1.34f), new Vector3(1.52f, 0.82f, 0.66f));
                    CreateCamProxyBox("CamProxy_CafeEspressoMachine", new Vector3(-0.84f, fy + 1.06f, 1.38f), new Vector3(0.58f, 0.50f, 0.38f));
                    CreateCamProxyBox("CamProxy_CafeCheckout", new Vector3(0.86f, fy + 0.385f, 1.32f), new Vector3(1.10f, 0.77f, 0.64f));
                    if(IsTieredShop && _owner.CurrentLevel<3) return;
                    CreateCamProxyBox("CamProxy_CafeRegister", new Vector3(0.62f, fy + 0.90f, 1.30f), new Vector3(0.34f, 0.28f, 0.28f));
                    return;
                }
                case "MilkTea":
                {
                    const float fy = 0.43f;
                    if(IsTieredShop){
                        CreateCamProxyBox("CamProxy_MilkTeaBar",new Vector3(0,.862f,.894f),new Vector3(2.68f,.856f,.753f));
                        CreateCamProxyBox("CamProxy_MilkTeaRegister",new Vector3(.867f,1.497f,.901f),new Vector3(.46f,.442f,.373f));
                        if(_owner.CurrentLevel>=2) CreateCamProxyBox("CamProxy_MilkTeaDispensers",new Vector3(-1.247f+.151f*_owner.CurrentLevel,1.54f,1.13f),new Vector3(.302f*_owner.CurrentLevel,.512f,.209f));
                        for(int s=-1;s<=1;s+=2) CreateCamProxyBox("CamProxy_Side"+s,new Vector3(s*1.518f,.857f,.922f),new Vector3(.489f,.856f,1.317f));
                        return;
                    }
                    // Tea bar (1.94x0.52m) + dispensers + register
                    CreateCamProxyBox("CamProxy_MilkTeaBar", new Vector3(0.00f, fy + 0.39f, 0.86f), new Vector3(1.94f, 0.78f, 0.52f));
                    CreateCamProxyBox("CamProxy_MilkTeaDispensers", new Vector3(-0.56f, fy + 0.94f, 0.88f), new Vector3(0.76f, 0.34f, 0.26f));
                    CreateCamProxyBox("CamProxy_MilkTeaRegister", new Vector3(0.62f, fy + 0.90f, 0.84f), new Vector3(0.30f, 0.24f, 0.26f));
                    return;
                }
                case "Canteen":
                {
                    const float fy = 0.22f;
                    // Hearth soup stove (1.56x0.86m covering protruding front brick arch/keystone to z=1.49) + soup pots + condiment + serving counter
                    CreateCamProxyBox("CamProxy_CanteenStove", new Vector3(-0.95f, fy + 0.38f, 1.92f), new Vector3(1.56f, 0.76f, 0.86f));
                    CreateCamProxyBox("CamProxy_CanteenPots", new Vector3(-0.95f, fy + 0.90f, 1.95f), new Vector3(1.26f, 0.28f, 0.58f));
                    CreateCamProxyBox("CamProxy_CanteenCondiment", new Vector3(0.12f, fy + 0.36f, 1.92f), new Vector3(0.46f, 0.72f, 0.48f));
                    CreateCamProxyBox("CamProxy_CanteenCounter", new Vector3(1.18f, fy + 0.38f, 1.92f), new Vector3(1.66f, 0.76f, 0.70f));
                    CreateCamProxyBox("CamProxy_CanteenRegister", new Vector3(1.64f, fy + 0.89f, 1.90f), new Vector3(0.34f, 0.26f, 0.28f));
                    return;
                }
                case "Shop":
                {
                    const float fy = 0.22f;
                    if(_owner.Definition.models!=null){
                        CreateCamProxyBox("CamProxy_ShopCheckout",new Vector3(-.58f,1.071f,1.54f),new Vector3(2.019f,1.707f,.586f));
                        CreateCamProxyBox("CamProxy_ShopShelf",new Vector3(1.334f,1.07f,.876f),new Vector3(.574f,1.706f,1.735f));
                        return;
                    }
                    CreateCamProxyBox("CamProxy_ShopCheckout", new Vector3(-0.70f, fy + 0.385f, 1.34f), new Vector3(1.38f, 0.77f, 0.68f));
                    CreateCamProxyBox("CamProxy_ShopRegister", new Vector3(-0.82f, fy + 0.93f, 1.36f), new Vector3(0.42f, 0.34f, 0.34f));
                    CreateCamProxyBox("CamProxy_ShopShelf", new Vector3(1.21f, fy + 0.68f, 0.96f), new Vector3(0.48f, 1.36f, 1.46f));
                    return;
                }
                case "LumberCamp":
                {
                    const float fy = 0.22f;
                    CreateCamProxyBox("CamProxy_Sawbuck", new Vector3(-0.68f, fy + 0.38f, 1.20f), new Vector3(1.36f, 0.76f, 0.60f));
                    CreateCamProxyBox("CamProxy_ChopStump", new Vector3(0.90f, fy + 0.26f, 1.18f), new Vector3(0.64f, 0.52f, 0.64f));
                    CreateCamProxyBox("CamProxy_LogPile", new Vector3(0.15f, fy + 0.22f, 1.64f), new Vector3(1.44f, 0.44f, 0.46f));
                    return;
                }
                case "CraftWorkshop":
                {
                    const float fy = 0.56f;
                    CreateCamProxyBox("CamProxy_CraftKiln", new Vector3(-2.55f, fy + 0.46f, 2.04f), new Vector3(0.86f, 0.92f, 0.60f));
                    CreateCamProxyBox("CamProxy_CraftAnvil", new Vector3(-1.72f, fy + 0.29f, 2.00f), new Vector3(0.58f, 0.58f, 0.48f));
                    CreateCamProxyBox("CamProxy_CraftWorkbench", new Vector3(-0.80f, fy + 0.37f, 2.06f), new Vector3(1.04f, 0.74f, 0.56f));
                    return;
                }
                case "FineCraftFactory":
                {
                    const float fy = 0.22f;
                    CreateCamProxyBox("CamProxy_FactoryKiln", new Vector3(-0.42f, fy + 0.52f, 1.64f), new Vector3(0.92f, 1.04f, 0.76f));
                    CreateCamProxyBox("CamProxy_FactoryBench", new Vector3(0.58f, fy + 0.38f, 1.60f), new Vector3(0.96f, 0.76f, 0.68f));
                    CreateCamProxyBox("CamProxy_FactoryGlaze", new Vector3(1.48f, fy + 0.36f, 1.52f), new Vector3(0.76f, 0.72f, 0.66f));
                    return;
                }
                case "ResearchInstitute":
                {
                    const float fy = 0.42f;
                    CreateCamProxyBox("CamProxy_Telescope", new Vector3(-1.91f, fy + 0.48f, 0.87f), new Vector3(0.62f, 0.96f, 0.62f));
                    CreateCamProxyBox("CamProxy_ResearchDesk", new Vector3(-0.77f, fy + 0.35f, 0.91f), new Vector3(0.94f, 0.70f, 0.52f));
                    CreateCamProxyBox("CamProxy_Bookshelf", new Vector3(-1.35f, fy + 0.68f, 1.41f), new Vector3(0.80f, 1.36f, 0.30f));
                    return;
                }
                case "Cottage":
                {
                    const float fy = 0.22f;
                    // Exact match to updated Pack4 BuildCottageInterior (bed -0.58,0.46 width=0.757; fireplace 0.34,1.10; tea table 0.62,0.44)
                    CreateCamProxyBox("CamProxy_CottageBed_Frame", new Vector3(-0.58f, fy + 0.042f, 0.46f), new Vector3(0.76f, 0.084f, 1.04f));
                    CreateCamProxyBox("CamProxy_CottageBed_Headboard", new Vector3(-0.58f, fy + 0.28f, 0.96f), new Vector3(0.78f, 0.56f, 0.12f));
                    CreateCamProxyBox("CamProxy_CottageFireplace", new Vector3(0.34f, fy + 0.58f, 1.10f), new Vector3(0.72f, 1.16f, 0.34f));
                    CreateCamProxyBox("CamProxy_CottageTeaTable", new Vector3(0.62f, fy + 0.265f, 0.44f), new Vector3(0.52f, 0.53f, 0.52f));
                    return;
                }
                case "Apartment":
                {
                    const float fy = 0.40f;
                    CreateCamProxyBox("CamProxy_AptBedL_Frame", new Vector3(-0.18f, fy + 0.042f, 1.72f), new Vector3(0.86f, 0.084f, 1.04f));
                    CreateCamProxyBox("CamProxy_AptBedL_Headboard", new Vector3(-0.18f, fy + 0.28f, 2.22f), new Vector3(0.88f, 0.56f, 0.12f));
                    CreateCamProxyBox("CamProxy_AptBedR_Frame", new Vector3(1.68f, fy + 0.042f, 1.72f), new Vector3(0.86f, 0.084f, 1.04f));
                    CreateCamProxyBox("CamProxy_AptBedR_Headboard", new Vector3(1.68f, fy + 0.28f, 2.22f), new Vector3(0.88f, 0.56f, 0.12f));
                    CreateCamProxyBox("CamProxy_AptFireplace", new Vector3(0.75f, fy + 0.62f, 2.16f), new Vector3(0.82f, 1.24f, 0.34f));
                    CreateCamProxyBox("CamProxy_AptCoffeeTable", new Vector3(0.75f, fy + 0.19f, 1.80f), new Vector3(0.46f, 0.38f, 0.24f));
                    return;
                }
                case "GardenVilla":
                {
                    const float fy = 0.52f;
                    CreateCamProxyBox("CamProxy_VillaBedL_Frame", new Vector3(-0.22f, fy + 0.042f, 1.54f), new Vector3(0.86f, 0.084f, 1.04f));
                    CreateCamProxyBox("CamProxy_VillaBedL_Headboard", new Vector3(-0.22f, fy + 0.28f, 2.04f), new Vector3(0.88f, 0.56f, 0.12f));
                    CreateCamProxyBox("CamProxy_VillaBedR_Frame", new Vector3(1.48f, fy + 0.042f, 1.54f), new Vector3(0.86f, 0.084f, 1.04f));
                    CreateCamProxyBox("CamProxy_VillaBedR_Headboard", new Vector3(1.48f, fy + 0.28f, 2.04f), new Vector3(0.88f, 0.56f, 0.12f));
                    CreateCamProxyBox("CamProxy_VillaFireplace", new Vector3(0.63f, fy + 0.64f, 1.92f), new Vector3(0.80f, 1.28f, 0.36f));
                    CreateCamProxyBox("CamProxy_VillaTeaTable", new Vector3(0.63f, fy + 0.28f, 1.32f), new Vector3(0.60f, 0.56f, 0.60f));
                    return;
                }
                case "Arcade":
                {
                    const float fy = 0.64f;
                    CreateCamProxyBox("CamProxy_ClawMachine_L", new Vector3(-1.34f, fy + 0.84f, 1.56f), new Vector3(1.08f, 1.68f, 0.86f));
                    CreateCamProxyBox("CamProxy_ClawMachine_R", new Vector3(1.34f, fy + 0.84f, 1.56f), new Vector3(1.08f, 1.68f, 0.86f));
                    CreateCamProxyBox("CamProxy_ArcadeCounter", new Vector3(0.00f, fy + 0.36f, 1.48f), new Vector3(1.22f, 0.72f, 0.58f));
                    CreateCamProxyBox("CamProxy_ArcadeRegister", new Vector3(0.00f, fy + 0.82f, 1.46f), new Vector3(0.34f, 0.26f, 0.28f));
                    return;
                }
                case "Warehouse":
                {
                    if(HasDepot){
                        CreateCamProxyBox("StockWall",new Vector3(0,1.204f,2.208f),new Vector3(3.81f,2.01f,.594f));
                        CreateCamProxyBox("TallyDesk",new Vector3(1.126f,.639f,1.191f),new Vector3(1.187f,.832f,.66f));
                        CreateCamProxyBox("Crates",new Vector3(-1.035f,.694f,1.154f),new Vector3(1.024f,.95f,.419f));
                        return;
                    }
                    const float fy = 1.04f;
                    CreateCamProxyBox("CamProxy_WarehouseCrates", new Vector3(-0.66f, fy + 0.56f, 1.58f), new Vector3(1.36f, 1.12f, 0.80f));
                    CreateCamProxyBox("CamProxy_WarehouseDesk", new Vector3(0.84f, fy + 0.38f, 1.52f), new Vector3(1.18f, 0.76f, 0.66f));
                    return;
                }
                case "StoneQuarry":
                {
                    const float fy = 0.18f;
                    CreateCamProxyBox("CamProxy_QuarryOre", new Vector3(0.85f, fy + 0.28f, -0.45f), new Vector3(0.74f, 0.56f, 0.44f));
                    CreateCamProxyBox("CamProxy_QuarryCrate", new Vector3(-2.12f, fy + 0.22f, -1.65f), new Vector3(0.58f, 0.44f, 0.58f));
                    return;
                }
                case "TownPlaza":
                {
                    const float fy = 0.30f;
                    CreateCamProxyBox("CamProxy_PlazaBellBase", new Vector3(0f, fy + 0.10f, -2.05f), new Vector3(1.50f, 0.20f, 0.68f));
                    CreateCamProxyBox("CamProxy_PlazaBellPostL", new Vector3(-0.54f, fy + 0.94f, -2.05f), new Vector3(0.16f, 1.52f, 0.16f));
                    CreateCamProxyBox("CamProxy_PlazaBellPostR", new Vector3(0.54f, fy + 0.94f, -2.05f), new Vector3(0.16f, 1.52f, 0.16f));
                    CreateCamProxyBox("CamProxy_PlazaBellTop", new Vector3(0f, fy + 1.74f, -2.05f), new Vector3(1.48f, 0.18f, 0.34f));
                    return;
                }
                default:
                {
                    // Fallback for open-air farm/orchard/ranch or custom buildings
                    if (_profile.Slots == null) return;
                    for (int i = 0; i < _profile.Slots.Length; i++)
                    {
                        var s = _profile.Slots[i];
                        if (!s.IsIndoor || s.Kind == WorkStationKind.CottageBed) continue;
                        if (s.LocalPropAnchor.sqrMagnitude < 0.001f) continue;
                        float yBot = s.FloorHeightY;
                        float yTop = Mathf.Max(yBot + 0.68f, s.LocalPropAnchor.y + 0.14f);
                        CreateCamProxyBox($"CamProxy_Prop_{i}",
                            new Vector3(s.LocalPropAnchor.x, (yBot + yTop) * 0.5f, s.LocalPropAnchor.z),
                            new Vector3(0.76f, yTop - yBot, 0.56f));
                    }
                    return;
                }
            }
        }

        private void CreateCamProxyBox(string proxyName, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject(proxyName);
            go.layer = 2; // Ignore Raycast
            go.transform.SetParent(_camProxyRoot, false);
            var col = go.AddComponent<BoxCollider>();
            col.center = localCenter;
            col.size = size;
        }

        private void CreateCamProxyBoxRotated(string proxyName, Vector3 localCenter, Vector3 size, Quaternion localRot)
        {
            var go = new GameObject(proxyName);
            go.layer = 2; // Ignore Raycast
            go.transform.SetParent(_camProxyRoot, false);
            go.transform.localPosition = localCenter;
            go.transform.localRotation = localRot;
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = size;
        }

        internal float RestPose(int index)=>TryReadStationPhase(index,out _)?((IStationMotion)_slotOccupants[index]).Recline:0;

        internal Transform WorkGrip(int index,bool left=false)
        {
            if(!TryReadStationPhase(index,out _)) return null;
            var motion=(IStationMotion)_slotOccupants[index];
            return left?motion.LeftWorkGrip:motion.RightWorkGrip;
        }

        internal bool TryReadOutdoorPhase(int index,out float phase)=>TryReadStationPhase(index,out phase,true);

        internal bool TryReadStationPhase(int index,out float phase,bool outdoorOnly=false)
        {
            phase=0;
            if(_slotOccupants==null || index<0 || index>=_slotOccupants.Length ||
                !(_slotOccupants[index] is IStationMotion actor) ||
                (actor is UnityEngine.Object instance && !instance) || !(actor.IsAtOutdoorStation || (!outdoorOnly && actor.IsInsideBuildingInterior))) return false;
            phase=actor.WorkPhaseSeconds;
            return true;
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
            // The level-one A-frame has a solid log stack under its roof.
            // Keep the approach and working stance on the clear apron outside it.
            if (_owner != null && _owner.BuildingId == "B_LumberCamp" &&
                _owner.Definition.models==null && _owner.CurrentLevel == 1 && _owner.CurrentVariant == 1)
            {
                var stand = new Vector3((index - 1) * 1.13f, .15f, -2.12f);
                def = new LocalSlotDef(stand, Vector3.forward, def.Kind, false,
                    stand + new Vector3(0,.58f,.81f), stand, .15f);
            }
            if(IsTieredBakery && index==1 && _owner.CurrentLevel==1)
                def=new LocalSlotDef(new Vector3(.72f,.52f,.51f), Vector3.forward,def.Kind,true,
                    new Vector3(.66f,1.33f,1.24f),new Vector3(.225f,.52f,.225f),.52f);
            if(IsTieredBakery && index==2 && _owner.CurrentLevel>=3)
                def=new LocalSlotDef(new Vector3(1.06f,.02f,-2.04f),Vector3.right,def.Kind,false,
                    new Vector3(1.56f,.91f,-2.04f),new Vector3(1.06f,.02f,-2.54f),.02f);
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
            if (buildingId == "B_BerryKitchen") buildingId = "B_CozyBakery";
            if (buildingId == MarketCatalog.Mill || buildingId == "B_GlazeKiln") buildingId = "B_MaterialWorkshop";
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
                    CutWallHeight = 2.45f,
                    MinFrontCutY = 0.54f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.00f, 0.46f, -0.88f),
                    DoorWidth = 0.88f,
                    DoorHeight = 1.44f,
                    DoorCutDepth = 1.15f,
                    DoorArched = true,
                    DoorHingeRight = true,
                    DoorOpenAngleDeg = -92f,
                    DoorFoyerDepth = 0.46f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.10f, 0.52f, 0.21f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.68f, 0.52f,  0.04f), Vector3.forward, WorkStationKind.BakeryOven, true, new Vector3(-0.68f, 1.24f, 0.88f), new Vector3(-0.46f, 0.52f, -0.26f), 0.52f),
                        new LocalSlotDef(new Vector3( 0.80f, 0.52f,  0.01f), Vector3.forward, WorkStationKind.BakeryCounter, true, new Vector3( 0.66f, 1.26f, 0.82f), new Vector3( 0.225f, 0.52f,  0.225f), 0.52f),
                        new LocalSlotDef(new Vector3( 1.06f, 0.17f, -1.62f), Vector3.back,    WorkStationKind.BakeryCounter, false, new Vector3( 0.66f, 1.26f, 0.82f), new Vector3( 1.06f, 0.17f, -1.78f), 0.17f)
                    }
                },
                ["B_CornerCafe"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Cafe",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.75f,
                    MinFrontCutY = 0.84f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(-0.45f, 0.78f, -0.88f),
                    DoorWidth = 0.94f,
                    DoorHeight = 1.46f,
                    DoorCutDepth = 1.35f,
                    DoorArched = true,
                    DoorOpenAngleDeg = -88f,
                    DoorFoyerDepth = 0.48f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.34f, 0.82f, -0.46f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.62f, 0.82f,  0.46f), Vector3.forward, WorkStationKind.CafeEspresso, true, new Vector3(-0.60f, 1.72f, 1.34f), new Vector3(-0.56f, 0.82f,  0.02f), 0.82f),
                        new LocalSlotDef(new Vector3( 0.86f, 0.82f,  0.44f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 0.86f, 1.60f, 1.32f), new Vector3( 0.42f, 0.82f, -0.10f), 0.82f)
                    }
                },
                ["B_MilkTeaShop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "MilkTea",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.40f,
                    MinFrontCutY = 0.45f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.00f, 0.40f, -1.65f),
                    DoorWidth = 0.94f,
                    DoorHeight = 1.42f,
                    DoorCutDepth = 1.15f,
                    DoorArched = true,
                    DoorOpenAngleDeg = -92f,
                    DoorFoyerDepth = 0.56f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.68f, 0.43f, -1.00f),
                    Slots = new[]
                    {
                        // P0-10: All 3 stations >= 1.15m clear of foyer (0, -1.09), >= 0.90m pairwise, >= 0.85m walk-path clearance
                        new LocalSlotDef(new Vector3(-0.90f, 0.43f,  0.00f), new Vector3( 0.24f, 0f, 0.97f), WorkStationKind.MilkTeaShaker, true, new Vector3(-0.52f, 1.32f, 0.86f), new Vector3(-0.10f, 0.43f, -0.69f), 0.43f),
                        new LocalSlotDef(new Vector3( 0.90f, 0.43f,  0.00f), new Vector3(-0.24f, 0f, 0.97f), WorkStationKind.ShopCounter, true, new Vector3( 0.52f, 1.28f, 0.86f), new Vector3( 0.68f, 0.43f, -0.62f), 0.43f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.43f,  0.06f), Vector3.forward, WorkStationKind.MilkTeaShaker, true, new Vector3( 0.00f, 1.30f, 0.86f), new Vector3( 0.00f, 0.43f, -0.58f), 0.43f)
                    }
                },
                ["B_WarmCanteen"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Canteen",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.30f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.08f, 0.20f, 0.18f),
                    DoorWidth = 0.82f,
                    DoorHeight = 1.48f,
                    DoorCutDepth = 1.10f,
                    DoorArched = false,
                    DoorOpenAngleDeg = -86f,
                    DoorFoyerDepth = 0.50f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.20f, 0.22f, 1.26f),
                    Slots = new[]
                    {
                        // P0-10 & FP Wok clearance: >= 1.02m clear of foyer (0.08, 0.68), >= 1.00m from wait (0.20, 1.26), 0.60m clear of stove arch front
                        new LocalSlotDef(new Vector3(-0.92f, 0.22f,  0.90f), Vector3.forward, WorkStationKind.CanteenWok, true, new Vector3(-0.95f, 1.12f, 1.95f), new Vector3( 0.08f, 0.22f,  1.29f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.16f, 0.22f,  0.96f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 1.18f, 1.02f, 1.92f), new Vector3( 0.74f, 0.22f,  0.68f), 0.22f)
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
                        new LocalSlotDef(new Vector3(1.484f,.15f,-2.164f),Vector3.forward,WorkStationKind.WarehouseCrates,false,new Vector3(1.484f,.88f,-1.088f),new Vector3(.68f,.15f,-2.385f),.15f)
                    }
                },
                ["B_StoneQuarry"] = new BuildingInteriorProfile
                {
                    InteriorKey = "StoneQuarry",
                    HasVisibleInterior = true,
                    UsesCutawayShell = false,
                    CutWallHeight = 2.20f,
                    MinFrontCutY = 0.42f,
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.58f, 0.18f, -0.58f), Vector3.forward, WorkStationKind.QuarryOreVein, false, new Vector3(-1.58f, 0.88f,  0.35f), new Vector3(-1.45f, 0.18f, -1.25f), 0.18f),
                        new LocalSlotDef(new Vector3( 0.85f, 0.18f, -1.25f), Vector3.forward, WorkStationKind.QuarryOreVein, false, new Vector3( 0.85f, 0.72f, -0.45f), new Vector3( 0.45f, 0.18f, -2.15f), 0.18f),
                        new LocalSlotDef(new Vector3(-1.34f, 0.18f, -1.95f), new Vector3(-0.85f, 0f, 0.52f), WorkStationKind.WarehouseCrates, false, new Vector3(-2.12f, 0.68f, -1.65f), new Vector3(-1.34f, 0.18f, -2.45f), 0.18f)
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
                        new LocalSlotDef(new Vector3(-1.15f, 0.12f, -2.98f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3(-1.15f, 0.52f, -2.20f), new Vector3(-0.75f, 0.12f, -3.45f), 0.12f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.12f, -2.98f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3( 0.00f, 0.52f, -2.20f), new Vector3( 0.00f, 0.12f, -3.45f), 0.12f),
                        new LocalSlotDef(new Vector3( 1.15f, 0.12f, -2.98f), Vector3.forward, WorkStationKind.FarmFurrow, false, new Vector3( 1.15f, 0.52f, -2.20f), new Vector3( 0.75f, 0.12f, -3.45f), 0.12f)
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
                        new LocalSlotDef(new Vector3( 0.15f, 0.28f, -3.42f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3( 0.15f, 0.78f, -2.55f), new Vector3( 0.15f, 0.28f, -3.55f), 0.28f),
                        new LocalSlotDef(new Vector3( 1.35f, 0.28f, -3.42f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3( 1.35f, 0.78f, -2.55f), new Vector3( 1.35f, 0.28f, -3.55f), 0.28f),
                        new LocalSlotDef(new Vector3( 2.55f, 0.28f, -3.42f), Vector3.forward, WorkStationKind.OrchardTree, false, new Vector3( 2.55f, 0.78f, -2.55f), new Vector3( 2.55f, 0.28f, -3.55f), 0.28f)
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
                        new LocalSlotDef(new Vector3(-1.69f,.12f,-.794f),Vector3.forward,WorkStationKind.RanchPen,false,RanchYard.Stop(0)+Vector3.up*.44f,new Vector3(-0.88f,.12f,-2.18f),.12f),
                        new LocalSlotDef(new Vector3(0f,.12f,-1.404f),Vector3.forward,WorkStationKind.RanchPen,false,RanchYard.Stop(1)+Vector3.up*.44f,new Vector3(0f,.12f,-2.05f),.12f),
                        new LocalSlotDef(new Vector3(1.69f,.12f,-.794f),Vector3.forward,WorkStationKind.RanchPen,false,RanchYard.Stop(2)+Vector3.up*.44f,new Vector3(0.88f,.12f,-2.18f),.12f)
                    }
                },
                ["B_CraftWorkshop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "CraftWorkshop",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.55f,
                    MinFrontCutY = 0.58f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(-1.55f, 0.52f, 0.48f),
                    DoorWidth = 0.92f,
                    DoorHeight = 1.42f,
                    DoorCutDepth = 1.10f,
                    DoorArched = true,
                    DoorHingeRight = false,
                    DoorOpenAngleDeg = 85f, // Swings outward onto courtyard; DoorOuterStepStandWorldPosition clears sweep arc (P0-05)
                    DoorFoyerDepth = 0.36f,
                    Slots = new[]
                    {
                        // P0-10 & FP Rig clearance: >= 0.82m clear of foyer (-1.55, 0.84) and >= 0.62m clear of kiln/workbench front
                        new LocalSlotDef(new Vector3(-2.34f, 0.56f,  1.08f), new Vector3(0.48f, 0f, 0.88f), WorkStationKind.CraftBench, true, new Vector3(-1.72f, 1.12f, 2.00f), new Vector3(-2.12f, 0.56f,  0.88f), 0.56f),
                        new LocalSlotDef(new Vector3(-0.74f, 0.56f,  1.16f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3(-0.80f, 1.28f, 2.06f), new Vector3(-0.88f, 0.56f,  0.88f), 0.56f)
                    }
                },
                [MarketCatalog.Station] = new BuildingInteriorProfile{
                    InteriorKey="Exchange",HasVisibleInterior=true,UsesCutawayShell=true,
                    CutWallHeight=2.55f,MinFrontCutY=.42f,Slots=new LocalSlotDef[0]
                },
                ["B_MaterialWorkshop"] = new BuildingInteriorProfile
                {
                    InteriorKey = "CraftWorkshop",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.55f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = false, // Front courtyard workstations are outdoor (P0-02)
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-0.72f, 0.22f, -0.12f), Vector3.forward, WorkStationKind.CraftBench, false, new Vector3(-0.72f, 0.96f,  0.65f), new Vector3(-0.72f, 0.22f, -0.85f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.52f, 0.22f, -0.12f), Vector3.forward, WorkStationKind.CraftBench, false, new Vector3( 0.52f, 0.96f,  0.72f), new Vector3( 0.52f, 0.22f, -0.85f), 0.22f)
                    }
                },
                ["B_FineCraftFactory"] = new BuildingInteriorProfile
                {
                    InteriorKey = "FineCraftFactory",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.32f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.10f, 0.20f, -1.10f),
                    DoorWidth = 1.04f,
                    DoorHeight = 1.50f,
                    DoorCutDepth = 1.15f,
                    DoorArched = false,
                    DoorOpenAngleDeg = -88f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.96f, 0.22f, -0.74f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 0.56f, 0.22f,  0.60f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 0.58f, 0.96f, 1.60f), new Vector3( 0.40f, 0.22f, -0.15f), 0.22f),
                        new LocalSlotDef(new Vector3(-0.46f, 0.22f,  0.60f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3(-0.42f, 0.86f, 1.64f), new Vector3( 0.14f, 0.22f, -0.11f), 0.22f),
                        new LocalSlotDef(new Vector3( 1.50f, 0.22f,  0.54f), Vector3.forward, WorkStationKind.CraftBench, true, new Vector3( 1.48f, 0.94f, 1.52f), new Vector3( 1.12f, 0.22f, -0.22f), 0.22f)
                    }
                },
                ["B_ResearchInstitute"] = new BuildingInteriorProfile
                {
                    InteriorKey = "ResearchInstitute",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.45f,
                    MinFrontCutY = 0.44f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(-1.35f, 0.40f, -1.25f),
                    DoorWidth = 0.94f,
                    DoorHeight = 1.46f,
                    DoorCutDepth = 1.15f,
                    DoorArched = true,
                    DoorOpenAngleDeg = -88f,
                    DoorFoyerDepth = 0.54f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(-0.72f, 0.42f, -0.62f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.88f, 0.42f,  0.10f), Vector3.forward, WorkStationKind.ResearchTelescope, true, new Vector3(-1.91f, 1.32f, 0.87f), new Vector3(-1.05f, 0.42f, -0.50f), 0.42f),
                        new LocalSlotDef(new Vector3(-0.80f, 0.42f,  0.14f), Vector3.forward, WorkStationKind.ResearchDesk, true, new Vector3(-0.77f, 1.18f, 0.91f), new Vector3(-1.05f, 0.42f, -0.45f), 0.42f)
                    }
                },
                ["B_MushroomCottage"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Cottage",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.15f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.00f, 0.20f, -1.20f),
                    DoorWidth = 0.90f,
                    DoorHeight = 1.36f,
                    DoorCutDepth = 1.15f,
                    DoorArched = true,
                    DoorHingeRight = true,
                    DoorOpenAngleDeg = -90f,
                    DoorFoyerDepth = 0.42f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(-0.50f, 0.22f, -0.52f),
                    Slots = new[]
                    {
                        // Synced to Pack4 BuildCottageInterior (bed -0.58,0.46; tea table 0.62,0.44); wait (-0.50,-0.52) >= R_leaf+0.338m & >= 0.86m from slots
                        new LocalSlotDef(new Vector3(-0.58f, 0.32f,  0.34f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-0.58f, 0.36f, 0.80f), new Vector3(-0.34f, 0.22f, -0.34f), 0.22f),
                        new LocalSlotDef(new Vector3( 0.64f, 0.22f, -0.22f), Vector3.forward, WorkStationKind.CottageTable, true, new Vector3( 0.62f, 0.75f, 0.44f), new Vector3( 0.18f, 0.22f, -0.11f), 0.22f)
                    }
                },
                ["B_CreamApartment"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Apartment",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.45f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.75f, 0.38f, 0.72f),
                    DoorWidth = 0.94f,
                    DoorHeight = 1.44f,
                    DoorCutDepth = 1.10f,
                    DoorArched = false,
                    DoorOpenAngleDeg = 85f,
                    DoorFoyerDepth = 0.44f,
                    Slots = new[]
                    {
                        // P0-10: Removed doorway-overlapping foyer slot; twin beds >= 1.02m clear of foyer (0.75, 1.16)
                        new LocalSlotDef(new Vector3(-0.18f, 0.50f,  1.60f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-0.18f, 0.54f, 2.06f), new Vector3( 0.15f, 0.40f,  1.16f), 0.40f),
                        new LocalSlotDef(new Vector3( 1.68f, 0.50f,  1.60f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3( 1.68f, 0.54f, 2.06f), new Vector3( 1.35f, 0.40f,  1.16f), 0.40f)
                    }
                },
                ["B_GardenVilla"] = new BuildingInteriorProfile
                {
                    InteriorKey = "GardenVilla",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.65f,
                    MinFrontCutY = 0.54f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.15f, 0.50f, -0.78f),
                    DoorWidth = 0.98f,
                    DoorHeight = 1.52f,
                    DoorCutDepth = 1.25f,
                    DoorArched = true,
                    DoorOpenAngleDeg = -88f,
                    DoorFoyerDepth = 0.46f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.98f, 0.52f, -0.44f),
                    Slots = new[]
                    {
                        // P0-10: All 3 stations >= 0.98m clear of foyer (0.15, -0.32) with non-overlapping bed & tea-table walk corridors
                        new LocalSlotDef(new Vector3(-0.22f, 0.62f,  1.42f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3(-0.22f, 0.66f, 1.88f), new Vector3( 0.14f, 0.52f, -0.22f), 0.52f),
                        new LocalSlotDef(new Vector3( 1.48f, 0.62f,  1.42f), Vector3.back,    WorkStationKind.CottageBed, true, new Vector3( 1.48f, 0.66f, 1.88f), new Vector3( 1.42f, 0.52f, -0.02f), 0.52f),
                        new LocalSlotDef(new Vector3( 0.63f, 0.52f,  0.56f), Vector3.forward, WorkStationKind.CottageTable, true, new Vector3( 0.63f, 1.12f, 1.32f), new Vector3( 0.63f, 0.52f,  0.14f), 0.52f)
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
                        new LocalSlotDef(new Vector3( 0.00f, 0.28f, -3.02f), Vector3.forward, WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.48f, -2.05f), new Vector3( 0.00f, 0.28f, -3.35f), 0.28f),
                        new LocalSlotDef(new Vector3(-1.12f, 0.28f, -2.92f), new Vector3(0.55f, 0f, 0.83f), WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.48f, -2.05f), new Vector3(-0.80f, 0.28f, -3.35f), 0.28f),
                        new LocalSlotDef(new Vector3( 1.12f, 0.28f, -2.92f), new Vector3(-0.55f, 0f, 0.83f), WorkStationKind.PlazaBell, false, new Vector3(0.00f, 1.48f, -2.05f), new Vector3( 0.80f, 0.28f, -3.35f), 0.28f)
                    }
                },
                ["B_TuanziWarehouse"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Warehouse",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.55f,
                    MinFrontCutY = 0.42f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.00f, 0.20f, 0.05f),
                    DoorWidth = 1.22f,
                    DoorHeight = 1.56f,
                    DoorCutDepth = 1.20f,
                    DoorArched = false,
                    DoorOpenAngleDeg = -88f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.88f, 0.22f, 0.60f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3( 2.46f, 0.22f, -1.96f), new Vector3(-0.65f, 0f, 0.76f), WorkStationKind.WarehouseCrates, false, new Vector3( 1.30f, 0.86f, -1.10f), new Vector3( 2.46f, 0.22f, -2.65f), 0.22f),
                        new LocalSlotDef(new Vector3(-2.42f, 0.22f, -2.52f), new Vector3( 0.55f, 0f, 0.84f), WorkStationKind.WarehouseCrates, false, new Vector3(-1.60f, 0.82f, -1.86f), new Vector3(-2.42f, 0.22f, -2.75f), 0.22f)
                    }
                },
                ["B_ClawArcade"] = new BuildingInteriorProfile
                {
                    InteriorKey = "Arcade",
                    HasVisibleInterior = true,
                    UsesCutawayShell = true,
                    CutWallHeight = 2.75f,
                    MinFrontCutY = 0.66f,
                    HasFrontDoor = true,
                    DoorLocalPos = new Vector3(0.00f, 0.60f, -1.50f),
                    DoorWidth = 1.18f,
                    DoorHeight = 1.56f,
                    DoorCutDepth = 1.20f,
                    DoorArched = true,
                    DoorOpenAngleDeg = -88f,
                    HasCustomInnerWait = true,
                    DoorInnerWaitLocal = new Vector3(0.90f, 0.64f, -1.06f),
                    Slots = new[]
                    {
                        new LocalSlotDef(new Vector3(-1.32f, 0.64f,  0.48f), Vector3.forward, WorkStationKind.ArcadeCabinet, true, new Vector3(-1.34f, 1.64f, 1.56f), new Vector3( 0.00f, 0.64f, -0.34f), 0.64f),
                        new LocalSlotDef(new Vector3( 1.32f, 0.64f,  0.48f), Vector3.forward, WorkStationKind.ArcadeCabinet, true, new Vector3( 1.34f, 1.64f, 1.56f), new Vector3( 0.75f, 0.64f, -0.30f), 0.64f),
                        new LocalSlotDef(new Vector3( 0.00f, 0.64f,  0.48f), Vector3.forward, WorkStationKind.ShopCounter, true, new Vector3( 0.00f, 1.32f, 1.48f), new Vector3( 0.00f, 0.64f, -0.30f), 0.64f)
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

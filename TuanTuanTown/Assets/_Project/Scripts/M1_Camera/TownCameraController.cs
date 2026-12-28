using System;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.Camera
{
    /// <summary>
    /// M1_Camera: Oblique 45 deg Toybox Diorama Camera with smooth damped Pan/Zoom/Rotate,
    /// map boundary clamping, and Double-Click Close-Up Follow mode.
    /// Zero direct dependency on M2_TuanziVisual or gameplay modules (uses M0_Core contracts only).
    /// </summary>
    [DisallowMultipleComponent]
    public class TownCameraController : MonoBehaviour, ITownCameraSaveBridge
    {
        [Header("References")]
        [SerializeField] private UnityEngine.Camera targetCamera;
        [SerializeField] private TownCameraConfig config;

        [Header("Fallback Defaults (Used if Config Asset is Unassigned)")]
        [SerializeField] private Vector2 fallbackBoundsMin = new Vector2(-14f, -14f);
        [SerializeField] private Vector2 fallbackBoundsMax = new Vector2(14f, 14f);
        [SerializeField] private float fallbackDefaultDistance = 10.5f;
        [SerializeField] private float fallbackDefaultYaw = 0f;

        // Desired state
        private Vector3 _targetPivot;
        private float _targetDistance;
        private float _targetYaw;
        private float _targetPitch;
        private float _manualPitchOffset;
        private float _followPitchOverride;
        private float _targetFov;

        // Smoothed live state
        private Vector3 _currentPivot;
        private float _currentDistance;
        private float _currentYaw;
        private float _currentPitch;
        private float _currentFov;

        // Follow mode
        private ICameraFollowTarget _followTarget;
        private float _savedDioramaDistance;
        private float _savedDioramaYaw;

        // First-Person pure-observation mode (no player movement control)
        private const float FirstPersonFov = 68f;
        private const float FirstPersonNearClip = 0.05f;
        private const float FirstPersonMinEyeY = 0.35f;
        private const float FirstPersonMaxYawOffset = 85f;
        private const float FirstPersonMinPitchOffset = -22f;
        private const float FirstPersonMaxPitchOffset = 38f;
        private const float FirstPersonProbeRadius = 0.13f;
        private readonly RaycastHit[] _fpColHits = new RaycastHit[32];
        private readonly Collider[] _fpOverlapCols = new Collider[32];
        private SphereCollider _fpProbeCollider;
        private bool _hasLastSafeFpEyePos;
        private Vector3 _lastSafeFpEyePos;
        [Header("First-Person Comfort")]
        [SerializeField, Range(0f, 1.5f)] private float firstPersonMotionComfortScale = 1f;
        private IFirstPersonViewTarget _firstPersonTarget;
        private bool _hasSavedDioramaPoseForFp;
        private Vector3 _savedFpDioramaPivot;
        private float _savedFpDioramaDistance;
        private float _savedFpDioramaYaw;
        private float _savedFpDioramaPitch;
        private float _savedNearClipPlane = 0.2f;
        private bool _hasSavedNearClip;
        private Vector3 _fpCurrentEyePos;
        private Vector3 _fpMotionPosition;
        private Vector3 _fpMotionEuler;
        private float _fpCurrentYaw;
        private float _fpCurrentPitch;
        private float _fpLookYawOffset;
        private float _fpLookPitchOffset;
        private bool _fpRightLooking;
        private Vector2 _fpLastLookMousePos;

        // Drag pan state
        private const float PanDragThresholdSquared = 6f * 6f;
        private const float PanGlideDamping = 10f;
        private bool _isGroundDragging;
        private bool _leftPanPending;
        private bool _isLeftGroundDragging;
        private Vector2 _leftPanDownPos;
        private Vector2 _lastPanMousePos;
        private Vector3 _panVelocity;
        private int _orbitButton = -1;
        private Vector2 _lastOrbitMousePos;

        // Double-click detection
        private float _lastLeftClickTime = -10f;
        private Vector2 _lastLeftClickPos;
        private readonly RaycastHit[] _followHits = new RaycastHit[32];

        private bool _initialized;
        private bool _eventsBound;
        private Vector2? _boundsMinOverride;
        private Vector2? _boundsMaxOverride;
        private float _maxDistanceOverride = -1f;
        private float _minManualPitchOverride = -1f;
        private float _maxManualPitchOverride = -1f;
        private float _dioramaFovOverride = -1f;
        private UnityEngine.Camera _uiOverlayCamera;

        // S9 Cinematic Orbit mode (driven via M0_Core.CameraCinematicOrbitRequestEvent)
        private bool _isCinematicOrbit;
        private Vector3 _cinematicPivot;
        private float _cinematicDistance = 26f;
        private float _cinematicPitch = 24f;
        private float _cinematicAngularSpeed = 18f;
        private TownCameraSavePose _preCinematicPose;

        public UnityEngine.Camera ControlledCamera => targetCamera;
        public bool IsFollowing => _followTarget != null && _followTarget.FollowTransform != null;
        public bool IsFirstPersonView => _firstPersonTarget != null && _firstPersonTarget.FollowTransform != null;
        public bool IsCinematicOrbit => _isCinematicOrbit;
        public ICameraFollowTarget CurrentFollowTarget => _followTarget;
        public IFirstPersonViewTarget CurrentFirstPersonTarget => _firstPersonTarget;
        public float FirstPersonLookYawOffset => _fpLookYawOffset;
        public float FirstPersonLookPitchOffset => _fpLookPitchOffset;
        public float FirstPersonMotionComfortScale
        {
            get => firstPersonMotionComfortScale;
            set => firstPersonMotionComfortScale = Mathf.Clamp(value, 0f, 1.5f);
        }
        public Vector3 PivotPosition => _currentPivot;
        public float CurrentDistance => _currentDistance;
        public float CurrentYaw => _currentYaw;
        public float CurrentPitch => _currentPitch;
        public float CurrentFov => _currentFov;
        public bool InputEnabled { get; set; } = true;
        public Func<Vector2, bool> PointerOverUIChecker { get; set; }
        public Func<Vector2, bool> LeftDragPanBlocker { get; set; }
        public bool IsLeftPanDragging => _isLeftGroundDragging;
        public bool AllowResetHotkey { get; set; } = true;
        public bool AllowEscapeStopFollow { get; set; } = true;
        public bool AllowDoubleClickFollow { get; set; } = true;

        private float MinDistance => config != null ? config.minDistance : 4.5f;
        private float MaxDistance => _maxDistanceOverride > 0f ? Mathf.Max(MinDistance, _maxDistanceOverride) : (config != null ? config.maxDistance : 26f);
        private float ZoomInPitch => config != null ? config.zoomInPitch : 30f;
        private float ZoomOutPitch => config != null ? config.zoomOutPitch : 48f;
        private float MinManualPitch => _minManualPitchOverride > 0f ? _minManualPitchOverride : (config != null ? config.minManualPitch : 18f);
        private float MaxManualPitch => _maxManualPitchOverride > 0f ? _maxManualPitchOverride : (config != null ? config.maxManualPitch : 65f);
        private float DioramaFov => _dioramaFovOverride > 0f ? _dioramaFovOverride : (config != null ? config.dioramaFov : 35f);
        private float FollowFov => config != null ? config.followFov : 33f;
        private Vector2 BoundsMin => _boundsMinOverride ?? (config != null ? config.boundsMin : fallbackBoundsMin);
        private Vector2 BoundsMax => _boundsMaxOverride ?? (config != null ? config.boundsMax : fallbackBoundsMax);
        private float KeyboardPanSpeed => config != null ? config.keyboardPanSpeed : 12f;
        private float KeyboardRotateSpeed => config != null ? config.keyboardRotateSpeed : 95f;
        private float ScrollZoomSensitivity => config != null ? config.scrollZoomSensitivity : 4.5f;
        private float MouseOrbitSensitivity => config != null ? config.mouseOrbitSensitivity : 0.28f;
        private float MousePitchSensitivity => config != null ? config.mousePitchSensitivity : 0.22f;
        private float FollowDistance => config != null ? config.followDistance : 3.2f;
        private float FollowPitch => config != null ? config.followPitch : 17f;
        private float DoubleClickMaxInterval => config != null ? config.doubleClickMaxInterval : 0.32f;
        private float DoubleClickMaxPixelDrift => config != null ? config.doubleClickMaxPixelDrift : 18f;
        private LayerMask FollowRaycastMask => config != null ? config.followRaycastMask : ~0;
        private float PosDamping => config != null ? config.positionDamping : 10f;
        private float ZoomDamping => config != null ? config.zoomDamping : 11f;
        private float RotDamping => config != null ? config.rotationDamping : 12f;
        private float FovDamping => config != null ? config.fovDamping : 9f;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            BindEvents();
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(FollowPoint,Vector4.zero);
            ClearMouseGestures();
            if (_firstPersonTarget != null) StopFirstPersonView(false);
            if (_isCinematicOrbit)
            {
                _isCinematicOrbit = false;
                if (_preCinematicPose.hasPose)
                {
                    _targetPivot = ClampPivot(_preCinematicPose.pivot);
                    _targetDistance = Mathf.Clamp(_preCinematicPose.distance, MinDistance, MaxDistance);
                    _targetYaw = _preCinematicPose.yaw;
                    _targetPitch = Mathf.Clamp(_preCinematicPose.pitch, MinManualPitch, MaxManualPitch);
                    _manualPitchOffset = _targetPitch - ComputeBasePitch(_targetDistance);
                    _targetFov = DioramaFov;
                }
            }
            UnbindEvents();
        }

        private void OnDestroy()
        {
            if (_firstPersonTarget != null) StopFirstPersonView(false);
            DestroyFirstPersonProbeCollider();
            UnbindEvents();
        }

        public void BindEvents()
        {
            if (_eventsBound) return;
            EventBus.Subscribe<CameraFollowRequestedEvent>(OnFollowRequested);
            EventBus.Subscribe<CameraCinematicOrbitRequestEvent>(OnCinematicOrbitRequested);
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
            TownSaveServiceRegistry.RegisterCamera(this);
            _eventsBound = true;
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null) ApplyZoneBounds(zones.CurrentWorldMin, zones.CurrentWorldMax, zones.UnlockedTier);
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            EventBus.Unsubscribe<CameraFollowRequestedEvent>(OnFollowRequested);
            EventBus.Unsubscribe<CameraCinematicOrbitRequestEvent>(OnCinematicOrbitRequested);
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
            TownSaveServiceRegistry.UnregisterCamera(this);
            _eventsBound = false;
        }

        public void SetBounds(Vector2 min, Vector2 max, float maxDistance = -1f)
        {
            _boundsMinOverride = min;
            _boundsMaxOverride = max;
            if (maxDistance > 0f) _maxDistanceOverride = maxDistance;
            if (_initialized && !IsFollowing)
            {
                _targetPivot = ClampPivot(_targetPivot);
                _targetDistance = Mathf.Clamp(_targetDistance, MinDistance, MaxDistance);
            }
        }

        public void SetDioramaFov(float fov)
        {
            _dioramaFovOverride = Mathf.Clamp(fov, 26f, 52f);
            if (_initialized && !IsFollowing)
            {
                _targetFov = DioramaFov;
                _currentFov = _targetFov;
                ApplyPoseToCamera();
            }
        }

        public void SetPitchLimits(float minPitch, float maxPitch)
        {
            _minManualPitchOverride = Mathf.Clamp(minPitch, 4f, 45f);
            _maxManualPitchOverride = Mathf.Clamp(maxPitch, _minManualPitchOverride + 5f, 80f);
            if (_initialized)
            {
                _targetPitch = Mathf.Clamp(_targetPitch, MinManualPitch, MaxManualPitch);
                _currentPitch = Mathf.Clamp(_currentPitch, MinManualPitch, MaxManualPitch);
            }
        }

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ApplyZoneBounds(evt.WorldMin, evt.WorldMax, evt.UnlockedTier);

        private void ApplyZoneBounds(Vector2 min, Vector2 max, int tier)
        {
            Vector2 inset = Vector2.Min(Vector2.one * 2f, (max - min) * 0.5f);
            float span = Mathf.Max(max.x - min.x, max.y - min.y);
            float maxDist = Mathf.Max(58f + (tier - 1) * 14f, span * 0.72f);
            SetBounds(min + inset, max - inset, maxDist);
        }

        public void EnsureInitialized()
        {
            BindEvents();
            if (_initialized) return;

            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>();
                if (targetCamera == null) targetCamera = GetComponentInChildren<UnityEngine.Camera>();
                if (targetCamera == null) targetCamera = UnityEngine.Camera.main;
            }

            _targetPivot = ClampPivot(Vector3.zero);
            _targetDistance = Mathf.Clamp(
                config != null ? config.defaultDistance : fallbackDefaultDistance,
                MinDistance,
                MaxDistance);
            _targetYaw = config != null ? config.defaultYaw : fallbackDefaultYaw;
            _manualPitchOffset = 0f;
            _followPitchOverride = FollowPitch;
            _targetPitch = ComputeDioramaPitch(_targetDistance);
            _targetFov = DioramaFov;

            _savedDioramaDistance = _targetDistance;
            _savedDioramaYaw = _targetYaw;

            SnapImmediate();
            _initialized = true;
        }

        public void SetConfig(TownCameraConfig newConfig)
        {
            config = newConfig;
            _initialized = false;
            EnsureInitialized();
        }

        private void LateUpdate()
        {
            EnsureInitialized();

            if (_firstPersonTarget != null)
            {
                bool deadTarget = (_firstPersonTarget is UnityEngine.Object fpObj && fpObj == null) ||
                                  _firstPersonTarget.FollowTransform == null ||
                                  !_firstPersonTarget.FollowTransform.gameObject.activeInHierarchy;
                if (deadTarget)
                {
                    StopFirstPersonView(false);
                }
                else
                {
                    float dt = Time.unscaledDeltaTime;
                    if (InputEnabled && !_isCinematicOrbit)
                    {
                        HandleFirstPersonObservationInput(dt);
                    }
                    else
                    {
                        _fpRightLooking = false;
                    }
                    if (_firstPersonTarget != null &&
                        !(_firstPersonTarget is UnityEngine.Object fpObjAfter && fpObjAfter == null) &&
                        _firstPersonTarget.FollowTransform != null)
                    {
                        StepFirstPersonInternal(dt, snap: false);
                        return;
                    }
                }
            }

            if (InputEnabled && !_isCinematicOrbit)
            {
                float dt = Time.unscaledDeltaTime;
                bool keyboardPanning = HandleKeyboardInput(dt);
                HandleMouseInput(dt, keyboardPanning);
            }
            else
            {
                ClearMouseGestures();
            }

            UpdateTargetValues();
            ApplySmoothTransform(Time.unscaledDeltaTime);
            UpdateFollowCutaway();
        }

        private void HandleDoubleClickFollow(Vector2 mousePos)
        {
            if (!AllowDoubleClickFollow) return;

            float now = Time.unscaledTime;
            bool isDoubleClick = (now - _lastLeftClickTime) <= DoubleClickMaxInterval &&
                                 Vector2.Distance(mousePos, _lastLeftClickPos) <= DoubleClickMaxPixelDrift;

            _lastLeftClickTime = now;
            _lastLeftClickPos = mousePos;

            if (!isDoubleClick || targetCamera == null) return;

            Ray ray = targetCamera.ScreenPointToRay(mousePos);
            int count = Physics.RaycastNonAlloc(ray, _followHits, 200f, FollowRaycastMask, QueryTriggerInteraction.Collide);
            ICameraFollowTarget bestTarget = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider col = _followHits[i].collider;
                if (col == null) continue;
                var followable = col.GetComponentInParent<ICameraFollowTarget>();
                if (followable != null && _followHits[i].distance < bestDist)
                {
                    bestDist = _followHits[i].distance;
                    bestTarget = followable;
                }
            }
            if (bestTarget != null)
            {
                StartFollow(bestTarget);
            }
        }

        private bool HandleKeyboardInput(float dt)
        {
            // Pan input (WASD + Arrow Keys)
            float h = 0f;
            float v = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;

            bool keyboardPanning = Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f;
            if (keyboardPanning)
            {
                EndWatch(false);
                if (IsFollowing) StopFollow();

                Quaternion yawRot = Quaternion.Euler(0f, _targetYaw, 0f);
                Vector3 forwardFlat = yawRot * Vector3.forward;
                Vector3 rightFlat = yawRot * Vector3.right;
                Vector3 moveDir = (forwardFlat * v + rightFlat * h).normalized;

                // Scale pan speed gracefully with zoom distance across huge expanded valley maps
                float maxZoomScale = Mathf.Max(2.55f, MaxDistance / 34f);
                float zoomScale = Mathf.Lerp(0.60f, maxZoomScale, GetZoomNormalized());
                _targetPivot = ClampPivot(_targetPivot + moveDir * (KeyboardPanSpeed * zoomScale * dt));
            }

            // Yaw rotation (Q / E)
            float rotInput = 0f;
            if (Input.GetKey(KeyCode.Q)) rotInput -= 1f;
            if (Input.GetKey(KeyCode.E)) rotInput += 1f;
            if (Mathf.Abs(rotInput) > 0.01f)
            {
                EndWatch(false);
                _targetYaw += rotInput * KeyboardRotateSpeed * dt;
            }

            // Escape exits follow mode
            if (AllowEscapeStopFollow && Input.GetKeyDown(KeyCode.Escape) && IsFollowing)
            {
                StopFollow();
            }

            // R resets camera to default oblique angle (unless disabled e.g. during build rotation)
            if (AllowResetHotkey && Input.GetKeyDown(KeyCode.R))
            {
                ResetToHomeView();
            }
            return keyboardPanning;
        }

        private void HandleMouseInput(float dt, bool keyboardPanning)
        {
            Vector2 mousePos = Input.mousePosition;
            bool overUi = PointerOverUIChecker?.Invoke(mousePos) == true;

            // Scroll wheel zoom (blocked when hovering scrollable UI panels)
            float scroll = Input.mouseScrollDelta.y;
            if (!overUi && Mathf.Abs(scroll) > 0.001f)
            {
                if (IsFollowing || (IsWatching && _targetDistance < MinDistance))
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * (ScrollZoomSensitivity * 0.35f), 2.1f, 6.5f);
                }
                else
                {
                    float zoomStep = ScrollZoomSensitivity * Mathf.Clamp(_targetDistance / 28f, 0.85f, 3.0f);
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * zoomStep, MinDistance, MaxDistance);
                }
            }

            bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool leftDown = Input.GetMouseButtonDown(0);
            bool rightDown = Input.GetMouseButtonDown(1);
            bool middleDown = Input.GetMouseButtonDown(2);
            if (leftDown || rightDown || middleDown || keyboardPanning) _panVelocity = Vector3.zero;

            if (_orbitButton >= 0 && !Input.GetMouseButton(_orbitButton)) _orbitButton = -1;
            if (!Input.GetMouseButton(1)) _isGroundDragging = false;

            if (!overUi && (middleDown || rightDown))
            {
                bool orbit = middleDown || altHeld || IsFollowing;
                _orbitButton = orbit ? (middleDown ? 2 : 1) : -1;
                _isGroundDragging = !orbit;
                _leftPanPending = false;
                _isLeftGroundDragging = false;
                _lastOrbitMousePos = mousePos;
                _lastPanMousePos = mousePos;
                _lastLeftClickTime = float.NegativeInfinity;
            }

            if (leftDown)
            {
                bool canStart = !overUi && _orbitButton < 0 && !_isGroundDragging;
                if (canStart) HandleDoubleClickFollow(mousePos);
                else _lastLeftClickTime = float.NegativeInfinity;
                _leftPanPending = canStart && LeftDragPanBlocker?.Invoke(mousePos) != true;
                if (_leftPanPending)
                {
                    _leftPanDownPos = mousePos;
                    _lastPanMousePos = mousePos;
                }
            }

            if (_leftPanPending || _isLeftGroundDragging)
            {
                if (LeftDragPanBlocker?.Invoke(mousePos) == true)
                {
                    _leftPanPending = false;
                    _isLeftGroundDragging = false;
                    _panVelocity = Vector3.zero;
                }
                else if (!Input.GetMouseButton(0))
                {
                    _leftPanPending = false;
                    _isLeftGroundDragging = false;
                }
                else if (_leftPanPending && (mousePos - _leftPanDownPos).sqrMagnitude > PanDragThresholdSquared)
                {
                    _leftPanPending = false;
                    _isLeftGroundDragging = true;
                    _lastLeftClickTime = float.NegativeInfinity;
                    if (IsFollowing) StopFollow();
                }
            }

            if (_orbitButton >= 0)
            {
                Vector2 delta = mousePos - _lastOrbitMousePos;
                _lastOrbitMousePos = mousePos;
                AdjustAngle(delta.x * MouseOrbitSensitivity, -delta.y * MousePitchSensitivity);
            }
            else if (_isGroundDragging || _isLeftGroundDragging)
            {
                PanFromMouseDelta(mousePos, dt);
                if (keyboardPanning || leftDown || rightDown || middleDown) _panVelocity = Vector3.zero;
            }
            else if (!IsFollowing && _panVelocity.sqrMagnitude > 0.01f)
            {
                float decay = Mathf.Exp(-PanGlideDamping * dt);
                Vector3 desired = _targetPivot + _panVelocity * ((1f - decay) / PanGlideDamping);
                _targetPivot = ClampPivot(desired);
                _panVelocity *= decay;
                if (_targetPivot.x != desired.x) _panVelocity.x = 0f;
                if (_targetPivot.z != desired.z) _panVelocity.z = 0f;
            }
            else
            {
                _panVelocity = Vector3.zero;
            }
        }

        private void PanFromMouseDelta(Vector2 mousePos, float dt)
        {
            EndWatch(false);
            Vector3 appliedDelta = Vector3.zero;
            // Both rays use the camera pose from before this frame's smoothing step.
            if (TryRaycastGround(_lastPanMousePos, out Vector3 prevWorld) && TryRaycastGround(mousePos, out Vector3 curWorld))
            {
                Vector3 worldDelta = prevWorld - curWorld;
                worldDelta.y = 0f;
                worldDelta = Vector3.ClampMagnitude(worldDelta, Mathf.Max(1f, _currentDistance * 0.2f));
                Vector3 nextPivot = ClampPivot(_targetPivot + worldDelta);
                appliedDelta = nextPivot - _targetPivot;
                _targetPivot = nextPivot;
            }
            _lastPanMousePos = mousePos;

            if (dt > 0f)
            {
                float maxVel = Mathf.Max(40f, _currentDistance * 0.9f);
                Vector3 sampleVelocity = Vector3.ClampMagnitude(appliedDelta / dt, maxVel);
                _panVelocity = Vector3.Lerp(_panVelocity, sampleVelocity, 1f - Mathf.Exp(-20f * dt));
            }
        }

        private void ClearMouseGestures()
        {
            _isGroundDragging = false;
            _leftPanPending = false;
            _isLeftGroundDragging = false;
            _orbitButton = -1;
            _fpRightLooking = false;
            _panVelocity = Vector3.zero;
            _lastLeftClickTime = float.NegativeInfinity;
        }

        private void HandleFirstPersonObservationInput(float dt)
        {
            // Pure observation: strictly ignore WASD/Arrows/Q/E/R/Scroll/LeftDrag/DoubleClick.
            if (AllowEscapeStopFollow && Input.GetKeyDown(KeyCode.Escape))
            {
                StopFirstPersonView(false);
                return;
            }

            Vector2 mousePos = Input.mousePosition;
            bool overUi = PointerOverUIChecker?.Invoke(mousePos) == true;

            if (!Input.GetMouseButton(1)) _fpRightLooking = false;
            if (!overUi && Input.GetMouseButtonDown(1))
            {
                _fpRightLooking = true;
                _fpLastLookMousePos = mousePos;
            }

            if (_fpRightLooking)
            {
                Vector2 delta = mousePos - _fpLastLookMousePos;
                _fpLastLookMousePos = mousePos;
                _fpLookYawOffset = Mathf.Clamp(
                    _fpLookYawOffset + delta.x * MouseOrbitSensitivity,
                    -FirstPersonMaxYawOffset,
                    FirstPersonMaxYawOffset);
                _fpLookPitchOffset = Mathf.Clamp(
                    _fpLookPitchOffset - delta.y * MousePitchSensitivity,
                    FirstPersonMinPitchOffset,
                    FirstPersonMaxPitchOffset);
            }
            else if (dt > 0f)
            {
                float spring = 1f - Mathf.Exp(-2.2f * dt);
                _fpLookYawOffset = Mathf.Lerp(_fpLookYawOffset, 0f, spring);
                _fpLookPitchOffset = Mathf.Lerp(_fpLookPitchOffset, 0f, spring);
            }
        }

        private void ComputeFirstPersonDesiredPose(out Vector3 eyePos, out float baseYaw)
        {
            Transform follow = _firstPersonTarget.FollowTransform;
            Transform anchor = _firstPersonTarget.FirstPersonEyeAnchor != null
                ? _firstPersonTarget.FirstPersonEyeAnchor
                : follow;
            Vector3 desired = anchor.position + follow.rotation * _firstPersonTarget.FirstPersonEyeLocalOffset;
            if (desired.y < FirstPersonMinEyeY) desired.y = FirstPersonMinEyeY;
            eyePos = desired;

            Vector3 fwd = follow.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            else fwd.Normalize();
            baseYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        }

        private void StepFirstPersonInternal(float dt, bool snap)
        {
            if (_firstPersonTarget == null ||
                (_firstPersonTarget is UnityEngine.Object fpObj && fpObj == null) ||
                _firstPersonTarget.FollowTransform == null ||
                targetCamera == null)
            {
                if (_firstPersonTarget != null) StopFirstPersonView(false);
                return;
            }

            FirstPersonViewContext.IsFirstPersonActive = true;
            FirstPersonViewContext.ActiveTargetTransform = _firstPersonTarget.FollowTransform;

            ComputeFirstPersonDesiredPose(out Vector3 desiredEye, out float desiredYaw);
            float desiredPitch = Mathf.Clamp(6f + _fpLookPitchOffset, FirstPersonMinPitchOffset, FirstPersonMaxPitchOffset);

            if (snap || dt <= 0f)
            {
                _fpCurrentEyePos = desiredEye;
                _fpCurrentYaw = desiredYaw;
                _fpCurrentPitch = desiredPitch;
                _currentFov = FirstPersonFov;
            }
            else
            {
                float alphaH = 1f - Mathf.Exp(-22f * dt);
                float alphaY = 1f - Mathf.Exp(-7.5f * dt);
                float alphaYaw = 1f - Mathf.Exp(-8.5f * dt);
                float alphaPitch = 1f - Mathf.Exp(-14f * dt);
                float alphaFov = 1f - Mathf.Exp(-FovDamping * dt);

                _fpCurrentEyePos.x = Mathf.Lerp(_fpCurrentEyePos.x, desiredEye.x, alphaH);
                _fpCurrentEyePos.z = Mathf.Lerp(_fpCurrentEyePos.z, desiredEye.z, alphaH);
                _fpCurrentEyePos.y = Mathf.Max(FirstPersonMinEyeY, Mathf.Lerp(_fpCurrentEyePos.y, desiredEye.y, alphaY));
                _fpCurrentYaw = Mathf.LerpAngle(_fpCurrentYaw, desiredYaw, alphaYaw);
                _fpCurrentPitch = Mathf.Lerp(_fpCurrentPitch, desiredPitch, alphaPitch);
                _currentFov = Mathf.Lerp(_currentFov, FirstPersonFov, alphaFov);
            }

            _firstPersonTarget.GetFirstPersonCameraMotionOffset(out Vector3 motionLocalPos, out Vector3 motionLocalEuler);
            float comfortScale = Mathf.Clamp(firstPersonMotionComfortScale, 0f, 1.5f);
            // Gait, reach and work use different motion phases. Blend just the procedural
            // offsets before collision resolution. Mouse look stays immediate, and a new
            // target starts with its own pose instead of inheriting the previous bob.
            float motionBlend = snap || dt <= 0f ? 1f : 1f - Mathf.Exp(-15f * dt);
            _fpMotionPosition = Vector3.Lerp(_fpMotionPosition, motionLocalPos, motionBlend);
            _fpMotionEuler = Vector3.Lerp(_fpMotionEuler, motionLocalEuler, motionBlend);
            motionLocalPos = _fpMotionPosition * comfortScale;
            motionLocalEuler = _fpMotionEuler * comfortScale;

            float finalYaw = _fpCurrentYaw + _fpLookYawOffset + motionLocalEuler.y;
            float finalPitch = Mathf.Clamp(_fpCurrentPitch + motionLocalEuler.x, -40f, 55f);
            float finalRoll = motionLocalEuler.z;
            Quaternion rot = Quaternion.Euler(finalPitch, finalYaw, finalRoll);

            Vector3 camWorldPos = _fpCurrentEyePos + rot * motionLocalPos;
            camWorldPos = ResolveFirstPersonCameraCollision(_firstPersonTarget.FollowTransform, camWorldPos);
            if (camWorldPos.y < FirstPersonMinEyeY) camWorldPos.y = FirstPersonMinEyeY;

            targetCamera.transform.position = camWorldPos;
            targetCamera.transform.rotation = rot;
            targetCamera.fieldOfView = _currentFov;

            _currentPivot = camWorldPos;
            _currentYaw = finalYaw;
            _currentPitch = finalPitch;

            _firstPersonTarget.UpdateFirstPersonPresentation(camWorldPos, rot, snap ? 0f : dt);

            if (_uiOverlayCamera == null && targetCamera.transform.childCount > 0)
            {
                var child = targetCamera.transform.Find("UI Overlay Camera");
                if (child != null) _uiOverlayCamera = child.GetComponent<UnityEngine.Camera>();
            }
            if (_uiOverlayCamera != null)
            {
                _uiOverlayCamera.fieldOfView = _currentFov;
            }
        }

        private SphereCollider EnsureFirstPersonProbeCollider()
        {
            if (_fpProbeCollider != null) return _fpProbeCollider;
            var go = new GameObject("_FP_CamDepenetrationProbe")
            {
                hideFlags = HideFlags.HideAndDontSave,
                layer = 2 // Ignore Raycast
            };
            go.transform.position = new Vector3(0f, -9999f, 0f);
            _fpProbeCollider = go.AddComponent<SphereCollider>();
            _fpProbeCollider.radius = FirstPersonProbeRadius;
            _fpProbeCollider.isTrigger = true;
            return _fpProbeCollider;
        }

        private void DestroyFirstPersonProbeCollider()
        {
            if (_fpProbeCollider == null) return;
            GameObject go = _fpProbeCollider.gameObject;
            _fpProbeCollider = null;
            if (go != null)
            {
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
        }

        private bool ShouldIgnoreFirstPersonCollision(Collider col, Transform ownerRoot)
        {
            if (col == null || !col.enabled || col.isTrigger) return true;
            if (col == _fpProbeCollider) return true;
            if (ownerRoot != null && (col.transform == ownerRoot || col.transform.IsChildOf(ownerRoot))) return true;
            // Skip oversized root click-picking building boxes; actual walls/doors/furniture use child CamProxy_* colliders.
            if (col.GetComponent<ITownBuilding>() != null) return true;

            string colName = col.name;
            if (colName.IndexOf("PickProxy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                colName.IndexOf("ClickPick", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // Ignore oversized root bridge click-picking boxes while preserving thin bridge deck & side rails (P1-03 / P1-11).
            if (col is BoxCollider &&
                !colName.StartsWith("NavPier_", StringComparison.Ordinal) &&
                !colName.StartsWith("CamProxy_", StringComparison.Ordinal) &&
                colName.IndexOf("Rail", StringComparison.OrdinalIgnoreCase) < 0 &&
                colName.IndexOf("Deck", StringComparison.OrdinalIgnoreCase) < 0 &&
                (colName.IndexOf("BrookBridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 col.transform.Find("E_Terrain_BrookBridge") != null) &&
                col.bounds.size.y > 0.30f)
            {
                return true;
            }

            return false;
        }

        private bool HasBlockingOverlap(Vector3 point, float radius, Transform ownerRoot)
        {
            int count = Physics.OverlapSphereNonAlloc(point, radius, _fpOverlapCols, ~0, QueryTriggerInteraction.Ignore);
            Collider[] cols = _fpOverlapCols;
            if (count == _fpOverlapCols.Length)
            {
                cols = Physics.OverlapSphere(point, radius, ~0, QueryTriggerInteraction.Ignore);
                count = cols.Length;
            }
            for (int i = 0; i < count; i++)
            {
                if (!ShouldIgnoreFirstPersonCollision(cols[i], ownerRoot)) return true;
            }
            return false;
        }

        private Vector3 DepenetratePoint(Vector3 pos, Vector3 anchorFallback, float radius, Transform ownerRoot, int maxIterations)
        {
            SphereCollider probe = EnsureFirstPersonProbeCollider();
            probe.radius = radius;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                int count = Physics.OverlapSphereNonAlloc(pos, radius, _fpOverlapCols, ~0, QueryTriggerInteraction.Ignore);
                Collider[] cols = _fpOverlapCols;
                if (count == _fpOverlapCols.Length)
                {
                    cols = Physics.OverlapSphere(pos, radius, ~0, QueryTriggerInteraction.Ignore);
                    count = cols.Length;
                }

                bool movedAny = false;
                for (int i = 0; i < count; i++)
                {
                    Collider col = cols[i];
                    if (ShouldIgnoreFirstPersonCollision(col, ownerRoot)) continue;

                    bool resolvedByPenetration = false;
                    bool isNonConvexMesh = col is MeshCollider mc && !mc.convex;
                    if (!isNonConvexMesh &&
                        Physics.ComputePenetration(
                            probe, pos, Quaternion.identity,
                            col, col.transform.position, col.transform.rotation,
                            out Vector3 sepDir, out float sepDist))
                    {
                        if (sepDist > 0.0001f && sepDir.sqrMagnitude > 1e-6f)
                        {
                            float step = Mathf.Min(0.45f, sepDist + 0.002f);
                            pos += sepDir.normalized * step;
                            movedAny = true;
                            resolvedByPenetration = true;
                        }
                    }

                    if (!resolvedByPenetration)
                    {
                        // Non-convex MeshCollider or degenerate overlap fallback toward safe anchor
                        Vector3 toAnchor = anchorFallback - pos;
                        float toLen = toAnchor.magnitude;
                        if (toLen > 0.001f)
                        {
                            pos += (toAnchor / toLen) * Mathf.Min(radius * 0.75f, toLen);
                            movedAny = true;
                        }
                    }
                }

                if (!movedAny) break;
            }

            return pos;
        }

        private Vector3 ResolveFirstPersonCameraCollision(Transform ownerRoot, Vector3 desiredPos)
        {
            if (ownerRoot == null) return desiredPos;

            Vector3 safeHeadCenter = ownerRoot.position + Vector3.up * Mathf.Max(FirstPersonMinEyeY, 0.62f);
            Vector3 anchor = safeHeadCenter;
            if (HasBlockingOverlap(anchor, 0.11f, ownerRoot))
            {
                Vector3 fallbackRef = _hasLastSafeFpEyePos && Vector3.Distance(_lastSafeFpEyePos, safeHeadCenter) <= 1.25f
                    ? _lastSafeFpEyePos
                    : safeHeadCenter + Vector3.up * 0.18f;
                anchor = DepenetratePoint(anchor, fallbackRef, 0.11f, ownerRoot, maxIterations: 4);
                if (HasBlockingOverlap(anchor, 0.10f, ownerRoot) &&
                    _hasLastSafeFpEyePos &&
                    Vector3.Distance(_lastSafeFpEyePos, safeHeadCenter) <= 1.25f &&
                    !HasBlockingOverlap(_lastSafeFpEyePos, 0.10f, ownerRoot))
                {
                    anchor = _lastSafeFpEyePos;
                }
            }

            Vector3 delta = desiredPos - anchor;
            float dist = delta.magnitude;
            Vector3 resolved = desiredPos;

            if (dist >= 0.015f)
            {
                Vector3 dir = delta / dist;
                int count = Physics.SphereCastNonAlloc(
                    anchor,
                    FirstPersonProbeRadius,
                    dir,
                    _fpColHits,
                    dist,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                RaycastHit[] hits = _fpColHits;
                if (count == _fpColHits.Length)
                {
                    hits = Physics.SphereCastAll(anchor, FirstPersonProbeRadius, dir, dist, ~0, QueryTriggerInteraction.Ignore);
                    count = hits.Length;
                }

                float bestDist = dist;
                for (int i = 0; i < count; i++)
                {
                    var hit = hits[i];
                    if (ShouldIgnoreFirstPersonCollision(hit.collider, ownerRoot)) continue;
                    if (hit.distance < bestDist)
                    {
                        bestDist = hit.distance;
                    }
                }

                if (bestDist < dist)
                {
                    resolved = anchor + dir * Mathf.Max(0f, bestDist - 0.03f);
                }
            }

            resolved = DepenetratePoint(resolved, anchor, FirstPersonProbeRadius, ownerRoot, maxIterations: 5);

            // Last-known-safe eye position fallback if deeply wedged in a multi-collider corner
            if (HasBlockingOverlap(resolved, FirstPersonProbeRadius * 0.80f, ownerRoot))
            {
                if (!HasBlockingOverlap(anchor, FirstPersonProbeRadius * 0.80f, ownerRoot))
                {
                    resolved = anchor;
                }
                else if (_hasLastSafeFpEyePos &&
                         Vector3.Distance(_lastSafeFpEyePos, desiredPos) <= 1.50f &&
                         !HasBlockingOverlap(_lastSafeFpEyePos, FirstPersonProbeRadius * 0.80f, ownerRoot))
                {
                    resolved = _lastSafeFpEyePos;
                }
            }
            else
            {
                _lastSafeFpEyePos = resolved;
                _hasLastSafeFpEyePos = true;
            }

            return resolved;
        }

        private void UpdateTargetValues()
        {
            if (_isCinematicOrbit)
            {
                _targetPivot = _cinematicPivot;
                _targetDistance = Mathf.Clamp(_cinematicDistance, MinDistance, Mathf.Max(MaxDistance, 45f));
                _targetPitch = Mathf.Clamp(_cinematicPitch, 10f, 55f);
                _targetYaw += _cinematicAngularSpeed * Time.unscaledDeltaTime;
                _targetFov = DioramaFov;
                return;
            }

            if (IsWatching)
            {
                _targetPitch = _watchPitch;
                _targetFov = DioramaFov;
                return;
            }
            if (IsFollowing)
            {
                _targetPivot = _followTarget.FollowTransform.position + _followTarget.FollowOffset;
                _targetPitch = _followPitchOverride;
                _targetFov = FollowFov;
            }
            else
            {
                if (_followTarget != null)
                {
                    // Target was destroyed; gracefully restore diorama mode
                    StopFollow();
                }

                _targetPivot = ClampPivot(_targetPivot);
                _targetPitch = ComputeDioramaPitch(_targetDistance);
                _targetFov = DioramaFov;
            }
        }

        private void ApplySmoothTransform(float dt)
        {
            if (targetCamera == null) return;

            float posAlpha = 1f - Mathf.Exp(-PosDamping * Mathf.Max(dt, 0f));
            float zoomAlpha = 1f - Mathf.Exp(-ZoomDamping * Mathf.Max(dt, 0f));
            float rotAlpha = 1f - Mathf.Exp(-RotDamping * Mathf.Max(dt, 0f));
            float fovAlpha = 1f - Mathf.Exp(-FovDamping * Mathf.Max(dt, 0f));

            _currentPivot = Vector3.Lerp(_currentPivot, _targetPivot, posAlpha);
            _currentDistance = Mathf.Lerp(_currentDistance, _targetDistance, zoomAlpha);
            _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, rotAlpha);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, rotAlpha);
            _currentFov = Mathf.Lerp(_currentFov, _targetFov, fovAlpha);

            ApplyPoseToCamera();
        }

        private void ApplyPoseToCamera()
        {
            if (targetCamera == null) return;

            Quaternion rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, 0f, -_currentDistance);

            Vector3 camPos = _currentPivot + offset;
            if (camPos.y < 1.8f) camPos.y = 1.8f;
            targetCamera.transform.position = camPos;
            targetCamera.transform.rotation = rotation;
            targetCamera.fieldOfView = _currentFov;

            if (_uiOverlayCamera == null && targetCamera.transform.childCount > 0)
            {
                var child = targetCamera.transform.Find("UI Overlay Camera");
                if (child != null) _uiOverlayCamera = child.GetComponent<UnityEngine.Camera>();
            }
            if (_uiOverlayCamera != null)
            {
                _uiOverlayCamera.fieldOfView = _currentFov;
            }
        }

        private void OnGameWillRestore(GameWillRestoreEvent evt)
        {
            EndWatch(false);
            _isCinematicOrbit = false;
            if (_firstPersonTarget != null) StopFirstPersonView(false);
            StopFollow();
            ClearMouseGestures();
        }

        private void OnCinematicOrbitRequested(CameraCinematicOrbitRequestEvent evt)
        {
            EnsureInitialized();
            if (evt.Active)
            {
                EndWatch(true);
                if (_firstPersonTarget != null) StopFirstPersonView(false);
                if (!_isCinematicOrbit)
                {
                    StopFollow();
                    ClearMouseGestures();
                    _preCinematicPose = CaptureCameraPose();
                }
                _isCinematicOrbit = true;
                _cinematicPivot = evt.Pivot;
                _cinematicDistance = Mathf.Max(8f, evt.Distance);
                _cinematicPitch = Mathf.Clamp(evt.Pitch, 10f, 55f);
                _cinematicAngularSpeed = evt.AngularSpeedDegPerSec;
                _targetPivot = _cinematicPivot;
                _targetDistance = _cinematicDistance;
                _targetPitch = _cinematicPitch;
            }
            else if (_isCinematicOrbit)
            {
                _isCinematicOrbit = false;
                if (_preCinematicPose.hasPose)
                {
                    _targetPivot = ClampPivot(_preCinematicPose.pivot);
                    _targetDistance = Mathf.Clamp(_preCinematicPose.distance, MinDistance, MaxDistance);
                    _targetYaw = _preCinematicPose.yaw;
                    _targetPitch = Mathf.Clamp(_preCinematicPose.pitch, MinManualPitch, MaxManualPitch);
                    _manualPitchOffset = _targetPitch - ComputeBasePitch(_targetDistance);
                    _targetFov = DioramaFov;
                }
            }
        }

        /// <summary>Advances cinematic orbit deterministically in EditMode / automated reviews.</summary>
        public void StepCinematicOrbit(float dt)
        {
            if (!_isCinematicOrbit || dt <= 0f) return;
            _targetPivot = _cinematicPivot;
            _targetDistance = Mathf.Clamp(_cinematicDistance, MinDistance, Mathf.Max(MaxDistance, 45f));
            _targetPitch = Mathf.Clamp(_cinematicPitch, 10f, 55f);
            _targetYaw += _cinematicAngularSpeed * dt;
            _targetFov = DioramaFov;
            ApplySmoothTransform(dt);
        }

        public TownCameraSavePose CaptureCameraPose()
        {
            EnsureInitialized();
            if (IsWatching) return _beforeWatch;
            if (IsFirstPersonView && _hasSavedDioramaPoseForFp)
            {
                return new TownCameraSavePose
                {
                    hasPose = targetCamera != null,
                    pivot = _savedFpDioramaPivot,
                    distance = _savedFpDioramaDistance,
                    yaw = _savedFpDioramaYaw,
                    pitch = _savedFpDioramaPitch
                };
            }
            return new TownCameraSavePose
            {
                hasPose = targetCamera != null,
                pivot = _currentPivot,
                distance = _currentDistance,
                yaw = _currentYaw,
                pitch = _currentPitch
            };
        }

        public void RestoreCameraPose(TownCameraSavePose pose) => ApplySavedPose(pose);

        public void ApplySavedPose(TownCameraSavePose pose)
        {
            EndWatch(false);
            if (!pose.hasPose) return;
            if (_firstPersonTarget != null) StopFirstPersonView(false);
            StopFollow();
            _targetPivot = ClampPivot(pose.pivot);
            _targetDistance = Mathf.Clamp(pose.distance, MinDistance, MaxDistance);
            _targetYaw = pose.yaw;
            _targetPitch = Mathf.Clamp(pose.pitch, MinManualPitch, MaxManualPitch);
            _manualPitchOffset = _targetPitch - ComputeBasePitch(_targetDistance);
            _targetFov = DioramaFov;
            SnapImmediate();
        }

        private float ComputeBasePitch(float distance)
            => Mathf.Lerp(ZoomInPitch, ZoomOutPitch, Mathf.InverseLerp(MinDistance, MaxDistance, distance));

        private float ComputeDioramaPitch(float distance)
            => Mathf.Clamp(ComputeBasePitch(distance) + _manualPitchOffset, MinManualPitch, MaxManualPitch);

        private Vector3 ClampPivot(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, BoundsMin.x, BoundsMax.x);
            p.z = Mathf.Clamp(p.z, BoundsMin.y, BoundsMax.y);
            p.y = 0f;
            return p;
        }

        private bool TryRaycastGround(Vector3 screenPos, out Vector3 worldPos)
        {
            worldPos = Vector3.zero;
            if (targetCamera == null) return false;
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            Ray ray = targetCamera.ScreenPointToRay(screenPos);
            if (groundPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                worldPos = ray.GetPoint(enter);
                return true;
            }
            return false;
        }

        private void OnFollowRequested(CameraFollowRequestedEvent evt)
        {
            if (evt.Target != null)
            {
                StartFollow(evt.Target);
            }
            else
            {
                StopFollow();
            }
        }

        // -------------------------------------------------------------------
        // Public Programmatic API (for UI, Cutscenes & Automated Verification)
        // -------------------------------------------------------------------
        private int _watchIndex = -1;
        private float _watchYaw, _watchPitch;
        private TownCameraSavePose _beforeWatch;
        public bool IsWatching => _watchIndex >= 0;
        private static readonly int FollowPoint = Shader.PropertyToID("_TTFollowPoint");
        private static readonly int FollowEye = Shader.PropertyToID("_TTFollowEye");

        // Snapshot the viewpoint once. Watching never stores a transform or tracks movement.
        public void WatchAt(Vector3 point,float facing)
        {
            EnsureInitialized();
            if (IsFirstPersonView || _isCinematicOrbit) return;
            if (IsFollowing) StopFollow();
            if (!IsWatching) _beforeWatch = CaptureCameraPose();
            ClearMouseGestures();
            _panVelocity = Vector3.zero;
            _targetPivot = point;
            _targetDistance = 5.5f;
            _watchYaw = facing + 180f;
            _watchPitch = 19f;
            _targetYaw = _watchYaw;
            _targetPitch = _watchPitch;
            _watchIndex = 0;
        }

        public string CycleWatchView()
        {
            EnsureInitialized();
            if (IsFollowing)
            {
                var actor = _followTarget.FollowTransform;
                WatchAt(actor.position + _followTarget.FollowOffset, actor.eulerAngles.y);
                return "定点观看 · 正面";
            }
            if (!IsWatching)
            {
                _beforeWatch = CaptureCameraPose();
                _watchYaw = _targetYaw;
                _watchPitch = _targetPitch;
                _watchIndex = 0;
                ClearMouseGestures();
                _panVelocity = Vector3.zero;
            }
            _watchIndex = (_watchIndex+1)%4;
            _targetYaw = _watchYaw - 90f*_watchIndex;
            return "定点观看 · 机位 " + (_watchIndex+1);
        }

        public void EndWatch(bool restore)
        {
            if (!IsWatching) return;
            _watchIndex = -1;
            Shader.SetGlobalVector(FollowPoint,Vector4.zero);
            if (restore) ApplySavedPose(_beforeWatch);
            else
            {
                _targetDistance = Mathf.Clamp(_targetDistance,MinDistance,MaxDistance);
                _manualPitchOffset = Mathf.Clamp(_watchPitch,MinManualPitch,MaxManualPitch)-ComputeBasePitch(_targetDistance);
            }
        }

        private void UpdateFollowCutaway()
        {
            if ((!IsFollowing && !IsWatching) || _isCinematicOrbit || targetCamera == null)
            {
                Shader.SetGlobalVector(FollowPoint, Vector4.zero);
                return;
            }
            var point = IsWatching ? _targetPivot : _followTarget.FollowTransform.position + Vector3.up * .58f;
            Shader.SetGlobalVector(FollowPoint,new Vector4(point.x,point.y,point.z,1));
            Shader.SetGlobalVector(FollowEye,targetCamera.transform.position);
        }

        public void StartFollow(ICameraFollowTarget target)
        {
            EnsureInitialized();
            if (target == null || target.FollowTransform == null) return;
            if (_firstPersonTarget != null) StopFirstPersonView(false);

            EndWatch(true);
            if (!IsFollowing)
            {
                _savedDioramaDistance = _targetDistance;
                _savedDioramaYaw = _targetYaw;
            }

            ClearMouseGestures();
            _followTarget = target;
            _targetDistance = FollowDistance;
            _followPitchOverride = FollowPitch;
            _targetPitch = _followPitchOverride;
            _targetFov = FollowFov;
            _targetPivot = target.FollowTransform.position + target.FollowOffset;

            // Gently orient 3/4 hero angle in front of the target's facing direction
            float targetForwardYaw = target.FollowTransform.eulerAngles.y;
            _targetYaw = targetForwardYaw + 158f;

            EventBus.Publish(new CameraFollowStartedEvent(target));
        }

        public void StopFollow()
        {
            Shader.SetGlobalVector(FollowPoint,Vector4.zero);
            EnsureInitialized();
            if (_followTarget == null) return;

            _followTarget = null;
            _targetPivot.y = 0f;
            _targetPivot = ClampPivot(_targetPivot);
            _targetDistance = Mathf.Clamp(_savedDioramaDistance, MinDistance, MaxDistance);
            _targetYaw = _savedDioramaYaw;
            _targetPitch = ComputeDioramaPitch(_targetDistance);
            _targetFov = DioramaFov;

            EventBus.Publish(new CameraFollowClearedEvent());
        }

        /// <summary>
        /// Enters pure-observation First-Person View through a Tuanzi's eyes (no player movement control).
        /// </summary>
        public void StartFirstPersonView(IFirstPersonViewTarget target)
        {
            EndWatch(false);
            EnsureInitialized();
            if (target == null || target.FollowTransform == null) return;

            if (ReferenceEquals(_firstPersonTarget, target))
            {
                _firstPersonTarget.SetFirstPersonViewHidden(true);
                StepFirstPersonInternal(0f, snap: true);
                return;
            }

            if (_isCinematicOrbit) _isCinematicOrbit = false;

            if (!_hasSavedDioramaPoseForFp)
            {
                if (IsFollowing)
                {
                    _savedFpDioramaPivot = ClampPivot(new Vector3(_currentPivot.x, 0f, _currentPivot.z));
                    _savedFpDioramaDistance = Mathf.Clamp(_savedDioramaDistance, MinDistance, MaxDistance);
                    _savedFpDioramaYaw = _savedDioramaYaw;
                    _savedFpDioramaPitch = ComputeDioramaPitch(_savedFpDioramaDistance);
                }
                else
                {
                    _savedFpDioramaPivot = ClampPivot(_targetPivot);
                    _savedFpDioramaDistance = Mathf.Clamp(_targetDistance, MinDistance, MaxDistance);
                    _savedFpDioramaYaw = _targetYaw;
                    _savedFpDioramaPitch = Mathf.Clamp(_targetPitch, MinManualPitch, MaxManualPitch);
                }
                _hasSavedDioramaPoseForFp = true;
            }

            if (_firstPersonTarget != null)
            {
                SafeSetFirstPersonHidden(_firstPersonTarget, false);
                _firstPersonTarget = null;
            }

            Shader.SetGlobalVector(FollowPoint,Vector4.zero);
            if (_followTarget != null)
            {
                _followTarget = null;
                EventBus.Publish(new CameraFollowClearedEvent());
            }

            ClearMouseGestures();
            _firstPersonTarget = target;
            _fpLookYawOffset = 0f;
            _fpLookPitchOffset = 0f;
            _fpRightLooking = false;
            _hasLastSafeFpEyePos = false;
            FirstPersonViewContext.IsFirstPersonActive = true;
            FirstPersonViewContext.ActiveTargetTransform = target.FollowTransform;

            if (targetCamera != null)
            {
                if (!_hasSavedNearClip)
                {
                    _savedNearClipPlane = targetCamera.nearClipPlane;
                    _hasSavedNearClip = true;
                }
                targetCamera.nearClipPlane = FirstPersonNearClip;
            }

            SafeSetFirstPersonHidden(_firstPersonTarget, true);
            _targetFov = FirstPersonFov;
            StepFirstPersonInternal(0f, snap: true);
            EventBus.Publish(new CameraFirstPersonChangedEvent(true, _firstPersonTarget));
        }

        /// <summary>
        /// Exits First-Person View, restoring the observed Tuanzi's visibility, lens settings, and diorama view
        /// (or transitioning smoothly to 3rd-person follow if requested).
        /// </summary>
        public void StopFirstPersonView(bool returnToThirdPersonFollow = false)
        {
            if (_firstPersonTarget == null) return;

            var prev = _firstPersonTarget;
            _firstPersonTarget = null;
            FirstPersonViewContext.IsFirstPersonActive = false;
            FirstPersonViewContext.ActiveTargetTransform = null;
            _fpRightLooking = false;
            _fpLookYawOffset = 0f;
            _fpLookPitchOffset = 0f;
            _hasLastSafeFpEyePos = false;
            ClearMouseGestures();

            SafeSetFirstPersonHidden(prev, false);

            if (targetCamera != null && _hasSavedNearClip)
            {
                targetCamera.nearClipPlane = _savedNearClipPlane;
            }
            _hasSavedNearClip = false;

            if (_hasSavedDioramaPoseForFp)
            {
                _targetPivot = ClampPivot(_savedFpDioramaPivot);
                _targetDistance = Mathf.Clamp(_savedFpDioramaDistance, MinDistance, MaxDistance);
                _targetYaw = _savedFpDioramaYaw;
                _targetPitch = Mathf.Clamp(_savedFpDioramaPitch, MinManualPitch, MaxManualPitch);
                _manualPitchOffset = _targetPitch - ComputeBasePitch(_targetDistance);
                _hasSavedDioramaPoseForFp = false;
            }
            else
            {
                _targetPivot = ClampPivot(Vector3.zero);
                _targetDistance = Mathf.Clamp(_savedDioramaDistance, MinDistance, MaxDistance);
                _targetYaw = _savedDioramaYaw;
                _targetPitch = ComputeDioramaPitch(_targetDistance);
            }
            _targetFov = DioramaFov;

            if (_initialized)
            {
                SnapImmediate();
            }

            EventBus.Publish(new CameraFirstPersonChangedEvent(false, prev));

            if (returnToThirdPersonFollow && prev != null && prev.FollowTransform != null)
            {
                StartFollow(prev);
            }
        }

        /// <summary>Deterministically advances/snaps First-Person camera pose for EditMode / automated QA.</summary>
        public void StepFirstPersonImmediate(float dt = 0.016f)
        {
            if (!IsFirstPersonView) return;
            StepFirstPersonInternal(dt, snap: dt <= 0f);
        }

        private static void SafeSetFirstPersonHidden(IFirstPersonViewTarget target, bool hidden)
        {
            if (target == null) return;
            if (target is UnityEngine.Object uo && uo == null) return;
            target.SetFirstPersonViewHidden(hidden);
        }

        public void ResetToHomeView()
        {
            EndWatch(false);
            EnsureInitialized();
            if (_firstPersonTarget != null) StopFirstPersonView(false);
            if (IsFollowing) StopFollow();
            ClearMouseGestures();

            _targetPivot = ClampPivot(Vector3.zero);
            _targetDistance = Mathf.Clamp(
                config != null ? config.defaultDistance : fallbackDefaultDistance,
                MinDistance,
                MaxDistance);
            _targetYaw = config != null ? config.defaultYaw : fallbackDefaultYaw;
            _manualPitchOffset = 0f;
            _followPitchOverride = FollowPitch;
            _targetPitch = ComputeDioramaPitch(_targetDistance);
            _targetFov = DioramaFov;
        }

        /// <summary>Adjusts camera Yaw and Pitch smoothly (used by Middle-Mouse drag & tests).</summary>
        public void AdjustAngle(float deltaYawDegrees, float deltaPitchDegrees)
        {
            EndWatch(false);
            EnsureInitialized();
            _targetYaw += deltaYawDegrees;

            if (IsFollowing)
            {
                _followPitchOverride = Mathf.Clamp(_followPitchOverride + deltaPitchDegrees, 8f, 48f);
                _targetPitch = _followPitchOverride;
            }
            else
            {
                float basePitch = ComputeBasePitch(_targetDistance);
                float desiredPitch = Mathf.Clamp(basePitch + _manualPitchOffset + deltaPitchDegrees, MinManualPitch, MaxManualPitch);
                _manualPitchOffset = desiredPitch - basePitch;
                _targetPitch = desiredPitch;
            }
        }

        public void SetTargetPivot(Vector3 worldPos)
        {
            EndWatch(false);
            EnsureInitialized();
            if (IsFollowing) StopFollow();
            _targetPivot = ClampPivot(worldPos);
        }

        public void SetZoomNormalized(float t)
        {
            EnsureInitialized();
            _targetDistance = Mathf.Lerp(MinDistance, MaxDistance, Mathf.Clamp01(t));
            if (!IsFollowing)
            {
                _targetPitch = ComputeDioramaPitch(_targetDistance);
            }
        }

        public float GetZoomNormalized()
        {
            return Mathf.InverseLerp(MinDistance, MaxDistance, _targetDistance);
        }

        public void SetYawDegrees(float yawDegrees)
        {
            EnsureInitialized();
            _targetYaw = yawDegrees;
        }

        public void SnapImmediate()
        {
            _currentPivot = _targetPivot;
            _currentDistance = _targetDistance;
            _currentYaw = _targetYaw;
            _currentPitch = _targetPitch;
            _currentFov = _targetFov;
            ApplyPoseToCamera();
        }
    }
}

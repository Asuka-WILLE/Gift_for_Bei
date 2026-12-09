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

        // Drag pan state
        private bool _isGroundDragging;
        private Vector3 _dragOriginWorld;
        private bool _isOrbitDragging;
        private Vector3 _lastMousePos;

        // Double-click detection
        private float _lastLeftClickTime = -10f;
        private Vector3 _lastLeftClickPos;

        private bool _initialized;
        private bool _eventsBound;
        private Vector2? _boundsMinOverride;
        private Vector2? _boundsMaxOverride;
        private float _maxDistanceOverride = -1f;

        // S9 Cinematic Orbit mode (driven via M0_Core.CameraCinematicOrbitRequestEvent)
        private bool _isCinematicOrbit;
        private Vector3 _cinematicPivot;
        private float _cinematicDistance = 26f;
        private float _cinematicPitch = 24f;
        private float _cinematicAngularSpeed = 18f;
        private TownCameraSavePose _preCinematicPose;

        public UnityEngine.Camera ControlledCamera => targetCamera;
        public bool IsFollowing => _followTarget != null && _followTarget.FollowTransform != null;
        public bool IsCinematicOrbit => _isCinematicOrbit;
        public ICameraFollowTarget CurrentFollowTarget => _followTarget;
        public Vector3 PivotPosition => _currentPivot;
        public float CurrentDistance => _currentDistance;
        public float CurrentYaw => _currentYaw;
        public float CurrentPitch => _currentPitch;
        public float CurrentFov => _currentFov;
        public bool InputEnabled { get; set; } = true;
        public Func<Vector2, bool> PointerOverUIChecker { get; set; }
        public bool AllowResetHotkey { get; set; } = true;
        public bool AllowEscapeStopFollow { get; set; } = true;

        private float MinDistance => config != null ? config.minDistance : 4.5f;
        private float MaxDistance => _maxDistanceOverride > 0f ? Mathf.Max(MinDistance, _maxDistanceOverride) : (config != null ? config.maxDistance : 26f);
        private float ZoomInPitch => config != null ? config.zoomInPitch : 30f;
        private float ZoomOutPitch => config != null ? config.zoomOutPitch : 48f;
        private float MinManualPitch => config != null ? config.minManualPitch : 18f;
        private float MaxManualPitch => config != null ? config.maxManualPitch : 65f;
        private float DioramaFov => config != null ? config.dioramaFov : 35f;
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

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ApplyZoneBounds(evt.WorldMin, evt.WorldMax, evt.UnlockedTier);

        private void ApplyZoneBounds(Vector2 min, Vector2 max, int tier)
        {
            Vector2 inset = Vector2.Min(Vector2.one * 2f, (max - min) * 0.5f);
            SetBounds(min + inset, max - inset, 42f + (tier - 1) * 12f);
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

            if (InputEnabled && !_isCinematicOrbit)
            {
                HandleDoubleClickFollow();
                HandleKeyboardInput();
                HandleMouseInput();
            }

            UpdateTargetValues();
            ApplySmoothTransform(Time.unscaledDeltaTime);
        }

        private void HandleDoubleClickFollow()
        {
            if (!Input.GetMouseButtonDown(0)) return;

            float now = Time.unscaledTime;
            Vector3 mousePos = Input.mousePosition;
            if (PointerOverUIChecker != null && PointerOverUIChecker(mousePos))
            {
                _lastLeftClickTime = float.NegativeInfinity;
                return;
            }
            bool isDoubleClick = (now - _lastLeftClickTime) <= DoubleClickMaxInterval &&
                                 Vector3.Distance(mousePos, _lastLeftClickPos) <= DoubleClickMaxPixelDrift;

            _lastLeftClickTime = now;
            _lastLeftClickPos = mousePos;

            if (!isDoubleClick || targetCamera == null) return;

            Ray ray = targetCamera.ScreenPointToRay(mousePos);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, FollowRaycastMask))
            {
                var followable = hit.collider.GetComponentInParent<ICameraFollowTarget>();
                if (followable != null)
                {
                    StartFollow(followable);
                }
            }
        }

        private void HandleKeyboardInput()
        {
            float dt = Time.unscaledDeltaTime;

            // Pan input (WASD + Arrow Keys)
            float h = 0f;
            float v = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;

            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                if (IsFollowing) StopFollow();

                Quaternion yawRot = Quaternion.Euler(0f, _targetYaw, 0f);
                Vector3 forwardFlat = yawRot * Vector3.forward;
                Vector3 rightFlat = yawRot * Vector3.right;
                Vector3 moveDir = (forwardFlat * v + rightFlat * h).normalized;

                // Scale pan speed gracefully with zoom distance
                float zoomScale = Mathf.Lerp(0.55f, 1.85f, GetZoomNormalized());
                _targetPivot = ClampPivot(_targetPivot + moveDir * (KeyboardPanSpeed * zoomScale * dt));
            }

            // Yaw rotation (Q / E)
            float rotInput = 0f;
            if (Input.GetKey(KeyCode.Q)) rotInput -= 1f;
            if (Input.GetKey(KeyCode.E)) rotInput += 1f;
            if (Mathf.Abs(rotInput) > 0.01f)
            {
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
        }

        private void HandleMouseInput()
        {
            bool overUi = PointerOverUIChecker != null && PointerOverUIChecker(Input.mousePosition);

            // Scroll wheel zoom (blocked when hovering scrollable UI panels)
            float scroll = Input.mouseScrollDelta.y;
            if (!overUi && Mathf.Abs(scroll) > 0.001f)
            {
                if (IsFollowing)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * (ScrollZoomSensitivity * 0.35f), 2.1f, 6.5f);
                }
                else
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * ScrollZoomSensitivity, MinDistance, MaxDistance);
                }
            }

            bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool rightDown = Input.GetMouseButtonDown(1);
            bool rightHeld = Input.GetMouseButton(1);
            bool rightUp = Input.GetMouseButtonUp(1);
            bool middleDown = Input.GetMouseButtonDown(2);
            bool middleHeld = Input.GetMouseButton(2);
            bool middleUp = Input.GetMouseButtonUp(2);

            // Angle Orbit mode: Middle-Mouse Drag (always) OR Alt + Right Drag OR Right Drag in Follow Mode
            bool wantOrbitStart = !overUi && (middleDown || (rightDown && (altHeld || IsFollowing)));
            bool wantPanStart = !overUi && rightDown && !altHeld && !IsFollowing;

            if (wantOrbitStart)
            {
                _isOrbitDragging = true;
                _isGroundDragging = false;
                _lastMousePos = Input.mousePosition;
            }
            else if (wantPanStart)
            {
                if (IsFollowing) StopFollow();
                if (TryRaycastGround(Input.mousePosition, out Vector3 worldPt))
                {
                    _isGroundDragging = true;
                    _isOrbitDragging = false;
                    _dragOriginWorld = worldPt;
                }
            }

            if (rightUp || middleUp)
            {
                if (!rightHeld && !middleHeld)
                {
                    _isGroundDragging = false;
                    _isOrbitDragging = false;
                }
            }

            if (_isOrbitDragging && (middleHeld || rightHeld))
            {
                Vector3 delta = Input.mousePosition - _lastMousePos;
                _lastMousePos = Input.mousePosition;
                AdjustAngle(delta.x * MouseOrbitSensitivity, -delta.y * MousePitchSensitivity);
            }
            else if (_isGroundDragging && rightHeld)
            {
                if (TryRaycastGround(Input.mousePosition, out Vector3 currentWorld))
                {
                    Vector3 worldDelta = _dragOriginWorld - currentWorld;
                    worldDelta.y = 0f;
                    _targetPivot = ClampPivot(_targetPivot + worldDelta);
                }
            }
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

            targetCamera.transform.position = _currentPivot + offset;
            targetCamera.transform.rotation = rotation;
            targetCamera.fieldOfView = _currentFov;
        }

        private void OnGameWillRestore(GameWillRestoreEvent evt)
        {
            _isCinematicOrbit = false;
            StopFollow();
            _isGroundDragging = false;
            _isOrbitDragging = false;
            _lastLeftClickTime = float.NegativeInfinity;
        }

        private void OnCinematicOrbitRequested(CameraCinematicOrbitRequestEvent evt)
        {
            EnsureInitialized();
            if (evt.Active)
            {
                if (!_isCinematicOrbit)
                {
                    StopFollow();
                    _isGroundDragging = false;
                    _isOrbitDragging = false;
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
            if (!pose.hasPose) return;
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
        public void StartFollow(ICameraFollowTarget target)
        {
            EnsureInitialized();
            if (target == null || target.FollowTransform == null) return;

            if (!IsFollowing)
            {
                _savedDioramaDistance = _targetDistance;
                _savedDioramaYaw = _targetYaw;
            }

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

        public void ResetToHomeView()
        {
            EnsureInitialized();
            if (IsFollowing) StopFollow();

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

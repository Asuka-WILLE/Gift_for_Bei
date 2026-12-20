using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// High-level visual facade for a single Tuanzi character.
    /// Implements M0_Core.IFirstPersonViewTarget (extending ICameraFollowTarget) so M1_Camera can
    /// follow or observe through any Tuanzi's eyes with zero cross-assembly dependency.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TuanziExpressionController))]
    [RequireComponent(typeof(TuanziSocketRig))]
    public class TuanziVisualFacade : MonoBehaviour, IFirstPersonViewTarget
    {
        public enum TuanziAnimState
        {
            Idle,
            Run,
            Grabbed_Struggle,
            Work,
            Slack_Sleep,
            GetUp
        }

        [Header("Identity")]
        [SerializeField] private string displayName = "团团";
        [SerializeField] private Vector3 cameraFollowOffset = new Vector3(0f, 0.58f, 0f);

        [Header("Components")]
        [SerializeField] private TuanziExpressionController expressionController;
        [SerializeField] private TuanziSocketRig socketRig;
        [SerializeField] private Animator animator;
        private TuanziWorkMotionDriver _workMotionDriver;
        private TuanziFirstPersonViewRig _firstPersonRig;
        private TuanziWalkGaitStyle _walkGaitStyle = TuanziWalkGaitStyle.BouncyHop;
        private float _walkGaitPhaseOffset = -1f;
        private bool _hasWalkGaitOverride;
        private bool _firstPersonHidden;
        private int _lastHiddenHierarchyCount = -1;
        private readonly Dictionary<Renderer, bool> _firstPersonHiddenRenderers = new Dictionary<Renderer, bool>(16);
        private readonly List<Renderer> _rendererScratch = new List<Renderer>(16);

        // Verified against ArtSource/Characters/Tuanzi/scripts/build_tuanzi.py:
        // Head bone pivot is at y = 0.37m; slightly higher & centered (-0.06m) gives a spacious
        // eye-level view without pressing right up against ovens/workbenches (mesh hidden via forceRenderingOff).
        private static readonly Vector3 EyeOffsetFromHeadBone = new Vector3(0f, 0.35f, -0.06f);
        private static readonly Vector3 EyeOffsetFromRootFallback = new Vector3(0f, 0.72f, -0.06f);

        public Transform FollowTransform => transform;
        public Vector3 FollowOffset => cameraFollowOffset;
        public Transform FirstPersonEyeAnchor => HeadPivot != null ? HeadPivot : transform;
        public Vector3 FirstPersonEyeLocalOffset => HeadPivot != null ? EyeOffsetFromHeadBone : EyeOffsetFromRootFallback;
        public bool IsFirstPersonViewHidden => _firstPersonHidden;
        public bool IsFirstPersonRigVisible => _firstPersonRig != null && _firstPersonRig.IsVisible;
        public TuanziFirstPersonViewRig FirstPersonRig => _firstPersonRig;
        public GameObject FirstPersonRigRoot => _firstPersonRig != null ? _firstPersonRig.RootObject : null;
        public Transform FirstPersonLeftHand => _firstPersonRig != null ? _firstPersonRig.LeftHandTransform : null;
        public Transform FirstPersonRightHand => _firstPersonRig != null ? _firstPersonRig.RightHandTransform : null;
        public Transform FirstPersonLeftShoulder => _firstPersonRig != null ? _firstPersonRig.LeftShoulderTransform : null;
        public Transform FirstPersonRightShoulder => _firstPersonRig != null ? _firstPersonRig.RightShoulderTransform : null;
        public Transform FirstPersonActivePropTransform => _firstPersonRig != null ? _firstPersonRig.ActivePropTransform : null;
        public bool IsDoorHandContactValid => EvaluateDoorHandContact(out _);
        public float LastDoorHandToHandleDistance
        {
            get
            {
                EvaluateDoorHandContact(out float dist);
                return dist;
            }
        }
        public string DisplayName => displayName;
        public TuanziExpressionController ExpressionController => expressionController;
        public TuanziSocketRig SocketRig => socketRig;
        public Animator Animator => animator;
        public TuanziWorkMotionDriver WorkMotionDriver => EnsureWorkMotionDriver();
        public TuanziWalkGaitStyle WalkGaitStyle => _workMotionDriver != null ? _workMotionDriver.WalkGaitStyle : _walkGaitStyle;

        // Exposed skeletal & held-prop pivots for expressive indoor/station motion
        public Transform PelvisPivot => EnsureWorkMotionDriver()?.PelvisPivot;
        public Transform SpinePivot => EnsureWorkMotionDriver()?.SpinePivot;
        public Transform HeadPivot => EnsureWorkMotionDriver()?.HeadPivot ?? socketRig?.SocketHead;
        public Transform ArmUpperLPivot => EnsureWorkMotionDriver()?.ArmUpperLPivot;
        public Transform ArmUpperRPivot => EnsureWorkMotionDriver()?.ArmUpperRPivot;
        public Transform HandRPropPivot => socketRig != null && socketRig.SocketHandR != null
            ? socketRig.SocketHandR
            : EnsureWorkMotionDriver()?.HandRPropPivot;
        public Transform HandLPropPivot => socketRig != null && socketRig.SocketHandL != null
            ? socketRig.SocketHandL
            : EnsureWorkMotionDriver()?.HandLPropPivot;

        private void Awake()
        {
            AutoBindComponents();
            EnsureWorkMotionDriver();
        }

        private void OnValidate()
        {
            AutoBindComponents();
        }

        private void OnDisable()
        {
            if (_firstPersonHidden)
            {
                SetFirstPersonViewHidden(false);
            }
            else if (_firstPersonRig != null)
            {
                _firstPersonRig.SetVisible(false);
            }
        }

        private void OnDestroy()
        {
            if (_firstPersonHidden)
            {
                SetFirstPersonViewHidden(false);
            }
            if (_firstPersonRig != null)
            {
                _firstPersonRig.Dispose();
                _firstPersonRig = null;
            }
        }

        private void LateUpdate()
        {
            if (!_firstPersonHidden) return;
            ApplyFirstPersonRendererMask(true);
        }

        /// <summary>
        /// Cleanly hides or restores all renderers under this Tuanzi (body, face, hats, plants, held tools)
        /// during pure-observation First-Person View without mutating Renderer.enabled wardrobe flags.
        /// </summary>
        public void SetFirstPersonViewHidden(bool hidden)
        {
            if (hidden)
            {
                EnsureFirstPersonRig()?.SetVisible(true);
            }
            else if (_firstPersonRig != null)
            {
                _firstPersonRig.SetVisible(false);
            }

            if (!hidden && !_firstPersonHidden)
            {
                return;
            }
            _firstPersonHidden = hidden;
            ApplyFirstPersonRendererMask(hidden);
        }

        public void GetFirstPersonCameraMotionOffset(out Vector3 localPosOffset, out Vector3 localEulerOffset)
        {
            var drv = _workMotionDriver ?? EnsureWorkMotionDriver(allowEditMode: false);
            if (drv != null)
            {
                drv.ComputeFirstPersonCameraMotion(out localPosOffset, out localEulerOffset);
            }
            else
            {
                localPosOffset = Vector3.zero;
                localEulerOffset = Vector3.zero;
            }
        }

        public void UpdateFirstPersonPresentation(Vector3 cameraWorldPos, Quaternion cameraWorldRot, float dt)
        {
            if (!_firstPersonHidden) return;
            // Re-verify all child renderers (including newly equipped hats/accessories in EditMode & PlayMode)
            ApplyFirstPersonRendererMask(true);
            EnsureFirstPersonRig()?.UpdatePresentation(cameraWorldPos, cameraWorldRot, dt);
        }

        private TuanziFirstPersonViewRig EnsureFirstPersonRig()
        {
            if (_firstPersonRig == null)
            {
                _firstPersonRig = new TuanziFirstPersonViewRig(this);
            }
            return _firstPersonRig;
        }

        private bool EvaluateDoorHandContact(out float distanceMeters)
        {
            var driver = _workMotionDriver;
            if (driver == null || !driver.IsDoorOpening || !driver.HasDoorHandleWorldPos)
            {
                distanceMeters = float.PositiveInfinity;
                return false;
            }

            if (IsFirstPersonRigVisible)
            {
                Transform paw = driver.DoorPushPreferLeft ? FirstPersonLeftHand : FirstPersonRightHand;
                distanceMeters = Vector3.Distance(paw.TransformPoint(TuanziFirstPersonViewRig.DoorPawTipLocal), driver.DoorHandleWorldPos);
                return _firstPersonRig.IsDoorHandContactValid && distanceMeters <= TuanziFirstPersonViewRig.DoorHandContactMaxDistance;
            }

            distanceMeters = driver.ThirdPersonDoorHandToHandleDistance;
            return driver.IsThirdPersonDoorTelekineticReady && distanceMeters <= TuanziWorkMotionDriver.DoorTelekineticMaxDistance;
        }

        /// <summary>Re-scans children when accessories or props change dynamically while First-Person view is active.</summary>
        public void RefreshFirstPersonMaskIfHidden()
        {
            if (_firstPersonHidden)
            {
                ApplyFirstPersonRendererMask(true);
            }
        }

        private void ApplyFirstPersonRendererMask(bool hidden)
        {
            if (hidden)
            {
                _rendererScratch.Clear();
                GetComponentsInChildren(true, _rendererScratch);
                for (int i = 0; i < _rendererScratch.Count; i++)
                {
                    Renderer r = _rendererScratch[i];
                    if (r == null) continue;
                    if (!_firstPersonHiddenRenderers.ContainsKey(r))
                    {
                        _firstPersonHiddenRenderers[r] = r.forceRenderingOff;
                    }
                    r.forceRenderingOff = true;
                }
                _rendererScratch.Clear();
                _lastHiddenHierarchyCount = transform.hierarchyCount;
            }
            else
            {
                foreach (var kv in _firstPersonHiddenRenderers)
                {
                    if (kv.Key != null)
                    {
                        kv.Key.forceRenderingOff = kv.Value;
                    }
                }
                _firstPersonHiddenRenderers.Clear();
                _lastHiddenHierarchyCount = -1;
            }
        }

        public void AutoBindComponents()
        {
            if (expressionController == null) expressionController = GetComponent<TuanziExpressionController>();
            if (socketRig == null) socketRig = GetComponent<TuanziSocketRig>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
        }

        public void SetDisplayName(string newName)
        {
            displayName = newName;
            gameObject.name = $"Tuanzi_{newName}";
        }

        public void ConfigureAppearance(
            string newName,
            TuanziExpressionController.TuanziExpression expression,
            TuanziExpressionController.CandyTintPreset tintPreset,
            TuanziAnimState animState = TuanziAnimState.Idle,
            float animPhaseOffset = 0f)
        {
            AutoBindComponents();
            SetDisplayName(newName);

            if (expressionController != null)
            {
                expressionController.SetExpression(expression);
                expressionController.SetCandyTintPreset(tintPreset);
            }

            PlayAnimation(animState, animPhaseOffset);
        }

        public TuanziWorkMotionDriver EnsureWorkMotionDriver(bool allowEditMode = false)
        {
            if (_workMotionDriver == null)
            {
                _workMotionDriver = GetComponent<TuanziWorkMotionDriver>();
                if (_workMotionDriver == null && (Application.isPlaying || allowEditMode))
                {
                    _workMotionDriver = gameObject.AddComponent<TuanziWorkMotionDriver>();
                }
            }
            if (_workMotionDriver != null)
            {
                _workMotionDriver.EnsureBonesBound();
                if (_hasWalkGaitOverride)
                {
                    _workMotionDriver.SetWalkGaitStyle(_walkGaitStyle, _walkGaitPhaseOffset);
                    _hasWalkGaitOverride = false;
                }
            }
            return _workMotionDriver;
        }

        public void SetWalkGaitStyle(TuanziWalkGaitStyle gait, float phaseOffset = -1f)
        {
            _walkGaitStyle = gait;
            _walkGaitPhaseOffset = phaseOffset;
            var driver = EnsureWorkMotionDriver(allowEditMode: true);
            if (driver != null)
            {
                driver.SetWalkGaitStyle(gait, phaseOffset);
                _hasWalkGaitOverride = false;
            }
            else
            {
                _hasWalkGaitOverride = true;
            }
        }

        public void SetLocomotionMotion(bool isMoving, float actualSpeed, float referenceSpeed, bool isTired)
        {
            if (!isMoving && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver(allowEditMode: isMoving);
            if (driver != null) driver.SetLocomotionMotion(isMoving, actualSpeed, referenceSpeed, isTired);
        }

        public void SetWorkMotion(bool active, TuanziWorkMotionStyle style, float speedMultiplier = 1f)
        {
            if (!active && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver(allowEditMode: active);
            if (driver != null) driver.SetWorkMotion(active, style, speedMultiplier);
        }

        public void SetWorkStationMotion(
            bool active,
            WorkStationKind stationKind,
            TuanziWorkMotionStyle fallbackStyle,
            float speedMultiplier = 1f,
            Vector3? propAnchorWorldPos = null)
        {
            if (!active && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver(allowEditMode: active);
            if (driver != null) driver.SetWorkStationMotion(active, stationKind, fallbackStyle, speedMultiplier, propAnchorWorldPos);
        }

        public void SetIndoorWalkStep(bool active, float phaseSeconds)
        {
            if (!active && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver(allowEditMode: active);
            if (driver != null) driver.SetIndoorWalkStep(active, phaseSeconds);
        }

        public void SetDoorOpenMotion(
            bool active,
            float progress01,
            Vector3? doorHandleWorldPos = null,
            bool? preferLeftArm = null,
            bool isPullOutward = false)
        {
            if (!active && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver(allowEditMode: active);
            if (driver != null)
            {
                driver.SetDoorOpenMotion(active, progress01, doorHandleWorldPos, preferLeftArm, isPullOutward);
            }
        }

        public void StepWorkMotionEditMode(float dt)
        {
            if (!Application.isPlaying && _workMotionDriver != null)
            {
                _workMotionDriver.StepManualInEditMode(dt);
            }
        }

        public void SetAdditiveWorkPoseOffset(Vector3 charPosOffset, Vector3 charEulerDeg)
        {
            var driver = EnsureWorkMotionDriver();
            if (driver != null) driver.SetAdditiveWorkPoseOffset(charPosOffset, charEulerDeg);
        }

        public void ClearAdditiveWorkPoseOffset()
        {
            if (_workMotionDriver != null) _workMotionDriver.ClearAdditiveWorkPoseOffset();
        }

        public void StopWorkMotionImmediate()
        {
            if (_workMotionDriver != null) _workMotionDriver.StopImmediate();
        }

        public void PlayAnimation(TuanziAnimState state, float normalizedOffset = 0f, float transitionDuration = 0.16f)
        {
            AutoBindComponents();
            if (state == TuanziAnimState.Grabbed_Struggle)
            {
                StopWorkMotionImmediate();
            }
            else if (state != TuanziAnimState.Work &&
                     state != TuanziAnimState.Slack_Sleep &&
                     _workMotionDriver != null)
            {
                _workMotionDriver.SetWorkMotion(false, _workMotionDriver.CurrentStyle);
            }
            if (animator == null || animator.runtimeAnimatorController == null) return;

            if (Application.isPlaying && transitionDuration > 0.001f)
            {
                animator.CrossFadeInFixedTime(state.ToString(), transitionDuration, 0, normalizedOffset);
            }
            else
            {
                animator.Play(state.ToString(), 0, normalizedOffset);
            }
        }
    }
}

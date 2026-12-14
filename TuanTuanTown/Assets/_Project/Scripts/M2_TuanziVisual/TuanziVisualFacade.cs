using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// High-level visual facade for a single Tuanzi character.
    /// Implements M0_Core.ICameraFollowTarget so M1_Camera can double-click and follow any Tuanzi
    /// with zero cross-assembly dependency.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TuanziExpressionController))]
    [RequireComponent(typeof(TuanziSocketRig))]
    public class TuanziVisualFacade : MonoBehaviour, ICameraFollowTarget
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
        private TuanziWalkGaitStyle _walkGaitStyle = TuanziWalkGaitStyle.BouncyHop;
        private float _walkGaitPhaseOffset = -1f;
        private bool _hasWalkGaitOverride;

        public Transform FollowTransform => transform;
        public Vector3 FollowOffset => cameraFollowOffset;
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

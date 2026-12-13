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

        public Transform FollowTransform => transform;
        public Vector3 FollowOffset => cameraFollowOffset;
        public string DisplayName => displayName;
        public TuanziExpressionController ExpressionController => expressionController;
        public TuanziSocketRig SocketRig => socketRig;
        public Animator Animator => animator;
        public TuanziWorkMotionDriver WorkMotionDriver => EnsureWorkMotionDriver();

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
            if (_workMotionDriver != null) _workMotionDriver.EnsureBonesBound();
            return _workMotionDriver;
        }

        public void SetWorkMotion(bool active, TuanziWorkMotionStyle style, float speedMultiplier = 1f)
        {
            if (!active && _workMotionDriver == null) return;
            var driver = EnsureWorkMotionDriver();
            if (driver != null) driver.SetWorkMotion(active, style, speedMultiplier);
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
            else if (state != TuanziAnimState.Work && _workMotionDriver != null)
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

using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled target contract for pure-observation First-Person View inside M1_Camera.
    /// Implemented by TuanziVisualFacade so the player can look through a Tuanzi's eyes
    /// without controlling its movement or referencing M2_TuanziVisual from M1_Camera.
    /// </summary>
    public interface IFirstPersonViewTarget : ICameraFollowTarget
    {
        Transform FirstPersonEyeAnchor { get; }
        Vector3 FirstPersonEyeLocalOffset { get; }
        void SetFirstPersonViewHidden(bool hidden);
        void GetFirstPersonCameraMotionOffset(out Vector3 localPosOffset, out Vector3 localEulerOffset);
        void UpdateFirstPersonPresentation(Vector3 cameraWorldPos, Quaternion cameraWorldRot, float dt);
    }

    /// <summary>
    /// Shared lightweight state across M0_Core consumers so M4_GridBuilding / M1_Camera / M5_TuanziAI
    /// stay strictly decoupled while sharing active First-Person View & simulation pause context.
    /// </summary>
    public static class FirstPersonViewContext
    {
        public static bool IsFirstPersonActive { get; set; }
        public static Transform ActiveTargetTransform { get; set; }
        public static float ActiveSimulationTimeScale { get; set; } = 1f;
    }
}

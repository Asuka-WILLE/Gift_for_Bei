using UnityEngine;

namespace TuanTuanTown.Camera
{
    /// <summary>
    /// Data-driven tuning configuration for M1_Camera (Oblique 45 deg Toybox Diorama + Close-up Follow).
    /// </summary>
    [CreateAssetMenu(fileName = "TownCameraConfig", menuName = "TuanTuanTown/Camera/Town Camera Config")]
    public class TownCameraConfig : ScriptableObject
    {
        [Header("Lens & Perspective (GDD 6.1: 32-38 deg FOV)")]
        [Range(28f, 45f)] public float dioramaFov = 35f;
        [Range(26f, 42f)] public float followFov = 33f;

        [Header("Oblique Pitch & Zoom (Default ~35 deg)")]
        public float minDistance = 4.5f;
        public float maxDistance = 26f;
        public float defaultDistance = 10.5f;
        [Range(20f, 45f)] public float zoomInPitch = 30f;
        [Range(35f, 65f)] public float zoomOutPitch = 48f;
        [Range(10f, 30f)] public float minManualPitch = 18f;
        [Range(50f, 75f)] public float maxManualPitch = 65f;
        public float defaultYaw = 0f;
        public float scrollZoomSensitivity = 4.5f;

        [Header("Pan & Map Boundary (1-Star 28x28 Meadow Default)")]
        public float keyboardPanSpeed = 12f;
        public Vector2 boundsMin = new Vector2(-14f, -14f);
        public Vector2 boundsMax = new Vector2(14f, 14f);

        [Header("Rotation & Middle-Mouse Angle Control")]
        public float keyboardRotateSpeed = 95f;
        public float mouseOrbitSensitivity = 0.28f;
        public float mousePitchSensitivity = 0.22f;

        [Header("Close-Up Double-Click Follow Mode")]
        public float followDistance = 3.2f;
        public float followPitch = 17f;
        public float doubleClickMaxInterval = 0.32f;
        public float doubleClickMaxPixelDrift = 18f;
        public LayerMask followRaycastMask = ~0;

        [Header("Silky Exponential Damping (Higher = Snappier)")]
        public float positionDamping = 10f;
        public float zoomDamping = 11f;
        public float rotationDamping = 12f;
        public float fovDamping = 9f;
    }
}

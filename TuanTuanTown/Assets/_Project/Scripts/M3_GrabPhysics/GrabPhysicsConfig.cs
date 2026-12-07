using UnityEngine;

namespace TuanTuanTown.GrabPhysics
{
    /// <summary>
    /// Data-driven physics & Q-bounce feel configuration for M3_GrabPhysics ("无情大手").
    /// </summary>
    [CreateAssetMenu(fileName = "GrabPhysicsConfig", menuName = "TuanTuanTown/GrabPhysics/Grab Physics Config")]
    public class GrabPhysicsConfig : ScriptableObject
    {
        [Header("Pick Threshold (Coexists Cleanly with M1 Double-Click Follow)")]
        public float pickHoldThreshold = 0.12f;
        public float pickDragPixelThreshold = 10f;
        public LayerMask grabbableLayerMask = ~0;

        [Header("Spring-Damper Dragging")]
        public float hoverHeight = 1.45f;
        public float springStiffness = 220f;
        public float springDamping = 17f;
        public float pendulumTiltFactor = 3.1f;
        public float maxPendulumTiltDeg = 38f;

        [Header("Mouse Flick Throw & Parabolic Flight")]
        public float velocitySampleWindow = 0.11f;
        public float throwVelocityMultiplier = 1.15f;
        public float flickSpeedThreshold = 2.0f;
        public float throwUpwardPopRatio = 0.34f;
        public float minThrowUpwardSpeed = 2.6f;
        public float maxHorizontalThrowSpeed = 14.5f;
        public float maxVerticalThrowSpeed = 9.2f;
        public float gravity = 25f;

        [Header("Bouncy Landing & Map Boundary Safety")]
        [Range(0.15f, 0.75f)] public float bounceRestitution = 0.44f;
        [Range(0.3f, 0.9f)] public float groundFriction = 0.62f;
        public float minBounceSpeed = 1.8f;
        public int maxBounces = 2;
        public Vector2 meadowBoundsMin = new Vector2(-13.4f, -13.4f);
        public Vector2 meadowBoundsMax = new Vector2(13.4f, 13.4f);
        [Range(0.2f, 0.8f)] public float wallBounceRestitution = 0.55f;

        [Header("Q-Bounce BlendShapes & Dizzy Recovery (v1.3 Choreography)")]
        [Range(15f, 70f)] public float grabStretchBase = 32f;
        public float grabStretchSpeedBonus = 4.2f;
        public float impactSquashPerSpeed = 10.5f;
        public float blendShapeReturnSpeed = 11f;
        public float dizzyDuration = 1.5f;
        public float getUpDuration = 0.82f;
        public float zoneSnapSpeed = 8.5f;
    }
}

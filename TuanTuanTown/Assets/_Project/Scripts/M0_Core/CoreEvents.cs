using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>Published when a system or UI requests the camera to follow a target.</summary>
    public readonly struct CameraFollowRequestedEvent
    {
        public readonly ICameraFollowTarget Target;

        public CameraFollowRequestedEvent(ICameraFollowTarget target)
        {
            Target = target;
        }
    }

    /// <summary>Published when the camera exits follow mode.</summary>
    public readonly struct CameraFollowClearedEvent
    {
    }

    /// <summary>Published when the camera begins following a target.</summary>
    public readonly struct CameraFollowStartedEvent
    {
        public readonly ICameraFollowTarget Target;

        public CameraFollowStartedEvent(ICameraFollowTarget target)
        {
            Target = target;
        }
    }

    /// <summary>Published by M3_GrabPhysics when the player lifts a Tuanzi.</summary>
    public readonly struct TuanziGrabbedEvent
    {
        public readonly GameObject TuanziObject;

        public TuanziGrabbedEvent(GameObject tuanziObject)
        {
            TuanziObject = tuanziObject;
        }
    }

    /// <summary>Published by M3_GrabPhysics when the player releases/throws a Tuanzi.</summary>
    public readonly struct TuanziReleasedEvent
    {
        public readonly GameObject TuanziObject;
        public readonly Vector3 LaunchVelocity;

        public TuanziReleasedEvent(GameObject tuanziObject, Vector3 launchVelocity)
        {
            TuanziObject = tuanziObject;
            LaunchVelocity = launchVelocity;
        }
    }

    /// <summary>Published by M3_GrabPhysics when a thrown Tuanzi first impacts the ground.</summary>
    public readonly struct TuanziLandedEvent
    {
        public readonly GameObject TuanziObject;
        public readonly Vector3 LandingPosition;
        public readonly float ImpactSpeed;

        public TuanziLandedEvent(GameObject tuanziObject, Vector3 landingPosition, float impactSpeed)
        {
            TuanziObject = tuanziObject;
            LandingPosition = landingPosition;
            ImpactSpeed = impactSpeed;
        }
    }

    /// <summary>Published by M3_GrabPhysics after dizzy recovery and GetUp finish.</summary>
    public readonly struct TuanziRecoveredEvent
    {
        public readonly GameObject TuanziObject;

        public TuanziRecoveredEvent(GameObject tuanziObject)
        {
            TuanziObject = tuanziObject;
        }
    }

    /// <summary>Published by M3_GrabPhysics when a Tuanzi lands inside and is adsorbed by an IGrabDropZone.</summary>
    public readonly struct TuanziDroppedInZoneEvent
    {
        public readonly GameObject TuanziObject;
        public readonly IGrabDropZone Zone;

        public TuanziDroppedInZoneEvent(GameObject tuanziObject, IGrabDropZone zone)
        {
            TuanziObject = tuanziObject;
            Zone = zone;
        }
    }
}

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
}

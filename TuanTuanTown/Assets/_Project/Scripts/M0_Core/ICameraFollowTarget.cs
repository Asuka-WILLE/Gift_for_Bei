using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled target contract for M1_Camera follow / close-up inspection.
    /// Any character, building, or landmark can implement this without referencing M1_Camera.
    /// </summary>
    public interface ICameraFollowTarget
    {
        Transform FollowTransform { get; }
        Vector3 FollowOffset { get; }
        string DisplayName { get; }
    }
}

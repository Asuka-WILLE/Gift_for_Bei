using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Decoupled drop-target adsorption contract implemented by buildings, work slots,
    /// rest spots, and S2 test rings. M3_GrabPhysics interacts ONLY through this interface.
    /// </summary>
    public interface IGrabDropZone
    {
        string ZoneId { get; }
        string DisplayName { get; }
        Vector3 CenterPosition { get; }
        float CaptureRadius { get; }

        bool CanAccept(GameObject grabbable);
        void SetHoverHighlight(bool highlighted);
        void OnTuanziDropped(GameObject grabbable);
    }
}

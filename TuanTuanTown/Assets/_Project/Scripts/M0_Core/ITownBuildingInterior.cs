using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Semantic type of an interior or courtyard workstation inside a placed building.
    /// Drives both Pack4 interior prop layout (M4) and station-specific Tuanzi work animations (M2/M5).
    /// </summary>
    public enum WorkStationKind
    {
        GenericIndoor = 0,
        BakeryOven = 1,
        BakeryCounter = 2,
        CafeEspresso = 3,
        LumberSawbuck = 4,
        QuarryOreVein = 5,
        FarmFurrow = 6,
        OrchardTree = 7,
        RanchPen = 8,
        CraftBench = 9,
        ResearchTelescope = 10,
        ResearchDesk = 11,
        ShopCounter = 12,
        WarehouseCrates = 13,
        PlazaBell = 14,
        OnsenTub = 15,
        CottageBed = 16,
        CottageTable = 17,
        ShopShelfSort = 18,
        CanteenWok = 19,
        MilkTeaShaker = 20,
        ArcadeCabinet = 21
    }

    /// <summary>
    /// A single reservable interior (or courtyard) workstation slot inside a building footprint.
    /// Positions and directions are returned in world space matching the building's current placement and rotation.
    /// </summary>
    public struct WorkStationSlot
    {
        public int SlotIndex;
        public Vector3 WorldPosition;
        public Vector3 FacingDirection;
        public WorkStationKind WorkStationKind;
        public bool IsIndoor;
        public Vector3 PropAnchorWorldPos;
        /// <summary>Guaranteed furniture-free interior aisle waypoint between DoorThreshold and WorldPosition.</summary>
        public Vector3 ApproachWaypointWorldPos;
        /// <summary>Exact top surface Y of the building interior floor/plinth at this station.</summary>
        public float FloorHeightY;

        public bool IsValid => SlotIndex >= 0;

        public static WorkStationSlot Invalid => new WorkStationSlot
        {
            SlotIndex = -1,
            WorldPosition = Vector3.zero,
            FacingDirection = Vector3.forward,
            WorkStationKind = WorkStationKind.GenericIndoor,
            IsIndoor = false,
            PropAnchorWorldPos = Vector3.zero,
            ApproachWaypointWorldPos = Vector3.zero,
            FloorHeightY = 0f
        };
    }

    /// <summary>
    /// Decoupled building-interior contract implemented by M4_GridBuilding.PlacedBuildingInstance.
    /// M5_TuanziAI discovers this via (building as ITownBuildingInterior) without referencing M4_GridBuilding.
    /// </summary>
    public interface ITownBuildingInterior
    {
        /// <summary>World-space doorway threshold on the front face of the building (y = 0).</summary>
        Vector3 DoorThresholdWorldPosition { get; }

        /// <summary>True when this building provides a visible interior / cutaway stage with workstation slots.</summary>
        bool HasVisibleInterior { get; }

        /// <summary>Current effective number of workers actively inside this building.</summary>
        int WorkerInsideCount { get; }

        /// <summary>
        /// Reserves a unique interior workstation slot for <paramref name="worker"/> (idempotent if already reserved).
        /// For residences (MushroomCottage, CreamApartment, GardenVilla), reserves CottageBed / CottageTable slots.
        /// Returns false only when the building is not constructed, hidden, or has no available slot.
        /// </summary>
        bool TryReserveWorkStation(object worker, out WorkStationSlot slot);

        /// <summary>
        /// Releases any workstation slot reserved by <paramref name="worker"/> and clears its inside-interior presence.
        /// Safe to call multiple times or when the worker has no active reservation.
        /// </summary>
        void ReleaseWorkStation(object worker);

        /// <summary>
        /// Idempotent per-worker notification that <paramref name="worker"/> has stepped inside the building interior.
        /// Opens the smooth roof/front-wall dollhouse cutaway so the player clearly sees the worker inside.
        /// </summary>
        void NotifyWorkerEnteredInterior(object worker);

        /// <summary>
        /// Idempotent per-worker notification that <paramref name="worker"/> has stepped back outside the doorway.
        /// </summary>
        void NotifyWorkerExitedInterior(object worker);

        /// <summary>
        /// Sets an explicit non-negative worker-inside count (used by external coordinators or automated tests).
        /// The building opens its cutaway whenever WorkerInsideCount &gt; 0 or inspect cutaway is active.
        /// </summary>
        void SetWorkerInsideCount(int count);

        /// <summary>
        /// Forces or releases the dollhouse cutaway view (e.g. when the player selects/inspects the building).
        /// </summary>
        void SetInspectCutaway(bool active);
    }
}

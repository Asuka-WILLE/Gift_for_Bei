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
        /// <summary>World-space doorway threshold on the front face of the building (y = 0, NavMesh plane).</summary>
        Vector3 DoorThresholdWorldPosition { get; }

        /// <summary>True physical threshold sill top surface in world space (real Y elevation, separate from y = 0 NavMesh threshold).</summary>
        Vector3 DoorThresholdSurfaceWorldPosition { get; }

        /// <summary>Aligned outdoor NavMesh approach stand position directly in front of the door (~0.85m outside door plane, y = 0).</summary>
        Vector3 DoorOuterStandWorldPosition { get; }

        /// <summary>
        /// True physical doorstep operation stand position in world space with real step surface Y elevation,
        /// positioned strictly outside any outward-swinging door arc on the latch side.
        /// </summary>
        Vector3 DoorOuterStepStandWorldPosition { get; }

        /// <summary>
        /// Safe latch-side yield stand position on the extended Pack4 stone landing deck for outward-swinging doors
        /// (seated 100% on the flat upper landing with &gt;=0.18m foot margin and clear of the 0..85 deg door sweep).
        /// For inward-swinging doors, equals <see cref="DoorOuterStepStandWorldPosition"/>.
        /// </summary>
        Vector3 DoorOuterYieldWorldPosition { get; }

        /// <summary>Guaranteed straight-in interior foyer clearance point behind the doorframe.</summary>
        Vector3 DoorInnerFoyerWorldPosition { get; }

        /// <summary>
        /// Safe indoor exit-waiting position strictly outside the inward-swinging door leaf sweep radius
        /// (R_leaf + &gt;=0.30m from hinge) and clear of all workstations/furniture.
        /// For outward-swinging doors, equals <see cref="DoorInnerFoyerWorldPosition"/>.
        /// </summary>
        Vector3 DoorInnerWaitWorldPosition { get; }

        /// <summary>Live world position of the interactive doorknob on the swinging door leaf.</summary>
        Vector3 DoorHandleWorldPosition { get; }

        /// <summary>True when the front door is hinged on the right jamb (looking inward from outside).</summary>
        bool DoorHingeOnRight { get; }

        /// <summary>True when the front door swings outward toward the street/courtyard rather than inward.</summary>
        bool DoorSwingsOutward { get; }

        /// <summary>Exact world-space top surface Y of the building interior floor behind the doorway.</summary>
        float DoorFloorHeightY { get; }

        /// <summary>True when this building has an interactive hinged exterior door.</summary>
        bool HasAnimatedDoor { get; }

        /// <summary>True when the door leaf has swung wide enough for collision-free Tuanzi passage.</summary>
        bool IsDoorClearForPassage { get; }

        /// <summary>Monotonically incremented when building placement/level layout changes.</summary>
        int InteriorLayoutVersion { get; }

        /// <summary>Current normalized door open fraction [0 = closed, 1 = open].</summary>
        float DoorOpenFraction { get; }

        /// <summary>Attempts to acquire exclusive doorway passage right for <paramref name="requester"/>.</summary>
        bool TryAcquireDoorPassage(object requester);

        /// <summary>Releases any held doorway passage right for <paramref name="requester"/>.</summary>
        void ReleaseDoorPassage(object requester);

        /// <summary>Requests the building front door to swing open for <paramref name="requester"/>.</summary>
        void RequestDoorOpen(object requester);

        /// <summary>Releases a door-open request held by <paramref name="requester"/>.</summary>
        void ReleaseDoorOpen(object requester);

        /// <summary>Immediately snaps the door open fraction (used by deterministic QA/EditMode static setups).</summary>
        void SnapDoorState(float openFraction);

        /// <summary>
        /// Deterministically steps the door swing animation by <paramref name="dt"/> seconds toward its active request target
        /// at the unified PlayMode/EditMode angular timeline speed.
        /// </summary>
        void StepDoorAnimation(float dt);

        /// <summary>True when this building provides a visible interior / cutaway stage with workstation slots.</summary>
        bool HasVisibleInterior { get; }

        /// <summary>Current effective number of workers actively inside this building.</summary>
        int WorkerInsideCount { get; }

        /// <summary>
        /// Reserves a unique interior workstation slot for <paramref name="worker"/> (idempotent if already reserved).
        /// For residences (MushroomCottage, CreamApartment, GardenVilla), reserves CottageBed / CottageTable slots.
        /// Returns false only when the building is not constructed, hidden, or has no available slot.
        /// </summary>
        bool HasVacantBed { get; }
        bool TryReserveWorkStation(object worker, out WorkStationSlot slot, bool visitor = false);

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

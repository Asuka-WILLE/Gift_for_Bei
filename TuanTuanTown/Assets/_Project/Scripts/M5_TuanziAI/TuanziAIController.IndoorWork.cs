using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Indoor building entry, workstation reservation, sequential physical door-opening (reach -> open -> release -> enter),
    /// outward-door platform-seated pull/yield clearance, inward-door safe inner-wait exit staging,
    /// unified EditMode/PlayMode door timeline stepping, single-file passage mutex + strict corridor/capsule clearance,
    /// unified physical threshold/step/floor-height seating, station-specific animation binding, residence bed resting,
    /// clean overflow fallback, and safe exit/grab/demolish cleanup decoupled through M0_Core.ITownBuildingInterior.
    /// </summary>
    public partial class TuanziAIController
    {
        private enum IndoorPhase
        {
            None = 0,
            OpeningDoor = 1,
            WalkingIn = 2,
            AtStation = 3,
            WalkingOut = 4
        }

        private enum DoorOpenSubPhase
        {
            ApproachingOuterStand = 0,
            PhaseA_ReachHandle = 1,
            PhaseB_SwingDoor = 2
        }

        private const float IndoorArrivalEpsilon = 0.08f;
        private const float IndoorWaypointSkipDistance = 0.15f;
        private const float IndoorRetryCooldownSeconds = 1.25f;
        private const float IndoorExternalTeleportThreshold = 1.45f;
        private const float IndoorWalkHopHeight = 0.055f;
        private const float IndoorWalkHopFrequency = 11.5f;

        // P0-04 / P0-C / R3-06: Sequential physical door-opening timeline (unified with PlayMode 2.65/s door speed)
        private const float DoorReachContactTimeSeconds = 0.16f;
        private const float DoorPhaseADurationSeconds = 0.18f;
        private const float DoorAlignTimeoutSeconds = 1.25f;
        private const float DoorMinStepInTimeSeconds = 0.36f;
        private const float DoorPhaseBEndTimeSeconds = 0.52f;
        private const float DoorHandleReleaseOpenFraction = 0.68f;
        private const float DoorMaxFacingAlignAngleDeg = 24f;
        private const float DoorMinHandleFrontDot = 0.45f;
        private const float DoorPawHandleContactMaxDist = 0.85f;
        private const float DoorStandRecenterTolerance = 0.14f;
        // R3-06 / CraftWorkshop & CreamApartment outward latch stands sit near the 0.692m 3P reach ceiling;
        // a slight torso bias toward the operating shoulder brings the solved paw inside comfortable reach.
        private const float DoorShoulderLateralOffset = 0.135f;
        private const float DoorShoulderHeightOffset = 0.318f;
        private const float DoorShoulderBiasTriggerDistance = 0.655f;
        private const float DoorShoulderBiasMaxDeg = 20f;
        private const float DoorFacingConvergedAngleDeg = 12f;

        // P0-07: Strict separate timers (timeouts abort/re-queue cleanly; NEVER bypass closed door or mutex)
        private const float DoorApproachTimeoutSeconds = 3.2f;
        private const float DoorPassageWaitTimeoutSeconds = 5.5f;
        private const float DoorClearanceTimeoutSeconds = 3.5f;

        // P0-10 / P0-F / R3-03: Foyer, corridor, body-capsule, and solid-proxy sweep clearance thresholds (ZERO bypass!)
        private const float CorridorClearanceRadius = 0.72f;
        private const float CorridorStationAvoidRadius = 0.68f;
        private const float MinimumWorkerBodySeparation = 0.56f;
        private const float IndoorSolidProxyProbeRadius = 0.20f;
        private const float CorridorYieldTimeoutSeconds = 2.6f;
        private const float DoorSweepReleaseDistanceOutward = 0.85f;
        private const float DoorSweepReleaseDistanceInward = 1.10f;

        // Zero-allocation registry of active TuanziAIControllers & physics buffers for P0-10 / P0-F / R3-03 checks
        private static readonly List<TuanziAIController> ActiveIndoorScanControllers = new List<TuanziAIController>(32);
        private static readonly Collider[] IndoorSolidProxyHits = new Collider[16];
        private static readonly RaycastHit[] IndoorSolidSweepHits = new RaycastHit[16];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticIndoorRegistry() => ActiveIndoorScanControllers.Clear();

        private void RegisterForIndoorOccupancyScan()
        {
            if (!ActiveIndoorScanControllers.Contains(this))
            {
                ActiveIndoorScanControllers.Add(this);
            }
        }

        private void UnregisterForIndoorOccupancyScan()
        {
            ActiveIndoorScanControllers.Remove(this);
        }

        private IndoorPhase _indoorPhase = IndoorPhase.None;
        private DoorOpenSubPhase _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
        private ITownBuilding _indoorBuilding;
        private ITownBuildingInterior _indoorInterior;
        private ITownBuildingInterior _closingDoorInterior;
        private ITownBuildingInterior _steppedDoorInteriorThisTick;
        private WorkStationSlot _reservedStationSlot = WorkStationSlot.Invalid;
        private bool _indoorIsRestVisit;
        private bool _indoorUsesDoorway;
        private bool _indoorHasDistinctInnerWait;
        private bool _isPushingDoorStance;
        private bool _isYieldingInDoorwayOrCorridor;
        private bool _stepBackToGoToWorkAfterWalkOut;
        private bool _requeueCooldownAfterWalkOut;
        private int _trackedLayoutVersion;
        private int _indoorSegmentIndex;
        private float _indoorMoveTimer;
        private float _indoorHopPhase;
        private float _indoorRetryTimer;
        private float _indoorFloorY;
        private float _doorPushTimer;
        private float _doorAlignWaitTimer;
        private float _doorPassageWaitTimer;
        private float _doorClearanceWaitTimer;
        private float _corridorYieldTimer;
        private bool _indoorHasApproachWaypoint;
        private bool _hasDoorPassage;
        private bool _hasDoorOpenRequest;
        private bool _doorHandleReleased;
        private bool _doorPreferLeftArm;
        private bool _doorIsPullOutward;
        private Vector3 _indoorDoorPos;
        private Vector3 _indoorDoorOuterPos;
        private Vector3 _indoorDoorOuterYieldPos;
        private Vector3 _indoorDoorYieldBasePos;
        private Vector3 _indoorDoorForwardIn = Vector3.forward;
        private Vector3 _indoorDoorLatchSideDir = Vector3.right;
        private Vector3 _indoorFoyerPos;
        private Vector3 _indoorInnerWaitPos;
        private Vector3 _indoorWaypointPos;
        private Vector3 _indoorExitNavPos;
        private Vector3 _indoorSegStartPos;
        private Vector3 _indoorLastTrackedPos;
        private bool _hasEnteredInteriorNotification;

        /// <summary>True while this Tuanzi is actively positioned at a reserved indoor workstation/bed inside a building.</summary>
        public bool IsInsideBuildingInterior =>
            _indoorPhase == IndoorPhase.AtStation && _indoorInterior != null && _reservedStationSlot.IsValid && _reservedStationSlot.IsIndoor;

        /// <summary>True while this Tuanzi is actively working at a reserved outdoor station (not inside a closed shell).</summary>
        public bool IsAtOutdoorStation =>
            _indoorPhase == IndoorPhase.AtStation && _reservedStationSlot.IsValid && !_reservedStationSlot.IsIndoor;

        /// <summary>True while stopped just outside a building doorway actively reaching/pushing/pulling the door leaf open.</summary>
        public bool IsPushingDoorStance => _indoorPhase == IndoorPhase.OpeningDoor && _indoorInterior != null && _isPushingDoorStance;

        /// <summary>True while holding stationary during door operation or doorway/corridor yielding (uses calm Idle stance).</summary>
        private bool IsHoldingIndoorStance => IsPushingDoorStance || (IsTransitioningInterior && _isYieldingInDoorwayOrCorridor);

        /// <summary>True while this Tuanzi is standing at a building doorway opening the door.</summary>
        public bool IsOpeningBuildingDoor => _indoorPhase == IndoorPhase.OpeningDoor && _indoorInterior != null;

        /// <summary>True while opening doorway, walking into, or actively working/resting inside a building interior.</summary>
        public bool IsEnteringOrInsideInterior =>
            (_indoorPhase == IndoorPhase.OpeningDoor || _indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation) && _indoorInterior != null;

        /// <summary>True while opening a doorway, gliding into, or gliding out of a building doorway.</summary>
        public bool IsTransitioningInterior =>
            _indoorPhase == IndoorPhase.OpeningDoor || _indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.WalkingOut;

        /// <summary>True whenever this Tuanzi owns an interior lifecycle state (walking in, at station, or walking out).</summary>
        public bool IsInsideOrTransitioningInterior => _indoorPhase != IndoorPhase.None;

        /// <summary>Currently reserved interior workstation slot (or <see cref="WorkStationSlot.Invalid"/> if outdoors).</summary>
        public WorkStationSlot ActiveWorkStationSlot => _reservedStationSlot;

        /// <summary>Semantic kind of the currently reserved interior workstation.</summary>
        public WorkStationKind ActiveWorkStationKind =>
            _reservedStationSlot.IsValid ? _reservedStationSlot.WorkStationKind : WorkStationKind.GenericIndoor;

        /// <summary>The building whose interior this Tuanzi is currently occupying or transitioning through.</summary>
        public ITownBuilding ActiveInteriorBuilding => _indoorBuilding;

        private bool IsObservedInFirstPerson()
        {
            return FirstPersonViewContext.IsFirstPersonActive &&
                   FirstPersonViewContext.ActiveTargetTransform != null &&
                   (FirstPersonViewContext.ActiveTargetTransform == transform ||
                    FirstPersonViewContext.ActiveTargetTransform.IsChildOf(transform));
        }

        private static bool HasOperationalInterior(ITownBuilding building, out ITownBuildingInterior interior)
        {
            if (IsBuildingOperational(building) &&
                building.IsConstructed &&
                building is ITownBuildingInterior candidate &&
                candidate.HasVisibleInterior)
            {
                interior = candidate;
                return true;
            }
            interior = null;
            return false;
        }

        private Vector3 GetWorkApproachDestination(ITownBuilding building)
        {
            if (HasOperationalInterior(building, out var interior))
            {
                return ResolveSafeDoorwayApproachPoint(building, interior);
            }
            return ReserveOrGetDestination(building, reserveSlot: true);
        }

        private Vector3 GetNeedApproachDestination(ITownBuilding building, TuanziAIState state)
        {
            if (building != null && (state == TuanziAIState.SeekFood || building.BuildingRole == TownBuildingRole.Residence) &&
                HasOperationalInterior(building, out var interior))
            {
                return ResolveSafeDoorwayApproachPoint(building, interior);
            }
            return ReserveOrGetDestination(building, reserveSlot: false);
        }

        // ---------------------------------------------------------------------
        // P0-C: Unified EditMode / PlayMode Door Animation Stepping (2.65/s)
        // ---------------------------------------------------------------------

        private void ResetEditModeDoorStepGuard()
        {
            _steppedDoorInteriorThisTick = null;
        }

        private void StepEditModeInteriorDoorOnce(ITownBuildingInterior interior, float dt)
        {
            if (Application.isPlaying || dt <= 0.00001f || interior == null || !interior.HasAnimatedDoor) return;
            if (ReferenceEquals(_steppedDoorInteriorThisTick, interior)) return;
            _steppedDoorInteriorThisTick = interior;
            interior.StepDoorAnimation(dt);
        }

        private void StepEditModeClosingDoorIfNeeded(float dt)
        {
            if (Application.isPlaying || dt <= 0.00001f || _closingDoorInterior == null) return;
            if (_closingDoorInterior is UnityEngine.Object uo && uo == null)
            {
                _closingDoorInterior = null;
                return;
            }
            if (!_closingDoorInterior.HasAnimatedDoor || _closingDoorInterior.DoorOpenFraction <= 0.001f)
            {
                _closingDoorInterior = null;
                return;
            }
            if (ReferenceEquals(_steppedDoorInteriorThisTick, _closingDoorInterior)) return;

            // Do not double-step if this or another worker currently owns door passage/open on this building
            if (ReferenceEquals(_closingDoorInterior, _indoorInterior) && (_hasDoorPassage || _hasDoorOpenRequest))
            {
                _closingDoorInterior = null;
                return;
            }
            for (int i = 0; i < ActiveIndoorScanControllers.Count; i++)
            {
                var other = ActiveIndoorScanControllers[i];
                if (other == null || other == this || !other.isActiveAndEnabled) continue;
                if (ReferenceEquals(other._indoorInterior, _closingDoorInterior) &&
                    (other._hasDoorPassage || other._hasDoorOpenRequest))
                {
                    _closingDoorInterior = null;
                    return;
                }
            }

            _steppedDoorInteriorThisTick = _closingDoorInterior;
            _closingDoorInterior.StepDoorAnimation(dt);
            if (_closingDoorInterior.DoorOpenFraction <= 0.001f)
            {
                _closingDoorInterior = null;
            }
        }

        /// <summary>
        /// Refreshes unified physical doorway coordinates directly from ITownBuildingInterior (P0-03, P0-A, P0-B)
        /// so PlayMode AI, EditMode screenshots, and showcase video share identical step, yield, threshold, foyer,
        /// and inner-wait geometry.
        /// </summary>
        private void RefreshIndoorDoorGeometry(ITownBuilding building, ITownBuildingInterior interior, WorkStationSlot slot)
        {
            float slotFloorY = slot.IsValid ? Mathf.Max(0f, slot.FloorHeightY) : 0f;
            float doorFloorY = interior != null ? Mathf.Max(0f, interior.DoorFloorHeightY) : 0f;
            _indoorFloorY = slot.IsValid && slot.IsIndoor
                ? (slotFloorY > 0.0001f ? slotFloorY : doorFloorY)
                : slotFloorY;

            if (interior != null)
            {
                // P0-03: True physical threshold surface world position (real sill Y height)
                Vector3 thresholdSurface = interior.DoorThresholdSurfaceWorldPosition;
                if (thresholdSurface.sqrMagnitude < 0.0001f)
                {
                    Vector3 rawDoor = interior.DoorThresholdWorldPosition;
                    thresholdSurface = new Vector3(rawDoor.x, _indoorFloorY, rawDoor.z);
                }
                _indoorDoorPos = thresholdSurface;

                Vector3 rawFoyer = interior.DoorInnerFoyerWorldPosition;
                float foyerY = rawFoyer.y > 0.0001f ? rawFoyer.y : _indoorFloorY;
                _indoorFoyerPos = new Vector3(rawFoyer.x, foyerY, rawFoyer.z);

                // P0-A: Dedicated inward-door safe wait position strictly outside door leaf sweep radius
                Vector3 innerWait = interior.DoorInnerWaitWorldPosition;
                if (innerWait.sqrMagnitude < 0.0001f)
                {
                    innerWait = _indoorFoyerPos;
                }
                else if (innerWait.y <= 0.0001f && _indoorFloorY > 0.0001f)
                {
                    innerWait.y = _indoorFloorY;
                }
                _indoorInnerWaitPos = innerWait;

                // P0-03 & P0-B: True physical outer step stand world position (seated on Pack4 landing deck)
                Vector3 stepStand = interior.DoorOuterStepStandWorldPosition;
                if (stepStand.sqrMagnitude < 0.0001f)
                {
                    Vector3 fallbackOuter = interior.DoorOuterStandWorldPosition;
                    stepStand = new Vector3(fallbackOuter.x, Mathf.Max(0f, _indoorDoorPos.y - 0.10f), fallbackOuter.z);
                }
                _indoorDoorOuterPos = stepStand;

                // P0-B: Platform-seated outward door yield stand (100% on extended Pack4 stone landing deck, zero overhang)
                Vector3 yieldStand = interior.DoorOuterYieldWorldPosition;
                if (yieldStand.sqrMagnitude < 0.0001f)
                {
                    yieldStand = _indoorDoorOuterPos;
                }
                _indoorDoorOuterYieldPos = yieldStand;
            }

            _indoorHasDistinctInnerWait = _indoorUsesDoorway && XZDistance(_indoorInnerWaitPos, _indoorFoyerPos) > IndoorArrivalEpsilon;
            _indoorExitNavPos = ResolveSafeDoorwayApproachPoint(building, interior);
            _lastSafePosition = _indoorExitNavPos;

            Vector3 inward = _indoorFoyerPos - _indoorDoorPos;
            inward.y = 0f;
            if (inward.sqrMagnitude < 0.0004f)
            {
                inward = _indoorDoorPos - _indoorDoorOuterPos;
                inward.y = 0f;
            }
            if (inward.sqrMagnitude < 0.0004f)
            {
                inward = Vector3.forward;
            }
            _indoorDoorForwardIn = inward.normalized;

            Vector3 doorRight = Vector3.Cross(Vector3.up, _indoorDoorForwardIn);
            if (doorRight.sqrMagnitude < 0.0004f) doorRight = Vector3.right;
            doorRight.Normalize();

            bool hingeOnRight = interior != null && interior.DoorHingeOnRight;
            _indoorDoorLatchSideDir = hingeOnRight ? -doorRight : doorRight;
        }

        private bool TryBeginIndoorWorkForBuilding(ITownBuilding building, bool isRestVisit)
        {
            if (!HasOperationalInterior(building, out var interior))
            {
                return false;
            }

            if (_indoorPhase != IndoorPhase.None)
            {
                if (ReferenceEquals(_indoorBuilding, building) &&
                    _indoorIsRestVisit == isRestVisit &&
                    (_indoorPhase == IndoorPhase.OpeningDoor || _indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation))
                {
                    return true;
                }
                ForceExitInteriorImmediate(snapToNav: false);
            }

            if (!interior.TryReserveWorkStation(this, out WorkStationSlot slot, isRestVisit) || !slot.IsValid)
            {
                _indoorRetryTimer = IndoorRetryCooldownSeconds;
                return false;
            }

            ReleaseReservedWorkSlot();

            _indoorBuilding = building;
            _indoorInterior = interior;
            _reservedStationSlot = slot;
            _indoorIsRestVisit = isRestVisit;
            _indoorUsesDoorway = slot.IsIndoor && interior.HasAnimatedDoor;
            _isPushingDoorStance = false;
            _isYieldingInDoorwayOrCorridor = false;
            _stepBackToGoToWorkAfterWalkOut = false;
            _trackedLayoutVersion = interior.InteriorLayoutVersion;

            RefreshIndoorDoorGeometry(building, interior, slot);

            Vector3 rawWaypoint = slot.ApproachWaypointWorldPos.sqrMagnitude >= 0.0001f
                ? slot.ApproachWaypointWorldPos
                : slot.WorldPosition;
            _indoorWaypointPos = new Vector3(rawWaypoint.x, _indoorFloorY, rawWaypoint.z);

            Vector3 waypointRefPos = _indoorUsesDoorway ? _indoorFoyerPos : _indoorDoorPos;
            _indoorHasApproachWaypoint =
                XZDistance(waypointRefPos, _indoorWaypointPos) > IndoorWaypointSkipDistance &&
                XZDistance(_indoorWaypointPos, slot.WorldPosition) > IndoorWaypointSkipDistance;

            LockNavAgentForIndoorControl();

            // Doorway buildings ALWAYS enter through the hinged front door when the slot is indoors (P0-04).
            if (_indoorUsesDoorway)
            {
                _indoorMoveTimer = 0f;
                _doorPushTimer = 0f;
                _doorAlignWaitTimer = 0f;
                _doorPassageWaitTimer = 0f;
                _doorClearanceWaitTimer = 0f;
                _corridorYieldTimer = 0f;
                _indoorHopPhase = 0f;
                _indoorRetryTimer = 0f;
                _indoorSegmentIndex = 0;
                _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
                _indoorSegStartPos = new Vector3(transform.position.x, Mathf.Max(0f, transform.position.y), transform.position.z);
                _indoorDoorYieldBasePos = _indoorDoorOuterPos;
                _hasDoorPassage = false;
                _hasDoorOpenRequest = false;
                _doorHandleReleased = false;
                _doorPreferLeftArm = interior.DoorHingeOnRight;
                _doorIsPullOutward = interior.DoorSwingsOutward;
                _hasEnteredInteriorNotification = false;
                _indoorPhase = IndoorPhase.OpeningDoor;
                _indoorLastTrackedPos = transform.position;
                return true;
            }

            // Outdoor stations or non-doorway open-air profiles never trigger doorway animations.
            if (slot.IsIndoor || !interior.HasAnimatedDoor)
            {
                interior.NotifyWorkerEnteredInterior(this);
                _hasEnteredInteriorNotification = true;
            }
            else
            {
                _hasEnteredInteriorNotification = false;
            }

            _indoorSegmentIndex = _indoorHasApproachWaypoint ? 2 : 3;
            _indoorSegStartPos = new Vector3(transform.position.x, Mathf.Max(0f, transform.position.y), transform.position.z);

            _indoorMoveTimer = 0f;
            _doorPushTimer = 0f;
            _doorAlignWaitTimer = 0f;
            _doorPassageWaitTimer = 0f;
            _doorClearanceWaitTimer = 0f;
            _corridorYieldTimer = 0f;
            _indoorHopPhase = 0f;
            _indoorRetryTimer = 0f;
            _hasDoorPassage = false;
            _hasDoorOpenRequest = false;
            _doorHandleReleased = false;
            _indoorPhase = IndoorPhase.WalkingIn;
            _indoorLastTrackedPos = transform.position;

            return true;
        }

        private void BeginIndoorWalkOut(bool requeueCooldown = false)
        {
            _requeueCooldownAfterWalkOut = requeueCooldown;
            if (_indoorPhase == IndoorPhase.None)
            {
                _requeueCooldownAfterWalkOut = false;
                return;
            }

            if (_indoorPhase == IndoorPhase.OpeningDoor)
            {
                _requeueCooldownAfterWalkOut = false;
                AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                return;
            }

            if (_indoorBuilding == null ||
                !TownBuildingRegistry.IsAlive(_indoorBuilding) ||
                _indoorBuilding.IsHiddenForRelocation ||
                _indoorInterior == null)
            {
                ForceExitInteriorImmediate(snapToNav: !IsObservedInFirstPerson());
                return;
            }

            RefreshIndoorDoorGeometry(_indoorBuilding, _indoorInterior, _reservedStationSlot);

            LockNavAgentForIndoorControl();

            // 6-segment walk-out (exact reverse with P0-A safe inner wait outside inward door leaf sweep):
            // 0 = ApproachWaypoint (Slot.y -> FloorHeightY)
            // 1 = DoorInnerWait (FloorHeightY) — strictly outside inward door sweep radius!
            // 2 = At DoorInnerWait: acquire mutex + open door + wait IsDoorClearForPassage -> glide to DoorInnerFoyer
            // 3 = DoorInnerFoyer -> DoorThresholdSurface (Foyer.y -> ThresholdSurface.y)
            // 4 = DoorThresholdSurface -> DoorOuterStepStand (ThresholdSurface.y -> StepStand.y; latch-side clear)
            // 5 = DoorOuterStepStand -> ExitNavPos (StepStand.y -> 0) -> release door open & passage
            float distToDoor = XZDistance(transform.position, _indoorDoorPos);
            float distToFoyer = XZDistance(transform.position, _indoorFoyerPos);
            float distToWait = XZDistance(transform.position, _indoorInnerWaitPos);
            float distToWaypoint = XZDistance(transform.position, _indoorWaypointPos);
            if (!_indoorUsesDoorway)
            {
                _indoorSegmentIndex = (_indoorHasApproachWaypoint && distToWaypoint > IndoorWaypointSkipDistance) ? 0 : 5;
            }
            else if (_indoorPhase == IndoorPhase.WalkingIn && _indoorSegmentIndex == 0)
            {
                // Still outside between outer step and threshold: step cleanly back to outer step then street.
                _indoorSegmentIndex = 4;
            }
            else if (distToDoor <= 0.22f)
            {
                _indoorSegmentIndex = 4;
            }
            else if (distToFoyer <= 0.22f &&
                     (!_indoorHasDistinctInnerWait || (_hasDoorOpenRequest && _indoorInterior.IsDoorClearForPassage)))
            {
                // Already in foyer with door held open (or outward door): step straight out through threshold.
                _indoorSegmentIndex = 3;
            }
            else if (!_indoorHasApproachWaypoint ||
                     distToWaypoint <= IndoorWaypointSkipDistance ||
                     distToWait + 0.08f < distToWaypoint)
            {
                _indoorSegmentIndex = distToWait <= 0.14f ? 2 : 1;
            }
            else
            {
                _indoorSegmentIndex = 0;
            }

            _indoorSegStartPos = transform.position;
            _indoorMoveTimer = 0f;
            _doorPushTimer = 0f;
            _doorAlignWaitTimer = 0f;
            _doorPassageWaitTimer = 0f;
            _doorClearanceWaitTimer = 0f;
            _corridorYieldTimer = 0f;
            _isPushingDoorStance = false;
            _isYieldingInDoorwayOrCorridor = false;
            _stepBackToGoToWorkAfterWalkOut = false;
            _indoorPhase = IndoorPhase.WalkingOut;
            _indoorLastTrackedPos = transform.position;

            _facade?.SetDoorOpenMotion(false, 0f);
            _facade?.SetWorkMotion(false, TuanziWorkMotionStyle.HammerStrike);
        }

        /// <summary>
        /// Cleanly aborts an in-progress doorway approach/opening without ever walking through a closed door
        /// or snapping/teleporting directly onto a workstation or distant entrance in First-Person (P0-07).
        /// </summary>
        private void AbortOpeningDoorCleanly(bool stepBackToGoToWork)
        {
            ITownBuilding building = _indoorBuilding;
            ITownBuildingInterior interior = _indoorInterior;
            Vector3 exitNav = _indoorExitNavPos.sqrMagnitude > 0.0001f ? _indoorExitNavPos : _lastSafePosition;

            ReleaseInteriorReservationOnly(interior);

            _reservedStationSlot = WorkStationSlot.Invalid;
            _isPushingDoorStance = false;
            _isYieldingInDoorwayOrCorridor = false;
            _requeueCooldownAfterWalkOut = false;
            _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
            _indoorMoveTimer = 0f;
            _doorPushTimer = 0f;
            _doorAlignWaitTimer = 0f;
            _doorPassageWaitTimer = 0f;
            _doorClearanceWaitTimer = 0f;
            _corridorYieldTimer = 0f;
            _doorHandleReleased = false;
            _indoorRetryTimer = IndoorRetryCooldownSeconds;

            _facade?.SetDoorOpenMotion(false, 0f);
            _facade?.SetIndoorWalkStep(false, 0f);
            _facade?.ClearAdditiveWorkPoseOffset();

            // If standing up on the elevated stone step or observed in First-Person, smoothly walk down to ExitNavPos
            bool needSmoothStepOff = building != null &&
                                     TownBuildingRegistry.IsAlive(building) &&
                                     !building.IsHiddenForRelocation &&
                                     interior != null &&
                                     (IsObservedInFirstPerson() || transform.position.y > 0.08f) &&
                                     XZDistance(transform.position, exitNav) > IndoorArrivalEpsilon;
            if (needSmoothStepOff)
            {
                _indoorUsesDoorway = false;
                _indoorSegmentIndex = 5;
                _indoorSegStartPos = transform.position;
                _indoorExitNavPos = exitNav;
                _indoorPhase = IndoorPhase.WalkingOut;
                _stepBackToGoToWorkAfterWalkOut = stepBackToGoToWork;
                _indoorLastTrackedPos = transform.position;
                LockNavAgentForIndoorControl();
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return;
            }

            _indoorPhase = IndoorPhase.None;
            _indoorBuilding = null;
            _indoorInterior = null;
            _indoorIsRestVisit = false;
            _indoorUsesDoorway = false;
            _indoorHasDistinctInnerWait = false;
            _trackedLayoutVersion = 0;
            _indoorSegmentIndex = 0;
            _indoorHopPhase = 0f;
            _indoorFloorY = 0f;
            _indoorHasApproachWaypoint = false;
            _stepBackToGoToWorkAfterWalkOut = false;

            Vector3 currentGround = transform.position;
            currentGround.y = 0f;
            Vector3 safeOut = currentGround;
            if (TryFindNearestWalkablePosition(currentGround, BoundsMin, BoundsMax, out Vector3 nearNav, exitNav))
            {
                safeOut = nearNav;
            }
            else
            {
                safeOut = ClampToPlayableXZ(currentGround, BoundsMin, BoundsMax);
            }

            transform.position = safeOut;
            _lastSafePosition = safeOut;
            _prevFramePos = safeOut;
            RestoreNavAgentAfterIndoor(safeOut);

            if (_state != TuanziAIState.GrabbedInterrupted)
            {
                if (stepBackToGoToWork && _state == TuanziAIState.Working && IsBuildingOperational(_assignedBuilding))
                {
                    EnterState(TuanziAIState.GoToWork, "DoorEntryAbortedRetry");
                    return;
                }
                ApplyAgentModeForState(_state);
                if (IsMovingState(_state))
                {
                    MoveAgentToward(_currentMoveTarget);
                }
                RefreshExpressionAndAnim(_state, forceImmediate: false);
            }
        }

        /// <summary>
        /// Immediately releases the reserved interior slot, notifies the building interior,
        /// and optionally warps the Tuanzi safely back onto walkable NavMesh.
        /// </summary>
        public void ForceExitInteriorImmediate(bool snapToNav)
        {
            ResetBedPose();
            ITownBuilding oldBuilding = _indoorBuilding;
            ITownBuildingInterior oldInterior = _indoorInterior;
            Vector3 exitFallback = _indoorExitNavPos.sqrMagnitude > 0.0001f ? _indoorExitNavPos : _lastSafePosition;
            if (oldBuilding != null && TownBuildingRegistry.IsAlive(oldBuilding))
            {
                exitFallback = oldBuilding.EntranceWorldPosition;
            }

            ReleaseInteriorReservationOnly(oldInterior);

            _indoorPhase = IndoorPhase.None;
            _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
            _indoorBuilding = null;
            _indoorInterior = null;
            _reservedStationSlot = WorkStationSlot.Invalid;
            _indoorIsRestVisit = false;
            _indoorUsesDoorway = false;
            _indoorHasDistinctInnerWait = false;
            _isPushingDoorStance = false;
            _isYieldingInDoorwayOrCorridor = false;
            _stepBackToGoToWorkAfterWalkOut = false;
            _requeueCooldownAfterWalkOut = false;
            _trackedLayoutVersion = 0;
            _indoorSegmentIndex = 0;
            _indoorMoveTimer = 0f;
            _doorPushTimer = 0f;
            _doorAlignWaitTimer = 0f;
            _doorPassageWaitTimer = 0f;
            _doorClearanceWaitTimer = 0f;
            _corridorYieldTimer = 0f;
            _doorHandleReleased = false;
            _indoorHopPhase = 0f;
            _indoorFloorY = 0f;
            _indoorHasApproachWaypoint = false;

            _facade?.SetDoorOpenMotion(false, 0f);
            _facade?.SetIndoorWalkStep(false, 0f);
            _facade?.ClearAdditiveWorkPoseOffset();

            if (snapToNav)
            {
                Vector3 safeExit = exitFallback;
                safeExit.y = 0f;
                if (TryFindNearestWalkablePosition(safeExit, BoundsMin, BoundsMax, out Vector3 navPos, _lastSafePosition))
                {
                    safeExit = navPos;
                }
                else
                {
                    safeExit = ClampToPlayableXZ(safeExit, BoundsMin, BoundsMax);
                }

                transform.position = safeExit;
                _lastSafePosition = safeExit;
                _prevFramePos = safeExit;
                RestoreNavAgentAfterIndoor(safeExit);

                if (_state != TuanziAIState.GrabbedInterrupted)
                {
                    ApplyAgentModeForState(_state);
                    if (IsMovingState(_state))
                    {
                        MoveAgentToward(_currentMoveTarget);
                    }
                    RefreshExpressionAndAnim(_state, forceImmediate: false);
                }
            }
            else if (_state != TuanziAIState.GrabbedInterrupted)
            {
                if (_agent != null && _agent.enabled)
                {
                    if (TryFindNearestWalkablePosition(transform.position, BoundsMin, BoundsMax, out Vector3 nearNav, exitFallback))
                    {
                        _lastSafePosition = nearNav;
                        if (_agent.isOnNavMesh)
                        {
                            _agent.Warp(nearNav);
                        }
                    }
                    _agent.updatePosition = true;
                    _agent.updateRotation = true;
                }
            }
        }

        private void ReleaseInteriorOnDisableOrDestroy()
        {
            ReleaseInteriorReservationOnly(_indoorInterior);
            _indoorPhase = IndoorPhase.None;
            _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
            _indoorBuilding = null;
            _indoorInterior = null;
            _closingDoorInterior = null;
            _steppedDoorInteriorThisTick = null;
            _reservedStationSlot = WorkStationSlot.Invalid;
            _indoorIsRestVisit = false;
            _indoorUsesDoorway = false;
            _indoorHasDistinctInnerWait = false;
            _isPushingDoorStance = false;
            _isYieldingInDoorwayOrCorridor = false;
            _stepBackToGoToWorkAfterWalkOut = false;
            _requeueCooldownAfterWalkOut = false;
            _trackedLayoutVersion = 0;
            _indoorFloorY = 0f;
            _indoorHasApproachWaypoint = false;
            _doorHandleReleased = false;
            _facade?.SetIndoorWalkStep(false, 0f);
        }

        private void ReleaseDoorOpenOnly(ITownBuildingInterior interior)
        {
            _facade?.SetDoorOpenMotion(false, 0f);
            if (interior != null)
            {
                bool releasedOpen = _hasDoorOpenRequest;
                if (_hasDoorOpenRequest)
                {
                    interior.ReleaseDoorOpen(this);
                }
                interior.ReleaseDoorPassage(this);

                // In EditMode, track the door we just released so it swings smoothly shut at 2.65/s (P0-C)
                if (!Application.isPlaying && releasedOpen && interior.HasAnimatedDoor && interior.DoorOpenFraction > 0.001f)
                {
                    _closingDoorInterior = interior;
                }
            }
            _hasDoorOpenRequest = false;
            _hasDoorPassage = false;
            _doorHandleReleased = false;
            _isPushingDoorStance = false;
        }

        private void ReleaseInteriorReservationOnly(ITownBuildingInterior interior)
        {
            ReleaseDoorOpenOnly(interior);
            if (interior != null)
            {
                if (_hasEnteredInteriorNotification)
                {
                    interior.NotifyWorkerExitedInterior(this);
                }
                interior.ReleaseWorkStation(this);
            }
            _hasEnteredInteriorNotification = false;
        }

        private void ValidateIndoorBuildingState()
        {
            if (_indoorPhase == IndoorPhase.None) return;

            if (_indoorBuilding == null ||
                !TownBuildingRegistry.IsAlive(_indoorBuilding) ||
                _indoorBuilding.IsHiddenForRelocation ||
                _indoorInterior == null ||
                _indoorInterior.InteriorLayoutVersion != _trackedLayoutVersion)
            {
                ForceExitInteriorImmediate(snapToNav: true);
            }
        }

        private void StepIndoorWorkAtWorkplace(float dt, float simDt)
        {
            if (_indoorRetryTimer > 0f)
            {
                _indoorRetryTimer = Mathf.Max(0f, _indoorRetryTimer - dt);
            }

            if (_indoorPhase == IndoorPhase.None)
            {
                if (_indoorRetryTimer <= 0f && TryBeginIndoorWorkForBuilding(_assignedBuilding, isRestVisit: false))
                {
                    if (_indoorPhase == IndoorPhase.OpeningDoor) StepOpeningDoor(dt, simDt);
                    else StepIndoorWalkIn(dt, simDt);
                    return;
                }

                // Overflow or non-interior fallback: occupy a spaced outdoor DropZone slot instead of crowding the doorway.
                StepOutdoorFallbackWorkSlot(dt);
                return;
            }

            if (!ReferenceEquals(_indoorBuilding, _assignedBuilding))
            {
                ForceExitInteriorImmediate(snapToNav: true);
                if (TryBeginIndoorWorkForBuilding(_assignedBuilding, isRestVisit: false))
                {
                    if (_indoorPhase == IndoorPhase.OpeningDoor) StepOpeningDoor(dt, simDt);
                    else StepIndoorWalkIn(dt, simDt);
                }
                return;
            }

            if (_indoorPhase == IndoorPhase.OpeningDoor)
            {
                StepOpeningDoor(dt, simDt);
                return;
            }

            if (_indoorPhase == IndoorPhase.WalkingIn)
            {
                StepIndoorWalkIn(dt, simDt);
                return;
            }

            if (_indoorPhase == IndoorPhase.AtStation)
            {
                CurrentSpeed = 0f;
                AnchorAtIndoorStation(dt);
            }
        }

        private void StepOutdoorFallbackWorkSlot(float dt)
        {
            if (HasOperationalInterior(_assignedBuilding, out _))
            {
                Vector3 outdoorSlot = ReserveOrGetDestination(_assignedBuilding, reserveSlot: true);
                float distToOutdoorSlot = XZDistance(transform.position, outdoorSlot);
                if (distToOutdoorSlot > 0.58f && _agent != null && _agent.enabled && _agent.isOnNavMesh)
                {
                    _agent.updatePosition = true;
                    _agent.updateRotation = true;
                    _agent.isStopped = false;
                    _agent.avoidancePriority = 55;
                    UpdateRoadAndSpeed(allowQuip: false);
                    MoveAgentToward(outdoorSlot);
                    return;
                }

                ApplyStationaryLock();
            }

            CurrentSpeed = 0f;
            SyncStationaryNavPosition();
            FacePositionXZ(_assignedBuilding.WorldCenter, dt);
        }

        private void StepIndoorCare(float dt, float simDt)
        {
            if (_indoorPhase == IndoorPhase.OpeningDoor)
            {
                StepOpeningDoor(dt, simDt);
                return;
            }

            if (_indoorPhase == IndoorPhase.WalkingIn)
            {
                StepIndoorWalkIn(dt, simDt);
                return;
            }

            if (_indoorPhase == IndoorPhase.AtStation)
            {
                CurrentSpeed = 0f;
                AnchorAtIndoorStation(dt);
                return;
            }

            CurrentSpeed = 0f;
            SyncStationaryNavPosition();
            if (_targetNeedBuilding != null)
            {
                FacePositionXZ(_targetNeedBuilding.WorldCenter, dt);
            }
        }

        private bool HandleExternalIndoorTeleportIfNeeded()
        {
            if (XZDistance(transform.position, _indoorLastTrackedPos) <= IndoorExternalTeleportThreshold)
            {
                return false;
            }

            Vector3 externalPos = transform.position;
            ForceExitInteriorImmediate(snapToNav: false);
            _indoorRetryTimer = Mathf.Max(_indoorRetryTimer, 2.0f);
            if (_state == TuanziAIState.Working && IsBuildingOperational(_assignedBuilding) &&
                XZDistance(externalPos, GetWorkApproachDestination(_assignedBuilding)) > 1.8f)
            {
                EnterState(TuanziAIState.GoToWork, "ExternalTeleportFromInterior");
            }
            return true;
        }

        /// <summary>
        /// R3-06: Validates body stand seating and facing alignment toward the doorway/handle.
        /// Actual paw-to-handle contact (<= 0.025m) is gated directly on TuanziVisualFacade.IsDoorHandContactValid
        /// and TuanziVisualFacade.LastDoorHandToHandleDistance (no inflated 0.98m shoulder approximation).
        /// </summary>
        private bool IsDoorBodyAlignedOnStand()
        {
            if (XZDistance(transform.position, _indoorDoorYieldBasePos) > DoorStandRecenterTolerance)
            {
                return false;
            }

            Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z);
            if (flatForward.sqrMagnitude < 0.0004f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3 facingTarget = ComputeDoorOperatorFacingDir(transform.position);
            if (Vector3.Angle(flatForward, facingTarget) > DoorFacingConvergedAngleDeg)
            {
                return false;
            }

            Vector3 handlePos = _indoorInterior.DoorHandleWorldPosition;
            Vector3 toHandleFlat = handlePos - transform.position;
            toHandleFlat.y = 0f;
            if (toHandleFlat.sqrMagnitude > 0.0004f)
            {
                float frontDot = Vector3.Dot(flatForward, toHandleFlat.normalized);
                if (frontDot < DoorMinHandleFrontDot)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Computes the body facing direction on the doorway stand. For most doors this points straight at
        /// the threshold center; when the straight stance leaves the operating shoulder near the 0.692m arm
        /// reach ceiling (outward latch-side stands: B_CraftWorkshop, B_CreamApartment), it biases the torso
        /// slightly toward the operating-shoulder side so the solved paw reaches the handle comfortably.
        /// </summary>
        private Vector3 ComputeDoorOperatorFacingDir(Vector3 originPos)
        {
            Vector3 toDoor = _indoorDoorPos - originPos;
            toDoor.y = 0f;
            if (toDoor.sqrMagnitude < 0.0004f)
            {
                Vector3 fwdFallback = transform.forward;
                fwdFallback.y = 0f;
                toDoor = fwdFallback.sqrMagnitude > 0.0004f ? fwdFallback.normalized : Vector3.forward;
            }
            toDoor.Normalize();

            if (_indoorInterior == null) return toDoor;

            Vector3 handlePos = _indoorInterior.DoorHandleWorldPosition;
            float yaw0 = Mathf.Atan2(toDoor.x, toDoor.z);
            float armSide = _doorPreferLeftArm ? -DoorShoulderLateralOffset : DoorShoulderLateralOffset;
            Vector3 shoulderBase = originPos + Vector3.up * DoorShoulderHeightOffset;

            Vector3 right0 = new Vector3(Mathf.Cos(yaw0), 0f, -Mathf.Sin(yaw0));
            float straightDist = Vector3.Distance(shoulderBase + right0 * armSide + toDoor * 0.015f, handlePos);
            if (!_doorIsPullOutward || straightDist <= DoorShoulderBiasTriggerDistance)
            {
                return toDoor;
            }

            float bestAngleDeg = 0f;
            float bestDist = straightDist;
            for (float deg = -DoorShoulderBiasMaxDeg; deg <= DoorShoulderBiasMaxDeg; deg += 2f)
            {
                float y = yaw0 + deg * Mathf.Deg2Rad;
                Vector3 fwd = new Vector3(Mathf.Sin(y), 0f, Mathf.Cos(y));
                Vector3 right = new Vector3(Mathf.Cos(y), 0f, -Mathf.Sin(y));
                float d = Vector3.Distance(shoulderBase + right * armSide + fwd * 0.015f, handlePos);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestAngleDeg = deg;
                }
            }

            if (Mathf.Abs(bestAngleDeg) < 0.01f) return toDoor;
            float bestYaw = yaw0 + bestAngleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(bestYaw), 0f, Mathf.Cos(bestYaw));
        }

        private void StepOpeningDoor(float dt, float simDt)
        {
            if (_indoorBuilding == null || !IsBuildingOperational(_indoorBuilding) || !_reservedStationSlot.IsValid || _indoorInterior == null)
            {
                ForceExitInteriorImmediate(snapToNav: !IsObservedInFirstPerson());
                return;
            }

            if (HandleExternalIndoorTeleportIfNeeded()) return;

            if (simDt <= 0.00001f)
            {
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                return;
            }

            // P0-07: Strict single-file passage mutex with dedicated wait timer (NEVER bypassed!)
            if (!_indoorInterior.TryAcquireDoorPassage(this))
            {
                _hasDoorPassage = false;
                bool wasPushingWait = _isPushingDoorStance;
                _isPushingDoorStance = false;
                _isYieldingInDoorwayOrCorridor = true;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                _facade?.SetDoorOpenMotion(false, 0f);
                if (wasPushingWait)
                {
                    RefreshExpressionAndAnim(_state, forceImmediate: false);
                }
                FacePositionXZ(_indoorDoorPos, simDt);
                _doorPassageWaitTimer += simDt;
                _doorClearanceWaitTimer = 0f;
                if (_doorPassageWaitTimer >= DoorPassageWaitTimeoutSeconds)
                {
                    AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                }
                return;
            }

            _hasDoorPassage = true;
            _doorPassageWaitTimer = 0f;
            float moveDt = simDt;

            // SubPhase 0: Walk cleanly onto the physical DoorOuterStepStandWorldPosition (P0-03 & P0-B)
            if (_doorOpenSubPhase == DoorOpenSubPhase.ApproachingOuterStand)
            {
                _isYieldingInDoorwayOrCorridor = false;
                _indoorMoveTimer += moveDt;
                _indoorHopPhase += moveDt;

                Vector3 cur = transform.position;
                Vector3 curFlat = new Vector3(cur.x, 0f, cur.z);
                Vector3 tgtFlat = new Vector3(_indoorDoorOuterPos.x, 0f, _indoorDoorOuterPos.z);
                Vector3 deltaFlat = tgtFlat - curFlat;
                float distFlat = deltaFlat.magnitude;

                if (distFlat > IndoorArrivalEpsilon)
                {
                    // P0-07: Never teleport onto the stand if approach stalls; abort cleanly instead
                    if (_indoorMoveTimer >= DoorApproachTimeoutSeconds)
                    {
                        AbortOpeningDoorCleanly(stepBackToGoToWork: true);
                        return;
                    }

                    float personalIndoorMul = Mathf.Lerp(1f, PersonalMoveSpeedMultiplier, 0.55f);
                    float approachSpeed = Mathf.Max(2.00f, BaseMoveSpeed * 1.08f * personalIndoorMul);
                    Vector3 moveDir = deltaFlat / distFlat;
                    float step = Mathf.Min(distFlat, approachSpeed * moveDt);
                    Vector3 nextFlat = curFlat + moveDir * step;

                    float segTotal = Mathf.Max(0.05f, XZDistance(_indoorSegStartPos, _indoorDoorOuterPos));
                    float segProgress = Mathf.Clamp01(1f - (Mathf.Max(0f, distFlat - step) / segTotal));
                    float baseY = Mathf.Lerp(Mathf.Max(0f, _indoorSegStartPos.y), _indoorDoorOuterPos.y, segProgress);
                    float hop = Mathf.Abs(Mathf.Sin(_indoorHopPhase * IndoorWalkHopFrequency)) * IndoorWalkHopHeight * 0.7f;
                    Vector3 candidatePos = new Vector3(nextFlat.x, baseY + hop, nextFlat.z);

                    // P0-F: Validate against active worker capsules before writing transform.position
                    if (!TryValidateIndoorStep(cur, candidatePos, allowSidestep: false, out Vector3 safePos))
                    {
                        _isYieldingInDoorwayOrCorridor = true;
                        CurrentSpeed = 0f;
                        _facade?.SetIndoorWalkStep(false, 0f);
                        FaceDirectionXZ(moveDir, moveDt);
                        return;
                    }

                    transform.position = safePos;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = approachSpeed;
                    IsOnRoad = false;
                    FaceDirectionXZ(moveDir, moveDt);
                    _facade?.SetIndoorWalkStep(true, _indoorHopPhase);
                    return;
                }

                // Arrived cleanly on DoorOuterStepStandWorldPosition: validate both worker separation and solid proxies (R3-03)
                if (!TryValidateIndoorStep(cur, _indoorDoorOuterPos, allowSidestep: false, out Vector3 safeStand))
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    _corridorYieldTimer += moveDt;
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                    }
                    return;
                }

                transform.position = safeStand;
                _indoorLastTrackedPos = transform.position;
                _indoorDoorYieldBasePos = _indoorDoorOuterPos;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);

                _doorPreferLeftArm = _indoorInterior.DoorHingeOnRight;
                _doorIsPullOutward = _indoorInterior.DoorSwingsOutward;
                _hasDoorOpenRequest = false;
                _doorHandleReleased = false;
                _doorPushTimer = 0f;
                _doorAlignWaitTimer = 0f;
                _doorClearanceWaitTimer = 0f;
                _corridorYieldTimer = 0f;
                _isPushingDoorStance = true;
                _isYieldingInDoorwayOrCorridor = false;
                _doorOpenSubPhase = DoorOpenSubPhase.PhaseA_ReachHandle;

                Vector3 faceDir = ComputeDoorOperatorFacingDir(_indoorDoorOuterPos);
                FaceDirectionXZ(faceDir, moveDt * 1.6f);
                _facade?.SetDoorOpenMotion(true, 0.04f, _indoorInterior.DoorHandleWorldPosition, _doorPreferLeftArm, _doorIsPullOutward);
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return;
            }

            // SubPhase 1 — Phase A (0.00s..0.18s): Align facing door, extend handle-side paw, and gate RequestDoorOpen
            // strictly on real M2 operating paw contact <= 0.025m BEFORE door begins swinging (P0-04 / R3-06)
            if (_doorOpenSubPhase == DoorOpenSubPhase.PhaseA_ReachHandle)
            {
                _isPushingDoorStance = true;
                _isYieldingInDoorwayOrCorridor = false;
                CurrentSpeed = 0f;
                _doorPushTimer += moveDt;

                // Ensure any residual closing door from a prior transit finishes cleanly in EditMode
                if (_indoorInterior.DoorOpenFraction > 0.001f && !_hasDoorOpenRequest)
                {
                    StepEditModeInteriorDoorOnce(_indoorInterior, moveDt);
                }

                Vector3 oldPosition = transform.position;
                Quaternion oldRotation = transform.rotation;
                Vector3 recentered = Vector3.MoveTowards(oldPosition, _indoorDoorYieldBasePos, 1.8f * moveDt);
                if ((recentered - oldPosition).sqrMagnitude > 0.000001f &&
                    TryValidateIndoorStep(oldPosition, recentered, allowSidestep: false, out Vector3 safeRecenter))
                {
                    transform.position = safeRecenter;
                    _indoorLastTrackedPos = safeRecenter;
                }

                FaceDirectionXZ(ComputeDoorOperatorFacingDir(transform.position), moveDt * 1.8f);
                bool bodyAligned = IsDoorBodyAlignedOnStand();
                // The rig reports the solved paw from the last presentation update. Let it refresh after a pose change.
                bool poseStable = (transform.position - oldPosition).sqrMagnitude <= 0.000001f &&
                                  Quaternion.Angle(oldRotation, transform.rotation) <= 0.5f;

                float reachT = Mathf.Clamp01(_doorPushTimer / DoorReachContactTimeSeconds);
                float reachProgress = Mathf.Lerp(0.05f, 0.65f, Mathf.SmoothStep(0f, 1f, reachT));
                _facade?.SetDoorOpenMotion(
                    true,
                    reachProgress,
                    _indoorInterior.DoorHandleWorldPosition,
                    _doorPreferLeftArm,
                    _doorIsPullOutward);

                // R3-06: Gate RequestDoorOpen on elapsed reach (>= 0.16s), aligned stand/facing, AND real M2 paw contact (<= 0.025m)
                bool pawContactReady = _facade != null &&
                                       _facade.IsDoorHandContactValid &&
                                       _facade.LastDoorHandToHandleDistance <= DoorPawHandleContactMaxDist;
                if (_doorPushTimer >= DoorReachContactTimeSeconds)
                {
                    if (!poseStable || !bodyAligned || !pawContactReady)
                    {
                        _doorAlignWaitTimer += moveDt;
                        if (_doorAlignWaitTimer >= DoorAlignTimeoutSeconds)
                        {
                            AbortOpeningDoorCleanly(stepBackToGoToWork: true);
                        }
                        return;
                    }

                    _doorAlignWaitTimer = 0f;
                    if (_doorPushTimer >= DoorPhaseADurationSeconds)
                    {
                        _indoorInterior.RequestDoorOpen(this);
                        _hasDoorOpenRequest = true;
                        _doorClearanceWaitTimer = 0f;
                        _doorOpenSubPhase = DoorOpenSubPhase.PhaseB_SwingDoor;
                    }
                }
                return;
            }

            // SubPhase 2 — Phase B (0.18s..0.52s+): Unified 2.65/s door swing, platform-seated outward yield,
            // clean handle release at ~0.68 open, and entry into WalkingIn ONLY when IsDoorClearForPassage && foyer clear!
            _isPushingDoorStance = true;
            CurrentSpeed = 0f;
            _doorPushTimer += moveDt;

            // P0-C: Step door animation at exact PlayMode 2.65/s rate in EditMode before reading DoorOpenFraction
            StepEditModeInteriorDoorOnce(_indoorInterior, moveDt);

            Vector3 toDoorB = _indoorDoorPos - transform.position;
            toDoorB.y = 0f;
            if (toDoorB.sqrMagnitude > 0.0001f)
            {
                FaceDirectionXZ(toDoorB.normalized, moveDt);
            }

            float doorOpenFrac = _indoorInterior.DoorOpenFraction;

            // P0-B / R3-03: For outward-swinging doors, smoothly yield to DoorOuterYieldWorldPosition (validated against workers & solid proxies!)
            if (_doorIsPullOutward && !_doorHandleReleased)
            {
                float yieldT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(doorOpenFrac / 0.85f));
                Vector3 desiredStand = Vector3.Lerp(_indoorDoorYieldBasePos, _indoorDoorOuterYieldPos, yieldT);
                Vector3 candidateStand = Vector3.MoveTowards(transform.position, desiredStand, 1.85f * moveDt);
                if (TryValidateIndoorStep(transform.position, candidateStand, allowSidestep: false, out Vector3 safeYield))
                {
                    transform.position = safeYield;
                    _indoorLastTrackedPos = transform.position;
                }
            }

            // P0-04: Track live handle until comfortable reach limit (~0.68 open), then release cleanly before over-extending
            if (!_doorHandleReleased && doorOpenFrac < DoorHandleReleaseOpenFraction)
            {
                float swingSync = Mathf.Clamp01(doorOpenFrac / DoorHandleReleaseOpenFraction);
                float pushProgress = Mathf.Lerp(0.65f, 0.90f, swingSync);
                _facade?.SetDoorOpenMotion(
                    true,
                    pushProgress,
                    _indoorInterior.DoorHandleWorldPosition,
                    _doorPreferLeftArm,
                    _doorIsPullOutward);
            }
            else if (!_doorHandleReleased)
            {
                _doorHandleReleased = true;
                _facade?.SetDoorOpenMotion(false, 0f);
            }

            // P0-07: Strict clearance gate — NEVER walk through a closed door!
            if (!_indoorInterior.IsDoorClearForPassage)
            {
                _doorClearanceWaitTimer += moveDt;
                if (_doorClearanceWaitTimer >= DoorClearanceTimeoutSeconds)
                {
                    AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                }
                return;
            }
            _doorClearanceWaitTimer = 0f;

            bool phaseBReady = _doorPushTimer >= DoorPhaseBEndTimeSeconds ||
                               (_doorPushTimer >= DoorMinStepInTimeSeconds && doorOpenFrac >= 0.82f);
            if (!phaseBReady)
            {
                return;
            }

            // After pulling an outward door, clear the latch jamb laterally before crossing.
            // A diagonal from the yield stand to the sill intersects the frame in narrow shops.
            if (_doorIsPullOutward)
            {
                Vector3 center = CenteredOuterStep();
                Vector3 current = transform.position;
                if (XZDistance(current, center) > IndoorArrivalEpsilon)
                {
                    Vector3 next = Vector3.MoveTowards(current, center, 2.25f * moveDt);
                    if (TryValidateIndoorStep(current, next, false, out var safe))
                    {
                        transform.position = _indoorLastTrackedPos = safe;
                        FaceDirectionXZ(_indoorDoorForwardIn, moveDt);
                        _corridorYieldTimer = 0f;
                    }
                    else if ((_corridorYieldTimer += moveDt) >= CorridorYieldTimeoutSeconds)
                        AbortOpeningDoorCleanly(false);
                    return;
                }
            }

            // P0-10 / P0-F: Before entering doorway/foyer, strictly yield if another worker occupies the foyer/door sweep corridor
            if (IsFoyerOrDoorSweepBlockedByOtherWorker() || IsThresholdBlockedByOtherWorker())
            {
                _isYieldingInDoorwayOrCorridor = true;
                _doorHandleReleased = true;
                _facade?.SetDoorOpenMotion(false, 0f);
                _corridorYieldTimer += moveDt;
                if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                {
                    AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                }
                return;
            }
            _corridorYieldTimer = 0f;
            _isYieldingInDoorwayOrCorridor = false;

            // Transition cleanly into WalkingIn!
            _isPushingDoorStance = false;
            _doorHandleReleased = true;
            _facade?.SetDoorOpenMotion(false, 0f);
            if (!_hasEnteredInteriorNotification && (_reservedStationSlot.IsIndoor || !_indoorInterior.HasAnimatedDoor))
            {
                _indoorInterior.NotifyWorkerEnteredInterior(this);
                _hasEnteredInteriorNotification = true;
            }

            _indoorSegmentIndex = 0;
            _indoorSegStartPos = transform.position;
            _indoorMoveTimer = 0f;
            _indoorHopPhase = 0f;
            _indoorPhase = IndoorPhase.WalkingIn;
            _indoorLastTrackedPos = transform.position;
            RefreshExpressionAndAnim(_state, forceImmediate: false);
        }

        private bool IsClearOfDoorLeafSweep(Vector3 worldPos)
        {
            if (!_indoorUsesDoorway) return true;
            float requiredDist = _doorIsPullOutward ? DoorSweepReleaseDistanceOutward : DoorSweepReleaseDistanceInward;
            if (XZDistance(worldPos, _indoorDoorPos) >= requiredDist) return true;
            if (!_doorIsPullOutward && _indoorHasDistinctInnerWait && XZDistance(worldPos, _indoorInnerWaitPos) <= IndoorArrivalEpsilon)
            {
                return true;
            }
            return false;
        }

        private void StepIndoorWalkIn(float dt, float simDt)
        {
            if (_indoorBuilding == null || !IsBuildingOperational(_indoorBuilding) || !_reservedStationSlot.IsValid)
            {
                ForceExitInteriorImmediate(snapToNav: !IsObservedInFirstPerson());
                return;
            }

            if (HandleExternalIndoorTeleportIfNeeded()) return;

            if (simDt <= 0.00001f)
            {
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                return;
            }

            float moveDt = simDt;

            // P0-C: Keep EditMode door animation advancing in lockstep while holding door open
            if (_indoorUsesDoorway && _indoorInterior != null && (_hasDoorOpenRequest || _hasDoorPassage))
            {
                StepEditModeInteriorDoorOnce(_indoorInterior, moveDt);
            }

            // P0-07: Safety guard before crossing threshold plane — NEVER walk through a closed door!
            if (_indoorUsesDoorway && _indoorSegmentIndex == 0 && _indoorInterior != null && !_indoorInterior.IsDoorClearForPassage)
            {
                _isYieldingInDoorwayOrCorridor = true;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                FacePositionXZ(_indoorDoorPos, moveDt);
                _doorClearanceWaitTimer += moveDt;
                if (_doorClearanceWaitTimer >= DoorClearanceTimeoutSeconds)
                {
                    AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                }
                return;
            }
            _doorClearanceWaitTimer = 0f;

            // Release door open & passage ONLY once body is completely outside door leaf sweep radius (P0-A / P0-04)
            if (_indoorUsesDoorway && _indoorSegmentIndex >= 2 && (_hasDoorOpenRequest || _hasDoorPassage) &&
                IsClearOfDoorLeafSweep(transform.position))
            {
                ReleaseDoorOpenOnly(_indoorInterior);
            }

            float personalIndoorMul = Mathf.Lerp(1f, PersonalMoveSpeedMultiplier, 0.55f);
            float glideSpeed = Mathf.Max(2.00f, BaseMoveSpeed * 1.10f * personalIndoorMul);
            Vector3 slotFinalPos = GetSeatedSlotPosition();
            Vector3 target = GetWalkInSegmentTarget(_indoorSegmentIndex, slotFinalPos);

            Vector3 cur = transform.position;
            Vector3 curFlat = new Vector3(cur.x, 0f, cur.z);
            Vector3 tgtFlat = new Vector3(target.x, 0f, target.z);
            Vector3 deltaFlat = tgtFlat - curFlat;
            float distFlat = deltaFlat.magnitude;

            // P0-07 / R3-03: Advance strictly on real geometric arrival validated against workers & solid proxies!
            if (distFlat <= IndoorArrivalEpsilon)
            {
                if (!TryValidateIndoorStep(cur, target, allowSidestep: false, out _))
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        HandleWalkInCorridorStall();
                    }
                    return;
                }

                _isYieldingInDoorwayOrCorridor = false;
                _corridorYieldTimer = 0f;

                if (_indoorSegmentIndex == 0)
                {
                    transform.position = _indoorDoorPos;
                    _indoorSegStartPos = _indoorDoorPos;
                    _indoorSegmentIndex = _indoorUsesDoorway ? 1 : (_indoorHasApproachWaypoint ? 2 : 3);
                    _indoorMoveTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return;
                }
                if (_indoorSegmentIndex == 1)
                {
                    transform.position = _indoorFoyerPos;
                    _indoorSegStartPos = _indoorFoyerPos;
                    _indoorSegmentIndex = _indoorHasApproachWaypoint ? 2 : 3;
                    _indoorMoveTimer = 0f;
                    if (IsClearOfDoorLeafSweep(_indoorFoyerPos))
                    {
                        ReleaseDoorOpenOnly(_indoorInterior);
                    }
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return;
                }
                if (_indoorSegmentIndex == 2)
                {
                    transform.position = _indoorWaypointPos;
                    _indoorSegStartPos = _indoorWaypointPos;
                    _indoorSegmentIndex = 3;
                    _indoorMoveTimer = 0f;
                    if (IsClearOfDoorLeafSweep(_indoorWaypointPos))
                    {
                        ReleaseDoorOpenOnly(_indoorInterior);
                    }
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return;
                }

                // Arrived cleanly at interior workstation / bed!
                ReleaseDoorOpenOnly(_indoorInterior);
                transform.position = slotFinalPos;
                _indoorLastTrackedPos = transform.position;
                _indoorPhase = IndoorPhase.AtStation;
                _indoorMoveTimer = 0f;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                FaceIndoorStationDirection(IsObservedInFirstPerson() ? moveDt : 0f);
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return;
            }

            // P0-10 / P0-F / R3-03: Strict corridor yield — do NOT reset _corridorYieldTimer until a step actually advances!
            Vector3 sidestepDir = Vector3.zero;
            if (_indoorSegmentIndex >= 1 &&
                EvaluateIndoorPathObstacle(curFlat, tgtFlat, isExiting: false, out bool shouldYield, out sidestepDir))
            {
                if (shouldYield)
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(target, moveDt);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        HandleWalkInCorridorStall();
                    }
                    return;
                }
            }

            _indoorMoveTimer += moveDt;
            _indoorHopPhase += moveDt;

            Vector3 baseMoveDir = deltaFlat / distFlat;
            Vector3 moveDir = baseMoveDir;
            bool allowSidestep = _indoorSegmentIndex >= 2;
            if (allowSidestep && sidestepDir.sqrMagnitude > 0.0001f && distFlat > 0.25f)
            {
                Vector3 deflected = (baseMoveDir + sidestepDir * 0.55f).normalized;
                Vector3 probePos = new Vector3(
                    curFlat.x + deflected.x * Mathf.Min(distFlat, glideSpeed * moveDt),
                    _indoorFloorY,
                    curFlat.z + deflected.z * Mathf.Min(distFlat, glideSpeed * moveDt));
                if (IsIndoorMoveClearOfSolidProxies(cur, probePos))
                {
                    moveDir = deflected;
                }
            }

            float step = Mathf.Min(distFlat, glideSpeed * moveDt);
            Vector3 nextFlat = curFlat + moveDir * step;

            // Clean per-segment physical floor-height seating (P0-03):
            // Seg 0: OuterStepStand -> DoorThresholdSurface (Step.y -> ThresholdSurface.y)
            // Seg 1: DoorThresholdSurface -> DoorInnerFoyer (ThresholdSurface.y -> Foyer.y)
            // Seg 2: Foyer/Outdoor -> ApproachWaypoint (FloorHeightY)
            // Seg 3: Waypoint/Foyer/Outdoor -> Slot.WorldPosition (FloorHeightY -> Slot.y)
            float startY;
            float endY;
            switch (_indoorSegmentIndex)
            {
                case 0:
                    startY = Mathf.Max(0f, _indoorSegStartPos.y);
                    endY = _indoorDoorPos.y;
                    break;
                case 1:
                    startY = _indoorDoorPos.y;
                    endY = _indoorFoyerPos.y;
                    break;
                case 2:
                    startY = _indoorUsesDoorway ? _indoorFoyerPos.y : Mathf.Max(0f, _indoorSegStartPos.y);
                    endY = _indoorFloorY;
                    break;
                default:
                    startY = (!_indoorUsesDoorway && !_indoorHasApproachWaypoint) ? Mathf.Max(0f, _indoorSegStartPos.y) : _indoorFloorY;
                    endY = slotFinalPos.y;
                    break;
            }

            float segTotal = Mathf.Max(0.05f, XZDistance(_indoorSegStartPos, target));
            float segProgress = Mathf.Clamp01(1f - (Mathf.Max(0f, XZDistance(nextFlat, target)) / segTotal));
            float baseY;
            float hop;
            if (_indoorSegmentIndex == 3 && endY > startY + 0.15f)
            {
                float inv = 1f - segProgress;
                float liftT = 1f - inv * inv * inv;
                baseY = Mathf.Lerp(startY, endY, liftT);
                hop = Mathf.Sin(segProgress * Mathf.PI) * 0.16f;
            }
            else
            {
                baseY = Mathf.Lerp(startY, endY, segProgress);
                hop = Mathf.Abs(Mathf.Sin(_indoorHopPhase * IndoorWalkHopFrequency)) * IndoorWalkHopHeight;
            }

            Vector3 candidatePos = new Vector3(nextFlat.x, baseY + hop, nextFlat.z);

            // R3-03: Validate EVERY candidate position write against BOTH active worker capsules AND solid-proxy capsule sweep!
            if (!TryValidateIndoorStep(cur, candidatePos, allowSidestep, out Vector3 validatedPos))
            {
                _isYieldingInDoorwayOrCorridor = true;
                _corridorYieldTimer += moveDt;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                FaceDirectionXZ(baseMoveDir, moveDt);
                if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                {
                    HandleWalkInCorridorStall();
                }
                return;
            }

            transform.position = validatedPos;
            _indoorLastTrackedPos = transform.position;
            if (XZDistance(cur, validatedPos) > 0.002f)
            {
                _isYieldingInDoorwayOrCorridor = false;
                _corridorYieldTimer = 0f;
            }
            CurrentSpeed = glideSpeed;
            IsOnRoad = false;

            // Look into the workstation on approach instead of turning toward the end wall
            // for a few frames and then reversing on arrival.
            if (_indoorSegmentIndex >= 2 && IsObservedInFirstPerson() &&
                XZDistance(validatedPos, slotFinalPos) < 1.15f)
                FaceIndoorStationDirection(moveDt);
            else
                FaceDirectionXZ(moveDir, moveDt);
            _facade?.SetIndoorWalkStep(true, _indoorHopPhase);
        }

        private void HandleWalkInCorridorStall()
        {
            _corridorYieldTimer = 0f;
            if (_indoorSegmentIndex == 0)
            {
                // Still outside doorway: cleanly abort and re-queue
                AbortOpeningDoorCleanly(stepBackToGoToWork: false);
                return;
            }
            // Blocked inside doorway/foyer/room for >= 2.6s: cleanly back out via BeginIndoorWalkOut and re-queue
            if (_indoorUsesDoorway)
            {
                BeginIndoorWalkOut(requeueCooldown: true);
            }
        }

        private bool StepIndoorWalkOut(float dt, float simDt)
        {
            if (_indoorPhase != IndoorPhase.WalkingOut) return false;

            if (_indoorBuilding == null ||
                !TownBuildingRegistry.IsAlive(_indoorBuilding) ||
                _indoorBuilding.IsHiddenForRelocation)
            {
                ForceExitInteriorImmediate(snapToNav: !IsObservedInFirstPerson());
                return false;
            }

            // Detect external teleport (e.g. automated tests snapping worker to another location)
            if (XZDistance(transform.position, _indoorLastTrackedPos) > IndoorExternalTeleportThreshold)
            {
                ForceExitInteriorImmediate(snapToNav: false);
                return false;
            }

            if (simDt <= 0.00001f)
            {
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                return true;
            }

            float moveDt = simDt;

            // P0-C: Keep EditMode door animation advancing in lockstep while holding door open during exit
            if (_indoorUsesDoorway && _indoorInterior != null && (_hasDoorOpenRequest || _hasDoorPassage))
            {
                StepEditModeInteriorDoorOnce(_indoorInterior, moveDt);
            }

            // P0-A & P0-07: At Seg 2 (DoorInnerWaitWorldPosition — strictly outside inward door leaf sweep radius!),
            // acquire single-file mutex, request door open, wait for IsDoorClearForPassage, AND verify foyer/threshold clear
            // BEFORE stepping into foyer/doorway!
            if (_indoorUsesDoorway && _indoorSegmentIndex == 2 && _indoorInterior != null)
            {
                if (XZDistance(transform.position, _indoorInnerWaitPos) <= IndoorArrivalEpsilon &&
                    !TryFindUnoccupiedOutdoorExitPosition(_indoorExitNavPos, requireClearPath: false, out _))
                {
                    ReleaseDoorOpenOnly(_indoorInterior);
                    _isYieldingInDoorwayOrCorridor = true;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    return true;
                }

                if (!_indoorInterior.TryAcquireDoorPassage(this))
                {
                    _hasDoorPassage = false;
                    _isYieldingInDoorwayOrCorridor = true;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    _doorPassageWaitTimer += moveDt;
                    _doorClearanceWaitTimer = 0f;
                    if (_doorPassageWaitTimer >= DoorPassageWaitTimeoutSeconds)
                    {
                        // Re-queue cleanly at DoorInnerWaitWorldPosition; NEVER bypass passage mutex!
                        _doorPassageWaitTimer = 0f;
                    }
                    return true;
                }

                _hasDoorPassage = true;
                _doorPassageWaitTimer = 0f;

                if (!_hasDoorOpenRequest)
                {
                    _indoorInterior.RequestDoorOpen(this);
                    _hasDoorOpenRequest = true;
                    _doorClearanceWaitTimer = 0f;
                }

                // P0-C: Advance EditMode door animation right after RequestDoorOpen
                StepEditModeInteriorDoorOnce(_indoorInterior, moveDt);

                if (!_indoorInterior.IsDoorClearForPassage)
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    _doorClearanceWaitTimer += moveDt;
                    if (_doorClearanceWaitTimer >= DoorClearanceTimeoutSeconds)
                    {
                        // Release & retry cleanly at DoorInnerWaitWorldPosition; NEVER walk through a closed or sweeping door!
                        ReleaseDoorOpenOnly(_indoorInterior);
                        _doorClearanceWaitTimer = 0f;
                    }
                    return true;
                }
                _doorClearanceWaitTimer = 0f;

                // P0-F: Strict foyer & threshold occupancy check — NEVER allow 2.6s timeout to walk through an occupied worker!
                if (IsFoyerOrDoorSweepBlockedByOtherWorker() || IsThresholdBlockedByOtherWorker())
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        // Release door passage & re-queue safely at DoorInnerWaitWorldPosition so blocker can clear
                        ReleaseDoorOpenOnly(_indoorInterior);
                        _corridorYieldTimer = 0f;
                    }
                    return true;
                }
            }
            else if (_indoorUsesDoorway && _indoorSegmentIndex == 3 && _indoorInterior != null)
            {
                // Seg 3 (Foyer -> Threshold): re-verify door is STILL clear and threshold is unoccupied!
                if (!_indoorInterior.IsDoorClearForPassage)
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    _doorClearanceWaitTimer += moveDt;
                    if (_doorClearanceWaitTimer >= 0.45f)
                    {
                        // Retreat cleanly to DoorInnerWaitWorldPosition outside door sweep!
                        _indoorSegmentIndex = 1;
                        _indoorSegStartPos = transform.position;
                        _doorClearanceWaitTimer = 0f;
                    }
                    return true;
                }
                _doorClearanceWaitTimer = 0f;

                if (IsThresholdBlockedByOtherWorker())
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(_indoorDoorPos, moveDt);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        RetreatToIndoorDoorWait();
                    }
                    return true;
                }
            }

            Vector3 cur = transform.position;
            Vector3 target = GetWalkOutSegmentTarget(_indoorSegmentIndex);
            if (_indoorSegmentIndex == 5 && !TryFindUnoccupiedOutdoorExitPosition(target, requireClearPath: true, out target))
            {
                _isYieldingInDoorwayOrCorridor = true;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                return true;
            }

            float personalIndoorMul = Mathf.Lerp(1f, PersonalMoveSpeedMultiplier, 0.55f);
            float glideSpeed = Mathf.Max(2.25f, BaseMoveSpeed * 1.25f * personalIndoorMul);
            Vector3 curFlat = new Vector3(cur.x, 0f, cur.z);
            Vector3 tgtFlat = new Vector3(target.x, 0f, target.z);
            Vector3 deltaFlat = tgtFlat - curFlat;
            float distFlat = deltaFlat.magnitude;

            // P0-07 / R3-03: Advance strictly on geometric arrival validated against workers & solid proxies!
            if (distFlat <= IndoorArrivalEpsilon)
            {
                if (!TryValidateIndoorStep(cur, target, allowSidestep: false, out _))
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds &&
                        (_indoorSegmentIndex == 2 || _indoorSegmentIndex == 3))
                    {
                        RetreatToIndoorDoorWait();
                    }
                    return true;
                }

                if (_indoorSegmentIndex == 0)
                {
                    _isYieldingInDoorwayOrCorridor = false;
                    _corridorYieldTimer = 0f;
                    transform.position = _indoorWaypointPos;
                    _indoorSegStartPos = _indoorWaypointPos;
                    _indoorSegmentIndex = _indoorUsesDoorway ? 1 : 5;
                    _indoorMoveTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return true;
                }
                if (_indoorSegmentIndex == 1)
                {
                    _isYieldingInDoorwayOrCorridor = false;
                    _corridorYieldTimer = 0f;
                    transform.position = _indoorInnerWaitPos;
                    _indoorSegStartPos = _indoorInnerWaitPos;
                    _indoorSegmentIndex = 2;
                    _indoorMoveTimer = 0f;
                    _doorPassageWaitTimer = 0f;
                    _doorClearanceWaitTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return true;
                }
                if (_indoorSegmentIndex == 2)
                {
                    _isYieldingInDoorwayOrCorridor = false;
                    _corridorYieldTimer = 0f;
                    transform.position = _indoorFoyerPos;
                    _indoorSegStartPos = _indoorFoyerPos;
                    _indoorSegmentIndex = 3;
                    _indoorMoveTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return true;
                }
                if (_indoorSegmentIndex == 3)
                {
                    _isYieldingInDoorwayOrCorridor = false;
                    _corridorYieldTimer = 0f;
                    transform.position = _indoorDoorPos;
                    _indoorSegStartPos = _indoorDoorPos;
                    // P0-03 & P0-B: Step out onto physical DoorOuterStepStandWorldPosition (latch-side clear of outward door leaf)
                    _indoorSegmentIndex = _indoorUsesDoorway ? 4 : 5;
                    _indoorMoveTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return true;
                }
                if (_indoorSegmentIndex == 4)
                {
                    _isYieldingInDoorwayOrCorridor = false;
                    _corridorYieldTimer = 0f;
                    // Outward-swinging doors route through the centre of the step.
                    // Continue from the point just reached, not the off-axis pull stance.
                    transform.position = target;
                    _indoorSegStartPos = target;
                    _indoorSegmentIndex = 5;
                    _indoorMoveTimer = 0f;
                    _indoorLastTrackedPos = transform.position;
                    CurrentSpeed = glideSpeed;
                    return true;
                }

                Vector3 finalOut = target;
                bool stepBackToGoToWork = _stepBackToGoToWorkAfterWalkOut;
                ITownBuildingInterior oldInterior = _indoorInterior;
                ReleaseInteriorReservationOnly(oldInterior);

                _indoorPhase = IndoorPhase.None;
                _doorOpenSubPhase = DoorOpenSubPhase.ApproachingOuterStand;
                _indoorBuilding = null;
                _indoorInterior = null;
                _reservedStationSlot = WorkStationSlot.Invalid;
                _indoorIsRestVisit = false;
                _indoorUsesDoorway = false;
                _indoorHasDistinctInnerWait = false;
                _isPushingDoorStance = false;
                _isYieldingInDoorwayOrCorridor = false;
                _stepBackToGoToWorkAfterWalkOut = false;
                if (_requeueCooldownAfterWalkOut)
                {
                    _indoorRetryTimer = IndoorRetryCooldownSeconds;
                    _requeueCooldownAfterWalkOut = false;
                }
                _trackedLayoutVersion = 0;
                _indoorSegmentIndex = 0;
                _indoorMoveTimer = 0f;
                _doorPushTimer = 0f;
                _doorAlignWaitTimer = 0f;
                _doorPassageWaitTimer = 0f;
                _doorClearanceWaitTimer = 0f;
                _corridorYieldTimer = 0f;
                _doorHandleReleased = false;
                _indoorHopPhase = 0f;
                _indoorFloorY = 0f;
                _indoorHasApproachWaypoint = false;

                transform.position = finalOut;
                _lastSafePosition = finalOut;
                _prevFramePos = finalOut;
                _facade?.SetIndoorWalkStep(false, 0f);
                _facade?.ClearAdditiveWorkPoseOffset();

                RestoreNavAgentAfterIndoor(finalOut);
                if (stepBackToGoToWork && _state == TuanziAIState.Working && IsBuildingOperational(_assignedBuilding))
                {
                    EnterState(TuanziAIState.GoToWork, "DoorEntryAbortedRetry");
                    return false;
                }

                ApplyAgentModeForState(_state);
                if (IsMovingState(_state))
                {
                    MoveAgentToward(_currentMoveTarget);
                }
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return false;
            }

            // P0-10 / P0-F / R3-03: Strict corridor yield on inner segments 0 & 1 — do NOT reset timer before TryValidateIndoorStep!
            Vector3 sidestepDir = Vector3.zero;
            if (_indoorSegmentIndex <= 1 &&
                EvaluateIndoorPathObstacle(curFlat, tgtFlat, isExiting: true, out bool shouldYield, out sidestepDir))
            {
                if (shouldYield)
                {
                    _isYieldingInDoorwayOrCorridor = true;
                    _corridorYieldTimer += moveDt;
                    CurrentSpeed = 0f;
                    _facade?.SetIndoorWalkStep(false, 0f);
                    FacePositionXZ(target, moveDt);
                    if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                    {
                        _corridorYieldTimer = 0f;
                        if (_indoorSegmentIndex == 0 && _indoorUsesDoorway)
                        {
                            _indoorSegmentIndex = 1;
                            _indoorSegStartPos = transform.position;
                        }
                    }
                    return true;
                }
            }

            _indoorMoveTimer += moveDt;
            _indoorHopPhase += moveDt;

            Vector3 baseMoveDir = deltaFlat / distFlat;
            Vector3 moveDir = baseMoveDir;
            bool allowSidestep = _indoorSegmentIndex <= 1;
            if (allowSidestep && sidestepDir.sqrMagnitude > 0.0001f && distFlat > 0.25f)
            {
                Vector3 deflected = (baseMoveDir + sidestepDir * 0.55f).normalized;
                Vector3 probePos = new Vector3(
                    curFlat.x + deflected.x * Mathf.Min(distFlat, glideSpeed * moveDt),
                    _indoorFloorY,
                    curFlat.z + deflected.z * Mathf.Min(distFlat, glideSpeed * moveDt));
                if (IsIndoorMoveClearOfSolidProxies(cur, probePos))
                {
                    moveDir = deflected;
                }
            }

            float step = Mathf.Min(distFlat, glideSpeed * moveDt);
            Vector3 nextFlat = curFlat + moveDir * step;

            // Reverse physical floor-height seating (P0-03 / P0-A):
            // Seg 0: Slot -> ApproachWaypoint (Slot.y -> FloorHeightY)
            // Seg 1: ApproachWaypoint -> DoorInnerWait (FloorHeightY -> InnerWait.y)
            // Seg 2: DoorInnerWait -> DoorInnerFoyer (InnerWait.y -> Foyer.y)
            // Seg 3: DoorInnerFoyer -> DoorThresholdSurface (Foyer.y -> ThresholdSurface.y)
            // Seg 4: DoorThresholdSurface -> DoorOuterStepStand (ThresholdSurface.y -> StepStand.y)
            // Seg 5: DoorOuterStepStand/StepOff -> ExitNavPos (SegStart.y -> 0)
            float startY;
            float endY;
            switch (_indoorSegmentIndex)
            {
                case 0:
                    startY = Mathf.Max(_indoorFloorY, _indoorSegStartPos.y);
                    endY = _indoorFloorY;
                    break;
                case 1:
                    startY = _indoorFloorY;
                    endY = _indoorInnerWaitPos.y;
                    break;
                case 2:
                    startY = _indoorInnerWaitPos.y;
                    endY = _indoorFoyerPos.y;
                    break;
                case 3:
                    startY = _indoorFoyerPos.y;
                    endY = _indoorDoorPos.y;
                    break;
                case 4:
                    startY = _indoorDoorPos.y;
                    endY = _indoorDoorOuterPos.y;
                    break;
                default:
                    startY = Mathf.Max(0f, _indoorSegStartPos.y);
                    endY = 0f;
                    break;
            }

            float segTotal = Mathf.Max(0.05f, XZDistance(_indoorSegStartPos, target));
            float segProgress = Mathf.Clamp01(1f - (Mathf.Max(0f, XZDistance(nextFlat, target)) / segTotal));
            float baseY;
            float hop;
            if (_indoorSegmentIndex == 0 && startY > endY + 0.15f)
            {
                float dropT = segProgress * segProgress * segProgress;
                baseY = Mathf.Lerp(startY, endY, dropT);
                hop = Mathf.Sin(segProgress * Mathf.PI) * 0.16f;
            }
            else
            {
                baseY = Mathf.Lerp(startY, endY, segProgress);
                hop = Mathf.Abs(Mathf.Sin(_indoorHopPhase * IndoorWalkHopFrequency)) * IndoorWalkHopHeight;
            }

            Vector3 candidatePos = new Vector3(nextFlat.x, baseY + hop, nextFlat.z);

            // R3-03: Validate EVERY candidate position write against BOTH active worker capsules AND solid-proxy capsule sweep!
            bool allowStepSidestep = allowSidestep || _indoorSegmentIndex == 5;
            if (!TryValidateIndoorStep(cur, candidatePos, allowStepSidestep, out Vector3 validatedPos))
            {
                _isYieldingInDoorwayOrCorridor = true;
                _corridorYieldTimer += moveDt;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                FaceDirectionXZ(baseMoveDir, moveDt);
                if (_corridorYieldTimer >= CorridorYieldTimeoutSeconds)
                {
                    if (_indoorSegmentIndex == 2 || _indoorSegmentIndex == 3)
                    {
                        RetreatToIndoorDoorWait();
                    }
                    else if (_indoorSegmentIndex == 0 && _indoorUsesDoorway)
                    {
                        _indoorSegmentIndex = 1;
                        _indoorSegStartPos = transform.position;
                    }
                    _corridorYieldTimer = 0f;
                }
                return true;
            }

            transform.position = validatedPos;
            _indoorLastTrackedPos = transform.position;
            if (XZDistance(cur, validatedPos) > 0.002f)
            {
                _isYieldingInDoorwayOrCorridor = false;
                _corridorYieldTimer = 0f;
            }
            CurrentSpeed = glideSpeed;
            IsOnRoad = false;

            FaceDirectionXZ(moveDir, moveDt);
            _facade?.SetIndoorWalkStep(true, _indoorHopPhase);
            return true;
        }

        private void RetreatToIndoorDoorWait()
        {
            // Keep the door held while retreating through its sweep. Release it at the inner wait point.
            _indoorSegmentIndex = 1;
            _indoorSegStartPos = transform.position;
            _corridorYieldTimer = 0f;
        }

        // ---------------------------------------------------------------------
        // P0-10 / P0-F / R3-03: Unified Worker-Capsule & Solid-Proxy Sweep Clearance Helpers
        // ---------------------------------------------------------------------

        private bool TryValidateIndoorStep(Vector3 currentPos, Vector3 candidatePos, bool allowSidestep, out Vector3 validatedPos)
        {
            // R3-03: ALWAYS validate BOTH active worker separation AND continuous solid-proxy capsule sweep on EVERY move!
            if (!IsCandidateBlockedByOtherWorker(candidatePos, currentPos) &&
                IsIndoorMoveClearOfSolidProxies(currentPos, candidatePos))
            {
                validatedPos = candidatePos;
                return true;
            }

            if (allowSidestep)
            {
                Vector3 stepDelta = candidatePos - currentPos;
                stepDelta.y = 0f;
                float stepLen = stepDelta.magnitude;
                if (stepLen > 0.001f)
                {
                    Vector3 fwd = stepDelta / stepLen;
                    Vector3 right = Vector3.Cross(Vector3.up, fwd);
                    float sideOffset = Mathf.Max(0.14f, stepLen);
                    for (int s = 0; s < 2; s++)
                    {
                        float sign = s == 0 ? 1f : -1f;
                        Vector3 altDir = (fwd * 0.55f + right * (sign * 0.835f)).normalized;
                        Vector3 altPos = new Vector3(
                            currentPos.x + altDir.x * sideOffset,
                            candidatePos.y,
                            currentPos.z + altDir.z * sideOffset);
                        if (!IsCandidateBlockedByOtherWorker(altPos, currentPos) &&
                            IsIndoorMoveClearOfSolidProxies(currentPos, altPos))
                        {
                            validatedPos = altPos;
                            return true;
                        }
                    }
                }
            }

            validatedPos = currentPos;
            return false;
        }

        private bool IsCandidateBlockedByOtherWorker(Vector3 candidatePos, Vector3 currentPos)
        {
            Vector2 travel = new Vector2(candidatePos.x - currentPos.x, candidatePos.z - currentPos.z);
            float travelLengthSquared = travel.sqrMagnitude;
            float separationSquared = MinimumWorkerBodySeparation * MinimumWorkerBodySeparation;

            foreach (var other in ActiveIndoorScanControllers)
            {
                if (other == null || other == this || !other.isActiveAndEnabled) continue;

                Vector3 otherPos = other.transform.position;
                Vector2 toOther = new Vector2(otherPos.x - currentPos.x, otherPos.z - currentPos.z);
                float projection = Vector2.Dot(toOther, travel);
                float closestT = travelLengthSquared > 0.000001f ? Mathf.Clamp01(projection / travelLengthSquared) : 0f;
                float closestY = Mathf.Lerp(currentPos.y, candidatePos.y, closestT);
                if (Mathf.Abs(otherPos.y - closestY) > 0.88f ||
                    (toOther - travel * closestT).sqrMagnitude >= separationSquared)
                {
                    continue;
                }

                // An already-overlapping worker can separate without crossing the other worker's center.
                if (travelLengthSquared > 0.000001f && projection <= 0f &&
                    (toOther - travel).sqrMagnitude > toOther.sqrMagnitude)
                {
                    continue;
                }
                return true;
            }
            return false;
        }

        private bool IsIndoorMoveClearOfSolidProxies(Vector3 fromPos, Vector3 toPos)
        {
            // Project has autoSyncTransforms disabled; EditMode door/proxy transforms must be synced before queries.
            if (!Application.isPlaying)
            {
                Physics.SyncTransforms();
            }

            const float botOff = IndoorSolidProxyProbeRadius + 0.14f; // bottom of torso capsule >= y + 0.14m (clears floors & bed frames)
            const float topOff = 0.68f;                               // top of torso capsule <= y + 0.88m (clears lintels & ceilings)

            Vector3 moveVec = toPos - fromPos;
            float moveDist = moveVec.magnitude;
            float refFloorY = Mathf.Min(fromPos.y, toPos.y);

            // 1. Continuous capsule sweep from currentPos -> candidatePos against walls, furniture, doorframe, & active CamProxy_DoorLeaf
            if (moveDist > 0.002f)
            {
                Vector3 fromP0 = fromPos + Vector3.up * botOff;
                Vector3 fromP1 = fromPos + Vector3.up * topOff;
                int sweepCount = Physics.CapsuleCastNonAlloc(
                    fromP0,
                    fromP1,
                    IndoorSolidProxyProbeRadius,
                    moveVec / moveDist,
                    IndoorSolidSweepHits,
                    moveDist,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < sweepCount; i++)
                {
                    Collider col = IndoorSolidSweepHits[i].collider;
                    if (!IsBlockingIndoorSolidProxy(col, refFloorY)) continue;
                    if (IsMovingStrictlyAwayFromCollider(col, fromPos, toPos)) continue;
                    return false;
                }
            }

            // 2. Endpoint capsule overlap check at candidatePos (catches initial overlap & arrival snaps)
            Vector3 toP0 = toPos + Vector3.up * botOff;
            Vector3 toP1 = toPos + Vector3.up * topOff;
            int overlapCount = Physics.OverlapCapsuleNonAlloc(
                toP0,
                toP1,
                IndoorSolidProxyProbeRadius,
                IndoorSolidProxyHits,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlapCount; i++)
            {
                Collider col = IndoorSolidProxyHits[i];
                if (!IsBlockingIndoorSolidProxy(col, toPos.y)) continue;
                if (moveDist > 0.002f && IsMovingStrictlyAwayFromCollider(col, fromPos, toPos)) continue;
                return false;
            }

            return true;
        }

        private bool IsBlockingIndoorSolidProxy(Collider col, float refFloorY)
        {
            if (col == null) return false;
            Transform ct = col.transform;
            if (ct == transform || ct.IsChildOf(transform)) return false;
            if (col.GetComponentInParent<TuanziAIController>() != null) return false;
            // Ignore building root click-selection box collider
            if (col.GetComponent<ITownBuilding>() != null) return false;
            // Ignore floor, step, ground, bridge deck, and overhead ceiling/roof colliders
            Bounds b = col.bounds;
            if (b.max.y <= refFloorY + 0.14f) return false;
            if (b.min.y >= refFloorY + 0.92f) return false;
            string n = col.gameObject.name;
            if (n.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Ground", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Terrain", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Roof", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Bridge", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }
            return true;
        }

        private static bool IsMovingStrictlyAwayFromCollider(Collider col, Vector3 fromPos, Vector3 toPos)
        {
            if (!(col is BoxCollider || col is SphereCollider || col is CapsuleCollider ||
                  (col is MeshCollider mc && mc.convex)))
            {
                return false;
            }
            Vector3 fromCenter = fromPos + Vector3.up * 0.48f;
            Vector3 toCenter = toPos + Vector3.up * 0.48f;
            float distFrom = Vector3.Distance(fromCenter, col.ClosestPoint(fromCenter));
            if (distFrom >= IndoorSolidProxyProbeRadius + 0.02f)
            {
                // Not overlapping at start — never allow moving into a solid collider
                return false;
            }
            float distTo = Vector3.Distance(toCenter, col.ClosestPoint(toCenter));
            return distTo > distFrom + 0.002f;
        }

        private static readonly Vector2[] OutdoorExitOffsets =
        {
            Vector2.zero,
            new Vector2(0.78f, 0f), new Vector2(-0.78f, 0f), new Vector2(0f, 0.78f),
            new Vector2(0.62f, 0.62f), new Vector2(-0.62f, 0.62f),
            new Vector2(1.28f, 0f), new Vector2(-1.28f, 0f), new Vector2(0f, 1.28f),
            new Vector2(0.95f, 0.95f), new Vector2(-0.95f, 0.95f)
        };

        private bool TryFindUnoccupiedOutdoorExitPosition(Vector3 desiredExit, bool requireClearPath, out Vector3 clearExit)
        {
            Vector3 current = transform.position;
            foreach (Vector2 offset in OutdoorExitOffsets)
            {
                Vector3 probe = desiredExit + _indoorDoorLatchSideDir * offset.x - _indoorDoorForwardIn * offset.y;
                if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, 0.45f, _walkableAreaMask) ||
                    !IsInsideBoundsXZ(hit.position, BoundsMin, BoundsMax))
                {
                    continue;
                }

                Vector3 from = requireClearPath ? current : hit.position;
                if (!IsCandidateBlockedByOtherWorker(hit.position, from) &&
                    !IsCandidateBlockedByOtherWorker(hit.position, hit.position) &&
                    IsIndoorMoveClearOfSolidProxies(from, hit.position))
                {
                    clearExit = hit.position;
                    return true;
                }
            }

            clearExit = default;
            return false;
        }

        private bool IsFoyerOrDoorSweepBlockedByOtherWorker()
        {
            if (_indoorBuilding == null) return false;
            Vector3 a = new Vector3(_indoorDoorPos.x, 0f, _indoorDoorPos.z);
            Vector3 b = new Vector3(_indoorFoyerPos.x, 0f, _indoorFoyerPos.z);

            for (int i = 0; i < ActiveIndoorScanControllers.Count; i++)
            {
                var other = ActiveIndoorScanControllers[i];
                if (other == null || other == this || !other.isActiveAndEnabled) continue;
                if (!IsOtherWorkerRelevantToCurrentBuilding(other)) continue;

                Vector3 otherPos = other.transform.position;
                if (Mathf.Abs(otherPos.y - _indoorFloorY) > 0.75f && Mathf.Abs(otherPos.y - _indoorDoorPos.y) > 0.75f)
                {
                    continue;
                }

                Vector3 p = new Vector3(otherPos.x, 0f, otherPos.z);
                float distToSweep = PointToSegmentDistanceXZ(p, a, b);
                if (distToSweep < CorridorClearanceRadius)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsThresholdBlockedByOtherWorker()
        {
            if (_indoorBuilding == null) return false;
            for (int i = 0; i < ActiveIndoorScanControllers.Count; i++)
            {
                var other = ActiveIndoorScanControllers[i];
                if (other == null || other == this || !other.isActiveAndEnabled) continue;
                if (!IsOtherWorkerRelevantToCurrentBuilding(other)) continue;

                if (XZDistance(other.transform.position, _indoorDoorPos) < 0.62f)
                {
                    return true;
                }
            }
            return false;
        }

        private bool EvaluateIndoorPathObstacle(
            Vector3 curFlat,
            Vector3 tgtFlat,
            bool isExiting,
            out bool shouldYield,
            out Vector3 sidestepDir)
        {
            shouldYield = false;
            sidestepDir = Vector3.zero;
            if (_indoorBuilding == null) return false;

            Vector3 seg = tgtFlat - curFlat;
            float segLen = seg.magnitude;
            if (segLen < 0.05f) return false;
            Vector3 segDir = seg / segLen;
            Vector3 segRight = Vector3.Cross(Vector3.up, segDir);

            bool foundObstacle = false;
            for (int i = 0; i < ActiveIndoorScanControllers.Count; i++)
            {
                var other = ActiveIndoorScanControllers[i];
                if (other == null || other == this || !other.isActiveAndEnabled) continue;
                if (!IsOtherWorkerRelevantToCurrentBuilding(other)) continue;

                Vector3 otherPos = other.transform.position;
                if (Mathf.Abs(otherPos.y - _indoorFloorY) > 0.85f) continue;

                Vector3 p = new Vector3(otherPos.x, 0f, otherPos.z);
                Vector3 toOther = p - curFlat;
                float proj = Vector3.Dot(toOther, segDir);
                if (proj < -0.05f || proj > segLen + 0.35f) continue;

                float distToSeg = PointToSegmentDistanceXZ(p, curFlat, tgtFlat);
                bool otherMoving = other._indoorPhase == IndoorPhase.WalkingIn || other._indoorPhase == IndoorPhase.WalkingOut;

                if (otherMoving && distToSeg < CorridorClearanceRadius)
                {
                    // Deterministic priority prevents deadlocks: exiting beats entering; lower InstanceID breaks ties
                    bool otherHasPriority =
                        (!isExiting && other._indoorPhase == IndoorPhase.WalkingOut) ||
                        (isExiting == (other._indoorPhase == IndoorPhase.WalkingOut) && other.GetInstanceID() < GetInstanceID());

                    if (otherHasPriority)
                    {
                        shouldYield = true;
                        return true;
                    }
                }

                // Stationary working Tuanzi near our corridor: steer smoothly around them instead of walking through
                if (!otherMoving && distToSeg < CorridorStationAvoidRadius && XZDistance(p, tgtFlat) >= 0.45f)
                {
                    float side = Vector3.Dot(toOther, segRight);
                    float avoidSign = side >= 0f ? -1f : 1f;
                    float weight = Mathf.Clamp01((CorridorStationAvoidRadius - distToSeg) / CorridorStationAvoidRadius);
                    sidestepDir += segRight * (avoidSign * weight);
                    foundObstacle = true;
                }
            }

            if (sidestepDir.sqrMagnitude > 0.0001f)
            {
                sidestepDir.Normalize();
            }
            return foundObstacle;
        }

        private bool IsOtherWorkerRelevantToCurrentBuilding(TuanziAIController other)
        {
            if (ReferenceEquals(other._indoorBuilding, _indoorBuilding)) return true;
            return XZDistance(other.transform.position, _indoorFoyerPos) < 1.35f ||
                   XZDistance(other.transform.position, _indoorDoorPos) < 1.15f;
        }

        private static float PointToSegmentDistanceXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            float abx = b.x - a.x;
            float abz = b.z - a.z;
            float lenSq = abx * abx + abz * abz;
            if (lenSq < 0.00001f)
            {
                float dx0 = p.x - a.x;
                float dz0 = p.z - a.z;
                return Mathf.Sqrt(dx0 * dx0 + dz0 * dz0);
            }
            float t = Mathf.Clamp01(((p.x - a.x) * abx + (p.z - a.z) * abz) / lenSq);
            float cx = a.x + abx * t;
            float cz = a.z + abz * t;
            float dx = p.x - cx;
            float dz = p.z - cz;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private Vector3 GetSeatedSlotPosition()
        {
            Vector3 pos = _reservedStationSlot.WorldPosition;
            pos.y = Mathf.Max(_indoorFloorY, pos.y);
            return pos;
        }

        private Vector3 GetWalkInSegmentTarget(int segIndex, Vector3 slotFinalPos)
        {
            switch (segIndex)
            {
                case 0: return _indoorDoorPos;
                case 1: return _indoorFoyerPos;
                case 2: return _indoorHasApproachWaypoint ? _indoorWaypointPos : slotFinalPos;
                default: return slotFinalPos;
            }
        }

        private Vector3 CenteredOuterStep()
        {
            Vector3 step = _indoorDoorPos - _indoorDoorForwardIn * 0.58f + _indoorDoorLatchSideDir * 0.055f;
            step.y = _indoorDoorOuterPos.y;
            return step;
        }

        private Vector3 GetWalkOutSegmentTarget(int segIndex)
        {
            switch (segIndex)
            {
                case 0: return _indoorHasApproachWaypoint ? _indoorWaypointPos : (_indoorUsesDoorway ? _indoorInnerWaitPos : _indoorExitNavPos);
                case 1: return _indoorInnerWaitPos;
                case 2: return _indoorFoyerPos;
                case 3: return _indoorDoorPos;
                case 4: return !_indoorUsesDoorway ? _indoorExitNavPos : _doorIsPullOutward ? CenteredOuterStep() : _indoorDoorOuterPos;
                default: return _indoorExitNavPos;
            }
        }

        private void AnchorAtIndoorStation(float dt)
        {
            if (!_reservedStationSlot.IsValid || AtBed) return;
            if (HandleExternalIndoorTeleportIfNeeded()) return;
            Vector3 stationPosition = GetSeatedSlotPosition();
            if ((transform.position - stationPosition).sqrMagnitude > 0.000001f &&
                TryValidateIndoorStep(transform.position, stationPosition, allowSidestep: false, out Vector3 safePosition))
            {
                transform.position = safePosition;
                _indoorLastTrackedPos = safePosition;
            }
            FaceIndoorStationDirection(dt);
        }

        private void FaceIndoorStationDirection(float dt)
        {
            Vector3 dir = _reservedStationSlot.FacingDirection;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0004f)
            {
                FaceDirectionXZ(dir.normalized, dt);
                return;
            }

            if (_reservedStationSlot.PropAnchorWorldPos.sqrMagnitude > 0.0004f)
            {
                FacePositionXZ(_reservedStationSlot.PropAnchorWorldPos, dt);
            }
            else if (_indoorBuilding != null && TownBuildingRegistry.IsAlive(_indoorBuilding))
            {
                FacePositionXZ(_indoorBuilding.WorldCenter, dt);
            }
        }

        private void FaceDirectionXZ(Vector3 dirXZ, float dt)
        {
            dirXZ.y = 0f;
            if (dirXZ.sqrMagnitude < 0.0004f) return;

            Quaternion targetRot = Quaternion.LookRotation(dirXZ.normalized, Vector3.up);
            if (dt > 0f && IsObservedInFirstPerson())
            {
                // Identical bounded yaw in Play Mode and the fixed-step capture.
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot,
                    Mathf.Min(210f * dt, Quaternion.Angle(transform.rotation, targetRot) * (1f - Mathf.Exp(-12f * dt))));
            }
            else if (dt > 0f && Application.isPlaying)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-12f * dt));
            }
            else
            {
                transform.rotation = targetRot;
            }
        }

        private void LockNavAgentForIndoorControl()
        {
            if (_agent == null) return;
            if (!_agent.enabled)
            {
                _agent.enabled = true;
            }
            if (_agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
            }
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            // The stopped agent remains outside while the actor moves inside.
            // Through traffic must not queue behind this invisible doorway anchor.
            _agent.avoidancePriority = 99;
        }

        private void RestoreNavAgentAfterIndoor(Vector3 safeWalkablePos)
        {
            if (_agent == null) return;
            if (!_agent.enabled)
            {
                _agent.enabled = true;
            }
            if (_agent.isOnNavMesh)
            {
                _agent.Warp(safeWalkablePos);
                _agent.ResetPath();
                _agent.isStopped = false;
            }
            else
            {
                _agent.nextPosition = safeWalkablePos;
            }
            _agent.updatePosition = true;
            _agent.updateRotation = true;
        }

        private Vector3 ResolveSafeDoorwayApproachPoint(ITownBuilding building, ITownBuildingInterior interior)
        {
            Vector3 entrance = building.EntranceWorldPosition;
            if (interior != null && interior.HasAnimatedDoor)
            {
                Vector3 stand = interior.DoorOuterStandWorldPosition;
                stand.y = 0f;
                if (TryFindNearestWalkablePosition(stand, BoundsMin, BoundsMax, out Vector3 safeStand, entrance))
                {
                    return safeStand;
                }
            }

            Vector3 door = interior != null ? interior.DoorThresholdWorldPosition : entrance;
            Vector3 outward = entrance - door;
            outward.y = 0f;
            Vector3 probe = outward.sqrMagnitude > 0.04f
                ? door + outward.normalized * Mathf.Min(0.65f, outward.magnitude)
                : entrance;
            probe.y = 0f;

            if (TryFindNearestWalkablePosition(probe, BoundsMin, BoundsMax, out Vector3 safeDoor, entrance))
            {
                return safeDoor;
            }
            if (TryFindNearestWalkablePosition(entrance, BoundsMin, BoundsMax, out Vector3 safeEntrance, _lastSafePosition))
            {
                return safeEntrance;
            }
            return ClampToPlayableXZ(entrance, BoundsMin, BoundsMax);
        }

        private void HandleIndoorTransitionOnStateChange(TuanziAIState oldState, TuanziAIState newState)
        {
            if (newState == TuanziAIState.GrabbedInterrupted)
            {
                ForceExitInteriorImmediate(snapToNav: false);
                return;
            }

            if (_indoorPhase == IndoorPhase.OpeningDoor || _indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation)
            {
                bool canSlackInside = _indoorPhase == IndoorPhase.AtStation && _reservedStationSlot.IsValid && _reservedStationSlot.IsIndoor;
                bool staysInCurrentBuilding =
                    (newState == TuanziAIState.Working && ReferenceEquals(_assignedBuilding, _indoorBuilding)) ||
                    (newState == TuanziAIState.SeekRest && ReferenceEquals(_targetNeedBuilding, _indoorBuilding)) ||

                    (canSlackInside && (newState == TuanziAIState.SlackSleep || newState == TuanziAIState.PoutStrike));

                if (!staysInCurrentBuilding)
                {
                    BeginIndoorWalkOut();
                    return;
                }
            }

            if (newState == TuanziAIState.Working &&
                _indoorPhase == IndoorPhase.None &&
                _indoorRetryTimer <= 0f &&
                IsBuildingOperational(_assignedBuilding))
            {
                TryBeginIndoorWorkForBuilding(_assignedBuilding, isRestVisit: false);
            }
        }

        private void RefreshIndoorSafeAnchorOnNavMeshUpdate()
        {
            if (_indoorBuilding != null && TownBuildingRegistry.IsAlive(_indoorBuilding))
            {
                _indoorExitNavPos = ResolveSafeDoorwayApproachPoint(_indoorBuilding, _indoorInterior);
                _lastSafePosition = _indoorExitNavPos;
            }
        }
    }
}

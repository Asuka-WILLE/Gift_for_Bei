using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Indoor building entry, workstation reservation, 3-segment collision-free doorway-to-aisle-to-station
    /// walk glide with exact FloorHeightY seating, station-specific animation binding, residence bed resting,
    /// clean overflow fallback, and safe exit/grab/demolish cleanup decoupled through M0_Core.ITownBuildingInterior.
    /// </summary>
    public partial class TuanziAIController
    {
        private enum IndoorPhase
        {
            None = 0,
            WalkingIn = 1,
            AtStation = 2,
            WalkingOut = 3
        }

        private const float IndoorArrivalEpsilon = 0.08f;
        private const float IndoorWaypointSkipDistance = 0.15f;
        private const float IndoorGlideTimeoutSeconds = 4.2f;
        private const float IndoorExitTimeoutSeconds = 3.4f;
        private const float IndoorRetryCooldownSeconds = 1.25f;
        private const float IndoorExternalTeleportThreshold = 1.45f;
        private const float IndoorWalkHopHeight = 0.055f;
        private const float IndoorWalkHopFrequency = 11.5f;

        private IndoorPhase _indoorPhase = IndoorPhase.None;
        private ITownBuilding _indoorBuilding;
        private ITownBuildingInterior _indoorInterior;
        private WorkStationSlot _reservedStationSlot = WorkStationSlot.Invalid;
        private bool _indoorIsRestVisit;
        private int _indoorSegmentIndex;
        private float _indoorMoveTimer;
        private float _indoorHopPhase;
        private float _indoorRetryTimer;
        private float _indoorFloorY;
        private bool _indoorHasApproachWaypoint;
        private Vector3 _indoorDoorPos;
        private Vector3 _indoorWaypointPos;
        private Vector3 _indoorExitNavPos;
        private Vector3 _indoorSegStartPos;
        private Vector3 _indoorLastTrackedPos;
        private bool _hasEnteredInteriorNotification;

        /// <summary>True while this Tuanzi is actively positioned at a reserved interior workstation/bed.</summary>
        public bool IsInsideBuildingInterior => _indoorPhase == IndoorPhase.AtStation && _indoorInterior != null;

        /// <summary>True while walking into or actively working/resting inside a building interior.</summary>
        public bool IsEnteringOrInsideInterior =>
            (_indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation) && _indoorInterior != null;

        /// <summary>True while gliding into or out of a building doorway.</summary>
        public bool IsTransitioningInterior =>
            _indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.WalkingOut;

        /// <summary>True whenever this Tuanzi owns an interior lifecycle state (walking in, at station, or walking out).</summary>
        public bool IsInsideOrTransitioningInterior => _indoorPhase != IndoorPhase.None;

        /// <summary>Currently reserved interior workstation slot (or <see cref="WorkStationSlot.Invalid"/> if outdoors).</summary>
        public WorkStationSlot ActiveWorkStationSlot => _reservedStationSlot;

        /// <summary>Semantic kind of the currently reserved interior workstation.</summary>
        public WorkStationKind ActiveWorkStationKind =>
            _reservedStationSlot.IsValid ? _reservedStationSlot.WorkStationKind : WorkStationKind.GenericIndoor;

        /// <summary>The building whose interior this Tuanzi is currently occupying or transitioning through.</summary>
        public ITownBuilding ActiveInteriorBuilding => _indoorBuilding;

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
            if (state == TuanziAIState.SeekRest &&
                building != null &&
                building.BuildingRole == TownBuildingRole.Residence &&
                HasOperationalInterior(building, out var interior))
            {
                return ResolveSafeDoorwayApproachPoint(building, interior);
            }
            return ReserveOrGetDestination(building, reserveSlot: false);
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
                    (_indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation))
                {
                    return true;
                }
                ForceExitInteriorImmediate(snapToNav: false);
            }

            if (!interior.TryReserveWorkStation(this, out WorkStationSlot slot) || !slot.IsValid)
            {
                _indoorRetryTimer = IndoorRetryCooldownSeconds;
                return false;
            }

            ReleaseReservedWorkSlot();

            _indoorBuilding = building;
            _indoorInterior = interior;
            _reservedStationSlot = slot;
            _indoorIsRestVisit = isRestVisit;
            _indoorFloorY = Mathf.Max(0f, slot.FloorHeightY);

            Vector3 rawDoor = interior.DoorThresholdWorldPosition;
            _indoorDoorPos = new Vector3(rawDoor.x, _indoorFloorY, rawDoor.z);

            Vector3 rawWaypoint = slot.ApproachWaypointWorldPos.sqrMagnitude >= 0.0001f
                ? slot.ApproachWaypointWorldPos
                : slot.WorldPosition;
            _indoorWaypointPos = new Vector3(rawWaypoint.x, _indoorFloorY, rawWaypoint.z);

            _indoorHasApproachWaypoint =
                XZDistance(_indoorDoorPos, _indoorWaypointPos) > IndoorWaypointSkipDistance &&
                XZDistance(_indoorWaypointPos, slot.WorldPosition) > IndoorWaypointSkipDistance;

            _indoorExitNavPos = ResolveSafeDoorwayApproachPoint(building, interior);
            _lastSafePosition = _indoorExitNavPos;

            // Open the building's translucent roof/cutaway smoothly as the Tuanzi steps through the doorway.
            interior.NotifyWorkerEnteredInterior(this);
            _hasEnteredInteriorNotification = true;

            LockNavAgentForIndoorControl();

            // 3-segment walk-in: 0 = DoorThreshold (0 -> FloorHeightY), 1 = ApproachWaypoint (FloorHeightY), 2 = Slot (FloorHeightY -> Slot.y).
            float distToDoor = XZDistance(transform.position, _indoorDoorPos);
            if (distToDoor <= 0.25f)
            {
                _indoorSegmentIndex = _indoorHasApproachWaypoint ? 1 : 2;
                Vector3 lifted = new Vector3(transform.position.x, Mathf.Max(transform.position.y, _indoorFloorY), transform.position.z);
                transform.position = lifted;
                _indoorSegStartPos = lifted;
            }
            else
            {
                _indoorSegmentIndex = 0;
                _indoorSegStartPos = new Vector3(transform.position.x, Mathf.Max(0f, transform.position.y), transform.position.z);
            }

            _indoorMoveTimer = 0f;
            _indoorHopPhase = 0f;
            _indoorRetryTimer = 0f;
            _indoorPhase = IndoorPhase.WalkingIn;
            _indoorLastTrackedPos = transform.position;

            return true;
        }

        private void BeginIndoorWalkOut()
        {
            if (_indoorPhase == IndoorPhase.None) return;

            if (_indoorBuilding == null ||
                !TownBuildingRegistry.IsAlive(_indoorBuilding) ||
                _indoorBuilding.IsHiddenForRelocation ||
                _indoorInterior == null)
            {
                ForceExitInteriorImmediate(snapToNav: true);
                return;
            }

            Vector3 rawDoor = _indoorInterior.DoorThresholdWorldPosition;
            _indoorDoorPos = new Vector3(rawDoor.x, _indoorFloorY, rawDoor.z);
            _indoorExitNavPos = ResolveSafeDoorwayApproachPoint(_indoorBuilding, _indoorInterior);
            _lastSafePosition = _indoorExitNavPos;

            LockNavAgentForIndoorControl();

            // 3-segment walk-out (exact reverse): 0 = ApproachWaypoint (Slot.y -> FloorHeightY), 1 = DoorThreshold (FloorHeightY), 2 = ExitNavPos (FloorHeightY -> 0).
            float distToDoor = XZDistance(transform.position, _indoorDoorPos);
            float distToWaypoint = XZDistance(transform.position, _indoorWaypointPos);
            if (distToDoor <= 0.22f)
            {
                _indoorSegmentIndex = 2;
            }
            else if (!_indoorHasApproachWaypoint ||
                     distToWaypoint <= IndoorWaypointSkipDistance ||
                     distToDoor + 0.08f < distToWaypoint)
            {
                _indoorSegmentIndex = 1;
            }
            else
            {
                _indoorSegmentIndex = 0;
            }

            _indoorSegStartPos = transform.position;
            _indoorMoveTimer = 0f;
            _indoorPhase = IndoorPhase.WalkingOut;
            _indoorLastTrackedPos = transform.position;

            _facade?.SetWorkMotion(false, TuanziWorkMotionStyle.HammerStrike);
        }

        /// <summary>
        /// Immediately releases the reserved interior slot, notifies the building interior,
        /// and optionally warps the Tuanzi safely back onto walkable NavMesh.
        /// </summary>
        public void ForceExitInteriorImmediate(bool snapToNav)
        {
            ITownBuilding oldBuilding = _indoorBuilding;
            ITownBuildingInterior oldInterior = _indoorInterior;
            Vector3 exitFallback = _indoorExitNavPos.sqrMagnitude > 0.0001f ? _indoorExitNavPos : _lastSafePosition;
            if (oldBuilding != null && TownBuildingRegistry.IsAlive(oldBuilding))
            {
                exitFallback = oldBuilding.EntranceWorldPosition;
            }

            ReleaseInteriorReservationOnly(oldInterior);

            _indoorPhase = IndoorPhase.None;
            _indoorBuilding = null;
            _indoorInterior = null;
            _reservedStationSlot = WorkStationSlot.Invalid;
            _indoorIsRestVisit = false;
            _indoorSegmentIndex = 0;
            _indoorMoveTimer = 0f;
            _indoorHopPhase = 0f;
            _indoorFloorY = 0f;
            _indoorHasApproachWaypoint = false;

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
            _indoorBuilding = null;
            _indoorInterior = null;
            _reservedStationSlot = WorkStationSlot.Invalid;
            _indoorIsRestVisit = false;
            _indoorFloorY = 0f;
            _indoorHasApproachWaypoint = false;
            _facade?.SetIndoorWalkStep(false, 0f);
        }

        private void ReleaseInteriorReservationOnly(ITownBuildingInterior interior)
        {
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
                _indoorInterior == null)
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
                    StepIndoorWalkIn(dt, simDt);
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
                    StepIndoorWalkIn(dt, simDt);
                }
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
                // All interior slots are currently full: spread cleanly to a spaced outdoor front-arc slot.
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

        private void StepIndoorRestAtResidence(float dt, float simDt)
        {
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

        private void StepIndoorWalkIn(float dt, float simDt)
        {
            if (_indoorBuilding == null || !IsBuildingOperational(_indoorBuilding) || !_reservedStationSlot.IsValid)
            {
                ForceExitInteriorImmediate(snapToNav: true);
                return;
            }

            float stepDt = Mathf.Max(dt, simDt);
            _indoorMoveTimer += stepDt;
            _indoorHopPhase += stepDt;

            float personalIndoorMul = Mathf.Lerp(1f, PersonalMoveSpeedMultiplier, 0.55f);
            float glideSpeed = Mathf.Max(2.00f, BaseMoveSpeed * 1.10f * personalIndoorMul * Mathf.Max(0.6f, SimulationSpeedMultiplier));
            Vector3 slotFinalPos = GetSeatedSlotPosition();
            Vector3 target = GetWalkInSegmentTarget(_indoorSegmentIndex, slotFinalPos);

            Vector3 cur = transform.position;
            Vector3 curFlat = new Vector3(cur.x, 0f, cur.z);
            Vector3 tgtFlat = new Vector3(target.x, 0f, target.z);
            Vector3 deltaFlat = tgtFlat - curFlat;
            float distFlat = deltaFlat.magnitude;

            if (distFlat <= IndoorArrivalEpsilon || _indoorMoveTimer >= IndoorGlideTimeoutSeconds)
            {
                if (_indoorMoveTimer < IndoorGlideTimeoutSeconds)
                {
                    if (_indoorSegmentIndex == 0)
                    {
                        transform.position = _indoorDoorPos;
                        _indoorSegStartPos = _indoorDoorPos;
                        _indoorSegmentIndex = _indoorHasApproachWaypoint ? 1 : 2;
                        _indoorLastTrackedPos = transform.position;
                        CurrentSpeed = glideSpeed;
                        return;
                    }
                    if (_indoorSegmentIndex == 1)
                    {
                        transform.position = _indoorWaypointPos;
                        _indoorSegStartPos = _indoorWaypointPos;
                        _indoorSegmentIndex = 2;
                        _indoorLastTrackedPos = transform.position;
                        CurrentSpeed = glideSpeed;
                        return;
                    }
                }

                // Arrived cleanly at interior workstation / bed!
                transform.position = slotFinalPos;
                _indoorLastTrackedPos = transform.position;
                _indoorPhase = IndoorPhase.AtStation;
                _indoorMoveTimer = 0f;
                CurrentSpeed = 0f;
                _facade?.SetIndoorWalkStep(false, 0f);
                FaceIndoorStationDirection(0f);
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return;
            }

            Vector3 moveDir = deltaFlat / distFlat;
            float step = Mathf.Min(distFlat, glideSpeed * stepDt);
            Vector3 nextFlat = curFlat + moveDir * step;

            // Clean per-segment floor-height seating:
            // Seg 0: outdoor (0) -> DoorThreshold (FloorHeightY)
            // Seg 1: DoorThreshold -> ApproachWaypoint (steady FloorHeightY)
            // Seg 2: ApproachWaypoint/Door -> Slot.WorldPosition (FloorHeightY -> Slot.y, e.g. bed mattress top)
            float startY = _indoorSegmentIndex == 0 ? Mathf.Max(0f, _indoorSegStartPos.y) : _indoorFloorY;
            float endY = _indoorSegmentIndex == 2 ? slotFinalPos.y : _indoorFloorY;
            float segTotal = Mathf.Max(0.05f, XZDistance(_indoorSegStartPos, target));
            float segProgress = Mathf.Clamp01(1f - (Mathf.Max(0f, distFlat - step) / segTotal));
            float baseY = Mathf.Lerp(startY, endY, segProgress);
            if (_indoorSegmentIndex >= 1)
            {
                baseY = Mathf.Max(_indoorFloorY, baseY);
            }

            float hop = Mathf.Abs(Mathf.Sin(_indoorHopPhase * IndoorWalkHopFrequency)) * IndoorWalkHopHeight;
            transform.position = new Vector3(nextFlat.x, baseY + hop, nextFlat.z);
            _indoorLastTrackedPos = transform.position;
            CurrentSpeed = glideSpeed;
            IsOnRoad = false;

            FaceDirectionXZ(moveDir, dt);
            _facade?.SetIndoorWalkStep(true, _indoorHopPhase);
        }

        private bool StepIndoorWalkOut(float dt, float simDt)
        {
            if (_indoorPhase != IndoorPhase.WalkingOut) return false;

            if (_indoorBuilding == null ||
                !TownBuildingRegistry.IsAlive(_indoorBuilding) ||
                _indoorBuilding.IsHiddenForRelocation)
            {
                ForceExitInteriorImmediate(snapToNav: true);
                return false;
            }

            // Detect external teleport (e.g. automated tests snapping worker to another location)
            if (XZDistance(transform.position, _indoorLastTrackedPos) > IndoorExternalTeleportThreshold)
            {
                ForceExitInteriorImmediate(snapToNav: false);
                return false;
            }

            float stepDt = Mathf.Max(dt, simDt);
            _indoorMoveTimer += stepDt;
            _indoorHopPhase += stepDt;

            float personalIndoorMul = Mathf.Lerp(1f, PersonalMoveSpeedMultiplier, 0.55f);
            float glideSpeed = Mathf.Max(2.25f, BaseMoveSpeed * 1.25f * personalIndoorMul * Mathf.Max(0.6f, SimulationSpeedMultiplier));
            Vector3 target = GetWalkOutSegmentTarget(_indoorSegmentIndex);

            Vector3 cur = transform.position;
            Vector3 curFlat = new Vector3(cur.x, 0f, cur.z);
            Vector3 tgtFlat = new Vector3(target.x, 0f, target.z);
            Vector3 deltaFlat = tgtFlat - curFlat;
            float distFlat = deltaFlat.magnitude;

            if (distFlat <= IndoorArrivalEpsilon || _indoorMoveTimer >= IndoorExitTimeoutSeconds)
            {
                if (_indoorMoveTimer < IndoorExitTimeoutSeconds)
                {
                    if (_indoorSegmentIndex == 0)
                    {
                        transform.position = _indoorWaypointPos;
                        _indoorSegStartPos = _indoorWaypointPos;
                        _indoorSegmentIndex = 1;
                        _indoorLastTrackedPos = transform.position;
                        CurrentSpeed = glideSpeed;
                        return true;
                    }
                    if (_indoorSegmentIndex == 1)
                    {
                        transform.position = _indoorDoorPos;
                        _indoorSegStartPos = _indoorDoorPos;
                        _indoorSegmentIndex = 2;
                        _indoorLastTrackedPos = transform.position;
                        CurrentSpeed = glideSpeed;
                        return true;
                    }
                }

                // Completed walk-out through doorway onto safe outdoor NavMesh!
                Vector3 finalOut = _indoorExitNavPos;
                finalOut.y = 0f;
                if (TryFindNearestWalkablePosition(finalOut, BoundsMin, BoundsMax, out Vector3 safeNav, _lastSafePosition))
                {
                    finalOut = safeNav;
                }
                else
                {
                    finalOut = ClampToPlayableXZ(finalOut, BoundsMin, BoundsMax);
                }

                ITownBuildingInterior oldInterior = _indoorInterior;
                ReleaseInteriorReservationOnly(oldInterior);

                _indoorPhase = IndoorPhase.None;
                _indoorBuilding = null;
                _indoorInterior = null;
                _reservedStationSlot = WorkStationSlot.Invalid;
                _indoorIsRestVisit = false;
                _indoorSegmentIndex = 0;
                _indoorMoveTimer = 0f;
                _indoorHopPhase = 0f;
                _indoorFloorY = 0f;
                _indoorHasApproachWaypoint = false;

                transform.position = finalOut;
                _lastSafePosition = finalOut;
                _prevFramePos = finalOut;
                _facade?.SetIndoorWalkStep(false, 0f);
                _facade?.ClearAdditiveWorkPoseOffset();

                RestoreNavAgentAfterIndoor(finalOut);
                ApplyAgentModeForState(_state);
                if (IsMovingState(_state))
                {
                    MoveAgentToward(_currentMoveTarget);
                }
                RefreshExpressionAndAnim(_state, forceImmediate: false);
                return false;
            }

            Vector3 moveDir = deltaFlat / distFlat;
            float step = Mathf.Min(distFlat, glideSpeed * stepDt);
            Vector3 nextFlat = curFlat + moveDir * step;

            // Reverse floor-height seating:
            // Seg 0: Slot -> ApproachWaypoint (Slot.y -> FloorHeightY)
            // Seg 1: ApproachWaypoint -> DoorThreshold (steady FloorHeightY)
            // Seg 2: DoorThreshold -> ExitNavPos (FloorHeightY -> 0)
            float startY = _indoorSegmentIndex == 0 ? Mathf.Max(_indoorFloorY, _indoorSegStartPos.y) : _indoorFloorY;
            float endY = _indoorSegmentIndex == 2 ? 0f : _indoorFloorY;
            float segTotal = Mathf.Max(0.05f, XZDistance(_indoorSegStartPos, target));
            float segProgress = Mathf.Clamp01(1f - (Mathf.Max(0f, distFlat - step) / segTotal));
            float baseY = Mathf.Lerp(startY, endY, segProgress);
            if (_indoorSegmentIndex <= 1)
            {
                baseY = Mathf.Max(_indoorFloorY, baseY);
            }

            float hop = Mathf.Abs(Mathf.Sin(_indoorHopPhase * IndoorWalkHopFrequency)) * IndoorWalkHopHeight;
            transform.position = new Vector3(nextFlat.x, baseY + hop, nextFlat.z);
            _indoorLastTrackedPos = transform.position;
            CurrentSpeed = glideSpeed;
            IsOnRoad = false;

            FaceDirectionXZ(moveDir, dt);
            _facade?.SetIndoorWalkStep(true, _indoorHopPhase);
            return true;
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
                case 1: return _indoorHasApproachWaypoint ? _indoorWaypointPos : slotFinalPos;
                default: return slotFinalPos;
            }
        }

        private Vector3 GetWalkOutSegmentTarget(int segIndex)
        {
            switch (segIndex)
            {
                case 0: return _indoorHasApproachWaypoint ? _indoorWaypointPos : _indoorDoorPos;
                case 1: return _indoorDoorPos;
                default: return _indoorExitNavPos;
            }
        }

        private void AnchorAtIndoorStation(float dt)
        {
            if (!_reservedStationSlot.IsValid) return;
            transform.position = GetSeatedSlotPosition();
            _indoorLastTrackedPos = transform.position;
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
            if (dt > 0f && Application.isPlaying)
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
            _agent.avoidancePriority = 20;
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
            Vector3 door = interior != null ? interior.DoorThresholdWorldPosition : building.EntranceWorldPosition;
            Vector3 entrance = building.EntranceWorldPosition;

            // Step slightly outward from doorway toward EntranceWorldPosition so the point lands reliably on outdoor NavMesh.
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

            if (_indoorPhase == IndoorPhase.WalkingIn || _indoorPhase == IndoorPhase.AtStation)
            {
                bool staysInCurrentBuilding =
                    (newState == TuanziAIState.Working && ReferenceEquals(_assignedBuilding, _indoorBuilding)) ||
                    (newState == TuanziAIState.SeekRest && ReferenceEquals(_targetNeedBuilding, _indoorBuilding)) ||
                    (newState == TuanziAIState.SeekFood && ReferenceEquals(_targetNeedBuilding, _indoorBuilding)) ||
                    newState == TuanziAIState.SlackSleep ||
                    newState == TuanziAIState.PoutStrike;

                if (!staysInCurrentBuilding)
                {
                    BeginIndoorWalkOut();
                    return;
                }
            }

            if (newState == TuanziAIState.Working &&
                _indoorPhase == IndoorPhase.None &&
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

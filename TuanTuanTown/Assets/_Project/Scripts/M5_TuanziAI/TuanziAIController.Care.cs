using UnityEngine;
using UnityEngine.AI;
using TuanTuanTown.Core;

namespace TuanTuanTown.TuanziAI
{
    public partial class TuanziAIController
    {
        float _recline;
        bool _gettingUp;
        Quaternion _bedFacing;
        bool AtBed => _state == TuanziAIState.SeekRest && _indoorPhase == IndoorPhase.AtStation &&
            _reservedStationSlot.IsValid && _reservedStationSlot.WorkStationKind == WorkStationKind.CottageBed;

        void PoseOnBed()
        {
            _wardrobe?.StowTools(true);
            var slot = _reservedStationSlot;
            var forward = Vector3.ProjectOnPlane(slot.FacingDirection, Vector3.up).normalized;
            _bedFacing = Quaternion.LookRotation(forward);
            float lift = Mathf.SmoothStep(0, 1, _recline * 2f);
            float lie = Mathf.SmoothStep(0, 1, (_recline - .2f) / .8f);
            Vector3 feet = slot.PropAnchorWorldPos + forward * .63f + Vector3.up * .34f;
            Vector3 pos = Vector3.Lerp(GetSeatedSlotPosition(), feet, lift);
            pos.y += .065f * Mathf.Sin(Mathf.PI * lift);
            transform.SetPositionAndRotation(pos, _bedFacing * Quaternion.Euler(-90f * lie, 0, 0));
            _indoorLastTrackedPos = pos;
        }

        void ResetBedPose()
        {
            if (_recline > 0 || _gettingUp) _wardrobe?.StowTools(false);
            if (_recline > 0)
            {
                transform.rotation = _bedFacing;
                if (AtBed) transform.position = _indoorLastTrackedPos = GetSeatedSlotPosition();
            }
            _recline = 0;
            _gettingUp = false;
        }

        bool TryFindDiningSpot()
        {
            Vector3 front = _targetNeedBuilding.EntranceWorldPosition;
            if (HasOperationalInterior(_targetNeedBuilding, out var room)) front = room.DoorOuterStandWorldPosition;
            Vector3 away = Vector3.ProjectOnPlane(front - _targetNeedBuilding.WorldCenter,Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, away);
            for (int j = 0; j < 10; ++j)
            {
                int i = _walkingMeal ? (j+4)%10 : j;
                Vector3 point = front + side * ((i%2 == 0 ? 1 : -1) * (1.45f + (i/2%3)*1.07f))
                    + away * (i >= 6 ? 1.36f : .24f);
                if (!NavMesh.SamplePosition(point, out var hit, .55f, _walkableAreaMask) ||
                    NavMesh.Raycast(transform.position, hit.position, out _, _walkableAreaMask)) continue;
                bool taken = false;
                foreach (var other in ActiveIndoorScanControllers)
                {
                    if (other == null || other == this) continue;
                    if (XZDistance(other.transform.position, hit.position) < .88f ||
                        (other._patioVisit && XZDistance(other._patioPosition, hit.position) < 1f))
                    { taken = true; break; }
                }
                if (taken) continue;
                _patioVisit = true;
                _patioPosition = hit.position;
                _needActionArrived = false;
                ApplyAgentModeForState(_state);
                MoveAgentToward(hit.position);
                return true;
            }
            return false;
        }
    }
}

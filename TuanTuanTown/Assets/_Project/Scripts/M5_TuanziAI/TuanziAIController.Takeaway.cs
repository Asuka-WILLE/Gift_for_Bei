using UnityEngine;
using UnityEngine.AI;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;

namespace TuanTuanTown.TuanziAI
{
    public partial class TuanziAIController
    {
        // Transient visit data. The job, building and inventory remain owned by the usual systems.
        LeisureSeat _mealSeat;
        ITownBuilding _pickupShop;
        TuanziAIController _seller;
        Vector3 _mealGround, _mealSize;
        float _pickupTime, _walkTime, _serveTime;
        bool _walkingMeal, _seatedMeal, _collected;

        public string FoodDuty => !IsActivelyWorking || _assignedBuilding == null ||
            !IsFoodBuilding(_assignedBuilding.BuildingId) ? "" :
            ActiveWorkStationKind == WorkStationKind.ShopCounter ||
            ActiveWorkStationKind == WorkStationKind.BakeryCounter ? "售货员" : "制作员";

        void StartPickup()
        {
            _pickupShop = _targetNeedBuilding;
            if (_mealUsedFallback) return;
            foreach (var worker in ActiveIndoorScanControllers)
            {
                if (worker == null || worker == this || !ReferenceEquals(worker._assignedBuilding,_pickupShop)
                    || worker.FoodDuty != "售货员" || worker._serveTime > 0) continue;
                _seller = worker;
                _seller._serveTime = 1.3f;
                _seller.ShowWorldQuip("刚做好的，请拿好呀！", BubbleIcon.Bread);
                if (_pickupShop is ITownBuildingInterior room) room.RequestDoorOpen(this);
                break;
            }
        }

        bool StepTakeaway(float dt,float simDt)
        {
            if (!_collected)
            {
                if (_pickupShop == null) StartPickup();
                _pickupTime += simDt;
                if (_seller != null && _pickupTime < 1.25f)
                {
                    if (_pickupShop is ITownBuildingInterior room)
                    {
                        StepEditModeInteriorDoorOnce(room,dt);
                        Vector3 door = room.DoorThresholdWorldPosition + Vector3.up*.65f;
                        _wardrobe?.PassSnack(_seller.transform.position+Vector3.up*.72f,door,_pickupTime/1.25f);
                    }
                    return false;
                }
                ClosePickup();
                _collected = true;
                int choice = UnityEngine.Random.Range(0,3);
                if (choice == 0 && TryWalkToBench()) return false;
                _walkingMeal = choice == 1;
                if (!TryFindDiningSpot()) { _walkingMeal = false; ApplyStationaryLock(); }
            }
            if (_seatedMeal && (_mealSeat == null || !_mealSeat.Open || _mealSeat.Guest!=gameObject))
                LeaveDiningSeat();
            if (!_needActionArrived)
            {
                _walkTime += simDt;
                UpdateRoadAndSpeed(false);
                if (XZDistance(transform.position,_patioPosition)<.45f || _walkTime>8f)
                {
                    _needActionArrived = true;
                    _walkingMeal = false;
                    ApplyStationaryLock();
                    if (_mealSeat!=null && _mealSeat.Guest==gameObject && _mealSeat.Open &&
                        XZDistance(transform.position,_mealSeat.Approach)<1.6f)
                    {
                        _mealGround = transform.position;
                        _mealSize = transform.localScale;
                        _mealSeat.Sit();
                        _seatedMeal = true;
                        if (_facade?.WorkMotionDriver!=null) _facade.WorkMotionDriver.Seated=true;
                    }
                    else LeaveDiningSeat();
                }
                else if (!_walkingMeal) return false;
            }
            if (_seatedMeal)
            {
                float t = Mathf.SmoothStep(0,1,_careSeconds/.5f);
                transform.position = Vector3.Lerp(_mealGround,_mealSeat.transform.position,t)+Vector3.up*(.18f*Mathf.Sin(t*Mathf.PI));
                transform.rotation = _mealSeat.transform.rotation;
                transform.localScale = _mealSize*Mathf.Lerp(1,_mealSeat.GuestScale,t);
            }
            else if (!_walkingMeal) FacePositionXZ(_pickupShop.WorldCenter,dt);
            _careSeconds += simDt;
            return true;
        }

        bool TryWalkToBench()
        {
            float best = 10f;
            foreach (var seat in LeisureSeat.All)
            {
                if (seat.Kind!=LeisureKind.Bench || !seat.Open || seat.Guest!=null) continue;
                float distance = XZDistance(transform.position,seat.Approach);
                if (distance>=best || !NavMesh.SamplePosition(seat.Approach,out var hit,.8f,_walkableAreaMask)) continue;
                if (_agent==null || !_agent.enabled || !_agent.isOnNavMesh) continue;
                var path = new NavMeshPath();
                if (!_agent.CalculatePath(hit.position,path) || path.status!=NavMeshPathStatus.PathComplete) continue;
                best = distance;
                _mealSeat = seat;
                _patioPosition = hit.position;
            }
            if (_mealSeat==null || !_mealSeat.Reserve(gameObject)) return false;
            _patioVisit = true;
            _needActionArrived = false;
            ApplyAgentModeForState(_state);
            MoveAgentToward(_patioPosition);
            return true;
        }

        void ClosePickup()
        {
            if (_pickupTime>0 && TownBuildingRegistry.IsAlive(_pickupShop) && _pickupShop is ITownBuildingInterior room)
                room.ReleaseDoorOpen(this);
            _pickupTime = 0;
            _seller = null;
            _wardrobe?.ReceiveSnack();
        }

        void LeaveDiningSeat()
        {
            if (_mealSeat!=null) _mealSeat.Release(gameObject);
            _mealSeat = null;
            if (!_seatedMeal) return;
            _seatedMeal = false;
            if (_facade?.WorkMotionDriver!=null) _facade.WorkMotionDriver.Seated=false;
            transform.position = _mealGround;
            transform.localScale = _mealSize;
        }

        void EndTakeaway()
        {
            ClosePickup();
            LeaveDiningSeat();
            _pickupShop = null;
            _walkTime = _pickupTime = 0;
            _collected = _walkingMeal = false;
            _wardrobe?.SetSnackInHand(false,_assignedBuilding?.BuildingId);
        }
    }
}

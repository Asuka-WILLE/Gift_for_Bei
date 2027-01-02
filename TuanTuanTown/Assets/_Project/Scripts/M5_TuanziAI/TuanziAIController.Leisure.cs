using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.TuanziAI
{
    public partial class TuanziAIController
    {
        LeisureSeat _outing;
        Vector3 _returnSpot, _normalSize;
        Quaternion _returnFacing;
        float _outingTime, _duration, _nextOuting, _playTime;
        bool _boarded, _greeted;
        public bool IsFreeResident=>!IsTemporaryVisitor && !TownBuildingRegistry.IsAlive(_assignedBuilding) &&
            CurrentProfession==TuanziProfessionId.Citizen;
        public bool OnOuting=>!ReferenceEquals(_outing,null);
        public string LeisureLabel=>_outing==null?"自由镇民":!_boarded?"去玩耍":
            _outing.Kind==LeisureKind.Bench?(_outing.Companion!=null && _outing.Companion.Seated?"长椅聊天":"长椅小憩"):
            _outing.Kind==LeisureKind.Carnival?CarnivalLabel(_outing.Ride?.BuildingId):
            _outing.Kind==LeisureKind.Swing?"荡秋千":_outing.Kind==LeisureKind.Wheel?"乘摩天轮":"坐过山车";

        static string CarnivalLabel(string id){
            switch(id){
                case "B_StarCarousel":return "坐旋转木马";
                case "B_SkyFleet":return "乘飞艇";
                case "B_StarGate":return "环游星轨";
                case "B_CoralFalls":return "漂流赏珊瑚";
                default:return "乘云梯";
            }
        }

        internal void JoinGame(float duration)
        {
            if(!IsFreeResident || OnOuting || (_state!=TuanziAIState.Idle && _state!=TuanziAIState.Wander))return;
            EnterState(TuanziAIState.Idle,"PlayWithFriend");
            _playTime=duration;
        }

        public bool TryPlanOuting(LeisureSeat selected=null)
        {
            if(!IsFreeResident || OnOuting || _playTime>0 || IsInsideOrTransitioningInterior ||
                (_state!=TuanziAIState.Idle && _state!=TuanziAIState.Wander) || IsWindTumbling ||
                IsSoakingInOnsen || IsCelebrationCheering || needs.IsHungry(needsConfig) || needs.IsExhausted(needsConfig)) return false;
            LeisureSeat best=null;
            float score=float.MaxValue;
            var seats=LeisureSeat.All;
            for(int i=0;i<seats.Count;i++)
            {
                var s=seats[i];
                if(s==null || (selected!=null && selected!=s) || !s.Open || s.Guest!=null)continue;
                float cost=XZDistance(transform.position,s.Approach);
                if(selected==null && cost>36f)continue;
                cost+=UnityEngine.Random.Range(0f,15f);
                if(s.Companion!=null && s.Companion.Guest!=null)cost-=18f;
                if(cost<score){best=s;score=cost;}
            }
            if(best==null || !NavMesh.SamplePosition(best.Approach,out var spot,2.4f,_walkableAreaMask))return false;
            if(XZDistance(transform.position,spot.position)>.6f && _agent!=null && _agent.enabled && _agent.isOnNavMesh)
            {
                var path=new NavMeshPath();
                if(!_agent.CalculatePath(spot.position,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
            }
            if(!best.Reserve(gameObject))return false;
            EnterState(TuanziAIState.Wander,"WalkToLeisure");
            _outing=best;
            _outingTime=0;
            _greeted=false;
            MoveAgentToward(spot.position);
            return true;
        }

        void StepOuting(float dt,float simDt)
        {
            var s=_outing;
            _outingTime+=simDt;
            if(s==null || !s.Open || s.Guest!=gameObject || !IsFreeResident || needs.IsHungry(needsConfig) || needs.IsExhausted(needsConfig))
            {
                EnterState(TuanziAIState.Idle,"OutingCancelled");
                return;
            }
            if(!_boarded)
            {
                UpdateRoadAndSpeed(true);
                RefreshExpressionAndAnim(_state,false);
                needs.satiety-=MoveSatietyDrain*simDt;
                needs.stamina-=MoveStaminaDrain*simDt;
                if(XZDistance(transform.position,_currentMoveTarget)>.68f)
                {
                    if(_outingTime>24f || (_agent!=null && _agent.enabled && _agent.isOnNavMesh && !_agent.pathPending && _agent.pathStatus!=NavMeshPathStatus.PathComplete))
                        EnterState(TuanziAIState.Idle,"LeisureUnreachable");
                    return;
                }
                _boarded=true;
                _returnSpot=transform.position;
                _returnFacing=transform.rotation;
                _normalSize=transform.localScale;
                _duration=s.Kind==LeisureKind.Wheel?27f:s.Kind==LeisureKind.Coaster?8f:13f;
                _outingTime=0;
                _state=TuanziAIState.Idle;
                ApplyStationaryLock();
                s.Sit();
                if (_facade?.WorkMotionDriver != null) _facade.WorkMotionDriver.Seated=true;
                _wardrobe?.StowTools(true);
                RefreshExpressionAndAnim(_state,false);
                ShowWorldQuip(s.Vehicle?"出发啦！":s.Kind==LeisureKind.Swing?"再高一点！":"坐着吹吹风吧");
            }
            if(_outingTime>=_duration)
            {
                EnterState(TuanziAIState.Idle,"OutingComplete");
                return;
            }
            if(!_greeted && s.Companion!=null && s.Companion.Seated && (_outingTime>2.3f || s.transform.GetSiblingIndex()<s.Companion.transform.GetSiblingIndex()))
            {
                _greeted=true;
                bool first=s.transform.GetSiblingIndex()<s.Companion.transform.GetSiblingIndex();
                ShowWorldQuip(s.Kind==LeisureKind.Swing?"一起荡呀！":first?"今天有什么趣事？":"刚才看见团子在玩球！");
                _duration=Mathf.Max(_duration,_outingTime+5);
            }
            needs.mood+=simDt*1.1f;
            needs.satiety-=simDt*MoveSatietyDrain*.35f;
            _facade?.SetWorkMotion(true,TuanziWorkMotionStyle.CottageLounge,1);
            FollowSeat();
            StepWorkMotionEditModeOnce(dt);
        }

        void LateUpdate()
        {
            if(_boarded && _outing!=null && _outing.Open) FollowSeat();
        }

        void FollowSeat()
        {
            var s=_outing;
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(_outingTime,_duration-_outingTime)/.68f);
            if(s.Pivot!=null) s.Pivot.localRotation=Quaternion.Euler(17*blend*Mathf.Sin(_outingTime*2.31f),0,0);
            Vector3 target=s.transform.position;
            var facing=s.transform.rotation;
            if(s.Kind==LeisureKind.Bench && s.Companion!=null && s.Companion.Seated)
                facing=Quaternion.Slerp(facing,Quaternion.LookRotation(s.Companion.transform.position-target),.44f);
            if(s.Vehicle)
            {
                // Board through the entrance without sliding the passenger through the ride.
                bool riding=blend>=.5f;
                transform.SetPositionAndRotation(riding?target:_returnSpot,riding?facing:_returnFacing);
                transform.localScale=_normalSize*(riding?s.GuestScale:1)*Mathf.Abs(2*blend-1);
            }
            else
            {
                transform.position=Vector3.Lerp(_returnSpot,target,blend)+Vector3.up*(.26f*Mathf.Sin(Mathf.PI*blend));
                transform.rotation=Quaternion.Slerp(_returnFacing,facing,blend);
                transform.localScale=_normalSize*Mathf.Lerp(1,s.GuestScale,blend);
            }
        }

        void LeaveOuting(bool returnToGround=true)
        {
            if(!OnOuting)return;
            if(_outing!=null)_outing.Release(gameObject);
            _outing=null;
            _nextOuting=UnityEngine.Random.Range(6f,14f);
            if(!_boarded)return;
            _boarded=false;
            transform.localScale=_normalSize;
            _wardrobe?.StowTools(false);
            if (_facade?.WorkMotionDriver != null) _facade.WorkMotionDriver.Seated=false;
            _facade?.StopWorkMotionImmediate();
            if(!returnToGround)return;
            transform.SetPositionAndRotation(_returnSpot,_returnFacing);
            if(_agent!=null && _agent.enabled && _agent.isOnNavMesh)_agent.Warp(_returnSpot);
            _lastSafePosition=_returnSpot;
        }
    }
}

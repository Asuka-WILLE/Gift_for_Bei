using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;

namespace TuanTuanTown.Editor
{
    public static class LeisureAudit
    {
        static void Check(bool value,string name)
        {
            if(!value) throw new Exception("Leisure: "+name);
            Debug.Log("[Life] "+name);
        }

        public static void Run()
        {
            var town=GameplayDepthAudit.OpenReleaseTown(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Leisure-"+Guid.NewGuid()));
            town.Progression.SkipTutorial();
            var grid=town.GridBuilding;
            grid.EnsureFestivalCatalog();
            grid.EnforceEconomyCosts=false;
            grid.SetUnlockedZoneTier(grid.MaxTier);
            var rect=grid.Grid.UnlockedPrimaryRect;
            foreach(var id in new[]{"E_Prop_ParkBench","E_Prop_SwingSet","B_DreamFerrisWheel","B_SugarCoaster","B_StarCarousel","B_MushroomCottage","B_CozyBakery"})
            {
                bool ok=false;
                foreach(var c in rect.allPositionsWithin)
                {
                    if(c.x<rect.xMin+4 || c.y<rect.yMin+4) continue;
                    if(id.StartsWith("E")) ok=grid.TryPlaceDecor(id,c*2,0,out _,out _);
                    else if(grid.Grid.CanPlaceBuilding(c,grid.Catalog.FindBuilding(id).primaryFootprint,0,out _))
                        ok=grid.TryPlaceBuilding(id,FestivalCatalog.IsWonder(id)?3:1,0,c,0,false,out _,out _);
                    if(ok)break;
                }
                Check(ok,id);
            }
            grid.NavMeshManager.ForceRebuildImmediate();
            Debug.Log("[Life] Seats "+string.Join(",",LeisureSeat.All.GroupBy(s=>s.Kind).Select(g=>g.Key+"="+g.Count())));
            var a=town.Tuanzis[0];
            void Picture(string name,Vector3 point,Vector3 from)
            {
                if(Environment.GetEnvironmentVariable("TT_LIFE_PICTURES")!="1")return;
                var camera=town.CameraController.ControlledCamera;
                camera.transform.Find("UI Overlay Camera")?.gameObject.SetActive(false);
                camera.orthographic=false;
                camera.fieldOfView=40;
                camera.transform.position=point+from;
                camera.transform.LookAt(point);
                GameplayDepthAudit.Capture(camera,System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../Logs/Life"+name+".png")));
            }
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            object Read(string field)=>a.GetType().GetField(field,flags).GetValue(a);
            void Call(string method,params object[] values)=>a.GetType().GetMethod(method,flags).Invoke(a,values);
            void Move(Vector3 p)
            {
                var agent=a.GetComponent<NavMeshAgent>();
                if(agent.enabled && agent.isOnNavMesh)agent.Warp(p);
                a.transform.position=p;
            }
            a.SetProfession(TuanziProfessionId.Citizen,null,false);
            a.ForceExitInteriorImmediate(true);
            a.CheerUpAndRestoreNeeds();
            foreach(LeisureKind kind in Enum.GetValues(typeof(LeisureKind)))
            {
                Call("EnterState",TuanziAIState.Idle,"audit");
                var seat=LeisureSeat.All.FirstOrDefault(s=>s.Kind==kind && s.Open);
                Check(seat!=null,"Available "+kind);
                Check(NavMesh.SamplePosition(seat.Approach,out var hit,2.4f,NavMesh.AllAreas),"Approach "+kind);
                Move(hit.position);
                var size=a.transform.localScale;
                Debug.Log($"[Life] {a.IsFreeResident} {a.CurrentState} {a.CurrentProfession} {a.IsInsideOrTransitioningInterior} {a.IsTemporaryVisitor} {a.IsCelebrationCheering} {a.transform.position} {hit.position}");
                Check(a.TryPlanOuting(seat) && !seat.Reserve(town.Tuanzis[1].gameObject),"Reserve "+kind);
                Move((Vector3)Read("_currentMoveTarget"));
                for(int i=0;i<20;i++)a.StepSimulation(.08f);
                Check(seat.Seated && Vector3.Distance(a.transform.position,seat.transform.position)<.05f,"Ride "+kind);
                Picture(kind.ToString(),seat.transform.position+Vector3.up*.28f,kind==LeisureKind.Wheel ? seat.transform.forward*1.18f+seat.transform.right*.48f-Vector3.up*.02f : seat.transform.forward*2.55f+Vector3.up*.24f);
                if(kind==LeisureKind.Wheel)
                    Picture("Cabin",seat.transform.position+Vector3.up*.28f,-seat.transform.forward*1.35f+seat.transform.right*.48f);
                seat.gameObject.SetActive(false);
                a.StepSimulation(.08f);
                Check(!a.OnOuting && a.transform.localScale==size && seat.Guest==null,"Exit "+kind);
            }
            var house=grid.GetAllBuildings().First(b=>b.BuildingId=="B_MushroomCottage");
            var shop=grid.GetAllBuildings().First(b=>b.BuildingId=="B_CozyBakery");
            a.SetProfession(TuanziProfessionId.Citizen,null,false);
            a.Needs.stamina=8;
            Move(house.DoorOuterStandWorldPosition);
            Call("StartRestVisit",house,"audit");
            Call("BeginNeedCareAtTarget",TuanziAIState.SeekRest);
            bool slept=false, rising=false;
            for(int i=0;i<800 && a.CurrentState==TuanziAIState.SeekRest;i++)
            {
                a.StepSimulation(.05f);
                if(!slept && a.transform.forward.y>.99f && a.ActiveWorkStationKind==WorkStationKind.CottageBed)
                {
                    slept=true;
                    house.SetInspectCutaway(true);
                    house.InteriorView.SnapCutawayImmediate();
                    Picture("Bed",a.ActiveWorkStationSlot.WorldPosition+Vector3.up*.32f,Vector3.up*1.9f-house.transform.forward*1.25f);
                }
                if(slept && a.transform.forward.y<.7f)rising=true;
            }
            Check(slept && rising && a.transform.up.y>.99f,"Sleep and rise "+a.CurrentState);
            for(int i=0;i<400 && a.IsInsideOrTransitioningInterior;i++)a.StepSimulation(.05f);
            Check(!a.IsInsideOrTransitioningInterior,"Walk out");
            var clerk=town.Tuanzis[1];
            clerk.ForceExitInteriorImmediate(true);
            clerk.CheerUpAndRestoreNeeds();
            var maker=town.Tuanzis[2];
            maker.ForceExitInteriorImmediate(true);
            Check(shop.TryReserveWorkStation(maker,out var oven) && oven.WorkStationKind==WorkStationKind.BakeryOven,"Maker");
            clerk.SetProfession(TuanziProfessionId.Chef,shop,false);
            clerk.transform.position=shop.DoorOuterStandWorldPosition;
            clerk.GetType().GetMethod("EnterState",flags).Invoke(clerk,new object[]{TuanziAIState.Working,"audit"});
            clerk.GetType().GetMethod("TryBeginIndoorWorkForBuilding",flags).Invoke(clerk,new object[]{shop,false});
            for(int i=0;i<200 && clerk.FoodDuty!="售货员";i++)clerk.StepSimulation(.05f);
            Check(clerk.FoodDuty=="售货员","Clerk "+clerk.ActiveWorkStationKind+" "+clerk.CurrentState);
            var inv=town.Economy.Inventory;
            var food=town.Economy.Config.foodResource;
            inv.Add(food,10,"audit");
            int before=inv.GetAmount(food);
            Move(shop.DoorOuterStandWorldPosition);
            a.ForceHungry(10);
            a.GetType().GetField("_targetNeedBuilding",flags).SetValue(a,shop);
            Call("EnterState",TuanziAIState.SeekFood,"audit");
            Call("BeginNeedCareAtTarget",TuanziAIState.SeekFood);
            if((bool)Read("_patioVisit"))Move((Vector3)Read("_patioPosition"));
            a.StepSimulation(.05f);
            Check(ReferenceEquals(Read("_seller"),clerk),"Counter pickup");
            bool ate=false;
            for(int i=0;i<600 && a.CurrentState==TuanziAIState.SeekFood;i++)
            {
                a.StepSimulation(.05f);
                if((bool)Read("_patioVisit") && !(bool)Read("_needActionArrived")) Move((Vector3)Read("_patioPosition"));
                if(!ate) ate=a.GetComponentsInChildren<Transform>().Any(t=>t.name=="HoneyRoll");
            }
            Check(ate && a.IsFreeResident && a.CurrentState!=TuanziAIState.SeekFood && a.Needs.satiety>10,"Meal and departure");
            Check(before-inv.GetAmount(food)==town.Economy.Config.foodAmountPerMeal,"One serving");
            shop.ReleaseWorkStation(maker);
            a.SetProfession(TuanziProfessionId.Chef,shop,false);
            a.ForceExitInteriorImmediate(true);
            Move(shop.DoorOuterStandWorldPosition);
            a.ForceHungry(10);
            a.GetType().GetField("_targetNeedBuilding",flags).SetValue(a,shop);
            Call("EnterState",TuanziAIState.SeekFood,"audit");
            Call("BeginNeedCareAtTarget",TuanziAIState.SeekFood);
            bool captured=false;
            for(int i=0;i<600 && a.CurrentState==TuanziAIState.SeekFood;i++)
            {
                a.StepSimulation(.05f);
                if((bool)Read("_patioVisit") && !(bool)Read("_needActionArrived")) Move((Vector3)Read("_patioPosition"));
                if(!captured && (float)Read("_careSeconds")>.34f)
                {
                    Picture("Meal",a.transform.position+Vector3.up*.54f,a.transform.forward*2.15f+a.transform.right*.85f+Vector3.up*.24f);
                    captured=true;
                }
            }
            Check(captured && ReferenceEquals(a.AssignedBuilding,shop) && a.CurrentProfession==TuanziProfessionId.Chef &&
                a.CurrentState!=TuanziAIState.SeekFood,"Employee kept job after eating");
            var workers = new System.Collections.Generic.List<ITownWorkerInfo>();
            town.Workforce.GetAllWorkers(workers);
            foreach(var worker in workers.OfType<TuanziAIController>()) if(worker!=clerk) town.Workforce.UnassignWorker(worker);
            town.Economy.TryAutoAssignIdleWorkersSilent(out _);
            int minFree=Mathf.RoundToInt(workers.Count*.2f);
            Check(workers.Count(w=>!TownBuildingRegistry.IsAlive(w.AssignedBuilding))>=minFree && ReferenceEquals(clerk.AssignedBuilding,shop),"Smart reserve");
            town.Economy.TryAutoAssignIdleWorkers(out _,out _);
            Check(workers.Count(w=>!TownBuildingRegistry.IsAlive(w.AssignedBuilding))>=minFree,"One-click reserve");
            town.Economy.SetReserveTarget(workers.Count);
            town.Economy.ApplyReserveTarget();
            Check(workers.All(w=>!TownBuildingRegistry.IsAlive(w.AssignedBuilding)),"Reserve all");
            town.Economy.SetReserveTarget(0);
            town.Economy.ApplyReserveTarget();
            Check(workers.Any(w=>TownBuildingRegistry.IsAlive(w.AssignedBuilding)),"Reserve zero");
            town.Economy.SetReserveTarget(2);
            var saved=town.Economy.CaptureStateJson();
            town.Economy.SetReserveTarget(-1);
            Check(!town.Economy.CustomReserve && town.Economy.ReserveTarget(80)==16,"Default reserve");
            Check(town.Economy.TryRestoreStateJson(saved) && town.Economy.ReserveTarget(80)==2,"Custom reserve roundtrip");
            Debug.Log("[Life] PASS");
            if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TT_LEGACY_SLOT_1"))) TemplateAudit.CheckLegacySave();
        }
    }
}

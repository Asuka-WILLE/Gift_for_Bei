using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        [MenuItem("TuanTuanTown/Studies/Apartment")]
        public static void ReviewApartment()=>ReviewResidence(false);
        [MenuItem("TuanTuanTown/Studies/GardenVilla")]
        public static void ReviewVilla()=>ReviewResidence(true);
        public static void ReviewPineLodge()=>ReviewResidence(false,"PineLodge");
        public static void ReviewForest(){ReviewBerryDome();ReviewPineLodge();}
        public static void ReviewMintMill()=>ReviewResidence(false,"MintMill");
        public static void ReviewBerryInn()=>ReviewResidence(false,"BerryInn");
        public static void ReviewLilacCourt()=>ReviewResidence(true,"LilacCourt");
        public static void ReviewRoofCaps(){ReviewRoseManor();ReviewLilacCourt();ReviewHoneyHaven();}
        public static void ReviewBay(){ReviewPearlTower();ReviewLilacCourt();}
        public static void ReviewHoneyHaven()=>ReviewResidence(true,"HoneyHaven");
        public static void ReviewNightDome()=>ReviewResidence(true,"NightDome");
        public static void ReviewRoseManor()=>ReviewResidence(true,"RoseManor");
        public static void ReviewPearlTower()=>ReviewResidence(true,"PearlTower");
        public static void ReviewBerryDome()=>ReviewResidence(false,"BerryDome");
        static void ReviewResidence(bool villa,string extra=null)
        {
            string study=extra??(villa?"Villa":"Apartment");
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/"+study));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),study+"-"+Guid.NewGuid());
            Directory.CreateDirectory(temp);
            try
            {
                UnityEngine.Random.InitState(480);
                var town=OpenReleaseTown(temp);
                town.Progression.SkipTutorial();
                town.S10Hud.ClearFadeImmediate();
                var grid=town.GridBuilding;
                grid.EnsureFestivalCatalog();
                grid.EnforceEconomyCosts=false;
                string id=extra!=null?"B_"+extra:villa?"B_GardenVilla":"B_CreamApartment";
                for(int draw=0;draw<50 && MarketCatalog.Locked(id);draw++){
                    town.Economy.Inventory.Add(TownResourceType.Gold,MarketCatalog.Price*11,"Study");
                    Require(town.Economy.Draw(10,out _),"Study draw");
                }
                Require(!MarketCatalog.Locked(id),"Blueprint "+id);
                var b=grid.GetAllBuildings().FirstOrDefault(shop=>shop.BuildingId==id);
                if(!b){
                    grid.SetUnlockedZoneTier(grid.MaxTier);
                    foreach(var p in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                        if(grid.TryPlaceBuilding(id,1,0,p,0,false,out b,out _)) break;
                }
                Require(b,"Missing "+id);
                TownBuildingRegistry.Register(b);
                Require(b.IsConstructed && b.HasVacantBed && b.HasVisibleInterior,"Unavailable "+id);
                var workers=town.Tuanzis.Where(t=>t && t.AssignedBuilding==null && !t.IsInsideOrTransitioningInterior).Take(2).ToArray();
                foreach(var t in town.Tuanzis.Where(t=>t))
                {
                    b.ReleaseWorkStation(t);
                    t.gameObject.SetActive(false);
                }
                var cam=new GameObject("Field study").AddComponent<UnityEngine.Camera>();
                cam.enabled=false;
                cam.orthographic=true;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.976f,.93f,.839f);
                cam.cullingMask=1<<30;
                cam.farClipPlane=60;
                string prefix="";
                void Frame(string name,Vector3 at,Vector3 delta,float size)=>StudyFrame(b,workers,cam,folder,prefix,name,at,delta,size);
                using var checks=new StreamWriter(Path.Combine(folder,"Checks.txt")){AutoFlush=true};


                var v=b.InteriorView;
                string[] styles=extra!=null?new[]{"A","B","C","D"}:villa?new[]{"Rose","Lotus","Fir","Moon"}:new[]{"Slice","Port","Brick","Sky"};
                Require(workers.Length==2,"Residents");
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    b.SnapDoorState(0);
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    if(extra=="HoneyHaven"){
                        var garden=b.GetComponentInChildren<HavenBee>();
                        var bee=garden.transform.Find("WildBee");
                        var p=bee.localPosition;
                        for(int tick=0;tick<56;tick++)garden.Step(1f/30);
                        Require(Vector3.Distance(p,bee.localPosition)>1 && Enumerable.Range(0,level+2).Count(j=>garden.transform.Find("Nectar"+j).localPosition.y<-.04f)==1,prefix+" nectar");
                        Frame("bee",bee.localPosition-Vector3.up*.094f,new Vector3(5,2,-1),.697f);
                        garden.Step(.5f);
                        Require(garden.Visits==1,prefix+" feeding");
                    }
                    if(extra=="MintMill"){
                        var motor=b.GetComponentInChildren<FestivalRide>();
                        var sail=motor.transform.Find("Sails");
                        var q=sail.localRotation;
                        motor.Advance(1f);
                        Require(Mathf.Abs(Quaternion.Angle(q,sail.localRotation)-29f)<.01f,prefix+" sails");
                    }
                    Frame("front",new Vector3(0,1.951f,0),new Vector3(-3,5,-12),villa?4.98f:4.296f);
                    Frame("back",new Vector3(0,1.953f,0),new Vector3(5,6,11),villa?4.98f:4.281f);
                    v.SetInspectCutaway(true);
                    v.SnapCutawayImmediate();
                    var home=b.GetComponentInChildren<ApartmentRest>();
                    Require(home && b.GetComponentsInChildren<ApartmentRest>().Length==1,prefix+" unit");
                    cam.orthographic=false;
                    cam.fieldOfView=95;
                    cam.nearClipPlane=.021f;
                    Frame("eye",villa?new Vector3(.63f,1.425f,1.64f):new Vector3(.75f,1.277f,1.976f),new Vector3(0,.33f,-1.193f),1.51f);
                    cam.orthographic=true;
                    void Room(string label){
                        v.SetInspectCutaway(true);
                        v.SnapCutawayImmediate();
                        cam.nearClipPlane=villa && extra!=null && label!="inside"?9.218f:villa?8.16f:extra!=null && label!="inside"?9.137f:8.503f;
                        Frame(label,villa?new Vector3(.62f,1.21f,1.04f):new Vector3(.75f,.981f,1.691f),extra!=null && (!villa || label!="inside")?new Vector3(-.135f,9.299f,-1.531f):new Vector3(-.235f,8,-5),villa?1.68f:1.479f);
                        cam.nearClipPlane=.026f;
                    }
                    Room("inside");
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    var bed=new int[2];
                    var exited=new bool[2];
                    bool opened=false,together=false,firstUp=false;
                    float maxStep=0;
                    for(int tick=0;tick<910;tick++){
                        for(int i=0;i<2;i++){
                            int delay=88*i;
                            if(tick<delay || exited[i]) continue;
                            var w=workers[i];
                            if(tick==delay){
                                w.gameObject.SetActive(true);
                                w.EnsureInitialized();
                                w.ForceExitInteriorImmediate(true);
                                var approach=typeof(TuanziAIController).GetMethod("ResolveSafeDoorwayApproachPoint",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                                var pos=(Vector3)approach.Invoke(w,new object[]{b,b});
                                Require(Vector3.Distance(pos,b.DoorOuterStandWorldPosition)<1.6f,prefix+" approach");
                                if(w.Agent && w.Agent.enabled && w.Agent.isOnNavMesh) w.Agent.Warp(pos);
                                w.transform.position=pos;
                                w.transform.rotation=b.transform.rotation;
                                w.Needs.mood=w.Needs.satiety=95;
                                w.Needs.stamina=4;
                            }
                            var old=w.transform.position;
                            bool walking=w.IsTransitioningInterior;
                            w.StepSimulation(1f/30);
                            if(tick==delay+12){
                                var target=DoorFlowGet<ITownBuilding>(w,"_targetNeedBuilding");
                                Require(target==null || ReferenceEquals(target,b),prefix+" chose "+target?.BuildingId+" from "+w.transform.position+" entrance "+b.EntranceWorldPosition);
                            }
                            if(walking){
                                float step=Vector3.ProjectOnPlane(w.transform.position-old,Vector3.up).magnitude;
                                maxStep=Mathf.Max(step,maxStep);
                                Require(step<=.25f,prefix+" resident "+i+" step "+step+" "+DoorFlowPhase(w));
                            }
                            Physics.SyncTransforms();
                            home.Step();
                            if(!opened && b.DoorOpenFraction>.34f){
                                Frame("entry",villa?new Vector3(.15f,1.36f,-.98f):new Vector3(.75f,1.194f,.414f),new Vector3(-2,3,-7),1.629f);
                                opened=true;
                            }
                            if(w.IsInsideBuildingInterior){
                                bed[i]++;
                                Require(w.ActiveWorkStationKind==WorkStationKind.CottageBed && w.ActiveWorkStationSlot.SlotIndex==i && Vector3.Distance(w.ActiveWorkStationSlot.WorldPosition,b.transform.TransformPoint(villa?new Vector3(i==0?-.22f:1.48f,.62f,1.42f):new Vector3(i==0?-.18f:1.68f,.5f,1.6f)))<.023f,prefix+" bed "+i);
                                if(bed[i]==(i==1?41:66)){
                                    Require(w.VisualFacade.WorkMotionDriver.CurrentStyle==TuanziWorkMotionStyle.CozySleepBed && home.transform.Find("Duvet"+i).localPosition.y>.88f,prefix+" pose "+i);
                                    if(extra=="PineLodge")Require(home.transform.Find("Blind"+i).localScale.y>.97f && (i==1 || home.transform.Find("Blind1").localScale.y<.15f),prefix+" blinds");
                                    if(extra=="MintMill")Require(Quaternion.Angle(Quaternion.identity,home.transform.Find("Chime"+i).localRotation)>9 && (i==1 || Quaternion.Angle(Quaternion.identity,home.transform.Find("Chime1").localRotation)<1),prefix+" chimes");
                                    if(extra=="BerryInn")Require(home.transform.Find("Valance"+i).localScale.z>1.88f && (i==1 || home.transform.Find("Valance1").localScale.z<.46f),prefix+" canopies");
                                    if(extra=="LilacCourt")Require(home.transform.Find("LilacCourt"+i).localScale.y>1.53f && (i==1 || home.transform.Find("LilacCourt1").localScale.y<.73f),prefix+" LilacCourt pose");
                                    if(extra=="HoneyHaven")Require(home.transform.Find("HoneyHaven"+i).localPosition.y<2.347f && (i==1 || home.transform.Find("HoneyHaven1").localPosition.y>2.66f),prefix+" HoneyHaven pose");
                                    if(extra=="NightDome")Require(Quaternion.Angle(Quaternion.identity,home.transform.Find("NightDome"+i).localRotation)>112 && (i==1 || Quaternion.Angle(Quaternion.identity,home.transform.Find("NightDome1").localRotation)<1),prefix+" NightDome pose");
                                    if(extra=="RoseManor")Require(home.transform.Find("RoseManor"+i).localScale.y>1.71f && (i==1 || home.transform.Find("RoseManor1").localScale.y<1.02f),prefix+" RoseManor pose");
                                    if(extra=="PearlTower")Require(Quaternion.Angle(Quaternion.identity,home.transform.Find("ShellLamp"+i).localRotation)>51 && (i==1 || Quaternion.Angle(Quaternion.identity,home.transform.Find("ShellLamp1").localRotation)<1),prefix+" shells");
                                    if(extra=="BerryDome")Require(home.transform.Find("BerryLamp"+i).localScale.x<.6f && (i==1 || home.transform.Find("BerryLamp1").localScale.x>.99f),prefix+" night lights");
                                    if(villa) Require(home.transform.Find("Curtain"+i).localScale.x>.98f && (i==1 || home.transform.Find("Curtain1").localScale.x<.3f),prefix+" privacy");
                                    if(i==0) Room("first");
                                    else{
                                        Require(workers[0].IsInsideBuildingInterior && !b.HasVacantBed && home.transform.Find("Duvet0").localScale.y>.94f,prefix+" beds not concurrent");
                                        Room("sleep");
                                        together=true;
                                    }
                                }
                            }else if(bed[i]==0) Require(w.Needs.stamina<=4.01f,prefix+" early recovery");
                            else if(!w.IsInsideOrTransitioningInterior){
                                exited[i]=true;
                                Require(w.Needs.stamina>70 && !w.ActiveWorkStationSlot.IsValid && bed[i]>170,prefix+" recovery");
                                if(i==0){
                                    Require(b.HasVacantBed && workers[1].IsInsideBuildingInterior,prefix+" first checkout");
                                    Room("wake");
                                    firstUp=true;
                                } else Frame("exit",villa?new Vector3(.15f,1.29f,-1.16f):new Vector3(.75f,1.131f,.285f),new Vector3(3,2,-9),1.818f);
                                w.gameObject.SetActive(false);
                            }
                        }
                        if(exited.All(x=>x)) break;
                    }
                    for(int j=0;j<60 && b.DoorOpenFraction>.01f;j++) v.StepDoorAnimation(1f/30);
                    Require(opened && together && firstUp && exited.All(x=>x) && b.DoorOpenFraction<.02f,prefix+" stay "+string.Join(",",bed)+" "+string.Join(",",workers.Select(w=>w.CurrentState.ToString())));
                    checks.WriteLine(prefix+"PASS twin beds, staggered arrivals, sleep, independent exits, door closed. bed ticks="+string.Join(",",bed)+" max entrance/exit step="+maxStep);
                }
                VerifyShopPlacement(grid,folder,id,villa?"GardenVilla":"Apartment");
                Debug.Log(study+" study passed");
            }
            finally{
                UnityEngine.Random.state=random;
                if(previous.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}

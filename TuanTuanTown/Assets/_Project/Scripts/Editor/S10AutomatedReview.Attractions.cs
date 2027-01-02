using System;
using UnityEngine.AI;
using System.Reflection;
using TuanTuanTown.WorldLoop;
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
        public static void ReviewSugarCoaster()=>ReviewAttraction("SugarCoaster");
        public static void ReviewStarCarousel()=>ReviewAttraction("StarCarousel");
        public static void ReviewCloudCastle()=>ReviewAttraction("CloudCastle");
        public static void ReviewStarGate()=>ReviewAttraction("StarGate");
        public static void ReviewSkyFleet()=>ReviewAttraction("SkyFleet");
        public static void ReviewCoralFalls()=>ReviewAttraction("CoralFalls");
        public static void ReviewCabins(){ReviewStarCarousel();ReviewSkyFleet();}
        public static void ReviewFun(){ReviewSugarCoaster();ReviewStarCarousel();}
        public static void ReviewSky(){ReviewCloudCastle();ReviewStarGate();}
        public static void ReviewSea(){ReviewSkyFleet();ReviewCoralFalls();}
        static void ReviewAttraction(string study)
        {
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
                string id="B_"+study;
                for(int j=0;j<50 && MarketCatalog.Locked(id);j++){
                    town.Economy.Inventory.Add(TownResourceType.Gold,MarketCatalog.Price*11,"Study");
                    Require(town.Economy.Draw(10,out _),"Study draw");
                }
                Require(!MarketCatalog.Locked(id),id+" blueprint");
                int jobs=1;
                int Units(PlacedBuildingInstance building)=>building.GetComponentsInChildren<MeshFilter>().Count(r=>r.gameObject.name=="Grounds");

                var b=grid.GetAllBuildings().FirstOrDefault(shop=>shop.BuildingId==id);
                if(!b){
                    grid.SetUnlockedZoneTier(grid.MaxTier);
                    foreach(var p in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                        if(p.x>=grid.Grid.UnlockedPrimaryRect.xMin+4 && p.y>=grid.Grid.UnlockedPrimaryRect.yMin+4 && grid.TryPlaceBuilding(id,1,0,p,0,false,out b,out _)) break;
                }
                Require(b,"Missing "+id);
                var workers=town.Tuanzis.Where(t=>t).Take(jobs).ToArray();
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
                string[] styles={"A","B","C","D"};
                var a=workers[0];
                var flags=BindingFlags.NonPublic|BindingFlags.Instance;
                void Move(Vector3 p){
                    var agent=a.GetComponent<NavMeshAgent>();
                    if(agent.enabled && agent.isOnNavMesh) agent.Warp(p);
                    a.transform.position=p;
                }
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    bool train=study=="SugarCoaster";
                    var motion=b.GetComponentInChildren<FestivalRide>();
                    var pods=b.GetComponentsInChildren<Transform>().Where(t=>t.name=="RideCar").ToArray();
                    int expected=level+(study=="StarCarousel"?4:study=="CloudCastle"?2:1);
                    Require(Units(b)==1 && pods.Length==expected && (motion!=null)==(level>=3),prefix+" cabins");
                    var seats=b.GetComponentsInChildren<LeisureSeat>();
                    Require(seats.Length==(level>=3?expected:0),prefix+" capacity");
                    float center=study=="CloudCastle"?3.92f:3.167f;
                    Frame("front",new Vector3(0,center,0),new Vector3(-5,6,-19),7.017f);
                    Frame("back",new Vector3(0,center,0),new Vector3(8,8,22),7.229f);
                    Frame("entry",new Vector3(0,1.637f,-2.967f),new Vector3(0,3,-14),4.374f);
                    Frame("detail",new Vector3(0,study=="StarCarousel"?4.78f:study=="StarGate"?5.127f:3.272f,0),new Vector3(3,7,-14),3.468f);
                    Vector3 Spot()=>b.transform.InverseTransformPoint(pods[0].TransformPoint(Vector3.up*(train?.985f:.341f)));
                    Vector3 Offset(float x,float y,float z)=>b.transform.InverseTransformDirection(pods[0].TransformDirection(new Vector3(x,y,z)));
                    Frame("cabin",Spot(),Offset(1.933f,1.382f,1.02f),study=="SkyFleet"?2.658f:1.503f);
                    var size=a.transform.localScale;
                    if(level>=3){
                        grid.NavMeshManager.ForceRebuildImmediate();
                        a.gameObject.SetActive(true);
                        a.EnsureInitialized();
                        a.SetProfession(TuanziProfessionId.Citizen,null,false);
                        a.ForceExitInteriorImmediate(true);
                        a.CheerUpAndRestoreNeeds();
                        a.GetType().GetMethod("EnterState",flags).Invoke(a,new object[]{TuanziAIState.Idle,"audit"});
                        Require(NavMesh.SamplePosition(seats[0].Approach,out var hit,2.4f,NavMesh.AllAreas),prefix+" approach");
                        Move(hit.position);
                        Require(a.TryPlanOuting(seats[0]) && !seats[0].Reserve(town.Tuanzis[1].gameObject),prefix+" reserve");
                        Move((Vector3)a.GetType().GetField("_currentMoveTarget",flags).GetValue(a));
                        for(int i=0;i<20;i++)a.StepSimulation(.08f);
                    }
                    Frame("ride",Spot(),study=="SkyFleet"?Offset(.458f,.238f,1.311f):Offset(1.23f,.368f,1.112f),.921f);
                    var startPos=pods[0].position;
                    float travel=0,space=100f;
                    for(int j=1;j<=180;j++){
                        if(motion){
                            motion.Advance(.03f);
                            travel=Mathf.Max(travel,Vector3.Distance(startPos,pods[0].position));
                            for(int k=0;k<pods.Length;k++){
                                var p=pods[k];
                                Require(p.up.y>.423f && p.localPosition.y>.718f && p.localPosition.magnitude<9,prefix+" path "+j);
                                for(int l=0;l<k;l++)space=Mathf.Min(space,Vector3.Distance(p.position,pods[l].position));
                            }
                            a.StepSimulation(.03f);
                            Require(seats[0].Seated && Vector3.Distance(a.transform.position,seats[0].transform.position)<.05f,prefix+" follow "+j);
                        }
                        if(j==86)Frame("top",Spot(),study=="SkyFleet"?Offset(-1.254f,.326f,.379f):Offset(-1.55f,.464f,1.202f),1.177f);
                    }
                    if(level>=3){
                        Require(travel>1.141f && space>(train?1.29f:1.723f),prefix+" motion "+travel+" spacing "+space);
                        for(int i=0;i<240 && a.OnOuting;i++)a.StepSimulation(.08f);
                        Require(!a.OnOuting && a.transform.localScale==size && seats[0].Guest==null,prefix+" exit");
                    }
                    Frame("exit",new Vector3(0,1,-5.49f),new Vector3(3,6,-11),4.01f);
                    a.gameObject.SetActive(false);
                    checks.WriteLine(prefix+"PASS 180 samples, travel="+travel+", min spacing="+space+", seats="+seats.Length+(level<3?" closed":" reserve, follow, disembark"));
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(7*i),i,false,out var farm,out var reason),"Wheel placement "+reason);
                    Require(grid.TrySetBuildingVariant(farm,i),"Wheel variant");
                    for(int lv=2;lv<=4;lv++)
                    {
                        Require(grid.TryUpgradeBuilding(farm,lv,true),"Wheel tier");
                        farm.CompleteImmediately(false);
                        Require(Units(farm)==1,"Duplicate machine");
                    }
                }
                string json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                var restored=grid.GetAllBuildings().Where(t=>t.BuildingId==id).OrderBy(t=>t.CurrentVariant).ToArray();
                Require(restored.Length==4,"Wheel save count");
                using var placements=new StreamWriter(Path.Combine(folder,"Placement.txt"));
                for(int i=0;i<4;i++)
                {
                    var farm=restored[i];
                    Require(farm.CurrentVariant==i && farm.CurrentLevel==4 && farm.RotationSteps==i &&
                        Units(farm)==1,"Wheel restore "+i);
                    placements.WriteLine(styles[i]+" PASS placement, variant, upgrade 1-4, rotation="+i*90+", save/restore.");
                }
                Debug.Log(id+" review passed");
            }
            finally
            {
                UnityEngine.Random.state=random;
                if(previous.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}

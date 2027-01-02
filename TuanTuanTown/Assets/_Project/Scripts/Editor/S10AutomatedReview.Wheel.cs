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
        [MenuItem("TuanTuanTown/Studies/Wheel")]
        public static void ReviewWheel()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/Wheel"));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Wheel-"+Guid.NewGuid());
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
                string id="B_DreamFerrisWheel";
                int jobs=1;
                int Units(PlacedBuildingInstance building)=>building.GetComponentsInChildren<MeshFilter>().Count(r=>r.gameObject.name=="WheelRotor");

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
                string[] styles={"Cherry","Breeze","Violet","Circus"};
                var a=workers[0];
                var flags=BindingFlags.NonPublic|BindingFlags.Instance;
                var motor=typeof(WonderAndCelebrationController).GetNestedType("WheelMotion",BindingFlags.NonPublic);
                var apply=motor.GetMethod("Apply");
                void Move(Vector3 p){
                    var agent=a.GetComponent<NavMeshAgent>();
                    if(agent.enabled && agent.isOnNavMesh) agent.Warp(p);
                    a.transform.position=p;
                }
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    var motion=Activator.CreateInstance(motor,new object[]{b});
                    var pods=b.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Gondola_")).ToArray();
                    Require(Units(b)==1 && pods.Length==4+2*level && pods.All(t=>t.GetComponent<MeshRenderer>().enabled),prefix+" cabins");
                    var seats=b.GetComponentsInChildren<LeisureSeat>();
                    Require(seats.Length==(level>=3?pods.Length:0),prefix+" capacity");
                    Frame("front",new Vector3(0,5.28f,0),new Vector3(-5,6,-21),10.11f);
                    Frame("back",new Vector3(0,5.28f,0),new Vector3(8,8,22),10.71f);
                    Frame("entry",new Vector3(0,1.658f,-3.399f),new Vector3(-1,3,-14),5.262f);
                    Frame("detail",new Vector3(0,2.281f+2.678f+level*.758f,0),new Vector3(2,1,-12),2.761f);
                    Vector3 Spot()=>b.transform.InverseTransformPoint(pods[0].position)-Vector3.up*.821f;
                    Frame("cabin",Spot(),new Vector3(2,1,-9),1.156f);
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
                    Frame("ride",Spot(),new Vector3(-2,1,-9),.945f);
                    for(int j=1;j<=180;j++){
                        apply.Invoke(motion,new object[]{2f*j});
                        Require(pods.All(t=>t.up.y>.999f),prefix+" level cabin "+j);
                        if(level>=3){
                            a.StepSimulation(.08f);
                            Require(seats[0].Seated && Vector3.Distance(a.transform.position,seats[0].transform.position)<.05f,prefix+" follow "+j);
                        }
                        if(j==90)Frame("top",Spot(),new Vector3(2,1,-10),1.493f);
                    }
                    if(level>=3){
                        for(int i=0;i<240 && a.OnOuting;i++)a.StepSimulation(.08f);
                        Require(!a.OnOuting && a.transform.localScale==size && seats[0].Guest==null,prefix+" exit");
                    }
                    Frame("exit",new Vector3(0,1,-6.4f),new Vector3(3,6,-11),4.01f);
                    a.gameObject.SetActive(false);
                    checks.WriteLine(prefix+"PASS 180 angles, seats="+seats.Length+(level<3?" closed":" reserve, follow, disembark"));
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(10*i),i,false,out var farm,out var reason),"Wheel placement "+reason);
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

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
        [MenuItem("TuanTuanTown/Studies/Mushroom cottage")]
        public static void ReviewCottage()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/"+"Cottage"));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Cottage-"+Guid.NewGuid());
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
                const string id="B_MushroomCottage";
                var b=grid.GetAllBuildings().First(shop=>shop.BuildingId==id);
                var workers=town.Tuanzis.Where(t=>t && t.AssignedBuilding==null && !t.IsInsideOrTransitioningInterior).Take(1).ToArray();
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

                var w=workers.Single();
                var v=b.InteriorView;
                string[] styles={"Cap","Twins","Moss","Star"};
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    b.SnapDoorState(0);
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    Frame("front",new Vector3(0,1.595f,0),new Vector3(-4,5,-11),3.272f);
                    Frame("back",new Vector3(0,1.598f,0),new Vector3(5,6,11),3.286f);
                    v.SetInspectCutaway(true);
                    v.SnapCutawayImmediate();
                    var night=b.GetComponentInChildren<CottageNight>();
                    Require(night && b.GetComponentsInChildren<CottageNight>().Length==1,prefix+" room");
                    var blanket=night.transform.Find("Coverlet");
                    var lamp=night.transform.Find("ReadingLamp");
                    Require((lamp!=null)==(level>=2),prefix+" lamp level");
                    cam.orthographic=false;
                    cam.nearClipPlane=.025f;
                    cam.fieldOfView=77;
                    Frame("eye",new Vector3(0,.958f,.779f),new Vector3(0,.263f,-1.817f),1.5f);
                    cam.orthographic=true;
                    void Room(string label){
                        v.SetInspectCutaway(true);
                        v.SnapCutawayImmediate();
                        cam.nearClipPlane=8.14f;
                        Frame(label,new Vector3(0,.959f,.494f),new Vector3(.621f,5,-8),1.277f);
                        cam.nearClipPlane=.031f;
                    }
                    Room("inside");
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    w.gameObject.SetActive(true);
                    w.EnsureInitialized();
                    w.ForceExitInteriorImmediate(true);
                    var pos=b.DoorOuterStandWorldPosition;
                    if(w.Agent && w.Agent.enabled && w.Agent.isOnNavMesh) w.Agent.Warp(pos);
                    w.transform.position=pos;
                    w.transform.rotation=b.transform.rotation;
                    w.Needs.mood=w.Needs.satiety=95;
                    w.Needs.stamina=4;
                    int bed=0;
                    bool open=false,sleep=false,wake=false,exit=false;
                    for(int tick=0;tick<650;tick++){
                        w.StepSimulation(1f/30);
                        Physics.SyncTransforms();
                        night.Step();
                        if(!open && b.DoorOpenFraction>.31f){
                            Frame("entry",new Vector3(0,.966f,-1.28f),new Vector3(-3,2,-7),1.502f);
                            open=true;
                        }
                        if(w.IsInsideBuildingInterior){
                            bed++;
                            Require(w.ActiveWorkStationKind==WorkStationKind.CottageBed && Vector3.Distance(w.ActiveWorkStationSlot.WorldPosition,b.transform.TransformPoint(new Vector3(-.58f,.32f,.34f)))<.024f,prefix+" wrong bed");
                            if(bed==6) Room("sit");
                            if(bed==74){
                                Require(w.VisualFacade.WorkMotionDriver.CurrentStyle==TuanziWorkMotionStyle.CozySleepBed && blanket.localPosition.y>.711f && (!lamp || !lamp.gameObject.activeSelf),prefix+" sleep pose");
                                cam.nearClipPlane=8.04f;
                                Frame("sleep",new Vector3(-.27f,.617f,.487f),new Vector3(-1.623f,9,-2.247f),1.121f);
                                cam.nearClipPlane=.031f;
                                sleep=true;
                            }
                            if(sleep && !wake && blanket.localPosition.y<.462f){
                                Room("wake");
                                wake=true;
                            }
                        }
                        else if(bed==0) Require(w.Needs.stamina<=4.01f,prefix+" early recovery");
                        else if(!w.IsInsideOrTransitioningInterior){
                            exit=true;
                            Frame("exit",new Vector3(0,.906f,-1.251f),new Vector3(3,3,-7),1.698f);
                            break;
                        }
                    }
                    for(int j=0;j<60 && b.DoorOpenFraction>.01f;j++) v.StepDoorAnimation(1f/30);
                    Require(open && sleep && wake && exit && bed>=170 && w.Needs.stamina>70 && b.DoorOpenFraction<.02f && !w.ActiveWorkStationSlot.IsValid,prefix+" cycle "+open+" "+sleep+" "+wake+" "+exit+" bed="+bed+" stamina="+w.Needs.stamina+" "+w.CurrentState);
                    w.gameObject.SetActive(false);
                    checks.WriteLine(prefix+"PASS open, bed, quilt, wake, exit, close, bed ticks="+bed+" stamina="+w.Needs.stamina);
                }
                VerifyShopPlacement(grid,folder,id,"Cottage");
                Debug.Log("Cottage study passed");
            }
            finally{
                UnityEngine.Random.state=random;
                if(previous.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}

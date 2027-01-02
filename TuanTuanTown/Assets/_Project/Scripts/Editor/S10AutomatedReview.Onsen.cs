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
        [MenuItem("TuanTuanTown/Studies/Onsen")]
        public static void ReviewOnsen()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/Onsen"));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Onsen-"+Guid.NewGuid());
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
                string id="B_OnsenBathhouse";
                int jobs=5;
                int Units(PlacedBuildingInstance building)=>building.GetComponentsInChildren<MeshFilter>().Count(r=>r.gameObject.name=="Bathhouse");

                var b=grid.GetAllBuildings().FirstOrDefault(shop=>shop.BuildingId==id);
                if(!b){
                    grid.SetUnlockedZoneTier(grid.MaxTier);
                    foreach(var p in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                        if(grid.TryPlaceBuilding(id,1,0,p,0,false,out b,out _)) break;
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
                string[] styles={"Sakura","Maple","Mist","Night"};
                Require(workers.Length==5,"five guests");
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    Frame("front",new Vector3(0,1.557f,0),new Vector3(-3,6,-12),5.229f);
                    Frame("back",new Vector3(0,1.597f,0),new Vector3(5,6,12),5.326f);
                    cam.orthographic=false;
                    cam.fieldOfView=83;
                    cam.nearClipPlane=.03f;
                    Frame("inside",new Vector3(-2.208f,1.284f,2.112f),new Vector3(0,.313f,-2.435f),1);
                    cam.orthographic=true;
                    foreach(var t in workers){
                        t.gameObject.SetActive(true);
                        t.EnsureInitialized();
                        t.ForceExitInteriorImmediate(true);
                        t.transform.position=b.EntranceWorldPosition;
                        t.Needs.stamina=17;
                        t.Needs.mood=16;
                        t.Needs.satiety=95;
                    }
                    var seats=new List<Vector3>();
                    for(int i=0;i<4;i++){
                        Require(workers[i].TryEnterOnsenSoak(b,false),prefix+" guest "+i);
                        var pos=b.transform.InverseTransformPoint(workers[i].transform.position);
                        Require(seats.All(p=>Vector3.Distance(p,pos)>1.29f) && Mathf.Abs(pos.y-.22f)<.011f,prefix+" seat "+i);
                        seats.Add(pos);
                    }
                    Require(!workers[4].TryEnterOnsenSoak(b,false) && TuanziAIController.GetOnsenBatherCount(b)==4,prefix+" capacity");
                    workers[4].gameObject.SetActive(false);
                    Frame("full",new Vector3(2.31f,.621f,-.358f),new Vector3(2,5,-8),2.484f);
                    float bob=0;
                    for(int tick=0;tick<240;tick++){
                        for(int i=0;i<4;i++){
                            var w=workers[i];
                            if(!w.IsSoakingInOnsen) continue;
                            w.StepSimulation(1f/30);
                            if(w.IsSoakingInOnsen){
                                var local=b.transform.InverseTransformPoint(w.transform.position);
                                bob=Mathf.Max(bob,Mathf.Abs(local.y-seats[i].y));
                                Require(Vector3.Distance(local,seats[i])<.031f,prefix+" drift");
                            }
                        }
                        if(tick==32)Frame("soak",new Vector3(2.329f,.752f,-.984f),new Vector3(-1,2,-8),1.328f);
                        if(tick==73)Frame("rest",new Vector3(2.31f,.711f,-.356f),new Vector3(1,8,-4),2.382f);
                    }
                    Require(bob>.017f && workers.Take(4).All(t=>!t.IsSoakingInOnsen && t.Needs.stamina>=92 && t.Needs.mood>=92),prefix+" recovery");
                    foreach(var t in workers.Take(4)) t.gameObject.SetActive(false);
                    workers[4].gameObject.SetActive(true);
                    Require(workers[4].TryEnterOnsenSoak(b,false),prefix+" seat reuse");
                    Frame("reuse",new Vector3(2.308f,.704f,-.348f),new Vector3(-2,4,-8),2.34f);
                    workers[4].EndOnsenSoak();
                    workers[4].gameObject.SetActive(false);
                    Require(TuanziAIController.GetOnsenBatherCount(b)==0,prefix+" release");
                    checks.WriteLine(prefix+"PASS four unique seats, fifth denied, bob="+bob+", mood and stamina restored, release and reuse");
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(6*i),i,false,out var farm,out var reason),"Onsen placement "+reason);
                    Require(grid.TrySetBuildingVariant(farm,i),"Onsen variant");
                    for(int lv=2;lv<=4;lv++)
                    {
                        Require(grid.TryUpgradeBuilding(farm,lv,true),"Onsen tier");
                        farm.CompleteImmediately(false);
                        Require(Units(farm)==1,"Duplicate machine");
                    }
                }
                string json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                var restored=grid.GetAllBuildings().Where(t=>t.BuildingId==id).OrderBy(t=>t.CurrentVariant).ToArray();
                Require(restored.Length==4,"Onsen save count");
                using var placements=new StreamWriter(Path.Combine(folder,"Placement.txt"));
                for(int i=0;i<4;i++)
                {
                    var farm=restored[i];
                    Require(farm.CurrentVariant==i && farm.CurrentLevel==4 && farm.RotationSteps==i &&
                        Units(farm)==1,"Onsen restore "+i);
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

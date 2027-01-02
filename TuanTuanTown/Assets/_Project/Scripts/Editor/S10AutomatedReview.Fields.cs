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
        static void StudyFrame(PlacedBuildingInstance b,TuanziAIController[] workers,UnityEngine.Camera cam,string folder,string prefix,string name,Vector3 at,Vector3 delta,float size)
        {
            var layers=b.GetComponentsInChildren<Renderer>().Concat(workers.SelectMany(t=>t.GetComponentsInChildren<Renderer>()))
                .Select(r=>r.gameObject).Distinct().ToDictionary(go=>go,go=>go.layer);
            foreach(var go in layers.Keys) go.layer=30;
            cam.transform.position=b.transform.TransformPoint(at+delta);
            cam.transform.LookAt(b.transform.TransformPoint(at));
            cam.orthographicSize=size;
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1600,1200,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            var copies=new List<(SkinnedMeshRenderer skin,Mesh mesh,GameObject copy)>();
            try
            {
                foreach(var t in workers.Where(t=>t.gameObject.activeInHierarchy))
                foreach(var sk in t.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if(!sk.enabled || sk.forceRenderingOff || !sk.sharedMesh) continue;
                    var mesh=new Mesh();
                    sk.BakeMesh(mesh);
                    var go=new GameObject("Pose"){layer=30};
                    // Baked skin vertices already include the rider's uniform world scale.
                      go.transform.SetPositionAndRotation(sk.transform.position,sk.transform.rotation);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var r=go.AddComponent<MeshRenderer>();
                    r.sharedMaterials=sk.sharedMaterials;
                    var block=new MaterialPropertyBlock();
                    sk.GetPropertyBlock(block);
                    r.SetPropertyBlock(block);
                    copies.Add((sk,mesh,go));
                    sk.forceRenderingOff=true;
                }
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(folder,prefix+name+".png"),tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=old;
                Object.DestroyImmediate(tex);
                RenderTexture.ReleaseTemporary(rt);
                foreach(var pose in copies)
                {
                    pose.skin.forceRenderingOff=false;
                    Object.DestroyImmediate(pose.copy);
                    Object.DestroyImmediate(pose.mesh);
                }
                foreach(var pair in layers) pair.Key.layer=pair.Value;
            }
        }

        [MenuItem("TuanTuanTown/Studies/Wheat farm")]
        public static void ReviewFarm()=>ReviewField(false);
        public static void ReviewOpenScenes(){
            ReviewFarm();
            ReviewOrchard();
            ReviewRanch();
            ReviewQuarry();
            Debug.Log("OpenScenes study passed");
        }
        static void SingleStage(PlacedBuildingInstance b,string name){
            var root=b.transform.Find("Pack4InteriorRoot");
            Require(root && root.Cast<Transform>().Count(t=>t.name=="Stage_"+name && t.gameObject.activeSelf)==1,"Expected one active "+name+" stage");
        }

        [MenuItem("TuanTuanTown/Studies/Orchard")]
        public static void ReviewOrchard()=>ReviewField(true);

        [MenuItem("TuanTuanTown/Studies/Ranch")]
        public static void ReviewRanch()=>ReviewField(false,true);

        static void ReviewField(bool orchard,bool ranch=false)
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/"+(ranch?"Ranch":orchard?"Orchard":"Farm")));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Farm-"+Guid.NewGuid());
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
                string id=ranch?"B_DairyRanch":orchard?"B_StrawberryOrchard":"B_WheatFarm";
                var kind=ranch?WorkStationKind.RanchPen:orchard?WorkStationKind.OrchardTree:WorkStationKind.FarmFurrow;
                var b=grid.GetAllBuildings().First(shop=>shop.BuildingId==id);
                var workers=town.Tuanzis.Where(t=>t).Take(3).ToArray();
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
                string[] styles=ranch?new[]{"Bottle","Stable","Cheese","Bell"}:orchard?new[]{"Berry","Vine","Jam","Loft"}:new[]{"Mill","Canal","Barn","Silo"};
                const float dt=1f/30;
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++)
                {
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    SingleStage(b,ranch?"DairyRanch":orchard?"Orchard":"WheatFarm");
                    var yard=b.GetComponentInChildren<OutdoorYard>();
                    Require(yard && b.GetComponentsInChildren<OutdoorYard>().Length==1,prefix+" farm missing");
                    var machine=yard.transform.Find(ranch?"Cow1":orchard?"Bee":"Machine");
                    var pos=machine.localPosition;
                    var rot=machine.localRotation;
                    Frame("front",new Vector3(0,1.136f,0),new Vector3(-4,8,-12),4.733f);
                    Frame("back",new Vector3(0,1.31f,0),new Vector3(6,7,13),4.96f);
                    if(ranch) Frame("detail",new Vector3(0,1.74f,2.508f),new Vector3(-2,3,-11),3.02f);
                    else if(orchard) Frame("detail",new Vector3(-.42f,style==3?2.49f:1.781f,1.63f),new Vector3(-2,2,-11),style==3?3.51f:2.62f);
                    else Frame("detail",new Vector3(style==0?-.78f:.25f,1.876f,1.975f),new Vector3(2,3,-10),3.05f);
                    for(int k=0;k<180;k++)
                    {
                        yard.Step(dt);
                        if(ranch){
                            if(k==36) Frame("animals",machine.localPosition+Vector3.up*.71f,new Vector3(1,5,-10),1.077f);
                            for(int c=1;c<3;c++)
                                Require(Vector3.Distance(yard.transform.Find("Cow"+c).localPosition,yard.transform.Find("Cow"+(c-1)).localPosition)>1.11f,prefix+" grazing overlap");
                            continue;
                        }
                        if(orchard){
                            if(k==37) Frame("animals",machine.localPosition,new Vector3(4,10,-4),.756f);
                            continue;
                        }
                        var hen=yard.transform.Find("Hen").localPosition;
                        var chick=yard.transform.Find("Chick").localPosition;
                        Require(Vector3.Distance(hen,chick)>.456f,prefix+" chicken overlap");
                        if(k==69) Frame("animals",(hen+chick)*.5f+Vector3.up*.264f,new Vector3(.031f,8,-6),.832f);
                    }
                    if(!ranch) Require(yard.FeedingCount>0,prefix+" birds");
                    Require(Vector3.Distance(pos,machine.localPosition)>.001f || Quaternion.Angle(rot,machine.localRotation)>.01f,prefix+" machine");
                    for(int i=0;i<3;i++)
                    {
                        var w=workers[i];
                        w.gameObject.SetActive(true);
                        w.EnsureInitialized();
                        w.ForceExitInteriorImmediate(true);
                        town.Workforce.UnassignWorker(w,null,"Farm test");
                        DoorFlowTopUpNeeds(w);
                        var entry=b.EntranceWorldPosition+b.transform.right*(i-1)*.69f;
                        entry.y=0;
                        if(w.Agent && w.Agent.enabled && w.Agent.isOnNavMesh) w.Agent.Warp(entry);
                        w.transform.position=entry;
                        w.transform.rotation=b.transform.rotation;
                        town.Workforce.AssignWorkerToBuilding(w,b,announceBubble:false);
                        for(int tick=0;tick<260 && !w.IsAtOutdoorStation;tick++)
                        {
                            w.StepSimulation(dt);
                            if(ranch){
                                Vector3 p=b.transform.InverseTransformPoint(w.transform.position);
                                var supplies=p-RanchYard.SupplyOffset;
                                Require(Mathf.Abs(supplies.x+1.75f)>.737f || Mathf.Abs(supplies.z+1.65f)>.58f,prefix+" hay collision "+p);
                                Require(p.x<1.414f || p.z> -1.407f || p.z< -2.974f,prefix+" straw collision "+p);
                            }
                            Physics.SyncTransforms();
                            yard.Step(dt);
                        }
                        Require(w.IsAtOutdoorStation && w.ActiveWorkStationKind==kind,prefix+" lane "+i+" "+w.CurrentState+" "+DoorFlowPhase(w)+" "+b.transform.InverseTransformPoint(w.transform.position));
                        Require(Vector3.Distance(w.transform.position,w.ActiveWorkStationSlot.WorldPosition)<.021f,prefix+" stance "+i);
                    }
                    Require(workers.Select(w=>w.ActiveWorkStationSlot.SlotIndex).Distinct().Count()==3,prefix+" duplicate slot");
                    var fed=new bool[3];
                    var gathered=new bool[3];
                    var regrown=new bool[3];
                    for(int tick=0;tick<220;tick++)
                    {
                        foreach(var w in workers)
                        {
                            DoorFlowTopUpNeeds(w);
                            w.StepSimulation(dt);
                            Require(w.IsAtOutdoorStation && w.IsActivelyWorking,prefix+" interrupted "+w.CurrentState);
                        }
                        yard.Step(dt);
                        for(int lane=0;lane<3;lane++)
                        {
                            if(yard.IsGathered(lane)){
                                gathered[lane]=true;
                                if(ranch && tick>30){
                                    var head=yard.transform.Find("Cow"+lane+"/Muzzle"+lane);
                                    var bite=head.TransformPoint(new Vector3(0,-.117f,-.327f));
                                    var grass=yard.transform.Find("Fodder"+lane);
                                    if(Vector3.Distance(bite,grass.position)<.221f) fed[lane]=true;
                                }
                            }
                            else if(gathered[lane]) regrown[lane]=true;
                        }
                        if(ranch && tick==83) Frame("work",new Vector3(0,.763f,-.578f),new Vector3(7,6,-5),2.52f);
                        if(orchard && tick==74) Frame("work",new Vector3(1.35f,1,-3.06f),new Vector3(9,6,2),2.342f);
                        if(!ranch && !orchard && tick==57) Frame("work",new Vector3(0,.629f,-2.539f),new Vector3(6,4,4),1.906f);
                    }
                    if(ranch) Require(fed.All(x=>x),prefix+" missed feed "+string.Join(",",fed));
                    Require(regrown.All(x=>x),prefix+" harvest cycle "+string.Join(",",regrown));
                    foreach(var w in workers)
                    {
                        town.Workforce.UnassignWorker(w,null,"Farm departure");
                        for(int step=0;step<260 && w.IsInsideOrTransitioningInterior;step++) w.StepSimulation(dt);
                        Require(!w.IsInsideOrTransitioningInterior && !w.ActiveWorkStationSlot.IsValid,prefix+" exit");
                        w.gameObject.SetActive(false);
                    }
                    checks.WriteLine(prefix+"PASS 3 distinct "+kind+" slots, 220 ticks, 3 station cycles, exit, motion, feeding="+yard.FeedingCount);
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(5*i),i,false,out var farm,out var reason),"Farm placement "+reason);
                    Require(grid.TrySetBuildingVariant(farm,i),"Farm variant");
                    for(int lv=2;lv<=4;lv++)
                    {
                        Require(grid.TryUpgradeBuilding(farm,lv,true),"Farm tier");
                        farm.CompleteImmediately(false);
                        Require(farm.GetComponentsInChildren<OutdoorYard>().Length==1,"Duplicate machine");
                    }
                }
                string json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                var restored=grid.GetAllBuildings().Where(t=>t.BuildingId==id).OrderBy(t=>t.CurrentVariant).ToArray();
                Require(restored.Length==4,"Farm save count");
                using var placements=new StreamWriter(Path.Combine(folder,"Placement.txt"));
                for(int i=0;i<4;i++)
                {
                    var farm=restored[i];
                    Require(farm.CurrentVariant==i && farm.CurrentLevel==4 && farm.RotationSteps==i &&
                        farm.GetComponentsInChildren<OutdoorYard>().Length==1,"Farm restore "+i);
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

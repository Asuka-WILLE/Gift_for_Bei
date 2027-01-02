using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.Core;
using Object=UnityEngine.Object;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        static Action<string> bakeryFrame;

        public static void ShopRegression()
        {
            ReviewCafe();
            BakeryRegression();
        }

        public static void BakeryRegression()
        {
            ReviewBakery();
            LeisureAudit.Run();
        }

        static void VerifyShopPlacement(GridBuildingController grid,string folder,string id,string stageName)
        {

            string room=id=="B_BerryKitchen"?"/Desserts(Clone)":stageName=="Arcade"?"/GameRoom(Clone)":stageName=="FineCraftFactory"?"/Assembly(Clone)":stageName=="ResearchInstitute"?"/Observatory(Clone)":stageName=="Canteen"?"/Kitchen(Clone)":stageName=="GardenVilla"?"/ManorRoom(Clone)":stageName=="Apartment"?"/TwinRoom(Clone)":stageName=="CraftWorkshop"?"/CraftRoom(Clone)":stageName=="Cottage"?"/CottageRoom(Clone)":"/Pantry(Clone)";
            // Only invoked on the disposable release scene after capturing all poses.
            grid.EnforceEconomyCosts=false;
            grid.SetUnlockedZoneTier(grid.MaxTier);
            grid.ClearAll(false);
            var cell=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
            using var log=new StreamWriter(Path.Combine(folder,"Placement.txt")){AutoFlush=true};
            for(int i=0;i<4;i++)
            {
                Require(grid.TryPlaceBuilding(id,1,(i+1)%4,cell+new Vector2Int(i*4,0),i,false,out var shop,out var reason),"Placement "+reason);
                Require(grid.TrySetBuildingVariant(shop,i),"Skin "+i);
                for(int lv=2;lv<=4;lv++)
                {
                    Require(grid.TryUpgradeBuilding(shop,lv,true),"Upgrade "+lv);
                    shop.CompleteImmediately(false);
                    if(id=="B_CozyBakery") Require(shop.GetComponentsInChildren<BakeryRabbits>().Length==1,"Garden lost");
                }
                shop.SetInspectCutaway(true);
                shop.InteriorView.SnapCutawayImmediate();
                Require(shop.transform.Find("Pack4InteriorRoot/Stage_"+stageName+room),"Pantry lost");
            }
            var json=grid.CaptureStateJson();
            grid.ValidateStateJson(json);
            grid.RestoreStateJson(json);
            var restored=grid.GetAllBuildings().Where(shop=>shop.BuildingId==id).OrderBy(shop=>shop.CurrentVariant).ToArray();
            Require(restored.Length==4,"Save count");
            for(int i=0;i<4;i++)
            {
                var shop=restored[i];
                Require(shop.CurrentVariant==i && shop.CurrentLevel==4 && shop.RotationSteps==i,"Round trip "+i);
                if(id=="B_CozyBakery") Require(shop.GetComponentsInChildren<BakeryRabbits>().Length==1,"Garden lost on load");
                shop.SetInspectCutaway(true);
                shop.InteriorView.SnapCutawayImmediate();
                Require(shop.transform.Find("Pack4InteriorRoot/Stage_"+stageName+room),"Pantry lost on load");
                log.WriteLine($"PASS variant={i} rotation={90*i} placement, reskin, upgrades 1-4, save/restore, room={stageName}");
            }
        }

        [MenuItem("TuanTuanTown/Studies/Bakery review")]
        public static void ReviewBakery()=>ReviewShop(false);

        [MenuItem("TuanTuanTown/Studies/Cafe review")]
        public static void ReviewCafe()=>ReviewShop(true);

        static void ReviewShop(bool cafe)
        {
            string id=cafe?"B_CornerCafe":"B_CozyBakery";
            string stageName=cafe?"Cafe":"Bakery";
            float doorX=cafe?-.45f:0;
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var randomState=UnityEngine.Random.state;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/"+stageName+"Study"));
            Directory.CreateDirectory(folder);
            string temp=Path.Combine(Path.GetTempPath(),stageName+"Study-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                UnityEngine.Random.InitState(312);
                if(!Resources.Load<Mesh>("Bakery/Stage1") || !Resources.Load<Mesh>("Bakery/Stage2"))
                    Pack4InteriorAssetBuilder.BakeBakeryStages();
                if(cafe && (!Resources.Load<Mesh>("Cafe/Stage1") || !Resources.Load<Mesh>("Cafe/Stage2")))
                    Pack4InteriorAssetBuilder.BakeCafeStages();
                var town=OpenReleaseTown(temp);
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                town.GridBuilding.EnsureFestivalCatalog();
                var b=town.GridBuilding.GetAllBuildings().FirstOrDefault(x=>x.BuildingId==id);
                if(!b)
                {
                    var grid=town.GridBuilding;
                    grid.EnforceEconomyCosts=false;
                    grid.SetUnlockedZoneTier(grid.MaxTier);
                    foreach(var p in grid.Grid.UnlockedPrimaryRect.allPositionsWithin)
                        if(grid.TryPlaceBuilding(id,1,0,p,0,false,out b,out _)) break;
                }
                Require(b,"Missing "+id);
                var v=b.InteriorView;
                var workers=town.Tuanzis.Where(t=>t!=null).ToList();
                foreach(var w in workers)
                {
                    w.gameObject.SetActive(false);
                    b.ReleaseWorkStation(w);
                }
                var ctx=new DoorFlowAuditContext{town=town,grid=town.GridBuilding,bakery=b,view=v,
                    interior=b,allWorkers=workers,workerA=workers[0],workerB=workers[1],blockerPool=workers.Skip(1).ToList()};
                v.Initialize(b);
                v.SetInspectCutaway(true);
                v.SnapCutawayImmediate();
                b.SnapDoorState(0);
                ctx.handleAnchor=DoorFlowFindTransform(b.transform,"DoorHandleAnchor");
                ctx.handleAnchorLocalOriginal=ctx.handleAnchor.localPosition;
                DoorFlowCaptureRestArmScales(ctx);
                var cam=new GameObject("Study Camera").AddComponent<UnityEngine.Camera>();
                cam.enabled=false;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.98f,.923f,.825f);
                cam.nearClipPlane=.03f;
                cam.farClipPlane=55;
                cam.cullingMask=1<<30;
                string prefix="";
                void Shot(string name, Vector3 target,Vector3 offset,float height,bool cut=false)
                {
                    var layers=b.GetComponentsInChildren<Renderer>(true)
                        .Concat(ctx.workerA.GetComponentsInChildren<Renderer>(true))
                        .Select(r=>r.gameObject).Distinct().ToDictionary(go=>go,go=>go.layer);
                    foreach(var go in layers.Keys) go.layer=30;
                    // Several poses render in a single editor frame. Sample skinning at each
                    // pose so the mesh and its rigid accessories use the same bone transforms.
                    var poses=new System.Collections.Generic.List<(SkinnedMeshRenderer source,GameObject copy,Mesh mesh)>();
                    foreach(var skin in ctx.workerA.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if(!skin.enabled || skin.forceRenderingOff || !skin.sharedMesh) continue;
                        var mesh=new Mesh();
                        skin.BakeMesh(mesh);
                        var copy=new GameObject("Pose"){layer=30};
                        copy.transform.SetParent(skin.transform,false);
                        copy.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var draw=copy.AddComponent<MeshRenderer>();
                        draw.sharedMaterials=skin.sharedMaterials;
                        var mpb=new MaterialPropertyBlock();
                        skin.GetPropertyBlock(mpb);
                        draw.SetPropertyBlock(mpb);
                        poses.Add((skin,copy,mesh));
                        skin.forceRenderingOff=true;
                    }
                    cam.transform.position=b.transform.TransformPoint(target+offset);
                    cam.transform.LookAt(b.transform.TransformPoint(target));
                    cam.nearClipPlane=name=="lift"?9.42f:.03f;
                    if(cafe && (name=="front" || name=="back"))
                    {
                        target.y=1.993f;
                        cam.transform.position=b.transform.TransformPoint(target+offset);
                        cam.transform.LookAt(b.transform.TransformPoint(target));
                        height=4.069f;
                    }
                    cam.orthographic=true;
                    cam.orthographicSize=height;
                    if(cut)
                    {
                        // Remove only the camera-facing wall, roof and door from the review camera.
                        foreach(var go in layers.Keys)
                            if(go.name=="CafeFront" || go.name=="Bakehouse" || go.name=="Flower garland" || go.name=="Courtyard" ||
                                go.transform.IsChildOf(b.transform.Find("Pack4AnimatedDoor"))) go.layer=0;
                    }
                    var rt=RenderTexture.GetTemporary(1920,1440,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                    var old=RenderTexture.active;
                    cam.targetTexture=rt;
                    cam.Render();
                    RenderTexture.active=rt;
                    var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                    tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(folder,prefix+name+".png"),tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    cam.targetTexture=null;
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(rt);
                    foreach(var pose in poses)
                    {
                        pose.source.forceRenderingOff=false;
                        Object.DestroyImmediate(pose.copy);
                        Object.DestroyImmediate(pose.mesh);
                    }
                    foreach(var pair in layers) pair.Key.layer=pair.Value;
                }
                void Outside()=>Shot("front",new Vector3(0,1.58f,0),new Vector3(-4,4.6f,-10),3.77f);
                v.SetInspectCutaway(false);
                v.SnapCutawayImmediate();
                FestivalModels.ShopDisplayLawn(b.transform,doorX);
                var names=cafe?new[]{"Cup","Beacon","Books","Glass"}:new[]{"Wheat","Berry","Forest","Moon"};
                using var counterLog=new StreamWriter(Path.Combine(folder,"Counter.txt")){AutoFlush=true};
                using var log=new StreamWriter(Path.Combine(folder,"Checks.txt")){AutoFlush=true};
                for(int variant=0;variant<4;variant++)
                for(int level=1;level<=4;level++)
                {
                    DoorFlowPrepareMainWorker(ctx);
                    DoorFlowCleanupCheck(ctx);
                    ctx.workerA.gameObject.SetActive(false);
                    DoorFlowSet(ctx.workerA,"_nextOuting",0f);
                    prefix=names[variant]+level+"_";
                    b.SetLevelAndVariant(level,variant,false,null);
                    var rabbits=b.GetComponentInChildren<BakeryRabbits>();
                    if(!cafe) Require(rabbits && b.GetComponentsInChildren<BakeryRabbits>().Length==1,"Rabbit garden missing or duplicated "+prefix);
                    Require(b.CurrentLevel==level && b.CurrentVariant==variant,"Upgrade failed");
                    ctx.handleAnchor=DoorFlowFindTransform(b.transform,"DoorHandleAnchor");
                    ctx.handleAnchorLocalOriginal=ctx.handleAnchor.localPosition;
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    Outside();
                    if(level>=3) Shot("stall",new Vector3(1.83f,1.02f,-2.02f),new Vector3(-2,2.6f,-8),1.32f);
                    Shot("back",new Vector3(0,1.58f,0),new Vector3(6,5,10),3.86f);
                    if(!cafe) for(int i=0;i<360;i++)
                    {
                        rabbits.Step(DoorFlowDt);
                        if(i==60) Shot("hop",new Vector3(-1.6f,.4f,-2.33f),new Vector3(0,1,-6),1.1f);
                        if(i==188) Shot("buns",new Vector3(-1.6f,.4f,-2.33f),new Vector3(0,1,-6),.78f);
                    }
                    if(!cafe) Require(rabbits.Greetings>0,"No rabbit interaction");
                    v.SetInspectCutaway(true);
                    v.SnapCutawayImmediate();
                    var stage=b.transform.Find("Pack4InteriorRoot/Stage_"+stageName);
                    Require(stage && stage.GetComponentsInChildren<MeshFilter>().Any(m=>m.name==(cafe?"CafeFittings":"StudyPantry")),"Missing pantry "+prefix);
                    if(level<=2) Require(stage.GetComponent<MeshFilter>().sharedMesh==Resources.Load<Mesh>(stageName+"/Stage"+level),"Wrong early furniture");
                    if(!cafe) Require((DoorFlowFindCollider(b.transform,"CamProxy_BakeryCounter")!=null)==(level>1),"Counter mismatch");
                    Require((DoorFlowFindCollider(b.transform,"CamProxy_"+stageName+"Register")!=null)==(level>2),"Register mismatch");
                    Shot("inside",new Vector3(0,cafe?1.63f:1.32f,.42f),new Vector3(1,3,-9),1.42f,true);
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    var expected=cafe?WorkStationKind.CafeEspresso:WorkStationKind.BakeryOven;
                    bakeryFrame=name=>{
                        if(name=="work" || name=="lift")
                        {
                            Require(ctx.workerA.ActiveWorkStationKind==expected,prefix+" expected "+expected+" got "+ctx.workerA.ActiveWorkStationKind);
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            if(name=="lift")
                                Shot(name,new Vector3(-.68f,cafe?1.57f:1.27f,cafe?.941f:.35f),new Vector3(-10,0,0),.94f,true);
                            else Shot(name,new Vector3(0,cafe?1.65f:1.35f,.42f),new Vector3(1.65f,2.7f,-9),1.43f,true);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        else
                        {
                            Shot(name,new Vector3(doorX,cafe?1.31f:1,-1.36f),new Vector3(-3,2,-8),1.48f);
                            if(name=="exit" && level==4 && !ctx.workerA.OnOuting)
                                ctx.workerA.TryPlanOuting();
                        }
                    };
                    Physics.SyncTransforms();
                    string result=DoorFlowCheckHealthyFullFlow(ctx);
                    log.WriteLine(prefix+"PASS station="+expected+" outingAfterExit="+ctx.workerA.OnOuting+" workTicks=102/30Hz rabbits="+(rabbits?rabbits.Greetings:0)+" "+result);
                    DoorFlowCleanupCheck(ctx);
                    ctx.workerA.gameObject.SetActive(false);

                    // Occupy the first work slot with a reservation, then exercise the other lane.
                    object reserved=new object();
                    Require(b.TryReserveWorkStation(reserved,out var primary) && primary.WorkStationKind==expected,"Primary slot "+prefix);
                    try
                    {
                        var counter=cafe?WorkStationKind.ShopCounter:WorkStationKind.BakeryCounter;
                        bakeryFrame=name=>
                        {
                            if(name!="work") return;
                            Require(ctx.workerA.ActiveWorkStationKind==counter,"Secondary station "+prefix);
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            Shot("counter",new Vector3(.29f,cafe?1.64f:1.34f,.44f),new Vector3(-2.4f,2.71f,-9),1.365f,true);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        };
                        var checkout=DoorFlowCheckHealthyFullFlow(ctx);
                        counterLog.WriteLine(prefix+"PASS station="+counter+" workTicks=102/30Hz "+checkout);
                    }
                    finally
                    {
                        b.ReleaseWorkStation(reserved);
                        DoorFlowCleanupCheck(ctx);
                        ctx.workerA.gameObject.SetActive(false);
                    }
                }
                VerifyShopPlacement(town.GridBuilding,folder,id,stageName);
                Debug.Log(stageName+" study passed");
            }
            finally
            {
                bakeryFrame=null;
                UnityEngine.Random.state=randomState;
                if(previous.Length>0 && previous.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}

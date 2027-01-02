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
        static Action<int> studyMotion;
        [MenuItem("TuanTuanTown/Studies/Milk tea")]
        public static void ReviewTea()=>ReviewIndoorBusiness("MilkTea");
        [MenuItem("TuanTuanTown/Studies/Artisan")]
        public static void ReviewArtisan()=>ReviewIndoorBusiness("CraftWorkshop");
        [MenuItem("TuanTuanTown/Studies/Canteen")]
        public static void ReviewCanteen()=>ReviewIndoorBusiness("Canteen");
        [MenuItem("TuanTuanTown/Studies/Lab")]
        public static void ReviewLab()=>ReviewIndoorBusiness("ResearchInstitute");
        [MenuItem("TuanTuanTown/Studies/Factory")]
        public static void ReviewFactory()=>ReviewIndoorBusiness("FineCraftFactory");
        [MenuItem("TuanTuanTown/Studies/Arcade")]
        public static void ReviewArcade()=>ReviewIndoorBusiness("Arcade");
        [MenuItem("TuanTuanTown/Studies/Sweets")]
        public static void ReviewSweets()=>ReviewIndoorBusiness("Sweets");
        static void ReviewIndoorBusiness(string stageName)
        {
            bool sweets=stageName=="Sweets",arcade=stageName=="Arcade",factory=stageName=="FineCraftFactory",lab=stageName=="ResearchInstitute",canteen=stageName=="Canteen",artisan=stageName=="CraftWorkshop";
            string id=sweets?"B_BerryKitchen":arcade?"B_ClawArcade":factory?"B_FineCraftFactory":lab?"B_ResearchInstitute":canteen?"B_WarmCanteen":artisan?"B_CraftWorkshop":"B_MilkTeaShop";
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

                var actors=new[]{ctx.workerA};
                void Frame(string name,Vector3 at,Vector3 delta,float height,bool room=false){
                    v.SetInspectCutaway(room);
                    v.SnapCutawayImmediate();
                    // For the sectional view, position the camera just inside the front wall.
                    cam.orthographic=true;
                    cam.nearClipPlane=room?delta.magnitude-(name=="heat"?.464f:name=="fire"?.619f:canteen?1.247f:artisan?.585f:1.422f):.035f;
                    StudyFrame(b,(name=="fire" || name=="heat")?Array.Empty<TuanTuanTown.TuanziAI.TuanziAIController>():actors,cam,folder,prefix,name,at,delta,height);
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                }
                string[] names=sweets?new[]{"Cake","Palmier","Bread","Roll"}:arcade?new[]{"Bunny","Ufo","Circus","Frog"}:factory?new[]{"Bell","Music","Glass","Wing"}:lab?new[]{"Star","Seed","Geo","Wind"}:canteen?new[]{"Bun","Fish","Pumpkin","Box"}:artisan?new[]{"Clock","Stone","Vase","Light"}:new[]{"Pot","Bamboo","Orange","Shell"};
                using var log=new StreamWriter(Path.Combine(folder,"Checks.txt")){AutoFlush=true};
                using var counter=new StreamWriter(Path.Combine(folder,"Counter.txt")){AutoFlush=true};
                using var second=artisan || canteen || lab?null:new StreamWriter(Path.Combine(folder,"Second.txt")){AutoFlush=true};
                for(int variant=0;variant<4;variant++)
                for(int level=1;level<=4;level++){
                    DoorFlowPrepareMainWorker(ctx);
                    DoorFlowCleanupCheck(ctx);
                    ctx.workerA.gameObject.SetActive(false);
                    DoorFlowSet(ctx.workerA,"_nextOuting",0f);
                    prefix=names[variant]+level+"_";
                    b.SetLevelAndVariant(level,variant,false,null);
                    ctx.handleAnchor=DoorFlowFindTransform(b.transform,"DoorHandleAnchor");
                    ctx.handleAnchorLocalOriginal=ctx.handleAnchor.localPosition;
                    if(sweets){
                        Frame("front",new Vector3(0,1.753f,0),new Vector3(-3,6,-12),3.938f);
                        Frame("back",new Vector3(0,2.07f,0),new Vector3(5,6,11),3.969f);
                        Frame("inside",new Vector3(0,1.471f,.993f),new Vector3(.4f,3,-10),1.603f,true);
                        void AssemblyShot(string label,Vector3 at,Vector3 offset,float fov){
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            cam.orthographic=false;
                            cam.nearClipPlane=.029f;
                            cam.fieldOfView=fov;
                            StudyFrame(b,actors,cam,folder,prefix,label,at,offset,1);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        AssemblyShot("eye",new Vector3(0,1.465f,1.178f),new Vector3(0,.148f,-1.913f),78);
                        var rigs=b.GetComponentsInChildren<PastryShift>(true);
                        Require(rigs.Length==2,prefix+" pastry rigs");
                        var kitchen=rigs.Single(r=>r.transform.Find("Tray"));
                        var stall=rigs.Single(r=>r.transform.Find("Gift"));
                        for(int job=0;job<3;job++){
                            object[] held=new object[job];
                            for(int k=0;k<job;k++){
                                held[k]=new object();
                                Require(b.TryReserveWorkStation(held[k],out var slot) && slot.SlotIndex==k,prefix+" reserve");
                            }
                            bool action=false,done=false;
                            try{
                                if(job==2){
                                    DoorFlowBeginWorkAssignment(ctx);
                                    var worker=ctx.workerA;
                                    int steps=0;
                                    for(int tick=0;tick<570 && steps<175;tick++){
                                        DoorFlowTopUpNeeds(worker);
                                        worker.StepSimulation(1f/30);
                                        stall.Step();
                                        if(!worker.IsAtOutdoorStation)continue;
                                        Require(worker.ActiveWorkStationSlot.SlotIndex==2 && !worker.IsInsideBuildingInterior,prefix+" stall");
                                        steps++;
                                        if(!action && stall.transform.Find("Seal").localScale.x>.95f){
                                            Frame("wrap",new Vector3(1.058f,.873f,-1.99f),new Vector3(-5,3,-6),1.176f);
                                            action=true;
                                        }
                                        if(!done && stall.transform.Find("Gift").localPosition.z< -2.472f){
                                            Frame("sell",new Vector3(1.058f,.892f,-2.097f),new Vector3(6,1,-8),1.096f);
                                            done=true;
                                        }
                                    }
                                    Require(action && done && steps==175,prefix+" outdoor "+steps+" "+worker.CurrentState+" "+DoorFlowPhase(worker));
                                    town.Workforce.UnassignWorker(worker,null,"stall close");
                                    for(int tick=0;tick<240 && worker.IsInsideOrTransitioningInterior;tick++)worker.StepSimulation(1f/30);
                                    Require(!worker.ActiveWorkStationSlot.IsValid,prefix+" departure");
                                    second.WriteLine(prefix+"PASS outdoor gift seal, service and release");
                                    continue;
                                }
                                studyMotion=tick=>{
                                    kitchen.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" assignment");
                                    if(job==0){
                                        float z=kitchen.transform.Find("Tray").localPosition.z;
                                        if(!action && z>.809f){
                                            Frame("heat",new Vector3(-.68f,1.24f,.82f),new Vector3(.061f,1.18f,-8),.635f,true);
                                            action=true;
                                        }
                                        if(action && !done && z<.571f){
                                            AssemblyShot("bake",new Vector3(-.711f,1.121f,.336f),new Vector3(.949f,.672f,-.251f),67);
                                            done=true;
                                        }
                                    }else{
                                        if(!action && kitchen.transform.Find("Dough").localScale.y<.696f){
                                            AssemblyShot("press",new Vector3(.716f,1.259f,.454f),new Vector3(-.819f,.794f,.156f),72);
                                            action=true;
                                        }
                                        if(!done && kitchen.transform.Find("Filling").localScale.y>.927f){
                                            AssemblyShot("fill",new Vector3(.716f,1.241f,.567f),new Vector3(-.551f,.69f,.283f),69);
                                            done=true;
                                        }
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0)return;
                                    Frame(name,new Vector3(0,1.143f,-1.189f),new Vector3(-2,2,-8),1.48f);
                                };
                                Physics.SyncTransforms();
                                var result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(action && done,prefix+" pastry "+job+" "+action+done);
                                (job==0?log:counter).WriteLine(prefix+"PASS station "+job+" pastry, "+result);
                            }finally{
                                foreach(var h in held)b.ReleaseWorkStation(h);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    if(arcade){
                        Frame("front",new Vector3(0,2.04f,0),new Vector3(-3,6,-12),5.236f);
                        Frame("back",new Vector3(0,2.07f,0),new Vector3(5,6,11),5.243f);
                        Frame("inside",new Vector3(0,1.61f,1.427f),new Vector3(.4f,3,-10),2.229f,true);
                        void AssemblyShot(string label,Vector3 at,Vector3 offset,float fov){
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            cam.orthographic=false;
                            cam.nearClipPlane=.029f;
                            cam.fieldOfView=fov;
                            StudyFrame(b,actors,cam,folder,prefix,label,at,offset,1);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        AssemblyShot("eye",new Vector3(0,1.61f,1.643f),new Vector3(0,.148f,-2.674f),77);
                        var line=b.GetComponentInChildren<PrizeCrane>(true);
                        Require(line && b.GetComponentsInChildren<PrizeCrane>(true).Length==1,prefix+" line");
                        Transform Unit(string key)=>line.transform.Find(key);
                        for(int job=0;job<3;job++){
                            object[] held=new object[job];
                            for(int k=0;k<job;k++){
                                held[k]=new object();
                                Require(b.TryReserveWorkStation(held[k],out var slot) && slot.SlotIndex==k,prefix+" reserve");
                            }
                            bool use=false,inspect=false,reset=false;
                            try{
                                studyMotion=tick=>{
                                    line.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" assignment");
                                    var x=job==0?-1.34f:1.34f;
                                    if(job<2){
                                        var claw=Unit("Claw"+job);
                                        var prize=Unit("Prize"+job);
                                        var at=new Vector3(x,1.625f,1.113f);
                                        var dir=new Vector3(job==0?1.27f:-1.27f,.576f,-.834f);
                                        if(Unit("Key"+job).localPosition.y<1.252f) reset=true;
                                        if(!use && claw.localPosition.y<1.642f){
                                            AssemblyShot(job==0?"left":"right",at,dir,62);
                                            use=true;
                                        }
                                        if(use && !inspect && prize.localPosition.y>1.712f){
                                            Require(Vector3.Distance(prize.localPosition,claw.localPosition-Vector3.up*.323f)<.023f,prefix+" catch");
                                            AssemblyShot(job==0?"liftL":"liftR",at,dir,62);
                                            inspect=true;
                                        }
                                    }else{
                                        if(!use && Unit("Ticket").localScale.y>.944f){
                                            AssemblyShot("print",new Vector3(0,1.358f,1.121f),new Vector3(-.859f,.73f,-.823f),64);
                                            use=true;
                                        }
                                        if(Unit("Ticket").localScale.y<.241f) reset=true;
                                        if(!inspect && Unit("Tokens").localPosition.z<1.315f){
                                            AssemblyShot("coins",new Vector3(.158f,1.434f,1.137f),new Vector3(.717f,.859f,-.672f),63);
                                            inspect=true;
                                        }
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0) return;
                                    Frame(name,new Vector3(0,1.467f,-1.796f),new Vector3(-1,2,-9),1.606f);
                                };
                                Physics.SyncTransforms();
                                var result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(use && reset && inspect,prefix+" workstation "+job+" "+use+reset+inspect);
                                (job==0?log:job==1?counter:second).WriteLine(prefix+"PASS station "+job+" controls and prize service, "+result);
                            }finally{
                                foreach(var h in held)b.ReleaseWorkStation(h);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    if(factory){
                        Frame("front",new Vector3(0,1.735f,0),new Vector3(-3,6,-12),4.71f);
                        Frame("back",new Vector3(0,1.73f,0),new Vector3(5,6,11),4.639f);
                        Frame("inside",new Vector3(.505f,1.256f,1.624f),new Vector3(.4f,3,-10),1.731f,true);
                        void AssemblyShot(string label,Vector3 at,Vector3 offset,float fov){
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            cam.orthographic=false;
                            cam.nearClipPlane=label=="draw"?.268f:.029f;
                            cam.fieldOfView=fov;
                            StudyFrame(b,actors,cam,folder,prefix,label,at,offset,1);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        AssemblyShot("eye",new Vector3(.525f,1.177f,1.676f),new Vector3(0,.148f,-2.424f),65);
                        var line=b.GetComponentInChildren<PrecisionLine>(true);
                        Require(line && b.GetComponentsInChildren<PrecisionLine>(true).Length==1,prefix+" line");
                        Transform Unit(string key)=>line.transform.Find(key);
                        for(int job=0;job<3;job++){
                            object[] held=new object[job];
                            for(int k=0;k<job;k++){
                                held[k]=new object();
                                Require(b.TryReserveWorkStation(held[k],out var slot) && slot.SlotIndex==k,prefix+" reserve");
                            }
                            bool use=false,inspect=false,reset=false;
                            try{
                                studyMotion=tick=>{
                                    line.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" assignment");
                                    var item=Unit("Part"+job);
                                    var at=new Vector3(item.localPosition.x,1.047f,1.136f);
                                    var offset=new Vector3(job==2?-1.047f:1.056f,.614f,-.581f);
                                    if(job==0){
                                        if(!use && Unit("Stamp").localPosition.y<1.346f){
                                            AssemblyShot("stamp",at,offset,67);
                                            use=true;
                                        }
                                        if(use && Unit("Stamp").localPosition.y>1.639f) reset=true;
                                    }else if(job==1){
                                        if(!use && Unit("Shutter").localPosition.y>1.449f && item.localPosition.z>1.539f){
                                            Frame("fire",new Vector3(-.42f,1.06f,1.451f),new Vector3(-.24f,.653f,-8),.762f,true);
                                            use=true;
                                        }
                                        if(Unit("Shutter").localPosition.y<1.015f) reset=true;
                                    }else{
                                        if(Unit("Brush").gameObject.activeSelf){
                                            Require(Vector3.Distance(Unit("Brush").position,ctx.workerA.VisualFacade.HandRPropPivot.position)<.017f,prefix+" brush");
                                            if(!use && Quaternion.Angle(Unit("Plate").localRotation,Quaternion.identity)>102f){
                                                AssemblyShot("paint",at,offset,69);
                                                use=true;
                                            }
                                        }else reset=true;
                                    }
                                    if(!inspect && item.localPosition.z<(job==1?1.217f:job==0?1.249f:1.191f)){
                                        AssemblyShot(job==0?"check":job==1?"draw":"enamel",at,job==1?new Vector3(-.765f,.242f,-.124f):offset+new Vector3(0,.14f,.375f),64);
                                        inspect=true;
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0) return;
                                    Frame(name,new Vector3(.1f,1.117f,-1.414f),new Vector3(-1,2,-9),1.606f);
                                };
                                Physics.SyncTransforms();
                                var result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(use && reset && inspect,prefix+" workstation "+job+" "+use+reset+inspect);
                                (job==0?log:job==1?counter:second).WriteLine(prefix+"PASS station "+job+" cycle and inspect, "+result);
                            }finally{
                                foreach(var h in held)b.ReleaseWorkStation(h);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    if(lab){
                        Frame("front",new Vector3(0,1.873f,0),new Vector3(-4,5,-13),4.384f);
                        Frame("back",new Vector3(0,1.874f,0),new Vector3(5,6,12),4.425f);
                        Frame("inside",new Vector3(-1.354f,1.381f,.785f),new Vector3(0,3,-10),1.489f,true);
                        void Look(string label,Vector3 at,Vector3 offset,float fov){
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            cam.orthographic=false;
                            cam.nearClipPlane=.026f;
                            cam.fieldOfView=fov;
                            StudyFrame(b,actors,cam,folder,prefix,label,at,offset,1);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        Look("eye",new Vector3(-1.358f,1.346f,.884f),new Vector3(0,.272f,-1.819f),72);
                        var labRig=b.GetComponentInChildren<Observatory>(true);
                        Require(labRig && b.GetComponentsInChildren<Observatory>(true).Length==1,prefix+" observatory");
                        Transform Part(string label)=>labRig.transform.Find(label);
                        for(int job=0;job<2;job++){
                            var reserve=new object();
                            if(job==1) Require(b.TryReserveWorkStation(reserve,out var slot) && slot.SlotIndex==0,prefix+" reservation");
                            bool watch=false,map=false,pen=false,bottle=false,idea=false;
                            try{
                                studyMotion=tick=>{
                                    labRig.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" assignment");
                                    var actor=ctx.workerA.VisualFacade;
                                    if(job==0){
                                        if(!watch && Vector3.Distance(Part("Lens").position,Part("Focus").position)>.384f){
                                            Look("focus",new Vector3(-1.884f,1.244f,.517f),new Vector3(1.263f,.545f,-.218f),67);
                                            watch=true;
                                        }
                                        if(!map && Part("Chart").gameObject.activeSelf){
                                            Require(Vector3.Distance(Part("Chart").position,actor.HandLPropPivot.position)<.019f,prefix+" map grip");
                                            Look("map",new Vector3(-2.053f,1.131f,.392f),new Vector3(-.538f,.71f,.221f),75);
                                            map=true;
                                        }
                                    }else{
                                        if(!pen && Part("Quill").gameObject.activeSelf && Part("Script").localScale.x>.59f){
                                            Require(Vector3.Distance(Part("Quill").position,actor.HandRPropPivot.position)<.019f && Mathf.Abs(Part("Quill").TransformPoint(Vector3.forward).y-b.transform.position.y-1.164f)<.018f,prefix+" pen");
                                            Look("write",new Vector3(-.751f,1.122f,.67f),new Vector3(.647f,.685f,.074f),81);
                                            pen=true;
                                        }
                                        if(!bottle && Mathf.Abs(Mathf.Repeat(actor.WorkMotionDriver.CurrentWorkPhase,2.6f)-1.357f)<.16f && Part("Clamp").gameObject.activeSelf && Vector3.Distance(Part("Clamp").position,actor.HandRPropPivot.position)<.019f){
                                            Require(Vector3.Distance(Part("Flask").position,Part("Clamp").TransformPoint(new Vector3(.226f,.104f,.137f)))<.018f,prefix+" vial");
                                            Look("sample",new Vector3(-.599f,1.042f,.311f),new Vector3(.492f,.426f,.299f),81);
                                            bottle=true;
                                        }
                                        if(!idea && Part("Discovery").gameObject.activeSelf){
                                            Look("discover",new Vector3(-.782f,1.507f,.248f),new Vector3(-1.596f,.164f,.027f),76);
                                            idea=true;
                                        }
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0) return;
                                    Frame(name,new Vector3(-1.351f,1.265f,-1.563f),new Vector3(-1,2,-9),1.649f);
                                };
                                Physics.SyncTransforms();
                                string result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(job==0?watch && map:pen && bottle && idea,prefix+" job="+job+" "+watch+map+pen+bottle+idea);
                                (job==0?log:counter).WriteLine(prefix+"PASS "+(job==0?"focus, chart":"notes, flask, discovery")+", "+result);
                            } finally{
                                b.ReleaseWorkStation(reserve);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    if(canteen){
                        Frame("front",new Vector3(0,1.65f,0),new Vector3(-4,7,-13),4.744f);
                        Frame("back",new Vector3(0,1.591f,0),new Vector3(5,6,12),4.773f);
                        Frame("inside",new Vector3(.14f,1.29f,1.789f),new Vector3(-.19f,4,-10),1.857f,true);
                        v.SetInspectCutaway(true);
                        v.SnapCutawayImmediate();
                        cam.orthographic=false;
                        cam.fieldOfView=82;
                        cam.nearClipPlane=.035f;
                        StudyFrame(b,actors,cam,folder,prefix,"eye",new Vector3(.157f,1.282f,2.191f),new Vector3(0,.21f,-1.854f),1.47f);
                        v.SetInspectCutaway(false);
                        v.SnapCutawayImmediate();
                        var chef=b.GetComponentInChildren<CanteenChef>(true);
                        Require(chef && b.GetComponentsInChildren<CanteenChef>(true).Length==1,prefix+" kitchen");
                        Transform Find(string label)=>chef.transform.Find(label);
                        void ChefClose(string label,Vector3 at,Vector3 offset,float fov){
                            v.SetInspectCutaway(true);
                            v.SnapCutawayImmediate();
                            cam.orthographic=false;
                            cam.nearClipPlane=.025f;
                            cam.fieldOfView=fov;
                            StudyFrame(b,actors,cam,folder,prefix,label,at,offset,1);
                            v.SetInspectCutaway(false);
                            v.SnapCutawayImmediate();
                        }
                        for(int job=0;job<2;job++){
                            var reserve=new object();
                            if(job==1) Require(b.TryReserveWorkStation(reserve,out var slot) && slot.SlotIndex==0,prefix+" reservation");
                            int cycles=0;
                            bool high=false,taste=false,serve=false;
                            try{
                                studyMotion=tick=>{
                                    chef.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" assignment");
                                    if(job==0){
                                        if(Find("Spice").gameObject.activeSelf){
                                            var actor=ctx.workerA.VisualFacade;
                                            Require(Vector3.Distance(Find("Handle").position,actor.HandLPropPivot.position)<.018f && Vector3.Distance(Find("Spice").position,actor.HandRPropPivot.position)<.018f,prefix+" chef grip");
                                            float height=Find("Food").localPosition.y-Find("Wok").localPosition.y;
                                            if(!high && height>.398f){
                                                if(cycles==0) ChefClose("toss",new Vector3(-1.071f,1.081f,1.414f),new Vector3(1.336f,.869f,.064f),61);
                                                high=true;
                                            }
                                            if(high && height<.192f){
                                                if(cycles==0) ChefClose("catch",new Vector3(-1.061f,1.071f,1.442f),new Vector3(-.421f,1.265f,.013f),70);
                                                high=false;
                                                cycles++;
                                            }
                                        }
                                        if(!taste && Find("Taste").gameObject.activeSelf && Mathf.Abs(Mathf.Repeat(ctx.workerA.VisualFacade.WorkMotionDriver.CurrentWorkPhase,3)-2.01f)<.094f){
                                            Require(Vector3.Distance(Find("Taste").position,ctx.workerA.VisualFacade.HandRPropPivot.position)<.018f && Vector3.Distance(Find("Taste").TransformPoint(Vector3.forward*.351f),b.transform.TransformPoint(new Vector3(-.92f,1.054f,1.329f)))<.113f,prefix+" spoon");
                                            ChefClose("taste",new Vector3(-.922f,1.055f,1.126f),new Vector3(.881f,.471f,.463f),68);
                                            taste=true;
                                        }
                                    }else if(!serve && Find("Order").localScale.y>.94f && Find("Bento").localPosition.z<1.69f){
                                        ChefClose("serve",new Vector3(1.137f,1.118f,1.469f),new Vector3(-1.017f,1.239f,.68f),56);
                                        serve=true;
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0) return;
                                    Frame(name,new Vector3(.079f,1.021f,-.161f),new Vector3(-1,2,-9),1.641f);
                                };
                                Physics.SyncTransforms();
                                string result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(job==0?cycles>=2 && taste:serve,prefix+" job="+job+" toss="+cycles+" taste="+taste+" serve="+serve);
                                (job==0?log:counter).WriteLine(prefix+"PASS "+(job==0?"toss and catch="+cycles+", tasting":"meal tray and ticket")+", "+result);
                            } finally{
                                b.ReleaseWorkStation(reserve);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    if(artisan){
                        Frame("front",new Vector3(0,1.594f,0),new Vector3(-5,7,-13),4.217f);
                        Frame("back",new Vector3(0,1.732f,0),new Vector3(5,6,12),4.327f);
                        Frame("inside",new Vector3(-1.488f,1.568f,1.971f),new Vector3(-.5f,3,-9),1.615f,true);
                        v.SetInspectCutaway(true);
                        v.SnapCutawayImmediate();
                        cam.orthographic=false;
                        cam.fieldOfView=81;
                        cam.nearClipPlane=.036f;
                        StudyFrame(b,actors,cam,folder,prefix,"eye",new Vector3(-1.626f,1.529f,2.035f),new Vector3(0,.188f,-1.437f),1.35f);
                        v.SetInspectCutaway(false);
                        v.SnapCutawayImmediate();
                        var tools=b.GetComponentInChildren<ArtisanTools>(true);
                        Require(tools && b.GetComponentsInChildren<ArtisanTools>(true).Length==1,prefix+" atelier");
                        for(int job=0;job<2;job++){
                            object reserve=new object();
                            if(job==1) Require(b.TryReserveWorkStation(reserve,out var slot) && slot.SlotIndex==0,prefix+" reservation");
                            var handle=tools.transform.Find("Hammer"+job);
                            var pad=tools.transform.Find("Cloth"+job);
                            var piece=tools.transform.Find("Piece"+job);
                            bool tap=false,buffed=false,inspect=false;
                            int strokes=0;
                            bool high=false;
                            try{
                                studyMotion=tick=>{
                                    tools.Step();
                                    Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" bench");
                                    if(handle.gameObject.activeSelf){
                                        var head=handle.TransformPoint(Vector3.forward);
                                        Require(Vector3.Distance(handle.position,ctx.workerA.VisualFacade.HandRPropPivot.position)<.02f,prefix+" grip");
                                        float y=head.y-piece.position.y;
                                        if(y>.385f) high=true;
                                        if(high && y<.257f){strokes++;high=false;}
                                        if(!tap && high){
                                            Frame(job==0?"hammer":"bench",new Vector3(job==0?-2.044f:-.79f,1.421f,1.52f),new Vector3(job==0?5:-5,4,-7),1.172f,true);
                                            tap=true;
                                        }
                                    }
                                    if(!buffed && pad.gameObject.activeSelf){
                                        Frame(job==0?"polish":"finish",new Vector3(job==0?-1.976f:-.734f,1.398f,1.677f),new Vector3(job==0?5:-5,6,-7),1.013f,true);
                                        buffed=true;
                                    }
                                    if(!inspect && piece.localPosition.z<1.603f){
                                        if(job==0) Frame("inspect",new Vector3(-2.061f,1.423f,1.519f),new Vector3(6,4,-2),1.009f,true);
                                        inspect=true;
                                    }
                                };
                                bakeryFrame=name=>{
                                    if(name=="work" || name=="lift" || job!=0) return;
                                    Frame(name,new Vector3(-1.55f,1.366f,.411f),new Vector3(-2,2,-9),1.502f);
                                };
                                Physics.SyncTransforms();
                                string result=DoorFlowCheckHealthyFullFlow(ctx);
                                Require(tap && buffed && inspect && strokes>=2,prefix+" motion "+job+" "+strokes+" "+tap+" "+buffed+" "+inspect);
                                (job==0?log:counter).WriteLine(prefix+"PASS bench "+job+" strikes="+strokes+" polish, inspect, "+result);
                            } finally{
                                b.ReleaseWorkStation(reserve);
                                DoorFlowCleanupCheck(ctx);
                                ctx.workerA.gameObject.SetActive(false);
                            }
                        }
                        continue;
                    }
                    Frame("front",new Vector3(0,1.735f,0),new Vector3(-4,5,-12),3.532f);
                    Frame("back",new Vector3(0,1.73f,0),new Vector3(5,5,11),3.615f);
                    Frame("inside",new Vector3(0,1.383f,.894f),new Vector3(1,3,-10),1.642f,true);
                    v.SetInspectCutaway(true);
                    v.SnapCutawayImmediate();
                    cam.orthographic=false;
                    cam.fieldOfView=75;
                    cam.nearClipPlane=.04f;
                    StudyFrame(b,actors,cam,folder,prefix,"eye",new Vector3(0,1.437f,.899f),new Vector3(0,.167f,-2.196f),1.7f);
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    var service=b.GetComponentInChildren<TeaService>(true);
                    Require(service && b.GetComponentsInChildren<TeaService>(true).Length==1,prefix+" bar missing");
                    for(int job=0;job<3;job++){
                        var held=new object[job];
                        for(int i=0;i<job;i++){
                            held[i]=new object();
                            Require(b.TryReserveWorkStation(held[i],out var slot) && slot.SlotIndex==i,prefix+" reserve");
                        }
                        bool moved=false,served=false;
                        try{
                            var prop=service.transform.Find(job==1?"Ticket":job==0?"Shake0":"Shake1");
                            studyMotion=tick=>{
                                service.Step();
                                Require(ctx.workerA.ActiveWorkStationSlot.SlotIndex==job,prefix+" station "+job);
                                if(job==1){
                                    if(!moved && prop.localScale.y>.78f){
                                        Frame("counter",new Vector3(.764f,1.292f,.474f),new Vector3(-5,4,-9),1.248f,true);
                                        moved=true;
                                    }
                                    if(moved && prop.localScale.y<.25f) served=true;
                                } else {
                                    if(!moved && prop.localPosition.z<.364f && prop.localPosition.y<1.119f){
                                        Frame(job==0?"shake":"second",new Vector3(job==0?-.664f:0,1.292f,.474f),new Vector3(8,5,-4),1.23f,true);
                                        moved=true;
                                    }
                                    if(!served && moved && prop.localPosition.z>.784f){
                                        if(job==0) Frame("serve",new Vector3(-.556f,1.316f,.429f),new Vector3(6,5,-4),1.154f,true);
                                        served=true;
                                    }
                                }
                            };
                            bakeryFrame=name=>{
                                if(name=="work" || name=="lift" || job!=0) return;
Frame(name,new Vector3(0,1.223f,-1.566f),new Vector3(-3,2,-8),1.425f);
                            };
                            Physics.SyncTransforms();
                            string result=DoorFlowCheckHealthyFullFlow(ctx);
                            Require(moved && served,prefix+" motion "+job+" "+moved+" "+served);
                            (job==0?log:job==1?counter:second).WriteLine(prefix+"PASS slot="+job+" workTicks=102/30Hz "+result);
                        }
                        finally{
                            foreach(var reserve in held) b.ReleaseWorkStation(reserve);
                            DoorFlowCleanupCheck(ctx);
                            ctx.workerA.gameObject.SetActive(false);
                        }
                    }
                }
                VerifyShopPlacement(town.GridBuilding,folder,id,sweets?"Bakery":stageName);
                Debug.Log(stageName+" study passed");
            }
            finally{
                studyMotion=null;
                bakeryFrame=null;
                UnityEngine.Random.state=randomState;
                if(previous.Any(s=>s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            }
        }
    }
}

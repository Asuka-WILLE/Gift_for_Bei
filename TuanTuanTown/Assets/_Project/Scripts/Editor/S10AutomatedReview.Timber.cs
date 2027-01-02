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
        [MenuItem("TuanTuanTown/Studies/Timber")]
        public static void ReviewTimber()=>ReviewOpenShop(false);
        [MenuItem("TuanTuanTown/Studies/Convenience store")]
        public static void ReviewGrocer()=>ReviewOpenShop(true);
        [MenuItem("TuanTuanTown/Studies/Stone quarry")]
        public static void ReviewQuarry()=>ReviewOpenShop(false,true);
        [MenuItem("TuanTuanTown/Studies/Materials")]
        public static void ReviewPineMill()=>ReviewOpenShop(false,materials:true,cargo:"PineMill");
        public static void ReviewMaterials()=>ReviewOpenShop(false,false,true);
        [MenuItem("TuanTuanTown/Studies/Kiln")]
        public static void ReviewKiln()=>ReviewOpenShop(false,false,false,true);
        [MenuItem("TuanTuanTown/Studies/Plaza")]
        public static void ReviewPlaza()=>ReviewOpenShop(false,plaza:true);
        [MenuItem("TuanTuanTown/Studies/Depot")]
        public static void ReviewDepot()=>ReviewOpenShop(false,depot:true);
        public static void ReviewCargoHall()=>ReviewOpenShop(false,depot:true,cargo:"CargoHall");
        public static void ReviewTeaHoney(){ReviewTeaVault();ReviewHoneyBarn();}
        public static void ReviewSkyTea(){ReviewSkyDepot();ReviewTeaVault();}
        public static void ReviewAirGlass(){ReviewGlassVault();ReviewSkyDepot();}
        public static void ReviewPorts(){ReviewShellPort();ReviewAirGlass();ReviewTeaHoney();}
        public static void ReviewShellMusic(){ReviewMusicBox();ReviewShellPort();}
        public static void ReviewFreight(){ReviewCargoHall();ReviewGrainTwins();}
        public static void ReviewHoneyBarn()=>ReviewOpenShop(false,depot:true,cargo:"HoneyBarn");
        public static void ReviewTeaVault()=>ReviewOpenShop(false,depot:true,cargo:"TeaVault");
        public static void ReviewSkyDepot()=>ReviewOpenShop(false,depot:true,cargo:"SkyDepot");
        public static void ReviewGlassVault()=>ReviewOpenShop(false,depot:true,cargo:"GlassVault");
        public static void ReviewShellPort()=>ReviewOpenShop(false,depot:true,cargo:"ShellPort");
        public static void ReviewMusicBox()=>ReviewOpenShop(false,depot:true,cargo:"MusicBox");
        public static void ReviewGrainTwins()=>ReviewOpenShop(false,depot:true,cargo:"GrainTwins");
        static void ReviewOpenShop(bool store,bool quarry=false,bool materials=false,bool kiln=false,bool plaza=false,bool depot=false,string cargo=null)
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/"+(cargo!=null?cargo:depot?"Depot":plaza?"Plaza":kiln?"Kiln":materials?"Materials":quarry?"Quarry":store?"Grocer":"Timber")));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Timber-"+Guid.NewGuid());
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
                string id=cargo!=null?"B_"+cargo:depot?"B_TuanziWarehouse":plaza?"B_TownPlaza":kiln?"B_GlazeKiln":materials?"B_MaterialWorkshop":quarry?"B_StoneQuarry":store?"B_ConvenienceStore":"B_LumberCamp";
                int jobs=depot || plaza || store || materials || kiln?2:3;
                int Units(PlacedBuildingInstance building)=>depot?building.GetComponentsInChildren<LoadingDock>().Length:plaza?building.GetComponentsInChildren<PlazaChime>().Length:kiln?building.GetComponentsInChildren<GlazeStudio>().Length:materials?building.GetComponentsInChildren<BuildingSupplies>().Length:quarry?building.GetComponentsInChildren<QuarryShift>().Length:store?building.GetComponentsInChildren<StockKeeper>().Length:building.GetComponentsInChildren<TimberBench>().Length;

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
                void Frame(string name,Vector3 at,Vector3 delta,float size){
                    float near=cam.nearClipPlane;
                    if(cargo=="PineMill" && (name=="press" || name=="cut" || name=="mold" || name=="feed"))
                        cam.nearClipPlane=delta.magnitude-.788f;
                    StudyFrame(b,workers,cam,folder,prefix,name,at,delta,size);
                    cam.nearClipPlane=near;
                }
                using var checks=new StreamWriter(Path.Combine(folder,"Checks.txt")){AutoFlush=true};
                string[] styles=cargo!=null?new[]{"A","B","C","D"}:depot?new[]{"Box","Barrel","Ice","Mail"}:plaza?new[]{"Berry","Chime","Pool","Blossom"}:kiln?new[]{"Bowl","Vessel","Cup","Petal"}:materials?new[]{"Clay","Wood","Pane","Pipe"}:quarry?new[]{"Geode","Lift","Wash","Rail"}:store?new[]{"Garden","Toy","Pier","Paper"}:new[]{"Pine","Wheel","Trunk","Cable"};
                const float dt=1f/30;
                bool Arrived(TuanziAIController t)=>t.IsInsideBuildingInterior || t.IsAtOutdoorStation;
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++)
                {
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    var dock=b.GetComponentInChildren<LoadingDock>();
                    var chime=b.GetComponentInChildren<PlazaChime>();
                    var studio=b.GetComponentInChildren<GlazeStudio>();
                    var machineRoot=b.GetComponentInChildren<BuildingSupplies>();
                    var bench=b.GetComponentInChildren<TimberBench>();
                    if(quarry) SingleStage(b,"StoneQuarry");
                    var cut=b.GetComponentInChildren<QuarryShift>();
                    var keeper=b.GetComponentInChildren<StockKeeper>();
                    Require(Units(b)==1,prefix+" work units");
                    var v=b.InteriorView;
                    v.SetInspectCutaway(false);
                    v.SnapCutawayImmediate();
                    Frame("front",new Vector3(0,1.43f,0),new Vector3(-4,6,-12),cargo!=null?4.798f:depot?4.222f:plaza?5.166f:3.81f);
                    Frame("back",new Vector3(0,1.29f,0),new Vector3(5,6,11),cargo!=null?4.81f:depot?4.273f:plaza?5.249f:3.93f);
                    cam.orthographic=false;
                    cam.fieldOfView=68;
                    cam.nearClipPlane=.045f;
                    if(depot){v.SetInspectCutaway(true);v.SnapCutawayImmediate();cam.fieldOfView=78;}
                    Frame("eye",depot?new Vector3(0,1.221f,2.217f):plaza?new Vector3(0,1.379f,-1.894f):new Vector3(0,1.07f,1.469f),new Vector3(0,.328f,-2.09f),1.4f);
                    cam.orthographic=true;
                    v.SetInspectCutaway(true);
                    v.SnapCutawayImmediate();
                    if(depot){
                        Require(b.transform.Find("Pack4InteriorRoot/Stage_Warehouse/Stores(Clone)"),prefix+" inventory");
                        cam.nearClipPlane=cargo=="TeaVault"?10.011f:9.51f;
                        Frame("inside",new Vector3(0,1.063f,1.627f),new Vector3(0,4,-10),1.788f);
                        cam.nearClipPlane=.045f;
                        v.SetInspectCutaway(false);
                        v.SnapCutawayImmediate();
                    }else if(plaza) Frame("inside",new Vector3(0,1.689f,.832f),new Vector3(-5,5,-8),3.62f);
                    else if(quarry) Frame("detail",new Vector3(0,1.73f,1.62f),new Vector3(1,4,-10),2.596f);
                    else Frame("inside",new Vector3(0,1.084f,1.175f),new Vector3(.5f,2,-10),1.692f);
                    for(int i=0;i<jobs;i++){
                        var w=workers[i];
                        w.gameObject.SetActive(true);
                        w.EnsureInitialized();
                        w.ForceExitInteriorImmediate(true);
                        town.Workforce.UnassignWorker(w,null,"Timber test");
                        DoorFlowTopUpNeeds(w);
                        var entry=b.EntranceWorldPosition+b.transform.right*(i-1)*.39f;
                        entry.y=0;
                        if(materials || kiln || plaza || depot){
                            var method=typeof(TuanziAIController).GetMethod("GetWorkApproachDestination",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                            entry=(Vector3)method.Invoke(w,new object[]{b});
                            Require(Vector3.Distance(entry,b.EntranceWorldPosition)<2.6f,prefix+" approach "+b.transform.InverseTransformPoint(entry));
                        }
                        if(w.Agent && w.Agent.enabled && w.Agent.isOnNavMesh) w.Agent.Warp(entry);
                        w.transform.position=entry;
                        w.transform.rotation=b.transform.rotation;
                        town.Workforce.AssignWorkerToBuilding(w,b,announceBubble:false);
                        bool entered=false;
                        for(int tick=0;tick<340 && !Arrived(w);tick++){
                            w.StepSimulation(dt);
                            Physics.SyncTransforms();
                            if(depot) dock.Step(); else if(plaza) chime.Step(); else if(kiln) studio.Step(); else if(materials) machineRoot.Step(); else if(store) keeper.Step(dt); else if(quarry) cut.Step(dt); else bench.Step(dt);
                            var p=b.transform.InverseTransformPoint(w.transform.position);
                            if(i==0 && !entered && p.z>(depot?-2.968f:plaza?-3.814f:-1.53f)){
                                entered=true;
                                Frame("entry",new Vector3(0,.893f,depot?-1.797f:plaza?-2.753f:-.21f),new Vector3(4,7,-8),2.715f);
                            }
                        }
                        Require(Arrived(w) && w.IsInsideBuildingInterior==(!depot && !plaza && !kiln && !materials && !quarry && i<2) && w.ActiveWorkStationSlot.SlotIndex==i,prefix+" job "+i+" "+w.CurrentState+" "+DoorFlowPhase(w)+" "+b.transform.InverseTransformPoint(w.transform.position));
                        Require(Vector3.Distance(w.transform.position,w.ActiveWorkStationSlot.WorldPosition)<.021f,prefix+" stance");
                        if(i==0) Require(entered,prefix+" entry");
                    }
                    if(depot){
                        bool[] up=new bool[2],booked=new bool[2],shipped=new bool[2],operated=new bool[2];
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(w.IsAtOutdoorStation && w.IsActivelyWorking && w.ActiveWorkStationKind==WorkStationKind.WarehouseCrates,prefix+" dock");
                            }
                            dock.Step();
                            for(int i=0;i<2;i++){
                                var loadItem=dock.transform.Find("Parcel"+i);
                                var record=dock.transform.Find("Ledger"+i);
                                var pallet=dock.transform.Find("Skid"+i);
                                var at=new Vector3(i==0?1.867f:-1.937f,.904f,i==0?-1.441f:-1.941f);
                                Require(Vector3.Distance(loadItem.position,pallet.position)<.02f,prefix+" skid");
                                if(!up[i] && loadItem.localPosition.y>.858f){
                                    Require(Vector3.Distance(dock.transform.Find("Arm"+i).position,workers[i].VisualFacade.HandRPropPivot.position)<.016f,prefix+" hoist");
                                    Frame(i==0?"right":"left",at,new Vector3(i==0?-4:4,4,-6),1.279f);
                                    up[i]=true;
                                }
                                if(up[i] && record.gameObject.activeSelf && !booked[i]){
                                    Require(Vector3.Distance(record.position,workers[i].VisualFacade.HandLPropPivot.position)<.016f,prefix+" ledger");
                                    if(cargo!=null) Require(dock.transform.Find("Gauge"+i).localRotation!=Quaternion.identity,prefix+" instrument");
                                    Frame(i==0?"count":"log",at,new Vector3(i==0?-4:4,5,-1),1.151f);
                                    booked[i]=true;
                                }
                                if(cargo=="TeaVault" && operated[i] && !shipped[i])
                                    Require(Vector3.Distance(dock.transform.Find("Stream"+i).localPosition,loadItem.localPosition+Vector3.up*.331f)<.003f,prefix+" lid remains seated");
                                if(cargo!=null && !operated[i] && booked[i]){
                                    var tool=dock.transform.Find("Gauge"+i);
                                    var stream=dock.transform.Find("Stream"+i);
                                    bool reached=cargo=="MusicBox"?stream && Quaternion.Angle(Quaternion.identity,stream.localRotation)>151:
                                        cargo=="ShellPort"?stream && stream.up.y>.997f:
                                        cargo=="GlassVault"?stream.gameObject.activeSelf && Vector3.Distance(stream.localPosition,loadItem.localPosition+Vector3.up*.139f)<.002f && Quaternion.Angle(stream.localRotation,Quaternion.identity)>179:
                                        cargo=="SkyDepot"?stream.gameObject.activeSelf && loadItem.localPosition.y>1.271f && Vector3.Distance(stream.localPosition,loadItem.localPosition)<.002f:
                                        cargo=="CargoHall"?
                                        Vector3.Distance(tool.localPosition,loadItem.localPosition+Vector3.up*.379f)<.006f:
                                        stream && stream.gameObject.activeSelf && (cargo!="TeaVault" || Vector3.Distance(stream.localPosition,loadItem.localPosition+Vector3.up*.331f)<.002f);
                                    if(reached){
                                        operated[i]=true;
                                        if(i==0) Frame("detail",loadItem.localPosition+Vector3.up*(cargo=="SkyDepot"?.789f:.36f),new Vector3(-3,1,-8),cargo=="SkyDepot"?.953f:.634f);
                                    }
                                }
                                if(booked[i] && pallet.localPosition.z>(i==0?-.487f:-.804f))shipped[i]=true;
                            }
                            if(tick==57) Frame("work",new Vector3(0,.792f,-1.427f),new Vector3(-1,8,-9),2.548f);
                        }
                        if(cargo!=null)Require(operated.All(x=>x),prefix+" equipment cycle");
                        Require(shipped.All(x=>x),prefix+" delivery "+string.Join(",",up)+string.Join(",",booked));
                    }
                    else if(plaza){
                        Require(!b.transform.Find("Pack4InteriorRoot/Stage_TownPlaza").GetComponentInChildren<Renderer>(true),prefix+" legacy plaza");
                        var bell=chime.transform.Find("Bell");
                        var flag=chime.transform.Find("Banner0");
                        bool right=false,left=false,waved=false;
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(w.IsAtOutdoorStation && w.IsActivelyWorking && w.ActiveWorkStationKind==WorkStationKind.PlazaBell,prefix+" host");
                            }
                            chime.Step();
                            Require(Vector3.Distance(chime.transform.Find("Pull").position,workers[0].VisualFacade.HandRPropPivot.position)<.018f && Vector3.Distance(flag.position,workers[1].VisualFacade.HandRPropPivot.position)<.018f,prefix+" plaza grips");
                            if(!left && bell.localEulerAngles.z>17 && bell.localEulerAngles.z<30){
                                Frame("bell",new Vector3(0,1.253f,-2.336f),new Vector3(6,3,-4),1.431f);
                                left=true;
                            }
                            if(!right && bell.localEulerAngles.z>330 && bell.localEulerAngles.z<343){
                                Frame("chime",new Vector3(0,1.227f,-2.511f),new Vector3(7,2,2),1.316f);
                                right=true;
                            }
                            if(!waved && flag.localEulerAngles.z>48){
                                Frame("wave",new Vector3(-1.338f,1.079f,-2.727f),new Vector3(-4,3,-7),1.292f);
                                waved=true;
                            }
                            if(tick==44) Frame("work",new Vector3(0,1.327f,-2.479f),new Vector3(-1,4,-9),1.932f);
                        }
                        Require(left && right && waved,prefix+" chime cycle");
                    }
                    else if(kiln){
                        void GlazeFrame(string label,Vector3 at,Vector3 offset,float fov){
                            cam.orthographic=false;
                            cam.fieldOfView=fov;
                            cam.nearClipPlane=.033f;
                            Frame(label,at,offset,1);
                            cam.orthographic=true;
                        }
                        var clay=studio.transform.Find("Clay");
                        var jar=studio.transform.Find("Ware");
                        var coat=studio.transform.Find("Glaze");
                        bool squat=false,tall=false,dipped=false,fired=false;
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(w.IsAtOutdoorStation && w.IsActivelyWorking && w.ActiveWorkStationKind==WorkStationKind.CraftBench,prefix+" potter");
                            }
                            studio.Step();
                            for(int i=0;i<2;i++){
                                var tool=studio.transform.Find(i==0?"Rib":"Tongs");
                                Require(tool.gameObject.activeSelf && Vector3.Distance(tool.position,workers[i].VisualFacade.HandRPropPivot.position)<.02f,prefix+" grip "+i);
                            }
                            if(!squat && clay.localScale.y<.481f){
                                GlazeFrame("start",new Vector3(-.727f,.991f,.338f),new Vector3(.887f,.81f,-.349f),74);
                                squat=true;
                            }
                            if(!tall && squat && clay.localScale.y>.971f){
                                GlazeFrame("pull",new Vector3(-.711f,1.107f,.326f),new Vector3(-.797f,.585f,.108f),74);
                                tall=true;
                            }
                            if(!dipped && jar.localPosition.y<.715f){
                                GlazeFrame("dip",new Vector3(.532f,1.029f,.347f),new Vector3(-.545f,1.157f,.109f),74);
                                dipped=true;
                            }
                            if(!fired && dipped && jar.localPosition.y>1.087f && coat.gameObject.activeSelf){
                                GlazeFrame("glaze",new Vector3(.538f,1.09f,.342f),new Vector3(-.516f,.837f,.296f),74);
                                fired=true;
                            }
                            if(tick==55) Frame("work",new Vector3(0,1.162f,.467f),new Vector3(1,3,-9),1.669f);
                        }
                        Require(tall && fired,prefix+" form and glaze");
                    }
                    else if(materials){
                        var press=machineRoot.transform.Find("Ram");
                        var cutter=machineRoot.transform.Find("Cutter");
                        var lever=machineRoot.transform.Find("Lever");
                        var output=machineRoot.transform.Find("Blank");
                        var stock=machineRoot.transform.Find("Stock");
                        bool compressed=false,cutting=false,stack=false,fed=false;
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(w.IsAtOutdoorStation && w.IsActivelyWorking && w.ActiveWorkStationKind==WorkStationKind.CraftBench,prefix+" operator");
                            }
                            machineRoot.Step();
                            Require(Vector3.Distance(lever.position,workers[0].VisualFacade.HandRPropPivot.position)<.018f,prefix+" control");
                            if(!compressed && press.localPosition.y<1.152f && output.localScale.y<.847f){
                                if(cargo=="PineMill")Frame("press",new Vector3(-.736f,1.181f,.627f),new Vector3(-4,.81f,-1),.864f);
                                else Frame("press",new Vector3(-.741f,.982f,.402f),new Vector3(5,3,-4),1.167f);
                                compressed=true;
                            }
                            if(!cutting && cutter.localPosition.y<1.158f){
                                    if(cargo=="PineMill")Require(machineRoot.transform.Find("Shavings").gameObject.activeSelf,prefix+" sawdust");
                                if(cargo=="PineMill")Frame("cut",new Vector3(.534f,1.241f,.654f),new Vector3(4,.974f,-1),.912f);
                                else Frame("cut",new Vector3(.52f,1.058f,.397f),new Vector3(-6,3,-4),1.159f);
                                cutting=true;
                            }
                            if(!stack && output.localPosition.z>.991f && compressed){
                                if(cargo=="PineMill")Frame("mold",new Vector3(-.72f,1,.933f),new Vector3(-3,1.457f,.611f),.923f);
                                else Frame("mold",new Vector3(-.719f,1.108f,.971f),new Vector3(3,5,-4),1.062f);
                                stack=true;
                            }
                            if(!fed && stock.localPosition.z>1.124f && cutting){
                                if(cargo=="PineMill")Frame("feed",new Vector3(.528f,1.067f,1.041f),new Vector3(3,1.452f,.623f),.917f);
                                else Frame("feed",new Vector3(.533f,1.023f,1.057f),new Vector3(-4,5,-4),1.061f);
                                fed=true;
                            }
                            if(tick==57) Frame("work",new Vector3(0,.943f,.468f),new Vector3(-2,3,-9),1.757f);
                        }
                        Require(compressed && cutting && stack && fed,prefix+" operation "+compressed+cutting+stack+fed);
                    }
                    else if(quarry){
                        bool[] lift=new bool[2],contact=new bool[2],shard=new bool[2];
                        Transform machine=cut.transform.Find("Machine"),box=cut.transform.Find("OreBox");
                        Vector3 startMachine=machine.localPosition;
                        bool lifted=false,delivered=false,moved=false;
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(w.IsAtOutdoorStation && w.IsActivelyWorking,prefix+" mining stopped");
                            }
                            cut.Step(dt);
                            if(Vector3.Distance(startMachine,machine.localPosition)>.064f) moved=true;
                            if(style==3) Require(machine.localPosition.z+.456f<1.74f && Mathf.Abs(machine.localPosition.x)<2.036f,prefix+" track");
                            for(int i=0;i<2;i++){
                                Require(workers[i].ActiveWorkStationKind==WorkStationKind.QuarryOreVein,prefix+" wrong vein");
                                var pick=cut.transform.Find("Pick"+i);
                                var point=b.transform.InverseTransformPoint(pick.TransformPoint(Vector3.forward));
                                var ore=cut.transform.Find("Shard"+i);
                                Require(Vector3.Distance(pick.position,workers[i].VisualFacade.HandRPropPivot.position)<.015f,prefix+" pick grip");
                                if(!lift[i] && point.y>1.276f){
                                    lift[i]=true;
                                    if(i==0) Frame("wind",new Vector3(-1.46f,.942f,-.146f),new Vector3(6,3,-3),1.122f);
                                }
                                if(lift[i] && Vector3.Distance(point,ore.localPosition)<.031f){
                                    if(!contact[i] && i==1) Frame("strike",new Vector3(.838f,.794f,-.846f),new Vector3(6,4,-3),1.182f);
                                    contact[i]=true;
                                }
                                if(contact[i] && ore.localScale.y>1.216f) shard[i]=true;
                            }
                            var lantern=box.localPosition-new Vector3(-2.12f,.18f,-1.65f);
                            Require(Mathf.Abs(lantern.x)>.59f || Mathf.Abs(lantern.z)>.59f,prefix+" lamp collision");
                            if(!lifted && box.localPosition.y>.72f){
                                lifted=true;
                                Frame("crate",new Vector3(-1.797f,.816f,-1.588f),new Vector3(-5,4,-6),1.243f);
                            }
                            if(lifted && box.localPosition.z> -1.085f && box.localPosition.y<.238f) delivered=true;
                            if(tick==52) Frame("work",new Vector3(-.317f,.731f,-.798f),new Vector3(-4,7,-7),2.294f);
                        }
                        Require(shard.All(a=>a) && delivered && moved,prefix+" quarry "+string.Join(",",shard)+" "+delivered+" "+moved);
                    }
                    else if(store){
                        Vector3 fishStart=style==2?keeper.transform.Find("Swimmer0").localPosition:Vector3.zero;
                        cam.nearClipPlane=8.99f;
                        var stocked=new bool[2];var picked=new bool[2];var aligned=new bool[2];
                        for(int tick=0;tick<244;tick++){
                            foreach(var w in workers){
                                DoorFlowTopUpNeeds(w);
                                w.StepSimulation(dt);
                                Require(Arrived(w)&&w.IsActivelyWorking && w.ActiveWorkStationKind==WorkStationKind.ShopShelfSort,prefix+" shelf work");
                            }
                            keeper.Step(dt);
                            for(int i=0;i<2;i++){
                                var p=keeper.transform.Find("Stock"+i).localPosition;
                                var target=i==0?new Vector3(-.623f,1.103f,1.437f):new Vector3(1.259f,1.103f,.53f);
                                if(!picked[i] && p.y<.721f && (i==0?p.z<.831f:p.x<.872f)){
                                    picked[i]=true;
                                    Frame(i==0?"pick":"take",new Vector3(i==0?-.621f:.77f,.794f,.629f),new Vector3(i==0?4:-4,5,-8),1.234f);
                                }
                                if(!stocked[i] && picked[i] && Vector3.Distance(p,target)<.044f){
                                    stocked[i]=true;
                                    Frame(i==0?"rack":"side",new Vector3(i==0?-.598f:.846f,1.134f,.841f),new Vector3(i==0?4:-4,5,-8),1.364f);
                                }
                                if(stocked[i] && p.y<.551f) aligned[i]=true;
                            }
                            if(tick==55){
                                cam.orthographic=false;
                                cam.nearClipPlane=.04f;
                                cam.fieldOfView=72;
                                Frame("work",new Vector3(0,.968f,.912f),new Vector3(-.089f,.665f,-1.946f),2.123f);
                                cam.orthographic=true;
                                cam.nearClipPlane=8.99f;
                            }
                        }
                        if(style==2) Require(Vector3.Distance(keeper.transform.Find("Swimmer0").localPosition,fishStart)>.022f,prefix+" fish stalled");
                        cam.nearClipPlane=.045f;
                        Require(aligned.All(x=>x),prefix+" stocking "+string.Join(",",picked)+" / "+string.Join(",",stocked));
                    }
                    else{
                    Transform Tool(string name)=>bench.transform.Find(name);
                    var saw=Tool("Crosscut");var axe=Tool("Hatchet");var load=Tool("Dispatch");
                    bool drawn=false,pushed=false,raised=false,split=false,loaded=false,rest=false;
                    for(int tick=0;tick<244;tick++){
                        foreach(var w in workers){
                            DoorFlowTopUpNeeds(w);
                            w.StepSimulation(dt);
                            Require(Arrived(w)&&w.IsActivelyWorking,prefix+" interrupted "+w.CurrentState);
                        }
                        bench.Step(dt);
                        if(!drawn && saw.localPosition.z<1.05f){
                            cam.orthographic=false;
                            Frame("saw",new Vector3(-.68f,.914f,.73f),new Vector3(1.107f,.779f,.444f),1.099f);
                            cam.orthographic=true;
                            drawn=true;
                        }
                        if(saw.localPosition.z>1.31f) pushed=true;
                        if(!raised && axe.TransformPoint(Vector3.forward*.594f).y-b.transform.position.y>1.28f){
                            cam.orthographic=false;
                            Frame("axe",new Vector3(.867f,.99f,.718f),new Vector3(.114f,.872f,.801f),1.129f);
                            cam.orthographic=true;
                            raised=true;
                        }
                        Require(Vector3.Distance(axe.position,workers[1].VisualFacade.HandRPropPivot.position)<.015f,prefix+" axe grip");
                        Require(Vector3.Distance(Tool("SawGrip").position,workers[0].VisualFacade.HandRPropPivot.position)<.015f,prefix+" saw grip");
                        if(raised && Tool("SplitR").localPosition.x>1.06f) split=true;
                        if(!loaded && load.localPosition.y>.866f){
                            Frame("load",new Vector3(1.514f,.833f,-1.669f),new Vector3(5,3,-2),1.204f);
                            loaded=true;
                        }
                        if(loaded && load.localPosition.y<.18f) rest=true;
                        if(tick==63) Frame("work",new Vector3(0,.856f,-.314f),new Vector3(4,9,-6),3.13f);
                    }
                    Require(drawn&&pushed&&raised&&split&&loaded&&rest,prefix+$" saw={drawn}/{pushed} axe={raised}/{split} load={loaded}/{rest}");
                    }
                    foreach(var w in workers.Reverse()){
                        town.Workforce.UnassignWorker(w,null,"Timber departure");
                        for(int step=0;step<340 && w.IsInsideOrTransitioningInterior;step++) w.StepSimulation(dt);
                        Require(!w.IsInsideOrTransitioningInterior && !w.ActiveWorkStationSlot.IsValid,prefix+" exit");
                        w.gameObject.SetActive(false);
                    }
                    if(depot){
                        dock.Step();
                        if(cargo!=null)Require(dock.transform.Find("Gauge0").localRotation==Quaternion.identity,prefix+" gauge reset");
                        Require(!dock.transform.Find("Ledger0").gameObject.activeSelf && dock.transform.Find("Parcel1").localPosition.y<.3f,prefix+" dock reset");
                        checks.WriteLine(prefix+"PASS two loaders, 244 ticks, lift, ledger, dispatch, exit/reset");
                        continue;
                    }
                    if(plaza){
                        chime.Step();
                        Require(Quaternion.Angle(chime.transform.Find("Bell").localRotation,Quaternion.identity)<.1f,prefix+" bell reset");
                        checks.WriteLine(prefix+"PASS two attendants, 244 ticks, bell arc, flag, hand grips, exit/reset");
                        continue;
                    }
                    if(kiln){
                        studio.Step();
                        Require(!studio.transform.Find("Rib").gameObject.activeSelf && !studio.transform.Find("Tongs").gameObject.activeSelf,prefix+" tools reset");
                        checks.WriteLine(prefix+"PASS pottery and glaze, entry, 244 ticks, grips, shaping, dipping, lifting, exit/reset");
                        continue;
                    }
                    if(materials){
                        machineRoot.Step();
                        if(cargo=="PineMill")Require(!machineRoot.transform.Find("Shavings").gameObject.activeSelf,prefix+" chips reset");
                        Require(machineRoot.transform.Find("Ram").localPosition.y>1.511f && machineRoot.transform.Find("Stock").localPosition.z<.72f,prefix+" reset");
                        checks.WriteLine(prefix+"PASS two operators, entry, 244 ticks, lever grip, compression, blade and feed, exit/reset");
                        continue;
                    }
                    if(quarry){
                        cut.Step(dt);
                        Require(cut.transform.Find("OreBox").localPosition.y<.19f,prefix+" reset");
                        checks.WriteLine(prefix+"PASS two picks: grip, windup, contact, ore reveal; crate hoist and placement; machine, exit/reset");
                        continue;
                    }
                    if(store){
                        keeper.Step(dt);
                        Require(keeper.transform.Find("Stock0").localPosition.y<.51f && keeper.transform.Find("Stock1").localPosition.y<.51f,prefix+" stock reset");
                        checks.WriteLine(prefix+"PASS two stockers, entry, 244 ticks, both pickup and placement cycles, exit/reset");
                        continue;
                    }
                    bench.Step(dt);
                    Require(bench.transform.Find("Hatchet").localPosition.y<1.1f && bench.transform.Find("Dispatch").localPosition.y<.17f && bench.transform.Find("Crosscut").localPosition.z<1.19f,prefix+" idle");
                    checks.WriteLine(prefix+"PASS 2 indoor + 1 outdoor, entry, 244 ticks, saw strokes, axe lift/split, loading, exit/reset");
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(5*i),i,false,out var farm,out var reason),"Timber placement "+reason);
                    Require(grid.TrySetBuildingVariant(farm,i),"Timber variant");
                    for(int lv=2;lv<=4;lv++)
                    {
                        Require(grid.TryUpgradeBuilding(farm,lv,true),"Timber tier");
                        farm.CompleteImmediately(false);
                        Require(Units(farm)==1,"Duplicate machine");
                    }
                }
                string json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                var restored=grid.GetAllBuildings().Where(t=>t.BuildingId==id).OrderBy(t=>t.CurrentVariant).ToArray();
                Require(restored.Length==4,"Timber save count");
                using var placements=new StreamWriter(Path.Combine(folder,"Placement.txt"));
                for(int i=0;i<4;i++)
                {
                    var farm=restored[i];
                    Require(farm.CurrentVariant==i && farm.CurrentLevel==4 && farm.RotationSteps==i &&
                        Units(farm)==1,"Timber restore "+i);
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

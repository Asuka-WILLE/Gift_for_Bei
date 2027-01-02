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
        [MenuItem("TuanTuanTown/Studies/Exchange")]
        public static void ReviewMarketModels(){ReviewPineMill();ReviewExchange();}
        public static void ReviewExchange()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous=EditorSceneManager.GetSceneManagerSetup();
            var random=UnityEngine.Random.state;
            var folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ReviewCaptures/Exchange"));
            Directory.CreateDirectory(folder);
            var temp=Path.Combine(Path.GetTempPath(),"Exchange-"+Guid.NewGuid());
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
                string id="B_AcornExchange";
                int jobs=0;
                int Units(PlacedBuildingInstance building)=>building.GetComponentsInChildren<MeshFilter>().Count(r=>r.gameObject.name=="Station");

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
                string[] styles={"A","B","C","D"};
                var inv=town.Economy.Inventory;
                TownBuildingRegistry.Register(b);
                for(int style=0;style<4;style++)
                for(int level=1;level<=4;level++){
                    prefix=styles[style]+level+"_";
                    b.SetLevelAndVariant(level,style,false,null);
                    var belt=b.GetComponentInChildren<ExchangeBelt>();
                    Require(Units(b)==1 && belt,prefix+" station");
                    Frame("front",new Vector3(0,1.52f,0),new Vector3(-4,6,-12),4.212f);
                    Frame("back",new Vector3(0,1.447f,0),new Vector3(5,6,12),4.22f);
                    Frame("inside",new Vector3(0,1.262f,1.202f),new Vector3(0,2,-11),1.962f);
                    var gold=TownResourceType.Gold;
                    var brick=TownResourceType.Brick;
                    inv.Add(brick,10,"Review");
                    if(inv.GetAmount(gold)>100)inv.TrySpend(gold,inv.GetAmount(gold)-100,"Review");
                    int amount=inv.GetAmount(brick),balance=inv.GetAmount(gold);
                    Require(!town.Economy.Recycle(b,gold,1) && !town.Economy.Recycle(b,brick,amount+1) && !belt.Running,prefix+" invalid");
                    Require(town.Economy.Recycle(b,brick,5) && inv.GetAmount(brick)==amount-5 &&
                        inv.GetAmount(gold)==balance+9+level && belt.Running,prefix+" sale");
                    var item=belt.transform.Find("Goods_Brick");
                    var dial=belt.transform.Find("Needle");
                    var reward=belt.transform.Find("Reward");
                    for(int i=1;i<=65;i++){
                        belt.Step(1f/30);
                        if(i==13){
                            Require(item.gameObject.activeSelf && item.localPosition.x> -1.01f && item.localScale.x>.99f,prefix+" belt");
                            Frame("belt",new Vector3(-.689f,1.379f,-.46f),new Vector3(-1,1,-6),.948f);
                        }
                        if(i==36){
                            Require(Quaternion.Angle(dial.localRotation,Quaternion.identity)>74 && item.localScale.x<.01f,prefix+" indicator");
                            Frame("dial",new Vector3(.483f,1.691f,-.857f),new Vector3(0,1,-6),.681f);
                        }
                        if(i==51){
                            Require(reward.localScale.x>.99f && reward.localPosition.x>1.28f,prefix+" pay");
                            Frame("pay",new Vector3(1.103f,1.437f,-.556f),new Vector3(2,1,-7),.829f);
                        }
                    }
                    Require(!belt.Running && reward.localScale.x<.01f && dial.localRotation==Quaternion.identity,prefix+" reset");
                    Frame("reset",new Vector3(0,1.314f,-.5f),new Vector3(1,3,-8),1.739f);
                    checks.WriteLine(prefix+"PASS rejected invalid, sold 5 bricks for "+(9+level)+" gold, belt, dial, payout, reset");
                }
                grid.SetUnlockedZoneTier(grid.MaxTier);
                grid.ClearAll(false);
                var start=grid.Grid.UnlockedPrimaryRect.min+Vector2Int.one;
                for(int i=0;i<4;i++)
                {
                    Require(grid.TryPlaceBuilding(id,1,(i+1)%4,start+Vector2Int.right*(6*i),i,false,out var farm,out var reason),"Exchange placement "+reason);
                    Require(grid.TrySetBuildingVariant(farm,i),"Exchange variant");
                    for(int lv=2;lv<=4;lv++)
                    {
                        Require(grid.TryUpgradeBuilding(farm,lv,true),"Exchange tier");
                        farm.CompleteImmediately(false);
                        Require(Units(farm)==1,"Duplicate machine");
                    }
                }
                string json=grid.CaptureStateJson();
                grid.ValidateStateJson(json);
                grid.RestoreStateJson(json);
                var restored=grid.GetAllBuildings().Where(t=>t.BuildingId==id).OrderBy(t=>t.CurrentVariant).ToArray();
                Require(restored.Length==4,"Exchange save count");
                using var placements=new StreamWriter(Path.Combine(folder,"Placement.txt"));
                for(int i=0;i<4;i++)
                {
                    var farm=restored[i];
                    Require(farm.CurrentVariant==i && farm.CurrentLevel==4 && farm.RotationSteps==i &&
                        Units(farm)==1,"Exchange restore "+i);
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

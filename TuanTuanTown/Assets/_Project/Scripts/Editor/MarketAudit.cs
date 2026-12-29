using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TuanTuanTown.Core;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.EconomyProd;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Editor
{
    public static class MarketAudit
    {
        sealed class Worker : ITownWorkerInfo
        {
            public int WorkerId=>1;
            public string DisplayName=>"测试";
            public GameObject GameObject=>null;
            public string ProfessionId=>"";
            public string AIStateName=>"";
            public bool IsActivelyWorking=>true;
            public float WorkEfficiencyMultiplier=>1;
            public ITownBuilding AssignedBuilding=>null;
            public float Satiety=>100;
            public float Stamina=>100;
            public float Mood=>100;
        }

        public static void VerifyBlueprints()
        {
            FestivalAudit.Run();
            Run();
            TemplateAudit.CheckLegacySave();
        }

        public static void Run()
        {
            void Check(bool success,string reason){if(!success) throw new Exception(reason);}
            Check(TownEconomyManager.GoldThreshold(59)==12500 && TownEconomyManager.GoldThreshold(60)==22500 &&
                TownEconomyManager.GoldThreshold(79)==212500 && TownEconomyManager.GoldThreshold(80)==1000000,"Gold curve");
            Check(TownEconomyManager.StarFromRoll(60,false,22499)==5 &&
                TownEconomyManager.StarFromRoll(60,false,22500)==4 &&
                TownEconomyManager.StarFromRoll(60,false,45241)==3 &&
                TownEconomyManager.StarFromRoll(79,true,999999)==4 &&
                TownEconomyManager.StarFromRoll(80,true,999999)==5,"Roll boundaries");

            // One renewal cycle ends at the first gold. Track probability mass by purple misses.
            double[] mass=new double[10];
            mass[0]=1;
            double length=0,purples=0;
            for(int draw=1;draw<=80;draw++)
            {
                var next=new double[10];
                double golden=TownEconomyManager.GoldThreshold(draw)/(double)TownEconomyManager.RollRange;
                for(int misses=0;misses<10;misses++)
                {
                    double purple=TownEconomyManager.PurpleThreshold(draw,misses==9)/(double)TownEconomyManager.RollRange;
                    length+=mass[misses];
                    purples+=mass[misses]*purple;
                    next[0]+=mass[misses]*purple;
                    if(misses<9) next[misses+1]+=mass[misses]*(1-golden-purple);
                }
                mass=next;
            }
            Check(Math.Abs(purples/length-.1)<.000001 && Math.Abs(length-47.0929)<.001,"Long-run odds");
            Debug.Log($"[Odds] purple={purples/length:P5} gold={1/length:P5} average={length:F4}");
            var town=GameplayDepthAudit.OpenReleaseTown(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Market-"+Guid.NewGuid()));
            town.Progression.SkipTutorial();
            town.S10Hud.ClearFadeImmediate();
            var hud=town.Hud;
            void Capture(string name)
            {
                hud.Tick(2f);
                town.S10Hud.Refresh();
                Canvas.ForceUpdateCanvases();
                GameplayDepthAudit.Capture(town.CameraController.ControlledCamera,System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../Logs",name+".png")));
            }
            var grid=town.GridBuilding;
            grid.EnsureFestivalCatalog();
            grid.EnforceEconomyCosts=false;
            grid.SetUnlockedZoneTier(grid.MaxTier);
            var economy=town.Economy;
            var inv=economy.Inventory;
            var rect=grid.Grid.UnlockedPrimaryRect;
            Vector2Int Site(Vector2Int size)
            {
                for(int x=rect.xMin;x<rect.xMax;x++)
                for(int y=rect.yMin;y<rect.yMax;y++)
                    if(grid.Grid.CanPlaceBuilding(new Vector2Int(x,y),size,0,out _)) return new Vector2Int(x,y);
                throw new Exception("No space");
            }
            PlacedBuildingInstance Place(string id)
            {
                var def=grid.Catalog.FindBuilding(id);
                if(!grid.TryPlaceBuilding(id,1,0,Site(def.primaryFootprint),0,false,out var b,out var error))
                    throw new Exception("Placement "+id+error);
                return b;
            }
            foreach(var gift in MarketCatalog.Gifts)
                Check(Resources.Load<Sprite>("Festival/"+gift.Id)!=null,"Missing reward sprite "+gift.Id);
            var station=Place(MarketCatalog.Station);
            var mill=Place(MarketCatalog.Mill);
            var materials=Place(MarketCatalog.Materials);
            var fine=Place(MarketCatalog.Fine);
            economy.StepSimulation(.1f);
            inv.Add(Brick,inv.GetCapacity(Brick),"Test");
            inv.Add(Wood,20,"Test");
            var workers=new List<ITownWorkerInfo>{new Worker()};
            var millState=economy.GetProductionState(mill);
            float seconds=economy.Config.FindRule(MarketCatalog.Mill).cycleSeconds;
            millState.Step(seconds,economy.Config,inv,workers,4);
            Check(millState.CycleProgress>0 && millState.CycleProgress<1,"Production pace");
            Check(BuildingProductionState.PacedRate(MarketCatalog.Mill,6,4)>BuildingProductionState.PacedRate(MarketCatalog.Mill,3,4),"Staff growth");
            var line=economy.GetProductionState(materials);
            line.Line=1;
            int before=inv.GetAmount(Brick);
            foreach(var b in new[]{mill,materials})
            {
                int boards=inv.GetAmount(Plank);
                economy.GetProductionState(b).Step(30,economy.Config,inv,workers,4);
                Check(inv.GetAmount(Plank)>boards && inv.GetAmount(Brick)==before,"Boards blocked by bricks");
            }
            int gold=inv.GetAmount(Gold);
            inv.Add(Gold,inv.GetCapacity(Gold),"Test");
            Check(!economy.Recycle(station,Brick,1) && inv.GetAmount(Brick)==before,"Full wallet");
            inv.TrySpend(Gold,inv.GetAmount(Gold)-gold,"Test");
            Check(!economy.Recycle(station,Gold,1) && !economy.Recycle(station,Brick,before+1),"Invalid trade");
            Check(economy.Recycle(station,Brick,10) && inv.GetAmount(Brick)==before-10 && inv.GetAmount(Gold)==gold+20,"Exchange");
            var glass=economy.GetProductionState(fine);
            glass.Line=1;
            int initialGlass=inv.GetAmount(StainedGlass);
            glass.Step(20,economy.Config,inv,workers,4);
            Check(inv.GetAmount(StainedGlass)>initialGlass && inv.GetAmount(Brick)==before-12,"Glass");
            var cell=Site(Vector2Int.one)*2;
            string decor="D_Wish_Daisy";
            Check(!grid.TryPlaceDecor(decor,cell,0,out _,out _),"Locked decoration");
            var t=town.Tuanzis[0];

            foreach(var gift in MarketCatalog.Gifts.Where(g=>g.Building))
                Check(!grid.TryPlaceBuilding(gift.Id,1,0,Site(grid.Catalog.FindBuilding(gift.Id).primaryFootprint),0,false,out _,out var denied) && denied==PlacementFailReason.ZoneLocked,"Locked "+gift.Id);
            inv.TrySpend(Gold,inv.GetAmount(Gold),"Test");
            Check(!economy.Draw(1,out _) && economy.UntilFive==TownEconomyManager.FiveLimit,"No gold");
            const int price=MarketCatalog.Price;
            const int ten=10*price;
            inv.Add(Gold,price-1,"Test");
            Check(!economy.Draw(1,out _) && inv.GetAmount(Gold)==price-1 && economy.UntilFour==10,"Short on single");
            inv.Add(Gold,ten-price,"Test");
            Check(!economy.Draw(10,out _) && inv.GetAmount(Gold)==ten-1 && economy.UntilFive==TownEconomyManager.FiveLimit,"Short on ten");
            inv.Add(Gold,1,"Test");
            hud.OpenExchange(station);
            Capture("Exchange");
            hud.OpenWishes(t);
            hud.RootRect.GetComponentsInChildren<Button>().First(b=>b.name=="Post").onClick.Invoke();
            Capture("Wishes");
            void Click(string key)=>hud.RootRect.GetComponentsInChildren<Button>().First(b=>b.name==key).onClick.Invoke();
            Click("Ten");
            Check(inv.GetAmount(Gold)<=100 && economy.OwnedCount>0,"Ten draw cost");
            hud.AnimateReveal(.72f);
            Capture("WishSky");
            var sky=hud.RootRect.GetComponentInChildren<TuanTuanTown.Sandbox.S7.WishSky>();
            Check(sky.canvasRenderer.GetMesh().vertexCount>0,"Empty wish animation");
            hud.AnimateReveal(1.34f);
            Capture("Letter");
            Click("Skip");
            Capture("Reveal");
            inv.Add(Gold,ten+price,"Test");
            int afterDraw=inv.GetAmount(Gold);
            Click("Again");
            int afterAgain=inv.GetAmount(Gold);
            Check(afterDraw-afterAgain>=ten-100 && afterDraw-afterAgain<=ten,"Repeat draw cost");
            Click("Skip");
            Check(inv.GetAmount(Gold)==afterAgain,"Skip cost");
            Click("View");
            Click("Post");
            Click("Once");
            Click("Skip");
            Check(afterAgain-inv.GetAmount(Gold)>=price-10 && afterAgain-inv.GetAmount(Gold)<=price,"Single draw cost");
            hud.CloseMarket();
            int gap=0,rareGap=0;
            for(int i=0;i<50 && economy.OwnedCount<MarketCatalog.Gifts.Length;i++)
            {
                inv.Add(Gold,ten+price,"Test");
                gold=inv.GetAmount(Gold);
                Check(economy.Draw(10,out var results),"Draw");
                Check(inv.GetAmount(Gold)==gold-ten+results.Count(x=>x.Duplicate)*10,"Duplicate refund");
                foreach(var r in results)
                {
                    gap=r.Gift.Stars>=4?0:gap+1;
                    rareGap=r.Gift.Stars==5?0:rareGap+1;
                    Check(gap<TownEconomyManager.FourLimit && rareGap<TownEconomyManager.FiveLimit,"Pity");
                }
            }
            Check(economy.OwnedCount==MarketCatalog.Gifts.Length,"Unlock blueprints");
            Check(grid.TryPlaceDecor(decor,cell,0,out _,out _),"Unlock decor");
            foreach(var gift in MarketCatalog.Gifts.Where(g=>g.Building)) Place(gift.Id);
            Place("B_StarGate");

            hud.OpenWishes(t);
            Capture("BlueprintCollection");
            Click("Page");
            Capture("PostCollection");
            hud.CloseMarket();
            foreach(var gift in MarketCatalog.Gifts.Where(g=>!g.Building && g.Style>=6))
                Check(grid.TryPlaceDecor(gift.Id,Site(Vector2Int.one)*2,gift.Style%4,out _,out _),gift.Id);
            int decorCount=grid.DecorCount;
            int pity=economy.UntilFive, total=inv.GetAmount(Gold);
            for(int stars=2;stars<=5;stars++)
            {
                var orders=new CaravanOrderManager();
                orders.Step(.1f,stars);
                var active=new List<CaravanOrderEntry>();
                orders.GetActiveOrders(active);
                Check(active.Any(o=>o.requirements.Any(a=>a.resource==Brick && a.amount>=10)),"Stone orders "+stars);
            }
            int purplePity=economy.UntilFour;
            Check(town.Save("slot_1"),"Save");

            economy.Draw(1,out _);
            Check(town.Load("slot_1"),"Load");
            Check(grid.DecorCount==decorCount,"Decor restore");
            Check(economy.UntilFour==purplePity && economy.UntilFive==pity && economy.OwnedCount==MarketCatalog.Gifts.Length && total==inv.GetAmount(Gold),"Collection restore");
            Check(grid.GetAllBuildings().Count(b=>b.BuildingId=="B_StarGate")==2,"Repeated wonder restore");
            var old=economy.CaptureStateJson();
            var legacy=new[]{"Wear_Star","Wear_Mint","Wear_Berry","Wear_Honey","Wear_Night","Wear_Rose"};
            foreach(var key in legacy)
            {
                string current=MarketCatalog.Migrate(key);
                int index=old.IndexOf(current,System.StringComparison.Ordinal);
                Check(index>=0,"Missing "+current);
                old=old.Remove(index,current.Length).Insert(index,key);
            }
            Check(economy.TryRestoreStateJson(old) && legacy.All(key=>economy.Owns(MarketCatalog.Migrate(key))) &&
                economy.UntilFive==pity && economy.UntilFour==purplePity,"Legacy conversion");
            Check(grid.GetAllBuildings().Any(b=>b.BuildingId==MarketCatalog.Materials && economy.GetProductionState(b)?.Line==1),"Recipe restore");
            Debug.Log("[MarketAudit] PASS production, exchange, blueprints, legacy conversion, UI and reload");
        }
    }
}

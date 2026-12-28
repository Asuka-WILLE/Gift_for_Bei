using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.EconomyProd
{
    public partial class TownEconomyManager : IMarketCollection
    {
        [Serializable] private class CollectionSave
        {
            public List<string> owned=new List<string>();
            public int sinceFour, sinceFive;
        }
        private CollectionSave _collection=new CollectionSave();
        private bool _drawing;
        public bool Owns(string id)=>_collection.owned.Contains(id);
        public int UntilFour=>10-_collection.sinceFour;
        public int UntilFive=>50-_collection.sinceFive;
        public int OwnedCount=>_collection.owned.Count;

        void RestoreCollection(CollectionSave saved)
        {
            _collection=new CollectionSave();
            if(saved==null) return;
            _collection.sinceFour=Mathf.Clamp(saved.sinceFour,0,9);
            _collection.sinceFive=Mathf.Clamp(saved.sinceFive,0,49);
            if(saved.owned!=null) foreach(var id in saved.owned)
                if(MarketCatalog.Find(id)!=null && !Owns(id)) _collection.owned.Add(id);
        }

        public struct Reveal
        {
            public MarketCatalog.Gift Gift;
            public bool Duplicate;
        }
        public bool Draw(int count,out Reveal[] results)
        {
            results=null;
            if(_drawing || (count!=1 && count!=10) || _inventory.GetAmount(Gold)<count*MarketCatalog.Price) return false;
            _drawing=true;
            try
            {
                results=new Reveal[count];
                var choices=new List<MarketCatalog.Gift>();
                int refund=0;
                for(int i=0;i<count;i++)
                {
                    int roll=UnityEngine.Random.Range(0,100);
                    int stars=UntilFive==1 || roll<3 ? 5 : UntilFour==1 || roll<20 ? 4 : 3;
                    _collection.sinceFive=stars==5?0:_collection.sinceFive+1;
                    _collection.sinceFour=stars>=4?0:_collection.sinceFour+1;
                    choices.Clear();
                    foreach(var g in MarketCatalog.Gifts) if(g.Stars==stars && !Owns(g.Id)) choices.Add(g);
                    bool duplicate=choices.Count==0;
                    if(duplicate) foreach(var g in MarketCatalog.Gifts) if(g.Stars==stars) choices.Add(g);
                    var gift=choices[UnityEngine.Random.Range(0,choices.Count)];
                    results[i]=new Reveal{Gift=gift,Duplicate=duplicate};
                    if(duplicate) refund+=10;
                    else _collection.owned.Add(gift.Id);
                }
                // The full price was checked before drawing. Commit the net amount once.
                _inventory.TrySpend(Gold,count*MarketCatalog.Price-refund,"星愿邮局");
                return true;
            }
            finally { _drawing=false; }
        }

        public static int RecyclePrice(TownResourceType type)
        {
            switch(type)
            {
                case Gold: case HappyHeart: return 0;
                case Brick: case Plank: case Bread: case Milk: case Strawberry: return 2;
                case StainedGlass: case FineComponent: case FireworkPack: case BlindBox:
                case DeluxeBento: case CreamCake: return 5;
                case Wood: case Wheat: case Stone: return 1;
                case WarmMeal: case MilkTea: case CraftGoods: return 3;
                default: return 0;
            }
        }

        public static int Quote(ITownBuilding station,TownResourceType item,int amount)
        {
            if(amount<=0 || !TownBuildingRegistry.IsAlive(station) || station.BuildingId!=MarketCatalog.Station) return 0;
            long value=(long)RecyclePrice(item)*amount*(9+Mathf.Clamp(station.Level,1,4))/10;
            return value>int.MaxValue?0:(int)value;
        }

        public bool Recycle(ITownBuilding station,TownResourceType item,int amount)
        {
            int price=Quote(station,item,amount);
            if(price<=0 || !station.IsConstructed || station.IsHiddenForRelocation ||
                TownBuildingRegistry.FindByInstanceId(station.InstanceId)!=station) return false;
            if(!_inventory.TryTrade(new[]{new ResourceAmount(item,amount)},price,0,"松果回收站",out var changes)) return false;
            foreach(var change in changes) EventBus.Publish(change);
            return true;
        }

        static void AddMarketRules(List<BuildingEconomyRule> rules,EconomyConfigSO catalog)
        {
            foreach(bool mill in new[]{true,false})
            {
                var rule=JsonUtility.FromJson<BuildingEconomyRule>(JsonUtility.ToJson(catalog.FindRule(MarketCatalog.Materials)));
                rule.buildingId=mill?MarketCatalog.Mill:MarketCatalog.Station;
                rule.buildCost=new[]{new ResourceAmount(Wood,mill?14:10),new ResourceAmount(Stone,8),new ResourceAmount(Gold,20)};
                rule.hasRecipe=mill;
                rule.inputs=mill?BuildingProductionState.Timber:Array.Empty<ResourceAmount>();
                rule.outputs=mill?BuildingProductionState.Boards:Array.Empty<ResourceAmount>();
                if(!mill){rule.maxWorkersBase=0;rule.extraWorkersPerLevel=0;}
                rules.Add(rule);
            }
        }
    }
}

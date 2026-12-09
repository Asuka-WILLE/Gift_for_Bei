using System;

namespace TuanTuanTown.Core
{
    /// <summary>Town resources shared by M4/M5/M6 via M0_Core.</summary>
    public enum TownResourceType
    {
        Wood = 0,
        Wheat = 1,
        Bread = 2,
        Gold = 3,
        Stone = 4,
        Plank = 5,
        Brick = 6,
        Strawberry = 7,
        Milk = 8,
        MilkTea = 9,
        WarmMeal = 10,
        CraftGoods = 11,
        BlindBox = 12,
        HappyHeart = 13
    }

    /// <summary>Serializable (resource, amount) pair used for costs, recipes, and refunds.</summary>
    [Serializable]
    public struct ResourceAmount
    {
        public TownResourceType resource;
        public int amount;

        public ResourceAmount(TownResourceType resource, int amount)
        {
            this.resource = resource;
            this.amount = amount;
        }

        public static string GetDisplayName(TownResourceType type)
        {
            switch (type)
            {
                case TownResourceType.Wood: return "原木";
                case TownResourceType.Wheat: return "小麦";
                case TownResourceType.Bread: return "软绵面包";
                case TownResourceType.Gold: return "金币";
                case TownResourceType.Stone: return "石块";
                case TownResourceType.Plank: return "木板";
                case TownResourceType.Brick: return "石砖";
                case TownResourceType.Strawberry: return "鲜草莓";
                case TownResourceType.Milk: return "鲜牛奶";
                case TownResourceType.MilkTea: return "鲜草奶茶";
                case TownResourceType.WarmMeal: return "暖心料理";
                case TownResourceType.CraftGoods: return "手作饰品";
                case TownResourceType.BlindBox: return "团子盲盒";
                case TownResourceType.HappyHeart: return "快乐爱心";
                default: return type.ToString();
            }
        }
    }
}

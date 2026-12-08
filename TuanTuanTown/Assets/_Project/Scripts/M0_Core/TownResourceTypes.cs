using System;

namespace TuanTuanTown.Core
{
    /// <summary>1-star core town resources shared by M4/M5/M6 via M0_Core.</summary>
    public enum TownResourceType
    {
        Wood = 0,
        Wheat = 1,
        Bread = 2,
        Gold = 3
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
                default: return type.ToString();
            }
        }
    }
}

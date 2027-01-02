namespace TuanTuanTown.Core
{
    public interface IRecyclingDisplay { void OnRecycled(TownResourceType item); }
    public interface IMarketCollection { bool Owns(string id); }

    public static class MarketCatalog
    {
        public const string Mill="B_PineMill", Station="B_AcornExchange";
        public const string Materials="B_MaterialWorkshop", Fine="B_FineCraftFactory";
        public const int Price=6666;
        public sealed class Gift
        {
            public readonly string Id,Name,Color;
            public readonly int Stars,Style;
            public bool Building => Id.StartsWith("B_");
            public Gift(string id,string name,int stars,int style,string color)
            {Id=id;Name=name;Stars=stars;Style=style;Color=color;}
        }
        public static string Migrate(string id)
        {
            switch(id)
            {
                case "Wear_Mint": return "B_MintMill";
                case "Wear_Berry": return "B_BerryInn";
                case "Wear_Honey": return "B_HoneyBarn";
                case "Wear_Night": return "B_NightDome";
                case "Wear_Rose": return "B_RoseManor";
                case "Wear_Star": return "B_StarGate";
                default: return id;
            }
        }

        public static readonly Gift[] Gifts={
            new Gift("B_MintMill","薄荷风车屋",3,-1,"FFCC62"),
            new Gift("B_BerryInn","草莓蛋糕屋",3,-1,"FFCC62"),
            new Gift("B_HoneyBarn","蜂巢蜜仓",3,-1,"FFCC62"),
            new Gift("B_TeaVault","青瓷茶仓",3,-1,"FFCC62"),
            new Gift("B_NightDome","星夜天文馆",4,-1,"FFCC62"),
            new Gift("B_RoseManor","玫瑰花房",4,-1,"FFCC62"),
            new Gift("B_ShellPort","贝壳海运仓",4,-1,"FFCC62"),
            new Gift("B_MusicBox","风琴宝库",4,-1,"FFCC62"),
            new Gift("B_StarGate","星轨天仪",5,-1,"FFCC62"),
            new Gift("B_SkyFleet","云端飞艇港",5,-1,"FFCC62"),
            new Gift("B_CoralFalls","珊瑚水宫",5,-1,"FFCC62"),
            new Gift("D_Wish_Daisy","雏菊花篮",3,0,"F7BE47"),
            new Gift("D_Wish_Cap","莓果蘑菇",3,1,"EF6A83"),
            new Gift("D_Wish_Mint","薄荷风车",3,2,"46ADAE"),
            new Gift("D_Wish_Moon","月兔摆件",4,3,"8C82DD"),
            new Gift("D_Wish_Soda","海盐喷泉",4,4,"53BBDD"),
            new Gift("D_Wish_Star","星愿八音盒",5,5,"B489E7"),
            new Gift("D_Wish_Mail","红莓邮筒",3,6,"EF6A83"),
            new Gift("D_Wish_Camp","松果篝火",3,7,"F7BE47"),
            new Gift("D_Wish_Cactus","仙人掌盆栽",3,8,"46ADAE"),
            new Gift("D_Wish_Snow","围巾雪人",3,9,"53BBDD"),
            new Gift("D_Wish_Apple","苹果小摊",3,10,"EF6A83"),
            new Gift("D_Wish_Tea","花园茶桌",3,11,"8C82DD"),
            new Gift("D_Wish_Picnic","野餐篮",3,12,"F7BE47"),
            new Gift("D_Wish_Balloon","彩虹热气球",4,13,"EF6A83"),
            new Gift("D_Wish_Piano","星光钢琴",4,14,"8C82DD"),
            new Gift("D_Wish_Pavilion","樱花小亭",4,15,"EF6A83"),
            new Gift("D_Wish_Whale","云海鲸鱼",4,16,"53BBDD"),
            new Gift("D_Wish_Clock","星夜钟塔",5,17,"B489E7")
        };
        public static Gift Find(string id)
        {
            foreach(var gift in Gifts) if(gift.Id==id) return gift;
            return null;
        }
        public static bool Locked(string id) => id!=null && (id.StartsWith("D_Wish_") || (id.StartsWith("B_") && Find(id)!=null)) &&
            (!(TownEconomyServiceRegistry.Current is IMarketCollection collection) || !collection.Owns(id));
    }
}

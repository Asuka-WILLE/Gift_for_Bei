namespace TuanTuanTown.Core
{
    public interface IMarketCollection { bool Owns(string id); }

    public static class MarketCatalog
    {
        public const string Mill="B_PineMill", Station="B_AcornExchange";
        public const string Materials="B_MaterialWorkshop", Fine="B_FineCraftFactory";
        public const int Price=50;
        public sealed class Gift
        {
            public readonly string Id,Name,Color;
            public readonly int Stars,Style;
            public bool Clothing => Id.StartsWith("Wear_");
            public Gift(string id,string name,int stars,int style,string color)
            {Id=id;Name=name;Stars=stars;Style=style;Color=color;}
        }
        public static readonly Gift[] Gifts={
            new Gift("Wear_Mint","薄荷水手衫",3,0,"46ADAE"),
            new Gift("Wear_Berry","草莓背带裙",3,1,"EF6A83"),
            new Gift("Wear_Honey","蜂蜜小围裙",3,2,"E9A13E"),
            new Gift("D_Wish_Daisy","雏菊花篮",3,0,"F7BE47"),
            new Gift("D_Wish_Cap","莓果蘑菇",3,1,"EF6A83"),
            new Gift("D_Wish_Mint","薄荷风车",3,2,"46ADAE"),
            new Gift("Wear_Night","夜航披肩",4,3,"485DA4"),
            new Gift("Wear_Rose","玫瑰舞会裙",4,4,"B65585"),
            new Gift("D_Wish_Moon","月兔摆件",4,3,"8C82DD"),
            new Gift("D_Wish_Soda","海盐喷泉",4,4,"53BBDD"),
            new Gift("Wear_Star","星河礼服",5,5,"6543AC"),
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
        public static bool Locked(string id) => id!=null && id.StartsWith("D_Wish_") &&
            (!(TownEconomyServiceRegistry.Current is IMarketCollection collection) || !collection.Owns(id));
    }
}

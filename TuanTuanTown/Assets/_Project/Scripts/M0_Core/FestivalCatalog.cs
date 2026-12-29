using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.Core
{
    public sealed class FestivalCatalog
    {
        public readonly string Id, Name, Family;
        public readonly int Star, Capacity, Growth;
        public readonly ResourceAmount[] Cost;
        public const string Wheel = "B_DreamFerrisWheel", Flat = "B_CreamApartment", Villa = "B_GardenVilla", Depot = "B_TuanziWarehouse";
        FestivalCatalog(string id,string name,string family,int star,int capacity,int growth,int planks,int bricks,int gold,TownResourceType extra,int count)
        {
            Id=id; Name=name; Family=family; Star=star; Capacity=capacity; Growth=growth;
            Cost=new[]{new ResourceAmount(Plank,planks), new ResourceAmount(Brick,bricks),
                new ResourceAmount(Gold,gold), new ResourceAmount(extra,count)};
        }

        public static readonly FestivalCatalog[] All = {
            new FestivalCatalog("B_BerryDome","莓果圆屋",Flat,3,7,3,14,6,42,Strawberry,8),
            new FestivalCatalog("B_PineLodge","松露山舍",Flat,3,9,2,18,8,50,Wood,12),
            new FestivalCatalog("B_GrainTwins","双筒谷仓",Depot,3,105,55,13,9,35,Wheat,14),
            new FestivalCatalog("B_CargoHall","红砖货栈",Depot,3,125,50,8,18,45,Stone,16),
            new FestivalCatalog("B_PearlTower","珍珠灯塔公寓",Villa,4,15,4,12,24,95,StainedGlass,4),
            new FestivalCatalog("B_LilacCourt","紫藤庭院",Villa,4,14,5,26,14,85,CraftGoods,8),
            new FestivalCatalog("B_HoneyHaven","蜂蜜树屋",Villa,4,12,5,28,10,80,FineComponent,3),
            new FestivalCatalog("B_SkyDepot","云帆空港仓",Depot,4,185,75,26,14,80,FineComponent,5),
            new FestivalCatalog("B_GlassVault","水晶穹顶库",Depot,4,210,65,14,26,90,StainedGlass,6),
            new FestivalCatalog("B_SugarCoaster","糖霜过山车",Wheel,4,0,0,34,22,165,FineComponent,10),
            new FestivalCatalog("B_StarCarousel","星光旋转木马",Wheel,4,0,0,30,18,155,CraftGoods,16),
            new FestivalCatalog("B_CloudCastle","云朵城堡",Wheel,4,0,0,18,40,180,StainedGlass,12),
            new FestivalCatalog("B_MintMill","薄荷风车屋",Flat,3,8,3,22,9,68,Wheat,16),
            new FestivalCatalog("B_BerryInn","草莓蛋糕屋",Flat,3,10,2,14,15,76,Strawberry,12),
            new FestivalCatalog("B_HoneyBarn","蜂巢蜜仓",Depot,3,135,50,21,12,65,CraftGoods,6),
            new FestivalCatalog("B_TeaVault","青瓷茶仓",Depot,3,115,65,12,21,74,Stone,25),
            new FestivalCatalog("B_NightDome","星夜天文馆",Villa,4,16,4,25,22,125,FineComponent,6),
            new FestivalCatalog("B_RoseManor","玫瑰花房",Villa,4,14,6,20,24,135,StainedGlass,8),
            new FestivalCatalog("B_ShellPort","贝壳海运仓",Depot,4,220,65,32,16,110,CraftGoods,14),
            new FestivalCatalog("B_MusicBox","风琴宝库",Depot,4,190,80,14,31,130,FineComponent,7),
            new FestivalCatalog("B_StarGate","星轨天仪",Wheel,4,0,0,40,32,280,FineComponent,16),
            new FestivalCatalog("B_SkyFleet","云端飞艇港",Wheel,4,0,0,48,26,260,CraftGoods,22),
            new FestivalCatalog("B_CoralFalls","珊瑚水宫",Wheel,4,0,0,28,46,290,StainedGlass,18)
        };

        public static string FamilyOf(string id)
        {
            foreach(var item in All) if(item.Id==id) return item.Family;
            return id;
        }
        public static bool IsWonder(string id) => FamilyOf(id)==Wheel;
    }
}

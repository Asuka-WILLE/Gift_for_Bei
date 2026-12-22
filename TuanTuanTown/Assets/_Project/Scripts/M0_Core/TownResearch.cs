using System;
using T = TuanTuanTown.Core.TownTechId;

namespace TuanTuanTown.Core
{
    // Stable save IDs are independent of display order. Each branch has two paths from one root.
    public sealed class ResearchNode
    {
        public readonly T Id;
        public readonly string Name, Icon, Effect;
        public readonly int Star, Seconds, Gold, Hearts;
        public readonly T[] Parents;

        private ResearchNode(T id, string name, string icon, string effect, int star, int seconds,
            int gold, int hearts, params T[] parents)
        {
            Id = id; Name = name; Icon = icon; Effect = effect;
            Star = star; Seconds = seconds; Gold = gold; Hearts = hearts; Parents = parents;
        }

        public static readonly string[] Branches = { "交通物流", "田园农牧", "工坊制造", "居民生活" };
        public const int BranchSize = 5;
        public static readonly ResearchNode[] All =
        {
            new ResearchNode(T.PavedRoadBoost, "铺路提速", "art_path", "团子在道路上的移动速度提高 30%", 1, 45, 40, 4),
            new ResearchNode(T.HandcartHaul, "搬运推车", "art_cart", "除小卖部外，每轮生产的产量翻倍", 2, 90, 65, 6, T.PavedRoadBoost),
            new ResearchNode(T.Shelving, "立体货架", "art_stock", "每种物资的仓储上限增加 30，金币和爱心除外", 2, 60, 45, 4, T.PavedRoadBoost),
            new ResearchNode(T.NightFreight, "自动配送", "art_orders", "可自动交付普通订单，每种货物至少留 5 份", 3, 105, 85, 8, T.HandcartHaul),
            new ResearchNode(T.ExpressRoad, "快速路网", "art_orders", "道路移速加成从 30% 提高到 45%", 3, 90, 75, 7, T.Shelving),

            new ResearchNode(T.CropRotation, "麦田轮作", "res_Wheat", "小麦农田的生产速度提高 15%", 1, 35, 25, 2),
            new ResearchNode(T.Orchard, "果树嫁接", "res_Strawberry", "草莓果园的生产速度提高 20%", 2, 60, 40, 4, T.CropRotation),
            new ResearchNode(T.Pasture, "牧草培育", "res_Milk", "奶牛牧场的生产速度提高 20%", 3, 70, 55, 5, T.CropRotation),
            new ResearchNode(T.Baking, "果香烘焙", "res_Bread", "解锁莓果甜点屋，2 小麦和 1 草莓制成 4 面包和 2 爱心", 3, 90, 70, 7, T.Orchard),
            new ResearchNode(T.TeaBlending, "鲜奶调配", "res_CreamCake", "奶茶店解锁奶油蛋糕配方，需草莓、鲜奶和面包", 4, 110, 90, 9, T.Pasture),

            new ResearchNode(T.Forestry, "林木养护", "res_Wood", "伐木场的生产速度提高 15%", 1, 40, 30, 3),
            new ResearchNode(T.Quarrying, "石材开采", "res_Stone", "采石场的生产速度提高 20%", 2, 55, 40, 4, T.Forestry),
            new ResearchNode(T.Handcraft, "手作模具", "res_BlindBox", "三星起手作杂货坊可用 3 手作饰品和 1 木板制作 2 盲盒", 2, 65, 50, 5, T.Forestry),
            new ResearchNode(T.Kiln, "节能窑炉", "res_Brick", "解锁彩釉窑坊，石块和原木烧成石砖，四星可烧制彩绘玻璃", 3, 95, 80, 8, T.Quarrying),
            new ResearchNode(T.Precision, "精密装配", "res_FineComponent", "解锁精致工艺厂，生产彩绘玻璃、精致构件和庆典烟花包", 4, 125, 105, 10, T.Handcraft),

            new ResearchNode(T.WakeupMegaphone, "早操广播", "art_horn", "解锁全镇广播，一键唤醒打盹或闹情绪的团子", 1, 60, 80, 8),
            new ResearchNode(T.Nutrition, "营养配餐", "res_WarmMeal", "所有团子的饱腹度消耗降低 15%", 2, 65, 50, 5, T.WakeupMegaphone),
            new ResearchNode(T.SmartAutoSchedule, "智能排班", "art_roster", "每 3 秒自动安排空闲团子填补空岗，可随时暂停", 3, 135, 110, 12, T.WakeupMegaphone, T.HandcartHaul),
            new ResearchNode(T.WellFed, "便当工艺", "res_DeluxeBento", "四星起暖心食堂可用暖心料理、草莓和鲜奶制作豪华便当", 3, 95, 80, 8, T.Nutrition),
            new ResearchNode(T.FastDispatch, "值班广播", "art_tuan", "解锁自动唤醒，定时叫醒打盹或闹情绪的团子", 4, 120, 95, 10, T.SmartAutoSchedule)
        };

        public static ResearchNode Find(T id)
        {
            foreach (var node in All) if (node.Id == id) return node;
            throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}

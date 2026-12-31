using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    public sealed class ExtendedWorldEventMeta
    {
        public readonly WorldEventType Type;
        public readonly string Title;
        public readonly string Description;
        public readonly float DurationSeconds;
        public readonly string Tag;

        public ExtendedWorldEventMeta(WorldEventType type, string title, string description, float durationSeconds, string tag)
        {
            Type = type;
            Title = title;
            Description = description;
            DurationSeconds = durationSeconds;
            Tag = tag;
        }
    }

    /// <summary>
    /// Metadata and production-multiplier rules for the expanded random events (6..25),
    /// keeping the original S8 baseline events (1..5) completely untouched.
    /// </summary>
    public static class WorldEventCatalogExtensions
    {
        public static readonly ExtendedWorldEventMeta[] AllNewEvents =
        {
            new ExtendedWorldEventMeta(WorldEventType.HarvestMarket, "丰收集市开张",
                "全镇集市挂满彩旗！小卖部与商队订单收益 +40%，限时大卖特卖！", 70f, "集市事件"),
            new ExtendedWorldEventMeta(WorldEventType.MeteorShowerWish, "流星雨许愿夜",
                "暖色流星划过夜空，团子们排排许愿！全镇快乐爱心收益翻倍！", 60f, "浪漫事件"),
            new ExtendedWorldEventMeta(WorldEventType.MilkTeaBogo, "奶茶买一送一狂欢",
                "奶茶店与街角咖啡馆排起长队，产出速度 ×2，气泡咕噜欢呼！", 60f, "饮品狂欢"),
            new ExtendedWorldEventMeta(WorldEventType.KiteWindDay, "大风放风筝日",
                "彩绘小风筝飘满蓝天！顽皮阵风把团子吹飞时，快用大手半空救援！", 65f, "互动挑战"),
            new ExtendedWorldEventMeta(WorldEventType.FoodCriticVisit, "美食评论家私访",
                "戴着金边帽的挑剔团子悄悄逛进面包房！投喂它赢双倍大额奖金！", 80f, "奇遇事件"),
            new ExtendedWorldEventMeta(WorldEventType.TuanziTugOfWar, "团子拔河大赛",
                "广场聚集两队圆滚滚团子拉绳嗨翻天！完赛全镇心情锁满并送爱心！", 48f, "欢乐赛事"),
            new ExtendedWorldEventMeta(WorldEventType.SakuraPetalsDrift, "樱花瓣漫天飘",
                "温柔粉花瓣随风飞舞，全镇心情持续恢复，散步速度轻快 +15%！", 65f, "治愈天气"),
            new ExtendedWorldEventMeta(WorldEventType.GoldenSunbeam, "金色阳光祝福",
                "耀眼阳光洒满麦田与牧场！农牧采集全线提速 +80%！", 60f, "丰收祝福"),
            new ExtendedWorldEventMeta(WorldEventType.BakerMidnightOven, "深夜神秘烤炉",
                "午夜香气飘满街巷！面包房与甜点屋产出速度翻倍！", 55f, "深夜彩蛋"),
            new ExtendedWorldEventMeta(WorldEventType.BlindBoxCraze, "盲盒抢购热潮",
                "全镇掀起隐藏款热潮！手作杂货坊与小卖部效率 +50%！", 65f, "商贸热潮"),
            new ExtendedWorldEventMeta(WorldEventType.OnsenFreePass, "温泉免票畅泡日",
                "露天汤屋今日免费开放！全镇团子体力与心情恢复速度 +80%！", 70f, "温泉福利"),
            new ExtendedWorldEventMeta(WorldEventType.FireflyEvening, "萤火虫夏夜",
                "点点萤火飘浮在屋檐与草坪间，团子们开心哼歌心情柔和回升~", 60f, "浪漫夏夜"),
            new ExtendedWorldEventMeta(WorldEventType.MochiVolleyContest, "麻薯弹弹乐大赛",
                "广场弹出圆滚滚糖果排球！轻抛团子接球连击，每 5 连击狂撒彩带！", 75f, "趣味竞技"),
            new ExtendedWorldEventMeta(WorldEventType.WoodFair, "松果伐木节", "松鼠带路找到一片好林子，伐木场效率提升 80%。", 50f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.GemRush, "彩石寻宝日", "石缝里闪着光，采石场效率翻倍。", 54f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.BuilderRelay, "筑巢接力赛", "团子排队传递木板，建材工坊效率提升 75%。", 58f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.SoupNight, "月光炖汤会", "夜市飘来暖香，温馨食堂效率翻倍。", 62f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.GlassDay, "彩窗艺术周", "工匠一起拼彩窗，精致工艺厂效率提升 60%。", 66f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.BerrySwap, "草莓交换会", "团子带着果篮来串门，草莓园效率翻倍。", 70f, "邻里活动"),
            new ExtendedWorldEventMeta(WorldEventType.Tornado, "小龙卷风", "旋风卷起落叶穿过广场，附近的团子会打个滚。", 18f, "自然奇遇")
        };

        public static ExtendedWorldEventMeta Find(WorldEventType type)
        {
            for (int i = 0; i < AllNewEvents.Length; i++)
                if (AllNewEvents[i].Type == type) return AllNewEvents[i];
            return null;
        }

        public static string GetTitle(WorldEventType type)
        {
            var meta = Find(type);
            return meta != null ? meta.Title : string.Empty;
        }

        public static string GetDescription(WorldEventType type)
        {
            var meta = Find(type);
            return meta != null ? meta.Description : string.Empty;
        }

        public static float GetDefaultDuration(WorldEventType type)
        {
            var meta = Find(type);
            return meta != null ? meta.DurationSeconds : 60f;
        }

        public static float GetProductionSpeedMultiplier(WorldEventType type, string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return 1f;
            switch (type)
            {
                case WorldEventType.WoodFair: return buildingId == "B_LumberCamp" ? 1.8f : 1f;
                case WorldEventType.GemRush: return buildingId == "B_StoneQuarry" ? 2f : 1f;
                case WorldEventType.BuilderRelay: return buildingId == "B_MaterialWorkshop" ? 1.75f : 1f;
                case WorldEventType.SoupNight: return buildingId == "B_WarmCanteen" ? 2f : 1f;
                case WorldEventType.GlassDay: return buildingId == "B_FineCraftFactory" ? 1.6f : 1f;
                case WorldEventType.BerrySwap: return buildingId == "B_StrawberryOrchard" ? 2f : 1f;
                case WorldEventType.HarvestMarket:
                    return buildingId == "B_ConvenienceStore" ? 1.40f : 1.0f;
                case WorldEventType.MilkTeaBogo:
                    return (buildingId == "B_MilkTeaShop" || buildingId == "B_CornerCafe") ? 2.0f : 1.0f;
                case WorldEventType.GoldenSunbeam:
                    return (buildingId == "B_WheatFarm" || buildingId == "B_StrawberryOrchard" || buildingId == "B_DairyRanch") ? 1.80f : 1.0f;
                case WorldEventType.BakerMidnightOven:
                    return (buildingId == "B_CozyBakery" || buildingId == "B_BerryKitchen") ? 2.0f : 1.0f;
                case WorldEventType.BlindBoxCraze:
                    return (buildingId == "B_CraftWorkshop" || buildingId == "B_ConvenienceStore" || buildingId == "B_FineCraftFactory") ? 1.50f : 1.0f;
                case WorldEventType.SakuraPetalsDrift:
                    return buildingId == "B_StrawberryOrchard" ? 1.25f : 1.0f;
                case WorldEventType.OnsenFreePass:
                    return buildingId == "B_OnsenBathhouse" ? 1.80f : 1.0f;
                default:
                    return 1.0f;
            }
        }
    }
}

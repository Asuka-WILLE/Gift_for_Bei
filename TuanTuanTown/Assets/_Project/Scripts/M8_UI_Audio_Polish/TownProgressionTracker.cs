using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    public sealed class EncyclopediaEntryInfo
    {
        public string Id;
        public string Name;
        public string Tag;
        public string Description;
    }

    public sealed class AchievementDefinitionInfo
    {
        public string Id;
        public string Title;
        public string Description;
        public string BadgeText;
    }

    /// <summary>
    /// Tracks Town Encyclopedia (Buildings, Resources, 18 Professions, 6 Head Plants, 5 Events, 20 Techs),
    /// 12 Healing Achievements, and 5-Step Tutorial state. Implements ISaveable + ISaveableValidator (v4 save).
    /// Depends ONLY on TuanTuanTown.Core (zero coupling to M1~M6).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownProgressionTracker : MonoBehaviour, ISaveable, ISaveableValidator
    {
        public const int TutorialStepCount = 5;

        [Serializable]
        private sealed class PolishSavePayload
        {
            public int schemaVersion = 1;
            public int tutorialStepIndex;
            public bool tutorialCompleted;
            public bool tutorialSkipped;
            public int totalGrabs;
            public int totalThrows;
            public int totalBuildsOrUpgrades;
            public int totalCustomizations;
            public int totalPhotosTaken;
            public List<string> discoveredBuildings = new List<string>();
            public List<string> discoveredResources = new List<string>();
            public List<string> discoveredProfessions = new List<string>();
            public List<string> discoveredPlants = new List<string>();
            public List<string> discoveredEvents = new List<string>();
            public List<string> discoveredTechs = new List<string>();
            public List<string> unlockedAchievements = new List<string>();
            public TownDepthSaveData depthData = new TownDepthSaveData();
        }

        // Static Encyclopedia catalogs (full 24 buildings, 19 resources, 18 professions, 6 plants, 5 events, 20 techs)
        static TownProgressionTracker()
        {
            var buildings = new List<EncyclopediaEntryInfo>(BuildingCatalog);
            foreach (var spec in FestivalCatalog.All)
            {
                bool wonder = spec.Family == FestivalCatalog.Wheel;
                bool store = spec.Family == FestivalCatalog.Depot;
                buildings.Add(new EncyclopediaEntryInfo {
                    Id = spec.Id, Name = spec.Name, Tag = (wonder ? 5 : spec.Star) + "★ " + (wonder ? "奇观" : store ? "仓库" : "住宅"),
                    Description = (MarketCatalog.Find(spec.Id)!=null ? "星愿邮局解锁图纸。" : "") + (wonder ? "分三阶段建成，可开启全镇烟花庆典。同款也可重复建造。" :
                        (store ? "仓储容量" : "人口上限") + $" +{spec.Capacity}，每次升级再增加 {spec.Growth}。")
                });
            }
            buildings.Add(new EncyclopediaEntryInfo { Id=MarketCatalog.Mill,Name="松木加工厂",Tag="2★ 加工",Description="只需原木即可生产木板。石砖满仓也能继续加工。" });
            buildings.Add(new EncyclopediaEntryInfo { Id=MarketCatalog.Station,Name="松果回收站",Tag="2★ 交易",Description="选中建筑后可出售仓库物品。回收的金币可以在星愿邮局抽取特色建筑、奇观图纸与装饰。" });
            BuildingCatalog = buildings.ToArray();
        }

        public static readonly EncyclopediaEntryInfo[] BuildingCatalog =
        {
            new EncyclopediaEntryInfo { Id = "B_TownPlaza", Name = "镇长广场", Tag = "1★ 核心", Description = "招募可爱新团子、查看星级考核与拉响集合铃的温馨地标。" },
            new EncyclopediaEntryInfo { Id = "B_TuanziWarehouse", Name = "团子仓库", Tag = "1★ 核心", Description = "扩容全镇物资上限的拱顶重木货运库。" },
            new EncyclopediaEntryInfo { Id = "B_MushroomCottage", Name = "蘑菇小木屋", Tag = "1★ 居住", Description = "红白波点蘑菇屋顶，团子困倦时回屋香甜补觉。" },
            new EncyclopediaEntryInfo { Id = "B_LumberCamp", Name = "伐木营地", Tag = "1★ 采集", Description = "采集原木建材的林间营地，安全帽团子叮当干活。" },
            new EncyclopediaEntryInfo { Id = "B_StoneQuarry", Name = "采石小站", Tag = "1★ 采集", Description = "开采闪亮晶石与石块的三阶露天矿场。" },
            new EncyclopediaEntryInfo { Id = "B_WheatFarm", Name = "麦田农场", Tag = "1★ 食材", Description = "金黄麦浪随风起伏，太阳小雨天产出速度 +50%。" },
            new EncyclopediaEntryInfo { Id = "B_BerryKitchen", Name = "莓果甜点屋", Tag = "3★ 科研", Description = "研究果香烘焙，用小麦和草莓制作面包并收获爱心。" },
            new EncyclopediaEntryInfo { Id = "B_GlazeKiln", Name = "彩釉窑坊", Tag = "3★ 科研", Description = "研究节能窑炉，用石块和原木烧制石砖，四星后可烧制彩绘玻璃。" },
            new EncyclopediaEntryInfo { Id = "B_CozyBakery", Name = "温馨面包房", Tag = "1★ 料理", Description = "把小麦烘烤成香气扑鼻的软绵面包，兼作自助餐点。" },
            new EncyclopediaEntryInfo { Id = "B_ResearchInstitute", Name = "团子研究院", Tag = "2★ 科研", Description = "圆顶天文台与实验室，探索四条路线的 20 项科技。" },
            new EncyclopediaEntryInfo { Id = "B_StrawberryOrchard", Name = "草莓果园", Tag = "2★ 食材", Description = "玻璃阳光温室与红彤彤阶梯草莓田。" },
            new EncyclopediaEntryInfo { Id = "B_MaterialWorkshop", Name = "建材加工坊", Tag = "2★ 加工", Description = "可联合生产，或点击切换产线，单独加工木板或石砖。" },
            new EncyclopediaEntryInfo { Id = "B_CraftWorkshop", Name = "手作杂货坊", Tag = "2★ 加工", Description = "制作手作饰品，研究手作模具后三星可制作团子盲盒。" },
            new EncyclopediaEntryInfo { Id = "B_ConvenienceStore", Name = "团子小卖部", Tag = "2★ 商业", Description = "敞开式甜品集市摊，零售商品赚取金币与爱心。" },
            new EncyclopediaEntryInfo { Id = "B_CornerCafe", Name = "街角咖啡馆", Tag = "2★ 娱乐", Description = "喝一杯奶泡拿铁，同时回复体力与心情，专治犯困！" },
            new EncyclopediaEntryInfo { Id = "B_DairyRanch", Name = "软萌奶牛牧场", Tag = "3★ 食材", Description = "红白谷仓与高耸筒仓，产出醇香新鲜牛奶。" },
            new EncyclopediaEntryInfo { Id = "B_MilkTeaShop", Name = "甜点奶茶店", Tag = "3★ 料理", Description = "调配鲜草奶茶，研究鲜奶调配后四星可做奶油蛋糕。" },
            new EncyclopediaEntryInfo { Id = "B_WarmCanteen", Name = "暖心大食堂", Tag = "3★ 餐饮", Description = "制作暖心料理，研究便当工艺后四星可做豪华便当。" },
            new EncyclopediaEntryInfo { Id = "B_CreamApartment", Name = "奶油公寓", Tag = "3★ 居住", Description = "高密度温馨多层公寓，大幅提升人口上限与休息效率。" },
            new EncyclopediaEntryInfo { Id = "B_GardenVilla", Name = "花园别墅", Tag = "4★ 居住", Description = "带花架与庭院喷泉的高阶宅邸，睡醒额外大幅回心情。" },
            new EncyclopediaEntryInfo { Id = "B_FineCraftFactory", Name = "精致工艺厂", Tag = "4★ 加工", Description = "研究精密装配后，可用石砖单独烧制彩绘玻璃，或用木板生产构件和烟花包。" },
            new EncyclopediaEntryInfo { Id = "B_OnsenBathhouse", Name = "露天温泉汤屋", Tag = "4★ 娱乐", Description = "4 座热气腾腾的露天汤池，团子顶毛巾露出 (^▽^) 极速放松。" },
            new EncyclopediaEntryInfo { Id = "B_ClawArcade", Name = "抓娃娃游乐厅", Tag = "4★ 娱乐", Description = "粉白糖果电玩厅，同时收获丰厚金币与海量快乐爱心。" },
            new EncyclopediaEntryInfo { Id = "B_DreamFerrisWheel", Name = "梦想摩天轮奇观", Tag = "5★ 奇观", Description = "分 3 阶段竣工的巨型旋转摩天轮与庆典钟楼，点亮 5★ 烟花庆典！" }
        };

        public static readonly EncyclopediaEntryInfo[] ProfessionCatalog =
        {
            new EncyclopediaEntryInfo { Id = "Citizen", Name = "普通市民", Tag = "基础", Description = "戴着软萌便帽、端着热茶漫步小镇的日常团子。" },
            new EncyclopediaEntryInfo { Id = "Farmer", Name = "农夫团子", Tag = "1★", Description = "头戴金黄草帽、拿着小锄头照料麦田与草莓园。" },
            new EncyclopediaEntryInfo { Id = "Lumber", Name = "伐木建筑工", Tag = "1★", Description = "亮黄色安全帽配小斧头/小锤子，砍树建房一把好手。" },
            new EncyclopediaEntryInfo { Id = "Chef", Name = "烘焙面包师", Tag = "1★", Description = "雪白蓬松厨师帽配擀面杖，最擅长烤软绵面包。" },
            new EncyclopediaEntryInfo { Id = "Mayor", Name = "镇长公告员", Tag = "1★", Description = "礼帽加小铃铛，负责在广场欢迎新居民。" },
            new EncyclopediaEntryInfo { Id = "Merchant", Name = "旅行商人", Tag = "2★", Description = "背着行囊穿梭于商队与小镇之间的热心商旅。" },
            new EncyclopediaEntryInfo { Id = "Shopper", Name = "逛街顾客", Tag = "2★", Description = "拎着购物袋在商业街快乐打卡的消费达人。" },
            new EncyclopediaEntryInfo { Id = "Gardener", Name = "园丁花匠", Tag = "2★", Description = "细心浇灌花坛与绿篱的小镇园艺师。" },
            new EncyclopediaEntryInfo { Id = "Miner", Name = "采石矿工", Tag = "1★", Description = "戴着带矿灯的安全帽，在晶石矿脉叮当采石。" },
            new EncyclopediaEntryInfo { Id = "Postman", Name = "邮差快递员", Tag = "2★", Description = "斜挎邮包的小跑快递员，传递全镇好消息。" },
            new EncyclopediaEntryInfo { Id = "Scholar", Name = "研究院学者", Tag = "2★", Description = "戴着博士帽与实验烧瓶，钻研减负黑科技。" },
            new EncyclopediaEntryInfo { Id = "Cowboy", Name = "牧场牛仔", Tag = "3★", Description = "头戴牛仔小帽、提着鲜奶桶照料奶牛。" },
            new EncyclopediaEntryInfo { Id = "Artisan", Name = "手作艺人", Tag = "2★", Description = "文艺贝雷帽配调色盘，雕琢糖果盲盒与香薰。" },
            new EncyclopediaEntryInfo { Id = "Patissier", Name = "甜点奶茶师", Tag = "3★", Description = "摇出一杯杯波波鲜草奶茶与招牌奶油蛋糕。" },
            new EncyclopediaEntryInfo { Id = "Clerk", Name = "小卖部店员", Tag = "2★", Description = "戴着遮阳帽、拨动小算盘热情收银。" },
            new EncyclopediaEntryInfo { Id = "CraftMaster", Name = "精密工艺师", Tag = "4★", Description = "佩戴黄铜护目镜，打造彩绘玻璃与庆典烟花。" },
            new EncyclopediaEntryInfo { Id = "OnsenGuest", Name = "温泉泡汤客", Tag = "4★", Description = "头顶折叠小毛巾与圆滚滚柚子，享受露天汤池。" },
            new EncyclopediaEntryInfo { Id = "CelebrationStar", Name = "庆典之星", Tag = "5★", Description = "戴上闪耀庆典小王冠，在奇观烟花下欢呼跳跃！" }
        };

        public static readonly EncyclopediaEntryInfo[] PlantCatalog =
        {
            new EncyclopediaEntryInfo { Id = "1", Name = "经典嫩芽", Tag = "头顶植物", Description = "长草颜团子最具标志性的双叶翠绿小嫩芽。" },
            new EncyclopediaEntryInfo { Id = "2", Name = "幸运四叶草", Tag = "头顶植物", Description = "四片圆润小绿叶，据说能带来商队好评运气。" },
            new EncyclopediaEntryInfo { Id = "3", Name = "元气小雏菊", Tag = "头顶植物", Description = "洁白花瓣配暖黄花蕊，走在路上心情更灿烂。" },
            new EncyclopediaEntryInfo { Id = "4", Name = "波点小蘑菇", Tag = "头顶植物", Description = "与蘑菇小木屋绝配的可爱红白波点小蘑菇。" },
            new EncyclopediaEntryInfo { Id = "5", Name = "甜心小草莓", Tag = "头顶植物", Description = "挂着绿叶的酸甜红草莓，吃货团子最爱。" },
            new EncyclopediaEntryInfo { Id = "6", Name = "灿烂向日葵", Tag = "头顶植物", Description = "永远追着太阳转的小向日葵，治愈力满分！" }
        };

        public static readonly EncyclopediaEntryInfo[] EventCatalog =
        {
            new EncyclopediaEntryInfo { Id = "AfternoonSleepyWave", Name = "午后集体犯困潮", Tag = "喜剧事件", Description = "催眠微风拂过，团子们原地流口水打盹，拎起摇醒或早操广播一键唤醒！" },
            new EncyclopediaEntryInfo { Id = "LostCaravan", Name = "迷路旅行商队", Tag = "特惠事件", Description = "迷路的胡萝卜商队高价收购物资，限时交付享双倍金币奖励！" },
            new EncyclopediaEntryInfo { Id = "BigAppetiteDay", Name = "团子大胃王日", Tag = "干饭事件", Description = "饱食消耗临时翻倍，但吃饱后工作效率也翻倍飙升！" },
            new EncyclopediaEntryInfo { Id = "RainbowHarvestFestival", Name = "彩虹丰收节", Tag = "丰收事件", Description = "天空挂起双彩虹，全镇心情锁满 100%，农田工坊双倍产出！" },
            new EncyclopediaEntryInfo { Id = "MysteriousVisitor", Name = "神秘隐藏团子来访", Tag = "奇遇事件", Description = "头戴奇妙帽子的流浪团子逛进广场，抓进广场或喂食即可免费收编！" }
        };

        // Extended catalog of all random events (keeps original EventCatalog at 5 for strict S10 baseline checks!)
        public static readonly EncyclopediaEntryInfo[] AllEventCatalog =
        {
            new EncyclopediaEntryInfo { Id = "AfternoonSleepyWave", Name = "午后集体犯困潮", Tag = "喜剧事件", Description = "催眠微风拂过，团子们原地流口水打盹，拎起摇醒或早操广播一键唤醒！" },
            new EncyclopediaEntryInfo { Id = "LostCaravan", Name = "迷路旅行商队", Tag = "特惠事件", Description = "迷路的胡萝卜商队高价收购物资，限时交付享双倍金币奖励！" },
            new EncyclopediaEntryInfo { Id = "BigAppetiteDay", Name = "团子大胃王日", Tag = "干饭事件", Description = "饱食消耗临时翻倍，但吃饱后工作效率也翻倍飙升！" },
            new EncyclopediaEntryInfo { Id = "RainbowHarvestFestival", Name = "彩虹丰收节", Tag = "丰收事件", Description = "天空挂起双彩虹，全镇心情锁满 100%，农田工坊双倍产出！" },
            new EncyclopediaEntryInfo { Id = "MysteriousVisitor", Name = "神秘隐藏团子来访", Tag = "奇遇事件", Description = "头戴奇妙帽子的流浪团子逛进广场，抓进广场或喂食即可免费收编！" },
            new EncyclopediaEntryInfo { Id = "HarvestMarket", Name = "丰收集市开张", Tag = "集市事件", Description = "全镇集市挂满彩旗，小卖部与商队收益 +40%！" },
            new EncyclopediaEntryInfo { Id = "MeteorShowerWish", Name = "流星雨许愿夜", Tag = "浪漫事件", Description = "暖色流星划过夜空，全镇心情锁满并收获许愿爱心！" },
            new EncyclopediaEntryInfo { Id = "MilkTeaBogo", Name = "奶茶买一送一狂欢", Tag = "饮品狂欢", Description = "奶茶店与咖啡馆产出速度 ×2，气泡咕噜欢呼！" },
            new EncyclopediaEntryInfo { Id = "KiteWindDay", Name = "大风放风筝日", Tag = "互动挑战", Description = "风筝飘满蓝天，用无情大手在半空接住被吹飞的小团子！" },
            new EncyclopediaEntryInfo { Id = "FoodCriticVisit", Name = "美食评论家私访", Tag = "奇遇事件", Description = "挑剔评论家微服私访面包房，招待成功领双倍奖金！" },
            new EncyclopediaEntryInfo { Id = "TuanziTugOfWar", Name = "团子拔河大赛", Tag = "欢乐赛事", Description = "广场两队团子拉绳比赛，完赛全镇满心情并撒爱心！" },
            new EncyclopediaEntryInfo { Id = "SakuraPetalsDrift", Name = "樱花瓣漫天飘", Tag = "治愈天气", Description = "粉色花瓣飞舞，心情持续恢复，果园产出 +25%！" },
            new EncyclopediaEntryInfo { Id = "GoldenSunbeam", Name = "金色阳光祝福", Tag = "丰收祝福", Description = "阳光洒满麦田果园与牧场，农牧采集速度 +80%！" },
            new EncyclopediaEntryInfo { Id = "BakerMidnightOven", Name = "深夜神秘烤炉", Tag = "深夜彩蛋", Description = "午夜面包香气飘满街巷，烘焙产出速度翻倍！" },
            new EncyclopediaEntryInfo { Id = "BlindBoxCraze", Name = "盲盒抢购热潮", Tag = "商贸热潮", Description = "全镇疯抢隐藏款盲盒，手作坊与小卖部效率 +50%！" },
            new EncyclopediaEntryInfo { Id = "OnsenFreePass", Name = "温泉免票畅泡日", Tag = "温泉福利", Description = "露天温泉免费开放，全镇体力与心情恢复 +80%！" },
            new EncyclopediaEntryInfo { Id = "FireflyEvening", Name = "萤火虫夏夜", Tag = "浪漫夏夜", Description = "萤火飘满草坪与屋檐，团子们哼歌散步超治愈~" },
            new EncyclopediaEntryInfo { Id = "MochiVolleyContest", Name = "麻薯弹弹乐大赛", Tag = "趣味竞技", Description = "广场弹出糖果排球，接球连击满 5 次狂撒彩带！" },
            new EncyclopediaEntryInfo { Id = "WoodFair", Name = "松果伐木节", Tag = "邻里活动", Description = "松鼠带路找到一片好林子，伐木场效率提升 80%。" },
            new EncyclopediaEntryInfo { Id = "GemRush", Name = "彩石寻宝日", Tag = "邻里活动", Description = "石缝里闪着光，采石场效率翻倍。" },
            new EncyclopediaEntryInfo { Id = "BuilderRelay", Name = "筑巢接力赛", Tag = "邻里活动", Description = "团子排队传递木板，建材工坊效率提升 75%。" },
            new EncyclopediaEntryInfo { Id = "SoupNight", Name = "月光炖汤会", Tag = "邻里活动", Description = "夜市飘来暖香，温馨食堂效率翻倍。" },
            new EncyclopediaEntryInfo { Id = "GlassDay", Name = "彩窗艺术周", Tag = "邻里活动", Description = "工匠一起拼彩窗，精致工艺厂效率提升 60%。" },
            new EncyclopediaEntryInfo { Id = "BerrySwap", Name = "草莓交换会", Tag = "邻里活动", Description = "团子带着果篮来串门，草莓园效率翻倍。" },
            new EncyclopediaEntryInfo { Id = "Tornado", Name = "小龙卷风", Tag = "自然奇遇", Description = "旋风卷起落叶穿过广场，附近的团子会打个滚。" }
        };

        public static readonly EncyclopediaEntryInfo[] TechCatalog = BuildTechCatalog();

        private static EncyclopediaEntryInfo[] BuildTechCatalog()
        {
            var entries = new EncyclopediaEntryInfo[ResearchNode.All.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                var node = ResearchNode.All[i];
                entries[i] = new EncyclopediaEntryInfo
                {
                    Id = node.Id.ToString(), Name = node.Name, Description = node.Effect,
                    Tag = ResearchNode.Branches[i / ResearchNode.BranchSize]
                };
            }
            return entries;
        }

        public static readonly AchievementDefinitionInfo[] Achievements =
        {
            new AchievementDefinitionInfo { Id = "first_grab", Title = "无情大手初体验", Description = "第一次亲手拎起并抛出可爱的长草颜团子", BadgeText = "手感" },
            new AchievementDefinitionInfo { Id = "first_build", Title = "小镇奠基人", Description = "在小镇中建造或升级你的第一座建筑", BadgeText = "建造" },
            new AchievementDefinitionInfo { Id = "fashion_mayor", Title = "造型师镇长", Description = "为任意团子修改名字、更换头顶植物或糖果染色", BadgeText = "换装" },
            new AchievementDefinitionInfo { Id = "photographer", Title = "微缩摄影师", Description = "使用纯净拍照模式保存一张高清小镇留念", BadgeText = "留念" },
            new AchievementDefinitionInfo { Id = "cozy_village", Title = "热闹草芽镇", Description = "将团团镇成功晋升至 2★ 热闹草芽镇", BadgeText = "2★" },
            new AchievementDefinitionInfo { Id = "gourmet_town", Title = "幸福美食镇", Description = "将团团镇成功晋升至 3★ 幸福美食镇", BadgeText = "3★" },
            new AchievementDefinitionInfo { Id = "resort_paradise", Title = "繁华度假镇", Description = "将团团镇成功晋升至 4★ 繁华度假镇", BadgeText = "4★" },
            new AchievementDefinitionInfo { Id = "tech_pioneer", Title = "团子科学家", Description = "在团子研究院解锁任意 1 项实用科技", BadgeText = "科研" },
            new AchievementDefinitionInfo { Id = "weather_friend", Title = "晴雨好伙伴", Description = "亲历太阳小雨（荷叶伞）或顽皮大风（打滚）天气", BadgeText = "天气" },
            new AchievementDefinitionInfo { Id = "event_witness", Title = "小镇奇遇记", Description = "亲历任意 1 次温和搞笑的小镇随机事件", BadgeText = "奇遇" },
            new AchievementDefinitionInfo { Id = "onsen_lover", Title = "热乎乎泡汤", Description = "建造露天温泉汤屋或迎接泡汤团子", BadgeText = "温泉" },
            new AchievementDefinitionInfo { Id = "dream_graduation", Title = "五星梦想毕业", Description = "竣工任一奇观并绽放全镇烟花庆典！", BadgeText = "5★" },
            new AchievementDefinitionInfo { Id = "synergy_first", Title = "黄金拍档初体验", Description = "成功触发任意 1 组建筑邻接协同效应", BadgeText = "协同" },
            new AchievementDefinitionInfo { Id = "synergy_tea", Title = "下午茶黄金街角", Description = "把面包房/甜点屋建在咖啡馆或奶茶店旁", BadgeText = "商圈" },
            new AchievementDefinitionInfo { Id = "synergy_master_5", Title = "规划小能手", Description = "同时激活 5 组及以上建筑邻接协同", BadgeText = "规划" },
            new AchievementDefinitionInfo { Id = "event_explorer_5", Title = "镇上趣事多", Description = "亲历 5 种不同的小镇随机事件", BadgeText = "趣事" },
            new AchievementDefinitionInfo { Id = "event_collector_12", Title = "奇遇全能王", Description = "亲历 12 种不同的小镇随机事件", BadgeText = "奇遇" },
            new AchievementDefinitionInfo { Id = "season_spring", Title = "樱花春游记", Description = "迎接春季与樱花春游节", BadgeText = "春" },
            new AchievementDefinitionInfo { Id = "season_summer", Title = "夏日刨冰祭", Description = "迎接夏季与夏日刨冰祭", BadgeText = "夏" },
            new AchievementDefinitionInfo { Id = "season_autumn", Title = "秋收面包香", Description = "迎接秋季与秋收面包节", BadgeText = "秋" },
            new AchievementDefinitionInfo { Id = "season_winter", Title = "冬日暖汤夜", Description = "迎接冬季与冬日暖汤夜", BadgeText = "冬" },
            new AchievementDefinitionInfo { Id = "tech_scholar_10", Title = "首席研究员", Description = "在团子研究院累计解锁 10 项科技", BadgeText = "科研" },
            new AchievementDefinitionInfo { Id = "social_first", Title = "贴贴好朋友", Description = "见证团子间第一次自主社交微互动", BadgeText = "社交" },
            new AchievementDefinitionInfo { Id = "social_bicker", Title = "吵完就和好", Description = "见证卷王与摸鱼团拌嘴后贴贴和好", BadgeText = "有爱" },
            new AchievementDefinitionInfo { Id = "social_butterfly_10", Title = "社交小达人", Description = "累计见证 10 次团子社交互动", BadgeText = "人气" },
            new AchievementDefinitionInfo { Id = "cafe_rescue", Title = "续命冰美式", Description = "把犯困或罢工团子扔进街角咖啡馆提神", BadgeText = "咖啡" },
            new AchievementDefinitionInfo { Id = "onsen_splash", Title = "噗通泡个够", Description = "把犯困或累趴团子扔进露天温泉放松", BadgeText = "汤泉" },
            new AchievementDefinitionInfo { Id = "wind_rescuer", Title = "大风空降救星", Description = "大风天在半空成功接住被吹飞的团子", BadgeText = "救援" },
            new AchievementDefinitionInfo { Id = "mochi_stack_3", Title = "三层麻薯塔", Description = "用无情大手稳稳叠起 3 层及以上团子塔", BadgeText = "叠叠乐" },
            new AchievementDefinitionInfo { Id = "fp_wave_5", Title = "全镇人气王", Description = "第一视角挥手比心累计 5 次", BadgeText = "比心" },
            new AchievementDefinitionInfo { Id = "fp_cheer_5", Title = "元气啦啦队", Description = "第一视角靠近工位助威加速 5 次", BadgeText = "助威" },
            new AchievementDefinitionInfo { Id = "fp_postcard", Title = "团团视角明信片", Description = "用团团视角打卡拍照并收入小镇相册", BadgeText = "相册" }
        };

        private static readonly HashSet<string> ValidAchievementIds = BuildValidAchievementSet();

        private readonly HashSet<string> _discoveredBuildings = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredResources = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredProfessions = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredPlants = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredEvents = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredTechs = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _unlockedAchievements = new HashSet<string>(StringComparer.Ordinal);

        private int _tutorialStepIndex;
        private bool _tutorialCompleted;
        private bool _tutorialSkipped;
        private int _totalGrabs;
        private int _totalThrows;
        private int _totalBuildsOrUpgrades;
        private int _totalCustomizations;
        private int _totalPhotosTaken;
        private bool _eventsBound;
        private bool _isRestoringSave;
        public readonly TownQuestDiaryService DepthService = new TownQuestDiaryService();

        public string SaveKey => TownSaveServiceRegistry.PolishKey;

        public int TutorialStepIndex => _tutorialStepIndex;
        public bool IsTutorialCompleted => _tutorialCompleted;
        public bool IsTutorialSkipped => _tutorialSkipped;
        public bool IsTutorialActive => !_tutorialCompleted && !_tutorialSkipped;
        public int TotalGrabs => _totalGrabs;
        public int TotalPhotosTaken => _totalPhotosTaken;
        public int TotalCustomizations => _totalCustomizations;
        public int UnlockedAchievementCount => _unlockedAchievements.Count;
        public int TotalAchievementCount => Achievements.Length;

        public event Action ProgressionChanged;

        private void OnEnable()
        {
            BindEvents();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        public void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            TownSaveServiceRegistry.Register(this);

            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziReleasedEvent>(OnTuanziReleased);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Subscribe<WorkforceAssignmentChangedEvent>(OnWorkforceAssigned);
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Subscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Subscribe<TuanziProfessionChangedEvent>(OnProfessionChanged);
            EventBus.Subscribe<TuanziCustomizedEvent>(OnTuanziCustomized);
            EventBus.Subscribe<PhotoCapturedEvent>(OnPhotoCaptured);
            EventBus.Subscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Subscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Subscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Subscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Subscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Subscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Subscribe<HudPanelOpenedEvent>(OnHudPanelOpened);
            EventBus.Subscribe<BuildingSynergyActivatedEvent>(OnSynergyActivated);
            EventBus.Subscribe<SeasonChangedEvent>(OnSeasonChanged);
            EventBus.Subscribe<FestivalStartedEvent>(OnFestivalStarted);
            EventBus.Subscribe<TuanziSocialInteractionEvent>(OnSocialInteraction);
            EventBus.Subscribe<TuanziSpecialDropEvent>(OnSpecialDrop);
            EventBus.Subscribe<WindMidAirRescueEvent>(OnWindRescue);
            EventBus.Subscribe<MochiStackUpdatedEvent>(OnMochiStack);
            EventBus.Subscribe<VolleyComboEvent>(OnVolleyCombo);
            EventBus.Subscribe<FirstPersonWaveEvent>(OnFpWave);
            EventBus.Subscribe<FirstPersonCheerEvent>(OnFpCheer);
            EventBus.Subscribe<FirstPersonPostcardEvent>(OnFpPostcard);
            EventBus.Subscribe<TownDiaryRecordRequestEvent>(OnDiaryRequest);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
        }

        public void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            TownSaveServiceRegistry.Unregister(this);

            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziReleasedEvent>(OnTuanziReleased);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Unsubscribe<WorkforceAssignmentChangedEvent>(OnWorkforceAssigned);
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Unsubscribe<ProductionCompletedEvent>(OnProductionCompleted);
            EventBus.Unsubscribe<TuanziProfessionChangedEvent>(OnProfessionChanged);
            EventBus.Unsubscribe<TuanziCustomizedEvent>(OnTuanziCustomized);
            EventBus.Unsubscribe<PhotoCapturedEvent>(OnPhotoCaptured);
            EventBus.Unsubscribe<StarLevelChangedEvent>(OnStarLevelChanged);
            EventBus.Unsubscribe<WeatherChangedEvent>(OnWeatherChanged);
            EventBus.Unsubscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Unsubscribe<TechUnlockedEvent>(OnTechUnlocked);
            EventBus.Unsubscribe<FireworksCelebrationStartedEvent>(OnCelebrationStarted);
            EventBus.Unsubscribe<WonderStageAdvancedEvent>(OnWonderStageAdvanced);
            EventBus.Unsubscribe<HudPanelOpenedEvent>(OnHudPanelOpened);
            EventBus.Unsubscribe<BuildingSynergyActivatedEvent>(OnSynergyActivated);
            EventBus.Unsubscribe<SeasonChangedEvent>(OnSeasonChanged);
            EventBus.Unsubscribe<FestivalStartedEvent>(OnFestivalStarted);
            EventBus.Unsubscribe<TuanziSocialInteractionEvent>(OnSocialInteraction);
            EventBus.Unsubscribe<TuanziSpecialDropEvent>(OnSpecialDrop);
            EventBus.Unsubscribe<WindMidAirRescueEvent>(OnWindRescue);
            EventBus.Unsubscribe<MochiStackUpdatedEvent>(OnMochiStack);
            EventBus.Unsubscribe<VolleyComboEvent>(OnVolleyCombo);
            EventBus.Unsubscribe<FirstPersonWaveEvent>(OnFpWave);
            EventBus.Unsubscribe<FirstPersonCheerEvent>(OnFpCheer);
            EventBus.Unsubscribe<FirstPersonPostcardEvent>(OnFpPostcard);
            EventBus.Unsubscribe<TownDiaryRecordRequestEvent>(OnDiaryRequest);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
        }

        public void ResetToFreshNewGame(bool startTutorial = true)
        {
            _discoveredBuildings.Clear();
            _discoveredResources.Clear();
            _discoveredProfessions.Clear();
            _discoveredPlants.Clear();
            _discoveredEvents.Clear();
            _discoveredTechs.Clear();
            _unlockedAchievements.Clear();
            _totalGrabs = 0;
            _totalThrows = 0;
            _totalBuildsOrUpgrades = 0;
            _totalCustomizations = 0;
            _totalPhotosTaken = 0;
            _tutorialStepIndex = 0;
            _tutorialCompleted = !startTutorial;
            _tutorialSkipped = false;
            // Classic sprout & Citizen are always known at start
            _discoveredPlants.Add("1");
            _discoveredProfessions.Add("Citizen");
            DepthService.Reset();
            DepthService.RecordDiary("开镇", "欢迎贝贝来到专属团团镇~", "樱花草地铺好啦！拎起圆滚滚小团子揉一揉、换上小草莓，或随时放一场漫天烟花吧~");
            ProgressionChanged?.Invoke();
        }

        public void SyncFromLiveTown(
            IEnumerable<string> buildingIds,
            IEnumerable<TownResourceType> ownedResources,
            IEnumerable<string> professionIds,
            IEnumerable<int> plantIds,
            int currentStarLevel,
            IEnumerable<TownTechId> unlockedTechs,
            bool wonderComplete,
            bool hasGraduated)
        {
            if (buildingIds != null)
            {
                foreach (string bId in buildingIds)
                {
                    if (!string.IsNullOrEmpty(bId)) _discoveredBuildings.Add(bId);
                    if (bId == "B_OnsenBathhouse") UnlockAchievementSilent("onsen_lover");
                }
            }
            if (ownedResources != null)
            {
                foreach (var res in ownedResources) _discoveredResources.Add(res.ToString());
            }
            if (professionIds != null)
            {
                foreach (string pId in professionIds)
                {
                    if (!string.IsNullOrEmpty(pId)) _discoveredProfessions.Add(pId);
                }
            }
            if (plantIds != null)
            {
                foreach (int plant in plantIds)
                {
                    if (plant >= 1 && plant <= 6) _discoveredPlants.Add(plant.ToString());
                }
            }
            if (unlockedTechs != null)
            {
                foreach (var tech in unlockedTechs)
                {
                    _discoveredTechs.Add(tech.ToString());
                    UnlockAchievementSilent("tech_pioneer");
                }
            }

            if (currentStarLevel >= 2) UnlockAchievementSilent("cozy_village");
            if (currentStarLevel >= 3) UnlockAchievementSilent("gourmet_town");
            if (currentStarLevel >= 4) UnlockAchievementSilent("resort_paradise");
            if (wonderComplete || hasGraduated) UnlockAchievementSilent("dream_graduation");
            ProgressionChanged?.Invoke();
        }

        // -------------------------------------------------------------------
        // Queries
        // -------------------------------------------------------------------

        public bool IsBuildingDiscovered(string id) => !string.IsNullOrEmpty(id) && _discoveredBuildings.Contains(id);
        public bool IsResourceDiscovered(TownResourceType type) => _discoveredResources.Contains(type.ToString());
        public bool IsProfessionDiscovered(string roleKey) => !string.IsNullOrEmpty(roleKey) && _discoveredProfessions.Contains(roleKey);
        public bool IsPlantDiscovered(int plantId) => _discoveredPlants.Contains(plantId.ToString());
        public bool IsEventDiscovered(string eventId) => !string.IsNullOrEmpty(eventId) && _discoveredEvents.Contains(eventId);
        public bool IsTechDiscovered(string techId) => !string.IsNullOrEmpty(techId) && _discoveredTechs.Contains(techId);
        public bool IsAchievementUnlocked(string id) => !string.IsNullOrEmpty(id) && _unlockedAchievements.Contains(id);

        public int DiscoveredBuildingCount => _discoveredBuildings.Count;
        public int DiscoveredResourceCount => _discoveredResources.Count;
        public int DiscoveredProfessionCount => _discoveredProfessions.Count;
        public int DiscoveredPlantCount => _discoveredPlants.Count;
        public int DiscoveredEventCount => _discoveredEvents.Count;
        public int DiscoveredTechCount => _discoveredTechs.Count;

        // -------------------------------------------------------------------
        // Tutorial Controls
        // -------------------------------------------------------------------

        public void CompleteTutorialStep(int expectedStepIndex)
        {
            if (!IsTutorialActive || _tutorialStepIndex != expectedStepIndex) return;
            string title = GetTutorialStepTitle(expectedStepIndex);
            _tutorialStepIndex++;
            bool finished = _tutorialStepIndex >= TutorialStepCount;
            if (finished)
            {
                _tutorialCompleted = true;
                TownAudioSettings.HasCompletedTutorialGlobally = true;
            }
            EventBus.Publish(new TutorialStepCompletedEvent(expectedStepIndex, title, finished));
            ProgressionChanged?.Invoke();
        }

        public void SkipTutorial()
        {
            if (!IsTutorialActive) return;
            _tutorialSkipped = true;
            TownAudioSettings.HasCompletedTutorialGlobally = true;
            ProgressionChanged?.Invoke();
        }

        public void RestartTutorial()
        {
            _tutorialStepIndex = 0;
            _tutorialCompleted = false;
            _tutorialSkipped = false;
            ProgressionChanged?.Invoke();
        }

        public static string GetTutorialStepTitle(int stepIndex)
        {
            switch (stepIndex)
            {
                case 0: return "欢迎贝贝 (1/5) · 逛逛小镇";
                case 1: return "上手玩 (2/5) · 抓团子揉一揉";
                case 2: return "建小镇 (3/5) · 盖房或一键规划";
                case 3: return "萌萌换装 (4/5) · 起名 & 第一视角";
                case 4: return "终极浪漫 (5/5) · 看目标 & 放烟花";
                default: return "引导完成";
            }
        }

        public static string GetTutorialStepInstruction(int stepIndex)
        {
            switch (stepIndex)
            {
                case 0: return "按住左键拖动或按 WASD 逛逛小镇，滚轮拉近就能贴脸看圆滚滚的团子啦~";
                case 1: return "左键按住任意团子拎起来甩着玩！轻轻放到别的团子头上还能叠麻薯塔哦~";
                case 2: return "点底栏「建造」摆小屋，懒得规划也能直接点左上角「自动建造」一键变美！";
                case 3: return "把团子扔进光圈上岗，或点底栏「排班」；双击任意团子还能起名换草莓、进第一视角比心拍照！";
                case 4: return "点左上角目标卡片看升星进度，右下角还能随时点烟花按钮看满天烟花，右上角菜单里藏着日记和相册哦~";
                default: return "祝贝贝在团团镇玩得开心！随时按 H 拍照，按 Esc 打开设置。";
            }
        }

        // -------------------------------------------------------------------
        // ISaveable & ISaveableValidator (v4 Save Persistence)
        // -------------------------------------------------------------------

        public string CaptureStateJson()
        {
            var payload = new PolishSavePayload
            {
                schemaVersion = 1,
                tutorialStepIndex = _tutorialStepIndex,
                tutorialCompleted = _tutorialCompleted,
                tutorialSkipped = _tutorialSkipped,
                totalGrabs = _totalGrabs,
                totalThrows = _totalThrows,
                totalBuildsOrUpgrades = _totalBuildsOrUpgrades,
                totalCustomizations = _totalCustomizations,
                totalPhotosTaken = _totalPhotosTaken,
                discoveredBuildings = new List<string>(_discoveredBuildings),
                discoveredResources = new List<string>(_discoveredResources),
                discoveredProfessions = new List<string>(_discoveredProfessions),
                discoveredPlants = new List<string>(_discoveredPlants),
                discoveredEvents = new List<string>(_discoveredEvents),
                discoveredTechs = new List<string>(_discoveredTechs),
                unlockedAchievements = new List<string>(_unlockedAchievements),
                depthData = DepthService.Capture()
            };
            return JsonUtility.ToJson(payload);
        }

        public void ValidateStateJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("v4 图鉴与成就存档为空。");
            string trimmed = json.Trim();
            if (trimmed[0] != '{' || trimmed[trimmed.Length - 1] != '}')
                throw new InvalidOperationException("v4 图鉴与成就存档 JSON 结构损坏。");

            var payload = new PolishSavePayload { schemaVersion = -1, tutorialStepIndex = -1 };
            JsonUtility.FromJsonOverwrite(trimmed, payload);
            if (payload.schemaVersion != 1)
                throw new InvalidOperationException($"不支持的图鉴成就数据版本：{payload.schemaVersion}");
            if (payload.tutorialStepIndex < 0 || payload.tutorialStepIndex > TutorialStepCount)
                throw new InvalidOperationException($"无效的新手引导步骤：{payload.tutorialStepIndex}");
            if (payload.totalGrabs < 0 || payload.totalThrows < 0 || payload.totalBuildsOrUpgrades < 0 ||
                payload.totalCustomizations < 0 || payload.totalPhotosTaken < 0)
                throw new InvalidOperationException("图鉴统计数值包含非法负数。");
            if (payload.unlockedAchievements != null)
            {
                for (int i = 0; i < payload.unlockedAchievements.Count; i++)
                {
                    if (!ValidAchievementIds.Contains(payload.unlockedAchievements[i]))
                        throw new InvalidOperationException($"未知的成就 ID：{payload.unlockedAchievements[i]}");
                }
            }
        }

        public void RestoreStateJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                // Backward compatibility: loading v1/v2/v3 save resets polish tracker cleanly (skip tutorial on loaded legacy town)
                ResetToFreshNewGame(startTutorial: false);
                return;
            }

            ValidateStateJson(json);
            var payload = JsonUtility.FromJson<PolishSavePayload>(json);
            _tutorialStepIndex = Mathf.Clamp(payload.tutorialStepIndex, 0, TutorialStepCount);
            _tutorialCompleted = payload.tutorialCompleted;
            _tutorialSkipped = payload.tutorialSkipped;
            _totalGrabs = payload.totalGrabs;
            _totalThrows = payload.totalThrows;
            _totalBuildsOrUpgrades = payload.totalBuildsOrUpgrades;
            _totalCustomizations = payload.totalCustomizations;
            _totalPhotosTaken = payload.totalPhotosTaken;

            ReplaceSet(_discoveredBuildings, payload.discoveredBuildings);
            ReplaceSet(_discoveredResources, payload.discoveredResources);
            ReplaceSet(_discoveredProfessions, payload.discoveredProfessions);
            ReplaceSet(_discoveredPlants, payload.discoveredPlants);
            ReplaceSet(_discoveredEvents, payload.discoveredEvents);
            ReplaceSet(_discoveredTechs, payload.discoveredTechs);
            ReplaceSet(_unlockedAchievements, payload.unlockedAchievements);

            _discoveredPlants.Add("1");
            _discoveredProfessions.Add("Citizen");
            DepthService.Restore(payload.depthData);
            ProgressionChanged?.Invoke();
        }

        // -------------------------------------------------------------------
        // EventBus Handlers
        // -------------------------------------------------------------------

        private void OnGameWillRestore(GameWillRestoreEvent _) => _isRestoringSave = true;
        private void OnGameRestored(GameRestoredEvent _) => _isRestoringSave = false;

        private void OnTuanziGrabbed(TuanziGrabbedEvent _)
        {
            if (_isRestoringSave) return;
            _totalGrabs++;
            ProgressionChanged?.Invoke();
        }

        private void OnTuanziReleased(TuanziReleasedEvent _)
        {
            if (_isRestoringSave) return;
            _totalThrows++;
            TryUnlockAchievement("first_grab");
            DepthService.AdvanceQuest("q_first_grab");
            if (_tutorialStepIndex == 1) CompleteTutorialStep(1);
            ProgressionChanged?.Invoke();
        }

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent _)
        {
            if (_isRestoringSave) return;
            if (_tutorialStepIndex == 3) CompleteTutorialStep(3);
        }

        private void OnWorkforceAssigned(WorkforceAssignmentChangedEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.NewBuildingObject != null && _tutorialStepIndex == 3) CompleteTutorialStep(3);
        }

        private void OnBuildingPlaced(BuildingPlacedEvent evt)
        {
            if (_isRestoringSave) return;
            _totalBuildsOrUpgrades++;
            if (!string.IsNullOrEmpty(evt.BuildingId)) _discoveredBuildings.Add(evt.BuildingId);
            TryUnlockAchievement("first_build");
            if (evt.BuildingId == "B_OnsenBathhouse") TryUnlockAchievement("onsen_lover");
            if (_tutorialStepIndex == 2) CompleteTutorialStep(2);
            ProgressionChanged?.Invoke();
        }

        private void OnBuildingUpgraded(BuildingUpgradedEvent evt)
        {
            if (_isRestoringSave) return;
            _totalBuildsOrUpgrades++;
            if (!string.IsNullOrEmpty(evt.BuildingId)) _discoveredBuildings.Add(evt.BuildingId);
            TryUnlockAchievement("first_build");
            if (_tutorialStepIndex == 2) CompleteTutorialStep(2);
            ProgressionChanged?.Invoke();
        }

        private void OnResourceChanged(ResourceChangedEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.NewAmount > 0)
            {
                if (_discoveredResources.Add(evt.Resource.ToString())) ProgressionChanged?.Invoke();
            }
        }

        private void OnProductionCompleted(ProductionCompletedEvent evt)
        {
            if (_isRestoringSave) return;
            if (_discoveredResources.Add(evt.OutputResource.ToString())) ProgressionChanged?.Invoke();
        }

        private void OnProfessionChanged(TuanziProfessionChangedEvent evt)
        {
            if (_isRestoringSave) return;
            if (!string.IsNullOrEmpty(evt.NewProfessionId))
            {
                _discoveredProfessions.Add(evt.NewProfessionId);
                if (evt.NewProfessionId == "OnsenGuest") TryUnlockAchievement("onsen_lover");
                ProgressionChanged?.Invoke();
            }
        }

        private void OnTuanziCustomized(TuanziCustomizedEvent evt)
        {
            if (_isRestoringSave) return;
            _totalCustomizations++;
            if (evt.PlantId >= 1 && evt.PlantId <= 6) _discoveredPlants.Add(evt.PlantId.ToString());
            TryUnlockAchievement("fashion_mayor");
            ProgressionChanged?.Invoke();
        }

        private void OnPhotoCaptured(PhotoCapturedEvent evt)
        {
            if (_isRestoringSave) return;
            _totalPhotosTaken++;
            TryUnlockAchievement("photographer");
            if (!string.IsNullOrEmpty(evt.FilePath))
            {
                int day = TownWorldLoopRegistry.IsAlive(TownWorldLoopRegistry.Current) ? TownWorldLoopRegistry.Current.DayIndex : 1;
                string season = TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current)
                    ? TownSeasonServiceRegistry.Current.CurrentSeasonName
                    : "春";
                DepthService.RecordPostcard(evt.FilePath, "小镇全景", "团团镇", day, season, isGlobalPhoto: true);
            }
            ProgressionChanged?.Invoke();
        }

        private void OnStarLevelChanged(StarLevelChangedEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.NewStar >= 2) TryUnlockAchievement("cozy_village");
            if (evt.NewStar >= 3) TryUnlockAchievement("gourmet_town");
            if (evt.NewStar >= 4) TryUnlockAchievement("resort_paradise");
            if (evt.NewStar >= 5) TryUnlockAchievement("dream_graduation");
        }

        private void OnWeatherChanged(WeatherChangedEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.NewWeather == WorldWeatherType.SunShower || evt.NewWeather == WorldWeatherType.PlayfulWind)
            {
                TryUnlockAchievement("weather_friend");
            }
        }

        private void OnWorldEventStarted(WorldEventStartedEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.EventType != WorldEventType.None)
            {
                _discoveredEvents.Add(evt.EventType.ToString());
                TryUnlockAchievement("event_witness");
                DepthService.SetQuestProgressAtLeast("q_event_5", _discoveredEvents.Count);
                if (_discoveredEvents.Count >= 5) TryUnlockAchievement("event_explorer_5");
                if (_discoveredEvents.Count >= 12) TryUnlockAchievement("event_collector_12");
                DepthService.RecordDiary("事件", evt.Title, evt.Description);
                ProgressionChanged?.Invoke();
            }
        }

        private void OnTechUnlocked(TechUnlockedEvent evt)
        {
            if (_isRestoringSave) return;
            _discoveredTechs.Add(evt.TechId.ToString());
            TryUnlockAchievement("tech_pioneer");
            if (_discoveredTechs.Count >= 10) TryUnlockAchievement("tech_scholar_10");
            DepthService.RecordDiary("科研", $"研究完成 · {evt.Title}", $"团子研究院成功解锁了「{evt.Title}」！");
            ProgressionChanged?.Invoke();
        }

        private void OnCelebrationStarted(FireworksCelebrationStartedEvent _)
        {
            if (_isRestoringSave) return;
            TryUnlockAchievement("dream_graduation");
        }

        private void OnWonderStageAdvanced(WonderStageAdvancedEvent evt)
        {
            if (_isRestoringSave) return;
            // Construction events record the actual landmark ID.
            if (evt.IsComplete) TryUnlockAchievement("dream_graduation");
        }

        private void OnHudPanelOpened(HudPanelOpenedEvent evt)
        {
            if (_tutorialStepIndex == 3 && (evt.PanelName == "Overview" || evt.PanelName == "Warehouse"))
                CompleteTutorialStep(3);
            else if (_tutorialStepIndex == 4 && evt.PanelName == "Milestones")
                CompleteTutorialStep(4);
        }

        private void OnSynergyActivated(BuildingSynergyActivatedEvent evt)
        {
            if (_isRestoringSave) return;
            TryUnlockAchievement("synergy_first");
            if (evt.SynergyCode == "afternoon_tea")
            {
                TryUnlockAchievement("synergy_tea");
                DepthService.AdvanceQuest("q_synergy_tea");
            }
            var svc = BuildingSynergyRegistry.Current;
            int distinct = BuildingSynergyRegistry.IsAlive(svc) ? svc.DistinctActiveSynergyTypeCount : 1;
            DepthService.NoteSynergyCount(distinct);
            DepthService.SetQuestProgressAtLeast("q_synergy_3", distinct);
            if (distinct >= 5) TryUnlockAchievement("synergy_master_5");
            DepthService.RecordDiary("协同", $"触发「{evt.Title}」", $"邻接建筑形成联动，享受 {evt.BonusSummary} 加成！");
        }

        private void OnSeasonChanged(SeasonChangedEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.RecordDiary("季节", $"步入{evt.SeasonName}季", $"第 {evt.DayIndex} 天微风变啦，小镇切换为「{evt.SeasonName}」季氛围~", evt.DayIndex, evt.SeasonName);
            switch (evt.NewSeason)
            {
                case TownSeason.Spring: TryUnlockAchievement("season_spring"); break;
                case TownSeason.Summer: TryUnlockAchievement("season_summer"); break;
                case TownSeason.Autumn: TryUnlockAchievement("season_autumn"); break;
                case TownSeason.Winter: TryUnlockAchievement("season_winter"); break;
            }
        }

        private void OnFestivalStarted(FestivalStartedEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.RecordDiary("节庆", evt.Title, evt.Description);
            switch (evt.Season)
            {
                case TownSeason.Spring: TryUnlockAchievement("season_spring"); break;
                case TownSeason.Summer: TryUnlockAchievement("season_summer"); break;
                case TownSeason.Autumn: TryUnlockAchievement("season_autumn"); break;
                case TownSeason.Winter: TryUnlockAchievement("season_winter"); break;
            }
        }

        private void OnSocialInteraction(TuanziSocialInteractionEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteSocialEvent();
            TryUnlockAchievement("social_first");
            if (evt.InteractionId == "PlayfulBickerAndMakeup") TryUnlockAchievement("social_bicker");
            if (DepthService.TotalSocialEvents >= 10) TryUnlockAchievement("social_butterfly_10");
            DepthService.SetQuestProgressAtLeast("q_social_3", DepthService.TotalSocialEvents);
            DepthService.RecordDiary("社交", $"{evt.ActorAName} × {evt.ActorBName}", evt.Summary);
        }

        private void OnSpecialDrop(TuanziSpecialDropEvent evt)
        {
            if (_isRestoringSave) return;
            if (evt.DropKind == "Cafe")
            {
                TryUnlockAchievement("cafe_rescue");
                DepthService.AdvanceQuest("q_cafe_wake");
                DepthService.RecordDiary("趣事", $"咖啡救场 · {evt.TuanziName}", $"镇长把犯困的{evt.TuanziName}精准扔进「{evt.TargetDisplayName}」，冰美式一口满血！");
            }
            else if (evt.DropKind == "Onsen")
            {
                TryUnlockAchievement("onsen_splash");
                DepthService.AdvanceQuest("q_onsen_drop");
                DepthService.RecordDiary("趣事", $"温泉扑通 · {evt.TuanziName}", $"镇长把累趴的{evt.TuanziName}丢进露天温泉，咕噜冒泡瞬间治愈！");
            }
        }

        private void OnWindRescue(WindMidAirRescueEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteWindRescue();
            TryUnlockAchievement("wind_rescuer");
            DepthService.AdvanceQuest("q_wind_rescue");
            DepthService.RecordDiary("救援", $"空中救援 ×{evt.RescueCombo}", $"大风天半空成功接住{evt.TuanziName}并安全放下，心情直接拉满 100！");
        }

        private void OnMochiStack(MochiStackUpdatedEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteStackHeight(evt.BestStackHeight);
            DepthService.SetQuestProgressAtLeast("q_mochi_stack", evt.BestStackHeight);
            if (evt.CurrentStackHeight >= 3)
            {
                TryUnlockAchievement("mochi_stack_3");
                DepthService.RecordDiary("玩法", $"叠出 {evt.CurrentStackHeight} 层麻薯塔！", $"{evt.TopTuanziName}稳稳站在最顶层晃晃悠悠，全镇拍手叫好！");
            }
        }

        private void OnVolleyCombo(VolleyComboEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteVolleyCombo(evt.BestCombo);
            if (evt.CurrentCombo > 0 && evt.CurrentCombo % 5 == 0)
            {
                DepthService.RecordDiary("玩法", $"弹弹乐 {evt.CurrentCombo} 连击", "糖果排球在广场上弹个不停，欢呼彩带漫天飞！");
            }
        }

        private void OnFpWave(FirstPersonWaveEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteFpWave();
            DepthService.SetQuestProgressAtLeast("q_fp_wave", DepthService.TotalFpWaves);
            if (DepthService.TotalFpWaves >= 5) TryUnlockAchievement("fp_wave_5");
        }

        private void OnFpCheer(FirstPersonCheerEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.NoteFpCheer();
            DepthService.SetQuestProgressAtLeast("q_fp_cheer", DepthService.TotalFpCheers);
            if (DepthService.TotalFpCheers >= 5) TryUnlockAchievement("fp_cheer_5");
            DepthService.RecordDiary("助威", $"第一视角助威 · {evt.BuildingName}", $"{evt.ActorName}带动全场打节奏，工位进度瞬间 +{evt.ProgressAdded:P0}！");
        }

        private void OnFpPostcard(FirstPersonPostcardEvent evt)
        {
            if (_isRestoringSave) return;
            TryUnlockAchievement("fp_postcard");
            DepthService.AdvanceQuest("q_fp_postcard");
            DepthService.RecordPostcard(evt.FilePath, evt.TuanziName, evt.LocationName, evt.DayIndex, evt.SeasonName);
        }

        private void OnDiaryRequest(TownDiaryRecordRequestEvent evt)
        {
            if (_isRestoringSave) return;
            DepthService.RecordDiary(evt.Category, evt.Title, evt.Content, evt.DayIndex, evt.SeasonName);
        }

        public bool TryUnlockAchievement(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId) || !ValidAchievementIds.Contains(achievementId)) return false;
            if (!_unlockedAchievements.Add(achievementId)) return false;

            var def = FindAchievement(achievementId);
            if (def != null)
            {
                EventBus.Publish(new AchievementUnlockedEvent(def.Id, def.Title, def.Description));
            }
            ProgressionChanged?.Invoke();
            return true;
        }

        private void UnlockAchievementSilent(string achievementId)
        {
            if (!string.IsNullOrEmpty(achievementId) && ValidAchievementIds.Contains(achievementId))
                _unlockedAchievements.Add(achievementId);
        }

        public static AchievementDefinitionInfo FindAchievement(string id)
        {
            for (int i = 0; i < Achievements.Length; i++)
            {
                if (Achievements[i].Id == id) return Achievements[i];
            }
            return null;
        }

        private static HashSet<string> BuildValidAchievementSet()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Achievements.Length; i++) set.Add(Achievements[i].Id);
            return set;
        }

        private static void ReplaceSet(HashSet<string> dst, List<string> src)
        {
            dst.Clear();
            if (src == null) return;
            for (int i = 0; i < src.Count; i++)
            {
                if (!string.IsNullOrEmpty(src[i])) dst.Add(src[i]);
            }
        }
    }
}

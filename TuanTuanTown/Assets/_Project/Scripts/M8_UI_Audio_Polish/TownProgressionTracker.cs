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
    /// Tracks Town Encyclopedia (Buildings, Resources, 18 Professions, 6 Head Plants, 5 Events, 4 Techs),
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
        }

        // Static Encyclopedia catalogs (full 22 buildings, 19 resources, 18 professions, 6 plants, 5 events, 4 techs)
        public static readonly EncyclopediaEntryInfo[] BuildingCatalog =
        {
            new EncyclopediaEntryInfo { Id = "B_TownPlaza", Name = "镇长广场", Tag = "1★ 核心", Description = "招募可爱新团子、查看星级考核与拉响集合铃的温馨地标。" },
            new EncyclopediaEntryInfo { Id = "B_TuanziWarehouse", Name = "团子仓库", Tag = "1★ 核心", Description = "扩容全镇物资上限的拱顶重木货运库。" },
            new EncyclopediaEntryInfo { Id = "B_MushroomCottage", Name = "蘑菇小木屋", Tag = "1★ 居住", Description = "红白波点蘑菇屋顶，团子困倦时回屋香甜补觉。" },
            new EncyclopediaEntryInfo { Id = "B_LumberCamp", Name = "伐木营地", Tag = "1★ 采集", Description = "采集原木建材的林间营地，安全帽团子叮当干活。" },
            new EncyclopediaEntryInfo { Id = "B_StoneQuarry", Name = "采石小站", Tag = "1★ 采集", Description = "开采闪亮晶石与石块的三阶露天矿场。" },
            new EncyclopediaEntryInfo { Id = "B_WheatFarm", Name = "麦田农场", Tag = "1★ 食材", Description = "金黄麦浪随风起伏，太阳小雨天产出速度 +50%。" },
            new EncyclopediaEntryInfo { Id = "B_CozyBakery", Name = "温馨面包房", Tag = "1★ 料理", Description = "把小麦烘烤成香气扑鼻的软绵面包，兼作自助餐点。" },
            new EncyclopediaEntryInfo { Id = "B_ResearchInstitute", Name = "团子研究院", Tag = "2★ 科研", Description = "圆顶天文台与实验室，解锁 4 项实用减负科技。" },
            new EncyclopediaEntryInfo { Id = "B_StrawberryOrchard", Name = "草莓果园", Tag = "2★ 食材", Description = "玻璃阳光温室与红彤彤阶梯草莓田。" },
            new EncyclopediaEntryInfo { Id = "B_MaterialWorkshop", Name = "建材加工坊", Tag = "2★ 加工", Description = "把原木与石块精加工为木板与石砖。" },
            new EncyclopediaEntryInfo { Id = "B_CraftWorkshop", Name = "手作杂货坊", Tag = "2★ 加工", Description = "制作手工草编饰品、香薰蜡烛与盲盒玩偶的画室工坊。" },
            new EncyclopediaEntryInfo { Id = "B_ConvenienceStore", Name = "团子小卖部", Tag = "2★ 商业", Description = "敞开式甜品集市摊，零售商品赚取金币与爱心。" },
            new EncyclopediaEntryInfo { Id = "B_CornerCafe", Name = "街角咖啡馆", Tag = "2★ 娱乐", Description = "喝一杯奶泡拿铁，同时回复体力与心情，专治犯困！" },
            new EncyclopediaEntryInfo { Id = "B_DairyRanch", Name = "软萌奶牛牧场", Tag = "3★ 食材", Description = "红白谷仓与高耸筒仓，产出醇香新鲜牛奶。" },
            new EncyclopediaEntryInfo { Id = "B_MilkTeaShop", Name = "甜点奶茶店", Tag = "3★ 料理", Description = "波浪奶油糖霜檐下，调配鲜草奶茶与招牌奶油蛋糕。" },
            new EncyclopediaEntryInfo { Id = "B_WarmCanteen", Name = "暖心大食堂", Tag = "3★ 餐饮", Description = "宽敞重木大食堂，热气腾腾的暖心料理与大福便当。" },
            new EncyclopediaEntryInfo { Id = "B_CreamApartment", Name = "奶油公寓", Tag = "3★ 居住", Description = "高密度温馨多层公寓，大幅提升人口上限与休息效率。" },
            new EncyclopediaEntryInfo { Id = "B_GardenVilla", Name = "花园别墅", Tag = "4★ 居住", Description = "带花架与庭院喷泉的高阶宅邸，睡醒额外大幅回心情。" },
            new EncyclopediaEntryInfo { Id = "B_FineCraftFactory", Name = "精致工艺厂", Tag = "4★ 加工", Description = "生产彩绘玻璃、精致构件与庆典烟花包的精工坊。" },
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
            new EncyclopediaEntryInfo { Id = "CelebrationStar", Name = "庆典之星", Tag = "5★", Description = "戴上闪耀庆典小王冠，在摩天轮烟花下欢呼跳跃！" }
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

        public static readonly EncyclopediaEntryInfo[] TechCatalog =
        {
            new EncyclopediaEntryInfo { Id = "PavedRoadBoost", Name = "铺路提速", Tag = "2★ 科技", Description = "团子走在铺好的道路上移动速度额外提升 +30%。" },
            new EncyclopediaEntryInfo { Id = "HandcartHaul", Name = "搬运小推车", Tag = "3★ 科技", Description = "工坊与农场单次搬运与产出效率提升至 ×2！" },
            new EncyclopediaEntryInfo { Id = "WakeupMegaphone", Name = "早操唤醒广播喇叭", Tag = "3★ 科技", Description = "一键播放欢快早操号角，唤醒全镇摸鱼打盹与罢工的团子！" },
            new EncyclopediaEntryInfo { Id = "SmartAutoSchedule", Name = "智能自动排班表", Tag = "4★ 科技", Description = "自动为空缺岗位调派空闲团子，轻松管理百人大镇！" }
        };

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
            new AchievementDefinitionInfo { Id = "dream_graduation", Title = "五星梦想毕业", Description = "竣工 5★ 梦想摩天轮奇观并绽放全镇烟花庆典！", BadgeText = "5★" }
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
                case 0: return "步骤 1/5 · 熟悉微缩视角";
                case 1: return "步骤 2/5 · 体验无情大手";
                case 2: return "步骤 3/5 · 建造或升级建筑";
                case 3: return "步骤 4/5 · 排班与查看物资";
                case 4: return "步骤 5/5 · 开启五星梦想之旅";
                default: return "引导完成";
            }
        }

        public static string GetTutorialStepInstruction(int stepIndex)
        {
            switch (stepIndex)
            {
                case 0: return "按住鼠标左键拖拽或按 WASD 平移小镇，滚动鼠标滚轮拉近欣赏圆滚滚的团子吧~";
                case 1: return "用鼠标左键拎起任意一只团子，轻轻甩手抛出看它 Q 弹落地！";
                case 2: return "在底部建造栏挑选一座建筑摆到空地上，或点击已有建筑进行升级。";
                case 3: return "把团子扔进建筑光圈上岗，或点顶部「排班 / 仓库」统筹小镇物资。";
                case 4: return "点顶部「目标」查看 1★→5★ 晋升条件，最终建成梦想摩天轮放烟花！";
                default: return "祝镇长在团团镇玩得开心！随时按 H 拍照留念，按 Esc 打开设置。";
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
                unlockedAchievements = new List<string>(_unlockedAchievements)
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

        private void OnPhotoCaptured(PhotoCapturedEvent _)
        {
            if (_isRestoringSave) return;
            _totalPhotosTaken++;
            TryUnlockAchievement("photographer");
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
                ProgressionChanged?.Invoke();
            }
        }

        private void OnTechUnlocked(TechUnlockedEvent evt)
        {
            if (_isRestoringSave) return;
            _discoveredTechs.Add(evt.TechId.ToString());
            TryUnlockAchievement("tech_pioneer");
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
            _discoveredBuildings.Add("B_DreamFerrisWheel");
            if (evt.IsComplete) TryUnlockAchievement("dream_graduation");
        }

        private void OnHudPanelOpened(HudPanelOpenedEvent evt)
        {
            if (_tutorialStepIndex == 3 && (evt.PanelName == "Overview" || evt.PanelName == "Warehouse"))
                CompleteTutorialStep(3);
            else if (_tutorialStepIndex == 4 && evt.PanelName == "Milestones")
                CompleteTutorialStep(4);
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

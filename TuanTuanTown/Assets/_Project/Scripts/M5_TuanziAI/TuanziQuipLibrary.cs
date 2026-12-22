using System;
using System.Collections.Generic;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>Shared emotional categories for ambient Tuanzi speech-bubble quips.</summary>
    public enum QuipCategory
    {
        Hungry = 0,
        EatEnjoy = 1,
        FoodSoldOut = 2,
        FullHappy = 3,
        Sleepy = 4,
        WakeUp = 5,
        PoutStrike = 6,
        Forgive = 7,
        PanicGrab = 8,
        Dizzy = 9,
        RoadBoost = 10,
        RelaxPlaza = 11,
        OnsenSoak = 12
    }

    /// <summary>
    /// Cozy, witty Chinese quip bank for Tuanzi speech bubbles. Every line is short (~5-16 characters)
    /// so it fits cleanly inside the 3D bubble pill, and punctuation is varied (?, !, ~, ..., zzz)
    /// so the M8 gibberish voice intonation sounds expressive.
    /// </summary>
    public static class TuanziQuipLibrary
    {
        // ------------------------------------------------------------------
        // Profession pools (one per TuanziProfessionId)
        // ------------------------------------------------------------------

        private static readonly string[] CitizenQuips =
        {
            "今天也要好好生活呀~",
            "小镇的风真舒服!",
            "我在发呆, 别催我~",
            "散步时间到啦!",
            "伸个大懒腰~",
            "今天天气真好呀?",
            "随便逛逛真开心!",
            "我在这里晒太阳哦~",
            "做个快乐的小团子!"
        };

        private static readonly string[] FarmerQuips =
        {
            "种子发芽啦, 加油!",
            "今天浇水了吗~",
            "麦田沙沙响~",
            "丰收一定有好消息!",
            "锄头挥起来嘿咻嘿咻!",
            "泥土香香的~",
            "小苗苗快长大哦?",
            "田里的风最舒服啦!",
            "收成一筐筐啦, 嘿嘿!"
        };

        private static readonly string[] LumberQuips =
        {
            "咚咚咚, 伐木时间!",
            "这棵树的香味真好~",
            "木头堆高高啦!",
            "小心树木倒下的方向哦!",
            "年轮数到第几圈了?",
            "木屑痒痒的~",
            "扛起木头嘿咻!",
            "森林在跟我说话呢~",
            "新木料闪闪发光!"
        };

        private static readonly string[] ChefQuips =
        {
            "厨房香气飘满街啦!",
            "火候刚刚好~",
            "汤在咕嘟咕嘟笑哦?",
            "围裙戴正, 开工!",
            "今天的菜谱是惊喜!",
            "尝一口就知道啦~",
            "锅铲舞动起来!",
            "香味是魔法吧?",
            "大家吃好就是幸福!"
        };

        private static readonly string[] MayorQuips =
        {
            "小镇因我更美好啦!",
            "今天要巡视广场哦~",
            "公务在身, 加油!",
            "大家的需求我记下啦!",
            "镇长的小本本满满的~",
            "小镇明天会更棒!",
            "荣誉就是责任呀!",
            "来握个手吧, 朋友!",
            "为小镇干杯!"
        };

        private static readonly string[] MerchantQuips =
        {
            "进货回来啦, 满满一车!",
            "生意兴隆, 嘿嘿~",
            "这件商品超划算的!",
            "记账本又厚了一页~",
            "诚信买卖最开心!",
            "金币叮当当响啦?",
            "小店永远欢迎你~",
            "算盘打得啪啪响!",
            "今天也满载而归!"
        };

        private static readonly string[] ShopperQuips =
        {
            "这个我全都想要!",
            "钱包准备好啦~",
            "逛店是快乐运动哦?",
            "新品上市快来看!",
            "买到就是赚到嘛!",
            "小推车装不下啦~",
            "折扣闪闪发光!",
            "再逛最后一间店!",
            "袋子满满的, 幸福!"
        };

        private static readonly string[] GardenerQuips =
        {
            "花开得像笑脸一样!",
            "给每一朵都浇浇水~",
            "花园是我的小天地!",
            "泥土软软的~",
            "蝴蝶也来做客啦?",
            "修剪出一片美景!",
            "种下希望, 收获花!",
            "香草香喷喷的~",
            "园艺让我心平气和!"
        };

        private static readonly string[] MinerQuips =
        {
            "叮当叮当, 挖到宝啦!",
            "石头后面有光哦?",
            "矿灯亮晶晶~",
            "这块矿石好漂亮!",
            "地下世界很凉快~",
            "镐头挥得飞快!",
            "宝石藏在深处等我们?",
            "挖呀挖呀挖不停!",
            "满载矿石回家喽!"
        };

        private static readonly string[] PostmanQuips =
        {
            "有信件要送啦!",
            "信件一封封送到!",
            "路上见, 居民朋友~",
            "邮包鼓鼓的出发!",
            "按时送达是我的骄傲!",
            "邮筒在等我盖戳哦?",
            "跑起来风都在追我!",
            "这封信有悄悄话吧?",
            "送达! 请签收~"
        };

        private static readonly string[] ScholarQuips =
        {
            "书本里的世界好大呀?",
            "今天学一个新知识!",
            "嘘, 在看书哦~",
            "思考的样子很认真吧?",
            "知识就是小灯笼!",
            "这个原理真有趣!",
            "笔记记满三页啦~",
            "学问像蜜一样甜~",
            "学以致用真开心!"
        };

        private static readonly string[] CowboyQuips =
        {
            "驾! 缰绳拉紧啦!",
            "草原上自由奔跑~",
            "马儿跑得飞快哦?",
            "牛仔帽压压低!",
            "夕阳下最帅的路线!",
            "套索甩得圆圆的~",
            "牧场是我的舞台!",
            "风里有青草香!",
            "明天继续放牧喽!"
        };

        private static readonly string[] ArtisanQuips =
        {
            "一件件慢慢打磨~",
            "手作最有温度啦!",
            "细节藏着小心思哦?",
            "工具排排站好!",
            "做出宝贝啦, 嘿嘿!",
            "耐心是最好的材料~",
            "纹路对得整整齐齐!",
            "手艺人心灵手巧嘛?",
            "作品会说话的呢~"
        };

        private static readonly string[] PatissierQuips =
        {
            "奶油画着小花花~",
            "甜甜的味道最治愈!",
            "烤箱里香香扑鼻哦?",
            "蛋糕叠得高高的!",
            "每一颗糖都有梦想!",
            "甜点是幸福魔法吧?",
            "摆盘摆成小花园~",
            "咬一口会开心哦!",
            "今日甜点请慢用~"
        };

        private static readonly string[] ClerkQuips =
        {
            "表格整理得井井有条~",
            "印章盖下去, 完成!",
            "文件一份份归档哦?",
            "办事请找我登记啦!",
            "账目清清楚楚~",
            "今天效率满分!",
            "小小窗口大大服务!",
            "咕噜, 记下一笔~",
            "办好了请拿好收据~"
        };

        private static readonly string[] CraftMasterQuips =
        {
            "终极手艺展示开始!",
            "看我这双巧手吧~",
            "创意在脑子里打转哦?",
            "成品惊艳全场啦!",
            "一步一步来, 稳住!",
            "匠心闪闪发光~",
            "这个设计酷不酷?",
            "大师出品必属精品!",
            "手艺传到心里啦~"
        };

        private static readonly string[] OnsenGuestQuips =
        {
            "温泉冒泡泡啦~",
            "泡得整个人软绵绵~",
            "热气腾腾真舒服!",
            "肩膀都化开啦~",
            "再泡五分钟嘛?",
            "脸蛋红红的真可爱?",
            "温泉水滑滑的~",
            "烦恼全部蒸发啦!",
            "泡完走路都飘飘的~"
        };

        private static readonly string[] CelebrationStarQuips =
        {
            "今晚的烟花超好看!",
            "大家一起来庆祝吧!",
            "我是今天的小明星?",
            "欢呼声响起来!",
            "彩带飘呀飘~",
            "庆典之夜最闪亮!",
            "笑声就是背景音乐!",
            "举起双手转圈圈~",
            "谢谢你来看我!"
        };

        // ------------------------------------------------------------------
        // Shared state pools
        // ------------------------------------------------------------------

        private static readonly string[] HungryQuips =
        {
            "肚子咕咕叫了... 想吃面包!",
            "好饿呀... 要是有面包就好了...",
            "开饭了没有呀?",
            "小肚子在唱歌啦~",
            "闻到了好香的味道!",
            "饿得走不动路啦...",
            "想吃甜甜的东西!",
            "到饭点了吧?",
            "咕咕咕, 肚子抗议啦!",
            "有好吃的在等我吗?"
        };

        private static readonly string[] EatEnjoyQuips =
        {
            "哇呜, 真好吃!",
            "一口一个停不下来~",
            "幸福的味道就是它!",
            "咀嚼声咕噜咕噜~",
            "这口要慢慢品尝!",
            "好吃到眯起眼睛啦~",
            "再来一小口嘛?",
            "吃饱的心情亮晶晶!"
        };

        private static readonly string[] FoodSoldOutQuips =
        {
            "食物卖光啦... 先啃点干粮垫垫!",
            "呜, 来晚一步了吗?",
            "货架空空如也呀...",
            "下一炉已经在路上啦~",
            "只好先垫垫肚子咯...",
            "空手而归的小遗憾~"
        };

        private static readonly string[] FullHappyQuips =
        {
            "吃饱饱! 又有力气啦!",
            "肚子圆滚滚真满足~",
            "能量已满格, 冲鸭!",
            "吃到最后一口都是幸福!",
            "打包一份快乐慢慢消化~",
            "心满意足地打个饱嗝?",
            "吃饱了就想散步~",
            "今天也是好吃的一天!"
        };

        private static readonly string[] SleepyQuips =
        {
            "好困呀... 原地眯一会 zzz",
            "偷偷打个盹~ zzz",
            "眼皮在打架啦...",
            "哈欠连天停不下来~",
            "想找个软软的地方躺下...",
            "困意悄悄爬上来啦~",
            "小脑袋开始点头啦 zzz",
            "眼睛快睁不开咯...",
            "梦里的面包更香吧?",
            "充电五分钟就能睡着~"
        };

        private static readonly string[] WakeUpQuips =
        {
            "睡饱啦! 继续加油~",
            "伸个大大的懒腰~",
            "醒啦醒啦, 太阳晒屁股啦!",
            "梦境再见, 现实你好?",
            "满血复活的感觉真好!",
            "打个哈欠, 精神上线!",
            "新的一天开始喽~",
            "清醒时刻到啦, 嘿咻!"
        };

        private static readonly string[] PoutStrikeQuips =
        {
            "哼! 不开心了要罢工!",
            "鼓起腮帮子不理你!",
            "我要原地生气三分钟!",
            "哼, 快哄哄我嘛?",
            "委屈巴巴地叉着腰!",
            "今天谁也别惹我!",
            "气鼓鼓得像小河豚?",
            "罢工倒计时三二一!"
        };

        private static readonly string[] ForgiveQuips =
        {
            "好吧... 原谅你啦~",
            "划下道来, 握手言和!",
            "生气只维持一分钟哦!",
            "看在好吃的份上原谅你~",
            "嘴角偷偷上扬了吧?",
            "下次不许再惹我啦!",
            "小心结解开啦, 嘻嘻~",
            "拉钩钩, 一百年不许变!"
        };

        private static readonly string[] PanicGrabQuips =
        {
            "救命呀! 要起飞啦!",
            "呜哇! 摸鱼被抓包啦!",
            "啊啊啊要飞起来啦!",
            "吓死团子啦, 脚都软了...",
            "被抓走啦, 呜呜~",
            "救命! 我要晕过去啦?",
            "云朵在追我, 好多云!",
            "心跳扑通扑通跳出来啦!",
            "团团转找不到方向啦!",
            "落地之前先闭紧眼睛!"
        };

        private static readonly string[] DizzyQuips =
        {
            "呼~ 骨碌碌转晕啦 @_@",
            "天旋地转 @_@...",
            "星星在眼前转圈圈~",
            "头好晕哦, 扶墙站!",
            "摔了个滚地葫芦啦...",
            "眼前一片小金星!",
            "晕头转向找不到北~",
            "缓一缓, 再缓一缓..."
        };

        private static readonly string[] RoadBoostQuips =
        {
            "大路走起来好快~",
            "风在耳边呼呼吹!",
            "这条路通向快乐!",
            "脚步都变轻快啦~",
            "加速冲鸭, 嗖嗖嗖!",
            "在马路上跳舞吧!",
            "越走越带感啦!",
            "条条大路通零食!"
        };

        private static readonly string[] RelaxPlazaQuips =
        {
            "来广场吹吹风心情好多啦~",
            "广场的椅子真舒服~",
            "看看人来人往真热闹!",
            "晒晒太阳, 心情亮堂堂~",
            "鸽子飞过去啦, 哇!",
            "这里最适合放空~",
            "和邻居打个招呼吧?",
            "广场中央歌声飘扬~"
        };

        private static readonly string[] OnsenSoakQuips =
        {
            "泡露天温泉太舒服啦~ (^▽^)",
            "温泉雾气袅袅上升~",
            "整个人都泡软啦~",
            "热气钻进头发里啦, 嘿嘿~",
            "泡完皮肤滑滑的!",
            "温泉之旅满分愉快!"
        };

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        private static int s_pickSequence;

        private static HashSet<string> _uniqueQuipSet;

        /// <summary>Exact distinct line count across every profession and category pool (must stay >= 220).</summary>
        public static int TotalUniqueQuipCount
        {
            get
            {
                if (_uniqueQuipSet == null)
                {
                    _uniqueQuipSet = BuildUniqueQuipSet();
                }
                return _uniqueQuipSet.Count;
            }
        }

        private static HashSet<string> BuildUniqueQuipSet()
        {
            var set = new HashSet<string>(280, StringComparer.Ordinal);
            AddAll(set, CitizenQuips);
            AddAll(set, FarmerQuips);
            AddAll(set, LumberQuips);
            AddAll(set, ChefQuips);
            AddAll(set, MayorQuips);
            AddAll(set, MerchantQuips);
            AddAll(set, ShopperQuips);
            AddAll(set, GardenerQuips);
            AddAll(set, MinerQuips);
            AddAll(set, PostmanQuips);
            AddAll(set, ScholarQuips);
            AddAll(set, CowboyQuips);
            AddAll(set, ArtisanQuips);
            AddAll(set, PatissierQuips);
            AddAll(set, ClerkQuips);
            AddAll(set, CraftMasterQuips);
            AddAll(set, OnsenGuestQuips);
            AddAll(set, CelebrationStarQuips);
            AddAll(set, HungryQuips);
            AddAll(set, EatEnjoyQuips);
            AddAll(set, FoodSoldOutQuips);
            AddAll(set, FullHappyQuips);
            AddAll(set, SleepyQuips);
            AddAll(set, WakeUpQuips);
            AddAll(set, PoutStrikeQuips);
            AddAll(set, ForgiveQuips);
            AddAll(set, PanicGrabQuips);
            AddAll(set, DizzyQuips);
            AddAll(set, RoadBoostQuips);
            AddAll(set, RelaxPlazaQuips);
            AddAll(set, OnsenSoakQuips);
            return set;
        }

        private static void AddAll(HashSet<string> set, string[] pool)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                if (!string.IsNullOrEmpty(pool[i])) set.Add(pool[i]);
            }
        }

        /// <summary>Returns the profession-specific quip pool (never null).</summary>
        public static string[] GetProfessionQuips(TuanziProfessionId id)
        {
            switch (id)
            {
                case TuanziProfessionId.Farmer:          return FarmerQuips;
                case TuanziProfessionId.Lumber:          return LumberQuips;
                case TuanziProfessionId.Chef:            return ChefQuips;
                case TuanziProfessionId.Mayor:           return MayorQuips;
                case TuanziProfessionId.Merchant:        return MerchantQuips;
                case TuanziProfessionId.Shopper:         return ShopperQuips;
                case TuanziProfessionId.Gardener:        return GardenerQuips;
                case TuanziProfessionId.Miner:           return MinerQuips;
                case TuanziProfessionId.Postman:         return PostmanQuips;
                case TuanziProfessionId.Scholar:         return ScholarQuips;
                case TuanziProfessionId.Cowboy:          return CowboyQuips;
                case TuanziProfessionId.Artisan:         return ArtisanQuips;
                case TuanziProfessionId.Patissier:       return PatissierQuips;
                case TuanziProfessionId.Clerk:           return ClerkQuips;
                case TuanziProfessionId.CraftMaster:     return CraftMasterQuips;
                case TuanziProfessionId.OnsenGuest:      return OnsenGuestQuips;
                case TuanziProfessionId.CelebrationStar: return CelebrationStarQuips;
                case TuanziProfessionId.Citizen:
                default:                                 return CitizenQuips;
            }
        }

        /// <summary>Returns trait-specific comedic quip lines (null if trait is None).</summary>
        public static string[] GetTraitQuips(TuanTuanTown.Core.TuanziTraitId trait)
        {
            switch (trait)
            {
                case TuanTuanTown.Core.TuanziTraitId.Foodie:
                    return new[] { "今天的面包香十里!", "工作是为了吃大餐!", "肚子又开始奏乐啦~" };
                case TuanTuanTown.Core.TuanziTraitId.Workaholic:
                    return new[] { "今天再冲一百个产量!", "效率拉满不许摸鱼!", "我还可以再加个班!" };
                case TuanTuanTown.Core.TuanziTraitId.Shy:
                    return new[] { "呜…别突然看我呀!", "悄悄干活最安心~", "被夸了脸好烫..." };
                case TuanTuanTown.Core.TuanziTraitId.NightOwl:
                    return new[] { "越夜越有灵感哦~", "白天好想打哈欠...", "晚风最适合搞事业!" };
                case TuanTuanTown.Core.TuanziTraitId.Strongman:
                    return new[] { "区区原木小意思啦!", "稳稳举起毫无压力!", "风再大我也站得稳!" };
                case TuanTuanTown.Core.TuanziTraitId.SlackerPro:
                    return new[] { "再趴五分钟就开工...", "摸鱼是恢复脑力呀!", "咖啡温泉就是续命水~" };
                case TuanTuanTown.Core.TuanziTraitId.Fashionista:
                    return new[] { "今天头上花花美吗?", "新染色回头率满分!", "要闪闪亮亮去上班~" };
                case TuanTuanTown.Core.TuanziTraitId.Chatterbox:
                    return new[] { "跟你说哦刚刚超好笑!", "叽叽咕咕不停歇~", "有谁想听小八卦吗?" };
                case TuanTuanTown.Core.TuanziTraitId.DessertLover:
                    return new[] { "三分糖加波波万岁!", "奶油蛋糕治愈一切~", "闻到草莓甜甜香气啦!" };
                case TuanTuanTown.Core.TuanziTraitId.Cheerful:
                    return new[] { "大家今天都要开心哦!", "耶~ 笑容传染给你!", "再忙也要蹦蹦跳跳~" };
                default:
                    return null;
            }
        }

        /// <summary>Returns the shared-state quip pool for a category (never null).</summary>
        public static string[] GetCategoryQuips(QuipCategory category)
        {
            switch (category)
            {
                case QuipCategory.Hungry:       return HungryQuips;
                case QuipCategory.EatEnjoy:     return EatEnjoyQuips;
                case QuipCategory.FoodSoldOut:  return FoodSoldOutQuips;
                case QuipCategory.FullHappy:    return FullHappyQuips;
                case QuipCategory.Sleepy:       return SleepyQuips;
                case QuipCategory.WakeUp:       return WakeUpQuips;
                case QuipCategory.PoutStrike:   return PoutStrikeQuips;
                case QuipCategory.Forgive:      return ForgiveQuips;
                case QuipCategory.PanicGrab:    return PanicGrabQuips;
                case QuipCategory.Dizzy:        return DizzyQuips;
                case QuipCategory.RoadBoost:    return RoadBoostQuips;
                case QuipCategory.RelaxPlaza:   return RelaxPlazaQuips;
                case QuipCategory.OnsenSoak:    return OnsenSoakQuips;
                default:                        return HungryQuips;
            }
        }

        /// <summary>
        /// Picks a non-repeating line by scanning a randomized start order and returning the first entry
        /// where <c>!isRecentlyUsed(line)</c>. Falls back to <paramref name="fallbackPool"/>, and if every
        /// candidate was recently used, returns the first distinct entry so the caller always gets a line.
        /// </summary>
        public static string PickNonRepeating(string[] primaryPool, string[] fallbackPool, Func<string, bool> isRecentlyUsed, int seedHint = 0)
        {
            string[] pool = primaryPool != null && primaryPool.Length > 0
                ? primaryPool
                : (fallbackPool != null && fallbackPool.Length > 0 ? fallbackPool : null);
            if (pool == null) return string.Empty;

            unchecked
            {
                uint noise = (uint)seedHint * 2654435761u
                             + (uint)(Environment.TickCount & 0x7FFFFFFF)
                             + (uint)(s_pickSequence++);
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;

                int start = (int)(noise % (uint)pool.Length);
                for (int i = 0; i < pool.Length; i++)
                {
                    int idx = start + i;
                    if (idx >= pool.Length) idx -= pool.Length;
                    string line = pool[idx];
                    if (!string.IsNullOrEmpty(line) && (isRecentlyUsed == null || !isRecentlyUsed(line)))
                    {
                        return line;
                    }
                }

                // Every entry was recently used: return the first distinct line as a stable least-recently-scanned fallback.
                for (int i = 0; i < pool.Length; i++)
                {
                    if (!string.IsNullOrEmpty(pool[i])) return pool[i];
                }
                return string.Empty;
            }
        }
    }
}
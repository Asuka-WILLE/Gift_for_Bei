using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    public sealed class TownQuestDef
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Description;
        public readonly int TargetCount;
        public readonly int GoldReward;
        public readonly int HeartReward;
        public readonly string StarHint;

        public TownQuestDef(string id, string title, string description, int targetCount, int goldReward, int heartReward, string starHint)
        {
            Id = id;
            Title = title;
            Description = description;
            TargetCount = Mathf.Max(1, targetCount);
            GoldReward = goldReward;
            HeartReward = heartReward;
            StarHint = starHint;
        }
    }

    [Serializable]
    public sealed class TownDiaryEntry
    {
        public int dayIndex;
        public string seasonName;
        public string category;
        public string title;
        public string content;
    }

    [Serializable]
    public sealed class TownPostcardEntry
    {
        public string filePath;
        public string tuanziName;
        public string locationName;
        public int dayIndex;
        public string seasonName;
        public string capturedDateText;
    }

    [Serializable]
    public sealed class TownQuestProgressRecord
    {
        public string questId;
        public int progress;
        public bool accepted;
        public bool completed;
        public bool claimed;
    }

    [Serializable]
    public sealed class TownDepthSaveData
    {
        public List<TownQuestProgressRecord> quests = new List<TownQuestProgressRecord>();
        public List<TownDiaryEntry> diary = new List<TownDiaryEntry>();
        public List<TownPostcardEntry> album = new List<TownPostcardEntry>();
        public int bestStackHeight = 1;
        public int bestVolleyCombo;
        public int totalWindRescues;
        public int totalSocialEvents;
        public int totalFpWaves;
        public int totalFpCheers;
        public int maxSynergyCount;
    }

    /// <summary>
    /// Manages 12 lighthearted comedic Town Quests (1★→5★), dated Town Chronicle Diary scrapbook entries,
    /// and First-Person Town Album postcard metadata. Pure M0_Core-only data logic persisted inside polishStateJson.
    /// </summary>
    public sealed class TownQuestDiaryService
    {
        public const int MaxDiaryEntries = 80;
        public const int MaxAlbumEntries = 48;

        public static readonly TownQuestDef[] Quests =
        {
            new TownQuestDef("q_first_grab", "无情大手热身操", "用大手拎起并抛出一只圆滚滚团子试试弹性~", 1, 25, 2, "1★"),
            new TownQuestDef("q_synergy_tea", "下午茶黄金商圈", "把面包房或甜点屋建在咖啡馆/奶茶店旁边", 1, 40, 4, "1★"),
            new TownQuestDef("q_synergy_3", "金牌规划师", "同时激活 3 组不同的建筑邻接协同效果", 3, 60, 6, "2★"),
            new TownQuestDef("q_social_3", "吃瓜围观好朋友", "见证 3 次团子间自主社交互动（奶茶/拍球/拌嘴和好）", 3, 45, 5, "2★"),
            new TownQuestDef("q_cafe_wake", "打工人续命冰美式", "把犯困、摸鱼或罢工的团子扔进街角咖啡馆", 1, 35, 4, "2★"),
            new TownQuestDef("q_onsen_drop", "噗通泡个暖呼呼", "把犯困或累趴的团子扔进露天温泉汤屋", 1, 55, 6, "3★"),
            new TownQuestDef("q_wind_rescue", "大风天空中救星", "顽皮大风吹飞团子时在半空成功接住 1 次", 1, 65, 8, "2★"),
            new TownQuestDef("q_mochi_stack", "挑战三层麻薯塔", "用大手稳稳把团子叠成 3 层麻薯叠叠乐！", 3, 70, 8, "3★"),
            new TownQuestDef("q_fp_wave", "团团视角人气王", "第一视角漫步时按 Space 挥手比心 3 次", 3, 40, 5, "1★"),
            new TownQuestDef("q_fp_cheer", "工位啦啦队应援", "第一视角靠近工位按 E 助威加速 3 次", 3, 50, 6, "2★"),
            new TownQuestDef("q_fp_postcard", "拍张团团视角明信片", "第一视角点击「打卡拍照」收录进小镇相册", 1, 50, 6, "1★"),
            new TownQuestDef("q_event_5", "奇遇见证官", "亲历 5 种不同搞笑治愈的小镇随机事件", 5, 90, 10, "4★")
        };

        private readonly Dictionary<string, TownQuestProgressRecord> _questMap = new Dictionary<string, TownQuestProgressRecord>(StringComparer.Ordinal);
        public readonly List<TownDiaryEntry> Diary = new List<TownDiaryEntry>();
        public readonly List<TownPostcardEntry> Album = new List<TownPostcardEntry>();

        public int BestStackHeight { get; private set; } = 1;
        public int BestVolleyCombo { get; private set; }
        public int TotalWindRescues { get; private set; }
        public int TotalSocialEvents { get; private set; }
        public int TotalFpWaves { get; private set; }
        public int TotalFpCheers { get; private set; }
        public int MaxSynergyCount { get; private set; }

        public event Action Changed;

        public TownQuestDiaryService()
        {
            Reset();
        }

        public void Reset()
        {
            _questMap.Clear();
            for (int i = 0; i < Quests.Length; i++)
            {
                _questMap[Quests[i].Id] = new TownQuestProgressRecord
                {
                    questId = Quests[i].Id,
                    accepted = true // Auto-accepted so players smoothly enjoy progression right away!
                };
            }
            Diary.Clear();
            Album.Clear();
            BestStackHeight = 1;
            BestVolleyCombo = 0;
            TotalWindRescues = 0;
            TotalSocialEvents = 0;
            TotalFpWaves = 0;
            TotalFpCheers = 0;
            MaxSynergyCount = 0;
        }

        public TownQuestProgressRecord GetQuestRecord(string questId)
        {
            if (!_questMap.TryGetValue(questId, out var rec))
            {
                rec = new TownQuestProgressRecord { questId = questId, accepted = true };
                _questMap[questId] = rec;
            }
            return rec;
        }

        public void SetQuestProgressAtLeast(string questId, int value)
        {
            var def = FindQuest(questId);
            if (def == null) return;
            var rec = GetQuestRecord(questId);
            int clamped = Mathf.Min(def.TargetCount, Mathf.Max(rec.progress, value));
            if (clamped == rec.progress) return;
            rec.progress = clamped;
            if (!rec.completed && rec.progress >= def.TargetCount)
            {
                rec.completed = true;
                RecordDiary("委托", $"完成委托「{def.Title}」", $"{def.Description}（可领 +{def.GoldReward}金币 / +{def.HeartReward}爱心）");
                EventBus.Publish(new TownQuestCompletedEvent(def.Id, def.Title, def.GoldReward, def.HeartReward));
            }
            Changed?.Invoke();
        }

        public void AdvanceQuest(string questId, int delta = 1)
        {
            var rec = GetQuestRecord(questId);
            SetQuestProgressAtLeast(questId, rec.progress + Mathf.Max(1, delta));
        }

        public bool ClaimQuestReward(string questId, out string message)
        {
            var def = FindQuest(questId);
            var rec = GetQuestRecord(questId);
            if (def == null || !rec.completed)
            {
                message = "该委托尚未达成目标哦~";
                return false;
            }
            if (rec.claimed)
            {
                message = "奖励已经领过啦！";
                return false;
            }

            rec.claimed = true;
            var boost = TownProductionBoostRegistry.Current;
            if (TownProductionBoostRegistry.IsAlive(boost))
            {
                boost.GrantRewardResources(def.GoldReward, def.HeartReward, $"委托奖励:{def.Title}");
            }
            message = $"已领取「{def.Title}」奖励：+{def.GoldReward} 金币、+{def.HeartReward} 快乐爱心！";
            Changed?.Invoke();
            return true;
        }

        public int CompletedUnclaimedQuestCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Quests.Length; i++)
                {
                    var r = GetQuestRecord(Quests[i].Id);
                    if (r.completed && !r.claimed) count++;
                }
                return count;
            }
        }

        public void RecordDiary(string category, string title, string content, int? dayOverride = null, string seasonOverride = null)
        {
            int day = dayOverride ?? (TownWorldLoopRegistry.IsAlive(TownWorldLoopRegistry.Current) ? TownWorldLoopRegistry.Current.DayIndex : 1);
            string season = seasonOverride ?? (TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current) ? TownSeasonServiceRegistry.Current.CurrentSeasonName : "春");

            // Deduplicate identical consecutive headline on same day
            if (Diary.Count > 0 && Diary[0].dayIndex == day && Diary[0].title == title && Diary[0].content == content) return;

            Diary.Insert(0, new TownDiaryEntry
            {
                dayIndex = Mathf.Max(1, day),
                seasonName = string.IsNullOrEmpty(season) ? "春" : season,
                category = string.IsNullOrEmpty(category) ? "日常" : category,
                title = title ?? "小镇小事",
                content = content ?? string.Empty
            });
            while (Diary.Count > MaxDiaryEntries) Diary.RemoveAt(Diary.Count - 1);
            Changed?.Invoke();
        }

        public void RecordPostcard(string filePath, string tuanziName, string locationName, int dayIndex, string seasonName, bool isGlobalPhoto = false)
        {
            string normalized = string.IsNullOrEmpty(filePath) ? string.Empty : System.IO.Path.GetFullPath(filePath);
            if (!string.IsNullOrEmpty(normalized))
            {
                for (int i = 0; i < Album.Count; i++)
                {
                    if (!string.IsNullOrEmpty(Album[i].filePath) &&
                        string.Equals(System.IO.Path.GetFullPath(Album[i].filePath), normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }
                }
            }

            string who = string.IsNullOrEmpty(tuanziName) ? (isGlobalPhoto ? "小镇全景" : "小团子") : tuanziName;
            string where = string.IsNullOrEmpty(locationName) ? (isGlobalPhoto ? "团团镇" : "团团镇街角") : locationName;
            Album.Insert(0, new TownPostcardEntry
            {
                filePath = filePath ?? string.Empty,
                tuanziName = who,
                locationName = where,
                dayIndex = Mathf.Max(1, dayIndex),
                seasonName = string.IsNullOrEmpty(seasonName) ? "春" : seasonName,
                capturedDateText = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            });
            while (Album.Count > MaxAlbumEntries) Album.RemoveAt(Album.Count - 1);
            if (isGlobalPhoto)
                RecordDiary("拍照", $"风景留念 · {where}", $"第 {dayIndex} 天（{seasonName}）拍下了一张小镇全景照片。");
            else
                RecordDiary("打卡", $"明信片 · {who}", $"第 {dayIndex} 天（{seasonName}）在「{where}」留下了一张可爱第一视角打卡照！");
            Changed?.Invoke();
        }

        public void NoteStackHeight(int height) { if (height > BestStackHeight) BestStackHeight = height; }
        public void NoteVolleyCombo(int combo) { if (combo > BestVolleyCombo) BestVolleyCombo = combo; }
        public void NoteWindRescue() => TotalWindRescues++;
        public void NoteSocialEvent() => TotalSocialEvents++;
        public void NoteFpWave() => TotalFpWaves++;
        public void NoteFpCheer() => TotalFpCheers++;
        public void NoteSynergyCount(int count) { if (count > MaxSynergyCount) MaxSynergyCount = count; }

        public TownDepthSaveData Capture()
        {
            var data = new TownDepthSaveData
            {
                bestStackHeight = BestStackHeight,
                bestVolleyCombo = BestVolleyCombo,
                totalWindRescues = TotalWindRescues,
                totalSocialEvents = TotalSocialEvents,
                totalFpWaves = TotalFpWaves,
                totalFpCheers = TotalFpCheers,
                maxSynergyCount = MaxSynergyCount
            };
            foreach (var kv in _questMap) data.quests.Add(kv.Value);
            data.diary.AddRange(Diary);
            data.album.AddRange(Album);
            return data;
        }

        public void Restore(TownDepthSaveData data)
        {
            Reset();
            if (data == null) return;
            BestStackHeight = Mathf.Max(1, data.bestStackHeight);
            BestVolleyCombo = Mathf.Max(0, data.bestVolleyCombo);
            TotalWindRescues = Mathf.Max(0, data.totalWindRescues);
            TotalSocialEvents = Mathf.Max(0, data.totalSocialEvents);
            TotalFpWaves = Mathf.Max(0, data.totalFpWaves);
            TotalFpCheers = Mathf.Max(0, data.totalFpCheers);
            MaxSynergyCount = Mathf.Max(0, data.maxSynergyCount);
            if (data.quests != null)
            {
                for (int i = 0; i < data.quests.Count; i++)
                {
                    var q = data.quests[i];
                    if (q != null && !string.IsNullOrEmpty(q.questId)) _questMap[q.questId] = q;
                }
            }
            if (data.diary != null) Diary.AddRange(data.diary);
            if (data.album != null) Album.AddRange(data.album);
            Changed?.Invoke();
        }

        public static TownQuestDef FindQuest(string id)
        {
            for (int i = 0; i < Quests.Length; i++)
                if (Quests[i].Id == id) return Quests[i];
            return null;
        }
    }
}

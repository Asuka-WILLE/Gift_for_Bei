using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using static TuanTuanTown.Core.TownResourceType;

namespace TuanTuanTown.EconomyProd
{
    [Serializable]
    public sealed class CaravanOrderEntry
    {
        public string orderId;
        public string title;
        public string caravanName;
        public int minStarLevel;
        public ResourceAmount[] requirements;
        public int goldReward;
        public int heartReward;
        public float totalSeconds;
        public float remainingSeconds;

        internal CaravanOrderEntry Copy()
        {
            var copy = (CaravanOrderEntry)MemberwiseClone();
            copy.requirements = (ResourceAmount[])requirements.Clone();
            return copy;
        }
    }

    public sealed class CaravanOrderManager
    {
        public const int MaxActiveOrders = 3;
        public const float RefreshCooldownSeconds = 10f;

        private static readonly CaravanOrderEntry[][] Templates =
        {
            new[]
            {
                Template(1, "林间修补", Wood, 5, Stone, 3, 18),
                Template(1, "旅途午餐", Wheat, 5, Bread, 2, 16),
                Template(1, "营地补给", Wood, 4, Bread, 2, 16),
                Template(1, "石桥备料", Stone, 5, Wheat, 3, 17)
            },
            new[]
            {
                Template(2, "石桥修缮", Brick, 12, Wood, 2, 42),
                Template(2, "河畔新屋", Plank, 4, Brick, 3, 30),
                Template(2, "果园集市", Strawberry, 5, CraftGoods, 2, 27),
                Template(2, "小镇伴手礼", CraftGoods, 3, Bread, 2, 28),
                Template(2, "果园围栏", Plank, 3, Strawberry, 4, 26)
            },
            new[]
            {
                Template(3, "河岸铺路", Brick, 20, Bread, 2, 65),
                Template(3, "奶茶野餐", Milk, 3, MilkTea, 2, 40),
                Template(3, "山间庆典", BlindBox, 2, WarmMeal, 3, 46),
                Template(3, "团子甜品会", MilkTea, 3, BlindBox, 2, 45),
                Template(3, "旅店晚饭", WarmMeal, 3, Milk, 3, 42)
            },
            new[]
            {
                Template(4, "钟楼扩建", Brick, 32, CraftGoods, 2, 96),
                Template(4, "皇家彩窗订单", StainedGlass, 3, FineComponent, 2, 68),
                Template(4, "温泉下午茶", CreamCake, 2, MilkTea, 2, 62),
                Template(4, "花火祭筹备", FireworkPack, 2, BlindBox, 2, 72),
                Template(4, "豪华团圆宴", DeluxeBento, 2, WarmMeal, 2, 66)
            },
            new[]
            {
                Template(5, "城墙翻新", Brick, 48, StainedGlass, 2, 148),
                Template(5, "五星梦想巡游", FireworkPack, 3, CreamCake, 2, 95),
                Template(5, "奇观庆典大单", StainedGlass, 3, DeluxeBento, 2, 92),
                Template(5, "梦幻嘉年华", FineComponent, 3, FireworkPack, 2, 98),
                Template(5, "星光礼宾宴", CreamCake, 3, DeluxeBento, 2, 96)
            }
        };

        private readonly List<CaravanOrderEntry> _active = new List<CaravanOrderEntry>(MaxActiveOrders);
        private int _starLevel = 1;
        private int _nextTemplate;

        public int TotalOrdersCompleted { get; private set; }
        public int ActiveOrderCount => _active.Count;
        public float RefreshCooldownRemaining { get; private set; }
        internal int NextTemplate => _nextTemplate;
        internal Func<TownResourceType, bool> CanSupply;

        internal string FindSurplusOrder(ResourceInventory inventory)
        {
            foreach (var order in _active)
            {
                if (IsSpecialOrder(order)) continue;
                bool enough = true;
                foreach (var item in order.requirements)
                {
                    long available = inventory.GetAmount(item.resource);
                    foreach (var cost in order.requirements)
                        if (cost.resource == item.resource) available -= cost.amount;
                    if (available < 5) { enough = false; break; }
                }
                if (enough) return order.orderId;
            }
            return null;
        }

        public void GetActiveOrders(List<CaravanOrderEntry> results)
        {
            if (results == null) return;
            results.Clear();
            foreach (var order in _active) results.Add(order.Copy());
        }

        public void Step(float simDt, int starLevel)
        {
            _starLevel = Mathf.Clamp(starLevel, 1, Templates.Length);
            simDt = Mathf.Max(0f, simDt);
            RefreshCooldownRemaining = Mathf.Max(0f, RefreshCooldownRemaining - simDt);
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].remainingSeconds -= simDt;
                if (_active[i].remainingSeconds <= 0f) _active.RemoveAt(i);
            }

            if (FillVacancies()) PublishUpdated(simDt > 0f ? "商队订单轮换" : "商队订单已就绪");
        }

        public bool TryFulfillOrder(string orderId, ResourceInventory inv, out CaravanOrderEntry fulfilled, out string msg)
        {
            fulfilled = null;
            int index = _active.FindIndex(order => order.orderId == orderId);
            if (index < 0)
            {
                msg = "订单已失效";
                return false;
            }
            var entry = _active[index];
            if (!inv.HasEnough(entry.requirements))
            {
                msg = "交付物资不足：" + inv.FormatMissing(entry.requirements);
                return false;
            }
            if (!inv.TryTrade(entry.requirements, entry.goldReward, entry.heartReward, "商队交付", out var changes))
            {
                msg = "金币或快乐爱心已接近存储上限";
                return false;
            }

            _active.RemoveAt(index);
            TotalOrdersCompleted++;
            FillVacancies();
            fulfilled = entry;
            msg = $"已交付「{entry.title}」 +{entry.goldReward} 金币 +{entry.heartReward} 快乐爱心";
            foreach (var change in changes) EventBus.Publish(change);
            EventBus.Publish(new CaravanOrderFulfilledEvent(entry.orderId, entry.title, entry.goldReward, entry.heartReward));
            PublishUpdated("商队订单已交付");
            return true;
        }

        public bool TryRefreshOrders(int starLevel, out string msg)
        {
            if (RefreshCooldownRemaining > 0f)
            {
                msg = $"商队订单刷新冷却中 ({RefreshCooldownRemaining:0.0}s)";
                return false;
            }

            _starLevel = Mathf.Clamp(starLevel, 1, Templates.Length);
            var preservedSpecial = _active.FindAll(o => o != null && o.orderId != null && o.orderId.StartsWith("event_", StringComparison.Ordinal));
            _active.Clear();
            FillVacancies();
            for (int i = preservedSpecial.Count - 1; i >= 0; i--) _active.Insert(0, preservedSpecial[i]);
            RefreshCooldownRemaining = RefreshCooldownSeconds;
            msg = "商队订单已刷新";
            PublishUpdated(msg);
            return true;
        }

        public bool AddSpecialOrder(CaravanOrderEntry specialOrder)
        {
            if (specialOrder == null || string.IsNullOrEmpty(specialOrder.orderId) ||
                specialOrder.requirements == null || specialOrder.requirements.Length == 0)
            {
                return false;
            }

            _active.RemoveAll(o => o != null && o.orderId == specialOrder.orderId);
            _active.Insert(0, specialOrder.Copy());
            PublishUpdated($"限时商队「{specialOrder.caravanName}」抵达");
            return true;
        }

        public bool RemoveOrderById(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return false;
            int removed = _active.RemoveAll(o => o != null && o.orderId == orderId);
            if (removed > 0)
            {
                FillVacancies();
                PublishUpdated("限时商队已离开");
                return true;
            }
            return false;
        }

        public bool HasOrder(string orderId)
        {
            return !string.IsNullOrEmpty(orderId) && _active.Exists(o => o != null && o.orderId == orderId);
        }

        internal void Restore(int starLevel, int completed, float cooldown, int nextTemplate, List<CaravanOrderEntry> orders, bool enabled = true)
        {
            _starLevel = Mathf.Clamp(starLevel, 1, Templates.Length);
            TotalOrdersCompleted = Mathf.Max(0, completed);
            RefreshCooldownRemaining = Mathf.Clamp(cooldown, 0f, RefreshCooldownSeconds);
            _nextTemplate = Mathf.Max(0, nextTemplate) % Templates[_starLevel - 1].Length;
            _active.Clear();
            if (!enabled) return;
            if (orders != null)
            {
                int specialCount = 0;
                foreach (var order in orders)
                {
                    bool isSpecial = IsSpecialOrder(order);
                    if (isSpecial)
                    {
                        if (specialCount >= 1) continue;
                    }
                    else if (CountRegularOrders() >= MaxActiveOrders)
                    {
                        continue;
                    }
                    if (!IsValid(order) || _active.Exists(existing => existing.orderId == order.orderId)) continue;
                    _active.Add(order.Copy());
                    if (isSpecial) specialCount++;
                }
            }
            FillVacancies();
        }

        private static bool IsSpecialOrder(CaravanOrderEntry order)
        {
            return order != null && !string.IsNullOrEmpty(order.orderId) && order.orderId.StartsWith("event_", StringComparison.Ordinal);
        }

        private int CountRegularOrders()
        {
            int n = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                var o = _active[i];
                if (o != null && !IsSpecialOrder(o)) n++;
            }
            return n;
        }

        internal void PublishUpdated(string reason) => EventBus.Publish(new CaravanOrdersUpdatedEvent(_active.Count, reason));

        private bool IsValid(CaravanOrderEntry order)
        {
            return order != null && !string.IsNullOrEmpty(order.orderId) && order.minStarLevel >= 1 && order.minStarLevel <= _starLevel &&
                order.remainingSeconds > 0f && order.remainingSeconds <= order.totalSeconds && !float.IsInfinity(order.totalSeconds) &&
                order.goldReward >= 0 && order.heartReward >= 0 && order.requirements != null && order.requirements.Length > 0 &&
                Array.TrueForAll(order.requirements, amount => (uint)amount.resource < ResourceInventory.ResourceCount && amount.amount > 0);
        }

        private bool FillVacancies()
        {
            if (CountRegularOrders() >= MaxActiveOrders) return false;
            // Fill with earlier orders when research still blocks higher-tier goods.
            bool added = false;
            for (int tier = _starLevel; tier >= 1 && CountRegularOrders() < MaxActiveOrders; tier--)
            {
                var pool = Templates[tier - 1];
                for (int attempt = 0; attempt < pool.Length && CountRegularOrders() < MaxActiveOrders; attempt++)
                {
                    var template = pool[_nextTemplate % pool.Length];
                    _nextTemplate = (_nextTemplate + 1) % pool.Length;
                    if (CanSupply != null && !Array.TrueForAll(template.requirements, item => CanSupply(item.resource))) continue;
                    if (_active.Exists(order => !IsSpecialOrder(order) && order.title == template.title)) continue;
                    var entry = template.Copy();
                    entry.orderId = Guid.NewGuid().ToString("N");
                    _active.Add(entry);
                    added = true;
                }
            }
            return added;
        }

        private static CaravanOrderEntry Template(int star, string title, TownResourceType first, int firstCount,
            TownResourceType second, int secondCount, int gold)
        {
            float seconds = 90f + 30f * star;
            return new CaravanOrderEntry
            {
                title = title, caravanName = "棉花商队", minStarLevel = star,
                requirements = new[] { new ResourceAmount(first, firstCount), new ResourceAmount(second, secondCount) },
                goldReward = gold, heartReward = star * 2, totalSeconds = seconds, remainingSeconds = seconds
            };
        }
    }
}

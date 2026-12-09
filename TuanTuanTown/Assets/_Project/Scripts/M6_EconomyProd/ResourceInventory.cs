using System;
using System.Collections.Generic;
using System.Text;
using TuanTuanTown.Core;

namespace TuanTuanTown.EconomyProd
{
    /// <summary>Serializable inventory snapshot for ISaveable.</summary>
    [Serializable]
    public class ResourceInventorySnapshot
    {
        public int[] amounts = new int[ResourceInventory.ResourceCount];
        public int[] capacities = new int[ResourceInventory.ResourceCount];
        public int[] produced = new int[ResourceInventory.ResourceCount];
        public int[] consumed = new int[ResourceInventory.ResourceCount];
    }

    /// <summary>Pure C# warehouse: per-resource stock, capacity clamping, atomic batch spend, production/consumption stats.</summary>
    public sealed class ResourceInventory
    {
        public const int ResourceCount = 19;
        public const int CurrencyCapacity = 99999;

        private readonly int[] _amounts = new int[ResourceCount];
        private readonly int[] _baseCapacities = new int[ResourceCount];
        private readonly int[] _produced = new int[ResourceCount];
        private readonly int[] _consumed = new int[ResourceCount];
        private int _extraStorageCapacity;
        private bool _useS7CurrencyCapacity;

        public int GetAmount(TownResourceType r) => _amounts[(int)r];
        public int GetCapacity(TownResourceType r)
        {
            if (r == TownResourceType.Gold || r == TownResourceType.HappyHeart)
                return _useS7CurrencyCapacity ? CurrencyCapacity : _baseCapacities[(int)r];
            return (int)Math.Min(int.MaxValue, (long)_baseCapacities[(int)r] + _extraStorageCapacity);
        }

        // A demolished warehouse stops accepting overflow. Existing stock remains spendable.
        public void SetExtraStorageCapacity(int bonus) => _extraStorageCapacity = Math.Max(0, bonus);
        public int GetTotalProduced(TownResourceType r) => _produced[(int)r];
        public int GetTotalConsumed(TownResourceType r) => _consumed[(int)r];

        public void SetCapacity(TownResourceType r, int capacity)
        {
            int i = (int)r;
            _baseCapacities[i] = Math.Max(0, capacity);
            _amounts[i] = Math.Min(_amounts[i], GetCapacity(r));
        }

        public void ResetFromConfig(EconomyConfigSO config)
        {
            _extraStorageCapacity = 0;
            _useS7CurrencyCapacity = config != null && config.enableMultiStarProgression;
            for (int i = 0; i < ResourceCount; i++)
            {
                _amounts[i] = 0;
                _baseCapacities[i] = 9999;
                _produced[i] = 0;
                _consumed[i] = 0;
            }

            if (config == null || config.resources == null) return;
            for (int i = 0; i < config.resources.Length; i++)
            {
                var spec = config.resources[i];
                if (spec == null) continue;
                int idx = (int)spec.resource;
                _baseCapacities[idx] = Math.Max(0, spec.capacity);
                _amounts[idx] = Math.Min(Math.Max(0, spec.startAmount), GetCapacity(spec.resource));
            }
        }

        public bool HasEnough(TownResourceType r, int amount) => _amounts[(int)r] >= amount;

        public bool HasEnough(ResourceAmount[] costs)
        {
            if (costs == null || costs.Length == 0) return true;
            Span<long> totals = stackalloc long[ResourceCount];
            SumCosts(costs, totals);
            return CanSpend(totals);
        }

        private static void SumCosts(ResourceAmount[] costs, Span<long> totals)
        {
            totals.Clear();
            foreach (var cost in costs)
            {
                if (cost.amount > 0) totals[(int)cost.resource] += cost.amount;
            }
        }

        private bool CanSpend(ReadOnlySpan<long> totals)
        {
            for (int i = 0; i < ResourceCount; i++)
            {
                if (totals[i] > _amounts[i]) return false;
            }
            return true;
        }

        /// <summary>Adds up to amount (clamped to capacity). Returns the amount actually stored.</summary>
        public int Add(TownResourceType r, int amount, string reason, bool countAsProduced = true)
        {
            if (amount <= 0) return 0;
            int i = (int)r;
            int old = _amounts[i];
            int capacity = GetCapacity(r);
            int next = (int)Math.Min(capacity, (long)old + amount);
            int delta = next - old;
            if (delta <= 0) return 0;

            _amounts[i] = next;
            if (countAsProduced) _produced[i] += delta;
            EventBus.Publish(new ResourceChangedEvent(r, old, next, delta, capacity, reason));
            return delta;
        }

        public bool TrySpend(TownResourceType r, int amount, string reason)
        {
            if (amount <= 0) return true;
            int i = (int)r;
            if (_amounts[i] < amount) return false;
            int old = _amounts[i];
            _amounts[i] = old - amount;
            _consumed[i] += amount;
            EventBus.Publish(new ResourceChangedEvent(r, old, _amounts[i], -amount, GetCapacity(r), reason));
            return true;
        }

        /// <summary>Atomically spends every cost entry, or nothing at all.</summary>
        public bool TrySpendBatch(ResourceAmount[] costs, string reason)
        {
            if (costs == null || costs.Length == 0) return true;
            Span<long> totals = stackalloc long[ResourceCount];
            SumCosts(costs, totals);
            if (!CanSpend(totals)) return false;

            Span<int> oldAmounts = stackalloc int[ResourceCount];
            Span<int> capacities = stackalloc int[ResourceCount];
            _amounts.AsSpan().CopyTo(oldAmounts);
            for (int i = 0; i < ResourceCount; i++) capacities[i] = GetCapacity((TownResourceType)i);
            for (int i = 0; i < ResourceCount; i++)
            {
                _amounts[i] -= (int)totals[i];
                _consumed[i] += (int)totals[i];
            }

            // Listeners may start another transaction. Publish this transaction's committed values.
            for (int i = 0; i < ResourceCount; i++)
            {
                int spent = (int)totals[i];
                if (spent > 0)
                    EventBus.Publish(new ResourceChangedEvent((TownResourceType)i, oldAmounts[i], oldAmounts[i] - spent, -spent, capacities[i], reason));
            }
            return true;
        }

        // Trades commit inputs and payouts together. The caller publishes changes after updating its own state.
        internal bool TryTrade(ResourceAmount[] costs, int gold, int hearts, string reason, out List<ResourceChangedEvent> changes)
        {
            changes = null;
            Span<long> totals = stackalloc long[ResourceCount];
            SumCosts(costs, totals);
            if (!CanSpend(totals)) return false;

            int goldIndex = (int)TownResourceType.Gold;
            int heartIndex = (int)TownResourceType.HappyHeart;
            if (gold > GetCapacity(TownResourceType.Gold) - (_amounts[goldIndex] - totals[goldIndex]) ||
                hearts > GetCapacity(TownResourceType.HappyHeart) - (_amounts[heartIndex] - totals[heartIndex])) return false;

            changes = new List<ResourceChangedEvent>(costs.Length + 2);
            for (int i = 0; i < ResourceCount; i++)
            {
                int earned = i == goldIndex ? gold : i == heartIndex ? hearts : 0;
                int spent = (int)totals[i];
                if (earned == 0 && spent == 0) continue;
                int old = _amounts[i];
                _amounts[i] = old - spent + earned;
                _consumed[i] += spent;
                _produced[i] += earned;
                var resource = (TownResourceType)i;
                changes.Add(new ResourceChangedEvent(resource, old, _amounts[i], earned - spent, GetCapacity(resource), reason));
            }
            return true;
        }

        public static string FormatCosts(ResourceAmount[] costs)
        {
            if (costs == null || costs.Length == 0) return "免费";
            var sb = new StringBuilder();
            for (int i = 0; i < costs.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(ResourceAmount.GetDisplayName(costs[i].resource)).Append('×').Append(costs[i].amount);
            }
            return sb.ToString();
        }

        public string FormatMissing(ResourceAmount[] costs)
        {
            if (costs == null || costs.Length == 0) return string.Empty;
            Span<long> totals = stackalloc long[ResourceCount];
            SumCosts(costs, totals);
            var sb = new StringBuilder();
            for (int i = 0; i < ResourceCount; i++)
            {
                long missing = totals[i] - _amounts[i];
                if (missing <= 0) continue;
                if (sb.Length > 0) sb.Append("、");
                sb.Append(ResourceAmount.GetDisplayName((TownResourceType)i)).Append("还差").Append(missing);
            }
            return sb.ToString();
        }

        public ResourceInventorySnapshot CaptureSnapshot()
        {
            var s = new ResourceInventorySnapshot();
            Array.Copy(_amounts, s.amounts, ResourceCount);
            Array.Copy(_baseCapacities, s.capacities, ResourceCount);
            Array.Copy(_produced, s.produced, ResourceCount);
            Array.Copy(_consumed, s.consumed, ResourceCount);
            return s;
        }

        public void RestoreSnapshot(ResourceInventorySnapshot s)
        {
            if (s == null) return;
            for (int i = 0; i < ResourceCount; i++)
            {
                if (s.capacities != null && i < s.capacities.Length) _baseCapacities[i] = Math.Max(0, s.capacities[i]);
                var resource = (TownResourceType)i;
                int capacity = GetCapacity(resource);
                int amount = ReadSnapshotEntry(s.amounts, i);
                _amounts[i] = !_useS7CurrencyCapacity || resource == TownResourceType.Gold || resource == TownResourceType.HappyHeart
                    ? Math.Min(amount, capacity)
                    : amount;
                _produced[i] = ReadSnapshotEntry(s.produced, i);
                _consumed[i] = ReadSnapshotEntry(s.consumed, i);
            }
            for (int i = 0; i < ResourceCount; i++)
            {
                var resource = (TownResourceType)i;
                EventBus.Publish(new ResourceChangedEvent(resource, _amounts[i], _amounts[i], 0, GetCapacity(resource), "读档"));
            }
        }

        private static int ReadSnapshotEntry(int[] values, int index)
            => values != null && index < values.Length ? Math.Max(0, values[index]) : 0;
    }
}

using System;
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
        public const int ResourceCount = 4;

        private readonly int[] _amounts = new int[ResourceCount];
        private readonly int[] _capacities = new int[ResourceCount];
        private readonly int[] _produced = new int[ResourceCount];
        private readonly int[] _consumed = new int[ResourceCount];

        public int GetAmount(TownResourceType r) => _amounts[(int)r];
        public int GetCapacity(TownResourceType r) => _capacities[(int)r];
        public int GetTotalProduced(TownResourceType r) => _produced[(int)r];
        public int GetTotalConsumed(TownResourceType r) => _consumed[(int)r];

        public void SetCapacity(TownResourceType r, int capacity)
        {
            int i = (int)r;
            _capacities[i] = Math.Max(0, capacity);
            if (_amounts[i] > _capacities[i]) _amounts[i] = _capacities[i];
        }

        public void ResetFromConfig(EconomyConfigSO config)
        {
            for (int i = 0; i < ResourceCount; i++)
            {
                _amounts[i] = 0;
                _capacities[i] = 9999;
                _produced[i] = 0;
                _consumed[i] = 0;
            }

            if (config == null || config.resources == null) return;
            for (int i = 0; i < config.resources.Length; i++)
            {
                var spec = config.resources[i];
                if (spec == null) continue;
                int idx = (int)spec.resource;
                _capacities[idx] = Math.Max(0, spec.capacity);
                _amounts[idx] = Math.Min(Math.Max(0, spec.startAmount), _capacities[idx]);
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
            int next = Math.Min(_capacities[i], old + amount);
            int delta = next - old;
            if (delta <= 0) return 0;

            _amounts[i] = next;
            if (countAsProduced) _produced[i] += delta;
            EventBus.Publish(new ResourceChangedEvent(r, old, next, delta, _capacities[i], reason));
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
            EventBus.Publish(new ResourceChangedEvent(r, old, _amounts[i], -amount, _capacities[i], reason));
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
            _capacities.AsSpan().CopyTo(capacities);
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
            Array.Copy(_capacities, s.capacities, ResourceCount);
            Array.Copy(_produced, s.produced, ResourceCount);
            Array.Copy(_consumed, s.consumed, ResourceCount);
            return s;
        }

        public void RestoreSnapshot(ResourceInventorySnapshot s)
        {
            if (s == null) return;
            for (int i = 0; i < ResourceCount; i++)
            {
                if (s.capacities != null && i < s.capacities.Length) _capacities[i] = s.capacities[i];
                if (s.amounts != null && i < s.amounts.Length) _amounts[i] = Math.Min(s.amounts[i], _capacities[i]);
                if (s.produced != null && i < s.produced.Length) _produced[i] = s.produced[i];
                if (s.consumed != null && i < s.consumed.Length) _consumed[i] = s.consumed[i];
                EventBus.Publish(new ResourceChangedEvent((TownResourceType)i, _amounts[i], _amounts[i], 0, _capacities[i], "读档"));
            }
        }
    }
}

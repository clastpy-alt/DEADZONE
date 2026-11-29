using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Economy
{
    /// <summary>
    /// The only place resources are changed. Rejects invalid amounts, never goes negative,
    /// clamps to capacity and raises Changed. Backed directly by PlayerData so it is always saved.
    /// </summary>
    public sealed class ResourceWallet
    {
        private readonly PlayerData data;
        private readonly Func<ResourceType, long> capacityProvider;
        private readonly object transactionGate = new object();
        private bool publishing;

        public event Action<ResourceType, long> Changed;

        public ResourceWallet(PlayerData data, Func<ResourceType, long> capacityProvider)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.capacityProvider = capacityProvider ?? throw new ArgumentNullException(nameof(capacityProvider));
        }

        public long Get(ResourceType type)
        {
            ResourceAmount entry = Find(type);
            return entry == null ? 0 : entry.amount;
        }

        public long GetCapacity(ResourceType type) => capacityProvider(type);

        public bool CanAfford(ResourceType type, long amount) => amount > 0 && Get(type) >= amount;

        /// <summary>Returns the amount actually added (0 for invalid input or when full).</summary>
        public long Add(ResourceType type, long amount)
        {
            lock (transactionGate)
            {
                if (publishing || amount <= 0) return 0;
                return AddUnlocked(type, amount);
            }
        }

        private long AddUnlocked(ResourceType type, long amount)
        {
            ResourceAmount entry = GetOrCreate(type);
            long room = Math.Max(0, capacityProvider(type) - entry.amount);
            long added = Math.Min(amount, room);
            if (added <= 0) return 0;

            entry.amount += added;
            Changed?.Invoke(type, entry.amount);
            return added;
        }

        /// <summary>Spends the full amount or nothing. False for invalid amounts or insufficient balance.</summary>
        public bool TrySpend(ResourceType type, long amount)
        {
            lock (transactionGate)
            {
                if (publishing || amount <= 0) return false;

                ResourceAmount entry = Find(type);
                if (entry == null || entry.amount < amount) return false;

                entry.amount -= amount;
                Changed?.Invoke(type, entry.amount);
                return true;
            }
        }

        private bool TryTotals(IReadOnlyList<ResourceAmount> costs, out Dictionary<ResourceType, long> totals)
        {
            totals = new Dictionary<ResourceType, long>();
            if (costs == null || costs.Count == 0) return false;
            try
            {
                foreach (ResourceAmount cost in costs)
                {
                    if (cost == null || cost.amount <= 0 || !Enum.IsDefined(typeof(ResourceType), cost.type)) return false;
                    totals.TryGetValue(cost.type, out long sum);
                    totals[cost.type] = checked(sum + cost.amount);
                }
            }
            catch (OverflowException)
            {
                return false;
            }

            foreach (KeyValuePair<ResourceType, long> pair in totals)
            {
                if (Get(pair.Key) < pair.Value) return false;
            }

            return true;
        }

        /// <summary>True when every line can be paid at the same time. Invalid lines (amount <= 0) make it false.</summary>
        public bool CanAffordAll(IReadOnlyList<ResourceAmount> costs)
        {
            lock (transactionGate)
            {
                if (publishing) return false;
                return TryTotals(costs, out _);
            }
        }

        /// <summary>All-or-nothing payment: either every line is charged, or nothing is changed.</summary>
        public bool TrySpendAll(IReadOnlyList<ResourceAmount> costs)
        {
            lock (transactionGate)
            {
                if (publishing || !TryTotals(costs, out var totals)) return false;
                var snapshots = new Dictionary<ResourceType, long>();
                foreach (var pair in totals) snapshots[pair.Key] = Get(pair.Key);

                foreach (var pair in totals)
                {
                    ResourceAmount entry = GetOrCreate(pair.Key);
                    entry.amount -= pair.Value;
                }

                publishing = true;
                try
                {
                    foreach (var pair in totals) Changed?.Invoke(pair.Key, Get(pair.Key));
                }
                catch
                {
                    foreach (var pair in snapshots)
                    {
                        ResourceAmount entry = GetOrCreate(pair.Key);
                        entry.amount = pair.Value;
                    }
                    throw;
                }
                finally
                {
                    publishing = false;
                }

                return true;
            }
        }

        private ResourceAmount Find(ResourceType type)
        {
            foreach (ResourceAmount r in data.resources)
            {
                if (r.type == type) return r;
            }
            return null;
        }

        private ResourceAmount GetOrCreate(ResourceType type)
        {
            ResourceAmount entry = Find(type);
            if (entry == null)
            {
                entry = new ResourceAmount { type = type, amount = 0 };
                data.resources.Add(entry);
            }
            return entry;
        }
    }
}

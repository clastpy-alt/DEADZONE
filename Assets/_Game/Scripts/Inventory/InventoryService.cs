using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.World;
using Deadzone.Troops;

namespace Deadzone.Inventory
{
    /// <summary>
    /// Owns the player's items and the rules for using them. Every use is validated first, then the items are removed, then the
    /// effect is applied; if the effect cannot be applied the items are given back. So a failed or repeated call never loses,
    /// duplicates or creates items or resources, and amounts can never become negative.
    /// </summary>
    public sealed class InventoryService
    {
        private readonly PlayerData data;
        private readonly ItemDatabase database;
        private readonly ResourceWallet wallet;
        private readonly HeroManager heroes;
        private readonly BuildingUpgradeService upgrades;
        private readonly Action onChanged;
        private bool busy;

        /// <summary>Set by Game after ResearchService is created so research speedups can be applied.</summary>
        public ResearchService Research { get; set; }
        /// <summary>Set by Game after TroopService is created so training speedups can be applied.</summary>
        public TroopService Troops { get; set; }

        /// <param name="onChanged">Called after a successful change (the game saves).</param>
        public InventoryService(PlayerData data, ItemDatabase database, ResourceWallet wallet, HeroManager heroes, BuildingUpgradeService upgrades, Action onChanged)
        {
            this.data = data;
            this.database = database;
            this.wallet = wallet;
            this.heroes = heroes;
            this.upgrades = upgrades;
            this.onChanged = onChanged;
            if (this.data.inventory == null) this.data.inventory = new List<InventoryItemData>();
        }

        public IReadOnlyList<InventoryItemData> Items => data.inventory;
        public ItemDatabase Database => database;

        public ItemDefinition GetDefinition(string itemId) => database.Get(itemId);

        public int Count(string itemId)
        {
            InventoryItemData stack = Find(itemId);
            return stack == null ? 0 : Math.Max(0, stack.amount);
        }

        private InventoryItemData Find(string itemId) => string.IsNullOrEmpty(itemId) ? null : data.inventory.Find(s => s.itemId == itemId);

        // ------------------------------------------------------------------ add / remove

        /// <summary>
        /// Gives the starting test items exactly once per save (the flag is stored in the save). Returns how many item kinds were
        /// given. Existing saves from before the inventory existed receive them once, too.
        /// </summary>
        public static int AddStarterItems(PlayerData data, ItemDatabase database)
        {
            if (data.inventory == null) data.inventory = new List<InventoryItemData>();
            if (data.starterItemsReceived) return 0;
            // A missing or empty database must not use up the one-time grant (the items would never arrive once the data exists).
            if (database == null || database.definitions.Count == 0) return 0;

            int given = 0;
            foreach (ItemDefinition item in database.definitions)
            {
                if (item == null || string.IsNullOrEmpty(item.itemId) || item.starterAmount <= 0) continue;
                InventoryItemData stack = data.inventory.Find(s => s.itemId == item.itemId);
                if (stack == null) { stack = new InventoryItemData { itemId = item.itemId }; data.inventory.Add(stack); }
                stack.amount = Math.Min(item.maxStack, Math.Max(0, stack.amount) + item.starterAmount);
                given++;
            }
            data.starterItemsReceived = true;
            return given;
        }

        /// <summary>Adds up to <paramref name="amount"/> items (capped by the stack limit). Returns the number actually added.</summary>
        public int Add(string itemId, int amount)
        {
            int added = AddInternal(itemId, amount);
            if (added > 0) Changed();
            return added;
        }

        private int AddInternal(string itemId, int amount)
        {
            ItemDefinition item = database.Get(itemId);
            if (item == null || amount <= 0) return 0;

            InventoryItemData stack = Find(itemId);
            int current = stack == null ? 0 : Math.Max(0, stack.amount);
            int added = Math.Min(amount, Math.Max(0, item.maxStack - current));
            if (added <= 0) return 0;

            if (stack == null) { stack = new InventoryItemData { itemId = itemId }; data.inventory.Add(stack); }
            stack.amount = current + added;
            return added;
        }

        private bool RemoveInternal(string itemId, int amount)
        {
            if (amount <= 0) return false;
            InventoryItemData stack = Find(itemId);
            if (stack == null || stack.amount < amount) return false;
            stack.amount -= amount;
            if (stack.amount <= 0) data.inventory.Remove(stack);
            return true;
        }

        /// <summary>Removes exactly <paramref name="amount"/> items or nothing.</summary>
        public bool TryRemove(string itemId, int amount)
        {
            if (!RemoveInternal(itemId, amount)) return false;
            Changed();
            return true;
        }

        // Hero progression publishes its inventory event after the roster and all item stacks are updated.
        internal bool TryExchange(string itemId, int amount, IReadOnlyDictionary<string, int> rewards = null)
        {
            if (busy || amount < 0 || (amount > 0 && Count(itemId) < amount)) return false;
            if (rewards != null)
            {
                foreach (var reward in rewards)
                {
                    ItemDefinition item = database.Get(reward.Key);
                    int remaining = Count(reward.Key) - (reward.Key == itemId ? amount : 0);
                    if (item == null || reward.Value <= 0 || (long)remaining + reward.Value > item.maxStack)
                        return false;
                }
            }

            if (amount > 0) RemoveInternal(itemId, amount);
            if (rewards != null)
                foreach (var reward in rewards) AddInternal(reward.Key, reward.Value);
            return true;
        }

        // ------------------------------------------------------------------ use

        /// <summary>The largest quantity that can be used on this target without wasting items (0 = cannot be used now).</summary>
        public int MaxUsable(string itemId, string targetId)
        {
            ItemDefinition item = database.Get(itemId);
            if (item == null || !item.IsUsable) return 0;
            int have = Count(itemId);
            if (have <= 0) return 0;
            long value = item.effectValue;
            if (value <= 0) return 0;

            switch (item.effect)
            {
                case ItemEffect.GrantResource:
                {
                    long room = Math.Max(0, wallet.GetCapacity(item.effectResource) - wallet.Get(item.effectResource));
                    return (int)Math.Min(have, room / value);
                }
                case ItemEffect.HeroExperience:
                {
                    // No waste: only as many books as fully fit. If not even one fits, a single book may overshoot (the last one).
                    long remaining = HeroXpRemaining(targetId);
                    if (remaining <= 0) return 0;
                    long whole = remaining / value;
                    return (int)Math.Min(have, Math.Max(1, whole));
                }
                case ItemEffect.ConstructionSpeedup:
                {
                    long remaining = upgrades.RemainingSeconds(upgrades.GetJob(targetId));
                    return remaining <= 0 ? 0 : (int)Math.Min(have, (remaining + value - 1) / value);
                }
                case ItemEffect.ResearchSpeedup:
                {
                    long remaining = Research != null ? Research.RemainingSeconds : 0;
                    return remaining <= 0 ? 0 : (int)Math.Min(have, (remaining + value - 1) / value);
                }
                case ItemEffect.TrainingSpeedup:
                {
                    if (Troops == null) return 0;
                    TrainingJobData job = !string.IsNullOrEmpty(targetId) ? Troops.GetJobById(targetId) : Troops.AnyRunningJob();
                    long remaining = Troops.RemainingSeconds(job);
                    return remaining <= 0 ? 0 : (int)Math.Min(have, (remaining + value - 1) / value);
                }
                case ItemEffect.GeneralSpeedup:
                {
                    // General speedup: remaining seconds of whichever queue targetId refers to
                    long remaining = GeneralRemaining(targetId);
                    return remaining <= 0 ? 0 : (int)Math.Min(have, (remaining + value - 1) / value);
                }
                case ItemEffect.AddVipPoints:
                    return have;
                case ItemEffect.AddRandomResource:
                {
                    // Usable while at least one basic resource still has room for one pack.
                    foreach (ResourceType type in PackPool())
                        if (wallet.GetCapacity(type) - wallet.Get(type) >= value) return have;
                    return 0;
                }
                default:
                    return 0;
            }
        }

        private long ApplyGeneralSpeedup(string targetId, long seconds)
        {
            if (!string.IsNullOrEmpty(targetId))
            {
                if (targetId.StartsWith("construction:"))
                    return upgrades.ApplySpeedup(targetId.Substring(13), seconds) ? seconds : 0;
                if (targetId == "research")
                    return (Research != null && Research.ApplySpeedup(seconds)) ? seconds : 0;
                if (targetId.StartsWith("training:"))
                {
                    if (Troops == null) return 0;
                    TrainingJobData tj2 = Troops.GetJobById(targetId.Substring(9));
                    return (tj2 != null && Troops.ApplySpeedup(tj2.jobId, seconds)) ? seconds : 0;
                }
                if (targetId.StartsWith("march:"))
                    return (Game.Marches != null && Game.Marches.ApplySpeedup(targetId.Substring(6), seconds)) ? seconds : 0;
            }
            // Auto-apply to the longest remaining queue
            long rc = upgrades.RemainingSeconds(null);
            long rr = Research != null ? Research.RemainingSeconds : 0;
            TrainingJobData tj = Troops?.AnyRunningJob();
            long rt = Troops != null ? Troops.RemainingSeconds(tj) : 0;
            MarchData march = Game.Marches != null ? Game.Marches.LongestMarch() : null;
            long rm = march != null ? Game.Marches.RemainingSeconds(march) : 0;
            long best = Math.Max(rc, Math.Max(rr, Math.Max(rt, rm)));
            if (best <= 0) return 0;
            if (rc == best) { ConstructionJobData cj = FindAnyConstructionJob(); return cj != null && upgrades.ApplySpeedup(cj.buildingId, seconds) ? seconds : 0; }
            if (rr == best) return (Research != null && Research.ApplySpeedup(seconds)) ? seconds : 0;
            if (rt == best) return (tj != null && Troops!.ApplySpeedup(tj.jobId, seconds)) ? seconds : 0;
            return Game.Marches.ApplySpeedup(march.marchId, seconds) ? seconds : 0;
        }

        private ConstructionJobData FindAnyConstructionJob()
        {
            if (!Game.IsInitialized || Game.Buildings == null) return null;
            foreach (Deadzone.Buildings.BuildingInstanceData b in Game.Buildings.Instances)
            {
                ConstructionJobData job = upgrades.GetJob(b.buildingId);
                if (job != null) return job;
            }
            return null;
        }

        private long GeneralRemaining(string targetId)
        {
            if (!string.IsNullOrEmpty(targetId))
            {
                // targetId encodes which queue: "construction:<id>", "research", "training:<jobId>"
                if (targetId.StartsWith("construction:"))
                    return upgrades.RemainingSeconds(upgrades.GetJob(targetId.Substring(13)));
                if (targetId == "research")
                    return Research != null ? Research.RemainingSeconds : 0;
                if (targetId.StartsWith("training:"))
                    return Troops != null ? Troops.RemainingSeconds(Troops.GetJobById(targetId.Substring(9))) : 0;
                if (targetId.StartsWith("march:"))
                {
                    MarchData chosen = Game.Marches != null ? FindMarch(targetId.Substring(6)) : null;
                    return chosen != null ? Game.Marches.RemainingSeconds(chosen) : 0;
                }
            }
            // Auto-pick the longest remaining queue (marches included)
            long c = upgrades.RemainingSeconds(null); // will return 0 for null job
            long r = Research != null ? Research.RemainingSeconds : 0;
            TrainingJobData tj = Troops?.AnyRunningJob();
            long t = Troops != null ? Troops.RemainingSeconds(tj) : 0;
            long m = Game.Marches != null && Game.Marches.LongestMarch() != null
                ? Game.Marches.RemainingSeconds(Game.Marches.LongestMarch()) : 0;
            return Math.Max(Math.Max(c, r), Math.Max(t, m));
        }

        private static MarchData FindMarch(string marchId)
        {
            if (Game.Marches == null || string.IsNullOrEmpty(marchId)) return null;
            foreach (MarchData march in Game.Marches.Marches) if (march.marchId == marchId) return march;
            return null;
        }

        private static readonly ResourceType[] RandomPackPool =
            { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold };

        private static ResourceType[] PackPool() => RandomPackPool;

        private long HeroXpRemaining(string heroId)
        {
            HeroInstanceData hero = heroes.Get(heroId);
            if (hero == null || hero.level >= HeroRules.MaxLevel) return 0;
            return Math.Max(0, HeroRules.XpToNext(hero.level) - hero.experience);
        }

        public ItemUseResult CanUse(string itemId, int quantity, string targetId)
        {
            ItemDefinition item = database.Get(itemId);
            if (item == null) return ItemUseResult.UnknownItem;
            if (quantity <= 0) return ItemUseResult.InvalidQuantity;
            int have = Count(itemId);
            if (have <= 0) return ItemUseResult.NotOwned;
            if (!item.IsUsable) return ItemUseResult.NotUsable;
            if (have < quantity) return ItemUseResult.NotEnoughItems;

            switch (item.TargetKind)
            {
                case ItemTargetKind.Hero:
                    if (string.IsNullOrEmpty(targetId)) return ItemUseResult.NoTarget;
                    if (heroes.Get(targetId) == null || heroes.GetDefinition(targetId) == null) return ItemUseResult.InvalidTarget;
                    break;
                case ItemTargetKind.Construction:
                    if (string.IsNullOrEmpty(targetId)) return ItemUseResult.NoTarget;
                    if (upgrades.GetJob(targetId) == null) return ItemUseResult.InvalidTarget;
                    break;
                case ItemTargetKind.Research:
                    if (Research == null || !Research.HasJob) return ItemUseResult.TargetFull;
                    break;
                case ItemTargetKind.Training:
                {
                    TrainingJobData tj = Troops != null
                        ? (!string.IsNullOrEmpty(targetId) ? Troops.GetJobById(targetId) : Troops.AnyRunningJob())
                        : null;
                    if (tj == null) return ItemUseResult.TargetFull;
                    break;
                }
                case ItemTargetKind.AnyQueue:
                    // General speedup: at least one queue must be running
                    if (GeneralRemaining(targetId) <= 0) return ItemUseResult.TargetFull;
                    break;
            }

            int max = MaxUsable(itemId, targetId);
            if (max <= 0) return item.effect == ItemEffect.GrantResource ? ItemUseResult.StorageFull : ItemUseResult.TargetFull;
            return quantity > max ? ItemUseResult.QuantityTooHigh : ItemUseResult.Success;
        }

        public ItemUseOutcome TryUse(string itemId, int quantity, string targetId)
        {
            if (busy) return new ItemUseOutcome(ItemUseResult.Busy);
            busy = true;
            try
            {
                ItemUseResult check = CanUse(itemId, quantity, targetId);
                if (check != ItemUseResult.Success) return new ItemUseOutcome(check);

                ItemDefinition item = database.Get(itemId);
                long total = item.effectValue * quantity;

                // Items first (so a second call cannot use the same items), effect second, give back if the effect did not happen.
                if (!RemoveInternal(itemId, quantity)) return new ItemUseOutcome(ItemUseResult.NotEnoughItems);

                long applied = ApplyEffect(item, total, targetId);
                if (applied <= 0)
                {
                    AddInternal(itemId, quantity);
                    return new ItemUseOutcome(item.effect == ItemEffect.GrantResource ? ItemUseResult.StorageFull : ItemUseResult.TargetFull);
                }

                Changed();
                return new ItemUseOutcome(ItemUseResult.Success, quantity, applied);
            }
            finally { busy = false; }
        }

        private long ApplyEffect(ItemDefinition item, long total, string targetId)
        {
            switch (item.effect)
            {
                case ItemEffect.GrantResource:
                {
                    long added = wallet.Add(item.effectResource, total);
                    if (added == total) return added;
                    if (added > 0) wallet.TrySpend(item.effectResource, added); // undo the partial grant, the items are given back by the caller
                    return 0;
                }
                case ItemEffect.HeroExperience:
                    return heroes.AddExperience(targetId, total);
                case ItemEffect.ConstructionSpeedup:
                    return upgrades.ApplySpeedup(targetId, total) ? total : 0;
                case ItemEffect.ResearchSpeedup:
                    return (Research != null && Research.ApplySpeedup(total)) ? total : 0;
                case ItemEffect.TrainingSpeedup:
                {
                    if (Troops == null) return 0;
                    TrainingJobData tj = !string.IsNullOrEmpty(targetId) ? Troops.GetJobById(targetId) : Troops.AnyRunningJob();
                    return (tj != null && Troops.ApplySpeedup(tj.jobId, total)) ? total : 0;
                }
                case ItemEffect.GeneralSpeedup:
                    return ApplyGeneralSpeedup(targetId, total);
                case ItemEffect.AddVipPoints:
                {
                    if (Game.Vip == null) return 0;
                    Game.Vip.AddExperience(total);
                    return total;
                }
                case ItemEffect.AddRandomResource:
                {
                    ResourceType[] pool = PackPool();
                    int start = UnityEngine.Random.Range(0, pool.Length);
                    for (int i = 0; i < pool.Length; i++)
                    {
                        ResourceType type = pool[(start + i) % pool.Length];
                        if (wallet.GetCapacity(type) - wallet.Get(type) < total) continue;
                        return wallet.Add(type, total);
                    }
                    return 0;
                }
                default:
                    return 0;
            }
        }

        // ------------------------------------------------------------------ hero XP books ("Train" button)

        /// <summary>
        /// The XP book the hero screen uses, chosen to waste as little experience as possible: the biggest owned book that still fits
        /// completely into the missing experience; if every book is bigger, the smallest one. Null when the hero cannot take
        /// experience (max level or full bar) or no book is owned - then no book is ever consumed.
        /// </summary>
        public ItemDefinition GetBestXpBook(string heroId)
        {
            long remaining = HeroXpRemaining(heroId);
            if (remaining <= 0) return null;

            ItemDefinition biggestFitting = null;
            ItemDefinition smallest = null;
            foreach (InventoryItemData stack in data.inventory)
            {
                ItemDefinition item = database.Get(stack.itemId);
                if (item == null || item.effect != ItemEffect.HeroExperience || stack.amount <= 0 || item.effectValue <= 0) continue;
                if (item.effectValue <= remaining && (biggestFitting == null || item.effectValue > biggestFitting.effectValue)) biggestFitting = item;
                if (smallest == null || item.effectValue < smallest.effectValue) smallest = item;
            }
            return biggestFitting != null ? biggestFitting : smallest;
        }

        /// <summary>Total experience of all owned XP books (for the hero screen).</summary>
        public long TotalXpBooksValue()
        {
            long total = 0;
            foreach (InventoryItemData stack in data.inventory)
            {
                ItemDefinition item = database.Get(stack.itemId);
                if (item != null && item.effect == ItemEffect.HeroExperience && stack.amount > 0) total += item.effectValue * stack.amount;
            }
            return total;
        }

        /// <summary>Uses one best-fitting XP book on the hero.</summary>
        public ItemUseOutcome UseBestXpBook(string heroId)
        {
            ItemDefinition book = GetBestXpBook(heroId);
            if (book == null) return new ItemUseOutcome(HeroXpRemaining(heroId) <= 0 ? ItemUseResult.TargetFull : ItemUseResult.NotOwned);
            return TryUse(book.itemId, 1, heroId);
        }

        private void Changed()
        {
            GameEvents.RaiseInventoryChanged();
            onChanged?.Invoke();
        }
    }
}

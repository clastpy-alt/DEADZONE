using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.SaveSystem;

namespace Deadzone.Equipment
{
    /// <summary>
    /// Owns the player's equipment: granting, equipping, unequipping, swapping and the paid upgrade. Every action validates first and
    /// changes state only afterwards; the upgrade charges with ResourceWallet.TrySpendAll (all-or-nothing). The wearer is stored on
    /// the piece itself, so one piece can never be worn by two heroes, and a failed or repeated call never loses or duplicates
    /// pieces or resources.
    /// </summary>
    public sealed class EquipmentService : IHeroEquipmentBonus
    {
        private readonly PlayerData data;
        private readonly EquipmentDatabase database;
        private readonly HeroManager heroes;
        private readonly ResourceWallet wallet;
        private readonly Action onChanged;
        private bool busy;

        /// <param name="onChanged">Called after a successful change (the game recalculates power and saves).</param>
        public EquipmentService(PlayerData data, EquipmentDatabase database, HeroManager heroes, ResourceWallet wallet, Action onChanged)
        {
            this.data = data;
            this.database = database;
            this.heroes = heroes;
            this.wallet = wallet;
            this.onChanged = onChanged;
            if (this.data.equipment == null) this.data.equipment = new List<EquipmentInstanceData>();
            Repair();
        }

        public IReadOnlyList<EquipmentInstanceData> Owned => data.equipment;
        public EquipmentDatabase Database => database;
        public EquipmentConfig Config => database.Config;
        public int MaxLevel => Config.MaxLevel;

        public EquipmentInstanceData Get(string instanceId) => string.IsNullOrEmpty(instanceId) ? null : data.equipment.Find(e => e.instanceId == instanceId);
        public EquipmentDefinition GetDefinition(EquipmentInstanceData piece) => piece == null ? null : database.Get(piece.definitionId);

        /// <summary>Repairs impossible saved states: one piece per hero slot (extra pieces go back to the bag), no pieces for missing heroes.</summary>
        private void Repair()
        {
            var taken = new HashSet<string>();
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                if (!piece.IsEquipped) { piece.equippedHeroId = null; continue; }
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition == null || heroes.Get(piece.equippedHeroId) == null) { piece.equippedHeroId = null; continue; }
                if (!taken.Add(piece.equippedHeroId + "|" + (int)definition.slot)) piece.equippedHeroId = null;
            }
        }

        // ------------------------------------------------------------------ granting

        /// <summary>
        /// Gives one of every defined piece exactly once per save (flag stored in the save) so the system can be tried before loot
        /// exists. A missing or empty database does not use up the grant. Returns the number of pieces given.
        /// </summary>
        public static int AddStarterEquipment(PlayerData data, EquipmentDatabase database)
        {
            if (data.equipment == null) data.equipment = new List<EquipmentInstanceData>();
            if (data.starterEquipmentReceived) return 0;
            if (database == null || database.definitions.Count == 0) return 0;

            int given = 0;
            foreach (EquipmentDefinition definition in database.definitions)
            {
                if (definition == null || string.IsNullOrEmpty(definition.equipmentId)) continue;
                data.equipment.Add(NewPiece(definition.equipmentId));
                given++;
            }
            data.starterEquipmentReceived = true;
            return given;
        }

        private static EquipmentInstanceData NewPiece(string definitionId) =>
            new EquipmentInstanceData { instanceId = Guid.NewGuid().ToString("N"), definitionId = definitionId, level = 1 };

        /// <summary>Adds a new piece (future loot/shop). Null for an unknown definition.</summary>
        public EquipmentInstanceData Grant(string definitionId)
        {
            if (database.Get(definitionId) == null) return null;
            EquipmentInstanceData piece = NewPiece(definitionId);
            data.equipment.Add(piece);
            Changed(null);
            return piece;
        }

        // ------------------------------------------------------------------ crafting (03.3.2)

        public List<ResourceAmount> CraftCost(string recipeId) => Config.CraftCost(recipeId);

        /// <summary>First recipe whose output sits in 'slot' (design order).</summary>
        public EquipmentConfig.CraftRecipe FindRecipeForSlot(EquipmentSlot slot)
        {
            if (Config.craftRecipes == null) return null;
            foreach (EquipmentConfig.CraftRecipe recipe in Config.craftRecipes)
            {
                if (recipe == null || string.IsNullOrEmpty(recipe.outputEquipmentId)) continue;
                EquipmentDefinition definition = database.Get(recipe.outputEquipmentId);
                if (definition != null && definition.slot == slot) return recipe;
            }
            return null;
        }

        public EquipmentResult CanCraft(string recipeId)
        {
            EquipmentConfig.CraftRecipe recipe = Config.GetRecipe(recipeId);
            if (recipe == null) return EquipmentResult.UnknownRecipe;
            if (database.Get(recipe.outputEquipmentId) == null) return EquipmentResult.UnknownDefinition;
            return wallet.CanAffordAll(CraftCost(recipeId)) ? EquipmentResult.Success : EquipmentResult.NotEnoughResources;
        }

        /// <summary>Pays the recipe cost once (all or nothing) and grants a new level-1 piece.</summary>
        public EquipmentResult TryCraft(string recipeId, out EquipmentInstanceData crafted)
        {
            crafted = null;
            if (busy) return EquipmentResult.Busy;
            busy = true;
            try
            {
                EquipmentResult check = CanCraft(recipeId);
                if (check != EquipmentResult.Success) return check;
                List<ResourceAmount> cost = CraftCost(recipeId);
                if (!wallet.TrySpendAll(cost)) return EquipmentResult.NotEnoughResources;
                crafted = Grant(Config.GetRecipe(recipeId).outputEquipmentId);
                return crafted != null ? EquipmentResult.Success : EquipmentResult.UnknownDefinition;
            }
            finally { busy = false; }
        }

        // ------------------------------------------------------------------ queries

        public EquipmentInstanceData GetEquipped(string heroId, EquipmentSlot slot)
        {
            if (string.IsNullOrEmpty(heroId)) return null;
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                if (piece.equippedHeroId != heroId) continue;
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition != null && definition.slot == slot) return piece;
            }
            return null;
        }

        /// <summary>All owned pieces of a slot (worn by anyone or not), best rarity and level first.</summary>
        public List<EquipmentInstanceData> GetPieces(EquipmentSlot slot)
        {
            var list = new List<EquipmentInstanceData>();
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition != null && definition.slot == slot) list.Add(piece);
            }
            list.Sort((a, b) =>
            {
                int byRarity = (int)database.Get(b.definitionId).rarity - (int)database.Get(a.definitionId).rarity;
                if (byRarity != 0) return byRarity;
                int byLevel = b.level - a.level;
                return byLevel != 0 ? byLevel : string.CompareOrdinal(a.instanceId, b.instanceId);
            });
            return list;
        }

        public HeroStats GetStats(EquipmentInstanceData piece)
        {
            EquipmentDefinition definition = GetDefinition(piece);
            return definition == null ? default : definition.GetStats(piece.level, Config);
        }

        public long GetPower(EquipmentInstanceData piece)
        {
            EquipmentDefinition definition = GetDefinition(piece);
            return definition == null ? 0 : definition.GetPower(piece.level, Config);
        }

        public HeroStats GetBonusStats(string heroId) => SumStats(heroId, null, null);

        public long GetBonusPower(string heroId) => SumFlatPower(heroId, null, null);

        private HeroStats SumStats(string heroId, EquipmentSlot? replacedSlot, EquipmentInstanceData replacement)
        {
            HeroStats total = default;
            if (string.IsNullOrEmpty(heroId)) return total;
            var setCounts = new Dictionary<string, int>();
            void CountSet(EquipmentDefinition d)
            {
                if (d != null && !string.IsNullOrEmpty(d.setId)) setCounts[d.setId] = (setCounts.TryGetValue(d.setId, out int n) ? n : 0) + 1;
            }
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                if (piece.equippedHeroId != heroId) continue;
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition == null) continue;
                if (replacedSlot.HasValue && definition.slot == replacedSlot.Value) continue;
                total = HeroRules.Add(total, definition.GetStats(piece.level, Config));
                CountSet(definition);
            }
            if (replacement != null)
            {
                total = HeroRules.Add(total, GetStats(replacement));
                CountSet(GetDefinition(replacement));
            }
            foreach (KeyValuePair<string, int> entry in setCounts) total = HeroRules.Add(total, Config.SetBonus(Config.GetSet(entry.Key), entry.Value));
            return total;
        }

        /// <summary>How many pieces the set has in the game (the 'n' of "2/5").</summary>
        public int SetSize(string setId)
        {
            int n = 0;
            foreach (EquipmentDefinition definition in database.definitions) if (definition != null && definition.setId == setId) n++;
            return n;
        }

        /// <summary>How many pieces of a set the hero would wear, optionally if 'replacement' took its slot (the equipment screen's preview).</summary>
        public int SetPieces(string heroId, string setId, EquipmentSlot? replacedSlot = null, EquipmentInstanceData replacement = null)
        {
            if (string.IsNullOrEmpty(heroId) || string.IsNullOrEmpty(setId)) return 0;
            int count = 0;
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                if (piece.equippedHeroId != heroId) continue;
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition == null || definition.setId != setId) continue;
                if (replacedSlot.HasValue && definition.slot == replacedSlot.Value) continue;
                count++;
            }
            EquipmentDefinition replacementDefinition = GetDefinition(replacement);
            if (replacementDefinition != null && replacementDefinition.setId == setId) count++;
            return count;
        }

        private long SumFlatPower(string heroId, EquipmentSlot? replacedSlot, EquipmentInstanceData replacement)
        {
            long total = 0;
            if (string.IsNullOrEmpty(heroId)) return total;
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                if (piece.equippedHeroId != heroId) continue;
                EquipmentDefinition definition = database.Get(piece.definitionId);
                if (definition == null) continue;
                if (replacedSlot.HasValue && definition.slot == replacedSlot.Value) continue;
                total += definition.GetFlatPower(piece.level, Config);
            }
            EquipmentDefinition replacementDefinition = GetDefinition(replacement);
            if (replacementDefinition != null) total += replacementDefinition.GetFlatPower(replacement.level, Config);
            return total;
        }

        /// <summary>Hero stats and power if 'piece' replaced whatever the hero wears in that slot (null piece = slot emptied). Nothing is changed.</summary>
        public void Preview(string heroId, EquipmentSlot slot, EquipmentInstanceData piece, out HeroStats stats, out long power)
        {
            stats = HeroRules.Add(heroes.GetBaseStats(heroId), SumStats(heroId, slot, piece));
            power = HeroRules.PowerOf(stats) + SumFlatPower(heroId, slot, piece);
        }

        // ------------------------------------------------------------------ equip / unequip

        public EquipmentResult CanEquip(string heroId, string instanceId)
        {
            if (heroes.Get(heroId) == null || heroes.GetDefinition(heroId) == null) return EquipmentResult.UnknownHero;
            EquipmentInstanceData piece = Get(instanceId);
            if (piece == null) return EquipmentResult.UnknownEquipment;
            if (GetDefinition(piece) == null) return EquipmentResult.UnknownDefinition;
            if (piece.equippedHeroId == heroId) return EquipmentResult.AlreadyEquipped;
            if (piece.IsEquipped) return EquipmentResult.EquippedElsewhere;
            return EquipmentResult.Success;
        }

        /// <summary>Wears the piece. A piece already in that slot goes back to the bag (swap). A piece worn by another hero is refused.</summary>
        public EquipmentResult Equip(string heroId, string instanceId)
        {
            if (busy) return EquipmentResult.Busy;
            busy = true;
            try
            {
                EquipmentResult check = CanEquip(heroId, instanceId);
                if (check != EquipmentResult.Success) return check;

                EquipmentInstanceData piece = Get(instanceId);
                EquipmentInstanceData old = GetEquipped(heroId, GetDefinition(piece).slot);
                if (old != null) old.equippedHeroId = null;
                piece.equippedHeroId = heroId;
                Changed(heroId);
                return EquipmentResult.Success;
            }
            finally { busy = false; }
        }

        public EquipmentResult Unequip(string instanceId)
        {
            if (busy) return EquipmentResult.Busy;
            busy = true;
            try
            {
                EquipmentInstanceData piece = Get(instanceId);
                if (piece == null) return EquipmentResult.UnknownEquipment;
                if (!piece.IsEquipped) return EquipmentResult.NotEquipped;
                string heroId = piece.equippedHeroId;
                piece.equippedHeroId = null;
                Changed(heroId);
                return EquipmentResult.Success;
            }
            finally { busy = false; }
        }

        // ------------------------------------------------------------------ upgrade

        public List<ResourceAmount> UpgradeCost(EquipmentInstanceData piece)
        {
            EquipmentDefinition definition = GetDefinition(piece);
            return definition == null ? new List<ResourceAmount>() : Config.UpgradeCost(definition.rarity, piece.level);
        }

        public EquipmentResult CanUpgrade(string instanceId)
        {
            EquipmentInstanceData piece = Get(instanceId);
            if (piece == null) return EquipmentResult.UnknownEquipment;
            if (GetDefinition(piece) == null) return EquipmentResult.UnknownDefinition;
            if (piece.level >= MaxLevel) return EquipmentResult.MaxLevel;
            return wallet.CanAffordAll(UpgradeCost(piece)) ? EquipmentResult.Success : EquipmentResult.NotEnoughResources;
        }

        /// <summary>Charges the cost once (all or nothing), then raises the level by exactly one.</summary>
        public EquipmentResult TryUpgrade(string instanceId)
        {
            if (busy) return EquipmentResult.Busy;
            busy = true;
            try
            {
                EquipmentResult check = CanUpgrade(instanceId);
                if (check != EquipmentResult.Success) return check;

                EquipmentInstanceData piece = Get(instanceId);
                if (!wallet.TrySpendAll(UpgradeCost(piece))) return EquipmentResult.NotEnoughResources;
                piece.level++;
                Changed(piece.equippedHeroId);
                return EquipmentResult.Success;
            }
            finally { busy = false; }
        }

        // ------------------------------------------------------------------ safety: lock and dismantle (03.3.3)

        /// <summary>Locks or unlocks a piece. Idempotent; a locked piece survives every dismantle, single or bulk.</summary>
        public EquipmentResult SetLocked(string instanceId, bool locked)
        {
            EquipmentInstanceData piece = Get(instanceId);
            if (piece == null) return EquipmentResult.UnknownEquipment;
            if (piece.locked == locked) return EquipmentResult.Success;
            piece.locked = locked;
            Changed(null);
            return EquipmentResult.Success;
        }

        /// <summary>The refund preview shown before the player confirms: exactly what Dismantle would pay.</summary>
        public List<ResourceAmount> DismantleRefund(EquipmentInstanceData piece)
        {
            EquipmentDefinition definition = GetDefinition(piece);
            return definition == null ? new List<ResourceAmount>() : Config.DismantleRefund(definition.rarity, piece.level);
        }

        /// <summary>Merged refund of several pieces (bulk preview). Pieces that Dismantle would refuse are left out.</summary>
        public List<ResourceAmount> DismantleRefund(IEnumerable<string> instanceIds)
        {
            var totals = new Dictionary<ResourceType, long>();
            var seen = new HashSet<string>();
            foreach (string id in instanceIds)
            {
                if (id == null || !seen.Add(id)) continue;
                EquipmentInstanceData piece = Get(id);
                if (piece == null || piece.IsEquipped || piece.locked) continue;
                foreach (ResourceAmount line in DismantleRefund(piece))
                    totals[line.type] = (totals.TryGetValue(line.type, out long now) ? now : 0) + line.amount;
            }
            return Merge(totals);
        }

        private static List<ResourceAmount> Merge(Dictionary<ResourceType, long> totals)
        {
            var result = new List<ResourceAmount>();
            foreach (KeyValuePair<ResourceType, long> entry in totals) result.Add(new ResourceAmount { type = entry.Key, amount = entry.Value });
            result.Sort((a, b) => ((int)a.type).CompareTo((int)b.type));
            return result;
        }

        public EquipmentResult CanDismantle(string instanceId)
        {
            EquipmentInstanceData piece = Get(instanceId);
            if (piece == null) return EquipmentResult.UnknownEquipment;
            if (GetDefinition(piece) == null) return EquipmentResult.UnknownDefinition;
            if (piece.IsEquipped) return EquipmentResult.InUse;
            if (piece.locked) return EquipmentResult.Locked;
            foreach (ResourceAmount line in DismantleRefund(piece))
                if (wallet.GetCapacity(line.type) - wallet.Get(line.type) < line.amount) return EquipmentResult.StorageFull;
            return EquipmentResult.Success;
        }

        /// <summary>
        /// Removes the piece and pays the refund shown by DismantleRefund, all or nothing. Worn and locked pieces are refused, and a second
        /// call for the same piece finds nothing, so a double tap never pays twice.
        /// </summary>
        public EquipmentResult Dismantle(string instanceId)
        {
            if (busy) return EquipmentResult.Busy;
            busy = true;
            try { return DismantleOne(instanceId); }
            finally { busy = false; }
        }

        private EquipmentResult DismantleOne(string instanceId)
        {
            EquipmentResult check = CanDismantle(instanceId);
            if (check != EquipmentResult.Success) return check;
            EquipmentInstanceData piece = Get(instanceId);
            List<ResourceAmount> refund = DismantleRefund(piece);
            data.equipment.Remove(piece);
            foreach (ResourceAmount line in refund) wallet.Add(line.type, line.amount);
            Changed(null);
            return EquipmentResult.Success;
        }

        /// <summary>What a bulk dismantle did: how many pieces went, what was protected and the refund actually paid.</summary>
        public readonly struct BulkDismantle
        {
            public readonly int dismantled, skippedInUse, skippedLocked, skippedStorage, skippedUnknown;
            public readonly List<ResourceAmount> refund;

            public BulkDismantle(int dismantled, int inUse, int locked, int storage, int unknown, List<ResourceAmount> refund)
            {
                this.dismantled = dismantled; skippedInUse = inUse; skippedLocked = locked; skippedStorage = storage; skippedUnknown = unknown; this.refund = refund;
            }

            public int Skipped => skippedInUse + skippedLocked + skippedStorage + skippedUnknown;
        }

        /// <summary>
        /// Dismantles several pieces (each id once). Worn and locked pieces are always kept; a piece whose refund would not fit is kept too.
        /// Pieces are checked one by one, so the result is exact even when an earlier refund fills the storage.
        /// </summary>
        public BulkDismantle DismantleMany(IEnumerable<string> instanceIds)
        {
            var refund = new Dictionary<ResourceType, long>();
            int done = 0, inUse = 0, locked = 0, storage = 0, unknown = 0;
            if (busy || instanceIds == null) return new BulkDismantle(0, 0, 0, 0, 0, new List<ResourceAmount>());
            busy = true;
            try
            {
                var seen = new HashSet<string>();
                foreach (string id in new List<string>(instanceIds))
                {
                    if (id == null || !seen.Add(id)) continue;
                    EquipmentInstanceData piece = Get(id);
                    List<ResourceAmount> lines = piece == null ? null : DismantleRefund(piece);
                    switch (DismantleOne(id))
                    {
                        case EquipmentResult.Success:
                            done++;
                            foreach (ResourceAmount line in lines) refund[line.type] = (refund.TryGetValue(line.type, out long now) ? now : 0) + line.amount;
                            break;
                        case EquipmentResult.InUse: inUse++; break;
                        case EquipmentResult.Locked: locked++; break;
                        case EquipmentResult.StorageFull: storage++; break;
                        default: unknown++; break;
                    }
                }
            }
            finally { busy = false; }
            return new BulkDismantle(done, inUse, locked, storage, unknown, Merge(refund));
        }

        /// <summary>Pieces a "dismantle the spare ones" action may offer: in the bag, not locked, at most the given rarity.</summary>
        public List<EquipmentInstanceData> Spare(Rarity upTo)
        {
            var list = new List<EquipmentInstanceData>();
            foreach (EquipmentInstanceData piece in data.equipment)
            {
                EquipmentDefinition definition = GetDefinition(piece);
                if (definition != null && !piece.IsEquipped && !piece.locked && definition.rarity <= upTo) list.Add(piece);
            }
            return list;
        }

        private void Changed(string heroId)
        {
            GameEvents.RaiseEquipmentChanged();
            if (!string.IsNullOrEmpty(heroId)) GameEvents.RaiseHeroChanged(heroId);
            onChanged?.Invoke();
        }
    }
}
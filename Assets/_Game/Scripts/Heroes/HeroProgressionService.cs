using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Inventory;
using Deadzone.SaveSystem;

namespace Deadzone.Heroes
{
    public enum HeroProgressionResult
    {
        Success, Busy, Invalid, NotOwned, AlreadyOwned, NoTickets, NoShards, MaxStars,
        SkillLocked, MaxSkill, HeroLevelRequired, NoResources, DailyUsed, InventoryFull, Stale
    }

    public readonly struct RecruitReward
    {
        public readonly HeroDefinition hero;
        public readonly int shards;

        public RecruitReward(HeroDefinition hero, int shards)
        {
            this.hero = hero;
            this.shards = shards;
        }
    }

    /// <summary>Local, free-to-earn recruitment and saved star/skill advancement.</summary>
    public sealed class HeroProgressionService
    {
        public const string TicketId = "recruitment_ticket";
        public const string AbilityBookId = "ability_book";
        private readonly PlayerData player;
        private readonly HeroManager heroes;
        private readonly InventoryService inventory;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Action onChanged;
        private readonly Func<int, int> roll;
        private bool busy;

        public HeroProgressionConfig Config { get; }
        public int Tickets => inventory.Count(TicketId);
        public bool DailyAvailable => CurrentDay > player.lastFreeRecruitmentDay;
        private long CurrentDay => Math.Max(0L, Math.Max(player.lastSeenUtc, clock.UtcNowSeconds)) / 86400L + 1L;

        public HeroProgressionService(PlayerData player, HeroManager heroes, InventoryService inventory,
            ResourceWallet wallet, IGameClock clock, HeroProgressionConfig config, Action onChanged, Func<int, int> roll = null)
        {
            this.player = player;
            this.heroes = heroes;
            this.inventory = inventory;
            this.wallet = wallet;
            this.clock = clock;
            this.onChanged = onChanged;
            this.roll = roll ?? new Func<int, int>(new Random().Next);
            Config = config;
        }

        public static string ShardId(string heroId) => "shard_" + heroId;
        public int Shards(string heroId) => inventory.Count(ShardId(heroId));
        public int UnlockCost(HeroDefinition hero) => Config.RankOf(hero.rarity).unlockShards;

        public HeroProgressionResult TryRecruit(int count, bool daily, out IReadOnlyList<RecruitReward> result)
        {
            result = Array.Empty<RecruitReward>();
            if (busy) return HeroProgressionResult.Busy;
            if ((count != 1 && count != 10) || (daily && count != 1)) return HeroProgressionResult.Invalid;
            long day = CurrentDay;
            if (daily && day <= player.lastFreeRecruitmentDay) return HeroProgressionResult.DailyUsed;
            if (!daily && Tickets < count) return HeroProgressionResult.NoTickets;

            busy = true;
            try
            {
                var pools = new Dictionary<Rarity, List<HeroDefinition>>();
                int total = 0;
                foreach (HeroProgressionConfig.Rank rank in Config.ranks)
                {
                    if (rank.weight == 0) continue;
                    if (rank.weight < 0 || rank.weight > int.MaxValue - total || rank.duplicateShards <= 0 ||
                        rank.duplicateShards > int.MaxValue / 10 || pools.ContainsKey(rank.rarity))
                        return HeroProgressionResult.Invalid;
                    var pool = heroes.Database.definitions.FindAll(hero => hero != null && hero.rarity == rank.rarity);
                    if (pool.Count == 0) return HeroProgressionResult.Invalid;
                    pools.Add(rank.rarity, pool);
                    total += rank.weight;
                }
                if (total == 0 || Config.dailyTicketReward < 0 || Config.dailyLockedHeroShards < 0)
                    return HeroProgressionResult.Invalid;

                var recruits = new List<RecruitReward>(count);
                var unlocked = new HashSet<string>();
                var rewards = new Dictionary<string, int>();
                for (int i = 0; i < count; i++)
                {
                    int draw = roll(total);
                    foreach (HeroProgressionConfig.Rank rank in Config.ranks)
                    {
                        if (rank.weight == 0) continue;
                        draw -= rank.weight;
                        if (draw >= 0) continue;
                        List<HeroDefinition> pool = pools[rank.rarity];
                        HeroDefinition hero = pool[roll(pool.Count)];
                        int shards = heroes.Get(hero.heroId) == null && unlocked.Add(hero.heroId) ? 0 : rank.duplicateShards;
                        if (shards > 0)
                        {
                            string itemId = ShardId(hero.heroId);
                            rewards.TryGetValue(itemId, out int existing);
                            rewards[itemId] = existing + shards;
                        }
                        recruits.Add(new RecruitReward(hero, shards));
                        break;
                    }
                }

                if (daily && Config.dailyTicketReward > 0) rewards.Add(TicketId, Config.dailyTicketReward);
                if (daily && Config.dailyLockedHeroShards > 0)
                {
                    foreach (HeroDefinition hero in heroes.Database.definitions)
                    {
                        if (hero == null || UnlockCost(hero) <= 0 || heroes.Get(hero.heroId) != null || unlocked.Contains(hero.heroId))
                            continue;
                        string shardId = ShardId(hero.heroId);
                        int remaining = Math.Max(0, UnlockCost(hero) - inventory.Count(shardId));
                        if (remaining > 0) rewards.Add(shardId, Math.Min(Config.dailyLockedHeroShards, remaining));
                    }
                }
                if (!inventory.TryExchange(TicketId, daily ? 0 : count, rewards)) return HeroProgressionResult.InventoryFull;
                foreach (RecruitReward reward in recruits)
                    if (reward.shards == 0) player.heroes.Add(new HeroInstanceData { heroId = reward.hero.heroId });
                if (daily) player.lastFreeRecruitmentDay = day;
                result = recruits;
                Publish(unlocked, true);
                return HeroProgressionResult.Success;
            }
            finally { busy = false; }
        }

        public HeroProgressionResult TryUnlock(string heroId)
        {
            if (busy) return HeroProgressionResult.Busy;
            HeroDefinition hero = heroes.GetDefinition(heroId);
            if (hero == null || UnlockCost(hero) <= 0) return HeroProgressionResult.Invalid;
            if (heroes.Get(heroId) != null) return HeroProgressionResult.AlreadyOwned;
            return SpendShards(heroId, UnlockCost(hero), () => player.heroes.Add(new HeroInstanceData { heroId = heroId }));
        }

        public HeroProgressionResult CheckStar(string heroId)
        {
            HeroInstanceData hero = heroes.Get(heroId);
            if (hero == null) return HeroProgressionResult.NotOwned;
            if (hero.stars >= HeroRules.MaxStars) return HeroProgressionResult.MaxStars;
            int cost = Config.StarCost(hero.stars);
            if (cost <= 0) return HeroProgressionResult.Invalid;
            return Shards(heroId) >= cost ? HeroProgressionResult.Success : HeroProgressionResult.NoShards;
        }

        public HeroProgressionResult TryRaiseStar(string heroId, int expectedStars)
        {
            if (busy) return HeroProgressionResult.Busy;
            HeroProgressionResult check = CheckStar(heroId);
            if (check != HeroProgressionResult.Success) return check;
            HeroInstanceData hero = heroes.Get(heroId);
            if (hero.stars != expectedStars) return HeroProgressionResult.Stale;
            return SpendShards(heroId, Config.StarCost(hero.stars), () => hero.stars++);
        }

        private HeroProgressionResult SpendShards(string heroId, int cost, Action apply)
        {
            busy = true;
            try
            {
                if (!inventory.TryExchange(ShardId(heroId), cost)) return HeroProgressionResult.NoShards;
                apply();
                Publish(new[] { heroId }, true);
                return HeroProgressionResult.Success;
            }
            finally { busy = false; }
        }

        public HeroProgressionResult CheckSkill(string heroId, string abilityId)
        {
            HeroInstanceData hero = heroes.Get(heroId);
            if (hero == null) return HeroProgressionResult.NotOwned;
            HeroAbility ability = heroes.GetDefinition(heroId)?.abilities.Find(entry => entry.abilityId == abilityId);
            if (ability == null) return HeroProgressionResult.Invalid;
            if (!ability.IsUnlocked(hero.stars)) return HeroProgressionResult.SkillLocked;
            int level = hero.SkillLevel(abilityId);
            if (level >= HeroProgressionConfig.MaxSkillLevel) return HeroProgressionResult.MaxSkill;
            int books = Config.SkillBookCost(level + 1);
            if (books <= 0) return HeroProgressionResult.Invalid;
            if (hero.level < Config.RequiredHeroLevel(level + 1)) return HeroProgressionResult.HeroLevelRequired;
            return inventory.Count(AbilityBookId) >= books ? HeroProgressionResult.Success : HeroProgressionResult.NoResources;
        }

        public HeroProgressionResult TryRaiseSkill(string heroId, string abilityId, int expectedLevel)
        {
            if (busy) return HeroProgressionResult.Busy;
            HeroProgressionResult check = CheckSkill(heroId, abilityId);
            if (check != HeroProgressionResult.Success) return check;
            HeroInstanceData hero = heroes.Get(heroId);
            if (hero.SkillLevel(abilityId) != expectedLevel) return HeroProgressionResult.Stale;
            busy = true;
            try
            {
                if (!inventory.TryExchange(AbilityBookId, Config.SkillBookCost(expectedLevel + 1))) return HeroProgressionResult.NoResources;
                hero.skills ??= new List<HeroSkillProgress>();
                HeroSkillProgress skill = hero.skills.Find(entry => entry.abilityId == abilityId);
                if (skill == null)
                {
                    skill = new HeroSkillProgress { abilityId = abilityId };
                    hero.skills.Add(skill);
                }
                skill.level = expectedLevel + 1;
                Publish(new[] { heroId }, true);
                return HeroProgressionResult.Success;
            }
            finally { busy = false; }
        }

        private void Publish(IEnumerable<string> changedHeroes, bool inventoryChanged)
        {
            onChanged?.Invoke();
            foreach (string id in changedHeroes) GameEvents.RaiseHeroChanged(id);
            if (inventoryChanged) GameEvents.RaiseInventoryChanged();
        }
    }
}

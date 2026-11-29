using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Heroes
{
    /// <summary>
    /// Owns hero progress rules: experience (from XP books via InventoryService, later missions/combat), level-ups and their resource costs. Every action validates first, charges through
    /// ResourceWallet.TrySpendAll (all-or-nothing) and only then changes the hero, so a failed or repeated call can never
    /// duplicate resources or levels. Also supplies the heroes' share of the player's combat power.
    /// </summary>
    public sealed class HeroManager : IPowerSource
    {
        private readonly PlayerData data;
        private readonly HeroDatabase database;
        private readonly ResourceWallet wallet;
        private readonly Action onChanged;
        private bool busy;

        /// <param name="onChanged">Called after a successful change (the game recalculates power and saves).</param>
        public HeroManager(PlayerData data, HeroDatabase database, ResourceWallet wallet, Action onChanged)
        {
            this.data = data;
            this.database = database;
            this.wallet = wallet;
            this.onChanged = onChanged;
            if (this.data.heroes == null) this.data.heroes = new List<HeroInstanceData>();
        }

        public PowerCategory Category => PowerCategory.Hero;
        public IReadOnlyList<HeroInstanceData> Owned => data.heroes;
        public HeroDatabase Database => database;
        /// <summary>Worn-equipment bonuses (null = none). Set by Game once the equipment service exists.</summary>
        public IHeroEquipmentBonus Equipment { get; set; }
        public HeroProgressionConfig ProgressionConfig { get; set; }
        /// <summary>Current headquarters level (null = no limit, used by unit tests and tools). Set by Game.</summary>
        public Func<int> HeadquartersLevel { get; set; }

        /// <summary>Highest level a hero can reach right now: the HQ V1 officer cap (5 per level, 150 at HQ 30), at most HeroRules.MaxLevel.</summary>
        public int LevelCap => HeadquartersLevel == null ? HeroRules.MaxLevel : HeadquartersProgression.OfficerLevelCap(HeadquartersLevel());

        public HeroInstanceData Get(string heroId) => string.IsNullOrEmpty(heroId) ? null : data.heroes.Find(h => h.heroId == heroId);
        public HeroDefinition GetDefinition(string heroId) => database.Get(heroId);

        public long GetPower()
        {
            long total = 0;
            foreach (HeroInstanceData hero in data.heroes) total += GetPower(hero.heroId);
            return total;
        }

        /// <summary>Base stats (level and stars) without equipment.</summary>
        public HeroStats GetBaseStats(string heroId)
        {
            HeroInstanceData hero = Get(heroId);
            HeroDefinition definition = database.Get(heroId);
            return hero == null || definition == null ? default : GetStatsAt(definition, hero.level, hero.stars);
        }

        public HeroStats GetStatsAt(HeroDefinition definition, int level, int stars) =>
            HeroRules.StatsFor(definition, level, stars, ProgressionConfig != null ? ProgressionConfig.starBonus : definition.starBonus);

        /// <summary>Stats including the worn equipment.</summary>
        public HeroStats GetStats(string heroId) => HeroRules.Add(GetBaseStats(heroId), Equipment != null ? Equipment.GetBonusStats(heroId) : default);

        /// <summary>Combat power including the worn equipment.</summary>
        public long GetPower(string heroId)
        {
            HeroInstanceData hero = Get(heroId);
            if (hero == null || database.Get(heroId) == null) return 0;
            return HeroRules.PowerOf(GetStats(heroId)) + (Equipment != null ? Equipment.GetBonusPower(heroId) : 0);
        }

        /// <summary>Adds the starting heroes that are missing. Existing heroes are never touched. Returns how many were added.</summary>
        public static int AddStartingHeroes(PlayerData data, HeroDatabase database)
        {
            if (data.heroes == null) data.heroes = new List<HeroInstanceData>();
            int added = 0;
            foreach (HeroDefinition definition in database.definitions)
            {
                if (definition == null || !definition.startsOwned || string.IsNullOrEmpty(definition.heroId)) continue;
                if (data.heroes.Exists(h => h.heroId == definition.heroId)) continue;
                data.heroes.Add(new HeroInstanceData { heroId = definition.heroId, level = 1, stars = 1, experience = 0 });
                added++;
            }
            return added;
        }

        /// <summary>
        /// Experience from any future source (missions, battles). The bar is capped at the current level's requirement;
        /// leveling up is a separate, paid step. Returns the experience actually granted.
        /// </summary>
        public long AddExperience(string heroId, long amount)
        {
            HeroInstanceData hero = Get(heroId);
            if (hero == null || amount <= 0 || database.Get(heroId) == null) return 0;

            long need = HeroRules.XpToNext(hero.level);
            long room = Math.Max(0, need - hero.experience);
            long granted = Math.Min(amount, room);
            if (granted <= 0) return 0;

            hero.experience += granted;
            Changed(heroId);
            return granted;
        }

        public HeroActionResult CanLevelUp(string heroId)
        {
            HeroActionResult state = CheckOwned(heroId, out HeroInstanceData hero);
            if (state != HeroActionResult.Success) return state;
            if (hero.level >= HeroRules.MaxLevel) return HeroActionResult.MaxLevel;
            if (hero.level >= LevelCap) return HeroActionResult.HeadquartersTooLow;
            if (hero.experience < HeroRules.XpToNext(hero.level)) return HeroActionResult.NotEnoughExperience;
            return wallet.CanAffordAll(HeroRules.LevelUpCost(hero.level)) ? HeroActionResult.Success : HeroActionResult.NotEnoughResources;
        }

        /// <summary>Needs a full experience bar and the resources. Charges once, raises the level by exactly one, empties the bar.</summary>
        public HeroActionResult TryLevelUp(string heroId)
        {
            if (busy) return HeroActionResult.Busy;
            busy = true;
            try
            {
                HeroActionResult check = CanLevelUp(heroId);
                if (check != HeroActionResult.Success) return check;

                HeroInstanceData hero = Get(heroId);
                if (!wallet.TrySpendAll(HeroRules.LevelUpCost(hero.level))) return HeroActionResult.NotEnoughResources;

                hero.level++;
                hero.experience = 0;
                GameStats.Add(StatKeys.HeroLevelUps, 1);
                Changed(heroId);
                return HeroActionResult.Success;
            }
            finally { busy = false; }
        }

        private HeroActionResult CheckOwned(string heroId, out HeroInstanceData hero)
        {
            hero = null;
            if (database.Get(heroId) == null) return HeroActionResult.UnknownHero;
            hero = Get(heroId);
            return hero == null ? HeroActionResult.NotOwned : HeroActionResult.Success;
        }

        private void Changed(string heroId)
        {
            GameEvents.RaiseHeroChanged(heroId);
            onChanged?.Invoke();
        }
    }
}

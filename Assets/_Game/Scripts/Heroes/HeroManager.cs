using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Heroes
{
    /// <summary>
    /// Owns hero progress rules: experience, level-ups and their resource costs. Every action validates first, charges through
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

        public HeroInstanceData Get(string heroId) => string.IsNullOrEmpty(heroId) ? null : data.heroes.Find(h => h.heroId == heroId);
        public HeroDefinition GetDefinition(string heroId) => database.Get(heroId);

        public long GetPower()
        {
            long total = 0;
            foreach (HeroInstanceData hero in data.heroes)
            {
                HeroDefinition definition = database.Get(hero.heroId);
                if (definition != null) total += definition.GetPower(hero.level, hero.stars);
            }
            return total;
        }

        public long GetPower(string heroId)
        {
            HeroInstanceData hero = Get(heroId);
            HeroDefinition definition = database.Get(heroId);
            return hero == null || definition == null ? 0 : definition.GetPower(hero.level, hero.stars);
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

        public HeroActionResult CanTrain(string heroId)
        {
            HeroActionResult state = CheckOwned(heroId, out HeroInstanceData hero);
            if (state != HeroActionResult.Success) return state;
            if (hero.level >= HeroRules.MaxLevel) return HeroActionResult.MaxLevel;
            if (hero.experience >= HeroRules.XpToNext(hero.level)) return HeroActionResult.ExperienceFull;
            return wallet.CanAffordAll(HeroRules.TrainCost(hero.level)) ? HeroActionResult.Success : HeroActionResult.NotEnoughResources;
        }

        public HeroActionResult CanLevelUp(string heroId)
        {
            HeroActionResult state = CheckOwned(heroId, out HeroInstanceData hero);
            if (state != HeroActionResult.Success) return state;
            if (hero.level >= HeroRules.MaxLevel) return HeroActionResult.MaxLevel;
            if (hero.experience < HeroRules.XpToNext(hero.level)) return HeroActionResult.NotEnoughExperience;
            return wallet.CanAffordAll(HeroRules.LevelUpCost(hero.level)) ? HeroActionResult.Success : HeroActionResult.NotEnoughResources;
        }

        /// <summary>Pays the training cost and grants experience (temporary source). Fails without side effects.</summary>
        public HeroActionResult TryTrain(string heroId)
        {
            if (busy) return HeroActionResult.Busy;
            busy = true;
            try
            {
                HeroActionResult check = CanTrain(heroId);
                if (check != HeroActionResult.Success) return check;

                HeroInstanceData hero = Get(heroId);
                if (!wallet.TrySpendAll(HeroRules.TrainCost(hero.level))) return HeroActionResult.NotEnoughResources;

                long need = HeroRules.XpToNext(hero.level);
                hero.experience = Math.Min(need, hero.experience + HeroRules.TrainXp(hero.level));
                Changed(heroId);
                return HeroActionResult.Success;
            }
            finally { busy = false; }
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

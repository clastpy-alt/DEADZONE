using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    public sealed class VipBenefit
    {
        public int level;
        public string key;
    }

    public enum VipClaimResult { Success, NoVip, AlreadyClaimed, NoRoom }

    /// <summary>
    /// VIP 0-20. Free players earn VIP experience from daily login, quests and events; premium packs add more. Benefits are small
    /// conveniences (daily chest, a few percent faster building and gathering, one extra march slot, cosmetic frames) and never decide
    /// fights or rankings.
    /// </summary>
    public sealed class VipService : IDisposable
    {
        public const int MaxLevel = VipPlan.MaxLevel;
        public const string ExperienceStat = "vip_exp";
        public const int ConstructionBonusCapLevel = 10;
        public const int GatherBonusCapLevel = 15;
        public const int ExtraMarchLevel = 10;

        private static readonly VipBenefit[] Benefits =
        {
            new VipBenefit { level = 1, key = "vip.benefit.chest" },
            new VipBenefit { level = 1, key = "vip.benefit.badge" },
            new VipBenefit { level = 3, key = "vip.benefit.shop" },
            new VipBenefit { level = 5, key = "vip.benefit.construction" },
            new VipBenefit { level = 8, key = "vip.benefit.gather" },
            new VipBenefit { level = 10, key = "vip.benefit.march" },
            new VipBenefit { level = 12, key = "vip.benefit.frame" },
            new VipBenefit { level = 15, key = "vip.benefit.cosmetics" }
        };

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public VipService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
            GameStats.Reported += OnReported;
            SyncLevel();
        }

        public void Dispose() => GameStats.Reported -= OnReported;

        private ShopSaveData Shop => data.shop;
        private void OnReported(string key, long amount) { if (key == ExperienceStat) AddExperience(amount); }

        /// <summary>Raised after a real level change (not on the initial save load).</summary>
        public event Action<int> LevelChanged;

        public long Experience => Shop.vipExperience;
        public int Level => LevelFor(Shop.vipExperience);
        public static IReadOnlyList<VipBenefit> AllBenefits => Benefits;

        /// <summary>Cumulative VIP points needed for a level, from the VIP 1–18 design table (VIP 10 = 250.000).</summary>
        public static long ExperienceFor(int level) => VipPlan.CostFor(level);

        public static int LevelFor(long experience)
        {
            int level = 0;
            while (level < MaxLevel && experience >= ExperienceFor(level + 1)) level++;
            return level;
        }

        public long ExperienceIntoLevel => Level >= MaxLevel ? 0 : Experience - ExperienceFor(Level);
        public long ExperienceForNextLevel => Level >= MaxLevel ? 0 : ExperienceFor(Level + 1) - ExperienceFor(Level);

        public void AddExperience(long amount)
        {
            if (amount <= 0) return;
            long cap = ExperienceFor(MaxLevel);
            Shop.vipExperience = Math.Min(cap, Shop.vipExperience + amount);
            SyncLevel();
            onChanged?.Invoke();
        }

        private void SyncLevel()
        {
            int level = Level;
            if (data.vipLevel == level) return;
            data.vipLevel = level;
            LevelChanged?.Invoke(level);
            GameEvents.RaisePlayerProfileChanged();
        }

        public IEnumerable<VipBenefit> Current() { foreach (VipBenefit b in Benefits) if (b.level <= Level) yield return b; }
        public IEnumerable<VipBenefit> Upcoming() { foreach (VipBenefit b in Benefits) if (b.level > Level) yield return b; }

        // ------------------------------------------------------------------ benefits

        /// <summary>Building upgrade time factor: -1% per VIP level up to VIP 10 (-10%).</summary>
        public double ConstructionTimeMultiplier => 1.0 - 0.01 * Math.Min(Level, ConstructionBonusCapLevel);

        /// <summary>Gathering speed factor: +1% per VIP level up to VIP 15.</summary>
        public double GatherSpeedMultiplier => 1.0 + 0.01 * Math.Min(Level, GatherBonusCapLevel);

        /// <summary>Wood production bonus from the VIP 1–18 table (+25% at VIP 18).</summary>
        public double WoodProductionMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.WoodProduction) / 100.0;

        public double EnergyProductionMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.EnergyProduction) / 100.0;

        public double ResearchSpeedMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.ResearchSpeed) / 100.0;

        public double RecruitSpeedMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.RecruitSpeed) / 100.0;

        public double OfficerSpMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.OfficerSp) / 100.0;

        public double OfficerAttackMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.OfficerAttack) / 100.0;

        public double OfficerDefenceMultiplier => 1.0 + VipPlan.BonusFor(Level, VipBonus.OfficerDefence) / 100.0;

        public int ExtraMarches => Level >= ExtraMarchLevel ? 1 : 0;

        // ------------------------------------------------------------------ daily chest

        public bool CanClaimChest => Level >= 1 && Shop.vipChestDay != ProgressTracker.DayIndex(now());

        /// <summary>Battle Chips in the daily VIP chest: none below VIP 3, then 10 / 20 / 30 / 40 from VIP 3 / 6 / 9 / 12 (design seed).</summary>
        public static long BattleChipsForLevel(int level) => level >= 12 ? 40 : level >= 9 ? 30 : level >= 6 ? 20 : level >= 3 ? 10 : 0;

        public List<ResourceAmount> ChestRewards()
        {
            var rewards = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = 200L * Math.Max(1, Level) + 2 + Level / 4 },
                new ResourceAmount { type = ResourceType.Steel, amount = 100L * Math.Max(1, Level) }
            };
            long chips = BattleChipsForLevel(Level);
            if (chips > 0) rewards.Add(new ResourceAmount { type = ResourceType.BattleChip, amount = chips });
            return rewards;
        }

        public VipClaimResult ClaimChest()
        {
            if (Level < 1) return VipClaimResult.NoVip;
            if (!CanClaimChest) return VipClaimResult.AlreadyClaimed;
            List<ResourceAmount> rewards = ChestRewards();
            if (!tracker.CanReceive(rewards)) return VipClaimResult.NoRoom;
            Shop.vipChestDay = ProgressTracker.DayIndex(now());
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return VipClaimResult.Success;
        }
    }
}

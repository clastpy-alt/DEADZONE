using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    public enum PassClaimResult { Success, NotReached, AlreadyClaimed, PremiumLocked, InvalidLevel, NoRoom }

    public sealed class SeasonMission
    {
        public string id;
        public string counter;
        public long target;
        public int experience;
        public string nameKey => "pass.mission." + id;
    }

    /// <summary>
    /// 30-day season, 50 levels, free and premium tracks. Pass experience comes from season missions (progress since the season began).
    /// Premium rewards are cosmetic-first. A new season clears experience, claims and the premium unlock.
    /// </summary>
    public sealed class BattlePassService
    {
        public const int MaxLevel = 50;
        public const int ExperiencePerLevel = 100;
        public const int SeasonDays = 30;
        public const long AnchorUtc = 1795392000L; // 2026-11-23 00:00 UTC, same anchor as the first events

        public static readonly SeasonMission[] Missions =
        {
            new SeasonMission { id = "battles", counter = StatKeys.BattlesWon, target = 30, experience = 300 },
            new SeasonMission { id = "zombies", counter = StatKeys.ZombiesKilled, target = 600, experience = 300 },
            new SeasonMission { id = "train", counter = StatKeys.TroopsTrained, target = 300, experience = 300 },
            new SeasonMission { id = "build", counter = StatKeys.BuildingUpgrades, target = 8, experience = 400 },
            new SeasonMission { id = "research", counter = StatKeys.ResearchCompleted, target = 4, experience = 400 },
            new SeasonMission { id = "login", counter = StatKeys.LoginDays, target = 15, experience = 500 }
        };

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public BattlePassService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
        }

        private ShopSaveData Shop => data.shop;

        public long SeasonIndex => Math.Max(0, (now() - AnchorUtc) / (SeasonDays * 86400L));
        public long SecondsLeft => AnchorUtc + (SeasonIndex + 1) * SeasonDays * 86400L - now();
        public bool Premium => Shop.passPremium;
        public long Experience => Shop.passExperience;
        public int Level => (int)Math.Min(MaxLevel, Shop.passExperience / ExperiencePerLevel);

        /// <summary>Starts a new season when the clock has moved into one: experience, claims and premium reset; mission baselines are taken.</summary>
        public void EnsureSeason()
        {
            long season = SeasonIndex;
            if (Shop.passSeason == season) return;
            Shop.passSeason = season;
            Shop.passExperience = 0;
            Shop.passPremium = false;
            Shop.passClaims.Clear();
            Shop.passMissionBaselines.Clear();
            Shop.passMissionClaims.Clear();
            foreach (SeasonMission m in Missions)
                Shop.passMissionBaselines.Add(new CounterData { key = m.id, value = tracker.Get(m.counter) });
            onChanged?.Invoke();
        }

        public void UnlockPremium()
        {
            EnsureSeason();
            if (Shop.passPremium) return;
            Shop.passPremium = true;
            onChanged?.Invoke();
        }

        // ------------------------------------------------------------------ missions

        public long MissionProgress(SeasonMission m)
        {
            EnsureSeason();
            long baseline = Shop.passMissionBaselines.Find(b => b.key == m.id)?.value ?? 0;
            return Math.Min(m.target, Math.Max(0, tracker.Get(m.counter) - baseline));
        }

        public bool MissionClaimed(SeasonMission m) => Shop.passMissionClaims.Contains(m.id);

        public bool ClaimMission(string missionId)
        {
            EnsureSeason();
            SeasonMission m = Array.Find(Missions, x => x.id == missionId);
            if (m == null || MissionClaimed(m) || MissionProgress(m) < m.target) return false;
            Shop.passMissionClaims.Add(m.id); // recorded before the experience is given
            Shop.passExperience = Math.Min((long)MaxLevel * ExperiencePerLevel, Shop.passExperience + m.experience);
            onChanged?.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ rewards

        public static List<ResourceAmount> FreeRewards(int level) => new List<ResourceAmount>
        {
            new ResourceAmount { type = level % 2 == 0 ? ResourceType.Steel : ResourceType.Food, amount = 300L + 20L * level },
            new ResourceAmount { type = ResourceType.Gold, amount = 200L + 15L * level }
        };

        public static List<ResourceAmount> PremiumRewards(int level)
        {
            var list = new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = 500L + 30L * level } };
            if (level % 5 == 0) list.Add(new ResourceAmount { type = ResourceType.Diamonds, amount = 20 });
            return list;
        }

        /// <summary>Cosmetic of a premium level (every 10th level), or null.</summary>
        public static string PremiumCosmetic(int level) => level % 10 == 0 ? "season_" + (level / 10) : null;

        public bool IsClaimed(int level, bool premium) => Shop.passClaims.Exists(c => c.level == level && c.premium == premium);

        public PassClaimResult Claim(int level, bool premium, Action<string> grantCosmetic)
        {
            EnsureSeason();
            if (level < 1 || level > MaxLevel) return PassClaimResult.InvalidLevel;
            if (level > Level) return PassClaimResult.NotReached;
            if (premium && !Shop.passPremium) return PassClaimResult.PremiumLocked;
            if (IsClaimed(level, premium)) return PassClaimResult.AlreadyClaimed;

            List<ResourceAmount> rewards = premium ? PremiumRewards(level) : FreeRewards(level);
            if (!tracker.CanReceive(rewards)) return PassClaimResult.NoRoom;
            Shop.passClaims.Add(new BattlePassClaimData { level = level, premium = premium });
            tracker.Grant(rewards);
            string cosmetic = premium ? PremiumCosmetic(level) : null;
            if (cosmetic != null)
            {
                if (!Shop.ownedCosmetics.Contains(cosmetic)) Shop.ownedCosmetics.Add(cosmetic);
                grantCosmetic?.Invoke(cosmetic);
            }
            onChanged?.Invoke();
            return PassClaimResult.Success;
        }
    }
}

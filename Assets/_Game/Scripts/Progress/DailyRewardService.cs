using System;
using Deadzone.Shop;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    public enum DailyClaimResult { Success, AlreadyClaimed, NotAvailable, NoRoom }

    /// <summary>
    /// Daily login (7-day cycle), daily free chest, weekly rewards, new-player and return-player packs. Every reward can be taken once per
    /// period; the claim is recorded before paying so a repeated call never pays twice. Days and weeks are UTC.
    /// </summary>
    public sealed class DailyRewardService
    {
        public const int CycleDays = 7;
        public const int WeeklyLoginsRequired = 5;
        public const int NewPlayerDays = 7;
        public const int ReturnAfterDays = 7;

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public DailyRewardService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
        }

        private DailyRewardData Daily => data.progress.daily;
        private long Today => ProgressTracker.DayIndex(now());
        private long Week => ProgressTracker.WeekIndex(now());

        /// <summary>Counts today's login once and detects long absences. 'previousLoginUtc' is the last login before this session (0 = first ever).</summary>
        public void RegisterLogin(long previousLoginUtc)
        {
            long today = Today;
            if (Daily.lastLoginDay == today) return;

            if (previousLoginUtc > 0 && ProgressTracker.DayIndex(previousLoginUtc) + ReturnAfterDays <= today) Daily.returnPending = true;
            if (Daily.weeklyLoginPeriod != Week) { Daily.weeklyLoginPeriod = Week; Daily.weeklyLogins = 0; }
            Daily.weeklyLogins++;
            Daily.lastLoginDay = today;
            if (Daily.firstLoginDay < 0) Daily.firstLoginDay = today;
            tracker.Add(StatKeys.LoginDays, 1);
            onChanged?.Invoke();
        }

        // ------------------------------------------------------------------ login (7-day cycle)

        public bool CanClaimLogin => Daily.lastLoginClaimDay != Today;

        /// <summary>Day (1..7) the next login claim will pay.</summary>
        public int NextLoginDay
        {
            get
            {
                if (Daily.lastLoginClaimDay == Today) return ((Daily.streak - 1) % CycleDays) + 1;
                int streak = Daily.lastLoginClaimDay == Today - 1 ? Daily.streak + 1 : 1;
                return ((streak - 1) % CycleDays) + 1;
            }
        }

        public static List<ResourceAmount> LoginRewards(int day)
        {
            var list = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = 300L * day },
                new ResourceAmount { type = ResourceType.Food, amount = 300L * day }
            };
            if (day == CycleDays) list.Add(new ResourceAmount { type = ResourceType.Diamonds, amount = 50 });
            return list;
        }

        public DailyClaimResult ClaimLogin()
        {
            if (!CanClaimLogin) return DailyClaimResult.AlreadyClaimed;
            int day = NextLoginDay;
            List<ResourceAmount> rewards = LoginRewards(day);
            if (!tracker.CanReceive(rewards)) return DailyClaimResult.NoRoom;

            Daily.streak = Daily.lastLoginClaimDay == Today - 1 ? Daily.streak + 1 : 1;
            Daily.lastLoginClaimDay = Today;
            tracker.Grant(rewards);
            GameStats.Add(VipService.ExperienceStat, 10);
            onChanged?.Invoke();
            return DailyClaimResult.Success;
        }

        // ------------------------------------------------------------------ chest

        public bool CanClaimChest => Daily.lastChestDay != Today;

        public static List<ResourceAmount> ChestRewards() => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 500 },
            new ResourceAmount { type = ResourceType.Steel, amount = 300 },
            new ResourceAmount { type = ResourceType.Diamonds, amount = 5 }
        };

        public DailyClaimResult ClaimChest()
        {
            if (!CanClaimChest) return DailyClaimResult.AlreadyClaimed;
            List<ResourceAmount> rewards = ChestRewards();
            if (!tracker.CanReceive(rewards)) return DailyClaimResult.NoRoom;
            Daily.lastChestDay = Today;
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return DailyClaimResult.Success;
        }

        // ------------------------------------------------------------------ weekly

        public int WeeklyLogins => Daily.weeklyLoginPeriod == Week ? Daily.weeklyLogins : 0;
        public bool CanClaimWeekly => Daily.lastWeeklyPeriod != Week && WeeklyLogins >= WeeklyLoginsRequired;

        public static List<ResourceAmount> WeeklyRewards() => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 3000 },
            new ResourceAmount { type = ResourceType.Diamonds, amount = 40 }
        };

        public DailyClaimResult ClaimWeekly()
        {
            if (Daily.lastWeeklyPeriod == Week) return DailyClaimResult.AlreadyClaimed;
            if (WeeklyLogins < WeeklyLoginsRequired) return DailyClaimResult.NotAvailable;
            List<ResourceAmount> rewards = WeeklyRewards();
            if (!tracker.CanReceive(rewards)) return DailyClaimResult.NoRoom;
            Daily.lastWeeklyPeriod = Week;
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return DailyClaimResult.Success;
        }

        // ------------------------------------------------------------------ new player / return player

        public bool CanClaimNewPlayer => !Daily.newPlayerClaimed && Daily.firstLoginDay >= 0 && Today - Daily.firstLoginDay < NewPlayerDays;

        public static List<ResourceAmount> NewPlayerRewards() => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 2000 },
            new ResourceAmount { type = ResourceType.Steel, amount = 1000 },
            new ResourceAmount { type = ResourceType.Diamonds, amount = 100 }
        };

        public DailyClaimResult ClaimNewPlayer()
        {
            if (Daily.newPlayerClaimed) return DailyClaimResult.AlreadyClaimed;
            if (!CanClaimNewPlayer) return DailyClaimResult.NotAvailable;
            List<ResourceAmount> rewards = NewPlayerRewards();
            if (!tracker.CanReceive(rewards)) return DailyClaimResult.NoRoom;
            Daily.newPlayerClaimed = true;
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return DailyClaimResult.Success;
        }

        public bool CanClaimReturn => Daily.returnPending;

        public static List<ResourceAmount> ReturnRewards() => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Food, amount = 2000 },
            new ResourceAmount { type = ResourceType.Gold, amount = 2000 },
            new ResourceAmount { type = ResourceType.Diamonds, amount = 60 }
        };

        public DailyClaimResult ClaimReturn()
        {
            if (!Daily.returnPending) return DailyClaimResult.NotAvailable;
            List<ResourceAmount> rewards = ReturnRewards();
            if (!tracker.CanReceive(rewards)) return DailyClaimResult.NoRoom;
            Daily.returnPending = false;
            Daily.lastReturnClaimUtc = now();
            tracker.Grant(rewards);
            onChanged?.Invoke();
            return DailyClaimResult.Success;
        }
    }
}

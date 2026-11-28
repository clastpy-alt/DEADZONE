using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    /// <summary>Stores the gameplay counters (from GameStats reports) and pays reward lists safely.</summary>
    public sealed class ProgressTracker : IDisposable
    {
        public const long SecondsPerDay = 86400;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly Action onChanged;

        public ProgressTracker(PlayerData data, ResourceWallet wallet, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.onChanged = onChanged;
            Ensure(data);
            GameStats.Reported += OnReported;
            GameEvents.ConstructionCompleted += OnConstruction;
            GameEvents.PowerChanged += OnPower;
        }

        public void Dispose()
        {
            GameStats.Reported -= OnReported;
            GameEvents.ConstructionCompleted -= OnConstruction;
            GameEvents.PowerChanged -= OnPower;
        }

        public static void Ensure(PlayerData d)
        {
            if (d.progress == null) d.progress = new ProgressSaveData();
            if (d.progress.counters == null) d.progress.counters = new List<CounterData>();
            if (d.progress.quests == null) d.progress.quests = new List<QuestStateData>();
            if (d.progress.events == null) d.progress.events = new List<EventProgressData>();
            if (d.progress.daily == null) d.progress.daily = new DailyRewardData();
            if (d.progress.profile == null) d.progress.profile = new ProfileSettingsData();
            if (d.progress.armsRace == null) d.progress.armsRace = new ArmsRaceStateData();
            if (d.progress.armsRace.slices == null) d.progress.armsRace.slices = new List<ArmsSliceState>();
            if (d.progress.armsRace.claimed == null) d.progress.armsRace.claimed = new List<int>();
            if (d.progress.redAlert == null) d.progress.redAlert = new RedAlertStateData();
            MailService.Ensure(d);
            if (d.progress.notifications == null) d.progress.notifications = new NotificationSettingsData();
            NotificationPlanner.Ensure(d.progress.notifications);
            GuideService.Ensure(d);
            AnalyticsService.Ensure(d);
            if (d.progress.profile.unlockedTitles == null) d.progress.profile.unlockedTitles = new List<string>();
            if (d.progress.profile.unlockedFrames == null) d.progress.profile.unlockedFrames = new List<string>();
        }

        public ProgressSaveData Data => data.progress;

        public long Get(string key) => data.progress.counters.Find(c => c.key == key)?.value ?? 0;

        public void Add(string key, long amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(key)) return;
            CounterData c = Find(key);
            c.value += amount;
            onChanged?.Invoke();
        }

        /// <summary>Raises a counter to at least 'value' (peak style counters such as power).</summary>
        public void Max(string key, long value)
        {
            CounterData c = Find(key);
            if (value <= c.value) return;
            c.value = value;
            onChanged?.Invoke();
        }

        private CounterData Find(string key)
        {
            CounterData c = data.progress.counters.Find(x => x.key == key);
            if (c == null) { c = new CounterData { key = key }; data.progress.counters.Add(c); }
            return c;
        }

        private void OnReported(string key, long amount) => Add(key, amount);
        private void OnConstruction(string buildingId, int level) => Add(StatKeys.BuildingUpgrades, 1);
        private void OnPower() => Max(StatKeys.PowerPeak, data.combatPower);

        // ------------------------------------------------------------------ rewards

        /// <summary>True when every reward fits into the wallet (so a claim never silently loses resources).</summary>
        public bool CanReceive(IList<ResourceAmount> rewards)
        {
            foreach (ResourceAmount r in rewards)
            {
                if (r.amount <= 0) return false;
                if (wallet.GetCapacity(r.type) - wallet.Get(r.type) < r.amount) return false;
            }
            return true;
        }

        public void Grant(IList<ResourceAmount> rewards)
        {
            foreach (ResourceAmount r in rewards) wallet.Add(r.type, r.amount);
        }

        public static long DayIndex(long utc) => Math.Max(0, utc) / SecondsPerDay;

        /// <summary>Weeks start on Monday 00:00 UTC (the epoch was a Thursday).</summary>
        public static long WeekIndex(long utc) => (DayIndex(utc) + 3) / 7;
    }
}

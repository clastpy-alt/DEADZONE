using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    /// <summary>Real gameplay counters. Keys are persisted: never rename.</summary>
    public static class StatKeys
    {
        public const string BuildingUpgrades = "building_upgrades";
        public const string TroopsTrained = "troops_trained";
        public const string BattlesWon = "battles_won";
        public const string ZombiesKilled = "zombies_killed";
        public const string ResourcesGathered = "resources_gathered";
        public const string ResearchCompleted = "research_completed";
        public const string HeroLevelUps = "hero_level_ups";
        public const string RadarMissions = "radar_missions";
        public const string PowerPeak = "power_peak";
        public const string LoginDays = "login_days";
        public const string MarchesSent = "marches_sent";
        public const string RedAlertWaves = "red_alert_waves";
        public const string FuelRunsSent = "fuel_runs_sent";
        public const string FuelRunsDelivered = "fuel_runs_delivered";
        public const string FuelThreatsDefended = "fuel_threats_defended";
        public const string VehiclePartsCrafted = "vehicle_parts_crafted";
    }

    /// <summary>
    /// Static hub for gameplay facts. Services report here; the ProgressTracker of the running game stores them.
    /// Without a subscriber (unit tests of single services) a report simply goes nowhere.
    /// </summary>
    public static class GameStats
    {
        public static event Action<string, long> Reported;

        public static void Add(string key, long amount)
        {
            if (amount > 0) Reported?.Invoke(key, amount);
        }

        public static void ClearAll() => Reported = null;
    }

    [Serializable]
    public sealed class CounterData
    {
        public string key;
        public long value;
    }

    /// <summary>Quest progress: counter value when the period/quest started and whether the reward was taken.</summary>
    [Serializable]
    public sealed class QuestStateData
    {
        public string questId;
        public long periodId;
        public long baseline;
        public bool claimed;
        public bool started;
    }

    [Serializable]
    public sealed class EventProgressData
    {
        public string instanceId;
        public long baseline;
        public long lastCounter;
        public List<int> claimedMilestones = new List<int>();
    }

    [Serializable]
    public sealed class DailyRewardData
    {
        public long lastLoginClaimDay = -1;
        public int streak;
        public long lastChestDay = -1;
        public long lastWeeklyPeriod = -1;
        public int weeklyLogins;
        public long weeklyLoginPeriod = -1;
        public long lastLoginDay = -1;
        public long firstLoginDay = -1;
        public bool newPlayerClaimed;
        public long lastReturnClaimUtc;
        public bool returnPending;
    }

    [Serializable]
    public sealed class ProfileSettingsData
    {
        public string title = "";
        public string frame = "";
        public string avatar = "";
        public List<string> unlockedTitles = new List<string>();
        public List<string> unlockedFrames = new List<string>();
    }

    /// <summary>Save-version-10 progress: counters, quests, events, daily rewards, profile.</summary>
    [Serializable]
    public sealed class ProgressSaveData
    {
        public List<CounterData> counters = new List<CounterData>();
        public List<QuestStateData> quests = new List<QuestStateData>();
        public List<EventProgressData> events = new List<EventProgressData>();
        public DailyRewardData daily = new DailyRewardData();
        public ProfileSettingsData profile = new ProfileSettingsData();
        public ArmsRaceStateData armsRace = new ArmsRaceStateData();
        public RedAlertStateData redAlert = new RedAlertStateData();
        /// <summary>In-game mail (PHASE 06.4).</summary>
        public MailSaveData mail = new MailSaveData();
        /// <summary>Notification choices and what was already scheduled (PHASE 06.4).</summary>
        public NotificationSettingsData notifications = new NotificationSettingsData();
        /// <summary>Tutorial, tips and welcome-back state (PHASE 06.5).</summary>
        public GuideSaveData guide = new GuideSaveData();
        /// <summary>Measurement queue and event-run follow-up (PHASE 06.6). Consent and install id live on the device, not here.</summary>
        public AnalyticsSaveData analytics = new AnalyticsSaveData();
    }

    [Serializable]
    public sealed class RedAlertStateData
    {
        public string instanceId = "";
        public int wave = 1;
    }
}

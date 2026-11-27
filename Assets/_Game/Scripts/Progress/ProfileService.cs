using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    public struct ProfilePower
    {
        public long buildings, heroes, troops, equipment, research;
        public long Total => buildings + heroes + troops + equipment + research;
    }

    public struct ProfileStats
    {
        public long battlesWon, zombiesKilled, troopsTrained, marches, radarMissions, powerPeak, loginDays;
    }

    /// <summary>Commander profile: name, avatar, level, VIP, power categories, battle statistics, titles and frames.</summary>
    public sealed class ProfileService
    {
        public static readonly string[] AllTitles = { "slayer", "warlord", "builder", "veteran" };
        public static readonly string[] AllFrames = { "bronze", "silver", "gold" };
        public const long SilverFramePower = 10_000;
        public const long GoldFramePower = 50_000;
        public const int MaxNameLength = 16;

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<PowerBreakdown> power;
        private readonly Func<long> equipmentPower;
        private readonly Action onChanged;

        public ProfileService(PlayerData data, ProgressTracker tracker, Func<PowerBreakdown> power, Func<long> equipmentPower, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.power = power;
            this.equipmentPower = equipmentPower ?? (() => 0);
            this.onChanged = onChanged;
        }

        private ProfileSettingsData Settings => data.progress.profile;
        public string Name => data.playerName;
        public int Level => data.commanderLevel;
        public int Vip => data.vipLevel;
        public string Title => Settings.title;
        public string Frame => string.IsNullOrEmpty(Settings.frame) ? "bronze" : Settings.frame;
        public IReadOnlyList<string> UnlockedTitles => Settings.unlockedTitles;
        public IReadOnlyList<string> UnlockedFrames => Settings.unlockedFrames;

        public ProfilePower GetPower()
        {
            PowerBreakdown b = power();
            long equip = Math.Min(equipmentPower(), b.heroes);
            return new ProfilePower { buildings = b.headquarters + b.buildings, heroes = b.heroes - equip, equipment = equip, troops = b.troops, research = b.research };
        }

        public ProfileStats GetStats() => new ProfileStats
        {
            battlesWon = tracker.Get(StatKeys.BattlesWon), zombiesKilled = tracker.Get(StatKeys.ZombiesKilled), troopsTrained = tracker.Get(StatKeys.TroopsTrained),
            marches = tracker.Get(StatKeys.MarchesSent), radarMissions = tracker.Get(StatKeys.RadarMissions), powerPeak = tracker.Get(StatKeys.PowerPeak), loginDays = tracker.Get(StatKeys.LoginDays)
        };

        /// <summary>Unlocks power-based frames (the first frame is always available). Returns how many were newly unlocked.</summary>
        public int Refresh()
        {
            int added = 0;
            long peak = tracker.Get(StatKeys.PowerPeak);
            added += Unlock("bronze", true);
            added += Unlock("silver", peak >= SilverFramePower);
            added += Unlock("gold", peak >= GoldFramePower);
            added += Unlock("vip", data.vipLevel >= 1);
            added += Unlock("vip_elite", data.vipLevel >= 12);
            if (added > 0) onChanged?.Invoke();
            return added;
        }

        /// <summary>Adds a cosmetic frame bought in the shop or won in the battle pass.</summary>
        public void UnlockFrame(string frame)
        {
            if (string.IsNullOrEmpty(frame) || Settings.unlockedFrames.Contains(frame)) return;
            Settings.unlockedFrames.Add(frame);
            onChanged?.Invoke();
        }

        private int Unlock(string frame, bool condition)
        {
            if (!condition || Settings.unlockedFrames.Contains(frame)) return 0;
            Settings.unlockedFrames.Add(frame);
            return 1;
        }

        public bool SetName(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return false;
            data.playerName = name;
            onChanged?.Invoke();
            return true;
        }

        public bool SetTitle(string title)
        {
            if (!string.IsNullOrEmpty(title) && !Settings.unlockedTitles.Contains(title)) return false;
            Settings.title = title ?? "";
            onChanged?.Invoke();
            return true;
        }

        public bool SetFrame(string frame)
        {
            Refresh();
            if (string.IsNullOrEmpty(frame) || !Settings.unlockedFrames.Contains(frame)) return false;
            Settings.frame = frame;
            onChanged?.Invoke();
            return true;
        }
    }
}

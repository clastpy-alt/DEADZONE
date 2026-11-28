using System;
using System.Collections.Generic;

namespace Deadzone.Progress
{
    /// <summary>Explicit values: never renumber (saved).</summary>
    public enum NotificationCategory { Construction = 0, Research = 1, Training = 2, Healing = 3, March = 4, Event = 5, Daily = 6, Mail = 7 }

    /// <summary>Explicit values: never renumber (saved).</summary>
    public enum NotificationPermission { Unknown = 0, Granted = 1, Denied = 2 }

    [Serializable]
    public sealed class NotificationSentData
    {
        public string key;
        /// <summary>The time it fires (or fired).</summary>
        public long utc;
    }

    /// <summary>Player choices and the memory of what was already scheduled.</summary>
    [Serializable]
    public sealed class NotificationSettingsData
    {
        public int permission; // NotificationPermission
        public bool enabled = true;
        public bool quietEnabled = true;
        public int quietStartMinute = 22 * 60;
        public int quietEndMinute = 8 * 60;
        public int maxPerDay = 5;
        public List<int> disabledCategories = new List<int>();
        /// <summary>Notifications that were scheduled: key and fire time. Past entries are what already fired (resend rules); future ones are still pending.</summary>
        public List<NotificationSentData> history = new List<NotificationSentData>();
        /// <summary>Keys scheduled with the platform right now, so a notification that is no longer wanted (a cancelled job) can be withdrawn.</summary>
        public List<string> pendingKeys = new List<string>();
    }

    /// <summary>One local notification the game wants to show at a time.</summary>
    public sealed class PlannedNotification
    {
        public string key;
        public NotificationCategory category;
        public long fireUtc;
        public string titleKey, bodyKey;
        public List<string> args = new List<string>();
        /// <summary>0 = this key is never scheduled twice; above 0 = it may repeat after that many hours.</summary>
        public int resendAfterHours;
    }

    /// <summary>The platform side (Android and iOS local notifications). Not part of the game rules, so the planner can be tested without a device.</summary>
    public interface INotificationScheduler
    {
        bool IsSupported { get; }
        NotificationPermission Permission { get; }
        void RequestPermission(Action<NotificationPermission> done);
        void Cancel(string key);
        void CancelAll();
        /// <summary>Schedules the notification; one with the same key is replaced, so scheduling again is safe.</summary>
        void Schedule(PlannedNotification notification);
    }

    /// <summary>Scheduler for the editor and for builds without the mobile notifications package: it only remembers what it was asked to show.</summary>
    public sealed class NullNotificationScheduler : INotificationScheduler
    {
        public readonly Dictionary<string, PlannedNotification> Scheduled = new Dictionary<string, PlannedNotification>();
        public NotificationPermission Answer = NotificationPermission.Unknown;
        public bool IsSupported => false;
        public NotificationPermission Permission => Answer;
        public void RequestPermission(Action<NotificationPermission> done) => done?.Invoke(Answer);
        public void Cancel(string key) => Scheduled.Remove(key);
        public void CancelAll() => Scheduled.Clear();
        public void Schedule(PlannedNotification notification) => Scheduled[notification.key] = notification;
    }

    /// <summary>
    /// Decides which notifications are allowed and when they fire. Rules: nothing without the player's switch and the system permission; categories can be
    /// turned off; a notification never fires inside the quiet hours (it moves to the end of them); the same key is not scheduled twice inside its resend
    /// window; at most 'maxPerDay' notifications per local day, earliest first. Pure and clock-driven, so every rule is tested without a phone.
    /// </summary>
    public sealed class NotificationPlanner
    {
        public const int MinutesPerDay = 1440;
        private const int MaxHistory = 200;

        private readonly NotificationSettingsData settings;
        private readonly Func<long> now;
        private readonly Func<long, int> offsetMinutes;

        /// <param name="offsetMinutes">UTC offset of the player's time zone at a moment (minutes).</param>
        public NotificationPlanner(NotificationSettingsData settings, Func<long> utcNow, Func<long, int> offsetMinutes)
        {
            this.settings = settings ?? new NotificationSettingsData();
            this.now = utcNow;
            this.offsetMinutes = offsetMinutes ?? (_ => 0);
            Ensure(this.settings);
        }

        public static void Ensure(NotificationSettingsData s)
        {
            if (s.disabledCategories == null) s.disabledCategories = new List<int>();
            if (s.history == null) s.history = new List<NotificationSentData>();
            if (s.pendingKeys == null) s.pendingKeys = new List<string>();
            s.quietStartMinute = Wrap(s.quietStartMinute);
            s.quietEndMinute = Wrap(s.quietEndMinute);
            if (s.maxPerDay < 1) s.maxPerDay = 5;
        }

        private static int Wrap(int minute) => ((minute % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;

        public bool Allowed => settings.enabled && settings.permission != (int)NotificationPermission.Denied;

        public bool IsCategoryEnabled(NotificationCategory c) => !settings.disabledCategories.Contains((int)c);

        public void SetCategoryEnabled(NotificationCategory c, bool enabled)
        {
            settings.disabledCategories.Remove((int)c);
            if (!enabled) settings.disabledCategories.Add((int)c);
        }

        // ------------------------------------------------------------------ quiet hours

        /// <summary>True when the local minute of day lies in the quiet window (the window may wrap over midnight; start = end means no quiet time).</summary>
        public bool InQuietHours(long utc)
        {
            if (!settings.quietEnabled || settings.quietStartMinute == settings.quietEndMinute) return false;
            int minute = LocalMinute(utc);
            return settings.quietStartMinute < settings.quietEndMinute
                ? minute >= settings.quietStartMinute && minute < settings.quietEndMinute
                : minute >= settings.quietStartMinute || minute < settings.quietEndMinute;
        }

        /// <summary>The first moment at or after 'utc' that is not quiet: the end of the quiet window, on the minute.</summary>
        public long AfterQuietHours(long utc)
        {
            if (!InQuietHours(utc)) return utc;
            int waitMinutes = settings.quietEndMinute - LocalMinute(utc);
            if (waitMinutes <= 0) waitMinutes += MinutesPerDay;
            long secondsIntoMinute = ((utc % 60) + 60) % 60;
            return utc - secondsIntoMinute + waitMinutes * 60L;
        }

        private int LocalMinute(long utc)
        {
            long local = utc + offsetMinutes(utc) * 60L;
            return (int)(((local / 60) % MinutesPerDay + MinutesPerDay) % MinutesPerDay);
        }

        private long LocalDay(long utc) => Math.Max(0, utc + offsetMinutes(utc) * 60L) / 86400;

        // ------------------------------------------------------------------ planning

        /// <summary>Applies every rule to the candidates and returns what should be scheduled, earliest first. Nothing is remembered until Commit.</summary>
        public List<PlannedNotification> Plan(IEnumerable<PlannedNotification> candidates)
        {
            var result = new List<PlannedNotification>();
            if (!Allowed) return result;
            long t = now();

            var byKey = new Dictionary<string, PlannedNotification>();
            foreach (PlannedNotification c in candidates)
            {
                if (c == null || string.IsNullOrEmpty(c.key) || !IsCategoryEnabled(c.category) || c.fireUtc <= t) continue;
                if (byKey.TryGetValue(c.key, out PlannedNotification other) && other.fireUtc <= c.fireUtc) continue;
                byKey[c.key] = c;
            }

            var timed = new List<PlannedNotification>();
            foreach (PlannedNotification c in byKey.Values)
            {
                NotificationSentData seen = settings.history.Find(h => h.key == c.key);
                bool alreadyFired = seen != null && seen.utc <= t;
                if (alreadyFired && (c.resendAfterHours <= 0 || t - seen.utc < c.resendAfterHours * 3600L)) continue; // a pending one is planned again so it can move
                timed.Add(new PlannedNotification
                {
                    key = c.key, category = c.category, titleKey = c.titleKey, bodyKey = c.bodyKey, args = c.args, resendAfterHours = c.resendAfterHours,
                    fireUtc = AfterQuietHours(c.fireUtc)
                });
            }
            timed.Sort((a, b) => a.fireUtc != b.fireUtc ? a.fireUtc.CompareTo(b.fireUtc) : string.CompareOrdinal(a.key, b.key));

            var perDay = new Dictionary<long, int>();
            foreach (NotificationSentData h in settings.history) if (h.utc <= t) { perDay.TryGetValue(LocalDay(h.utc), out int fired); perDay[LocalDay(h.utc)] = fired + 1; } // what already fired counts against its day
            foreach (PlannedNotification n in timed)
            {
                long day = LocalDay(n.fireUtc);
                perDay.TryGetValue(day, out int used);
                if (used >= settings.maxPerDay) continue;
                perDay[day] = used + 1;
                result.Add(n);
            }
            return result;
        }

        /// <summary>Remembers what was scheduled (key and fire time): once the time has passed, the key is not scheduled again unless its resend window allows it.</summary>
        public void Commit(IEnumerable<PlannedNotification> scheduled)
        {
            foreach (PlannedNotification n in scheduled)
            {
                NotificationSentData seen = settings.history.Find(h => h.key == n.key);
                if (seen == null) settings.history.Add(new NotificationSentData { key = n.key, utc = n.fireUtc });
                else seen.utc = n.fireUtc;
            }
            if (settings.history.Count > MaxHistory) settings.history.RemoveRange(0, settings.history.Count - MaxHistory);
        }
    }
}

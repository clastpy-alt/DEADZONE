using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;

namespace Deadzone.Progress
{
    /// <summary>Turns the running timers of the game into notification candidates. Keys are stable per timer, so scheduling twice never doubles a notification.</summary>
    public static class NotificationSources
    {
        public static List<PlannedNotification> Collect(PlayerData d, IEnumerable<EventInstance> events, long now)
        {
            var list = new List<PlannedNotification>();
            foreach (ConstructionJobData j in d.constructionQueue) Add(list, "con:" + j.jobId, NotificationCategory.Construction, j.endUtc);
            foreach (TrainingJobData j in d.trainingQueue) Add(list, "train:" + j.jobId, NotificationCategory.Training, j.endUtc);
            foreach (HealingJobData j in d.healingQueue) Add(list, "heal:" + j.jobId, NotificationCategory.Healing, j.endUtc);
            if (d.world != null && d.world.hasResearchJob && d.world.researchJob != null)
                Add(list, "res:" + d.world.researchJob.techId + "@" + d.world.researchJob.targetLevel, NotificationCategory.Research, d.world.researchJob.endUtc);

            if (d.world != null)
                foreach (MarchData m in d.world.marches)
                {
                    long at = m.phase == MarchPhase.Outbound ? m.arriveUtc : m.phase == MarchPhase.Working ? m.workEndUtc : m.returnUtc;
                    Add(list, "march:" + m.marchId + ":" + (int)m.phase, NotificationCategory.March, at);
                }

            if (events != null)
                foreach (EventInstance e in events)
                    if (e.status == EventStatus.Upcoming && e.start - now <= 86400)
                        Add(list, "evstart:" + e.instanceId, NotificationCategory.Event, e.start, "#" + e.definition.nameTr + "|" + e.definition.nameEn);

            // Tomorrow's daily reward: one per UTC day.
            long nextDay = (ProgressTracker.DayIndex(now) + 1) * ProgressTracker.SecondsPerDay;
            Add(list, "daily:" + ProgressTracker.DayIndex(nextDay), NotificationCategory.Daily, nextDay);
            return list;
        }

        private static void Add(List<PlannedNotification> list, string key, NotificationCategory category, long fireUtc, string arg = null)
        {
            if (fireUtc <= 0) return;
            var n = new PlannedNotification { key = key, category = category, fireUtc = fireUtc, titleKey = "notif." + category.ToString().ToLowerInvariant() + ".title", bodyKey = "notif." + category.ToString().ToLowerInvariant() + ".body" };
            if (arg != null) n.args.Add(arg);
            list.Add(n);
        }
    }

    /// <summary>
    /// Ties planner, settings and the platform scheduler together. 'Reschedule' is called when the app goes to the background and after the player
    /// changes a setting: it withdraws what is no longer wanted and (re)schedules the rest.
    /// </summary>
    public sealed class NotificationService
    {
        private readonly PlayerData data;
        private readonly Func<long> now;
        private readonly INotificationScheduler scheduler;
        private readonly Func<List<EventInstance>> events;
        private readonly Action onChanged;
        private readonly NotificationPlanner planner;

        public NotificationService(PlayerData data, Func<long> utcNow, Func<long, int> offsetMinutes, INotificationScheduler scheduler, Func<List<EventInstance>> events, Action onChanged)
        {
            this.data = data;
            this.now = utcNow;
            this.scheduler = scheduler ?? new NullNotificationScheduler();
            this.events = events;
            this.onChanged = onChanged;
            if (data.progress == null) data.progress = new ProgressSaveData();
            if (data.progress.notifications == null) data.progress.notifications = new NotificationSettingsData();
            planner = new NotificationPlanner(data.progress.notifications, utcNow, offsetMinutes);
        }

        public NotificationSettingsData Settings => data.progress.notifications;
        public NotificationPlanner Planner => planner;
        public INotificationScheduler Scheduler => scheduler;
        /// <summary>Title and body in the chosen language, for the platform scheduler to show.</summary>
        public static string Title(PlannedNotification n) => Loc.T(n.titleKey);

        public static string Body(PlannedNotification n)
        {
            var args = new object[n.args.Count];
            for (int i = 0; i < args.Length; i++) args[i] = MailService.ResolveArg(n.args[i]);
            return args.Length == 0 ? Loc.T(n.bodyKey) : string.Format(Loc.T(n.bodyKey), args);
        }

        public NotificationPermission Permission => (NotificationPermission)Settings.permission;

        /// <summary>Asks the system for permission (once the player turns notifications on). The answer is saved.</summary>
        public void RequestPermission(Action<NotificationPermission> done = null)
        {
            scheduler.RequestPermission(answer =>
            {
                Settings.permission = (int)answer;
                onChanged?.Invoke();
                done?.Invoke(answer);
            });
        }

        public void SetEnabled(bool enabled)
        {
            Settings.enabled = enabled;
            onChanged?.Invoke();
            Reschedule();
        }

        public void SetQuietHours(bool enabled, int startMinute, int endMinute)
        {
            Settings.quietEnabled = enabled;
            Settings.quietStartMinute = startMinute;
            Settings.quietEndMinute = endMinute;
            NotificationPlanner.Ensure(Settings);
            onChanged?.Invoke();
            Reschedule();
        }

        public void SetCategory(NotificationCategory category, bool enabled)
        {
            planner.SetCategoryEnabled(category, enabled);
            onChanged?.Invoke();
            Reschedule();
        }

        /// <summary>Returns how many notifications are scheduled afterwards.</summary>
        public int Reschedule()
        {
            if (!planner.Allowed)
            {
                scheduler.CancelAll();
                Settings.pendingKeys.Clear();
                return 0;
            }

            long t = now();
            List<PlannedNotification> plan = planner.Plan(NotificationSources.Collect(data, events?.Invoke(), t));
            var wanted = new HashSet<string>();
            foreach (PlannedNotification n in plan) wanted.Add(n.key);
            foreach (string old in Settings.pendingKeys) if (!wanted.Contains(old)) scheduler.Cancel(old);

            foreach (PlannedNotification n in plan) scheduler.Schedule(n);
            planner.Commit(plan);
            Settings.pendingKeys.Clear();
            Settings.pendingKeys.AddRange(wanted);
            return plan.Count;
        }
    }
}

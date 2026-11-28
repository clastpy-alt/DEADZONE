using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>PHASE 06.4: in-game mail rules and the notification planner (quiet hours, resend rules, daily cap, permission).</summary>
    public sealed class MailAndNotificationTests
    {
        private const long Hour = 3600, Day = 86400;
        private const long Midnight = 1_800_000_000L - 1_800_000_000L % Day; // a UTC midnight

        private TestWorld world;
        private ProgressTracker tracker;
        private MailService mail;
        private int changes;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            world.Clock.Now = Midnight + 12 * Hour;
            mail = new MailService(world.Data, tracker, () => world.Clock.Now, () => changes++);
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private static MailSpec Spec(string key, int days = 0, long food = 0, long expiresUtc = 0, int resendHours = 0)
        {
            var spec = new MailSpec { dedupeKey = key, titleKey = "mail.welcome.title", bodyKey = "mail.welcome.body", expiryDays = days, expiresUtc = expiresUtc, resendAfterHours = resendHours };
            if (food > 0) spec.rewards.Add(new EventRewardLine { resource = "Food", amount = food });
            return spec;
        }

        // ---------------------------------------------------------------- mail

        [Test]
        public void Send_StoresMailAndRejectsBrokenOrRepeatedOnes()
        {
            Assert.AreEqual(MailSendResult.Sent, mail.Send(Spec("a")));
            Assert.AreEqual(MailSendResult.Duplicate, mail.Send(Spec("a")), "the same key is sent once");
            Assert.AreEqual(MailSendResult.Invalid, mail.Send(null));
            Assert.AreEqual(MailSendResult.Invalid, mail.Send(new MailSpec { dedupeKey = "", titleKey = "x", bodyKey = "y" }));
            MailSpec badReward = Spec("b");
            badReward.rewards.Add(new EventRewardLine { resource = "NotAResource", amount = 5 });
            Assert.AreEqual(MailSendResult.Invalid, mail.Send(badReward));
            Assert.AreEqual(1, mail.Count);
            Assert.AreEqual(1, mail.UnreadCount);
        }

        [Test]
        public void Mail_ExpiresAtItsDeadline_AndTheRewardInItIsLost()
        {
            mail.Send(Spec("r", days: 2, food: 500));
            string id = mail.List()[0].id;
            long left = mail.SecondsLeft(mail.Get(id));
            Assert.AreEqual(2 * Day, left);

            world.Clock.Now += 2 * Day - 1;
            Assert.AreEqual(1, mail.List().Count, "still there one second before the end");
            world.Clock.Now += 1;
            Assert.AreEqual(0, mail.List().Count, "gone at the deadline");
            Assert.AreEqual(MailClaimResult.Unknown, mail.Claim(id));
        }

        [Test]
        public void Mail_CanUseAnAbsoluteExpiry_ForEventClaimWindows()
        {
            long end = world.Clock.Now + 5 * Hour;
            mail.Send(Spec("evreward:x", expiresUtc: end));
            Assert.AreEqual(5 * Hour, mail.SecondsLeft(mail.List()[0]));
        }

        [Test]
        public void Claim_PaysOnce_AndNeedsRoom()
        {
            mail.Send(Spec("r", food: 500));
            string id = mail.List()[0].id;
            long before = world.Get(ResourceType.Food);

            Assert.AreEqual(MailClaimResult.Success, mail.Claim(id));
            Assert.AreEqual(before + 500, world.Get(ResourceType.Food));
            Assert.AreEqual(MailClaimResult.AlreadyClaimed, mail.Claim(id), "a second claim pays nothing");
            Assert.AreEqual(before + 500, world.Get(ResourceType.Food));
            Assert.IsTrue(mail.Get(id).read);

            mail.Send(Spec("full", food: 500));
            world.Set(ResourceType.Food, world.Wallet.GetCapacity(ResourceType.Food));
            string fullId = mail.List().First(m => m.dedupeKey == "full").id;
            Assert.AreEqual(MailClaimResult.NoRoom, mail.Claim(fullId), "a full storage never swallows a reward");
            Assert.IsFalse(mail.Get(fullId).claimed, "the reward stays claimable");

            mail.Send(Spec("plain"));
            Assert.AreEqual(MailClaimResult.NoReward, mail.Claim(mail.List().First(m => m.dedupeKey == "plain").id));
        }

        [Test]
        public void Claim_SurvivesReload_WithoutPayingAgain()
        {
            mail.Send(Spec("r", food: 500));
            string id = mail.List()[0].id;
            mail.Claim(id);
            long after = world.Get(ResourceType.Food);

            TestWorld reloaded = world.Reload(Hour);
            try
            {
                ProgressTracker.Ensure(reloaded.Data);
                var tracker2 = new ProgressTracker(reloaded.Data, reloaded.Wallet, () => { });
                var mail2 = new MailService(reloaded.Data, tracker2, () => reloaded.Clock.Now, () => { });
                Assert.AreEqual(MailClaimResult.AlreadyClaimed, mail2.Claim(id));
                Assert.AreEqual(after, reloaded.Get(ResourceType.Food));
                Assert.AreEqual(MailSendResult.Duplicate, mail2.Send(Spec("r", food: 500)), "the sent-key memory is saved too");
                tracker2.Dispose();
            }
            finally { reloaded.Cleanup(); }
        }

        [Test]
        public void Delete_IsBlockedWhileARewardWaits()
        {
            mail.Send(Spec("r", food: 100));
            mail.Send(Spec("plain"));
            string rewardId = mail.List().First(m => m.dedupeKey == "r").id;
            string plainId = mail.List().First(m => m.dedupeKey == "plain").id;

            Assert.AreEqual(MailDeleteResult.UnclaimedReward, mail.Delete(rewardId));
            Assert.AreEqual(MailDeleteResult.Success, mail.Delete(plainId));
            Assert.AreEqual(MailDeleteResult.Unknown, mail.Delete(plainId));
            mail.Claim(rewardId);
            Assert.AreEqual(MailDeleteResult.Success, mail.Delete(rewardId));
            Assert.AreEqual(0, mail.Count);
        }

        [Test]
        public void DeleteRead_KeepsUnreadAndUnclaimedMail()
        {
            mail.Send(Spec("read"));
            mail.Send(Spec("unread"));
            mail.Send(Spec("reward", food: 100));
            mail.MarkRead(mail.List().First(m => m.dedupeKey == "read").id);
            mail.MarkRead(mail.List().First(m => m.dedupeKey == "reward").id);

            Assert.AreEqual(1, mail.DeleteRead());
            CollectionAssert.AreEquivalent(new[] { "unread", "reward" }, mail.List().Select(m => m.dedupeKey));
        }

        [Test]
        public void ClaimAll_PaysEverythingThatFits_AndCountsTheRest()
        {
            mail.Send(Spec("a", food: 100));
            mail.Send(Spec("b", food: 200));
            long before = world.Get(ResourceType.Food);
            Assert.AreEqual(2, mail.ClaimAll(out int skipped));
            Assert.AreEqual(0, skipped);
            Assert.AreEqual(before + 300, world.Get(ResourceType.Food));
            Assert.AreEqual(0, mail.ClaimableCount);

            mail.Send(Spec("c", food: 100));
            world.Set(ResourceType.Food, world.Wallet.GetCapacity(ResourceType.Food));
            Assert.AreEqual(0, mail.ClaimAll(out skipped));
            Assert.AreEqual(1, skipped);
        }

        [Test]
        public void Inbox_IsCapped_AndMakesRoomOnlyWithReadMailThatHoldsNothing()
        {
            for (int i = 0; i < MailService.MaxInbox; i++)
            {
                mail.Send(Spec("m" + i, food: i == 0 ? 50 : 0));
                world.Clock.Now += 1;
            }
            Assert.AreEqual(MailService.MaxInbox, mail.Count);
            Assert.AreEqual(MailSendResult.InboxFull, mail.Send(Spec("extra")), "nothing is read yet, so nothing may be dropped");

            mail.MarkRead(mail.List().First(m => m.dedupeKey == "m0").id);        // has an unclaimed reward: protected
            mail.MarkRead(mail.List().First(m => m.dedupeKey == "m1").id);        // the oldest read mail without reward
            Assert.AreEqual(MailSendResult.Sent, mail.Send(Spec("extra")));
            Assert.AreEqual(MailService.MaxInbox, mail.Count);
            Assert.IsNull(mail.List().FirstOrDefault(m => m.dedupeKey == "m1"));
            Assert.IsNotNull(mail.List().FirstOrDefault(m => m.dedupeKey == "m0"), "the mail with a reward stays");
        }

        [Test]
        public void Resend_IsAllowedOnlyAfterTheWindow()
        {
            Assert.AreEqual(MailSendResult.Sent, mail.Send(Spec("again", resendHours: 24)));
            world.Clock.Now += 23 * Hour;
            Assert.AreEqual(MailSendResult.Duplicate, mail.Send(Spec("again", resendHours: 24)));
            world.Clock.Now += Hour;
            Assert.AreEqual(MailSendResult.Sent, mail.Send(Spec("again", resendHours: 24)));
        }

        [Test]
        public void Sync_SendsWelcomeOnce_EventReminderOncePerRun_AndMaintenanceNotice()
        {
            var def = new EventDefinition { id = "ev", nameTr = "Deneme", nameEn = "Trial" };
            var instance = new EventInstance { definition = def, instanceId = "ev@1", status = EventStatus.RewardAvailable, claimEnd = world.Clock.Now + 6 * Hour };
            mail.EventSource = () => new List<EventInstance> { instance };
            long maintenanceStart = world.Clock.Now + 10 * Hour;
            mail.LiveOps = LiveOpsDef.Parse("{ \"noticeHours\": 24, \"maintenance\": [ { \"id\": \"m\", \"startUtc\": " + maintenanceStart + ", \"durationMinutes\": 60, \"repeatDays\": 0, \"noteKey\": \"liveops.maintenance.weekly\" } ] }");

            mail.Sync(true);
            mail.Sync(true);
            Assert.AreEqual(3, mail.Count, "welcome + event reminder + maintenance notice, each once");
            MailData reminder = mail.List().First(m => m.kind == "event");
            Assert.AreEqual(instance.claimEnd, reminder.expiresUtc, "the reminder lives as long as the claim window");
            Assert.That(MailService.Body(reminder), Does.Contain("Deneme").Or.Contain("Trial"));
            MailData notice = mail.List().First(m => m.kind == "maintenance");
            Assert.That(MailService.Body(notice), Does.Contain("60"));

            instance.status = EventStatus.Expired;
            mail.Sync(true);
            Assert.AreEqual(3, mail.Count);
        }

        [Test]
        public void Sync_IsThrottled()
        {
            mail.Sync();
            world.Data.progress.mail.inbox.Clear();
            world.Data.progress.mail.sentKeys.Clear();
            mail.Sync();
            Assert.AreEqual(0, mail.Count, "a second call inside the interval does nothing");
            world.Clock.Now += 31;
            mail.Sync();
            Assert.AreEqual(1, mail.Count);
        }

        [Test]
        public void MailTexts_ExistInBothLanguages()
        {
            foreach (string key in new[] { "mail.welcome", "mail.eventreward", "mail.maintenance" })
            {
                Assert.IsTrue(Loc.Has(key + ".title"), key);
                Assert.IsTrue(Loc.Has(key + ".body"), key);
            }
        }

        // ---------------------------------------------------------------- notifications

        private NotificationPlanner Planner(NotificationSettingsData settings, int offsetMinutes = 0) =>
            new NotificationPlanner(settings, () => world.Clock.Now, _ => offsetMinutes);

        private static PlannedNotification Note(string key, long fire, NotificationCategory c = NotificationCategory.Construction, int resendHours = 0) =>
            new PlannedNotification { key = key, category = c, fireUtc = fire, titleKey = "notif.construction.title", bodyKey = "notif.construction.body", resendAfterHours = resendHours };

        [Test]
        public void Planner_NothingWithoutSwitchOrAfterDenial_AndPastOnesAreDropped()
        {
            var s = new NotificationSettingsData { quietEnabled = false };
            long now = world.Clock.Now;
            Assert.AreEqual(1, Planner(s).Plan(new[] { Note("a", now + Hour), Note("past", now - 5) }).Count);

            s.enabled = false;
            Assert.IsEmpty(Planner(s).Plan(new[] { Note("a", now + Hour) }));
            s.enabled = true;
            s.permission = (int)NotificationPermission.Denied;
            Assert.IsEmpty(Planner(s).Plan(new[] { Note("a", now + Hour) }));
        }

        [Test]
        public void Planner_CategoriesCanBeTurnedOff()
        {
            var s = new NotificationSettingsData { quietEnabled = false };
            NotificationPlanner p = Planner(s);
            p.SetCategoryEnabled(NotificationCategory.March, false);
            long now = world.Clock.Now;
            List<PlannedNotification> plan = p.Plan(new[] { Note("c", now + Hour), Note("m", now + Hour, NotificationCategory.March) });
            CollectionAssert.AreEqual(new[] { "c" }, plan.Select(n => n.key));
            p.SetCategoryEnabled(NotificationCategory.March, true);
            Assert.AreEqual(2, p.Plan(new[] { Note("c", now + Hour), Note("m", now + Hour, NotificationCategory.March) }).Count);
        }

        [Test]
        public void QuietHours_WrapOverMidnight_AndMoveNotificationsToTheEnd()
        {
            var s = new NotificationSettingsData { quietEnabled = true, quietStartMinute = 22 * 60, quietEndMinute = 8 * 60 };
            NotificationPlanner p = Planner(s);
            Assert.IsTrue(p.InQuietHours(Midnight + 23 * Hour));
            Assert.IsTrue(p.InQuietHours(Midnight + 3 * Hour));
            Assert.IsTrue(p.InQuietHours(Midnight + 22 * Hour), "the start is inside");
            Assert.IsFalse(p.InQuietHours(Midnight + 8 * Hour), "the end is outside");
            Assert.IsFalse(p.InQuietHours(Midnight + 12 * Hour));

            Assert.AreEqual(Midnight + Day + 8 * Hour, p.AfterQuietHours(Midnight + 23 * Hour + 1234), "evening moves to the next morning");
            Assert.AreEqual(Midnight + 8 * Hour, p.AfterQuietHours(Midnight + 3 * Hour + 17), "night moves to the same morning");
            Assert.AreEqual(Midnight + 12 * Hour + 5, p.AfterQuietHours(Midnight + 12 * Hour + 5), "outside quiet time nothing moves");
        }

        [Test]
        public void QuietHours_UseTheLocalTimeZone_AndCanBeOffOrEmpty()
        {
            var s = new NotificationSettingsData { quietEnabled = true, quietStartMinute = 22 * 60, quietEndMinute = 8 * 60 };
            NotificationPlanner turkey = Planner(s, 180);
            Assert.IsTrue(turkey.InQuietHours(Midnight + 19 * Hour + 30 * 60), "22:30 in UTC+3");
            Assert.IsFalse(turkey.InQuietHours(Midnight + 12 * Hour), "15:00 in UTC+3");
            Assert.AreEqual(Midnight + 5 * Hour, turkey.AfterQuietHours(Midnight + 1 * Hour), "08:00 local = 05:00 UTC");

            s.quietEnabled = false;
            Assert.IsFalse(Planner(s).InQuietHours(Midnight + 3 * Hour));
            s.quietEnabled = true; s.quietStartMinute = s.quietEndMinute = 300;
            Assert.IsFalse(Planner(s).InQuietHours(Midnight + 5 * Hour), "start = end means no quiet time");

            s.quietStartMinute = 9 * 60; s.quietEndMinute = 17 * 60; // a window that does not wrap
            NotificationPlanner day = Planner(s);
            Assert.IsTrue(day.InQuietHours(Midnight + 10 * Hour));
            Assert.AreEqual(Midnight + 17 * Hour, day.AfterQuietHours(Midnight + 10 * Hour));
        }

        [Test]
        public void Plan_ShiftsQuietNotifications_AndSortsByTime()
        {
            var s = new NotificationSettingsData { quietEnabled = true, quietStartMinute = 22 * 60, quietEndMinute = 8 * 60 };
            long now = Midnight + 12 * Hour;
            world.Clock.Now = now;
            List<PlannedNotification> plan = Planner(s).Plan(new[] { Note("night", Midnight + 23 * Hour), Note("noon", now + Hour) });
            Assert.AreEqual(new[] { "noon", "night" }, plan.Select(n => n.key).ToArray());
            Assert.AreEqual(Midnight + Day + 8 * Hour, plan[1].fireUtc);
        }

        [Test]
        public void Plan_DoesNotScheduleTheSameKeyTwice_UnlessItMayResend()
        {
            var s = new NotificationSettingsData { quietEnabled = false };
            NotificationPlanner p = Planner(s);
            long now = world.Clock.Now;

            List<PlannedNotification> first = p.Plan(new[] { Note("job", now + Hour), Note("daily", now + 2 * Hour, NotificationCategory.Daily, resendHours: 20) });
            p.Commit(first);
            Assert.AreEqual(2, p.Plan(new[] { Note("job", now + Hour), Note("daily", now + 2 * Hour, NotificationCategory.Daily, 20) }).Count, "still pending: planned again so it can move");

            world.Clock.Now = now + 3 * Hour; // both have fired
            Assert.IsEmpty(p.Plan(new[] { Note("job", now + 5 * Hour), Note("daily", now + 5 * Hour, NotificationCategory.Daily, 20) }), "fired a moment ago: not again");

            world.Clock.Now = now + 2 * Hour + 21 * Hour;
            List<PlannedNotification> later = p.Plan(new[] { Note("job", world.Clock.Now + Hour), Note("daily", world.Clock.Now + Hour, NotificationCategory.Daily, 20) });
            CollectionAssert.AreEqual(new[] { "daily" }, later.Select(n => n.key), "only the one with a resend window comes back");
        }

        [Test]
        public void Plan_KeepsTheEarlierOfTwoCandidatesWithTheSameKey()
        {
            var s = new NotificationSettingsData { quietEnabled = false };
            long now = world.Clock.Now;
            List<PlannedNotification> plan = Planner(s).Plan(new[] { Note("k", now + 5 * Hour), Note("k", now + Hour) });
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(now + Hour, plan[0].fireUtc);
        }

        [Test]
        public void Plan_CapsNotificationsPerLocalDay_EarliestFirst()
        {
            var s = new NotificationSettingsData { quietEnabled = false, maxPerDay = 3 };
            long now = Midnight + 6 * Hour;
            world.Clock.Now = now;
            var candidates = new List<PlannedNotification>();
            for (int i = 0; i < 6; i++) candidates.Add(Note("n" + i, now + (i + 1) * Hour));
            candidates.Add(Note("tomorrow", Midnight + Day + 2 * Hour));
            List<PlannedNotification> plan = Planner(s).Plan(candidates);
            CollectionAssert.AreEqual(new[] { "n0", "n1", "n2", "tomorrow" }, plan.Select(n => n.key), "three today, the next day has its own budget");
        }

        [Test]
        public void Plan_CapCountsWhatAlreadyFiredToday()
        {
            var s = new NotificationSettingsData { quietEnabled = false, maxPerDay = 2 };
            NotificationPlanner p = Planner(s);
            long now = Midnight + 6 * Hour;
            world.Clock.Now = now;
            p.Commit(p.Plan(new[] { Note("a", now + Hour) }));
            world.Clock.Now = now + 2 * Hour; // "a" fired
            List<PlannedNotification> plan = p.Plan(new[] { Note("b", now + 3 * Hour), Note("c", now + 4 * Hour) });
            CollectionAssert.AreEqual(new[] { "b" }, plan.Select(n => n.key));
        }

        [Test]
        public void Settings_Ensure_RepairsBrokenSaves()
        {
            var s = new NotificationSettingsData { disabledCategories = null, history = null, pendingKeys = null, quietStartMinute = -60, quietEndMinute = 1500, maxPerDay = 0 };
            NotificationPlanner.Ensure(s);
            Assert.IsNotNull(s.disabledCategories);
            Assert.IsNotNull(s.history);
            Assert.IsNotNull(s.pendingKeys);
            Assert.AreEqual(23 * 60, s.quietStartMinute);
            Assert.AreEqual(60, s.quietEndMinute);
            Assert.AreEqual(5, s.maxPerDay);
        }

        // ---------------------------------------------------------------- service + sources

        private NotificationService Service(NullNotificationScheduler scheduler, List<EventInstance> events = null) =>
            new NotificationService(world.Data, () => world.Clock.Now, _ => 0, scheduler, () => events ?? new List<EventInstance>(), () => changes++);

        [Test]
        public void Sources_CollectRunningTimers()
        {
            long now = world.Clock.Now;
            world.Data.constructionQueue.Add(new ConstructionJobData { jobId = "c1", buildingId = "farm", endUtc = now + 100 });
            world.Data.trainingQueue.Add(new Deadzone.Troops.TrainingJobData { jobId = "t1", endUtc = now + 200 });
            world.Data.healingQueue.Add(new Deadzone.Combat.HealingJobData { jobId = "h1", endUtc = now + 300 });
            world.Data.world.hasResearchJob = true;
            world.Data.world.researchJob = new Deadzone.World.ResearchJobData { techId = "t", targetLevel = 2, endUtc = now + 400 };
            world.Data.world.marches.Add(new Deadzone.World.MarchData { marchId = "m1", phase = Deadzone.World.MarchPhase.Outbound, arriveUtc = now + 500 });

            List<PlannedNotification> list = NotificationSources.Collect(world.Data, null, now);
            foreach (NotificationCategory c in new[] { NotificationCategory.Construction, NotificationCategory.Training, NotificationCategory.Healing, NotificationCategory.Research, NotificationCategory.March, NotificationCategory.Daily })
                Assert.IsTrue(list.Any(n => n.category == c), c.ToString());
            Assert.AreEqual(list.Count, list.Select(n => n.key).Distinct().Count(), "keys are unique");
            Assert.IsTrue(list.All(n => Loc.Has(n.titleKey) && Loc.Has(n.bodyKey)), "every category has TR/EN texts");
        }

        [Test]
        public void Service_SchedulesOnce_WithdrawsCancelledJobs_AndStopsWhenTurnedOff()
        {
            var scheduler = new NullNotificationScheduler();
            NotificationService service = Service(scheduler);
            service.Settings.quietEnabled = false;
            long now = world.Clock.Now;
            world.Data.constructionQueue.Add(new ConstructionJobData { jobId = "c1", buildingId = "farm", endUtc = now + 100 });

            int count = service.Reschedule();
            Assert.GreaterOrEqual(count, 2, "the construction and tomorrow's daily reward");
            Assert.IsTrue(scheduler.Scheduled.ContainsKey("con:c1"));
            service.Reschedule();
            Assert.AreEqual(count, scheduler.Scheduled.Count, "scheduling again replaces, never doubles");

            world.Data.constructionQueue.Clear();
            service.Reschedule();
            Assert.IsFalse(scheduler.Scheduled.ContainsKey("con:c1"), "a cancelled job's notification is withdrawn");

            service.SetEnabled(false);
            Assert.IsEmpty(scheduler.Scheduled, "turning the switch off withdraws everything");
            Assert.AreEqual(0, service.Reschedule());
        }

        [Test]
        public void Service_PermissionAnswerIsSaved_AndDeniedMeansNothingIsScheduled()
        {
            var scheduler = new NullNotificationScheduler { Answer = NotificationPermission.Denied };
            NotificationService service = Service(scheduler);
            Assert.AreEqual(NotificationPermission.Unknown, service.Permission);
            service.RequestPermission();
            Assert.AreEqual(NotificationPermission.Denied, service.Permission);
            Assert.AreEqual((int)NotificationPermission.Denied, world.Data.progress.notifications.permission, "kept in the save");
            Assert.AreEqual(0, service.Reschedule());
            Assert.IsFalse(scheduler.IsSupported, "the editor scheduler reports that it cannot show anything");
        }

        [Test]
        public void Service_CategorySwitchAndQuietHoursApplyAtOnce()
        {
            var scheduler = new NullNotificationScheduler();
            NotificationService service = Service(scheduler);
            long now = Midnight + 12 * Hour;
            world.Clock.Now = now;
            world.Data.trainingQueue.Add(new Deadzone.Troops.TrainingJobData { jobId = "t1", endUtc = Midnight + 23 * Hour });
            service.SetQuietHours(true, 22 * 60, 8 * 60);
            Assert.AreEqual(Midnight + Day + 8 * Hour, scheduler.Scheduled["train:t1"].fireUtc, "moved out of the quiet hours");

            service.SetQuietHours(false, 0, 0);
            Assert.AreEqual(Midnight + 23 * Hour, scheduler.Scheduled["train:t1"].fireUtc);

            service.SetCategory(NotificationCategory.Training, false);
            Assert.IsFalse(scheduler.Scheduled.ContainsKey("train:t1"));
        }

        [Test]
        public void NotificationTexts_ExistInBothLanguages()
        {
            foreach (NotificationCategory c in System.Enum.GetValues(typeof(NotificationCategory)))
            {
                string name = c.ToString().ToLowerInvariant();
                Assert.IsTrue(Loc.Has("notif." + name + ".title"), name);
                Assert.IsTrue(Loc.Has("notif." + name + ".body"), name);
                Assert.IsTrue(Loc.Has("notif.cat." + name), name);
            }
        }

        [Test]
        public void ProgressSave_RoundTripsMailAndNotificationData()
        {
            mail.Send(Spec("r", food: 5));
            world.Data.progress.notifications.maxPerDay = 3;
            string json = UnityEngine.JsonUtility.ToJson(world.Data);
            PlayerData back = UnityEngine.JsonUtility.FromJson<PlayerData>(json);
            ProgressTracker.Ensure(back);
            Assert.AreEqual(1, back.progress.mail.inbox.Count);
            Assert.AreEqual(3, back.progress.notifications.maxPerDay);

            back.progress.mail = null;           // an older save without the fields
            back.progress.notifications = null;
            ProgressTracker.Ensure(back);
            Assert.IsNotNull(back.progress.mail);
            Assert.IsNotNull(back.progress.notifications);
        }
    }
}

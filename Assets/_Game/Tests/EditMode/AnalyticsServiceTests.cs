using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 06.6: consent, the event catalogue, session/return events, milestones, the event-run funnel, delivery and the retention maths.</summary>
    public sealed class AnalyticsServiceTests
    {
        private const long Hour = 3600, Day = 86400;
        private const long Midnight = 1_800_000_000L - 1_800_000_000L % Day;

        private sealed class RecordingSink : IAnalyticsSink
        {
            public readonly List<List<AnalyticsEventData>> Batches = new List<List<AnalyticsEventData>>();
            public bool Accept = true;
            public string LastId;
            public bool Send(string installId, IReadOnlyList<AnalyticsEventData> batch)
            {
                if (!Accept) return false;
                LastId = installId;
                Batches.Add(new List<AnalyticsEventData>(batch));
                return true;
            }
        }

        private TestWorld world;
        private ProgressTracker tracker;
        private AnalyticsService svc;
        private RecordingSink sink;
        private IKeyValueStore previousStore;
        private int changes, granted;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            previousStore = AnalyticsDevice.Store;
            AnalyticsDevice.Store = new MemoryStore();
            changes = granted = 0;
            world = TestWorld.Create();
            world.Clock.Now = Midnight + 12 * Hour;
            Build();
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            AnalyticsDevice.Store = previousStore;
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private void Build()
        {
            tracker?.Dispose();
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            sink = new RecordingSink();
            // No sink by default: a Tick would deliver (and so empty) the queue these tests look at. Delivery tests set svc.Sink = sink.
            svc = new AnalyticsService(world.Data, tracker, () => world.Clock.Now, () => changes++) { Granted = () => granted++ };
        }

        private AnalyticsSaveData Save => world.Data.progress.analytics;
        private List<string> Drain()
        {
            List<string> list = Save.queue.Select(e => string.IsNullOrEmpty(e.detail) ? e.name : e.name + ":" + e.detail).ToList();
            Save.queue.Clear();
            return list;
        }

        private void Yes() { svc.SetConsent(true); Save.queue.Clear(); }

        private static EventInstance Run(string id, EventStatus status, long start = 0, long points = 0, int reached = 0, int claimed = 0) =>
            new EventInstance { instanceId = id, status = status, start = start, points = points, reachedMilestones = reached, claimedMilestones = claimed };

        // ---------------------------------------------------------------- consent

        [Test]
        public void WithoutConsent_NothingIsRecorded_ButTheSessionIsCountedLocally()
        {
            Assert.AreEqual(AnalyticsConsent.Unknown, svc.Consent);
            Assert.IsFalse(svc.Track("session_start", "d0"));
            svc.StartSession();
            svc.Tick(() => new List<EventInstance> { Run("a#0", EventStatus.Active) });
            Assert.AreEqual(0, svc.Pending);
            Assert.AreEqual(1, Save.sessions);
            Assert.AreEqual(world.Clock.Now, AnalyticsDevice.InstallUtc(0), "the install time is fixed on the first launch");
        }

        [Test]
        public void Yes_RecordsFromNowOn_ReplaysTheCurrentSession_AndAnnouncesItself()
        {
            svc.StartSession();
            svc.SetConsent(true);
            CollectionAssert.AreEqual(new[] { "consent_granted", "session_start:d0" }, Drain());
            Assert.AreEqual(1, granted);
            svc.SetConsent(true);
            Assert.AreEqual(0, svc.Pending, "saying yes twice records nothing more");
            Assert.AreEqual(1, granted);
        }

        [Test]
        public void No_ErasesTheQueue_StopsRecording_AndIsRemembered()
        {
            Yes();
            svc.Track("tips_on");
            Assert.AreEqual(1, svc.Pending);
            svc.SetConsent(false);
            Assert.AreEqual(0, svc.Pending);
            Assert.IsFalse(svc.Track("tips_on"));
            Build(); // a new game / a restart: the answer belongs to the device
            Assert.AreEqual(AnalyticsConsent.Denied, svc.Consent);
            Assert.IsFalse(svc.Enabled);
        }

        [Test]
        public void InstallId_IsRandom_StableOnTheDevice_AndCarriesNoName()
        {
            string id = AnalyticsDevice.InstallId();
            Assert.AreEqual(32, id.Length);
            Assert.AreEqual(id, AnalyticsDevice.InstallId());
            StringAssert.DoesNotContain(world.Data.playerName, id);
            AnalyticsDevice.Store = new MemoryStore();
            Assert.AreNotEqual(id, AnalyticsDevice.InstallId());
        }

        // ---------------------------------------------------------------- recording

        [Test]
        public void Track_DropsUnknownNames_TrimsDetail_AndBoundsTheQueue()
        {
            Yes();
            Assert.IsFalse(svc.Track("not_in_the_catalogue"));
            Assert.IsTrue(svc.Track("tip_shown", new string('x', 500)));
            Assert.AreEqual(AnalyticsService.MaxDetail, Save.queue[0].detail.Length);
            Save.queue.Clear();
            for (int i = 0; i < AnalyticsService.MaxQueue + 15; i++) svc.Track("tips_on");
            Assert.AreEqual(AnalyticsService.MaxQueue, svc.Pending);
            Assert.AreEqual(15, svc.Dropped);
            Assert.Less(Save.queue[0].seq, Save.queue[1].seq, "events keep their order");
        }

        [Test]
        public void StartSession_FiresReturnEventsOnExactlyDay1Day7AndDay30_OnceEach()
        {
            Yes();
            svc.StartSession(); // day 0
            CollectionAssert.AreEqual(new[] { "session_start:d0" }, Drain());

            world.Clock.Now += Day; svc.StartSession();
            CollectionAssert.AreEqual(new[] { "session_start:d1", "return_d1:d1" }, Drain());
            svc.StartSession();
            CollectionAssert.AreEqual(new[] { "session_start:d1" }, Drain(), "a second session the same day does not repeat return_d1");

            world.Clock.Now += Day; svc.StartSession();
            CollectionAssert.AreEqual(new[] { "session_start:d2" }, Drain());

            world.Clock.Now += 5 * Day; svc.StartSession(); // day 7
            CollectionAssert.Contains(Drain(), "return_d7:d7");
            world.Clock.Now += 6 * Day; svc.StartSession(); // day 13: the exact day is gone
            CollectionAssert.DoesNotContain(Drain(), "return_d30:d13");
            world.Clock.Now += 17 * Day; svc.StartSession(); // day 30
            CollectionAssert.Contains(Drain(), "return_d30:d30");
        }

        [Test]
        public void ADayOneReturnAfterAMissedDay_IsNotCountedAsD1()
        {
            Yes();
            svc.StartSession();
            Drain();
            world.Clock.Now += 2 * Day; svc.StartSession();
            CollectionAssert.AreEqual(new[] { "session_start:d2" }, Drain());
        }

        [Test]
        public void SessionsAfterANewGame_KeepTheInstallDay()
        {
            Yes();
            svc.StartSession();
            long install = AnalyticsDevice.InstallUtc(0);
            world.Clock.Now += Day;
            world.Data = PlayerData.CreateNew(world.Config, world.Clock.Now); // "Yeni Oyun" on the same install
            Build();
            svc.StartSession();
            Assert.AreEqual(install, AnalyticsDevice.InstallUtc(0));
            CollectionAssert.Contains(Drain(), "return_d1:d1");
        }

        [Test]
        public void Milestones_FireOnceWhenTheCounterIsReached_WithMinutesSinceInstall()
        {
            svc.StartSession();
            Yes();
            svc.Tick();
            Assert.AreEqual(0, svc.Pending);

            world.Clock.Now += 90 * 60;
            tracker.Add(StatKeys.MarchesSent, 1);
            svc.Tick();
            CollectionAssert.AreEqual(new[] { "first_march:m90" }, Drain());
            tracker.Add(StatKeys.MarchesSent, 4);
            world.Clock.Now += 60;
            svc.Tick();
            Assert.AreEqual(0, svc.Pending, "once only");
        }

        [Test]
        public void Milestones_ReachedBeforeTheYes_AreNotReportedLater()
        {
            tracker.Add(StatKeys.BuildingUpgrades, 3);
            tracker.Add(StatKeys.MarchesSent, 1);
            svc.StartSession();
            svc.SetConsent(true);
            Save.queue.Clear();
            world.Clock.Now += 60;
            svc.Tick();
            Assert.AreEqual(0, svc.Pending, "they would carry the wrong time");
            tracker.Add(StatKeys.BattlesWon, 1);
            world.Clock.Now += 60;
            svc.Tick();
            CollectionAssert.AreEqual(new[] { "first_battle_won:m2" }, Drain());
        }

        [Test]
        public void Tick_ObservesOnlyEveryFewSeconds()
        {
            Yes();
            svc.Tick();
            tracker.Add(StatKeys.MarchesSent, 1);
            svc.Tick(); // same second: not looked at yet
            Assert.AreEqual(0, svc.Pending);
            world.Clock.Now += AnalyticsService.ObserveSeconds;
            svc.Tick();
            Assert.AreEqual(1, svc.Pending);
        }

        // ---------------------------------------------------------------- event funnel

        [Test]
        public void EventFunnel_FollowsARunFromSeenToClaimed_AndEnds()
        {
            Yes();
            long start = world.Clock.Now - 10;
            svc.ObserveEvents(new[] { Run("blitz#1", EventStatus.Active, start) });
            CollectionAssert.AreEqual(new[] { "event_seen:blitz#1" }, Drain());
            svc.ObserveEvents(new[] { Run("blitz#1", EventStatus.Active, start, points: 40) });
            CollectionAssert.AreEqual(new[] { "event_started:blitz#1" }, Drain());
            svc.ObserveEvents(new[] { Run("blitz#1", EventStatus.Active, start, points: 400, reached: 1) });
            CollectionAssert.AreEqual(new[] { "event_reached:blitz#1" }, Drain());
            svc.ObserveEvents(new[] { Run("blitz#1", EventStatus.Active, start, points: 400, reached: 1, claimed: 1) });
            CollectionAssert.AreEqual(new[] { "event_claimed:blitz#1" }, Drain());
            svc.ObserveEvents(new[] { Run("blitz#1", EventStatus.Completed, start, points: 400, reached: 1, claimed: 1) });
            CollectionAssert.AreEqual(new[] { "event_ended:blitz#1:3" }, Drain());
            svc.ObserveEvents(new List<EventInstance>()); // the claim window closed and the run left the list
            Assert.AreEqual(0, svc.Pending, "everything was claimed: nothing to report");
            Assert.AreEqual(0, Save.follows.Count);
        }

        [Test]
        public void EventFunnel_ReportsEveryStageThatWasSkippedOver_InOrder()
        {
            Yes();
            svc.ObserveEvents(new[] { Run("a#0", EventStatus.Active, world.Clock.Now - 5, points: 900, reached: 2, claimed: 1) });
            CollectionAssert.AreEqual(new[] { "event_seen:a#0", "event_started:a#0", "event_reached:a#0", "event_claimed:a#0" }, Drain());
        }

        [Test]
        public void EventFunnel_LocatesWhereAPlayerLeft()
        {
            Yes();
            long start = world.Clock.Now - 10;
            // never started
            svc.ObserveEvents(new[] { Run("idle#0", EventStatus.Active, start) });
            svc.ObserveEvents(new[] { Run("idle#0", EventStatus.Completed, start) });
            // left unclaimed rewards
            svc.ObserveEvents(new[] { Run("greedy#0", EventStatus.Active, start, 500, reached: 2) });
            svc.ObserveEvents(new[] { Run("greedy#0", EventStatus.RewardAvailable, start, 500, reached: 2) });
            Save.queue.Clear();
            svc.ObserveEvents(new List<EventInstance>()); // both claim windows are over
            CollectionAssert.AreEqual(new[] { "event_unclaimed:greedy#0:2" }, Drain(), "only the run with unclaimed milestones is reported");
            Assert.AreEqual(0, Save.follows.Count);
        }

        [Test]
        public void EventFunnel_NeverStartedRunIsEndedAtStageZero()
        {
            Yes();
            long start = world.Clock.Now - 10;
            svc.ObserveEvents(new[] { Run("idle#0", EventStatus.Active, start) });
            Save.queue.Clear();
            svc.ObserveEvents(new[] { Run("idle#0", EventStatus.RewardAvailable, start) });
            CollectionAssert.AreEqual(new[] { "event_ended:idle#0:0" }, Drain());
        }

        [Test]
        public void EventFunnel_ARunThatEndedUnseen_IsMissed_ButOldRunsFromBeforeTheYesAreIgnored()
        {
            world.Clock.Now = Midnight + 12 * Hour;
            svc.SetConsent(true); // consent at "now"
            Save.queue.Clear();
            long consent = AnalyticsDevice.ConsentUtc;
            svc.ObserveEvents(new[] { Run("old#0", EventStatus.Completed, consent - Day), Run("new#0", EventStatus.Completed, consent + Hour) });
            CollectionAssert.AreEqual(new[] { "event_missed:new#0" }, Drain());
        }

        [Test]
        public void EventFunnel_UpcomingRunsAreIgnored_AndExpiredOnesAreClosed()
        {
            Yes();
            long start = world.Clock.Now - 10;
            svc.ObserveEvents(new[] { Run("soon#0", EventStatus.Upcoming, start + Day) });
            Assert.AreEqual(0, svc.Pending);
            svc.ObserveEvents(new[] { Run("x#0", EventStatus.Active, start, 10, reached: 1) });
            Save.queue.Clear();
            svc.ObserveEvents(new[] { Run("x#0", EventStatus.Expired, start, 10, reached: 1) }); // a one-off run stays listed after it expired
            CollectionAssert.AreEqual(new[] { "event_ended:x#0:2", "event_unclaimed:x#0:1" }, Drain());
        }

        [Test]
        public void EventFunnel_FollowsSurviveReload_SoAStageIsNeverReportedTwice()
        {
            Yes();
            long start = world.Clock.Now - 10;
            svc.ObserveEvents(new[] { Run("a#0", EventStatus.Active, start, 5) });
            Save.queue.Clear();
            string json = JsonUtility.ToJson(world.Data);
            tracker.Dispose();
            world.Data = JsonUtility.FromJson<PlayerData>(json);
            Build();
            svc.ObserveEvents(new[] { Run("a#0", EventStatus.Active, start, 5) });
            Assert.AreEqual(0, svc.Pending);
        }

        // ---------------------------------------------------------------- delivery

        [Test]
        public void Flush_SendsInBatches_InOrder_AndKeepsWhatCouldNotBeSent()
        {
            Yes();
            svc.Sink = sink;
            for (int i = 0; i < 120; i++) svc.Track("tips_on");
            sink.Accept = false;
            Assert.AreEqual(0, svc.Flush(force: true));
            Assert.AreEqual(120, svc.Pending, "a refusing sink loses nothing");
            sink.Accept = true;
            Assert.AreEqual(120, svc.Flush(force: true));
            Assert.AreEqual(3, sink.Batches.Count);
            CollectionAssert.AreEqual(new[] { 50, 50, 20 }, sink.Batches.Select(b => b.Count));
            Assert.AreEqual(0, svc.Pending);
            Assert.AreEqual(120, svc.Sent);
            Assert.Less(sink.Batches[0][49].seq, sink.Batches[1][0].seq);
            Assert.AreEqual(AnalyticsDevice.InstallId(), sink.LastId);
        }

        [Test]
        public void Flush_WaitsForTwentyEventsOrAMinute()
        {
            Yes();
            svc.Sink = sink;
            svc.Track("tips_on");
            Assert.AreEqual(1, svc.Flush(force: true));
            svc.Track("tips_on");
            Assert.AreEqual(0, svc.Flush(), "one event is not worth a call yet");
            world.Clock.Now += AnalyticsService.FlushSeconds;
            Assert.AreEqual(1, svc.Flush());
            for (int i = 0; i < AnalyticsService.FlushAt; i++) svc.Track("tips_on");
            Assert.AreEqual(AnalyticsService.FlushAt, svc.Flush(), "a full queue goes at once");
        }

        [Test]
        public void JsonlFileSink_WritesOneEscapedLinePerEvent_AndRotatesWhenLarge()
        {
            string dir = Path.Combine(Path.GetTempPath(), "dz_analytics_test_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(dir, "sub", "events.jsonl");
                var file = new JsonlFileSink(path);
                var batch = new List<AnalyticsEventData> { new AnalyticsEventData { name = "tip_shown", utc = 5, detail = "a\"b\\c\nd", seq = 1 } };
                Assert.IsTrue(file.Send("abc", batch));
                string[] lines = File.ReadAllLines(path);
                Assert.AreEqual(1, lines.Length);
                Assert.AreEqual("{\"u\":\"abc\",\"n\":\"tip_shown\",\"t\":5,\"d\":\"a\\\"b\\\\c d\",\"s\":1}", lines[0]);

                File.WriteAllText(path, new string('x', (int)JsonlFileSink.MaxBytes + 10));
                Assert.IsTrue(file.Send("abc", batch));
                Assert.IsTrue(File.Exists(path + ".old"));
                Assert.AreEqual(1, File.ReadAllLines(path).Length, "the new file starts again");
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Test]
        public void JsonlFileSink_ReportsFailureInsteadOfThrowing()
        {
            // A directory cannot be created below a regular file, so this path is valid text but can never be written.
            // (An illegal-character path would make Path.Combine itself throw before the sink is even reached.)
            string blocker = Path.Combine(Path.GetTempPath(), "dz_analytics_blocker_" + System.Guid.NewGuid().ToString("N"));
            File.WriteAllText(blocker, "x");
            try
            {
                var file = new JsonlFileSink(Path.Combine(blocker, "sub", "x.jsonl"));
                Assert.IsFalse(file.Send("abc", new List<AnalyticsEventData> { new AnalyticsEventData { name = "tips_on" } }));
            }
            finally
            {
                File.Delete(blocker);
            }
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTrips_AndBrokenDataIsRepaired()
        {
            Yes();
            svc.Track("tip_shown", "mail");
            string json = JsonUtility.ToJson(world.Data);
            PlayerData back = JsonUtility.FromJson<PlayerData>(json);
            Assert.AreEqual(1, back.progress.analytics.queue.Count);

            back.progress.analytics.queue.Add(new AnalyticsEventData { name = "ghost_event" });
            back.progress.analytics.once = null;
            back.progress.analytics.follows = null;
            AnalyticsService.Ensure(back);
            Assert.AreEqual(1, back.progress.analytics.queue.Count, "an unknown event name is dropped on load");
            Assert.IsNotNull(back.progress.analytics.once);
            Assert.IsNotNull(back.progress.analytics.follows);
            back.progress.analytics = null;
            AnalyticsService.Ensure(back);
            Assert.IsNotNull(back.progress.analytics);
        }

        // ---------------------------------------------------------------- retention maths

        private static PlayerDays P(long install, params long[] offsets) => new PlayerDays { installDay = install, sessionDays = offsets.Select(o => install + o).ToList() };

        [Test]
        public void Retention_Classic_CountsOnlyTheExactDay_AndOnlyPlayersOldEnough()
        {
            var players = new List<PlayerDays>
            {
                P(100, 0, 1, 7), P(100, 0, 2), P(100, 0, 7, 30), P(100, 0), P(100, 0, 1),
                P(120, 0)  // installed 20 days before "today": too young for D30
            };
            long today = 140;
            RetentionMath.Result d1 = RetentionMath.Classic(players, 1, today);
            Assert.AreEqual(6, d1.eligible);
            Assert.AreEqual(2, d1.returned);
            RetentionMath.Result d7 = RetentionMath.Classic(players, 7, today);
            Assert.AreEqual(2, d7.returned);
            RetentionMath.Result d30 = RetentionMath.Classic(players, 30, today);
            Assert.AreEqual(5, d30.eligible, "the player of day 120 cannot have had day 30 yet");
            Assert.AreEqual(1, d30.returned);
            Assert.AreEqual(0.2, d30.Rate, 1e-9);
        }

        [Test]
        public void Retention_Rolling_CountsAnyVisitOnOrAfterTheDay()
        {
            var players = new List<PlayerDays> { P(100, 0, 2), P(100, 0, 9), P(100, 0) };
            Assert.AreEqual(1, RetentionMath.Classic(players, 9, 120).returned);
            Assert.AreEqual(1, RetentionMath.Rolling(players, 9, 120).returned);
            Assert.AreEqual(2, RetentionMath.Rolling(players, 2, 120).returned, "day 2 or later: both who came back at all");
            Assert.AreEqual(1, RetentionMath.Classic(players, 2, 120).returned);
        }

        [Test]
        public void Retention_NoPlayersGivesZero_NotNaN()
        {
            RetentionMath.Result r = RetentionMath.Classic(new List<PlayerDays>(), 1, 10);
            Assert.AreEqual(0, r.eligible);
            Assert.AreEqual(0.0, r.Rate);
        }

        [Test]
        public void CohortSize_AndMargin_AreTheStandardNormalApproximation()
        {
            Assert.AreEqual(323, RetentionMath.CohortFor(0.30, 0.05));
            Assert.AreEqual(0.0635, RetentionMath.MarginOfError(0.30, 200), 0.0005);
            Assert.AreEqual(1.0, RetentionMath.MarginOfError(0.3, 0), "no players: no knowledge");
        }

        // ---------------------------------------------------------------- catalogue and plan

        [Test]
        public void Catalogue_HasUniqueNames_RealCounters_AndSnakeCase()
        {
            Assert.AreEqual(AnalyticsCatalog.Events.Count, AnalyticsCatalog.Events.Select(e => e.name).Distinct().Count());
            string[] stats = typeof(StatKeys).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).ToArray();
            foreach (AnalyticsEventDef e in AnalyticsCatalog.Events)
            {
                StringAssert.IsMatch("^[a-z][a-z0-9_]*$", e.name);
                Assert.IsNotEmpty(e.category, e.name);
                if (e.Milestone) { CollectionAssert.Contains(stats, e.counter, e.name); Assert.Greater(e.target, 0, e.name); }
            }
        }

        [Test]
        public void EveryEventTheGuideReports_IsInTheCatalogue()
        {
            Yes();
            var reported = new HashSet<string>();
            var guide = new GuideService(world.Data, tracker, () => world.Clock.Now, () => { }) { Report = (n, d) => reported.Add(n) };
            guide.EnsureStarted(); guide.Advance(); guide.Skip(); guide.Restart(); guide.Skip(); guide.SetTipsEnabled(false); guide.SetTipsEnabled(true);
            guide.Context = new GuideContext { ConstructionIdle = () => true };
            world.Clock.Now += Hour;
            guide.TickTips(); guide.DismissTip(); guide.RegisterSession(world.Clock.Now - 5 * Day); guide.DismissReturn();
            tracker.Add(StatKeys.BuildingUpgrades, 1); tracker.Add(StatKeys.TroopsTrained, 10); tracker.Add(StatKeys.BattlesWon, 1);
            tracker.Add(StatKeys.ResearchCompleted, 1); tracker.Add(StatKeys.MarchesSent, 1);
            guide.Restart(); guide.Advance(); guide.Advance();
            Assert.GreaterOrEqual(reported.Count, 10);
            foreach (string name in reported) Assert.IsTrue(AnalyticsCatalog.Has(name), "the guide reports '" + name + "' but the catalogue does not know it");
        }

        [Test]
        public void ThePlan_NamesEveryEvent_AndTheRetentionTargets()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ANALYTICS_PLAN.md"));
            Assert.IsTrue(File.Exists(path), "ANALYTICS_PLAN.md is missing next to Assets");
            string plan = File.ReadAllText(path);
            foreach (AnalyticsEventDef e in AnalyticsCatalog.Events) StringAssert.Contains("`" + e.name + "`", plan, "the plan does not describe " + e.name);
            foreach (string word in new[] { "D1", "D7", "D30" }) StringAssert.Contains(word, plan);
        }
    }
}

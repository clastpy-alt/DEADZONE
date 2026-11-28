using System.Collections.Generic;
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
    /// <summary>PHASE 06.5: skippable tutorial, contextual tips, welcome-back flow, help catalog.</summary>
    public sealed class GuideServiceTests
    {
        private const long Hour = 3600, Day = 86400;
        private const long Midnight = 1_800_000_000L - 1_800_000_000L % Day;

        private TestWorld world;
        private readonly List<TestWorld> retired = new List<TestWorld>();
        private ProgressTracker tracker;
        private GuideService guide;
        private List<string> reported;
        private int changes;
        private bool builders, storage, rewards, injured, research, march, packReady;
        private int events, mailCount;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            // NUnit reuses one fixture instance for every test: the "what the game says" flags must start false each time.
            builders = storage = rewards = injured = research = march = packReady = false;
            events = mailCount = 0;
            changes = 0;
            world = TestWorld.Create();
            world.Clock.Now = Midnight + 12 * Hour;
            Build();
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (TestWorld old in retired) old.Cleanup();
            retired.Clear();
        }

        private void Build()
        {
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            reported = new List<string>();
            guide = new GuideService(world.Data, tracker, () => world.Clock.Now, () => changes++)
            {
                Report = (name, detail) => reported.Add(string.IsNullOrEmpty(detail) ? name : name + ":" + detail),
                Context = new GuideContext
                {
                    ConstructionIdle = () => builders, StorageNearlyFull = () => storage, RewardsWaiting = () => rewards, InjuredWaiting = () => injured,
                    ResearchIdle = () => research, MarchSlotFree = () => march, ReturnPackReady = () => packReady,
                    RunningEvents = () => events, UnreadMail = () => mailCount
                }
            };
        }

        /// <summary>Simulates closing and reopening the game: save, parse, new services.</summary>
        private void Reload(long advance = 0)
        {
            tracker.Dispose();
            retired.Add(world);
            world = world.Reload(advance);
            Build();
        }

        private void Do(string counter, long amount) => tracker.Add(counter, amount);

        // ---------------------------------------------------------------- tutorial

        [Test]
        public void NewPlayer_StartsTheTutorialAtTheWelcomeStep()
        {
            guide.EnsureStarted();
            Assert.AreEqual(TutorialState.Active, guide.State);
            Assert.AreEqual("welcome", guide.CurrentStep.id);
            Assert.IsTrue(guide.CurrentStep.IsInfo);
            CollectionAssert.Contains(reported, "tutorial_started");
            guide.EnsureStarted();
            Assert.AreEqual(1, reported.Count(r => r == "tutorial_started"), "starting twice does nothing");
        }

        [Test]
        public void VeteranSave_IsMarkedCompleteWithoutAsking()
        {
            Do(StatKeys.BuildingUpgrades, 5);
            guide.EnsureStarted();
            Assert.AreEqual(TutorialState.Completed, guide.State);
            Assert.IsNull(guide.CurrentStep);
            CollectionAssert.Contains(reported, "tutorial_auto_completed");
        }

        [Test]
        public void Steps_AdvanceByThemselves_WhenTheCounterIsReached_AndInfoStepsNeedNext()
        {
            guide.EnsureStarted();
            guide.Refresh();
            Assert.AreEqual(0, guide.StepIndex, "the welcome step waits for Next");
            Assert.IsTrue(guide.Advance());
            Assert.AreEqual("build", guide.CurrentStep.id);
            Assert.IsFalse(guide.Advance(), "a counter step has no Next button");

            Do(StatKeys.BuildingUpgrades, 1);
            guide.Refresh();
            Assert.AreEqual("train", guide.CurrentStep.id);

            Do(StatKeys.TroopsTrained, 9);
            guide.Refresh();
            guide.StepProgress(out long value, out long target);
            Assert.AreEqual(9, value);
            Assert.AreEqual(10, target);
            Assert.AreEqual("train", guide.CurrentStep.id);
            Do(StatKeys.TroopsTrained, 1);
            guide.Refresh();
            Assert.AreEqual("battle", guide.CurrentStep.id);
        }

        [Test]
        public void Steps_AlreadyDone_AreSkippedInOneRefresh_AndTheLastInfoStepCompletes()
        {
            guide.EnsureStarted();
            Do(StatKeys.BuildingUpgrades, 1); Do(StatKeys.TroopsTrained, 10); Do(StatKeys.BattlesWon, 1);
            Do(StatKeys.ResearchCompleted, 1); Do(StatKeys.MarchesSent, 1);
            guide.Advance();
            Assert.AreEqual("events", guide.CurrentStep.id, "five steps were done already");
            Assert.IsTrue(guide.Advance());
            Assert.AreEqual(TutorialState.Completed, guide.State);
            Assert.AreEqual(guide.StepCount, guide.StepIndex);
            Assert.AreEqual(1, reported.Count(r => r == "tutorial_completed"));
        }

        [Test]
        public void Skip_WorksAtAnyStep_RemembersWhere_AndOnlyOnce()
        {
            guide.EnsureStarted();
            guide.Advance();
            Assert.IsTrue(guide.Skip());
            Assert.AreEqual(TutorialState.Skipped, guide.State);
            Assert.IsNull(guide.CurrentStep);
            CollectionAssert.Contains(reported, "tutorial_skipped:build");
            Assert.IsFalse(guide.Skip(), "nothing to skip any more");
            guide.Refresh();
            Do(StatKeys.BuildingUpgrades, 1);
            guide.Refresh();
            Assert.AreEqual(TutorialState.Skipped, guide.State, "a skipped tutorial stays skipped");
        }

        [Test]
        public void Restart_WatchesItAgainFromTheStart_AndCountsRestarts()
        {
            guide.EnsureStarted();
            guide.Skip();
            guide.Restart();
            Assert.AreEqual(TutorialState.Active, guide.State);
            Assert.AreEqual(0, guide.StepIndex);
            Assert.AreEqual(1, guide.RestartCount);
            CollectionAssert.Contains(reported, "tutorial_restarted");

            Do(StatKeys.BuildingUpgrades, 1);
            guide.Advance();
            Assert.AreEqual("train", guide.CurrentStep.id, "steps the player already did go by at once");
        }

        [Test]
        public void TutorialProgress_SurvivesReload()
        {
            guide.EnsureStarted();
            guide.Advance();
            Do(StatKeys.BuildingUpgrades, 1);
            guide.Refresh();
            Reload(Hour);
            Assert.AreEqual(TutorialState.Active, guide.State);
            Assert.AreEqual("train", guide.CurrentStep.id);
            guide.EnsureStarted();
            Assert.AreEqual("train", guide.CurrentStep.id, "a reload never restarts the tutorial");
        }

        [Test]
        public void Ensure_RepairsBrokenGuideData()
        {
            world.Data.progress.guide = null;
            GuideService.Ensure(world.Data);
            Assert.IsNotNull(world.Data.progress.guide);
            world.Data.progress.guide.seenTips = new List<string> { "mail", "ghost" };
            world.Data.progress.guide.tutorialState = 99;
            world.Data.progress.guide.tutorialStep = -3;
            GuideService.Ensure(world.Data);
            CollectionAssert.AreEqual(new[] { "mail" }, world.Data.progress.guide.seenTips, "unknown tips are dropped");
            Assert.AreEqual((int)TutorialState.NotStarted, world.Data.progress.guide.tutorialState);
            Assert.AreEqual(0, world.Data.progress.guide.tutorialStep);
        }

        // ---------------------------------------------------------------- tips

        private void FinishTutorial() { guide.EnsureStarted(); guide.Skip(); }

        [Test]
        public void Tips_NeverShowDuringTheTutorial_OrBeforeItStarted()
        {
            builders = true;
            Assert.IsNull(guide.TickTips(), "not started");
            guide.EnsureStarted();
            Assert.IsNull(guide.TickTips(), "tutorial active");
            guide.Skip();
            Assert.AreEqual("builders_idle", guide.TickTips().id);
        }

        [Test]
        public void Tip_ShowsOnce_IsSpacedOut_AndKeepsOneAtATime()
        {
            FinishTutorial();
            builders = true; storage = true;
            TipDef first = guide.TickTips();
            Assert.AreEqual("builders_idle", first.id);
            Assert.AreSame(first, guide.TickTips(), "the same tip stays until dismissed");
            guide.DismissTip();
            Assert.IsNull(guide.ActiveTip);

            Assert.IsNull(guide.TickTips(), "too soon after the last tip");
            world.Clock.Now += GuideService.TipGapSeconds;
            Assert.AreEqual("storage_full", guide.TickTips().id, "the tip that was seen is not repeated");
            guide.DismissTip();
            world.Clock.Now += GuideService.TipGapSeconds;
            Assert.IsNull(guide.TickTips(), "every applicable tip was shown");
            CollectionAssert.AreEqual(new[] { "builders_idle", "storage_full" }, guide.SeenTips);
        }

        [Test]
        public void Tip_IsWithdrawnWhenItNoLongerApplies()
        {
            FinishTutorial();
            builders = true;
            Assert.IsNotNull(guide.TickTips());
            builders = false;
            Assert.IsNull(guide.TickTips());
            Assert.IsNull(guide.ActiveTip);
        }

        [Test]
        public void Tips_AreLimitedPerDay_AndTheCounterResetsTomorrow()
        {
            FinishTutorial();
            builders = storage = rewards = injured = true;
            for (int i = 0; i < GuideService.MaxTipsPerDay; i++)
            {
                Assert.IsNotNull(guide.TickTips(), "tip " + i);
                guide.DismissTip();
                world.Clock.Now += GuideService.TipGapSeconds;
            }
            Assert.IsNull(guide.TickTips(), "the daily limit is reached");
            world.Clock.Now = Midnight + Day + Hour;
            Assert.AreEqual("hospital", guide.TickTips().id, "a new day, the next unseen tip");
        }

        [Test]
        public void Tips_CanBeSwitchedOff_AndShownAgain()
        {
            FinishTutorial();
            builders = true;
            guide.TickTips();
            guide.SetTipsEnabled(false);
            Assert.IsNull(guide.ActiveTip, "a showing tip disappears");
            world.Clock.Now += Hour;
            Assert.IsNull(guide.TickTips());
            guide.SetTipsEnabled(true);
            Assert.IsNull(guide.TickTips(), "the builders tip was already seen");
            guide.ResetTips();
            Assert.AreEqual("builders_idle", guide.TickTips().id, "after a reset it may show again");
        }

        [Test]
        public void Tips_SurviveReload_SoTheyAreNotRepeated()
        {
            FinishTutorial();
            builders = true;
            guide.TickTips();
            guide.DismissTip();
            Reload(Hour);
            Assert.IsNull(guide.TickTips());
            CollectionAssert.AreEqual(new[] { "builders_idle" }, guide.SeenTips);
        }

        [Test]
        public void Tip_MailIsDrivenByTheUnreadCount()
        {
            FinishTutorial();
            mailCount = 0;
            Assert.IsNull(guide.TickTips());
            mailCount = 2;
            Assert.AreEqual("mail", guide.TickTips().id);
        }

        // ---------------------------------------------------------------- welcome back

        [Test]
        public void ReturnBrief_AppearsAfterThreeDaysAway_OncePerDay()
        {
            long now = world.Clock.Now;
            guide.RegisterSession(0);
            Assert.IsFalse(guide.ReturnPending, "first ever login");
            guide.RegisterSession(now - 2 * Day);
            Assert.IsFalse(guide.ReturnPending, "two days is not a long break");

            guide.RegisterSession(now - 5 * Day);
            Assert.IsTrue(guide.ReturnPending);
            Assert.AreEqual(5, guide.Brief().awayDays);
            CollectionAssert.Contains(reported, "return_brief:5");

            guide.DismissReturn();
            Assert.IsFalse(guide.ReturnPending);
            guide.RegisterSession(now - 5 * Day);
            Assert.IsFalse(guide.ReturnPending, "once per day");
            world.Clock.Now += Day;
            guide.RegisterSession(now - 5 * Day);
            Assert.IsTrue(guide.ReturnPending, "a new day may show it again");
        }

        [Test]
        public void ReturnBrief_ReportsPackEventsMailAndUnfinishedGuide()
        {
            packReady = true; events = 2; mailCount = 3;
            guide.EnsureStarted();
            guide.RegisterSession(world.Clock.Now - 9 * Day);
            ReturnBrief brief = guide.Brief();
            Assert.IsTrue(brief.returnPackReady);
            Assert.AreEqual(2, brief.runningEvents);
            Assert.AreEqual(3, brief.unreadMail);
            Assert.IsTrue(brief.tutorialUnfinished);

            packReady = false; events = 0; mailCount = 0;
            guide.Skip(); // skipped still counts as unfinished: the screen offers the guide again
            Assert.IsTrue(guide.Brief().tutorialUnfinished);
        }

        [Test]
        public void ReturnBrief_SurvivesReload_UntilTheCommanderDismissesIt()
        {
            guide.RegisterSession(world.Clock.Now - 4 * Day);
            Reload(Hour);
            Assert.IsTrue(guide.ReturnPending);
            Assert.AreEqual(4, guide.Brief().awayDays);
            guide.DismissReturn();
            Reload(Hour);
            Assert.IsFalse(guide.ReturnPending);
        }

        [Test]
        public void ReturnBrief_CanBeOpenedAgainFromHelp()
        {
            guide.ShowReturnBrief();
            Assert.IsTrue(guide.ReturnPending);
            Assert.GreaterOrEqual(guide.Brief().awayDays, 1);
        }

        [Test]
        public void ReturnPack_UsesTheRealDailyService()
        {
            world.Clock.Now = Midnight + 40 * Day;
            var daily = new DailyRewardService(world.Data, tracker, () => world.Clock.Now, () => { });
            daily.RegisterLogin(Midnight + 10 * Day); // 30 days away
            guide.Context.ReturnPackReady = () => daily.CanClaimReturn;
            guide.RegisterSession(Midnight + 10 * Day);
            Assert.IsTrue(guide.Brief().returnPackReady);
            long before = world.Get(ResourceType.Gold);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimReturn());
            Assert.Greater(world.Get(ResourceType.Gold), before);
            Assert.IsFalse(guide.Brief().returnPackReady, "claimed once");
        }

        // ---------------------------------------------------------------- catalog

        [Test]
        public void Catalog_HasUniqueIdsAndEveryTextInBothLanguages()
        {
            Assert.AreEqual(GuideCatalog.Steps.Count, GuideCatalog.Steps.Select(s => s.id).Distinct().Count());
            Assert.AreEqual(GuideCatalog.Tips.Count, GuideCatalog.Tips.Select(t => t.id).Distinct().Count());
            Assert.AreEqual(GuideCatalog.Topics.Count, GuideCatalog.Topics.Select(t => t.id).Distinct().Count());
            foreach (TutorialStepDef s in GuideCatalog.Steps) { Assert.IsTrue(Loc.Has(s.TitleKey), s.id); Assert.IsTrue(Loc.Has(s.BodyKey), s.id); }
            foreach (TipDef t in GuideCatalog.Tips) { Assert.IsTrue(Loc.Has(t.TitleKey), t.id); Assert.IsTrue(Loc.Has(t.BodyKey), t.id); }
            foreach (HelpTopicDef t in GuideCatalog.Topics) { Assert.IsTrue(Loc.Has(t.TitleKey), t.id); Assert.IsTrue(Loc.Has(t.BodyKey), t.id); }
            foreach (string key in new[] { "guide.step", "guide.next", "guide.open", "guide.skip", "guide.progress", "guide.done", "guide.skipped", "guide.tip.gotit", "guide.tip.off", "guide.tip.label",
                "help.title", "help.tutorial", "help.tips", "help.topics", "help.welcomeback", "return.title", "return.away", "return.pack", "return.claim", "return.events", "return.mail", "return.guide", "return.continue", "return.help" })
                Assert.IsTrue(Loc.Has(key), key);
        }

        [Test]
        public void Catalog_CounterStepsUseRealStatKeys_AndTabsExist()
        {
            string[] stats = typeof(StatKeys).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).ToArray();
            foreach (TutorialStepDef s in GuideCatalog.Steps)
            {
                if (!s.IsInfo) { CollectionAssert.Contains(stats, s.counter, s.id); Assert.Greater(s.target, 0, s.id); }
                if (!string.IsNullOrEmpty(s.tab)) Assert.IsTrue(System.Enum.TryParse(s.tab, out Deadzone.UI.MilitaryPanel.Tab _), s.id + " -> " + s.tab);
            }
            Assert.IsTrue(GuideCatalog.Steps.Last().IsInfo, "the tutorial ends on an informational step");
        }

        [Test]
        public void Overlay_OnlySpeaksInTheBaseAndWorldMap()
        {
            Assert.IsTrue(Deadzone.UI.GuideOverlay.ShowsInScene(SceneNames.Base));
            Assert.IsTrue(Deadzone.UI.GuideOverlay.ShowsInScene(SceneNames.WorldMap));
            Assert.IsFalse(Deadzone.UI.GuideOverlay.ShowsInScene(SceneNames.MainMenu), "no tips over the main menu");
            Assert.IsFalse(Deadzone.UI.GuideOverlay.ShowsInScene(SceneNames.Bootstrap));
            Assert.IsFalse(Deadzone.UI.GuideOverlay.ShowsInScene(SceneNames.Battle), "no tips in the middle of a fight");
            Assert.IsFalse(Deadzone.UI.GuideOverlay.ShowsInScene(""));
        }

        [Test]
        public void ProgressSave_RoundTripsGuide_AndOldSavesGetDefaults()
        {
            guide.EnsureStarted();
            string json = JsonUtility.ToJson(world.Data);
            PlayerData back = JsonUtility.FromJson<PlayerData>(json);
            Assert.AreEqual((int)TutorialState.Active, back.progress.guide.tutorialState);
            back.progress.guide = null;
            ProgressTracker.Ensure(back);
            Assert.IsNotNull(back.progress.guide);
            Assert.IsTrue(back.progress.guide.tipsEnabled);
        }
    }
}

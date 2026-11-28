using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;

namespace Deadzone.Progress
{
    /// <summary>Explicit values: never renumber (saved).</summary>
    public enum TutorialState { NotStarted = 0, Active = 1, Skipped = 2, Completed = 3 }

    [Serializable]
    public sealed class GuideSaveData
    {
        public int tutorialState;          // TutorialState
        public int tutorialStep;
        public long tutorialStartUtc, tutorialEndUtc;
        public int restartCount;
        public bool tipsEnabled = true;
        public List<string> seenTips = new List<string>();
        public string activeTip = "";
        public long lastTipUtc;
        public long tipDay = -1;           // UTC day the daily tip counter belongs to
        public int tipsToday;
        public bool returnPending;
        public int returnAwayDays;
        public long lastReturnDay = -1;
    }

    /// <summary>One step of the first-time tutorial. A step with no counter is informational and moves on when the player presses Next.</summary>
    public sealed class TutorialStepDef
    {
        public string id;
        public string counter;     // StatKeys value, null for an informational step
        public long target;
        public string tab;         // name of the panel tab that helps with this step ("" = the base view)
        public string TitleKey => "guide.step." + id + ".title";
        public string BodyKey => "guide.step." + id + ".body";
        public bool IsInfo => string.IsNullOrEmpty(counter);
    }

    /// <summary>What the game says about itself right now. Plain delegates, so the guide rules can be tested without a running game.</summary>
    public sealed class GuideContext
    {
        public Func<bool> ConstructionIdle, ResearchIdle, StorageNearlyFull, RewardsWaiting, InjuredWaiting, MarchSlotFree, ReturnPackReady;
        public Func<int> RunningEvents, UnreadMail;

        public static bool Yes(Func<bool> f) => f != null && f();
        public static int Count(Func<int> f) => f == null ? 0 : f();
    }

    public sealed class TipDef
    {
        public string id;
        public Func<GuideContext, bool> when;
        public string TitleKey => "guide.tip." + id + ".title";
        public string BodyKey => "guide.tip." + id + ".body";
    }

    public sealed class HelpTopicDef
    {
        public string id;
        public string TitleKey => "help." + id + ".title";
        public string BodyKey => "help." + id + ".body";
    }

    public static class GuideCatalog
    {
        public static readonly IReadOnlyList<TutorialStepDef> Steps = new List<TutorialStepDef>
        {
            new TutorialStepDef { id = "welcome", tab = "" },
            new TutorialStepDef { id = "build", counter = StatKeys.BuildingUpgrades, target = 1, tab = "" },
            new TutorialStepDef { id = "train", counter = StatKeys.TroopsTrained, target = 10, tab = "Troops" },
            new TutorialStepDef { id = "battle", counter = StatKeys.BattlesWon, target = 1, tab = "Battle" },
            new TutorialStepDef { id = "research", counter = StatKeys.ResearchCompleted, target = 1, tab = "Research" },
            new TutorialStepDef { id = "march", counter = StatKeys.MarchesSent, target = 1, tab = "Map" },
            new TutorialStepDef { id = "events", tab = "Events" }
        };

        public static readonly IReadOnlyList<TipDef> Tips = new List<TipDef>
        {
            new TipDef { id = "builders_idle", when = c => GuideContext.Yes(c.ConstructionIdle) },
            new TipDef { id = "storage_full", when = c => GuideContext.Yes(c.StorageNearlyFull) },
            new TipDef { id = "rewards", when = c => GuideContext.Yes(c.RewardsWaiting) },
            new TipDef { id = "hospital", when = c => GuideContext.Yes(c.InjuredWaiting) },
            new TipDef { id = "research_idle", when = c => GuideContext.Yes(c.ResearchIdle) },
            new TipDef { id = "march_free", when = c => GuideContext.Yes(c.MarchSlotFree) },
            new TipDef { id = "mail", when = c => GuideContext.Count(c.UnreadMail) > 0 }
        };

        public static readonly IReadOnlyList<HelpTopicDef> Topics = new List<HelpTopicDef>
        {
            new HelpTopicDef { id = "base" }, new HelpTopicDef { id = "troops" }, new HelpTopicDef { id = "research" }, new HelpTopicDef { id = "world" },
            new HelpTopicDef { id = "events" }, new HelpTopicDef { id = "mail" }, new HelpTopicDef { id = "daily" }, new HelpTopicDef { id = "alliance" }
        };

        public static TipDef GetTip(string id) { foreach (TipDef t in Tips) if (t.id == id) return t; return null; }
    }

    /// <summary>What the welcome-back screen shows.</summary>
    public sealed class ReturnBrief
    {
        public int awayDays;
        public bool returnPackReady;
        public int runningEvents;
        public int unreadMail;
        public bool tutorialUnfinished;
    }

    /// <summary>
    /// Player guide: a skippable first-time tutorial (resumable, restartable from Help), contextual tips (once each, spaced out, never during the tutorial,
    /// withdrawn when no longer true) and the welcome-back flow after a few days away. Rules live here; the overlay and the Help tab only display them.
    /// </summary>
    public sealed class GuideService
    {
        public const int ReturnBriefAfterDays = 3;
        public const long TipGapSeconds = 180;
        public const int MaxTipsPerDay = 3;

        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public GuideContext Context { get; set; } = new GuideContext();
        /// <summary>Optional measurement hook (PHASE 06.6): event name and a short detail.</summary>
        public Action<string, string> Report { get; set; }

        public GuideService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
            Ensure(data);
        }

        public static void Ensure(PlayerData d)
        {
            if (d.progress == null) d.progress = new ProgressSaveData();
            if (d.progress.guide == null) d.progress.guide = new GuideSaveData();
            GuideSaveData g = d.progress.guide;
            if (g.seenTips == null) g.seenTips = new List<string>();
            if (g.activeTip == null) g.activeTip = "";
            if (g.tutorialStep < 0) g.tutorialStep = 0;
            if (g.tutorialState < 0 || g.tutorialState > (int)TutorialState.Completed) g.tutorialState = (int)TutorialState.NotStarted;
            g.seenTips.RemoveAll(id => GuideCatalog.GetTip(id) == null);
        }

        private GuideSaveData G => data.progress.guide;
        private void Changed() => onChanged?.Invoke();
        private void Say(string name, string detail = "") => Report?.Invoke(name, detail);

        // ------------------------------------------------------------------ tutorial

        public TutorialState State => (TutorialState)G.tutorialState;
        public int StepIndex => G.tutorialStep;
        public int StepCount => GuideCatalog.Steps.Count;
        public int RestartCount => G.restartCount;
        public TutorialStepDef CurrentStep => State == TutorialState.Active && G.tutorialStep < StepCount ? GuideCatalog.Steps[G.tutorialStep] : null;

        /// <summary>Progress of the current counter step (value is capped at the target).</summary>
        public void StepProgress(out long value, out long target)
        {
            TutorialStepDef step = CurrentStep;
            target = step == null || step.IsInfo ? 0 : step.target;
            value = step == null || step.IsInfo ? 0 : Math.Min(target, tracker.Get(step.counter));
        }

        /// <summary>
        /// Starts the tutorial for a brand-new player. A player who has clearly played already (old save) gets it marked complete without being asked.
        /// Does nothing once it has been started, skipped or finished.
        /// </summary>
        public void EnsureStarted()
        {
            if (State != TutorialState.NotStarted) return;
            bool veteran = tracker.Get(StatKeys.BuildingUpgrades) >= 3 || tracker.Get(StatKeys.TroopsTrained) >= 10 || tracker.Get(StatKeys.LoginDays) >= 4;
            G.tutorialStartUtc = now();
            if (veteran)
            {
                G.tutorialState = (int)TutorialState.Completed;
                G.tutorialEndUtc = now();
                Say("tutorial_auto_completed");
            }
            else
            {
                G.tutorialState = (int)TutorialState.Active;
                G.tutorialStep = 0;
                Say("tutorial_started");
            }
            Changed();
        }

        /// <summary>Moves past every counter step the player has already done. Call often; it is cheap. Informational steps wait for Advance.</summary>
        public void Refresh()
        {
            if (State != TutorialState.Active) return;
            bool moved = false;
            while (G.tutorialStep < StepCount)
            {
                TutorialStepDef step = GuideCatalog.Steps[G.tutorialStep];
                if (step.IsInfo || tracker.Get(step.counter) < step.target) break;
                Say("tutorial_step", step.id);
                G.tutorialStep++;
                moved = true;
            }
            if (G.tutorialStep >= StepCount) Complete();
            else if (moved) Changed();
        }

        /// <summary>The Next button of an informational step.</summary>
        public bool Advance()
        {
            TutorialStepDef step = CurrentStep;
            if (step == null || !step.IsInfo) return false;
            Say("tutorial_step", step.id);
            G.tutorialStep++;
            if (G.tutorialStep >= StepCount) Complete(); else { Changed(); Refresh(); }
            return true;
        }

        private void Complete()
        {
            G.tutorialStep = StepCount;
            G.tutorialState = (int)TutorialState.Completed;
            G.tutorialEndUtc = now();
            Say("tutorial_completed");
            Changed();
        }

        /// <summary>The Skip button. Allowed at any step; remembers which step the player left at.</summary>
        public bool Skip()
        {
            if (State != TutorialState.Active) return false;
            Say("tutorial_skipped", CurrentStep != null ? CurrentStep.id : "");
            G.tutorialState = (int)TutorialState.Skipped;
            G.tutorialEndUtc = now();
            Changed();
            return true;
        }

        /// <summary>Watch it again from Help. Rewards are not paid twice (they belong to the tutorial quests, which stay claimed).</summary>
        public void Restart()
        {
            G.tutorialState = (int)TutorialState.Active;
            G.tutorialStep = 0;
            G.tutorialStartUtc = now();
            G.tutorialEndUtc = 0;
            G.restartCount++;
            G.activeTip = "";
            Say("tutorial_restarted");
            Changed();
        }

        // ------------------------------------------------------------------ tips

        public bool TipsEnabled => G.tipsEnabled;
        public IReadOnlyList<string> SeenTips => G.seenTips;
        public TipDef ActiveTip => string.IsNullOrEmpty(G.activeTip) ? null : GuideCatalog.GetTip(G.activeTip);

        /// <summary>Picks the next tip when its time has come and withdraws one that no longer applies. Returns the tip now showing.</summary>
        public TipDef TickTips()
        {
            long t = now();
            TipDef active = ActiveTip;
            if (active != null)
            {
                if (State == TutorialState.Active || !G.tipsEnabled || !active.when(Context)) { G.activeTip = ""; Changed(); }
                else return active;
            }
            else if (!string.IsNullOrEmpty(G.activeTip)) { G.activeTip = ""; Changed(); }

            if (State == TutorialState.Active || State == TutorialState.NotStarted || !G.tipsEnabled) return null;
            if (t - G.lastTipUtc < TipGapSeconds && G.lastTipUtc > 0) return null;
            long today = ProgressTracker.DayIndex(t);
            if (G.tipDay != today) { G.tipDay = today; G.tipsToday = 0; }
            if (G.tipsToday >= MaxTipsPerDay) return null;

            foreach (TipDef tip in GuideCatalog.Tips)
            {
                if (G.seenTips.Contains(tip.id) || !tip.when(Context)) continue;
                G.seenTips.Add(tip.id);
                G.activeTip = tip.id;
                G.lastTipUtc = t;
                G.tipsToday++;
                Say("tip_shown", tip.id);
                Changed();
                return tip;
            }
            return null;
        }

        public void DismissTip()
        {
            if (string.IsNullOrEmpty(G.activeTip)) return;
            Say("tip_dismissed", G.activeTip);
            G.activeTip = "";
            Changed();
        }

        public void SetTipsEnabled(bool enabled)
        {
            G.tipsEnabled = enabled;
            if (!enabled) G.activeTip = "";
            Say(enabled ? "tips_on" : "tips_off");
            Changed();
        }

        /// <summary>Help > "show tips again": every tip may appear once more.</summary>
        public void ResetTips()
        {
            G.seenTips.Clear();
            G.activeTip = "";
            G.lastTipUtc = 0;
            Changed();
        }

        // ------------------------------------------------------------------ welcome back

        /// <summary>Called once per session start with the time of the previous login (0 = first ever). Three or more days away prepares the welcome-back screen once per day.</summary>
        public void RegisterSession(long previousLoginUtc)
        {
            if (previousLoginUtc <= 0) return;
            long today = ProgressTracker.DayIndex(now());
            long gap = today - ProgressTracker.DayIndex(previousLoginUtc);
            if (gap < ReturnBriefAfterDays || G.lastReturnDay == today) return;
            G.returnPending = true;
            G.returnAwayDays = (int)Math.Min(gap, 3650);
            G.lastReturnDay = today;
            Say("return_brief", G.returnAwayDays.ToString());
            Changed();
        }

        public bool ReturnPending => G.returnPending;

        public ReturnBrief Brief() => new ReturnBrief
        {
            awayDays = Math.Max(1, G.returnAwayDays),
            returnPackReady = GuideContext.Yes(Context.ReturnPackReady),
            runningEvents = GuideContext.Count(Context.RunningEvents),
            unreadMail = GuideContext.Count(Context.UnreadMail),
            tutorialUnfinished = State != TutorialState.Completed
        };

        public void DismissReturn()
        {
            if (!G.returnPending) return;
            G.returnPending = false;
            Say("return_dismissed");
            Changed();
        }

        /// <summary>Help > "welcome-back summary": shows the screen again with today's numbers.</summary>
        public void ShowReturnBrief()
        {
            G.returnPending = true;
            if (G.returnAwayDays < 1) G.returnAwayDays = 1;
            Changed();
        }
    }
}

using System;
using Deadzone.Shop;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.SaveSystem;
namespace Deadzone.Progress
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum QuestCategory { MainStory = 0, ChapterMission = 1, Daily = 2, Weekly = 3, Side = 4, Achievement = 5, Tutorial = 6 }
    public sealed class QuestDefinition
    {
        public string id;
        public QuestCategory category;
        public string counter;
        public long target;
        public List<ResourceAmount> rewards = new List<ResourceAmount>();
        /// <summary>Main story and tutorial quests unlock one after another (the previous id must be claimed).</summary>
        public string requires;
        public string grantsTitle;
        public string nameKey => "quest." + id;
    }
    public static class QuestCatalog
    {
        private static List<QuestDefinition> all;
        public static IReadOnlyList<QuestDefinition> All { get { Ensure(); return all; } }
        public static QuestDefinition Get(string id)
        {
            Ensure();
            return all.Find(q => q.id == id);
        }
        /// <summary>Battle Chips every daily quest pays on top of its own reward (design seed).</summary>
        public const long DailyBattleChips = 5;

        private static QuestDefinition Q(QuestCategory category, string id, string counter, long target, ResourceType type, long amount, string requires = null, string title = null)
        {
            var q = new QuestDefinition { id = id, category = category, counter = counter, target = target, requires = requires, grantsTitle = title };
            q.rewards.Add(new ResourceAmount { type = type, amount = amount });
            if (category == QuestCategory.Daily) q.rewards.Add(new ResourceAmount { type = ResourceType.BattleChip, amount = DailyBattleChips });
            return q;
        }
        private static void Ensure()
        {
            if (all != null) return;
            all = new List<QuestDefinition>
            {
                // Tutorial (chained)
                Q(QuestCategory.Tutorial, "tut_upgrade", StatKeys.BuildingUpgrades, 1, ResourceType.Gold, 500),
                Q(QuestCategory.Tutorial, "tut_train", StatKeys.TroopsTrained, 10, ResourceType.Food, 500, "tut_upgrade"),
                Q(QuestCategory.Tutorial, "tut_battle", StatKeys.BattlesWon, 1, ResourceType.Steel, 500, "tut_train"),
                // Main story (chained)
                Q(QuestCategory.MainStory, "main_1", StatKeys.BuildingUpgrades, 3, ResourceType.Gold, 1000),
                Q(QuestCategory.MainStory, "main_2", StatKeys.TroopsTrained, 50, ResourceType.Steel, 1000, "main_1"),
                Q(QuestCategory.MainStory, "main_3", StatKeys.BattlesWon, 5, ResourceType.Gold, 20, "main_2"),
                Q(QuestCategory.MainStory, "main_4", StatKeys.ResourcesGathered, 5000, ResourceType.Gold, 2000, "main_3"),
                Q(QuestCategory.MainStory, "main_5", StatKeys.ResearchCompleted, 3, ResourceType.Gold, 40, "main_4"),
                Q(QuestCategory.MainStory, "main_6", StatKeys.FuelRunsDelivered, 1, ResourceType.Steel, 1500, "main_5"),
                // Chapter missions
                Q(QuestCategory.ChapterMission, "chap_1_kill", StatKeys.ZombiesKilled, 100, ResourceType.Food, 1500),
                Q(QuestCategory.ChapterMission, "chap_1_power", StatKeys.PowerPeak, 2000, ResourceType.Gold, 1500),
                Q(QuestCategory.ChapterMission, "chap_2_kill", StatKeys.ZombiesKilled, 500, ResourceType.Steel, 3000, "chap_1_kill"),
                Q(QuestCategory.ChapterMission, "chap_2_power", StatKeys.PowerPeak, 10000, ResourceType.Gold, 30, "chap_1_power"),
                // ------------------------------------------------------------------ Daily (10 görev — HQ seviyesine göre hedefler DailyQuestScaling.Scale() ile ölçeklenir)
                Q(QuestCategory.Daily, "daily_battles",    StatKeys.BattlesWon,         3,    ResourceType.Gold,  300),
                Q(QuestCategory.Daily, "daily_train",      StatKeys.TroopsTrained,       20,   ResourceType.Food,  300),
                Q(QuestCategory.Daily, "daily_upgrade",    StatKeys.BuildingUpgrades,    1,    ResourceType.Steel, 300),
                Q(QuestCategory.Daily, "daily_gather",     StatKeys.ResourcesGathered,   1000, ResourceType.Fuel,  200),
                Q(QuestCategory.Daily, "daily_convoy",     StatKeys.FuelRunsDelivered,   1,    ResourceType.Gold,  400),
                Q(QuestCategory.Daily, "daily_kill",       StatKeys.ZombiesKilled,       10,   ResourceType.Steel, 350),
                Q(QuestCategory.Daily, "daily_research",   StatKeys.ResearchCompleted,   1,    ResourceType.Gold,  500),
                Q(QuestCategory.Daily, "daily_march",      StatKeys.MarchesSent,         1,    ResourceType.Food,  250),
                Q(QuestCategory.Daily, "daily_hero",       StatKeys.HeroLevelUps,        1,    ResourceType.Gold,  450),
                Q(QuestCategory.Daily, "daily_radar",      StatKeys.RadarMissions,       1,    ResourceType.Gold,  600),
                // Weekly
                Q(QuestCategory.Weekly, "weekly_kill", StatKeys.ZombiesKilled, 300, ResourceType.Gold, 20),
                Q(QuestCategory.Weekly, "weekly_radar", StatKeys.RadarMissions, 5, ResourceType.Gold, 2000),
                Q(QuestCategory.Weekly, "weekly_research", StatKeys.ResearchCompleted, 2, ResourceType.Gold, 20),
                // Side
                Q(QuestCategory.Side, "side_marches", StatKeys.MarchesSent, 5, ResourceType.Gold, 1000),
                Q(QuestCategory.Side, "side_defend", StatKeys.FuelThreatsDefended, 1, ResourceType.Gold, 1200),
                Q(QuestCategory.Side, "side_heroes", StatKeys.HeroLevelUps, 3, ResourceType.Steel, 1000),
                // Achievements (title rewards)
                Q(QuestCategory.Achievement, "ach_zombies", StatKeys.ZombiesKilled, 1000, ResourceType.Gold, 50, null, "slayer"),
                Q(QuestCategory.Achievement, "ach_power", StatKeys.PowerPeak, 50000, ResourceType.Gold, 100, null, "warlord"),
                Q(QuestCategory.Achievement, "ach_builder", StatKeys.BuildingUpgrades, 25, ResourceType.Gold, 50, null, "builder"),
                Q(QuestCategory.Achievement, "ach_login", StatKeys.LoginDays, 7, ResourceType.Gold, 30, null, "veteran")
            };
        }
    }
    public enum QuestClaimResult { Success, UnknownQuest, Locked, NotComplete, AlreadyClaimed, NoRoom }
    public struct QuestView
    {
        public QuestDefinition definition;
        public long progress;
        public bool locked;
        public bool claimed;
        public bool Complete => progress >= definition.target;
        public bool Claimable => !locked && !claimed && Complete;
    }
    /// <summary>Quest progress from real counters; daily and weekly quests restart every UTC day/week. Rewards are claimed once.</summary>
    public sealed class QuestService
    {
        private readonly PlayerData data;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;
        public Deadzone.Inventory.InventoryService Inventory { get; set; }
        public static int AbilityBooksFor(QuestDefinition quest) => quest.id == "daily_battles" ? 3 : quest.id == "side_marches" ? 5 : 0;
        public QuestService(PlayerData data, ProgressTracker tracker, Func<long> utcNow, Action onChanged)
        {
            this.data = data;
            this.tracker = tracker;
            this.now = utcNow;
            this.onChanged = onChanged;
        }
        private long PeriodOf(QuestDefinition q)
        {
            if (q.category == QuestCategory.Daily) return ProgressTracker.DayIndex(now());
            if (q.category == QuestCategory.Weekly) return ProgressTracker.WeekIndex(now());
            return 0;
        }
        private bool IsPeriodic(QuestDefinition q) => q.category == QuestCategory.Daily || q.category == QuestCategory.Weekly;
        /// <summary>The saved state of a quest, rolled over to the current period (new baseline, reward available again).</summary>
        private QuestStateData State(QuestDefinition q)
        {
            QuestStateData s = data.progress.quests.Find(x => x.questId == q.id);
            long period = PeriodOf(q);
            if (s == null)
            {
                s = new QuestStateData { questId = q.id, periodId = period, baseline = IsPeriodic(q) ? tracker.Get(q.counter) : 0, started = true };
                data.progress.quests.Add(s);
            }
            else if (IsPeriodic(q) && s.periodId != period)
            {
                s.periodId = period;
                s.baseline = tracker.Get(q.counter);
                s.claimed = false;
            }
            return s;
        }
        /// <summary>Rolls every periodic quest to the current day/week. Called at start-up and from Tick.</summary>
        public void Refresh()
        {
            foreach (QuestDefinition q in QuestCatalog.All) if (IsPeriodic(q)) State(q);
        }
        public QuestView View(QuestDefinition q)
        {
            QuestStateData s = State(q);
            bool locked = !string.IsNullOrEmpty(q.requires) && !(data.progress.quests.Find(x => x.questId == q.requires)?.claimed ?? false);
            long progress = q.counter == StatKeys.PowerPeak ? tracker.Get(q.counter) : Math.Max(0, tracker.Get(q.counter) - s.baseline);
            return new QuestView { definition = q, progress = Math.Min(progress, q.target), locked = locked, claimed = s.claimed };
        }
        public List<QuestView> List(QuestCategory category)
        {
            var list = new List<QuestView>();
            foreach (QuestDefinition q in QuestCatalog.All) if (q.category == category) list.Add(View(q));
            return list;
        }
        /// <summary>The quest a new player should do next: the first unclaimed tutorial quest, then the first unclaimed main-story quest. Null when both are done.</summary>
        public QuestView? NextGoal()
        {
            foreach (QuestCategory category in new[] { QuestCategory.Tutorial, QuestCategory.MainStory })
            {
                foreach (QuestDefinition q in QuestCatalog.All)
                {
                    if (q.category != category) continue;
                    QuestView view = View(q);
                    if (!view.claimed && !view.locked) return view;
                }
            }
            return null;
        }
        public int ClaimableCount()
        {
            int n = 0;
            foreach (QuestDefinition q in QuestCatalog.All) if (View(q).Claimable) n++;
            return n;
        }
        public QuestClaimResult Claim(string questId)
        {
            QuestDefinition q = QuestCatalog.Get(questId);
            if (q == null) return QuestClaimResult.UnknownQuest;
            QuestView view = View(q);
            if (view.claimed) return QuestClaimResult.AlreadyClaimed;
            if (view.locked) return QuestClaimResult.Locked;
            if (!view.Complete) return QuestClaimResult.NotComplete;
            if (!tracker.CanReceive(q.rewards)) return QuestClaimResult.NoRoom;
            int books = AbilityBooksFor(q);
            if (books > 0)
            {
                if (Inventory == null) return QuestClaimResult.NoRoom;
                var item = Inventory.GetDefinition(Deadzone.Heroes.HeroProgressionService.AbilityBookId);
                if (item == null || Inventory.Count(item.itemId) > item.maxStack - books) return QuestClaimResult.NoRoom;
            }
            tracker.Grant(q.rewards);
            if (books > 0)
            {
                int added = Inventory.Add(Deadzone.Heroes.HeroProgressionService.AbilityBookId, books);
                if (added < books) return QuestClaimResult.NoRoom;
            }
            State(q).claimed = true; // marked after paying: a second call is rejected
            GameStats.Add(VipService.ExperienceStat, 10);
            if (!string.IsNullOrEmpty(q.grantsTitle) && !data.progress.profile.unlockedTitles.Contains(q.grantsTitle))
                data.progress.profile.unlockedTitles.Add(q.grantsTitle);
            onChanged?.Invoke();
            return QuestClaimResult.Success;
        }
    }
}

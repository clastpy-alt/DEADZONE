using System.Linq;
using Deadzone.Progress;
using Deadzone.Shop;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>PHASE 10: free versus paying income, VIP pace and the content-creator data files.</summary>
    public sealed class EconomyBalanceTests
    {
        [Test]
        public void ShippedLiveDataHasNoProblems()
        {
            var problems = LiveDataValidator.ValidateAll();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Validator_FindsTheMistakesALoaderWouldSilentlySkip()
        {
            string bad = "{ \"events\": [ { \"id\": \"a\", \"counter\": \"\", \"durationHours\": 0, \"pointsPerUnit\": 0, \"milestones\": [ { \"points\": 5, \"rewards\": [ { \"resource\": \"Nope\", \"amount\": 3 } ] }, { \"points\": 5, \"rewards\": [] } ] }, { \"id\": \"a\" } ] }";
            var problems = LiveDataValidator.ValidateEvents(bad);
            Assert.GreaterOrEqual(problems.Count, 6);
            Assert.IsTrue(problems.Any(p => p.Contains("duplicate")));
            Assert.IsTrue(problems.Any(p => p.Contains("counter")));
            Assert.IsTrue(problems.Any(p => p.Contains("unknown resource")));
            Assert.IsTrue(problems.Any(p => p.Contains("must increase")));
            Assert.IsNotEmpty(LiveDataValidator.ValidateEvents(""));
            Assert.IsNotEmpty(LiveDataValidator.ValidateArmsRace("{ \"slices\": [ { \"counter\": \"\" } ] }"));
            Assert.IsNotEmpty(LiveDataValidator.ValidateRadarTables("{ \"missions\": [ { \"kind\": \"ZombieHunt\", \"enemies\": [ { \"zombie\": \"Ghost\" } ], \"rewards\": [ { \"resource\": \"Gold\", \"perDifficulty\": 0 } ] } ] }"));
        }

        [Test]
        public void ADailyIncomeExistsForEveryKindOfPlayer()
        {
            var events = EventCatalog.Load();
            EconomyReport.Income free = EconomyReport.DailyIncome(false, 3, 0.6, events);
            Assert.Greater(free.Total, 0);
            Assert.AreEqual(0, free.membership);
            Assert.AreEqual(0, free.battlePass);
            Assert.Greater(free.login, 0);
            Assert.Greater(free.events, 0);
            Assert.Greater(free.armsRace, 0);
            Assert.AreEqual(0, EconomyReport.DailyIncome(false, 0, 0.6, events).vipChest);
        }

        [Test]
        public void PayingGivesAnAdvantageButAFreePlayerKeepsUpWithAMeaningfulShare()
        {
            var events = EventCatalog.Load();
            double free = EconomyReport.DailyIncome(false, 3, 0.6, events).Total;
            double paid = EconomyReport.DailyIncome(true, 8, 0.6, events).Total;
            Assert.Greater(paid, free, "a paying player earns more");
            Assert.GreaterOrEqual(free / paid, 0.35, "a free player must reach at least 35% of a paying player's daily income");
        }

        [Test]
        public void FreeVipProgressionIsSlowButReachableWithoutSpending()
        {
            // 2026-12-01 spec: VIP 1–18, VIP 10 = 250.000 points, VIP 18 = 2.650.000.
            // Free VIP points now come from VIP point items (10–2.500), so the check uses a realistic 3.000/day.
            const int freePerDay = 3_000;
            Assert.LessOrEqual(EconomyReport.FreeDaysToVip(1, freePerDay), 5);
            Assert.LessOrEqual(EconomyReport.FreeDaysToVip(5, freePerDay), 30);
            Assert.Greater(EconomyReport.FreeDaysToVip(18, freePerDay), EconomyReport.FreeDaysToVip(10, freePerDay));
            Assert.Less(EconomyReport.FreeDaysToVip(18, freePerDay), 1_000, "even the top level is reachable for a patient free player");
        }

        [Test]
        public void TheMarkdownReportCoversEveryTable()
        {
            string md = EconomyReport.Markdown(EventCatalog.Load());
            foreach (string section in new[] { "Günlük ortalama gelir", "## VIP", "Mağaza fiyatları", "Araştırma maliyeti", "Birlik eğitimi", "Etkinlik ödülleri" })
                StringAssert.Contains(section, md);
            StringAssert.Contains("diamonds_80", md);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 04.3.2 difficulty curve of the 30 PvE stages, measured with the battle simulation: how much fixed-mix tier-1 army (as squad power) a stage
    /// needs to be won on a fixed seed. The curve must rise steadily without cliffs, and bosses are a step up, not a wall. Data check, not a fun measurement.
    /// </summary>
    public sealed class StageDifficultyTests
    {
        private const int Seed = 4242;

        private static List<CombatGroup> Army(int perType)
        {
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
                if (d.active && d.tier == 1 && d.unitId != "scout_helicopter" && d.unitId != "medical_unit" && d.unitId != "engineering_unit" && d.unitId != "logistics_unit")
                    groups.Add(CombatGroup.FromTroop(d, perType, SquadService.DefaultRow(d.branch)));
            return groups;
        }

        private static bool Wins(int stage, int perType) =>
            CombatEngine.Run(Army(perType), StageCatalog.BuildZombies(StageCatalog.Get(stage)), Seed).victory;

        /// <summary>Smallest army (units per type) that wins the stage, found by bisection; 0 when even the largest tested army loses.</summary>
        private static int Needed(int stage)
        {
            int low = 1, high = 4096;
            if (!Wins(stage, high)) return 0;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (Wins(stage, mid)) high = mid; else low = mid + 1;
            }
            return low;
        }

        private static long PowerOf(int perType) => Army(perType).Sum(g => (long)(g.initialCount * (g.attack * 2 + g.defense + g.hpPerUnit / 10)));

        private static long[] Curve()
        {
            var curve = new long[StageCatalog.StageCount + 1];
            for (int stage = 1; stage <= StageCatalog.StageCount; stage++) curve[stage] = PowerOf(Needed(stage));
            return curve;
        }

        [Test]
        public void PrintCurve()
        {
            long[] curve = Curve();
            var sb = new System.Text.StringBuilder("STAGE DIFFICULTY (squad power needed to win, tier-1 mix, fixed seed)\n");
            for (int stage = 1; stage <= StageCatalog.StageCount; stage++)
                sb.AppendLine($"stage {stage,2}{(StageCatalog.Get(stage).isBoss ? " [boss]" : "       ")} needs {curve[stage],8}  (x{(stage > 1 && curve[stage - 1] > 0 ? curve[stage] / (double)curve[stage - 1] : 1):0.00} of the previous)");
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void EveryStage_CanBeWon_ByAnArmyTheBisectionCanReach()
        {
            for (int stage = 1; stage <= StageCatalog.StageCount; stage++)
                Assert.Greater(Needed(stage), 0, $"stage {stage} cannot be won even by the largest tested tier-1 army");
        }

        [Test]
        public void TheCurveRisesSteadily_WithoutCliffs()
        {
            long[] curve = Curve();
            for (int stage = 2; stage <= StageCatalog.StageCount; stage++)
            {
                double step = curve[stage] / (double)curve[stage - 1];
                bool boss = StageCatalog.Get(stage).isBoss;
                Assert.GreaterOrEqual(step, 0.9, $"stage {stage} is easier than stage {stage - 1} by more than noise");
                Assert.LessOrEqual(step, boss ? 2.2 : 1.5, $"stage {stage} needs {step:0.00}x the power of stage {stage - 1}: a cliff");
            }
            Assert.Greater(curve[StageCatalog.StageCount], curve[1] * 3, "the last stage is clearly harder than the first");
        }

        [Test]
        public void Bosses_AreAStepUp_NotAWall()
        {
            long[] curve = Curve();
            foreach (int boss in new[] { 10, 20, 30 })
            {
                double before = curve[boss - 1], at = curve[boss], after = boss < StageCatalog.StageCount ? curve[boss + 1] : at;
                Assert.GreaterOrEqual(at, before * 0.95, $"boss stage {boss} is not easier than its lead-in");
                Assert.LessOrEqual(at, before * 2.2, $"boss stage {boss} is a wall");
                Assert.LessOrEqual(after, at * 1.5, $"the stage after boss {boss} does not jump again");
            }
        }
    }
}

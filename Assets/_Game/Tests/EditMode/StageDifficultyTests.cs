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

        /// <summary>Plain enemy threat of a stage (no simulation, so no rounding): every zombie's attack, defense and health through the troop power formula, scaled by the stage level.</summary>
        private static double Threat(int stage)
        {
            double total = 0;
            double scale = ZombieCatalog.Scale(stage);
            foreach (KeyValuePair<ZombieKind, long> entry in StageCatalog.Get(stage).zombies)
            {
                ZombieDefinition z = ZombieCatalog.Get(entry.Key);
                if (!z.active) continue;
                total += entry.Value * (z.attack * scale * 2 + z.defense * scale + z.health * scale / 10);
            }
            return total;
        }

        [Test]
        public void PrintCurve()
        {
            long[] curve = Curve();
            var sb = new System.Text.StringBuilder("STAGE DIFFICULTY (threat = plain enemy power; needed = squad power that wins on a fixed seed, tier-1 mix)");
            sb.AppendLine();
            for (int stage = 1; stage <= StageCatalog.StageCount; stage++)
                sb.AppendLine($"stage {stage,2}{(StageCatalog.Get(stage).isBoss ? " [boss]" : "       ")} threat {Threat(stage),8:0} (x{(stage > 1 ? Threat(stage) / Threat(stage - 1) : 1):0.00})   needed {curve[stage],8}");
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void EveryStage_CanBeWon_ByAnArmyTheBisectionCanReach()
        {
            for (int stage = 1; stage <= StageCatalog.StageCount; stage++)
                Assert.Greater(Needed(stage), 0, $"stage {stage} cannot be won even by the largest tested tier-1 army");
        }

        private static bool IntroducesAnEnemyKind(int stage)
        {
            var before = StageCatalog.Get(stage - 1).zombies.Select(z => z.Key).ToList();
            return StageCatalog.Get(stage).zombies.Any(z => !before.Contains(z.Key));
        }

        [Test]
        public void TheThreatRisesWithoutCliffs_ExceptWhereANewEnemyKindArrives_AndOnlyBossesAreFollowedByRelief()
        {
            for (int stage = 2; stage <= StageCatalog.StageCount; stage++)
            {
                double step = Threat(stage) / Threat(stage - 1);
                bool afterBoss = StageCatalog.Get(stage - 1).isBoss;
                Assert.GreaterOrEqual(step, afterBoss ? 0.9 : 1.0, $"stage {stage} has less enemy power than stage {stage - 1} without a boss in between");
                // A step above 1.6x is only acceptable when the stage brings a new enemy kind (Runner at stage 2, Armored at 4; boss stages spike when Alpha/Titan are inactive).
                double limit = StageCatalog.Get(stage).isBoss ? 2.5 : IntroducesAnEnemyKind(stage) ? 2.1 : 1.6;
                Assert.LessOrEqual(step, limit, $"stage {stage} has {step:0.00}x the enemy power of stage {stage - 1}: a cliff");
            }
        }

        [Test]
        public void WhatTheSimulationDemands_RisesOverTheCampaign_AndEarlyStagesStayEasy()
        {
            long[] curve = Curve();
            Assert.Greater(curve[StageCatalog.StageCount], curve[1] * 5, "the last stage is clearly harder than the first");
            int previous = 1;                                              // the previous regular (non-boss) stage; boss stages are spikes of their own
            for (int stage = 2; stage <= StageCatalog.StageCount; stage++)
            {
                if (StageCatalog.Get(stage).isBoss) continue;
                Assert.GreaterOrEqual(curve[stage], curve[previous] * 0.95, $"stage {stage} asks for less than stage {previous} did: the curve must trend upward");
                previous = stage;
            }
            Assert.LessOrEqual(curve[3], PowerOf(2), "the first three stages are won by a handful of starting units");
        }

        [Test]
        public void Bosses_AreHarderThanTheirLeadIn_ButNotAWall()
        {
            long[] curve = Curve();
            foreach (int boss in new[] { 10, 20, 30 })
            {
                double ratio = curve[boss] / (double)curve[boss - 1];
                Assert.GreaterOrEqual(ratio, 1.0, $"boss stage {boss} is not harder than stage {boss - 1}");
                Assert.LessOrEqual(ratio, 2.2, $"boss stage {boss} is a wall ({ratio:0.00}x)");
            }
        }
    }
}

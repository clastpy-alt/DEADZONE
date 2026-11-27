using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>04.4.6: the battle report gives one reason that is verifiable from the battle data.</summary>
    public sealed class BattleAdvisorTests
    {
        private static BattleReportLine Line(CombatSide side, long initial, long lost, bool hero = false, bool structure = false, int row = 0) =>
            new BattleReportLine { nameKey = "x", side = side, initial = initial, lost = lost, isHero = hero, isStructure = structure, row = row };

        private static BattleReportData Report(bool victory, int frontFell, params BattleReportLine[] lines)
        {
            var report = new BattleReportData { victory = victory, rounds = 8, frontFellRound = frontFell };
            report.lines.AddRange(lines);
            return report;
        }

        // ---------------------------------------------------------------- pure rules

        [Test]
        public void DefeatWithAFallenFrontLine_PointsToThatRound()
        {
            BattleAdvice advice = BattleAdvisor.Analyze(Report(false, 3, Line(CombatSide.Player, 50, 50), Line(CombatSide.Player, 30, 30, row: 1), Line(CombatSide.Zombie, 100, 20)));
            Assert.AreEqual(BattleAdviceKind.FrontCollapse, advice.kind);
            Assert.AreEqual(3, advice.round);
        }

        [Test]
        public void DefeatWithoutAFrontCollapse_ReportsHowMuchOfTheEnemyStood()
        {
            BattleAdvice far = BattleAdvisor.Analyze(Report(false, -1, Line(CombatSide.Player, 50, 50), Line(CombatSide.Zombie, 100, 30)));
            Assert.AreEqual(BattleAdviceKind.Outnumbered, far.kind);
            Assert.AreEqual(70, far.percent);
            BattleAdvice close = BattleAdvisor.Analyze(Report(false, -1, Line(CombatSide.Player, 50, 50), Line(CombatSide.Zombie, 100, 80)));
            Assert.AreEqual(BattleAdviceKind.CloseDefeat, close.kind);
            Assert.AreEqual(20, close.percent);
        }

        [Test]
        public void ASquadWithoutTroopsIsCalledOut_HeroesAndStructuresDoNotCount()
        {
            BattleAdvice advice = BattleAdvisor.Analyze(Report(false, -1, Line(CombatSide.Player, 1, 1, hero: true), Line(CombatSide.Player, 1, 0, structure: true), Line(CombatSide.Zombie, 40, 0)));
            Assert.AreEqual(BattleAdviceKind.NoTroops, advice.kind);
        }

        [Test]
        public void VictoryOnlyGetsAdviceWhenTheLossesWereHeavy()
        {
            Assert.AreEqual(BattleAdviceKind.None, BattleAdvisor.Analyze(Report(true, -1, Line(CombatSide.Player, 100, 10), Line(CombatSide.Zombie, 50, 50))).kind);
            BattleAdvice heavy = BattleAdvisor.Analyze(Report(true, -1, Line(CombatSide.Player, 100, 55), Line(CombatSide.Zombie, 50, 50)));
            Assert.AreEqual(BattleAdviceKind.HeavyLosses, heavy.kind);
            Assert.AreEqual(55, heavy.percent);
        }

        [Test]
        public void MissingOrEmptyReportsGiveNoAdvice()
        {
            Assert.AreEqual(BattleAdviceKind.None, BattleAdvisor.Analyze(null).kind);
            Assert.AreEqual(BattleAdviceKind.None, BattleAdvisor.Analyze(new BattleReportData()).kind);
        }

        [Test]
        public void FrontFellRound_NeedsAnUnprotectedBackLine()
        {
            var groups = new List<CombatGroupReport>
            {
                new CombatGroupReport { side = CombatSide.Player, row = CombatRow.Front },
                new CombatGroupReport { side = CombatSide.Player, row = CombatRow.Back },
                new CombatGroupReport { side = CombatSide.Zombie, row = CombatRow.Front }
            };
            var timeline = new List<long[]> { new long[] { 10, 5, 30 }, new long[] { 4, 5, 25 }, new long[] { 0, 5, 20 }, new long[] { 0, 0, 18 } };
            Assert.AreEqual(2, BattleAdvisor.FrontFellRound(groups, timeline), "front gone, back still alive in round 2");
            Assert.AreEqual(-1, BattleAdvisor.FrontFellRound(groups, new List<long[]> { new long[] { 10, 5, 30 }, new long[] { 0, 0, 30 } }), "everything fell together");
            Assert.AreEqual(-1, BattleAdvisor.FrontFellRound(groups, null));
            groups[0].isHero = true; // heroes are not a "front line of troops"
            Assert.AreEqual(-1, BattleAdvisor.FrontFellRound(groups, timeline));
        }

        // ---------------------------------------------------------------- real fights

        [Test]
        public void ARealFightWithAThinFrontLine_ProducesAVerifiableCollapseRound()
        {
            var created = new List<Object>();
            TestWorld world = TestWorld.Create();
            try
            {
                PlayerPower.ClearSources();
                world.Set(ResourceType.Energy, 100_000);
                var heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
                created.Add(heroDb);
                var heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
                var troops = new TroopService(world.Data, world.Wallet, world.Clock, _ => 0, 80, 1, () => { });
                var squad = new SquadService(world.Data, heroes, troops, () => { });
                var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
                var battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, _ => 0, () => { });

                troops.AddTroops("recruit_t1", 3);     // thin front line
                troops.AddTroops("artillery_t1", 40);  // strong but fragile back line
                Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", 3, CombatRow.Front));
                Assert.AreEqual(SquadResult.Success, squad.SetTroops("artillery_t1", System.Math.Min(40, squad.Capacity - 3), CombatRow.Back));

                var zombies = StageCatalog.BuildZombies(new[] { new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 120), new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 60) }, 6);
                Assert.AreEqual(BattleBlockReason.None, battles.FightCustom("test", 0, 1, zombies, new List<ResourceAmount>(), out BattleReportData report));
                Assert.IsFalse(report.victory, "the scenario is a defeat");
                Assert.GreaterOrEqual(report.frontFellRound, 0, "the front line fell while the back line stood");
                Assert.Less(report.frontFellRound, report.timeline.Count);

                // the stored round is true to the timeline
                var frontIndex = report.lines.FindIndex(l => l.side == CombatSide.Player && !l.isHero && l.row == (int)CombatRow.Front);
                Assert.GreaterOrEqual(frontIndex, 0);
                Assert.AreEqual(0, report.timeline[report.frontFellRound][frontIndex]);
                Assert.IsTrue(report.lines.Select((l, i) => (l, i)).Any(t => t.l.side == CombatSide.Player && t.l.row == (int)CombatRow.Back && report.timeline[report.frontFellRound][t.i] > 0));

                BattleAdvice advice = BattleAdvisor.Analyze(report);
                Assert.AreEqual(BattleAdviceKind.FrontCollapse, advice.kind);
                Assert.AreEqual(report.frontFellRound, advice.round);

                // a saved/loaded report (no timeline) keeps the verifiable fields
                var loaded = JsonUtility.FromJson<BattleReportData>(JsonUtility.ToJson(report));
                Assert.IsNull(loaded.timeline);
                Assert.AreEqual(report.frontFellRound, loaded.frontFellRound);
                Assert.AreEqual(BattleAdviceKind.FrontCollapse, BattleAdvisor.Analyze(loaded).kind);
            }
            finally
            {
                PlayerPower.ClearSources();
                world.Cleanup();
                foreach (Object o in created) Object.DestroyImmediate(o);
            }
        }
    }
}

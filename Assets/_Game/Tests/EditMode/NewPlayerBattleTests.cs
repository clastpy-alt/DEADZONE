using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Heroes;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 04.4.5 new-player protection, measured with the battle simulation on the shipped heroes: the three starting heroes at level 1 with the ten recruits the tutorial asks
    /// for must win the first stage, and a modest army (what a few minutes of training gives) must win the next two. A new player's first fights are won, not lost.
    /// </summary>
    public sealed class NewPlayerBattleTests
    {
        private static readonly int[] Seeds = { 20261129, 7, 91, 1234, 5150, 42, 99, 2024 };
        private HeroDatabase db;

        [SetUp]
        public void SetUp() => db = HeroDatabase.Load();

        private List<CombatGroup> Squad(int recruits)
        {
            var groups = new List<CombatGroup>();
            foreach (HeroDefinition hero in db.definitions.Where(h => h.startsOwned))
            {
                var instance = new HeroInstanceData { heroId = hero.heroId, level = 1, stars = 1 };
                groups.Add(SquadService.HeroGroup(hero, instance, HeroRules.StatsFor(hero, 1, 1), 1, 1));
            }
            if (recruits > 0) groups.Add(CombatGroup.FromTroop(TroopCatalog.Get("recruit_t1"), recruits, CombatRow.Front));
            return groups;
        }

        private (int wins, double lostShare) Fight(int stage, int recruits)
        {
            int wins = 0;
            double lost = 0;
            foreach (int seed in Seeds)
            {
                List<CombatGroup> squad = Squad(recruits);
                CombatResult r = CombatEngine.Run(squad, StageCatalog.BuildZombies(StageCatalog.Get(stage)), seed);
                if (r.victory) wins++;
                CombatGroupReport troops = r.groups.FirstOrDefault(g => g.side == CombatSide.Player && !g.isHero);
                if (troops != null && troops.initialCount > 0) lost += troops.lost / (double)troops.initialCount;
            }
            return (wins, lost / Seeds.Length);
        }

        [Test]
        public void PrintFirstStages()
        {
            var sb = new System.Text.StringBuilder("NEW PLAYER: starter heroes Lv.1 + recruits, 8 seeds");
            sb.AppendLine();
            foreach (int stage in new[] { 1, 2, 3, 4, 5 })
                foreach (int recruits in new[] { 0, 10, 30, 60 })
                {
                    (int wins, double lostShare) = Fight(stage, recruits);
                    sb.AppendLine($"stage {stage}  recruits {recruits,3}: wins {wins}/{Seeds.Length}, troops lost {lostShare:P0}");
                }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void TheTutorialsTenRecruits_WinTheFirstStage_EveryTime()
        {
            (int wins, double lostShare) = Fight(1, 10);
            Assert.AreEqual(Seeds.Length, wins, "the first fight of the game is won on every seed");
            Assert.LessOrEqual(lostShare, 0.6, "and does not cost most of the army");
        }

        [Test]
        public void AModestArmy_WinsStagesTwoAndThree_EveryTime()
        {
            foreach (int stage in new[] { 2, 3 })
                Assert.AreEqual(Seeds.Length, Fight(stage, 60).wins, $"stage {stage} with 60 recruits and the starter heroes");
        }

        [Test]
        public void MoreRecruits_NeverMakeTheFirstStagesWorse()
        {
            foreach (int stage in new[] { 1, 2, 3 })
            {
                (int smallWins, _) = Fight(stage, 10);
                (int bigWins, _) = Fight(stage, 60);
                Assert.GreaterOrEqual(bigWins, smallWins, $"stage {stage}: a larger army wins at least as often");
            }
        }
    }
}

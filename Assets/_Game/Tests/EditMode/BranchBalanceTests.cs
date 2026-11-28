using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>04.1.2: equal-cost armies of each branch against each active zombie type (deterministic engine). Prints the matrix and guards against a dominant or useless branch.</summary>
    public sealed class BranchBalanceTests
    {
        private static readonly string[] Units = { "recruit", "assault_infantry", "heavy_infantry", "light_tank", "scout_helicopter", "attack_helicopter", "artillery" };

        private static double Cost(TroopDefinition d)
        {
            double total = 0;
            foreach (ResourceAmount c in d.cost) total += c.amount * (c.type == ResourceType.Food ? 1.0 : 1.5);
            return total;
        }

        private struct Outcome { public bool win; public double zombieHpLeftPercent; public double ownLossPercent; }

        private static Outcome Fight(TroopDefinition unit, double budget, ZombieKind zombie, long zombieCount, int level)
        {
            long count = (long)(budget / Cost(unit));
            var player = new List<CombatGroup> { CombatGroup.FromTroop(unit, count, SquadService.DefaultRow(unit.branch)) };
            var zombies = StageCatalog.BuildZombies(new[] { new KeyValuePair<ZombieKind, long>(zombie, zombieCount) }, level);
            double zInitial = zombies.Sum(z => z.totalHp);
            CombatResult r = CombatEngine.Run(player, zombies, 1234);
            double zLeft = zombies.Sum(z => z.Alive * z.hpPerUnit);
            return new Outcome { win = r.victory, zombieHpLeftPercent = 100 * zLeft / zInitial, ownLossPercent = 100.0 * player[0].Lost / player[0].initialCount };
        }

        private static double Budget => 30000;
        private static long CountFor(ZombieKind z) => z == ZombieKind.ArmoredInfected ? 60 : 200;

        private static Outcome Run(string unitId, ZombieKind z) => Fight(TroopCatalog.Get(unitId + "_t1"), Budget, z, CountFor(z), 3);

        [Test]
        public void PrintMatrix()
        {
            var sb = new StringBuilder("BRANCH MATRIX (budget " + Budget + "; 200 walkers/runners or 60 armored at wave level 3)\n");
            foreach (string unitId in Units)
            {
                TroopDefinition unit = TroopCatalog.Get(unitId + "_t1");
                sb.Append(unitId.PadRight(18)).Append(" n=").Append((long)(Budget / Cost(unit))).Append(" ");
                foreach (ZombieKind z in new[] { ZombieKind.Walker, ZombieKind.Runner, ZombieKind.ArmoredInfected })
                {
                    Outcome o = Run(unitId, z);
                    sb.Append(z.ToString().PadRight(16)).Append(o.win ? "W " : "L ").Append("zLeft ").Append(o.zombieHpLeftPercent.ToString("0")).Append("% loss ").Append(o.ownLossPercent.ToString("0")).Append("%  ");
                }
                sb.Append('\n');
            }
            Debug.Log(sb.ToString());
        }

        [Test]
        public void Tanks_CounterArmoredZombies_BetterThanInfantry()
        {
            Assert.Less(Run("light_tank", ZombieKind.ArmoredInfected).ownLossPercent, Run("recruit", ZombieKind.ArmoredInfected).ownLossPercent, "tank vs armored");
            Assert.Less(Run("light_tank", ZombieKind.ArmoredInfected).ownLossPercent, Run("assault_infantry", ZombieKind.ArmoredInfected).ownLossPercent);
        }

        [Test]
        public void Aircraft_LikeRunners_MoreThanWalkers()
        {
            Assert.Less(Run("attack_helicopter", ZombieKind.Runner).ownLossPercent, Run("attack_helicopter", ZombieKind.Walker).ownLossPercent);
        }

        [Test]
        public void EveryCombatBranchWinsEverythingItIsMeantToFight_AndNoBranchIsDominant()
        {
            double[] averageLoss = new double[4];
            string[] fighters = { "recruit", "light_tank", "attack_helicopter", "artillery" };
            for (int i = 0; i < fighters.Length; i++)
            {
                double sum = 0;
                foreach (ZombieKind z in new[] { ZombieKind.Walker, ZombieKind.Runner, ZombieKind.ArmoredInfected })
                {
                    Outcome o = Run(fighters[i], z);
                    Assert.IsTrue(o.win, fighters[i] + " must beat " + z + " at equal budget");
                    sum += o.ownLossPercent;
                }
                averageLoss[i] = sum / 3;
            }
            Assert.LessOrEqual(averageLoss.Max() / System.Math.Max(1.0, averageLoss.Min()), 4.0, "no branch is more than 4x as costly in losses as another: " + string.Join(", ", averageLoss.Select(x => x.ToString("0.0"))));
        }

        [Test]
        public void ScoutHelicopters_AreAUtilityUnit_NotAFrontlineFighter()
        {
            // by design: speed 8 and carry 30, cheap-looking stats; they lose against hordes (documented in BRANCH_BALANCE.md)
            Assert.IsFalse(Run("scout_helicopter", ZombieKind.Walker).win);
            Assert.Greater(TroopCatalog.Get("scout_helicopter_t1").moveSpeed, TroopCatalog.Get("light_tank_t1").moveSpeed);
        }
    }
}

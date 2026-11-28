using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 04.4.4 large battle validation and 04.3.3 crowd stress: the simulation stays finite, bounded, deterministic and replayable with huge
    /// stacks, and the zombie state machine stays cheap and consistent with thousands of brains. These are desktop editor timings, not device data.
    /// </summary>
    public sealed class LargeBattleTests
    {
        private static List<CombatGroup> Army(long perType, int maxTier = 3)
        {
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
            {
                if (!d.active || d.tier > maxTier) continue;
                groups.Add(CombatGroup.FromTroop(d, perType, Deadzone.Combat.SquadService.DefaultRow(d.branch)));
            }
            return groups;
        }

        private static List<CombatGroup> Horde(long perKind, int levels = 1)
        {
            var groups = new List<CombatGroup>();
            foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind)))
                for (int level = 1; level <= levels; level++)
                    groups.Add(CombatGroup.FromZombie(kind, perKind, level * 2 - 1, level % 2 == 0 ? CombatRow.Back : CombatRow.Front));
            return groups;
        }

        private static void AssertSane(CombatResult result)
        {
            Assert.LessOrEqual(result.rounds, CombatEngine.MaxRounds);
            Assert.AreEqual(result.rounds + 1, result.timeline.Count, "one snapshot before the fight and one after every round");
            Assert.IsFalse(double.IsNaN(result.totalDamageDealt) || double.IsInfinity(result.totalDamageDealt));
            Assert.IsFalse(double.IsNaN(result.totalDamageTaken) || double.IsInfinity(result.totalDamageTaken));
            foreach (CombatGroupReport g in result.groups)
            {
                Assert.GreaterOrEqual(g.survivors, 0, g.id);
                Assert.LessOrEqual(g.survivors, g.initialCount, g.id);
                Assert.AreEqual(g.initialCount - g.survivors, g.lost, g.id);
                Assert.IsFalse(double.IsNaN(g.damageDealt) || double.IsInfinity(g.damageDealt) || g.damageDealt < 0, g.id);
                Assert.IsFalse(double.IsNaN(g.damageTaken) || double.IsInfinity(g.damageTaken) || g.damageTaken < 0, g.id);
            }
        }

        // ---------------------------------------------------------------- large fights

        [Test]
        public void HugeFight_FinishesQuickly_WithFiniteBoundedNumbers()
        {
            var watch = Stopwatch.StartNew();
            CombatResult result = CombatEngine.Run(Army(100_000), Horde(200_000, 5), 12345);
            watch.Stop();
            AssertSane(result);
            Assert.Less(watch.ElapsedMilliseconds, 1500, "a fight with 30+ stacks of 100k units resolves in well under 1.5 s on a desktop");
            TestContext.WriteLine($"huge fight: {result.groups.Count} groups, {result.rounds} rounds, {watch.ElapsedMilliseconds} ms");
        }

        [Test]
        public void ExtremeCounts_DoNotOverflowOrProduceNaN()
        {
            CombatResult result = CombatEngine.Run(Army(1_000_000_000_000L), Horde(2_000_000_000_000L, 3), 7);
            AssertSane(result);
        }

        [Test]
        public void ResolveTime_DoesNotGrowWithStackSize()
        {
            long Time(long perType)
            {
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < 5; i++) CombatEngine.Run(Army(perType), Horde(perType, 2), 100 + i);
                return watch.ElapsedMilliseconds;
            }
            Time(10);                                   // warm up the JIT
            long small = Time(1_000);
            long large = Time(1_000_000_000);
            TestContext.WriteLine($"5 fights: small stacks {small} ms, billion-unit stacks {large} ms");
            Assert.Less(large, System.Math.Max(400, small * 8), "units are numbers in stacks, not objects");
        }

        // ---------------------------------------------------------------- determinism and replay

        [Test]
        public void SameSeed_GivesIdenticalResultAndReplay()
        {
            CombatResult a = CombatEngine.Run(Army(5_000), Horde(8_000, 2), 99);
            CombatResult b = CombatEngine.Run(Army(5_000), Horde(8_000, 2), 99);
            Assert.AreEqual(a.victory, b.victory);
            Assert.AreEqual(a.rounds, b.rounds);
            Assert.AreEqual(a.timeline.Count, b.timeline.Count);
            for (int r = 0; r < a.timeline.Count; r++) CollectionAssert.AreEqual(a.timeline[r], b.timeline[r], "round " + r);
            for (int g = 0; g < a.groups.Count; g++)
            {
                Assert.AreEqual(a.groups[g].survivors, b.groups[g].survivors, a.groups[g].id);
                Assert.AreEqual(a.groups[g].damageDealt, b.groups[g].damageDealt, 1e-9, a.groups[g].id);
            }
        }

        [Test]
        public void Replay_TimelineMatchesTheFinalResult_AndNeverRevivesAnyone()
        {
            CombatResult result = CombatEngine.Run(Army(3_000), Horde(5_000, 2), 5);
            long[] first = result.timeline[0];
            long[] last = result.timeline[result.timeline.Count - 1];
            for (int g = 0; g < result.groups.Count; g++)
            {
                Assert.AreEqual(result.groups[g].initialCount, first[g], "start of the replay = initial count of " + result.groups[g].id);
                Assert.AreEqual(result.groups[g].survivors, last[g], "end of the replay = survivors of " + result.groups[g].id);
                for (int r = 1; r < result.timeline.Count; r++)
                    Assert.LessOrEqual(result.timeline[r][g], result.timeline[r - 1][g], $"{result.groups[g].id} gains units in round {r}");
            }
            Assert.AreEqual(result.victory, !result.groups.Where(x => x.side == CombatSide.Zombie).Any(x => x.survivors > 0), "victory means no zombie is left");
        }

        // ---------------------------------------------------------------- fairness of outcomes

        [Test]
        public void DifferentSeeds_NeverFlipALopsidedVerdict()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                Assert.IsTrue(CombatEngine.Run(Army(50_000), Horde(500), seed).victory, "overwhelming army, seed " + seed);
                Assert.IsFalse(CombatEngine.Run(Army(5), Horde(50_000), seed).victory, "hopeless army, seed " + seed);
            }
        }

        [Test]
        public void MoreTroops_NeverWinLessOften()
        {
            int Wins(long perType)
            {
                int wins = 0;
                for (int seed = 1; seed <= 20; seed++) if (CombatEngine.Run(Army(perType, 1), Horde(1_500, 1), seed).victory) wins++;
                return wins;
            }
            int small = Wins(40), medium = Wins(160), large = Wins(640);
            TestContext.WriteLine($"wins out of 20: x1 {small}, x4 {medium}, x16 {large}");
            Assert.LessOrEqual(small, medium);
            Assert.LessOrEqual(medium, large);
        }

        // ---------------------------------------------------------------- 04.3.3 crowd stress (state machine)

        private static int[] RunCrowd(int count, int frames, out long milliseconds)
        {
            var definitions = ZombieCatalog.Definitions;
            var brains = new List<ZombieBrain>(count);
            for (int i = 0; i < count; i++)
            {
                ZombieDefinition d = definitions[i % definitions.Count];
                brains.Add(new ZombieBrain(d, d.health));
            }
            var states = new int[7];
            var watch = Stopwatch.StartNew();
            for (int frame = 0; frame < frames; frame++)
            {
                for (int i = 0; i < brains.Count; i++)
                {
                    // Deterministic pseudo target: some brains see nobody, some are far, some are close, and the distance changes over time.
                    int phase = (i * 31 + frame) % 97;
                    float distance = phase < 10 ? -1f : phase < 40 ? 40f - phase * 0.5f : phase < 80 ? (phase - 40) * 0.25f : float.PositiveInfinity;
                    brains[i].Tick(1f / 60f, distance);
                }
            }
            watch.Stop();
            milliseconds = watch.ElapsedMilliseconds;
            foreach (ZombieBrain brain in brains) states[(int)brain.State]++;
            return states;
        }

        [Test]
        public void TenThousandZombies_TickQuickly_AndAreDeterministic()
        {
            RunCrowd(500, 30, out _);                    // warm up
            int[] first = RunCrowd(10_000, 600, out long ms);   // ten seconds of 60 fps frames
            int[] second = RunCrowd(10_000, 600, out _);
            TestContext.WriteLine($"10000 brains x 600 frames: {ms} ms");
            CollectionAssert.AreEqual(first, second, "same inputs, same states: no hidden randomness");
            Assert.AreEqual(10_000, first.Sum());
            Assert.AreEqual(0, first[(int)ZombieState.Death], "nobody died without taking damage");
            Assert.Less(ms, 2500, "6 million ticks stay cheap");
        }

        [Test]
        public void TargetLoss_SendsChasingAndAttackingZombiesBackToIdle()
        {
            ZombieDefinition d = ZombieCatalog.Get(ZombieKind.Walker);
            var chaser = new ZombieBrain(d, d.health);
            chaser.Tick(0.1f, d.detectionRange * 0.5f);
            chaser.Tick(0.1f, d.detectionRange * 0.5f);
            Assert.AreEqual(ZombieState.Chase, chaser.State);
            chaser.Tick(0.1f, -1f);
            Assert.AreEqual(ZombieState.Idle, chaser.State, "the target vanished");

            var attacker = new ZombieBrain(d, d.health);
            attacker.Tick(0.1f, d.attackRange * 0.5f);
            attacker.Tick(0.1f, d.attackRange * 0.5f);
            attacker.Tick(0.1f, d.attackRange * 0.5f);
            Assert.AreEqual(ZombieState.Attack, attacker.State);
            attacker.Tick(0.1f, float.PositiveInfinity);
            Assert.AreEqual(ZombieState.Idle, attacker.State);
        }

        [Test]
        public void SameFrameSpawn_ThousandsOfIdenticalZombiesBehaveIdentically()
        {
            ZombieDefinition d = ZombieCatalog.Get(ZombieKind.Runner);
            var crowd = Enumerable.Range(0, 5_000).Select(_ => new ZombieBrain(d, d.health)).ToList();
            for (int frame = 0; frame < 120; frame++)
                foreach (ZombieBrain brain in crowd) brain.Tick(1f / 60f, frame < 60 ? d.detectionRange * 0.5f : -1f);
            Assert.AreEqual(1, crowd.Select(b => b.State).Distinct().Count(), "one state for the whole crowd");
        }

        [Test]
        public void Death_IsFinal_EvenWithManyTargetsAndExtraDamage()
        {
            ZombieDefinition d = ZombieCatalog.Get(ZombieKind.Stalker);
            var brain = new ZombieBrain(d, d.health);
            brain.TakeDamage(d.health * 10);
            Assert.IsTrue(brain.IsDead);
            for (int i = 0; i < 100; i++) { brain.Tick(0.1f, 1f); brain.TakeDamage(5); }
            Assert.AreEqual(ZombieState.Death, brain.State);
            Assert.AreEqual(0, brain.Health);
        }
    }
}

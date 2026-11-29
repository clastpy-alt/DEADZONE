using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>04.3.2: catalog and spawn pipelines must honour <see cref="ZombieDefinition.active"/>.</summary>
    public sealed class ZombieSpawnPolicyTests
    {
        [Test]
        public void FirstRelease_OnlyWalkerRunnerAndArmored_AreSpawnable()
        {
            Assert.IsTrue(ZombieCatalog.IsSpawnable(ZombieKind.Walker));
            Assert.IsTrue(ZombieCatalog.IsSpawnable(ZombieKind.Runner));
            Assert.IsTrue(ZombieCatalog.IsSpawnable(ZombieKind.ArmoredInfected));
            foreach (ZombieKind kind in new[]
                     {
                         ZombieKind.ToxicInfected, ZombieKind.Stalker, ZombieKind.Screamer,
                         ZombieKind.MutantBrute, ZombieKind.AlphaMutant, ZombieKind.TitanBoss
                     })
                Assert.IsFalse(ZombieCatalog.IsSpawnable(kind), kind.ToString());
        }

        [Test]
        public void BuildZombies_SkipsInactiveKinds_EvenWhenListedInComposition()
        {
            var composition = new List<KeyValuePair<ZombieKind, long>>
            {
                new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 10),
                new KeyValuePair<ZombieKind, long>(ZombieKind.ToxicInfected, 99)
            };
            List<CombatGroup> groups = StageCatalog.BuildZombies(composition, 1);
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(ZombieKind.Walker, groups[0].zombie);
        }

        [Test]
        public void BossStage_WhenAlphaInactive_UsesArmoredFallback_NotAlpha()
        {
            Assert.IsFalse(ZombieCatalog.IsSpawnable(ZombieKind.AlphaMutant));
            StageDefinition def = StageCatalog.Get(10);
            Assert.IsTrue(def.isBoss);
            Assert.IsFalse(def.zombies.Any(z => z.Key == ZombieKind.AlphaMutant));
            Assert.IsTrue(def.zombies.Any(z => z.Key == ZombieKind.ArmoredInfected));
            Assert.AreEqual(def.zombies.Count, def.zombies.Select(z => z.Key).Distinct().Count(), "one entry per zombie kind");
            Assert.Greater(def.zombies.First(z => z.Key == ZombieKind.ArmoredInfected).Value,
                StageCatalog.Get(9).zombies.First(z => z.Key == ZombieKind.ArmoredInfected).Value, "the boss stage reinforces its armored line");
            List<CombatGroup> built = StageCatalog.BuildZombies(def);
            Assert.IsFalse(built.Any(g => g.zombie == ZombieKind.AlphaMutant));
        }

        [Test]
        public void InactiveDefinitions_StillExist_ForFuturePacks()
        {
            ZombieDefinition toxic = ZombieCatalog.Get(ZombieKind.ToxicInfected);
            Assert.IsFalse(toxic.active);
            Assert.IsFalse(string.IsNullOrEmpty(toxic.nameKey));
        }
    }
}

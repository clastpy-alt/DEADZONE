using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>TrainingData and BattleChip: ordinary wallet resources with their own capacity, names and old-save behavior.</summary>
    public sealed class DroneResourceTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = TestWorld.Create();

        [TearDown]
        public void TearDown() => world.Cleanup();

        private static readonly ResourceType[] NewTypes = { ResourceType.TrainingData, ResourceType.BattleChip };

        [Test]
        public void NewResources_AddAndSpendThroughTheWallet_NeverNegative()
        {
            foreach (ResourceType type in NewTypes)
            {
                world.Set(type, 0);
                Assert.AreEqual(500, world.Wallet.Add(type, 500), type.ToString());
                Assert.AreEqual(500, world.Get(type));
                Assert.IsFalse(world.Wallet.TrySpend(type, 501), "cannot overspend");
                Assert.AreEqual(500, world.Get(type), "a refused spend changes nothing");
                Assert.IsTrue(world.Wallet.TrySpend(type, 500));
                Assert.AreEqual(0, world.Get(type));
                Assert.AreEqual(0, world.Wallet.Add(type, 0));
                Assert.AreEqual(0, world.Wallet.Add(type, -5), "invalid amounts are ignored");
                Assert.IsFalse(world.Wallet.TrySpend(type, -1));
            }
        }

        [Test]
        public void NewResources_HaveTheLargeCapacityOfCurrencies_AndAreClampedToIt()
        {
            foreach (ResourceType type in NewTypes)
            {
                long capacity = world.Config.GetCapacity(type);
                Assert.AreEqual(999999999L, capacity, type.ToString());
                world.Set(type, capacity - 10);
                Assert.AreEqual(10, world.Wallet.Add(type, 1000), "only what fits is added");
                Assert.AreEqual(capacity, world.Get(type));
            }
        }

        [Test]
        public void OldSaveWithoutTheNewResources_ReadsZero_AndGrowsOnFirstReward()
        {
            var old = new PlayerData { playerId = "old", playerName = "Old" };
            old.resources.Add(new ResourceAmount { type = ResourceType.Food, amount = 123 });
            string json = JsonUtility.ToJson(old);
            PlayerData loaded = JsonUtility.FromJson<PlayerData>(json);

            var wallet = new Economy.ResourceWallet(loaded, world.Config.GetCapacity);
            Assert.AreEqual(0, wallet.Get(ResourceType.TrainingData));
            Assert.AreEqual(0, wallet.Get(ResourceType.BattleChip));
            Assert.AreEqual(40, wallet.Add(ResourceType.BattleChip, 40));
            Assert.AreEqual(123, wallet.Get(ResourceType.Food), "the old resources stay");
        }

        [Test]
        public void NewResources_SurviveASaveAndLoad()
        {
            world.Set(ResourceType.TrainingData, 777);
            world.Set(ResourceType.BattleChip, 42);
            TestWorld reloaded = world.Reload(10);
            Assert.AreEqual(777, reloaded.Get(ResourceType.TrainingData));
            Assert.AreEqual(42, reloaded.Get(ResourceType.BattleChip));
        }

        [Test]
        public void NewResources_HaveNamesInBothLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                foreach (Language language in new[] { Language.Turkish, Language.English })
                {
                    Loc.SetLanguage(language);
                    foreach (ResourceType type in NewTypes)
                    {
                        string key = "res." + type.ToString().ToLowerInvariant();
                        Assert.IsTrue(Loc.Has(key), key);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.T(key)), language + " " + key);
                    }
                }
            }
            finally { Loc.SetLanguage(previous); }
        }
    }
}

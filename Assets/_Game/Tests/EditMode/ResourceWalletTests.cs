using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class ResourceWalletTests
    {
        private GameConfig config;
        private PlayerData data;
        private ResourceWallet wallet;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            data = PlayerData.CreateNew(config);
            wallet = new ResourceWallet(data, config.GetCapacity);
        }


        private void ZeroAllBalances()
        {
            foreach (ResourceAmount entry in data.resources) entry.amount = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
        }

        [Test]
        public void Add_IncreasesBalance()
        {
            long before = wallet.Get(ResourceType.Wood);
            long added = wallet.Add(ResourceType.Wood, 250);
            Assert.AreEqual(250, added);
            Assert.AreEqual(before + 250, wallet.Get(ResourceType.Wood));
        }

        [Test]
        public void Add_NegativeOrZero_IsRejected()
        {
            long before = wallet.Get(ResourceType.Food);
            Assert.AreEqual(0, wallet.Add(ResourceType.Food, -100));
            Assert.AreEqual(0, wallet.Add(ResourceType.Food, 0));
            Assert.AreEqual(before, wallet.Get(ResourceType.Food));
        }

        [Test]
        public void Add_ClampsToCapacity()
        {
            long capacity = wallet.GetCapacity(ResourceType.Food);
            wallet.Add(ResourceType.Food, capacity * 2);
            Assert.AreEqual(capacity, wallet.Get(ResourceType.Food));
            Assert.AreEqual(0, wallet.Add(ResourceType.Food, 10));
        }

        [Test]
        public void TrySpend_InsufficientFunds_ChangesNothing()
        {
            long before = wallet.Get(ResourceType.Steel);
            Assert.IsFalse(wallet.TrySpend(ResourceType.Steel, before + 1));
            Assert.AreEqual(before, wallet.Get(ResourceType.Steel));
        }

        [Test]
        public void TrySpend_InvalidAmounts_AreRejected()
        {
            long before = wallet.Get(ResourceType.Gold);
            Assert.IsFalse(wallet.TrySpend(ResourceType.Gold, 0));
            Assert.IsFalse(wallet.TrySpend(ResourceType.Gold, -5));
            Assert.AreEqual(before, wallet.Get(ResourceType.Gold));
        }

        [Test]
        public void TrySpend_ExactBalance_LeavesZeroNeverNegative()
        {
            long balance = wallet.Get(ResourceType.Fuel);
            Assert.IsTrue(wallet.TrySpend(ResourceType.Fuel, balance));
            Assert.AreEqual(0, wallet.Get(ResourceType.Fuel));
            Assert.IsFalse(wallet.TrySpend(ResourceType.Fuel, 1));
            Assert.AreEqual(0, wallet.Get(ResourceType.Fuel));
        }

        [Test]
        public void TrySpendAll_IsAtomic_OnInsufficientSecondLine()
        {
            ZeroAllBalances();
            wallet.Add(ResourceType.Gold, 100);
            wallet.Add(ResourceType.Food, 100);
            var costs = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = 50 },
                new ResourceAmount { type = ResourceType.Food, amount = 200 }
            };
            Assert.IsFalse(wallet.TrySpendAll(costs));
            Assert.AreEqual(100, wallet.Get(ResourceType.Gold));
            Assert.AreEqual(100, wallet.Get(ResourceType.Food));
        }

        [Test]
        public void TrySpendAll_AppliesAllLinesAndRaisesOneChangedPerType()
        {
            ZeroAllBalances();
            wallet.Add(ResourceType.Gold, 100);
            wallet.Add(ResourceType.Food, 100);
            int events = 0;
            wallet.Changed += (_, __) => events++;
            var costs = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = 40 },
                new ResourceAmount { type = ResourceType.Food, amount = 30 }
            };
            Assert.IsTrue(wallet.TrySpendAll(costs));
            Assert.AreEqual(60, wallet.Get(ResourceType.Gold));
            Assert.AreEqual(70, wallet.Get(ResourceType.Food));
            Assert.AreEqual(2, events);
        }

        [Test]
        public void TrySpendAll_RejectsOverflowTotals()
        {
            ZeroAllBalances();
            wallet.Add(ResourceType.Gold, 100);
            var costs = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = long.MaxValue },
                new ResourceAmount { type = ResourceType.Gold, amount = 1 }
            };
            Assert.IsFalse(wallet.TrySpendAll(costs));
            Assert.AreEqual(100, wallet.Get(ResourceType.Gold));
        }

        [Test]
        public void Changed_IsRaisedWithNewBalance()
        {
            int calls = 0;
            long reported = -1;
            wallet.Changed += (type, amount) => { calls++; reported = amount; };

            wallet.Add(ResourceType.Wood, 10);
            Assert.AreEqual(1, calls);
            Assert.AreEqual(wallet.Get(ResourceType.Wood), reported);

            wallet.TrySpend(ResourceType.Wood, 999999999); // rejected -> no event
            Assert.AreEqual(1, calls);
        }
    }
}

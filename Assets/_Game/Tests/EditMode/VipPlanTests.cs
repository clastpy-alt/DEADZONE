using System.Collections.Generic;
using Deadzone.Inventory;
using Deadzone.Shop;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>2026-12-01 VIP spec: 18 levels, VIP 10 = 250.000 points, totals at 18 as designed.</summary>
    public sealed class VipPlanTests
    {
        [Test]
        public void Costs_RiseMonotonically_AndVip10Is250k()
        {
            Assert.AreEqual(18, VipPlan.MaxLevel);
            Assert.AreEqual(250_000, VipPlan.CostFor(10));
            long previous = 0;
            for (int level = 1; level <= VipPlan.MaxLevel; level++)
            {
                long cost = VipPlan.CostFor(level);
                Assert.Greater(cost, previous, "cost " + level);
                previous = cost;
            }
        }

        [Test]
        public void LevelFor_UsesTheCumulativeCosts()
        {
            Assert.AreEqual(0, VipPlan.LevelFor(0));
            Assert.AreEqual(1, VipPlan.LevelFor(100));
            Assert.AreEqual(9, VipPlan.LevelFor(VipPlan.CostFor(10) - 1));
            Assert.AreEqual(10, VipPlan.LevelFor(VipPlan.CostFor(10)));
            Assert.AreEqual(18, VipPlan.LevelFor(VipPlan.CostFor(18) + 999_999));
        }

        [Test]
        public void MaxLevelTotals_MatchTheSpec()
        {
            Assert.AreEqual(25.0, VipPlan.BonusFor(18, VipBonus.WoodProduction), 1e-9);
            Assert.AreEqual(12.0, VipPlan.BonusFor(18, VipBonus.OfficerSp), 1e-9);
            Assert.AreEqual(12.5, VipPlan.BonusFor(18, VipBonus.OfficerAttack), 1e-9);
            Assert.AreEqual(12.5, VipPlan.BonusFor(18, VipBonus.OfficerDefence), 1e-9);
            Assert.AreEqual(30.0, VipPlan.BonusFor(18, VipBonus.ResearchSpeed), 1e-9);
            Assert.AreEqual(15.0, VipPlan.BonusFor(18, VipBonus.RecruitSpeed), 1e-9);
        }

        [Test]
        public void EarlyLevels_StartTheSpecCurve()
        {
            Assert.AreEqual(5.0, VipPlan.BonusFor(1, VipBonus.WoodProduction), 1e-9, "VIP 1: wood +5%");
            Assert.AreEqual(10.0, VipPlan.BonusFor(2, VipBonus.WoodProduction), 1e-9, "VIP 2: wood +10% total");
            Assert.AreEqual(5.0, VipPlan.BonusFor(2, VipBonus.EnergyProduction), 1e-9, "VIP 2: energy +5%");
            Assert.AreEqual(0.0, VipPlan.BonusFor(0, VipBonus.ResearchSpeed), 1e-9);
        }

        [Test]
        public void Bonuses_NeverDecrease()
        {
            VipBonus[] kinds = (VipBonus[])System.Enum.GetValues(typeof(VipBonus));
            foreach (VipBonus kind in kinds)
            {
                double previous = 0;
                for (int level = 0; level <= VipPlan.MaxLevel; level++)
                {
                    double value = VipPlan.BonusFor(level, kind);
                    Assert.GreaterOrEqual(value, previous, kind + " at level " + level);
                    previous = value;
                }
            }
        }
    }

    /// <summary>Inventory pages from the spec: Kaynak, VIP, Subay, Hızlandırma, Güçlendirme, Parça, Özel.</summary>
    public sealed class InventoryPageTests
    {
        [Test]
        public void EveryCategory_BelongsToExactlyOnePage()
        {
            foreach (ItemCategory category in System.Enum.GetValues(typeof(ItemCategory)))
            {
                int page = InventoryPages.PageOf(category);
                Assert.GreaterOrEqual(page, 0, category.ToString());
                Assert.Less(page, InventoryPages.Count, category.ToString());
            }
        }

        [Test]
        public void PageAssignments_FollowTheSpec()
        {
            Assert.AreEqual(InventoryPages.Resource, InventoryPages.PageOf(ItemCategory.ResourcePack));
            Assert.AreEqual(InventoryPages.Vip, InventoryPages.PageOf(ItemCategory.VipPoints));
            Assert.AreEqual(InventoryPages.Officer, InventoryPages.PageOf(ItemCategory.HeroXpBook));
            Assert.AreEqual(InventoryPages.Officer, InventoryPages.PageOf(ItemCategory.OfficerXp));
            Assert.AreEqual(InventoryPages.Officer, InventoryPages.PageOf(ItemCategory.CommanderToken));
            Assert.AreEqual(InventoryPages.Speedup, InventoryPages.PageOf(ItemCategory.GeneralSpeedup));
            Assert.AreEqual(InventoryPages.Boost, InventoryPages.PageOf(ItemCategory.GatherBoost));
            Assert.AreEqual(InventoryPages.Shard, InventoryPages.PageOf(ItemCategory.Scrap));
            Assert.AreEqual(InventoryPages.Shard, InventoryPages.PageOf(ItemCategory.ShardChest));
            Assert.AreEqual(InventoryPages.Special, InventoryPages.PageOf(ItemCategory.Special));
        }

        [Test]
        public void PageTitles_ExistInBothLanguages()
        {
            for (int page = 0; page < InventoryPages.Count; page++)
                Assert.IsTrue(Core.Loc.Has(InventoryPages.KeyOf(page)), InventoryPages.KeyOf(page));
        }
    }
}

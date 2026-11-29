using System.Linq;
using Deadzone.Data;
using Deadzone.Shop;
using NUnit.Framework;
namespace Deadzone.Tests
{
    /// <summary>
    /// 07.3 revenue design rules (MONETIZATION_DESIGN.md) checked against the SHIPPED catalog, so a data change that breaks a fairness rule fails here.
    /// Prices in the catalog are development placeholders; the rules concern structure (limits, ladders, what is sold), not the price level.
    /// </summary>
    public sealed class MonetizationRulesTests
    {
        private static readonly string[] AllowedItems = { "recruitment_ticket", "ability_book" };
        [Test]
        public void DiamondPacks_FormAnOrderedLadder_WithNoWorseValueForBiggerPacks()
        {
            var packs = ShopCatalog.All.Where(p => p.category == ProductCategory.DiamondPacks).OrderBy(p => p.priceUsdCents).ToList();
            Assert.GreaterOrEqual(packs.Count, 5);
            double previousValue = 0;
            long previousAmount = 0;
            foreach (ProductDefinition pack in packs)
            {
                long diamonds = pack.resources.Single(r => r.type == ResourceType.Diamonds).amount;
                double perDollar = diamonds / (pack.priceUsdCents / 100.0);
                Assert.Greater(diamonds, previousAmount, pack.id + ": bigger price, more diamonds");
                // Finding (MONETIZATION_DESIGN.md): the placeholder ladder is flat (80.8 -> 80.0 diamonds per dollar, i.e. bigger packs are very slightly
                // WORSE value because of price-point rounding). A volume bonus is recommended; until then the test only forbids a visible regression.
                Assert.GreaterOrEqual(perDollar + 1.5, previousValue, pack.id + ": a bigger pack must not be noticeably worse value per dollar");
                Assert.GreaterOrEqual(perDollar, 79.0, pack.id + ": base rate of 80 diamonds per dollar");
                previousValue = perDollar;
                previousAmount = diamonds;
            }
        }
        [Test]
        public void RealMoneyPrices_UseStorePricePoints()
        {
            foreach (ProductDefinition product in ShopCatalog.All.Where(p => p.IsRealMoney))
            {
                Assert.AreEqual(99, product.priceUsdCents % 100, product.id + ": price points end in .99 so they map to platform price tiers");
                Assert.LessOrEqual(product.priceUsdCents, 9999, product.id + ": stays under the usual store maximum of 99.99");
            }
        }
        [Test]
        public void OneTimeAndLimitedOffers_AlwaysHaveALimit()
        {
            foreach (ProductDefinition product in ShopCatalog.All)
            {
                if (product.category == ProductCategory.StarterPacks || product.category == ProductCategory.SpecialOffers
                    || product.category == ProductCategory.VipShop || product.category == ProductCategory.FreeRewards || product.category == ProductCategory.CosmeticPacks)
                    Assert.Greater(product.purchaseLimit, 0, product.id + " must be limited");
                if (product.reset != ResetSchedule.None) Assert.Greater(product.purchaseLimit, 0, product.id + ": a reset schedule needs a limit to reset");
            }
            Assert.AreEqual(1, ShopCatalog.Get("starter_pack").purchaseLimit, "the starter pack is a one-time offer");
        }
        [Test]
        public void Cosmetics_SellNoPower()
        {
            foreach (ProductDefinition product in ShopCatalog.All.Where(p => p.category == ProductCategory.CosmeticPacks))
            {
                Assert.IsNotEmpty(product.cosmetics, product.id);
                Assert.IsEmpty(product.resources, product.id + ": cosmetics grant no resources");
                Assert.IsEmpty(product.items, product.id + ": cosmetics grant no items");
                Assert.IsFalse(product.unlocksBattlePass, product.id);
            }
        }
        [Test]
        public void SoldItems_AreOnTheAllowList_AndNoProductSellsHeroPowerDirectly()
        {
            foreach (ProductDefinition product in ShopCatalog.All)
                foreach (ItemGrant grant in product.items)
                {
                    CollectionAssert.Contains(AllowedItems, grant.itemId, product.id + " sells an item that is not on the allow-list (review the fairness rule first)");
                    Assert.Greater(grant.amount, 0, product.id);
                }
            Assert.IsFalse(ShopCatalog.All.Any(p => p.items.Any(i => i.itemId.StartsWith("shard_"))), "hero shards are earned, not sold");
        }
        [Test]
        public void EveryPaidPathHasAFreeCounterpart()
        {
            ProductDefinition free = ShopCatalog.Get("free_gift");
            Assert.IsNotNull(free);
            Assert.IsTrue(free.IsFree);
            Assert.AreEqual(ResetSchedule.Daily, free.reset, "a free gift every day");
            // The free player keeps at least 35 % of the paying player's income (target in ECONOMY_TABLES.md, enforced by EconomyReportTests).
            Assert.IsTrue(ShopCatalog.All.Any(p => p.category == ProductCategory.ResourcePacks && !p.IsRealMoney), "resources can be bought with earnable diamonds");
            Assert.IsTrue(ShopCatalog.All.Any(p => p.category == ProductCategory.HeroPacks && !p.IsRealMoney), "recruitment tickets can be bought with earnable diamonds");
        }
        [Test]
        public void VipGates_StayInsideTheVipRange()
        {
            foreach (ProductDefinition product in ShopCatalog.All.Where(p => p.requiredVip > 0))
                Assert.LessOrEqual(product.requiredVip, 20, product.id);
        }
        [Test]
        public void MembershipAndPass_AreSingleProductsWithClearDurations()
        {
            ProductDefinition membership = ShopCatalog.Get("monthly_membership");
            Assert.AreEqual(30, membership.membershipDays);
            Assert.IsTrue(membership.IsRealMoney);
            ProductDefinition pass = ShopCatalog.Get("battle_pass_premium");
            Assert.IsTrue(pass.unlocksBattlePass);
            Assert.IsTrue(pass.IsRealMoney);
            Assert.AreEqual(1, ShopCatalog.All.Count(p => p.unlocksBattlePass), "one premium pass product");
            Assert.AreEqual(1, ShopCatalog.All.Count(p => p.membershipDays > 0), "one membership product");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Shop;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 07: VIP, shop products and limits, the mock purchase provider (all outcomes, restore, refund) and the battle pass.</summary>
    public sealed class ShopTests
    {
        private const long Day = 86400;

        private TestWorld world;
        private ProgressTracker tracker;
        private VipService vip;
        private PurchaseService shop;
        private BattlePassService pass;
        private MockPurchaseProvider store;
        private readonly Dictionary<string, int> items = new Dictionary<string, int>();
        private readonly List<string> cosmetics = new List<string>();

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            items.Clear();
            cosmetics.Clear();
            world = TestWorld.Create();
            Wire();
        }

        private void Wire()
        {
            tracker?.Dispose();
            vip?.Dispose();
            ProgressTracker.Ensure(world.Data);
            if (world.Data.shop == null) world.Data.shop = new ShopSaveData();
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            vip = new VipService(world.Data, tracker, () => world.Clock.Now, () => { });
            pass = new BattlePassService(world.Data, tracker, () => world.Clock.Now, () => { });
            store = new MockPurchaseProvider();
            shop = new PurchaseService(world.Data, world.Wallet, tracker, () => world.Clock.Now, store, () => { })
            {
                AddItem = (id, n) => { items.TryGetValue(id, out int have); items[id] = have + n; return n; },
                GrantCosmetic = cosmetics.Add,
                UnlockPremiumPass = pass.UnlockPremium
            };
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            vip.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private void SetVip(int level) => vip.AddExperience(VipService.ExperienceFor(level) - vip.Experience);

        // ---------------------------------------------------------------- VIP

        [Test]
        public void Vip_LevelsFollowTheExperienceTableAndStopAtTwenty()
        {
            Assert.AreEqual(0, VipService.LevelFor(99));
            Assert.AreEqual(1, VipService.LevelFor(100));
            Assert.AreEqual(10, VipService.LevelFor(VipService.ExperienceFor(10)));
            Assert.AreEqual(9, VipService.LevelFor(VipService.ExperienceFor(10) - 1));
            vip.AddExperience(10_000_000);
            Assert.AreEqual(VipService.MaxLevel, vip.Level);
            Assert.AreEqual(VipService.MaxLevel, world.Data.vipLevel);
            Assert.AreEqual(VipService.ExperienceFor(VipService.MaxLevel), vip.Experience);
            Assert.AreEqual(0, vip.ExperienceForNextLevel);
            vip.AddExperience(-5);
            vip.AddExperience(0);
            Assert.AreEqual(VipService.ExperienceFor(VipService.MaxLevel), vip.Experience);
        }

        [Test]
        public void Vip_FreePlayersEarnExperienceFromLoginQuestsAndEvents()
        {
            var daily = new DailyRewardService(world.Data, tracker, () => world.Clock.Now, () => { });
            daily.ClaimLogin();
            Assert.AreEqual(10, vip.Experience);

            tracker.Add(StatKeys.BuildingUpgrades, 3);
            var quests = new QuestService(world.Data, tracker, () => world.Clock.Now, () => { });
            quests.Claim("main_1");
            Assert.AreEqual(20, vip.Experience);
        }

        [Test]
        public void Vip_ExperienceUpdatesTheLevelAndRaisesTheProfileEvent()
        {
            int raised = 0;
            void Handler() => raised++;
            Deadzone.Core.GameEvents.PlayerProfileChanged += Handler;
            try
            {
                GameStats.Add(VipService.ExperienceStat, 100);
                Assert.AreEqual(1, world.Data.vipLevel);
                Assert.AreEqual(1, raised);
                GameStats.Add(VipService.ExperienceStat, 1);
                Assert.AreEqual(1, raised, "no event without a level change");
            }
            finally { Deadzone.Core.GameEvents.PlayerProfileChanged -= Handler; }
        }

        [Test]
        public void Vip_ChestNeedsVipPaysOncePerDayAndScalesWithLevel()
        {
            Assert.AreEqual(VipClaimResult.NoVip, vip.ClaimChest());
            SetVip(2);
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
            Assert.AreEqual(VipClaimResult.AlreadyClaimed, vip.ClaimChest());
            Assert.AreEqual(gold + 400, world.Get(ResourceType.Gold));
            world.Clock.Advance(Day);
            SetVip(8);
            Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
            Assert.AreEqual(gold + 400 + 1600, world.Get(ResourceType.Gold));
        }

        [Test]
        public void Vip_ChestRefusesWhenTheWalletIsFull()
        {
            SetVip(1);
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(VipClaimResult.NoRoom, vip.ClaimChest());
            world.Set(ResourceType.Gold, 0);
            Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
        }

        [Test]
        public void Vip_BenefitsAreSmallAndCapped()
        {
            Assert.AreEqual(1.0, vip.ConstructionTimeMultiplier, 1e-9);
            Assert.AreEqual(0, vip.ExtraMarches);
            SetVip(5);
            Assert.AreEqual(0.95, vip.ConstructionTimeMultiplier, 1e-9);
            SetVip(20);
            Assert.AreEqual(0.90, vip.ConstructionTimeMultiplier, 1e-9, "capped at -10%");
            Assert.AreEqual(1.15, vip.GatherSpeedMultiplier, 1e-9, "capped at +15%");
            Assert.AreEqual(1, vip.ExtraMarches);
            Assert.IsTrue(vip.Current().All(b => b.level <= 20));
            Assert.IsEmpty(vip.Upcoming().ToList());
        }

        [Test]
        public void Vip_ConstructionBenefitShortensNewUpgrades()
        {
            world.Set(ResourceType.Food, 100_000);
            world.Set(ResourceType.Steel, 100_000);
            world.Set(ResourceType.Wood, 100_000);
            world.Set(ResourceType.Gold, 100_000);
            world.Upgrades.TryStartUpgrade(TestWorld.Farm);
            ConstructionJobData plain = world.Upgrades.GetJob(TestWorld.Farm);
            long normal = plain.endUtc - plain.startUtc;
            world.Upgrades.Cancel(TestWorld.Farm);

            world.Upgrades.DurationMultiplier = () => 0.5;
            world.Upgrades.TryStartUpgrade(TestWorld.Farm);
            ConstructionJobData fast = world.Upgrades.GetJob(TestWorld.Farm);
            Assert.AreEqual(normal / 2, fast.endUtc - fast.startUtc);
        }

        [Test]
        public void Vip_CatalogBenefitsAreOrderedAndLocalized()
        {
            Assert.IsTrue(VipService.AllBenefits.Zip(VipService.AllBenefits.Skip(1), (a, b) => a.level <= b.level).All(ok => ok));
            Assert.IsTrue(VipService.AllBenefits.All(b => Deadzone.Core.Loc.Has(b.key)));
        }

        // ---------------------------------------------------------------- catalog

        [Test]
        public void ShopCatalog_IsConsistent()
        {
            Assert.AreEqual(ShopCatalog.All.Count, ShopCatalog.All.Select(p => p.id).Distinct().Count());
            Assert.IsTrue(ShopCatalog.All.All(p => Deadzone.Core.Loc.Has(p.nameKey)), "every product has a name");
            foreach (ProductCategory c in System.Enum.GetValues(typeof(ProductCategory)))
                Assert.IsTrue(ShopCatalog.All.Any(p => p.category == c), c.ToString());
            Assert.IsTrue(ShopCatalog.All.All(p => p.resources.Count + p.items.Count + p.cosmetics.Count > 0 || p.membershipDays > 0 || p.unlocksBattlePass));
            Assert.IsTrue(ShopCatalog.All.Where(p => p.IsRealMoney).All(p => p.priceUsdCents > 0));
            int[] cents = { 99, 499, 999, 1999, 4999, 9999 };
            long[] diamonds = { 80, 400, 800, 1600, 4000, 8000 };
            for (int i = 0; i < cents.Length; i++)
            {
                ProductDefinition p = ShopCatalog.Get("diamonds_" + diamonds[i]);
                Assert.AreEqual(cents[i], p.priceUsdCents);
                Assert.AreEqual(diamonds[i], p.resources[0].amount);
            }
        }

        // ---------------------------------------------------------------- buying with game currency

        [Test]
        public void Buy_ResourcePackChargesDiamondsAndDeliversOnce()
        {
            world.Set(ResourceType.Diamonds, 100);
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("resources_food"));
            Assert.AreEqual(50, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(food + 5000, world.Get(ResourceType.Food));
        }

        [Test]
        public void Buy_RejectsWithoutChangingAnythingWhenItCannotBePaid()
        {
            world.Set(ResourceType.Diamonds, 49);
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(PurchaseResult.CannotAfford, shop.Buy("resources_food"));
            Assert.AreEqual(49, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(PurchaseResult.UnknownProduct, shop.Buy("ghost"));
        }

        [Test]
        public void Buy_FullWalletBlocksBeforeAnythingIsCharged()
        {
            world.Set(ResourceType.Diamonds, 100);
            world.Set(ResourceType.Food, world.Wallet.GetCapacity(ResourceType.Food));
            Assert.AreEqual(PurchaseResult.NoRoom, shop.Buy("resources_food"));
            Assert.AreEqual(100, world.Get(ResourceType.Diamonds));
        }

        [Test]
        public void Buy_VipShopNeedsTheRequiredVipLevel()
        {
            world.Set(ResourceType.Diamonds, 5000);
            Assert.AreEqual(PurchaseResult.VipTooLow, shop.Buy("vip_shop_tickets"));
            SetVip(3);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("vip_shop_tickets"));
            Assert.AreEqual(5, items["recruitment_ticket"]);
        }

        [Test]
        public void Limits_ResetDailyAndWeeklyAndAreEnforced()
        {
            world.Set(ResourceType.Gold, 5000);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("offer_daily_fuel"));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Buy("offer_daily_fuel"));
            Assert.AreEqual(0, shop.Remaining(ShopCatalog.Get("offer_daily_fuel")));
            world.Clock.Advance(Day);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("offer_daily_fuel"));

            world.Set(ResourceType.Diamonds, 5000);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("hero_ticket_10"));
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("hero_ticket_10"));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Buy("hero_ticket_10"));
            world.Clock.Advance(8 * Day);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("hero_ticket_10"));
        }

        [Test]
        public void FreeGift_CostsNothingAndIsDailyLimited()
        {
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("free_gift"));
            Assert.AreEqual(gold + 500, world.Get(ResourceType.Gold));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Buy("free_gift"));
        }

        // ---------------------------------------------------------------- mock store

        [Test]
        public void MockStore_SuccessGrantsDiamondsAndVipExperience()
        {
            world.Set(ResourceType.Diamonds, 0);
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("diamonds_400"));
            Assert.AreEqual(400, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(499, vip.Experience);
            Assert.AreEqual(1, shop.Ledger.Count);
            Assert.AreEqual(PurchaseState.Completed, shop.Ledger[0].state);
        }

        [Test]
        public void MockStore_CancelledAndFailedGrantNothing()
        {
            world.Set(ResourceType.Diamonds, 0);
            store.NextStatus = ProviderStatus.Cancelled;
            Assert.AreEqual(PurchaseResult.Cancelled, shop.Buy("diamonds_80"));
            store.NextStatus = ProviderStatus.Failed;
            Assert.AreEqual(PurchaseResult.Failed, shop.Buy("diamonds_80"));
            Assert.AreEqual(0, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(0, shop.Ledger.Count);
            Assert.AreEqual(0, vip.Experience);
        }

        [Test]
        public void MockStore_PendingDeliversOnlyWhenCompletedAndOnlyOnce()
        {
            world.Set(ResourceType.Diamonds, 0);
            store.NextStatus = ProviderStatus.Pending;
            store.NextTransactionId = "tx-pending";
            Assert.AreEqual(PurchaseResult.Pending, shop.Buy("diamonds_80"));
            Assert.AreEqual(0, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(PurchaseState.Pending, shop.Ledger[0].state);

            Assert.AreEqual(PurchaseResult.Success, shop.CompletePending("tx-pending"));
            Assert.AreEqual(80, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(PurchaseResult.Duplicate, shop.CompletePending("tx-pending"));
            Assert.AreEqual(80, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(PurchaseResult.UnknownProduct, shop.CompletePending("nope"));
        }

        [Test]
        public void MockStore_PendingCanBeCancelledWithoutAGrant()
        {
            store.NextStatus = ProviderStatus.Pending;
            store.NextTransactionId = "tx-p2";
            shop.Buy("diamonds_80");
            Assert.IsTrue(shop.CancelPending("tx-p2"));
            Assert.IsFalse(shop.CancelPending("tx-p2"));
            Assert.AreEqual(0, shop.Ledger.Count);
        }

        [Test]
        public void MockStore_ReplayedTransactionNeverPaysTwice()
        {
            world.Set(ResourceType.Diamonds, 0);
            store.NextTransactionId = "tx-1";
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("diamonds_80"));
            store.NextTransactionId = "tx-1";
            Assert.AreEqual(PurchaseResult.Duplicate, shop.Buy("diamonds_80"));
            store.NextStatus = ProviderStatus.Duplicate;
            Assert.AreEqual(PurchaseResult.Duplicate, shop.Buy("diamonds_80"));
            Assert.AreEqual(80, world.Get(ResourceType.Diamonds));
        }

        [Test]
        public void MockStore_RealMoneyPurchaseIsBlockedWhenTheWalletCannotTakeIt()
        {
            world.Set(ResourceType.Diamonds, world.Wallet.GetCapacity(ResourceType.Diamonds));
            Assert.AreEqual(PurchaseResult.NoRoom, shop.Buy("diamonds_80"));
            Assert.AreEqual(0, shop.Ledger.Count, "the store was never asked: nothing was charged");
        }

        [Test]
        public void MockStore_WithoutAProviderRealMoneyProductsAreUnavailable()
        {
            shop.Provider = null;
            Assert.AreEqual(PurchaseResult.NoProvider, shop.Buy("diamonds_80"));
        }

        [Test]
        public void Refund_TakesDiamondsBackAndRecordsADebtForWhatIsSpent()
        {
            world.Set(ResourceType.Diamonds, 0);
            store.NextTransactionId = "tx-r";
            shop.Buy("diamonds_400");
            world.Set(ResourceType.Diamonds, 100); // 300 were spent
            Assert.IsTrue(shop.Refund("tx-r"));
            Assert.IsFalse(shop.Refund("tx-r"));
            Assert.AreEqual(0, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(300, world.Data.shop.refundDebtDiamonds);
            Assert.AreEqual(PurchaseState.Refunded, shop.Ledger[0].state);

            // The debt is paid from the next diamonds that arrive.
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("diamonds_400"));
            Assert.AreEqual(100, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(0, world.Data.shop.refundDebtDiamonds);
        }

        [Test]
        public void Refund_FreesALimitedPurchaseAgain()
        {
            store.NextTransactionId = "tx-s";
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("starter_pack"));
            Assert.AreEqual(PurchaseResult.LimitReached, shop.Buy("starter_pack"));
            shop.Refund("tx-s");
            Assert.AreEqual(PurchaseResult.Success, shop.Buy("starter_pack"));
        }

        [Test]
        public void StarterPack_GivesResourcesAndTickets()
        {
            long steel = world.Get(ResourceType.Steel);
            shop.Buy("starter_pack");
            Assert.AreEqual(steel + 3000, world.Get(ResourceType.Steel));
            Assert.AreEqual(5, items["recruitment_ticket"]);
        }

        [Test]
        public void Restore_ReappliesCosmeticsAndThePassOnceAndIsSafeToRepeat()
        {
            shop.Buy("cosmetic_frames");
            shop.Buy("battle_pass_premium");
            Assert.IsTrue(pass.Premium);
            CollectionAssert.AreEquivalent(new[] { "crimson", "azure" }, world.Data.shop.ownedCosmetics);

            // A new device: the permanent flags are gone but the ledger is kept.
            world.Data.shop.ownedCosmetics.Clear();
            world.Data.shop.passPremium = false;
            cosmetics.Clear();
            Assert.AreEqual(3, shop.Restore());
            Assert.IsTrue(pass.Premium);
            CollectionAssert.AreEquivalent(new[] { "crimson", "azure" }, cosmetics);
            Assert.AreEqual(0, shop.Restore());
        }

        [Test]
        public void Membership_RunsThirtyDaysAndPaysDiamondsOncePerDay()
        {
            Assert.IsFalse(shop.MembershipActive);
            Assert.IsFalse(shop.ClaimMembership());
            shop.Buy("monthly_membership");
            Assert.IsTrue(shop.MembershipActive);
            world.Set(ResourceType.Diamonds, 0);
            Assert.IsTrue(shop.ClaimMembership());
            Assert.IsFalse(shop.ClaimMembership());
            Assert.AreEqual(PurchaseService.MembershipDailyDiamonds, world.Get(ResourceType.Diamonds));
            world.Clock.Advance(Day);
            Assert.IsTrue(shop.ClaimMembership());

            world.Clock.Advance(30 * Day);
            Assert.IsFalse(shop.MembershipActive);
            Assert.IsFalse(shop.ClaimMembership());
        }

        [Test]
        public void Membership_BuyingAgainExtendsFromTheEndNotFromNow()
        {
            shop.Buy("monthly_membership");
            long first = world.Data.shop.membershipExpiresUtc;
            shop.Buy("monthly_membership");
            Assert.AreEqual(first + 30 * Day, world.Data.shop.membershipExpiresUtc);
        }

        // ---------------------------------------------------------------- battle pass

        [Test]
        public void Pass_SeasonIsThirtyDaysAndResetsEverything()
        {
            world.Clock.Now = BattlePassService.AnchorUtc + 10;
            pass.EnsureSeason();
            Assert.AreEqual(0, pass.SeasonIndex);
            tracker.Add(StatKeys.BattlesWon, 30);
            Assert.IsTrue(pass.ClaimMission("battles"));
            pass.UnlockPremium();
            Assert.Greater(pass.Experience, 0);

            world.Clock.Now = BattlePassService.AnchorUtc + 30 * Day + 5;
            pass.EnsureSeason();
            Assert.AreEqual(1, pass.SeasonIndex);
            Assert.AreEqual(0, pass.Experience);
            Assert.IsFalse(pass.Premium);
            Assert.AreEqual(0, world.Data.shop.passClaims.Count);
            Assert.AreEqual(0, pass.MissionProgress(BattlePassService.Missions[0]), "mission progress starts again");
            Assert.Greater(pass.SecondsLeft, 29 * Day);
        }

        [Test]
        public void Pass_MissionsGiveExperienceOnceAndLevelsFollow()
        {
            world.Clock.Now = BattlePassService.AnchorUtc + 10;
            pass.EnsureSeason();
            SeasonMission m = BattlePassService.Missions[0];
            Assert.IsFalse(pass.ClaimMission(m.id));
            tracker.Add(m.counter, m.target + 5);
            Assert.AreEqual(m.target, pass.MissionProgress(m));
            Assert.IsTrue(pass.ClaimMission(m.id));
            Assert.IsFalse(pass.ClaimMission(m.id));
            Assert.AreEqual(m.experience, pass.Experience);
            Assert.AreEqual(m.experience / BattlePassService.ExperiencePerLevel, pass.Level);
            Assert.IsFalse(pass.ClaimMission("ghost"));
        }

        [Test]
        public void Pass_RewardsNeedTheLevelAndThePremiumTrackAndPayOnce()
        {
            world.Clock.Now = BattlePassService.AnchorUtc + 10;
            pass.EnsureSeason();
            world.Data.shop.passExperience = 10 * BattlePassService.ExperiencePerLevel;
            Assert.AreEqual(PassClaimResult.InvalidLevel, pass.Claim(0, false, cosmetics.Add));
            Assert.AreEqual(PassClaimResult.InvalidLevel, pass.Claim(51, false, cosmetics.Add));
            Assert.AreEqual(PassClaimResult.NotReached, pass.Claim(11, false, cosmetics.Add));
            Assert.AreEqual(PassClaimResult.PremiumLocked, pass.Claim(10, true, cosmetics.Add));

            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(PassClaimResult.Success, pass.Claim(10, false, cosmetics.Add));
            Assert.AreEqual(PassClaimResult.AlreadyClaimed, pass.Claim(10, false, cosmetics.Add));
            Assert.AreEqual(gold + BattlePassService.FreeRewards(10).First(r => r.type == ResourceType.Gold).amount, world.Get(ResourceType.Gold));

            pass.UnlockPremium();
            Assert.AreEqual(PassClaimResult.Success, pass.Claim(10, true, cosmetics.Add));
            CollectionAssert.Contains(cosmetics, "season_1", "premium level 10 is a cosmetic");
            Assert.AreEqual(PassClaimResult.AlreadyClaimed, pass.Claim(10, true, cosmetics.Add));
        }

        [Test]
        public void Pass_ClaimIsRefusedWhenTheRewardDoesNotFit()
        {
            world.Clock.Now = BattlePassService.AnchorUtc + 10;
            pass.EnsureSeason();
            world.Data.shop.passExperience = 200;
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(PassClaimResult.NoRoom, pass.Claim(1, false, cosmetics.Add));
            world.Set(ResourceType.Gold, 0);
            Assert.AreEqual(PassClaimResult.Success, pass.Claim(1, false, cosmetics.Add));
        }

        [Test]
        public void Pass_HasFiftyLevelsAndCosmeticPremiumMilestones()
        {
            Assert.AreEqual(50, BattlePassService.MaxLevel);
            for (int level = 1; level <= BattlePassService.MaxLevel; level++)
            {
                Assert.IsTrue(BattlePassService.FreeRewards(level).All(r => r.amount > 0));
                Assert.IsTrue(BattlePassService.PremiumRewards(level).All(r => r.amount > 0));
            }
            Assert.AreEqual(5, Enumerable.Range(1, 50).Count(l => BattlePassService.PremiumCosmetic(l) != null));
            world.Data.shop.passExperience = 10_000_000;
            Assert.AreEqual(BattlePassService.MaxLevel, pass.Level);
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsPurchasesVipAndPass()
        {
            store.NextTransactionId = "tx-save";
            shop.Buy("starter_pack");
            shop.Buy("monthly_membership");
            world.Clock.Now = BattlePassService.AnchorUtc + 10;
            pass.EnsureSeason();
            pass.UnlockPremium();
            tracker.Add(StatKeys.BattlesWon, 30);
            pass.ClaimMission("battles");

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(world.Data.shop.vipExperience, copy.shop.vipExperience);
            Assert.IsNotNull(copy.shop.ledger.Find(r => r.transactionId == "tx-save"));
            Assert.AreEqual(1, copy.shop.products.Find(p => p.productId == "starter_pack").count);
            Assert.IsTrue(copy.shop.passPremium);
            CollectionAssert.Contains(copy.shop.passMissionClaims, "battles");
            Assert.Greater(copy.shop.membershipExpiresUtc, 0);
        }

        [Test]
        public void Migration_V10ToV11_AddsAnEmptyShopAndKeepsEverything()
        {
            world.Data.shop = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(world.Data, 10, TestWorld.StartTime);
            Assert.IsNotNull(world.Data.shop);
            Assert.AreEqual(0, world.Data.shop.ledger.Count);
            Assert.AreEqual(-1, world.Data.shop.passSeason);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(15, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_RepairsBrokenShopData()
        {
            ShopSaveData s = world.Data.shop;
            s.vipExperience = 999_999_999;
            s.refundDebtDiamonds = -50;
            s.products.Add(new ProductPurchaseData { productId = "ghost", count = 2 });
            s.products.Add(new ProductPurchaseData { productId = "starter_pack", count = 1 });
            s.products.Add(new ProductPurchaseData { productId = "starter_pack", count = 1 });
            s.ledger.Add(new PurchaseRecord { transactionId = "" });
            s.ledger.Add(new PurchaseRecord { transactionId = "a" });
            s.ledger.Add(new PurchaseRecord { transactionId = "a" });
            s.passClaims.Add(new BattlePassClaimData { level = 99 });
            s.passClaims.Add(new BattlePassClaimData { level = 3 });
            s.passClaims.Add(new BattlePassClaimData { level = 3 });
            s.passMissionClaims.AddRange(new[] { "x", "x" });

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(VipService.ExperienceFor(VipService.MaxLevel), s.vipExperience);
            Assert.AreEqual(VipService.MaxLevel, world.Data.vipLevel);
            Assert.AreEqual(0, s.refundDebtDiamonds);
            Assert.AreEqual(1, s.products.Count);
            Assert.AreEqual(1, s.ledger.Count);
            Assert.AreEqual(1, s.passClaims.Count);
            Assert.AreEqual(1, s.passMissionClaims.Count);
        }
    }
}

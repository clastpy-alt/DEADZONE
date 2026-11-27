using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Progress;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    public enum ProviderStatus { Success, Cancelled, Failed, Pending, Duplicate }

    public struct ProviderResult
    {
        public ProviderStatus status;
        public string transactionId;
    }

    /// <summary>
    /// Store boundary. Only a mock exists: moving to the real Unity IAP needs the user's approval, and an online release must verify every
    /// receipt on a server before anything is granted.
    /// </summary>
    public interface IPurchaseProvider
    {
        ProviderResult RequestPurchase(ProductDefinition product);
    }

    /// <summary>Scriptable test store: the next request ends with <see cref="NextStatus"/> (optionally with a fixed transaction id).</summary>
    public sealed class MockPurchaseProvider : IPurchaseProvider
    {
        private int counter;
        public ProviderStatus NextStatus = ProviderStatus.Success;
        public string NextTransactionId;

        public ProviderResult RequestPurchase(ProductDefinition product)
        {
            string id = NextTransactionId ?? "mock-" + (++counter) + "-" + product.id;
            NextTransactionId = null;
            return new ProviderResult { status = NextStatus, transactionId = id };
        }
    }

    public enum PurchaseResult
    {
        Success, UnknownProduct, VipTooLow, LimitReached, CannotAfford, NoRoom, Cancelled, Failed, Pending, Duplicate, NoProvider
    }

    /// <summary>
    /// Buying: validation, payment (game currency all-or-nothing or the purchase provider), delivery exactly once, purchase limits with reset
    /// schedules, membership, restore and refund. Delivery is recorded in a ledger keyed by transaction id so a replayed transaction never
    /// pays twice.
    /// </summary>
    public sealed class PurchaseService
    {
        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly ProgressTracker tracker;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public IPurchaseProvider Provider { get; set; }
        /// <summary>Gives inventory items (set by Game). Returns the amount actually added.</summary>
        public Func<string, int, int> AddItem { get; set; }
        /// <summary>Unlocks cosmetic frames or titles (set by Game).</summary>
        public Action<string> GrantCosmetic { get; set; }
        public Action UnlockPremiumPass { get; set; }

        public PurchaseService(PlayerData data, ResourceWallet wallet, ProgressTracker tracker, Func<long> utcNow, IPurchaseProvider provider, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.tracker = tracker;
            this.now = utcNow;
            this.Provider = provider;
            this.onChanged = onChanged;
        }

        private ShopSaveData Shop => data.shop;
        public IReadOnlyList<PurchaseRecord> Ledger => Shop.ledger;

        // ------------------------------------------------------------------ limits

        private long PeriodOf(ProductDefinition p)
        {
            long day = ProgressTracker.DayIndex(now());
            switch (p.reset)
            {
                case ResetSchedule.Daily: return day;
                case ResetSchedule.Weekly: return ProgressTracker.WeekIndex(now());
                case ResetSchedule.Monthly: return day / 30;
                default: return 0;
            }
        }

        public int PurchasedCount(ProductDefinition p)
        {
            ProductPurchaseData d = Shop.products.Find(x => x.productId == p.id);
            return d == null || d.periodId != PeriodOf(p) ? 0 : d.count;
        }

        public int Remaining(ProductDefinition p) => p.purchaseLimit <= 0 ? int.MaxValue : Math.Max(0, p.purchaseLimit - PurchasedCount(p));

        private void CountPurchase(ProductDefinition p, int delta)
        {
            ProductPurchaseData d = Shop.products.Find(x => x.productId == p.id);
            long period = PeriodOf(p);
            if (d == null) { d = new ProductPurchaseData { productId = p.id, periodId = period }; Shop.products.Add(d); }
            if (d.periodId != period) { d.periodId = period; d.count = 0; }
            d.count = Math.Max(0, d.count + delta);
        }

        // ------------------------------------------------------------------ buying

        public PurchaseResult CanBuy(string productId)
        {
            ProductDefinition p = ShopCatalog.Get(productId);
            if (p == null) return PurchaseResult.UnknownProduct;
            if (data.vipLevel < p.requiredVip) return PurchaseResult.VipTooLow;
            if (Remaining(p) <= 0) return PurchaseResult.LimitReached;
            if (!p.IsRealMoney && p.costAmount > 0 && wallet.Get(p.costType) < p.costAmount) return PurchaseResult.CannotAfford;
            if (p.IsRealMoney && Provider == null) return PurchaseResult.NoProvider;
            if (!tracker.CanReceive(Spendable(p))) return PurchaseResult.NoRoom;
            return PurchaseResult.Success;
        }

        /// <summary>The wallet rewards of a product as they will arrive (a refund debt is taken from diamonds first).</summary>
        private List<ResourceAmount> Spendable(ProductDefinition p)
        {
            var list = new List<ResourceAmount>();
            foreach (ResourceAmount r in p.resources)
            {
                long amount = r.amount;
                if (r.type == ResourceType.Diamonds && Shop.refundDebtDiamonds > 0) amount -= Math.Min(amount, Shop.refundDebtDiamonds);
                if (amount > 0) list.Add(new ResourceAmount { type = r.type, amount = amount });
            }
            return list;
        }

        public PurchaseResult Buy(string productId)
        {
            PurchaseResult check = CanBuy(productId);
            if (check != PurchaseResult.Success) return check;
            ProductDefinition p = ShopCatalog.Get(productId);

            if (p.IsRealMoney)
            {
                ProviderResult result = Provider.RequestPurchase(p);
                if (!string.IsNullOrEmpty(result.transactionId) && Shop.ledger.Exists(r => r.transactionId == result.transactionId)) return PurchaseResult.Duplicate;
                switch (result.status)
                {
                    case ProviderStatus.Cancelled: return PurchaseResult.Cancelled;
                    case ProviderStatus.Failed: return PurchaseResult.Failed;
                    case ProviderStatus.Duplicate: return PurchaseResult.Duplicate;
                    case ProviderStatus.Pending:
                        Shop.ledger.Add(new PurchaseRecord { transactionId = result.transactionId, productId = p.id, utc = now(), state = PurchaseState.Pending });
                        onChanged?.Invoke();
                        return PurchaseResult.Pending;
                }
                Deliver(p, result.transactionId);
                return PurchaseResult.Success;
            }

            if (p.costAmount > 0 && !wallet.TrySpend(p.costType, p.costAmount)) return PurchaseResult.CannotAfford;
            Deliver(p, p.IsFree ? null : "game-" + Guid.NewGuid().ToString("N"));
            return PurchaseResult.Success;
        }

        /// <summary>Completes a pending store purchase (the store reported success later). Delivered once.</summary>
        public PurchaseResult CompletePending(string transactionId)
        {
            PurchaseRecord record = Shop.ledger.Find(r => r.transactionId == transactionId);
            if (record == null) return PurchaseResult.UnknownProduct;
            if (record.state != PurchaseState.Pending) return PurchaseResult.Duplicate;
            ProductDefinition p = ShopCatalog.Get(record.productId);
            if (p == null) return PurchaseResult.UnknownProduct;
            if (!tracker.CanReceive(Spendable(p))) return PurchaseResult.NoRoom;
            Shop.ledger.Remove(record);
            Deliver(p, transactionId);
            return PurchaseResult.Success;
        }

        /// <summary>The store cancelled a pending purchase: nothing was granted, the entry is removed.</summary>
        public bool CancelPending(string transactionId)
        {
            PurchaseRecord record = Shop.ledger.Find(r => r.transactionId == transactionId && r.state == PurchaseState.Pending);
            if (record == null) return false;
            Shop.ledger.Remove(record);
            onChanged?.Invoke();
            return true;
        }

        private void Deliver(ProductDefinition p, string transactionId)
        {
            long diamonds = 0;
            foreach (ResourceAmount r in p.resources)
            {
                long amount = r.amount;
                if (r.type == ResourceType.Diamonds && Shop.refundDebtDiamonds > 0)
                {
                    long paidOff = Math.Min(amount, Shop.refundDebtDiamonds);
                    Shop.refundDebtDiamonds -= paidOff;
                    amount -= paidOff;
                }
                long added = amount > 0 ? wallet.Add(r.type, amount) : 0;
                if (r.type == ResourceType.Diamonds) diamonds += added;
            }
            foreach (ItemGrant item in p.items) AddItem?.Invoke(item.itemId, item.amount);
            foreach (string cosmetic in p.cosmetics) { GrantCosmetic?.Invoke(cosmetic); if (!Shop.ownedCosmetics.Contains(cosmetic)) Shop.ownedCosmetics.Add(cosmetic); }
            if (p.membershipDays > 0) Shop.membershipExpiresUtc = Math.Max(Shop.membershipExpiresUtc, now()) + p.membershipDays * 86400L;
            if (p.unlocksBattlePass) UnlockPremiumPass?.Invoke();
            CountPurchase(p, 1);
            if (p.vipExperience > 0) GameStats.Add(VipService.ExperienceStat, p.vipExperience);

            if (!string.IsNullOrEmpty(transactionId))
                Shop.ledger.Add(new PurchaseRecord { transactionId = transactionId, productId = p.id, utc = now(), state = PurchaseState.Completed, grantedDiamonds = diamonds });
            onChanged?.Invoke();
        }

        // ------------------------------------------------------------------ refund and restore

        /// <summary>The store refunded a purchase: the diamonds are taken back (what is already spent becomes a debt paid from future diamonds).</summary>
        public bool Refund(string transactionId)
        {
            PurchaseRecord record = Shop.ledger.Find(r => r.transactionId == transactionId);
            if (record == null || record.state != PurchaseState.Completed) return false;
            record.state = PurchaseState.Refunded;
            ProductDefinition p = ShopCatalog.Get(record.productId);
            if (p != null) CountPurchase(p, -1);

            long take = Math.Min(wallet.Get(ResourceType.Diamonds), record.grantedDiamonds);
            if (take > 0) wallet.TrySpend(ResourceType.Diamonds, take);
            Shop.refundDebtDiamonds += record.grantedDiamonds - take;
            onChanged?.Invoke();
            return true;
        }

        /// <summary>Re-applies everything that is permanent (cosmetics, premium pass) from the ledger. Safe to call any number of times.</summary>
        public int Restore()
        {
            int restored = 0;
            foreach (PurchaseRecord record in Shop.ledger)
            {
                if (record.state != PurchaseState.Completed) continue;
                ProductDefinition p = ShopCatalog.Get(record.productId);
                if (p == null) continue;
                foreach (string cosmetic in p.cosmetics)
                {
                    if (Shop.ownedCosmetics.Contains(cosmetic)) continue;
                    Shop.ownedCosmetics.Add(cosmetic);
                    GrantCosmetic?.Invoke(cosmetic);
                    restored++;
                }
                if (p.unlocksBattlePass && !Shop.passPremium) { UnlockPremiumPass?.Invoke(); restored++; }
            }
            if (restored > 0) onChanged?.Invoke();
            return restored;
        }

        // ------------------------------------------------------------------ monthly membership

        public bool MembershipActive => Shop.membershipExpiresUtc > now();
        public long MembershipSecondsLeft => Math.Max(0, Shop.membershipExpiresUtc - now());
        public bool CanClaimMembership => MembershipActive && Shop.membershipLastClaimDay != ProgressTracker.DayIndex(now());
        public const long MembershipDailyDiamonds = 50;

        public bool ClaimMembership()
        {
            if (!CanClaimMembership) return false;
            var reward = new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Diamonds, amount = MembershipDailyDiamonds } };
            if (!tracker.CanReceive(reward)) return false;
            Shop.membershipLastClaimDay = ProgressTracker.DayIndex(now());
            tracker.Grant(reward);
            onChanged?.Invoke();
            return true;
        }
    }
}

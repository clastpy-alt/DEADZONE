using System;
using System.Collections.Generic;
using Deadzone.Progress;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum PurchaseState { Pending = 0, Completed = 1, Refunded = 2 }

    [Serializable]
    public sealed class PurchaseRecord
    {
        public string transactionId;
        public string productId;
        public long utc;
        public PurchaseState state;
        public long grantedDiamonds;
    }

    /// <summary>How many times a product was bought in the current reset period.</summary>
    [Serializable]
    public sealed class ProductPurchaseData
    {
        public string productId;
        public long periodId;
        public int count;
    }

    [Serializable]
    public sealed class BattlePassClaimData
    {
        public int level;
        public bool premium;
    }

    /// <summary>Save-version-11 data: VIP, purchases, membership and the battle pass.</summary>
    [Serializable]
    public sealed class ShopSaveData
    {
        public long vipExperience;
        /// <summary>EV.06 lucky wheel: last free-spin day and the deterministic segment (old saves: -1).</summary>
        public long wheelDay = -1;
        /// <summary>4.txt: one-time VIP level rewards (bit per level) and the first-purchase bonus flag.</summary>
        public long vipLevelClaims;
        public bool firstPurchaseRewarded;
        public int wheelSegment;
        public long vipChestDay = -1;
        public List<ProductPurchaseData> products = new List<ProductPurchaseData>();
        public List<PurchaseRecord> ledger = new List<PurchaseRecord>();
        public long membershipExpiresUtc;
        public long membershipLastClaimDay = -1;
        public long refundDebtDiamonds;
        public long passSeason = -1;
        public long passExperience;
        public bool passPremium;
        public List<BattlePassClaimData> passClaims = new List<BattlePassClaimData>();
        public List<CounterData> passMissionBaselines = new List<CounterData>();
        public List<string> passMissionClaims = new List<string>();
        public List<string> ownedCosmetics = new List<string>();
    }
}

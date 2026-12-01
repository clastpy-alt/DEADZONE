using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    public enum VipRewardResult { Success, LevelTooHigh, AlreadyClaimed, NoRoom }

    /// <summary>
    /// 4.txt VIP one-time level rewards and the first-purchase bonus. Both are paid exactly once per save and
    /// all-or-nothing; the claim state lives in the shop save block.
    /// </summary>
    public sealed class VipRewardsService
    {
        public const int MaxLevel = VipPlan.MaxLevel;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public VipRewardsService(PlayerData data, ResourceWallet wallet, Func<long> now, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.now = now;
            this.onChanged = onChanged;
        }

        private ShopSaveData Shop => data.shop;

        /// <summary>Rewards for reaching a level (design seed: diamonds and steel grow with the level).</summary>
        public static List<ResourceAmount> RewardsFor(int level) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Diamonds, amount = 20 + level * 5L },
            new ResourceAmount { type = ResourceType.Steel, amount = 500L * level },
            new ResourceAmount { type = ResourceType.Gold, amount = 250L * level }
        };

        public bool IsClaimed(int level) => level >= 1 && level <= MaxLevel && (Shop.vipLevelClaims & (1L << (level - 1))) != 0;

        public VipRewardResult ClaimLevel(int currentVipLevel, int level, out List<ResourceAmount> paid)
        {
            paid = null;
            if (level < 1 || level > MaxLevel) return VipRewardResult.LevelTooHigh;
            if (level > currentVipLevel) return VipRewardResult.LevelTooHigh;
            if (IsClaimed(level)) return VipRewardResult.AlreadyClaimed;
            List<ResourceAmount> rewards = RewardsFor(level);
            foreach (ResourceAmount reward in rewards)
                if (wallet.GetCapacity(reward.type) - wallet.Get(reward.type) < reward.amount) return VipRewardResult.NoRoom;
            foreach (ResourceAmount reward in rewards) wallet.Add(reward.type, reward.amount);
            Shop.vipLevelClaims |= 1L << (level - 1);
            paid = rewards;
            onChanged?.Invoke();
            return VipRewardResult.Success;
        }

        /// <summary>First purchase bonus: only after a real purchase exists and only once.</summary>
        public bool FirstPurchaseClaimed => Shop.firstPurchaseRewarded;

        public bool TryGrantFirstPurchaseBonus(out List<ResourceAmount> paid)
        {
            paid = null;
            if (Shop.firstPurchaseRewarded) return false;
            if (Shop.ledger == null || Shop.ledger.Count == 0) return false;
            var rewards = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Diamonds, amount = 100 },
                new ResourceAmount { type = ResourceType.Gold, amount = 500 }
            };
            foreach (ResourceAmount reward in rewards)
                if (wallet.GetCapacity(reward.type) - wallet.Get(reward.type) < reward.amount) return false;
            foreach (ResourceAmount reward in rewards) wallet.Add(reward.type, reward.amount);
            Shop.firstPurchaseRewarded = true;
            paid = rewards;
            onChanged?.Invoke();
            return true;
        }
    }
}

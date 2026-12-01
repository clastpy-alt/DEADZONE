using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    public enum WheelSpinResult { Success, AlreadySpun, NoRoom }

    public readonly struct WheelReward
    {
        public readonly ResourceType Resource;
        public readonly long Amount;
        public readonly string ItemId;

        public WheelReward(ResourceType resource, long amount, string itemId = null)
        {
            Resource = resource; Amount = amount; ItemId = itemId;
        }
    }

    /// <summary>
    /// EV.06 lucky wheel: one free spin per day with a deterministic result, so reloading the save cannot reroll.
    /// Rewards are paid all-or-nothing; a full storage reports NoRoom and the spin stays available.
    /// </summary>
    public sealed class LuckyWheelService
    {
        public const int SegmentCount = 8;

        private static readonly WheelReward[] Segments =
        {
            new WheelReward(ResourceType.Food, 2_000),
            new WheelReward(ResourceType.Steel, 1_500),
            new WheelReward(ResourceType.Fuel, 1_000),
            new WheelReward(ResourceType.Gold, 300),
            new WheelReward(ResourceType.Wood, 2_000),
            new WheelReward(ResourceType.Steel, 3_000),
            new WheelReward(ResourceType.Gold, 500),
            new WheelReward(ResourceType.Diamonds, 10)
        };

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly Func<long> now;
        private readonly Action onChanged;

        public LuckyWheelService(PlayerData data, ResourceWallet wallet, Func<long> now, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.now = now;
            this.onChanged = onChanged;
        }

        private ShopSaveData Shop => data.shop;
        public static IReadOnlyList<WheelReward> AllSegments => Segments;

        public long DayIndex => now() / 86400;
        public bool CanSpin => Shop.wheelDay != DayIndex;
        public int LastSegment => Shop.wheelSegment;

        /// <summary>Deterministic segment for a day: the same save cannot reroll by restarting.</summary>
        public int SegmentFor(long day)
        {
            unchecked
            {
                int hash = (int)(day * 2654435761u) ^ (data.playerId ?? "").GetHashCode();
                return Math.Abs(hash) % SegmentCount;
            }
        }

        public WheelSpinResult Spin(out WheelReward reward)
        {
            reward = default;
            if (!CanSpin) return WheelSpinResult.AlreadySpun;
            int segment = SegmentFor(DayIndex);
            WheelReward candidate = Segments[segment];
            if (wallet.GetCapacity(candidate.Resource) - wallet.Get(candidate.Resource) < candidate.Amount)
                return WheelSpinResult.NoRoom;
            wallet.Add(candidate.Resource, candidate.Amount);
            Shop.wheelDay = DayIndex;
            Shop.wheelSegment = segment;
            reward = candidate;
            onChanged?.Invoke();
            return WheelSpinResult.Success;
        }
    }
}

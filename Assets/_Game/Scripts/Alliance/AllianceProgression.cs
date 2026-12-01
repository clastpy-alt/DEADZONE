using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Alliance
{
    /// <summary>
    /// AL.02 alliance progression: levels from shared contribution points, alliance credits and a per-level
    /// capped resource treasury. All state lives in the existing alliance save block.
    /// </summary>
    public sealed class AllianceProgressionService
    {
        public const int MaxLevel = 10;
        public const long CreditsPerContribution = 1;

        private static readonly long[] LevelPoints = { 0, 5_000, 15_000, 35_000, 70_000, 120_000, 200_000, 320_000, 500_000, 750_000 };

        private readonly AllianceSaveData state;
        private readonly Action onChanged;

        public AllianceProgressionService(AllianceSaveData state, Action onChanged)
        {
            this.state = state;
            this.onChanged = onChanged;
            Ensure();
        }

        public int Level => LevelFor(state.upgradePoints);
        public long UpgradePoints => state.upgradePoints;
        public long Credits => state.credits;

        public static int LevelFor(long points)
        {
            int level = 1;
            for (int i = 1; i < LevelPoints.Length; i++)
                if (points >= LevelPoints[i]) level = i + 1;
            return level;
        }

        /// <summary>Points needed for the next level (0 at max).</summary>
        public long NextLevelPoints => Level >= MaxLevel ? 0 : LevelPoints[Level];
        public long PointsIntoLevel => Level >= MaxLevel ? 0 : state.upgradePoints - LevelPoints[Level - 1];
        public long LevelSpan => Level >= MaxLevel ? 0 : LevelPoints[Level] - LevelPoints[Level - 1];

        public long TreasuryCapacity => 2_000L * Level;

        /// <summary>Shared contribution: raises level points and credits together.</summary>
        public void AddContribution(long points)
        {
            if (points <= 0) return;
            state.upgradePoints += points;
            state.credits += points * CreditsPerContribution;
            onChanged?.Invoke();
        }

        public bool SpendCredits(long amount)
        {
            if (amount <= 0 || state.credits < amount) return false;
            state.credits -= amount;
            onChanged?.Invoke();
            return true;
        }

        public long TreasuryAmount(ResourceType type)
        {
            ResourceAmount entry = state.treasury.Find(r => r.type == type);
            return entry?.amount ?? 0;
        }

        public bool Deposit(ResourceType type, long amount, Func<ResourceType, long, bool> spendFromWallet)
        {
            if (amount <= 0 || spendFromWallet == null) return false;
            if (TreasuryAmount(type) + amount > TreasuryCapacity) return false;
            if (!spendFromWallet(type, amount)) return false;
            Add(type, amount);
            onChanged?.Invoke();
            return true;
        }

        /// <summary>Withdrawing needs R4+ (treasury spending is an officer action).</summary>
        public bool Withdraw(ResourceType type, long amount, AllianceRank actor, Action<ResourceType, long> addToWallet)
        {
            if (amount <= 0 || actor < AllianceRank.R4 || addToWallet == null) return false;
            if (TreasuryAmount(type) < amount) return false;
            Add(type, -amount);
            addToWallet(type, amount);
            onChanged?.Invoke();
            return true;
        }

        private void Add(ResourceType type, long delta)
        {
            ResourceAmount entry = state.treasury.Find(r => r.type == type);
            if (entry == null) { entry = new ResourceAmount { type = type }; state.treasury.Add(entry); }
            entry.amount = System.Math.Max(0L, entry.amount + delta);
            state.treasury.RemoveAll(r => r.amount <= 0);
        }

        private void Ensure()
        {
            if (state.treasury == null) state.treasury = new List<ResourceAmount>();
            state.treasury.RemoveAll(r => r == null || r.amount <= 0);
            if (state.credits < 0) state.credits = 0;
            if (state.upgradePoints < 0) state.upgradePoints = 0;
        }
    }
}

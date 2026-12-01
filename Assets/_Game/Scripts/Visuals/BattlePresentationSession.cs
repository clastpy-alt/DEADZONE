using System;
using System.Collections.Generic;
using Deadzone.Combat;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>Cross-scene battle presentation intent: visuals only; combat rules stay in BattleService / CombatEngine.</summary>
    public static class BattlePresentationSession
    {
        public static int PendingStage { get; private set; }
        public static bool PendingDefenseWave { get; private set; }
        public static BattleBlockReason LastBlockReason { get; private set; } = BattleBlockReason.None;
        public static BattleReportData LastReport { get; private set; }
        public static int LastWalkerDisplayCount { get; private set; } = 5;
        public static bool HasResult => LastBlockReason != BattleBlockReason.None || LastReport != null;

        public static void QueueStageFight(int stage)
        {
            PendingStage = stage;
            PendingDefenseWave = false;
            LastReport = null;
            LastBlockReason = BattleBlockReason.None;
        }

        public static void QueueDefenseWave()
        {
            PendingStage = 0;
            PendingDefenseWave = true;
            LastReport = null;
            LastBlockReason = BattleBlockReason.None;
        }

        public static void ClearPending()
        {
            PendingStage = 0;
            PendingDefenseWave = false;
        }

        public static int WalkerDisplayCount(StageDefinition def)
        {
            if (def?.zombies == null) return 3;
            long walkers = 0;
            foreach (KeyValuePair<ZombieKind, long> entry in def.zombies)
                if (entry.Key == ZombieKind.Walker) walkers += entry.Value;
            return ClampWalkerCount(walkers);
        }

        public static int WalkerDisplayCount(IReadOnlyList<CombatGroup> zombies)
        {
            if (zombies == null || zombies.Count == 0) return 3;
            long walkers = 0;
            foreach (CombatGroup group in zombies)
            {
                if (!group.isZombie) continue;
                if (group.zombie == ZombieKind.Walker) walkers += group.initialCount;
            }

            if (walkers <= 0)
            {
                foreach (CombatGroup group in zombies)
                {
                    if (!group.isZombie) continue;
                    walkers = Math.Min(group.initialCount, 20);
                    break;
                }
            }

            return ClampWalkerCount(walkers);
        }

        public static void NoteCombatZombies(IReadOnlyList<CombatGroup> zombies)
        {
            LastWalkerDisplayCount = WalkerDisplayCount(zombies);
        }

        public static void SetResult(BattleBlockReason reason, BattleReportData report)
        {
            LastBlockReason = reason;
            LastReport = report;
        }

        public static void ConsumeResult()
        {
            LastBlockReason = BattleBlockReason.None;
            LastReport = null;
        }

        public static void ResetForTests()
        {
            PendingStage = 0;
            PendingDefenseWave = false;
            LastBlockReason = BattleBlockReason.None;
            LastReport = null;
            LastWalkerDisplayCount = 5;
        }

        private static int ClampWalkerCount(long walkers)
        {
            int cap = WorldMapZombieCrowd.CapFor(GraphicsSettingsService.Current);
            if (cap < 1) cap = WorldMapZombieCrowd.CapFor(GraphicsQuality.High);
            long clamped = walkers <= 0 ? 3 : Math.Min(walkers, 99);
            return Mathf.Clamp((int)clamped, 1, cap);
        }
    }
}
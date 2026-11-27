using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.World
{
    public enum ResearchCategory { Economy = 0, Military = 1, Defense = 2, Development = 3, Logistics = 4, AdvancedTechnology = 5 }

    /// <summary>What a technology improves. Values are percentages per level.</summary>
    public enum ResearchEffect { GatherSpeed, TroopAttack, TroopDefense, TroopHealth, CarryCapacity, MarchSpeed, ResearchSpeed, HealingSpeed, RewardBonus }

    public sealed class ResearchDefinition
    {
        public string techId;
        public ResearchCategory category;
        public ResearchEffect effect;
        public float percentPerLevel;
        public int maxLevel = 5;
        public string prerequisiteId;
        public int prerequisiteLevel;
        public string nameKey => "research." + techId;
    }

    public static class ResearchCatalog
    {
        private static readonly ResearchDefinition[] All =
        {
            T("gathering", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 8, null, 0),
            T("surplus", ResearchCategory.Economy, ResearchEffect.RewardBonus, 5, "gathering", 2),
            T("weapons", ResearchCategory.Military, ResearchEffect.TroopAttack, 5, null, 0),
            T("tactics", ResearchCategory.Military, ResearchEffect.TroopHealth, 5, "weapons", 2),
            T("armor", ResearchCategory.Defense, ResearchEffect.TroopDefense, 5, null, 0),
            T("fortify", ResearchCategory.Defense, ResearchEffect.TroopDefense, 3, "armor", 3),
            T("methods", ResearchCategory.Development, ResearchEffect.ResearchSpeed, 6, null, 0),
            T("medicine", ResearchCategory.Development, ResearchEffect.HealingSpeed, 8, "methods", 2),
            T("packs", ResearchCategory.Logistics, ResearchEffect.CarryCapacity, 10, null, 0),
            T("engines", ResearchCategory.Logistics, ResearchEffect.MarchSpeed, 8, "packs", 2),
            T("ballistics", ResearchCategory.AdvancedTechnology, ResearchEffect.TroopAttack, 4, "weapons", 3),
            T("automation", ResearchCategory.AdvancedTechnology, ResearchEffect.GatherSpeed, 6, "methods", 3)
        };

        private static ResearchDefinition T(string id, ResearchCategory category, ResearchEffect effect, float percent, string prereq, int prereqLevel) =>
            new ResearchDefinition { techId = id, category = category, effect = effect, percentPerLevel = percent, prerequisiteId = prereq, prerequisiteLevel = prereqLevel };

        public static IReadOnlyList<ResearchDefinition> Definitions => All;

        public static ResearchDefinition Get(string id)
        {
            foreach (ResearchDefinition d in All) if (d.techId == id) return d;
            return null;
        }

        /// <summary>Laboratory level needed for a level: 1, 3, 5, 7, 9.</summary>
        public static int RequiredLabLevel(int level) => 2 * level - 1;

        public static List<ResourceAmount> Cost(int level) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 300L * level * level },
            new ResourceAmount { type = ResourceType.Steel, amount = 200L * level * level }
        };

        public static long Seconds(int level) => (long)(60 * Math.Pow(2.0, level - 1));
    }

    public enum ResearchBlockReason { None, UnknownTech, MaxLevel, Busy, LabMissing, LabLevelTooLow, PrerequisiteMissing, CannotAfford }

    /// <summary>One research at a time, validated and paid all-or-nothing; completes also after an offline period. Supplies research power.</summary>
    public sealed class ResearchService : IPowerSource
    {
        public const int PowerPerLevel = 150;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<int> labLevel;
        private readonly int refundPercent;
        private readonly int diamondsPerMinute;
        private readonly Action onChanged;

        public ResearchService(PlayerData data, ResourceWallet wallet, IGameClock clock, Func<int> labLevel, int refundPercent, int diamondsPerMinute, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.clock = clock;
            this.labLevel = labLevel;
            this.refundPercent = Math.Max(0, Math.Min(100, refundPercent));
            this.diamondsPerMinute = Math.Max(1, diamondsPerMinute);
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
        }

        public PowerCategory Category => PowerCategory.Research;
        private WorldProgressData World => data.world;
        public bool HasJob => World.hasResearchJob;
        public ResearchJobData Job => World.hasResearchJob ? World.researchJob : null;

        public int GetLevel(string techId) => World.research.Find(r => r.techId == techId)?.level ?? 0;

        public long GetPower()
        {
            long total = 0;
            foreach (ResearchLevelData r in World.research) total += (long)Math.Max(0, r.level) * PowerPerLevel;
            return total;
        }

        /// <summary>Total percentage bonus of an effect from all researched levels (e.g. 16 = +16%).</summary>
        public double GetBonusPercent(ResearchEffect effect)
        {
            double total = 0;
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
            {
                if (d.effect == effect) total += d.percentPerLevel * GetLevel(d.techId);
            }
            return total;
        }

        public double Multiplier(ResearchEffect effect) => 1.0 + GetBonusPercent(effect) / 100.0;

        public long RemainingSeconds => HasJob ? Math.Max(0, World.researchJob.endUtc - clock.UtcNowSeconds) : 0;

        public ResearchBlockReason CanStart(string techId)
        {
            ResearchDefinition d = ResearchCatalog.Get(techId);
            if (d == null) return ResearchBlockReason.UnknownTech;
            int next = GetLevel(techId) + 1;
            if (next > d.maxLevel) return ResearchBlockReason.MaxLevel;
            if (HasJob) return ResearchBlockReason.Busy;
            int lab = labLevel();
            if (lab <= 0) return ResearchBlockReason.LabMissing;
            if (lab < ResearchCatalog.RequiredLabLevel(next)) return ResearchBlockReason.LabLevelTooLow;
            if (!string.IsNullOrEmpty(d.prerequisiteId) && GetLevel(d.prerequisiteId) < d.prerequisiteLevel) return ResearchBlockReason.PrerequisiteMissing;
            return wallet.CanAffordAll(ResearchCatalog.Cost(next)) ? ResearchBlockReason.None : ResearchBlockReason.CannotAfford;
        }

        public ResearchBlockReason Start(string techId)
        {
            ResearchBlockReason reason = CanStart(techId);
            if (reason != ResearchBlockReason.None) return reason;
            int next = GetLevel(techId) + 1;
            List<ResourceAmount> cost = ResearchCatalog.Cost(next);
            if (!wallet.TrySpendAll(cost)) return ResearchBlockReason.CannotAfford;

            long seconds = (long)Math.Max(1, ResearchCatalog.Seconds(next) / Multiplier(ResearchEffect.ResearchSpeed));
            long now = clock.UtcNowSeconds;
            World.researchJob = new ResearchJobData { techId = techId, targetLevel = next, startUtc = now, endUtc = now + seconds, paid = cost };
            World.hasResearchJob = true;
            Changed();
            return ResearchBlockReason.None;
        }

        public bool Cancel()
        {
            if (!HasJob) return false;
            ResearchJobData job = World.researchJob;
            World.hasResearchJob = false;
            World.researchJob = null;
            foreach (ResourceAmount paid in job.paid)
            {
                long refund = paid.amount * refundPercent / 100;
                if (refund > 0) wallet.Add(paid.type, refund);
            }
            Changed();
            return true;
        }

        public long GetInstantFinishCost() => HasJob && RemainingSeconds > 0 ? (RemainingSeconds + 59) / 60 * diamondsPerMinute : 0;

        public bool TryInstantFinish()
        {
            if (!HasJob) return false;
            long cost = GetInstantFinishCost();
            if (cost > 0 && !wallet.TrySpend(ResourceType.Diamonds, cost)) return false;
            World.researchJob.endUtc = Math.Min(World.researchJob.endUtc, clock.UtcNowSeconds);
            CompleteFinished();
            return true;
        }

        /// <summary>Applies a finished research exactly once (also offline). Returns true when one completed.</summary>
        public bool CompleteFinished()
        {
            if (!HasJob || World.researchJob.endUtc > clock.UtcNowSeconds) return false;
            ResearchJobData job = World.researchJob;
            World.hasResearchJob = false;
            World.researchJob = null; // cleared before crediting: cannot complete twice
            ResearchLevelData entry = World.research.Find(r => r.techId == job.techId);
            if (entry == null) World.research.Add(new ResearchLevelData { techId = job.techId, level = job.targetLevel });
            else entry.level = Math.Max(entry.level, job.targetLevel);
            GameStats.Add(StatKeys.ResearchCompleted, 1);
            Changed();
            return true;
        }

        private void Changed()
        {
            GameEvents.RaisePowerChanged();
            onChanged?.Invoke();
        }
    }
}

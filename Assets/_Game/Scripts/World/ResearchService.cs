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
    /// <summary>Explicit values: never renumber (0-5 keep their PHASE 05 meaning in old saves; only names matter for ids).</summary>
    public enum ResearchCategory
    {
        Foundations = 0, Economy = 1, MilitaryTech = 2, BiologicalDefense = 3, SpecialOperations = 4, TacticalSuperiority = 5,
        ArmoredForces = 6, Infantry = 7, AirAndArtillery = 8, AllianceCompetition = 9
    }

    /// <summary>What a technology improves (percent per level unless noted). Every effect is read by a real game system.</summary>
    public enum ResearchEffect
    {
        GatherSpeed, TroopAttack, TroopDefense, TroopHealth, CarryCapacity, MarchSpeed, ResearchSpeed, HealingSpeed, RewardBonus,
        ProductionSpeed, StorageCapacity, ConstructionSpeed, TrainingSpeed, InfantryAttack, ArmorAttack, AirAttack, BioDefense, CriticalChance, EventPoints
    }

    public sealed class ResearchDefinition
    {
        public string techId;
        public ResearchCategory category;
        public ResearchEffect effect;
        public float percentPerLevel;
        public int maxLevel = 5;
        /// <summary>Position inside the category (1-3): later technologies cost and take more.</summary>
        public int tier = 1;
        public string prerequisiteId;
        public int prerequisiteLevel;
        public string nameKey => "research." + techId;
    }

    public static class ResearchCatalog
    {
        public const int TargetTechnologies = 30;

        private static readonly ResearchDefinition[] All =
        {
            // Foundations
            T("methods", ResearchCategory.Foundations, ResearchEffect.ResearchSpeed, 6, 1, null, 0),
            T("builders", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 5, 2, "methods", 2),
            T("depots", ResearchCategory.Foundations, ResearchEffect.StorageCapacity, 5, 3, "builders", 2),
            // Economy
            T("gathering", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 8, 1, null, 0),
            T("production", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 5, 2, "gathering", 2),
            T("surplus", ResearchCategory.Economy, ResearchEffect.RewardBonus, 5, 2, "gathering", 2),
            T("automation", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 6, 3, "methods", 3),
            // Military technology
            T("weapons", ResearchCategory.MilitaryTech, ResearchEffect.TroopAttack, 5, 1, null, 0),
            T("armor", ResearchCategory.MilitaryTech, ResearchEffect.TroopDefense, 5, 2, "weapons", 2),
            T("elite_doctrine", ResearchCategory.MilitaryTech, ResearchEffect.TrainingSpeed, 6, 3, "armor", 3),
            // Biological defense
            T("antitoxin", ResearchCategory.BiologicalDefense, ResearchEffect.BioDefense, 15, 1, null, 0),
            T("medicine", ResearchCategory.BiologicalDefense, ResearchEffect.HealingSpeed, 8, 2, "antitoxin", 2),
            T("vitality", ResearchCategory.BiologicalDefense, ResearchEffect.TroopHealth, 4, 3, "medicine", 2),
            // Special operations
            T("packs", ResearchCategory.SpecialOperations, ResearchEffect.CarryCapacity, 10, 1, null, 0),
            T("engines", ResearchCategory.SpecialOperations, ResearchEffect.MarchSpeed, 8, 2, "packs", 2),
            T("marksman", ResearchCategory.SpecialOperations, ResearchEffect.CriticalChance, 2, 3, "engines", 2),
            // Tactical superiority
            T("tactics", ResearchCategory.TacticalSuperiority, ResearchEffect.TroopHealth, 5, 1, "weapons", 2),
            T("fortify", ResearchCategory.TacticalSuperiority, ResearchEffect.TroopDefense, 3, 2, "tactics", 2),
            T("initiative", ResearchCategory.TacticalSuperiority, ResearchEffect.CriticalChance, 1.5f, 3, "fortify", 2),
            // Armored forces
            T("tank_armor", ResearchCategory.ArmoredForces, ResearchEffect.ArmorAttack, 6, 1, "weapons", 2),
            T("tank_hull", ResearchCategory.ArmoredForces, ResearchEffect.TroopHealth, 3, 2, "tank_armor", 2),
            T("tank_drive", ResearchCategory.ArmoredForces, ResearchEffect.MarchSpeed, 4, 3, "tank_hull", 2),
            // Infantry
            T("infantry_training", ResearchCategory.Infantry, ResearchEffect.InfantryAttack, 6, 1, "weapons", 2),
            T("infantry_kits", ResearchCategory.Infantry, ResearchEffect.TroopDefense, 3, 2, "infantry_training", 2),
            T("infantry_stamina", ResearchCategory.Infantry, ResearchEffect.CarryCapacity, 5, 3, "infantry_kits", 2),
            // Air and artillery
            T("ballistics", ResearchCategory.AirAndArtillery, ResearchEffect.TroopAttack, 3, 1, "weapons", 3),
            T("airpower", ResearchCategory.AirAndArtillery, ResearchEffect.AirAttack, 6, 2, "ballistics", 2),
            // Alliance competition (the effects work today through events and rewards; alliance-only effects arrive with PHASE 08)
            T("spirit", ResearchCategory.AllianceCompetition, ResearchEffect.EventPoints, 4, 1, "methods", 2),
            T("joint_ops", ResearchCategory.AllianceCompetition, ResearchEffect.RewardBonus, 3, 2, "spirit", 2),
            T("solidarity", ResearchCategory.AllianceCompetition, ResearchEffect.EventPoints, 3, 3, "joint_ops", 2)
        };

        private static ResearchDefinition T(string id, ResearchCategory category, ResearchEffect effect, float percent, int tier, string prereq, int prereqLevel) =>
            new ResearchDefinition { techId = id, category = category, effect = effect, percentPerLevel = percent, tier = tier, prerequisiteId = prereq, prerequisiteLevel = prereqLevel };

        public static IReadOnlyList<ResearchDefinition> Definitions => All;

        public static ResearchDefinition Get(string id)
        {
            foreach (ResearchDefinition d in All) if (d.techId == id) return d;
            return null;
        }

        /// <summary>Laboratory level needed for a level: 1, 3, 5, 7, 9.</summary>
        public static int RequiredLabLevel(int level) => 2 * level - 1;

        public static List<ResourceAmount> Cost(int level, int tier = 1) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 300L * level * level * tier },
            new ResourceAmount { type = ResourceType.Steel, amount = 200L * level * level * tier }
        };

        public static long Seconds(int level, int tier = 1) => (long)(60 * Math.Pow(2.0, level - 1) * (1 + 0.5 * (tier - 1)));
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

        /// <summary>The next upgrade quote, shared by the UI and payment path. Empty/zero for unknown or completed technologies.</summary>
        public List<ResourceAmount> NextCost(string techId)
        {
            ResearchDefinition definition = ResearchCatalog.Get(techId);
            int next = GetLevel(techId) + 1;
            return definition == null || next > definition.maxLevel
                ? new List<ResourceAmount>() : ResearchCatalog.Cost(next, definition.tier);
        }

        public long NextDurationSeconds(string techId)
        {
            ResearchDefinition definition = ResearchCatalog.Get(techId);
            int next = GetLevel(techId) + 1;
            return definition == null || next > definition.maxLevel ? 0
                : (long)Math.Max(1, ResearchCatalog.Seconds(next, definition.tier) / Multiplier(ResearchEffect.ResearchSpeed));
        }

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
            return wallet.CanAffordAll(NextCost(techId)) ? ResearchBlockReason.None : ResearchBlockReason.CannotAfford;
        }

        public ResearchBlockReason Start(string techId)
        {
            ResearchBlockReason reason = CanStart(techId);
            if (reason != ResearchBlockReason.None) return reason;
            int next = GetLevel(techId) + 1;
            List<ResourceAmount> cost = NextCost(techId);
            if (!wallet.TrySpendAll(cost)) return ResearchBlockReason.CannotAfford;

            long seconds = NextDurationSeconds(techId);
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

        /// <summary>Shortens the running research (alliance aid). False when nothing is being researched.</summary>
        public bool ApplySpeedup(long seconds)
        {
            if (!HasJob || seconds <= 0) return false;
            World.researchJob.endUtc = Math.Max(clock.UtcNowSeconds, World.researchJob.endUtc - seconds);
            CompleteFinished();
            Changed();
            return HasJob;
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

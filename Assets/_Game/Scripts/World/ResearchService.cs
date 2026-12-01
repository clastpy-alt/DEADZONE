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
        ArmoredForces = 6, Infantry = 7, AirAndArtillery = 8, AllianceCompetition = 9, Seasonal = 10
    }

    /// <summary>What a technology improves (percent per level unless noted). Every effect is read by a real game system.</summary>
    public enum ResearchEffect
    {
        GatherSpeed, TroopAttack, TroopDefense, TroopHealth, CarryCapacity, MarchSpeed, ResearchSpeed, HealingSpeed, RewardBonus,
        ProductionSpeed, StorageCapacity, ConstructionSpeed, TrainingSpeed, InfantryAttack, ArmorAttack, AirAttack, BioDefense, CriticalChance, EventPoints
    }

    public sealed class ResearchRequirement
    {
        public string techId;
        public int level;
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
        /// <summary>Additional prerequisites (multi-requirement technologies); every entry must be met.</summary>
        public List<ResearchRequirement> requirements;
        public int maximumLevel = 15;
        public int powerBase = ResearchPower.BasePower;
        public string nameKey => "research." + techId;

        public ResearchBranch branch => ResearchBranches.BranchOf(category);

        /// <summary>All prerequisites as (tech, level) pairs, legacy field included.</summary>
        public IEnumerable<ResearchRequirement> Prerequisites()
        {
            if (!string.IsNullOrEmpty(prerequisiteId) && prerequisiteLevel > 0)
                yield return new ResearchRequirement { techId = prerequisiteId, level = prerequisiteLevel };
            if (requirements == null) yield break;
            foreach (ResearchRequirement requirement in requirements)
                if (!string.IsNullOrEmpty(requirement.techId) && requirement.level > 0) yield return requirement;
        }
    }

    public static class ResearchCatalog
    {
        public const int TargetTechnologies = 102; // 30 legacy (PHASE 05) + 72 spec technologies (2026-12-01)

        private static readonly ResearchDefinition[] Legacy =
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

        private static readonly List<ResearchDefinition> All = BuildAll();

        private static List<ResearchDefinition> BuildAll()
        {
            var list = new List<ResearchDefinition>(Legacy);
            list.AddRange(ResearchSpec.Build());
            return list;
        }

        public static IReadOnlyList<ResearchDefinition> Definitions => All;

        /// <summary>Data validation: unique ids, known prerequisites, positive levels and no dependency cycles.</summary>
        public static List<string> Validate()
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();
            foreach (ResearchDefinition d in All)
            {
                if (string.IsNullOrEmpty(d.techId)) { problems.Add("empty techId"); continue; }
                if (!ids.Add(d.techId)) problems.Add(d.techId + ": duplicate id");
                if (d.maxLevel <= 0) problems.Add(d.techId + ": maxLevel must be positive");
                foreach (ResearchRequirement requirement in d.Prerequisites())
                {
                    ResearchDefinition prerequisite = Get(requirement.techId);
                    if (prerequisite == null) problems.Add(d.techId + ": unknown prerequisite " + requirement.techId);
                    else if (requirement.level <= 0 || requirement.level > prerequisite.maxLevel)
                        problems.Add(d.techId + ": prerequisite level out of range");
                }
            }
            foreach (string cycle in FindCycles()) problems.Add(cycle);
            return problems;
        }

        private static IEnumerable<string> FindCycles()
        {
            var visiting = new HashSet<string>();
            var done = new HashSet<string>();
            foreach (ResearchDefinition d in All)
            {
                string cycle = Visit(d.techId, visiting, done);
                if (cycle != null) yield return cycle;
            }
        }

        private static string Visit(string techId, HashSet<string> visiting, HashSet<string> done)
        {
            if (done.Contains(techId)) return null;
            if (!visiting.Add(techId)) return "dependency cycle at " + techId;
            ResearchDefinition d = Get(techId);
            if (d != null)
                foreach (ResearchRequirement requirement in d.Prerequisites())
                {
                    string cycle = Visit(requirement.techId, visiting, done);
                    if (cycle != null) return cycle;
                }
            visiting.Remove(techId);
            done.Add(techId);
            return null;
        }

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

    public enum ResearchBlockReason { None, UnknownTech, MaxLevel, Busy, LabMissing, LabLevelTooLow, PrerequisiteMissing, CannotAfford, SeasonLocked }

    /// <summary>One research at a time, validated and paid all-or-nothing; completes also after an offline period. Supplies research power.</summary>
    public sealed class ResearchService : IPowerSource
    {
        public const int PowerPerLevel = 150; // legacy constant kept for old tests/reports; power now follows ResearchPower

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
            SanitizeQueue();
        }

        public PowerCategory Category => PowerCategory.Research;
        private WorldProgressData World => data.world;

        /// <summary>Extra research slots from VIP/progression (2026-12-01 spec: default one active slot).</summary>
        public System.Func<int> ExtraSlots { get; set; }
        public int Slots => 1 + Math.Max(0, ExtraSlots?.Invoke() ?? 0);
        public IReadOnlyList<ResearchJobData> Queue => World.researchQueue;
        public int QueueFree => Math.Max(0, Slots - World.researchQueue.Count);
        public bool HasJob => World.hasResearchJob;
        public ResearchJobData Job => World.hasResearchJob ? World.researchJob : null;

        public int GetLevel(string techId) => World.research.Find(r => r.techId == techId)?.level ?? 0;

        public long GetPower()
        {
            long total = 0;
            foreach (ResearchLevelData r in World.research)
            {
                ResearchDefinition definition = ResearchCatalog.Get(r.techId);
                int basePower = definition != null ? definition.powerBase : ResearchPower.BasePower;
                total += ResearchPower.TechnologyPower(Math.Max(0, r.level), basePower);
            }
            return total;
        }

        /// <summary>Technology power of one branch (completed levels only).</summary>
        public long GetBranchPower(ResearchBranch branch)
        {
            long total = 0;
            foreach (ResearchLevelData r in World.research)
            {
                ResearchDefinition definition = ResearchCatalog.Get(r.techId);
                if (definition == null || definition.branch != branch) continue;
                total += ResearchPower.TechnologyPower(Math.Max(0, r.level), definition.powerBase);
            }
            return total;
        }

        /// <summary>Completed levels as a percentage of the branch's maximum (0–100).</summary>
        public int GetBranchProgressPercent(ResearchBranch branch)
        {
            long done = 0, total = 0;
            foreach (ResearchDefinition d in ResearchBranches.Technologies(branch))
            {
                total += d.maxLevel;
                done += Math.Min(GetLevel(d.techId), d.maxLevel);
            }
            return total <= 0 ? 0 : (int)(done * 100 / total);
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
            if (HasJob)
            {
                // Busy slots queue the technology when a slot is free; otherwise the standard busy answer.
                if (QueueFree <= 0) return ResearchBlockReason.Busy;
                foreach (ResearchJobData queued in World.researchQueue)
                    if (queued != null && queued.techId == techId) return ResearchBlockReason.Busy;
            }
            int lab = labLevel();
            if (lab <= 0) return ResearchBlockReason.LabMissing;
            if (lab < ResearchCatalog.RequiredLabLevel(next)) return ResearchBlockReason.LabLevelTooLow;
            foreach (ResearchRequirement requirement in d.Prerequisites())
                if (GetLevel(requirement.techId) < requirement.level) return ResearchBlockReason.PrerequisiteMissing;
            if (d.branch == ResearchBranch.Seasonal && !SeasonalResearch.IsActive(clock.UtcNowSeconds)) return ResearchBlockReason.SeasonLocked;
            return wallet.CanAffordAll(NextCost(techId)) ? ResearchBlockReason.None : ResearchBlockReason.CannotAfford;
        }

        public ResearchBlockReason Start(string techId)
        {
            ResearchBlockReason reason = CanStart(techId);
            if (reason != ResearchBlockReason.None) return reason;
            int next = GetLevel(techId) + 1;
            List<ResourceAmount> cost = NextCost(techId);
            if (!wallet.TrySpendAll(cost)) return ResearchBlockReason.CannotAfford;

            if (HasJob)
            {
                World.researchQueue.Add(new ResearchJobData { techId = techId, targetLevel = next, paid = cost });
                Changed();
                return ResearchBlockReason.None;
            }

            long seconds = NextDurationSeconds(techId);
            long now = clock.UtcNowSeconds;
            World.researchJob = new ResearchJobData { techId = techId, targetLevel = next, startUtc = now, endUtc = now + seconds, paid = cost };
            World.hasResearchJob = true;
            Changed();
            return ResearchBlockReason.None;
        }

        /// <summary>Removes a queued technology and refunds its full price. False when it is not queued.</summary>
        public bool CancelQueued(string techId)
        {
            int index = World.researchQueue.FindIndex(q => q.techId == techId);
            if (index < 0) return false;
            ResearchJobData entry = World.researchQueue[index];
            World.researchQueue.RemoveAt(index);
            foreach (ResourceAmount paid in entry.paid)
            {
                long refund = paid.amount * refundPercent / 100;
                if (refund > 0) wallet.Add(paid.type, refund);
            }
            Changed();
            return true;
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
            PromoteQueue();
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
            if (cost > 0 && !wallet.TrySpend(ResourceType.Gold, cost)) return false;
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
            PromoteQueue();
            Changed();
            return true;
        }

        /// <summary>Starts the first queued technology with the current research-speed multiplier.</summary>
        private void PromoteQueue()
        {
            if (HasJob || World.researchQueue.Count == 0) return;
            ResearchJobData entry = World.researchQueue[0];
            World.researchQueue.RemoveAt(0);
            ResearchDefinition definition = ResearchCatalog.Get(entry.techId);
            if (definition == null || GetLevel(entry.techId) >= definition.maxLevel) return;
            long now = clock.UtcNowSeconds;
            long seconds = (long)Math.Max(1, ResearchCatalog.Seconds(entry.targetLevel, definition.tier) / Multiplier(ResearchEffect.ResearchSpeed));
            entry.startUtc = now;
            entry.endUtc = now + seconds;
            World.researchJob = entry;
            World.hasResearchJob = true;
        }

        /// <summary>Old saves and hand-edited data: drop unknown or already-finished queue entries.</summary>
        private void SanitizeQueue()
        {
            if (World.researchQueue == null) World.researchQueue = new List<ResearchJobData>();
            World.researchQueue.RemoveAll(entry =>
            {
                if (entry == null) return true;
                ResearchDefinition definition = ResearchCatalog.Get(entry.techId);
                return definition == null || entry.targetLevel <= 0 || GetLevel(entry.techId) >= definition.maxLevel;
            });
            if (!World.hasResearchJob) World.researchJob = null;
        }

        private void Changed()
        {
            GameEvents.RaisePowerChanged();
            onChanged?.Invoke();
        }
    }
}

using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Troops
{
    public enum TrainBlockReason
    {
        None, UnknownTroop, NotActive, BuildingMissing, BuildingLevelTooLow, InvalidQuantity, QuantityTooHigh, QueueBusy, CannotAfford, NoNextTier,
        HeadquartersTooLow, ResearchMissing
    }

    /// <summary>
    /// Troop stock, training queue (one batch per training building), promotion and troop power. Every action validates first,
    /// charges through ResourceWallet.TrySpendAll (all-or-nothing) and only then changes state, so repeated calls cannot
    /// duplicate troops or resources.
    /// </summary>
    public sealed class TroopService : IPowerSource
    {
        public const int BaseBatchLimit = 20;
        public const int BatchLimitPerBuildingLevel = 10;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<BuildingType, int> buildingLevel;
        private readonly int refundPercent;
        private readonly int diamondsPerMinute;
        private readonly Action onChanged;

        public TroopService(PlayerData data, ResourceWallet wallet, IGameClock clock, Func<BuildingType, int> buildingLevel,
            int refundPercent, int diamondsPerMinute, Action onChanged)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.wallet = wallet;
            this.clock = clock;
            this.buildingLevel = buildingLevel;
            this.refundPercent = Math.Max(0, Math.Min(100, refundPercent));
            this.diamondsPerMinute = Math.Max(1, diamondsPerMinute);
            this.onChanged = onChanged;
            if (data.troops == null) data.troops = new List<TroopStackData>();
            if (data.trainingQueue == null) data.trainingQueue = new List<TrainingJobData>();
        }

        /// <summary>Researched levels (set by Game): needed for the T10 unlock. Null = nothing researched.</summary>
        public Func<string, int> ResearchLevel { get; set; }
        /// <summary>Training time factor from research (above 1 = faster). Null = 1.</summary>
        public Func<double> TrainingSpeed { get; set; }

        public PowerCategory Category => PowerCategory.Troop;
        public IReadOnlyList<TrainingJobData> Queue => data.trainingQueue;
        public IReadOnlyList<TroopStackData> Stock => data.troops;

        public long GetCount(string troopId) => data.troops.Find(s => s.troopId == troopId)?.count ?? 0;

        public long GetPower()
        {
            long total = 0;
            foreach (TroopStackData stack in data.troops)
            {
                TroopDefinition definition = TroopCatalog.Get(stack.troopId);
                if (definition != null && stack.count > 0) total += definition.combatPower * stack.count;
            }
            return total;
        }

        public static int BatchLimit(int trainingBuildingLevel) => BaseBatchLimit + BatchLimitPerBuildingLevel * Math.Max(0, trainingBuildingLevel);

        // ------------------------------------------------------------------ training

        public TrainBlockReason CanTrain(string troopId, int quantity)
        {
            TroopDefinition definition = TroopCatalog.Get(troopId);
            if (definition == null) return TrainBlockReason.UnknownTroop;
            if (!definition.active) return TrainBlockReason.NotActive;
            if (quantity <= 0) return TrainBlockReason.InvalidQuantity;

            TrainBlockReason locked = UnlockReason(definition);
            if (locked != TrainBlockReason.None) return locked;
            int level = buildingLevel(definition.TrainingBuilding);
            if (quantity > BatchLimit(level)) return TrainBlockReason.QuantityTooHigh;
            if (GetJob(definition.TrainingBuilding) != null) return TrainBlockReason.QueueBusy;
            return wallet.CanAffordAll(ScaledCost(definition, quantity, 100)) ? TrainBlockReason.None : TrainBlockReason.CannotAfford;
        }

        /// <summary>Why a tier is not unlocked yet (training building, Headquarters level, special research), or None.</summary>
        public TrainBlockReason UnlockReason(TroopDefinition definition)
        {
            int level = buildingLevel(definition.TrainingBuilding);
            if (level <= 0) return TrainBlockReason.BuildingMissing;
            if (level < definition.requiredBuildingLevel) return TrainBlockReason.BuildingLevelTooLow;
            if (buildingLevel(BuildingType.Headquarters) < definition.requiredHeadquarters) return TrainBlockReason.HeadquartersTooLow;
            if (!string.IsNullOrEmpty(definition.requiredResearchId) && (ResearchLevel?.Invoke(definition.requiredResearchId) ?? 0) < definition.requiredResearchLevel)
                return TrainBlockReason.ResearchMissing;
            return TrainBlockReason.None;
        }

        public TrainBlockReason Train(string troopId, int quantity)
        {
            TrainBlockReason reason = CanTrain(troopId, quantity);
            if (reason != TrainBlockReason.None) return reason;

            TroopDefinition definition = TroopCatalog.Get(troopId);
            List<ResourceAmount> cost = ScaledCost(definition, quantity, 100);
            if (!wallet.TrySpendAll(cost)) return TrainBlockReason.CannotAfford;

            long now = clock.UtcNowSeconds;
            data.trainingQueue.Add(new TrainingJobData
            {
                jobId = Guid.NewGuid().ToString("N"),
                troopId = troopId,
                quantity = quantity,
                startUtc = now,
                endUtc = now + Math.Max(1, (long)(Math.Max(1, definition.trainSeconds) * quantity / Math.Max(0.1, TrainingSpeed?.Invoke() ?? 1.0))),
                paid = cost
            });
            Changed();
            return TrainBlockReason.None;
        }

        public TrainingJobData GetJob(BuildingType building)
        {
            foreach (TrainingJobData job in data.trainingQueue)
            {
                TroopDefinition definition = TroopCatalog.Get(job.troopId);
                if (definition != null && definition.TrainingBuilding == building) return job;
            }
            return null;
        }

        /// <summary>Finds a job by its unique ID (used by inventory speedup items).</summary>
        public TrainingJobData GetJobById(string jobId) =>
            string.IsNullOrEmpty(jobId) ? null : data.trainingQueue.Find(j => j.jobId == jobId);

        /// <summary>Returns the first running job (the one that finishes soonest), or null if the queue is empty.</summary>
        public TrainingJobData AnyRunningJob()
        {
            TrainingJobData earliest = null;
            foreach (TrainingJobData job in data.trainingQueue)
            {
                if (earliest == null || job.endUtc < earliest.endUtc) earliest = job;
            }
            return earliest;
        }

        public long RemainingSeconds(TrainingJobData job) => job == null ? 0 : Math.Max(0, job.endUtc - clock.UtcNowSeconds);

        /// <summary>Cancels a batch and refunds the configured share of what was paid.</summary>
        public bool Cancel(string jobId)
        {
            TrainingJobData job = data.trainingQueue.Find(j => j.jobId == jobId);
            if (job == null) return false;
            data.trainingQueue.Remove(job); // removed first: a second Cancel finds nothing and refunds nothing
            foreach (ResourceAmount paid in job.paid)
            {
                long refund = paid.amount * refundPercent / 100;
                if (refund > 0) wallet.Add(paid.type, refund);
            }
            Changed();
            return true;
        }

        public bool ApplySpeedup(string jobId, long seconds)
        {
            TrainingJobData job = data.trainingQueue.Find(j => j.jobId == jobId);
            if (job == null || seconds <= 0) return false;
            job.endUtc = Math.Max(clock.UtcNowSeconds, job.endUtc - seconds);
            CompleteFinished();
            Changed();
            return true;
        }

        public long GetInstantFinishCost(string jobId)
        {
            long remaining = RemainingSeconds(data.trainingQueue.Find(j => j.jobId == jobId));
            return remaining <= 0 ? 0 : (remaining + 59) / 60 * diamondsPerMinute;
        }

        public bool TryInstantFinish(string jobId)
        {
            TrainingJobData job = data.trainingQueue.Find(j => j.jobId == jobId);
            if (job == null) return false;
            long cost = GetInstantFinishCost(jobId);
            if (cost > 0 && !wallet.TrySpend(ResourceType.Gold, cost)) return false;
            job.endUtc = Math.Min(job.endUtc, clock.UtcNowSeconds);
            CompleteFinished();
            Changed();
            return true;
        }

        /// <summary>Delivers every finished batch (also after loading a save: offline training). Returns how many batches finished.</summary>
        public int CompleteFinished()
        {
            long now = clock.UtcNowSeconds;
            int finished = 0;
            for (int i = data.trainingQueue.Count - 1; i >= 0; i--)
            {
                TrainingJobData job = data.trainingQueue[i];
                if (job.endUtc > now) continue;
                data.trainingQueue.RemoveAt(i); // removed before crediting: cannot be delivered twice
                AddTroops(job.troopId, job.quantity);
                GameStats.Add(StatKeys.TroopsTrained, job.quantity);
                finished++;
            }
            if (finished > 0) Changed();
            return finished;
        }

        // ------------------------------------------------------------------ promotion

        public TrainBlockReason CanPromote(string troopId, int quantity)
        {
            TroopDefinition from = TroopCatalog.Get(troopId);
            if (from == null) return TrainBlockReason.UnknownTroop;
            TroopDefinition to = TroopCatalog.Next(from);
            if (to == null) return TrainBlockReason.NoNextTier;
            if (!to.active) return TrainBlockReason.NotActive;
            if (quantity <= 0 || GetCount(troopId) < quantity) return TrainBlockReason.InvalidQuantity;
            TrainBlockReason locked = UnlockReason(to);
            if (locked != TrainBlockReason.None) return locked;
            return wallet.CanAffordAll(ScaledCost(to, quantity, 50)) ? TrainBlockReason.None : TrainBlockReason.CannotAfford;
        }

        /// <summary>Instantly turns troops into the next tier for half of the next tier's price.</summary>
        public TrainBlockReason Promote(string troopId, int quantity)
        {
            TrainBlockReason reason = CanPromote(troopId, quantity);
            if (reason != TrainBlockReason.None) return reason;
            TroopDefinition to = TroopCatalog.Next(TroopCatalog.Get(troopId));
            if (!wallet.TrySpendAll(ScaledCost(to, quantity, 50))) return TrainBlockReason.CannotAfford;

            data.troops.Find(s => s.troopId == troopId).count -= quantity;
            AddTroops(to.troopId, quantity);
            Changed();
            return TrainBlockReason.None;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Test and combat hook: adds or removes troops (never below zero). Returns the amount actually changed.</summary>
        public long AddTroops(string troopId, long amount)
        {
            if (amount == 0 || TroopCatalog.Get(troopId) == null) return 0;
            TroopStackData stack = data.troops.Find(s => s.troopId == troopId);
            if (stack == null)
            {
                if (amount < 0) return 0;
                stack = new TroopStackData { troopId = troopId };
                data.troops.Add(stack);
            }
            long before = stack.count;
            stack.count = Math.Max(0, stack.count + amount);
            return stack.count - before;
        }

        private static List<ResourceAmount> ScaledCost(TroopDefinition definition, int quantity, int percent)
        {
            var list = new List<ResourceAmount>();
            foreach (ResourceAmount line in definition.cost)
            {
                long amount = (line.amount * quantity * percent + 99) / 100;
                if (amount > 0) list.Add(new ResourceAmount { type = line.type, amount = amount });
            }
            return list;
        }

        /// <summary>For other services that change the stock (battle losses, healing): recalculates power and saves.</summary>
        public void NotifyChanged() => Changed();

        private void Changed()
        {
            GameEvents.RaisePowerChanged();
            onChanged?.Invoke();
        }
    }
}

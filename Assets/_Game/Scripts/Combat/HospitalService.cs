using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.Combat
{
    public enum HealResult { Success, UnknownTroop, InvalidQuantity, NotEnoughInjured, QueueBusy, CannotAfford }

    /// <summary>
    /// Injured troops: battle casualties are partly saved here (up to the hospital capacity) and healed through a single queue
    /// for half the training price. Healed troops return to the stock. All-or-nothing payments, delivered once.
    /// </summary>
    public sealed class HospitalService
    {
        public const int InjuredPercent = 70;
        public const int BaseCapacity = 50;
        public const int CapacityPerLevel = 50;

        private readonly PlayerData data;
        private readonly TroopService troops;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<int> hospitalLevel;
        private readonly int refundPercent;
        private readonly int diamondsPerMinute;
        private readonly Action onChanged;

        public HospitalService(PlayerData data, TroopService troops, ResourceWallet wallet, IGameClock clock, Func<int> hospitalLevel,
            int refundPercent, int diamondsPerMinute, Action onChanged)
        {
            this.data = data;
            this.troops = troops;
            this.wallet = wallet;
            this.clock = clock;
            this.hospitalLevel = hospitalLevel;
            this.refundPercent = Math.Max(0, Math.Min(100, refundPercent));
            this.diamondsPerMinute = Math.Max(1, diamondsPerMinute);
            this.onChanged = onChanged;
            if (data.injured == null) data.injured = new List<TroopStackData>();
            if (data.healingQueue == null) data.healingQueue = new List<HealingJobData>();
        }

        public IReadOnlyList<TroopStackData> Injured => data.injured;
        public IReadOnlyList<HealingJobData> Queue => data.healingQueue;

        public long Capacity => BaseCapacity + (long)CapacityPerLevel * Math.Max(0, hospitalLevel());
        public long TotalInjured { get { long n = 0; foreach (TroopStackData s in data.injured) n += s.count; return n; } }
        public long GetInjured(string troopId) => data.injured.Find(s => s.troopId == troopId)?.count ?? 0;

        /// <summary>Takes battle casualties: 70% become injured while there is room, the rest are lost. Returns how many were injured.</summary>
        public long ReceiveCasualties(string troopId, long lost)
        {
            if (lost <= 0 || TroopCatalog.Get(troopId) == null) return 0;
            long wanted = lost * InjuredPercent / 100;
            long room = Math.Max(0, Capacity - TotalInjured - QueuedQuantity());
            long injured = Math.Min(wanted, room);
            if (injured <= 0) return 0;

            TroopStackData stack = data.injured.Find(s => s.troopId == troopId);
            if (stack == null) { stack = new TroopStackData { troopId = troopId }; data.injured.Add(stack); }
            stack.count += injured;
            Changed();
            return injured;
        }

        private long QueuedQuantity() { long n = 0; foreach (HealingJobData j in data.healingQueue) n += j.quantity; return n; }

        public static List<ResourceAmount> HealCost(TroopDefinition d, long quantity)
        {
            var list = new List<ResourceAmount>();
            foreach (ResourceAmount line in d.cost)
            {
                long amount = (line.amount * quantity + 1) / 2;
                if (amount > 0) list.Add(new ResourceAmount { type = line.type, amount = amount });
            }
            return list;
        }

        /// <summary>Healing speed factor from research (above 1 = faster). Set by Game; null = 1.</summary>
        public Func<double> HealingSpeed { get; set; }

        public static long HealSeconds(TroopDefinition d, long quantity) => Math.Max(1, d.trainSeconds / 2) * quantity;

        private long HealSecondsNow(TroopDefinition d, long quantity) => Math.Max(1, (long)(HealSeconds(d, quantity) / Math.Max(0.1, HealingSpeed?.Invoke() ?? 1.0)));

        public HealResult CanHeal(string troopId, long quantity)
        {
            TroopDefinition d = TroopCatalog.Get(troopId);
            if (d == null) return HealResult.UnknownTroop;
            if (quantity <= 0) return HealResult.InvalidQuantity;
            if (GetInjured(troopId) < quantity) return HealResult.NotEnoughInjured;
            if (data.healingQueue.Count > 0) return HealResult.QueueBusy;
            return wallet.CanAffordAll(HealCost(d, quantity)) ? HealResult.Success : HealResult.CannotAfford;
        }

        public HealResult Heal(string troopId, long quantity)
        {
            HealResult check = CanHeal(troopId, quantity);
            if (check != HealResult.Success) return check;
            TroopDefinition d = TroopCatalog.Get(troopId);
            List<ResourceAmount> cost = HealCost(d, quantity);
            if (!wallet.TrySpendAll(cost)) return HealResult.CannotAfford;

            TroopStackData stack = data.injured.Find(s => s.troopId == troopId);
            stack.count -= quantity;
            if (stack.count <= 0) data.injured.Remove(stack);
            long now = clock.UtcNowSeconds;
            data.healingQueue.Add(new HealingJobData
            {
                jobId = Guid.NewGuid().ToString("N"), troopId = troopId, quantity = quantity, startUtc = now,
                endUtc = now + HealSecondsNow(d, quantity), paid = cost
            });
            Changed();
            return HealResult.Success;
        }

        public long RemainingSeconds(HealingJobData job) => job == null ? 0 : Math.Max(0, job.endUtc - clock.UtcNowSeconds);

        /// <summary>Cancels healing: the troops return to the injured list and the configured share of the price is refunded.</summary>
        public bool Cancel(string jobId)
        {
            HealingJobData job = data.healingQueue.Find(j => j.jobId == jobId);
            if (job == null) return false;
            data.healingQueue.Remove(job);
            TroopStackData stack = data.injured.Find(s => s.troopId == job.troopId);
            if (stack == null) { stack = new TroopStackData { troopId = job.troopId }; data.injured.Add(stack); }
            stack.count += job.quantity;
            foreach (ResourceAmount paid in job.paid)
            {
                long refund = paid.amount * refundPercent / 100;
                if (refund > 0) wallet.Add(paid.type, refund);
            }
            Changed();
            return true;
        }

        public long GetInstantFinishCost(string jobId)
        {
            long remaining = RemainingSeconds(data.healingQueue.Find(j => j.jobId == jobId));
            return remaining <= 0 ? 0 : (remaining + 59) / 60 * diamondsPerMinute;
        }

        public bool TryInstantFinish(string jobId)
        {
            HealingJobData job = data.healingQueue.Find(j => j.jobId == jobId);
            if (job == null) return false;
            long cost = GetInstantFinishCost(jobId);
            if (cost > 0 && !wallet.TrySpend(ResourceType.Diamonds, cost)) return false;
            job.endUtc = Math.Min(job.endUtc, clock.UtcNowSeconds);
            CompleteFinished();
            return true;
        }

        /// <summary>Returns finished healed troops to the stock exactly once (also after an offline period). Returns how many batches finished.</summary>
        public int CompleteFinished()
        {
            long now = clock.UtcNowSeconds;
            int finished = 0;
            for (int i = data.healingQueue.Count - 1; i >= 0; i--)
            {
                HealingJobData job = data.healingQueue[i];
                if (job.endUtc > now) continue;
                data.healingQueue.RemoveAt(i);
                troops.AddTroops(job.troopId, job.quantity);
                finished++;
            }
            if (finished > 0) { Changed(); troops.NotifyChanged(); }
            return finished;
        }

        private void Changed() => onChanged?.Invoke();
    }
}

using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;

namespace Deadzone.Drones
{
    public enum DroneActionResult
    {
        Success, SlotLocked, SlotEmpty, AlreadyMax, CannotAfford, BaseMissing
    }

    /// <summary>
    /// Drone fleet tied to Drone Base level (slot count). Unlock and upgrade spend TrainingData and BattleChip through the wallet.
    /// Contributes combat power as a registered IPowerSource.
    /// </summary>
    public sealed class DroneService : IPowerSource
    {
        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly Func<int> droneBaseLevel;
        private readonly Action onChanged;

        public DroneService(PlayerData data, ResourceWallet wallet, Func<int> droneBaseLevel, Action onChanged)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.wallet = wallet;
            this.droneBaseLevel = droneBaseLevel;
            this.onChanged = onChanged;
            EnsureDroneData(data);
        }

        public PowerCategory Category => PowerCategory.Drone;

        public int AllowedSlots => DroneBaseRules.DroneSlots(droneBaseLevel());

        public IReadOnlyList<DroneSlotData> Slots => data.drones;

        public static void EnsureDroneData(PlayerData data)
        {
            if (data.drones == null) data.drones = new List<DroneSlotData>();
            var seen = new HashSet<int>();
            data.drones.RemoveAll(d => d == null || d.slot < 0 || d.slot >= DroneBalance.SlotCount || !seen.Add(d.slot));
            for (int i = 0; i < DroneBalance.SlotCount; i++)
            {
                if (!data.drones.Exists(d => d.slot == i))
                    data.drones.Add(new DroneSlotData { slot = i, level = 0 });
            }
            data.drones.Sort((a, b) => a.slot.CompareTo(b.slot));
            foreach (DroneSlotData d in data.drones)
                d.level = Math.Max(0, Math.Min(DroneBalance.MaxLevel, d.level));
        }

        public static void Sanitize(PlayerData data)
        {
            EnsureDroneData(data);
            int allowed = DroneBaseRules.DroneSlots(data.buildings?.Find(b => b.buildingId == "drone_base")?.level ?? 0);
            foreach (DroneSlotData slot in data.drones)
                if (slot.slot >= allowed) slot.level = 0;
        }

        public int LevelAt(int slotIndex) => GetSlot(slotIndex)?.level ?? 0;

        public bool SlotUnlocked(int slotIndex) => slotIndex >= 0 && slotIndex < AllowedSlots;

        public long GetPower()
        {
            long total = 0;
            foreach (DroneSlotData slot in data.drones)
                if (SlotUnlocked(slot.slot)) total += DroneBalance.PowerForLevel(slot.level);
            return total;
        }

        public DroneActionResult CanUnlock(int slotIndex)
        {
            if (droneBaseLevel() < 1) return DroneActionResult.BaseMissing;
            if (!SlotUnlocked(slotIndex)) return DroneActionResult.SlotLocked;
            if (LevelAt(slotIndex) > 0) return DroneActionResult.Success;
            return wallet.CanAffordAll(DroneBalance.UnlockCost(slotIndex)) ? DroneActionResult.Success : DroneActionResult.CannotAfford;
        }

        public DroneActionResult Unlock(int slotIndex)
        {
            DroneActionResult check = CanUnlock(slotIndex);
            if (check != DroneActionResult.Success || LevelAt(slotIndex) > 0) return check == DroneActionResult.Success ? DroneActionResult.Success : check;
            if (!wallet.TrySpendAll(DroneBalance.UnlockCost(slotIndex))) return DroneActionResult.CannotAfford;
            GetSlot(slotIndex).level = 1;
            Changed();
            return DroneActionResult.Success;
        }

        public DroneActionResult CanUpgrade(int slotIndex)
        {
            if (droneBaseLevel() < 1) return DroneActionResult.BaseMissing;
            if (!SlotUnlocked(slotIndex)) return DroneActionResult.SlotLocked;
            int level = LevelAt(slotIndex);
            if (level <= 0) return DroneActionResult.SlotEmpty;
            if (level >= DroneBalance.MaxLevel) return DroneActionResult.AlreadyMax;
            return wallet.CanAffordAll(DroneBalance.UpgradeCost(level)) ? DroneActionResult.Success : DroneActionResult.CannotAfford;
        }

        public DroneActionResult Upgrade(int slotIndex)
        {
            DroneActionResult check = CanUpgrade(slotIndex);
            if (check != DroneActionResult.Success) return check;
            int level = LevelAt(slotIndex);
            if (!wallet.TrySpendAll(DroneBalance.UpgradeCost(level))) return DroneActionResult.CannotAfford;
            GetSlot(slotIndex).level = level + 1;
            Changed();
            return DroneActionResult.Success;
        }

        private DroneSlotData GetSlot(int slotIndex) => data.drones.Find(d => d.slot == slotIndex);

        private void Changed()
        {
            GameEvents.RaisePowerChanged();
            onChanged?.Invoke();
        }
    }
}

using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Drones
{
    /// <summary>TrainingData / BattleChip costs and power curve for the drone fleet. Pure rules for tests and UI.</summary>
    public static class DroneBalance
    {
        public const int SlotCount = 5;
        public const int MaxLevel = 30;

        public static List<ResourceAmount> UnlockCost(int slotIndex)
        {
            int slot = slotIndex + 1;
            return new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.TrainingData, amount = 400L + 150L * slot },
                new ResourceAmount { type = ResourceType.BattleChip, amount = 5L + slot }
            };
        }

        public static List<ResourceAmount> UpgradeCost(int currentLevel)
        {
            int next = currentLevel + 1;
            var list = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.TrainingData, amount = 120L * next + 80 }
            };
            if (next >= 10) list.Add(new ResourceAmount { type = ResourceType.BattleChip, amount = 1 + next / 15 });
            return list;
        }

        public static long PowerForLevel(int level) => level <= 0 ? 0 : 60L + 30L * level;
    }
}

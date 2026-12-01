namespace Deadzone.Buildings
{
    /// <summary>What the Drone Base level allows. Pure rules (no Unity state) so the drone service and the tests share them.</summary>
    public static class DroneBaseRules
    {
        public const int MaxLevel = 30;
        public const int MaxDrones = 5;

        /// <summary>
        /// How many drones the base lets fight at once: level 1 = 1, level 5 = 2, level 10 = 3, level 20 = 4, level 30 = 5 (steps, no fractions).
        /// 0 when the base is not built (level below 1).
        /// </summary>
        public static int DroneSlots(int baseLevel)
        {
            if (baseLevel < 1) return 0;
            if (baseLevel >= 30) return 5;
            if (baseLevel >= 20) return 4;
            if (baseLevel >= 10) return 3;
            if (baseLevel >= 5) return 2;
            return 1;
        }

        /// <summary>The next base level that gives one more drone slot (0 when already at the maximum).</summary>
        public static int NextSlotLevel(int baseLevel)
        {
            int slots = DroneSlots(baseLevel);
            if (slots >= MaxDrones) return 0;
            foreach (int level in new[] { 1, 5, 10, 20, 30 })
                if (DroneSlots(level) > slots) return level;
            return 0;
        }
    }
}

using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>Editable V1 headquarters design. Not activated until migration and economy validation pass.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Headquarters Progression", fileName = "HeadquartersProgressionConfig")]
    public sealed class HeadquartersProgressionConfig : ScriptableObject
    {
        public const int MaxLevel = 30;
        public const int OfficerMaxLevel = 150;

        [Serializable]
        public sealed class Level
        {
            public int level;
            public int officerLevelCap;
            public int officerAttack;
            // SP is deliberately separate from health, leadership and combat power until its existing meaning is established.
            public long officerSp;
            public int officerDefense;
            public long headquartersPower;
            public int facilityLevelCap;
            public int durationSeconds;
            public List<ResourceAmount> cost = new List<ResourceAmount>();
        }

        public List<Level> levels = BuildDraft();

        public Level GetLevel(int level) => levels.Find(row => row != null && row.level == level);

        private static long Round(double value, int step) => checked((long)(Math.Round(value / step, MidpointRounding.AwayFromZero) * step));

        public static List<Level> BuildDraft()
        {
            var result = new List<Level>(MaxLevel);
            for (int level = 1; level <= MaxLevel; level++)
            {
                double t = (level - 1) / 29.0;
                var row = new Level
                {
                    level = level,
                    officerLevelCap = level * 5,
                    officerAttack = (int)Round(450 + 13800 * Math.Pow(t, 1.2), 10),
                    officerSp = Round(2000 + 118000 * Math.Pow(t, 1.5), 100),
                    officerDefense = (int)Round(90 + 2830 * Math.Pow(t, 1.25), 10),
                    headquartersPower = Round(1000 + 841300 * Math.Pow(t, 2.1), 100),
                    facilityLevelCap = level,
                    durationSeconds = level == 1 ? 0 : checked((int)Math.Round(300 * Math.Pow(1.30, level - 2), MidpointRounding.AwayFromZero))
                };
                if (level >= 2)
                {
                    Add(row, ResourceType.Food, 1200, level - 2);
                    Add(row, ResourceType.Wood, 1000, level - 2);
                    Add(row, ResourceType.Steel, 650, level - 2);
                    if (level >= 5) Add(row, ResourceType.Fuel, 400, level - 5);
                    if (level >= 10) Add(row, ResourceType.Gold, 200, level - 10);
                }
                result.Add(row);
            }
            return result;
        }

        private static void Add(Level row, ResourceType type, long basis, int exponent) =>
            row.cost.Add(new ResourceAmount { type = type, amount = Round(basis * Math.Pow(1.30, exponent), 50) });

        public static long InstantGold(long remainingSeconds) => remainingSeconds <= 0 ? 0 : 1 + (remainingSeconds - 1) / 300;

        /// <summary>Legacy name kept for tests and older call sites.</summary>
        public static long InstantDiamonds(long remainingSeconds) => InstantGold(remainingSeconds);
    }
}

using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.SaveSystem;

namespace Deadzone.Troops
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum TroopBranch { Infantry = 0, Tank = 1, Aircraft = 2, Support = 3 }

    /// <summary>Static data of one troop type at one tier. Never changes at runtime.</summary>
    [Serializable]
    public sealed class TroopDefinition
    {
        public const int MaxTier = 10;

        public string troopId;
        public string unitId;
        public TroopBranch branch;
        public int tier;
        public string nameKey;
        public long attack;
        public long defense;
        public long health;
        public List<ResourceAmount> cost = new List<ResourceAmount>();
        public long trainSeconds;
        public int carryCapacity;
        public float moveSpeed;
        public long combatPower;
        public int requiredBuildingLevel;
        /// <summary>First release: only T1-T3 can be trained.</summary>
        public bool active;

        public BuildingType TrainingBuilding => TroopCatalog.BuildingFor(branch);
    }
}
